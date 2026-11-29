using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Helper component to track pointer enter (hover) and pointer click without
    /// blocking standard Unity Button event propagation.
    /// </summary>
    public class MenuPointerHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action OnHover;
        public Action OnClick;

        public void OnPointerEnter(PointerEventData eventData) => OnHover?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => OnClick?.Invoke();
    }

    /// <summary>
    /// Universal Menu Navigator supporting simultaneous input from:
    /// - Any Gamepad (L-Stick, D-Pad, Button South, Button East)
    /// - Keyboard Profile 1 (W/S, Space/Enter, Q/Esc)
    /// - Keyboard Profile 2 (Up/Down Arrow, Numpad Enter, Backspace)
    /// - Mouse (Hover sets focus, click triggers button)
    /// Automatically manages focus, visual scale/glow, and wraps around menu items.
    /// </summary>
    public class MenuNavigator : MonoBehaviour
    {
        [Header("Navigable Buttons")]
        [SerializeField] private List<Button> menuButtons = new List<Button>();
        [SerializeField] private int initialIndex = 0;

        [Header("Stick Debounce")]
        [SerializeField] private float stickDebounceDelay = 0.25f;

        [Header("Highlight Settings")]
        [SerializeField] private bool useScaleHighlight = true;
        [SerializeField] private bool useColorHighlight = true;
        [SerializeField] private float normalScale = 1.0f;
        [SerializeField] private float highlightScale = 1.08f;
        [SerializeField] private Color normalColor = new Color(0.18f, 0.22f, 0.28f, 0.95f);
        [SerializeField] private Color highlightColor = new Color(0.28f, 0.55f, 0.90f, 1.0f);

        public int FocusedIndex { get; private set; } = -1;
        public IReadOnlyList<Button> MenuButtons => menuButtons;

        public event Action<int> OnSelectionChanged;
        public event Action OnBackTriggered;

        [Header("Navigation Axis")]
        [SerializeField] private bool allowHorizontalNavigation = true;

        private bool _stickVerticalEngaged = false;
        private float _stickRepeatTimer = 0f;
        private bool _stickHorizontalEngaged = false;
        private float _stickHorizontalRepeatTimer = 0f;
        private const float StickEngageThreshold = 0.55f;
        private const float StickNeutralThreshold = 0.20f;
        private const float StickHoldInitialDelay = 0.45f;
        private const float StickRepeatInterval = 0.20f;

        private void OnEnable()
        {
            SelectFirstValidButton(initialIndex);
            AttachPointerHoverListeners();
        }

        private void OnDisable()
        {
            _stickVerticalEngaged = false;
            _stickRepeatTimer = 0f;
            _stickHorizontalEngaged = false;
            _stickHorizontalRepeatTimer = 0f;
            ResetAllButtonHighlights();
        }

        private void Update()
        {
            PollMenuInputs();
        }

        public void SetButtons(List<Button> buttons, int startIndex = 0)
        {
            menuButtons = buttons ?? new List<Button>();
            AttachPointerHoverListeners();
            SelectFirstValidButton(startIndex);
        }

        private void AttachPointerHoverListeners()
        {
            for (int i = 0; i < menuButtons.Count; i++)
            {
                int index = i;
                var btn = menuButtons[i];
                if (btn == null) continue;

                // Disable Unity UI default navigation to eliminate conflict with MenuNavigator
                var nav = btn.navigation;
                nav.mode = Navigation.Mode.None;
                btn.navigation = nav;

                // Remove legacy EventTrigger if present so it doesn't swallow clicks
                var legacyTrigger = btn.gameObject.GetComponent<EventTrigger>();
                if (legacyTrigger != null)
                {
                    UnityEngine.Object.Destroy(legacyTrigger);
                }

                var hover = btn.gameObject.GetComponent<MenuPointerHoverHandler>();
                if (hover == null) hover = btn.gameObject.AddComponent<MenuPointerHoverHandler>();
                hover.OnHover = () =>
                {
                    if (btn.interactable)
                    {
                        FocusButton(index);
                    }
                };
                hover.OnClick = () =>
                {
                    if (btn.interactable)
                    {
                        FocusButton(index);
                        btn.onClick.Invoke();
                    }
                };
            }
        }

        private void PollMenuInputs()
        {
            if (menuButtons.Count == 0) return;

            float now = Time.unscaledTime;
            int verticalDir = 0;

            // 1. Check discrete vertical inputs across keyboard profiles
            int kb1 = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile1);
            int kb2 = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile2);

            if (kb1 != 0) verticalDir = kb1;
            else if (kb2 != 0) verticalDir = kb2;

            // 2. Check gamepads
            if (verticalDir == 0)
            {
                // A. Check discrete D-Pad first
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad == null) continue;

                    int dpadY = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.GamepadDevice, pad);
                    if (dpadY != 0)
                    {
                        verticalDir = dpadY;
                        break;
                    }
                }

                // B. Check Analog Stick with Discrete Edge-Trigger State Machine
                if (verticalDir == 0)
                {
                    float maxStickY = 0f;
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad == null) continue;
                        float sy = pad.leftStick.y.ReadValue();
                        if (Mathf.Abs(sy) > Mathf.Abs(maxStickY))
                        {
                            maxStickY = sy;
                        }
                    }

                    if (Mathf.Abs(maxStickY) < StickNeutralThreshold)
                    {
                        // Stick returned to neutral deadzone: reset engagement so next flick steps immediately
                        _stickVerticalEngaged = false;
                        _stickRepeatTimer = 0f;
                    }
                    else if (Mathf.Abs(maxStickY) >= StickEngageThreshold)
                    {
                        if (!_stickVerticalEngaged)
                        {
                            // First tilt edge: step exactly once (identical to D-Pad!)
                            verticalDir = (maxStickY > 0f) ? 1 : -1;
                            _stickVerticalEngaged = true;
                            _stickRepeatTimer = now + StickHoldInitialDelay;
                        }
                        else if (now >= _stickRepeatTimer)
                        {
                            // Continuous intentional hold: scroll smoothly
                            verticalDir = (maxStickY > 0f) ? 1 : -1;
                            _stickRepeatTimer = now + StickRepeatInterval;
                        }
                    }
                }
            }

            // 2b. Check horizontal inputs across keyboard, D-pad, and analog stick
            int horizontalDir = 0;
            if (allowHorizontalNavigation)
            {
                int hKb1 = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile1);
                int hKb2 = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile2);
                if (hKb1 != 0) horizontalDir = hKb1;
                else if (hKb2 != 0) horizontalDir = hKb2;

                if (horizontalDir == 0)
                {
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad == null) continue;
                        int dpadX = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.GamepadDevice, pad);
                        if (dpadX != 0)
                        {
                            horizontalDir = dpadX;
                            break;
                        }
                    }

                    if (horizontalDir == 0)
                    {
                        float maxStickX = 0f;
                        for (int i = 0; i < Gamepad.all.Count; i++)
                        {
                            var pad = Gamepad.all[i];
                            if (pad == null) continue;
                            float sx = pad.leftStick.x.ReadValue();
                            if (Mathf.Abs(sx) > Mathf.Abs(maxStickX))
                            {
                                maxStickX = sx;
                            }
                        }

                        if (Mathf.Abs(maxStickX) < StickNeutralThreshold)
                        {
                            _stickHorizontalEngaged = false;
                            _stickHorizontalRepeatTimer = 0f;
                        }
                        else if (Mathf.Abs(maxStickX) >= StickEngageThreshold)
                        {
                            if (!_stickHorizontalEngaged)
                            {
                                horizontalDir = (maxStickX > 0f) ? 1 : -1;
                                _stickHorizontalEngaged = true;
                                _stickHorizontalRepeatTimer = now + StickHoldInitialDelay;
                            }
                            else if (now >= _stickHorizontalRepeatTimer)
                            {
                                horizontalDir = (maxStickX > 0f) ? 1 : -1;
                                _stickHorizontalRepeatTimer = now + StickRepeatInterval;
                            }
                        }
                    }
                }
            }

            // Apply navigation (vertical: -1=down, +1=up; horizontal: +1=right, -1=left)
            if (verticalDir != 0)
            {
                int step = (verticalDir > 0) ? -1 : 1;
                NavigateStep(step);
            }
            else if (horizontalDir != 0)
            {
                int step = (horizontalDir > 0) ? 1 : -1;
                NavigateStep(step);
            }

            // 3. Confirm Check
            bool confirmPressed = false;
            if (PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile1) ||
                PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile2))
            {
                confirmPressed = true;
            }
            else
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        confirmPressed = true;
                        break;
                    }
                }
            }

            if (confirmPressed && FocusedIndex >= 0 && FocusedIndex < menuButtons.Count)
            {
                var targetBtn = menuButtons[FocusedIndex];
                if (targetBtn != null && targetBtn.interactable)
                {
                    targetBtn.onClick.Invoke();
                    return;
                }
            }

            // 4. Back Check
            bool backPressed = false;
            if (PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile1) ||
                PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile2))
            {
                backPressed = true;
            }
            else
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuBackPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        backPressed = true;
                        break;
                    }
                }
            }

            if (backPressed)
            {
                OnBackTriggered?.Invoke();
            }
        }

        private void NavigateStep(int step)
        {
            if (menuButtons.Count == 0) return;

            int current = (FocusedIndex < 0) ? 0 : FocusedIndex;
            for (int i = 1; i <= menuButtons.Count; i++)
            {
                int candidate = (current + step * i) % menuButtons.Count;
                if (candidate < 0) candidate += menuButtons.Count;

                var btn = menuButtons[candidate];
                if (btn != null && btn.gameObject.activeInHierarchy && btn.interactable)
                {
                    FocusButton(candidate);
                    return;
                }
            }
        }

        public void FocusButton(int index)
        {
            if (index < 0 || index >= menuButtons.Count) return;

            var target = menuButtons[index];
            if (target == null || !target.interactable || !target.gameObject.activeInHierarchy) return;

            FocusedIndex = index;
            UpdateVisualHighlights();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }

            OnSelectionChanged?.Invoke(FocusedIndex);
        }

        public void SelectFirstValidButton(int preferredIndex = 0)
        {
            if (menuButtons.Count == 0) return;

            if (preferredIndex >= 0 && preferredIndex < menuButtons.Count)
            {
                var preferred = menuButtons[preferredIndex];
                if (preferred != null && preferred.interactable && preferred.gameObject.activeInHierarchy)
                {
                    FocusButton(preferredIndex);
                    return;
                }
            }

            for (int i = 0; i < menuButtons.Count; i++)
            {
                var btn = menuButtons[i];
                if (btn != null && btn.interactable && btn.gameObject.activeInHierarchy)
                {
                    FocusButton(i);
                    return;
                }
            }
        }

        private void UpdateVisualHighlights()
        {
            for (int i = 0; i < menuButtons.Count; i++)
            {
                var btn = menuButtons[i];
                if (btn == null) continue;

                bool isFocused = (i == FocusedIndex);
                if (useScaleHighlight)
                {
                    btn.transform.localScale = isFocused ? Vector3.one * highlightScale : Vector3.one * normalScale;
                }

                if (useColorHighlight)
                {
                    var img = btn.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = isFocused ? highlightColor : normalColor;
                    }
                }
            }
        }

        private void ResetAllButtonHighlights()
        {
            for (int i = 0; i < menuButtons.Count; i++)
            {
                var btn = menuButtons[i];
                if (btn == null) continue;
                btn.transform.localScale = Vector3.one * normalScale;
                if (useColorHighlight)
                {
                    var img = btn.GetComponent<Image>();
                    if (img != null) img.color = normalColor;
                }
            }
        }
    }
}
