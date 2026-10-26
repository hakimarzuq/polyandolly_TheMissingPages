using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Interactive Settings Panel UI controller.
    /// Supports simultaneously:
    /// - Mouse (drag sliders, click arrows, hover focus)
    /// - Gamepad (D-Pad, Left Stick, Button South / A, Button East / B)
    /// - Keyboard Profile 1 (WASD, Space, Q/Esc)
    /// - Keyboard Profile 2 (Arrows, Enter/Ctrl, Backspace)
    /// Controls: Master Volume, Music Volume, SFX Volume, Graphic Quality, Fullscreen, and Camera Sensitivity.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Row Containers for Focus Highlighting")]
        [SerializeField] private List<Image> rowBackgrounds = new List<Image>();

        [Header("Master Volume")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private Button masterPrevButton;
        [SerializeField] private Button masterNextButton;

        [Header("Music Volume")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private Button musicPrevButton;
        [SerializeField] private Button musicNextButton;

        [Header("SFX Volume")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text sfxValueText;
        [SerializeField] private Button sfxPrevButton;
        [SerializeField] private Button sfxNextButton;

        [Header("Graphic Quality")]
        [SerializeField] private TMP_Text qualityValueText;
        [SerializeField] private Button qualityPrevButton;
        [SerializeField] private Button qualityNextButton;

        [Header("Fullscreen")]
        [SerializeField] private TMP_Text fullscreenValueText;
        [SerializeField] private Button fullscreenPrevButton;
        [SerializeField] private Button fullscreenNextButton;

        [Header("Camera Sensitivity")]
        [SerializeField] private Slider camSensSlider;
        [SerializeField] private TMP_Text camSensValueText;
        [SerializeField] private Button camSensPrevButton;
        [SerializeField] private Button camSensNextButton;

        [Header("Back Button")]
        [SerializeField] private Button backButton;

        [Header("Debounce Settings")]
        [SerializeField] private float stickDebounceDelay = 0.22f;

        [Header("Row Highlight Colors")]
        [SerializeField] private Color normalRowColor = new Color(0.12f, 0.16f, 0.22f, 0.65f);
        [SerializeField] private Color highlightedRowColor = new Color(0.20f, 0.45f, 0.85f, 0.90f);

        public int FocusedRowIndex { get; private set; } = 0;
        public const int TotalRows = 7; // 0:Master, 1:Music, 2:Sfx, 3:Quality, 4:Fullscreen, 5:CamSens, 6:Back

        public event Action OnBackClicked;

        private bool _stickVerticalEngaged = false;
        private float _stickVerticalRepeatTimer = 0f;
        private bool _stickHorizontalEngaged = false;
        private float _stickHorizontalRepeatTimer = 0f;
        private const float StickEngageThreshold = 0.55f;
        private const float StickNeutralThreshold = 0.20f;
        private const float StickHoldInitialDelay = 0.45f;
        private const float StickRepeatInterval = 0.20f;
        private bool _suppressSliderCallbacks = false;

        private void Awake()
        {
            // Hook slider listeners
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetMasterVolume(val);
                    UpdateMasterDisplay();
                });
            }
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetMusicVolume(val);
                    UpdateMusicDisplay();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetSfxVolume(val);
                    UpdateSfxDisplay();
                });
            }
            if (camSensSlider != null)
            {
                camSensSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetCameraSensitivity(val);
                    UpdateCamSensDisplay();
                });
            }

            // Hook arrow button listeners
            if (masterPrevButton != null) masterPrevButton.onClick.AddListener(() => AdjustMasterVolume(-0.05f));
            if (masterNextButton != null) masterNextButton.onClick.AddListener(() => AdjustMasterVolume(0.05f));

            if (musicPrevButton != null) musicPrevButton.onClick.AddListener(() => AdjustMusicVolume(-0.05f));
            if (musicNextButton != null) musicNextButton.onClick.AddListener(() => AdjustMusicVolume(0.05f));

            if (sfxPrevButton != null) sfxPrevButton.onClick.AddListener(() => AdjustSfxVolume(-0.05f));
            if (sfxNextButton != null) sfxNextButton.onClick.AddListener(() => AdjustSfxVolume(0.05f));

            if (qualityPrevButton != null) qualityPrevButton.onClick.AddListener(() => AdjustQuality(-1));
            if (qualityNextButton != null) qualityNextButton.onClick.AddListener(() => AdjustQuality(1));

            if (fullscreenPrevButton != null) fullscreenPrevButton.onClick.AddListener(ToggleFullscreen);
            if (fullscreenNextButton != null) fullscreenNextButton.onClick.AddListener(ToggleFullscreen);

            if (camSensPrevButton != null) camSensPrevButton.onClick.AddListener(() => AdjustCamSens(-0.1f));
            if (camSensNextButton != null) camSensNextButton.onClick.AddListener(() => AdjustCamSens(0.1f));

            if (backButton != null) backButton.onClick.AddListener(HandleBack);

            AttachRowHoverTriggers();
            DisableSelectableNavigations();
        }

        private void DisableSelectableNavigations()
        {
            var selectables = GetComponentsInChildren<Selectable>(true);
            for (int i = 0; i < selectables.Length; i++)
            {
                if (selectables[i] != null)
                {
                    var nav = selectables[i].navigation;
                    nav.mode = Navigation.Mode.None;
                    selectables[i].navigation = nav;
                }
            }
        }

        private void OnEnable()
        {
            RefreshAllUI();
            SetFocusedRow(0);
        }

        private void OnDisable()
        {
            _stickVerticalEngaged = false;
            _stickVerticalRepeatTimer = 0f;
            _stickHorizontalEngaged = false;
            _stickHorizontalRepeatTimer = 0f;
            SettingsService.Save();
        }

        private void Update()
        {
            PollInputs();
        }

        public void RefreshAllUI()
        {
            _suppressSliderCallbacks = true;

            if (masterSlider != null)
            {
                masterSlider.minValue = 0f;
                masterSlider.maxValue = 1f;
                masterSlider.value = SettingsService.MasterVolume;
            }
            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.value = SettingsService.MusicVolume;
            }
            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.value = SettingsService.SfxVolume;
            }
            if (camSensSlider != null)
            {
                camSensSlider.minValue = SettingsService.MinCamSens;
                camSensSlider.maxValue = SettingsService.MaxCamSens;
                camSensSlider.value = SettingsService.CameraSensitivity;
            }

            _suppressSliderCallbacks = false;

            UpdateMasterDisplay();
            UpdateMusicDisplay();
            UpdateSfxDisplay();
            UpdateQualityDisplay();
            UpdateFullscreenDisplay();
            UpdateCamSensDisplay();
            UpdateRowVisuals();
        }

        private void UpdateMasterDisplay()
        {
            if (masterValueText != null)
                masterValueText.text = $"{Mathf.RoundToInt(SettingsService.MasterVolume * 100f)}%";
        }

        private void UpdateMusicDisplay()
        {
            if (musicValueText != null)
                musicValueText.text = $"{Mathf.RoundToInt(SettingsService.MusicVolume * 100f)}%";
        }

        private void UpdateSfxDisplay()
        {
            if (sfxValueText != null)
                sfxValueText.text = $"{Mathf.RoundToInt(SettingsService.SfxVolume * 100f)}%";
        }

        private void UpdateQualityDisplay()
        {
            if (qualityValueText != null)
            {
                int preset = Mathf.Clamp(SettingsService.QualityLevel, 0, SettingsService.QualityPresetNames.Length - 1);
                qualityValueText.text = SettingsService.QualityPresetNames[preset];
            }
        }

        private void UpdateFullscreenDisplay()
        {
            if (fullscreenValueText != null)
            {
                fullscreenValueText.text = SettingsService.IsFullscreen ? "YA" : "TIDAK";
            }
        }

        private void UpdateCamSensDisplay()
        {
            if (camSensValueText != null)
                camSensValueText.text = $"{SettingsService.CameraSensitivity:0.0}x";
        }

        public void SetFocusedRow(int index)
        {
            FocusedRowIndex = Mathf.Clamp(index, 0, TotalRows - 1);
            UpdateRowVisuals();
        }

        private void UpdateRowVisuals()
        {
            for (int i = 0; i < rowBackgrounds.Count; i++)
            {
                var img = rowBackgrounds[i];
                if (img != null)
                {
                    img.color = (i == FocusedRowIndex) ? highlightedRowColor : normalRowColor;
                }
            }
        }

        private void AttachRowHoverTriggers()
        {
            for (int i = 0; i < rowBackgrounds.Count; i++)
            {
                int index = i;
                var bg = rowBackgrounds[i];
                if (bg == null) continue;

                var trigger = bg.gameObject.GetComponent<EventTrigger>();
                if (trigger == null) trigger = bg.gameObject.AddComponent<EventTrigger>();

                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                entry.callback.AddListener(_ => SetFocusedRow(index));
                trigger.triggers.Add(entry);
            }
        }

        private void PollInputs()
        {
            float now = Time.unscaledTime;

            // 1. Vertical Navigation (Up / Down)
            int vDir = 0;
            int kb1Y = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile1);
            int kb2Y = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile2);
            if (kb1Y != 0) vDir = kb1Y;
            else if (kb2Y != 0) vDir = kb2Y;

            if (vDir == 0)
            {
                // A. Check discrete D-Pad
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad == null) continue;
                    int dpadY = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.GamepadDevice, pad);
                    if (dpadY != 0) { vDir = dpadY; break; }
                }

                // B. Check Analog Stick with Discrete Edge-Trigger State Machine
                if (vDir == 0)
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
                        _stickVerticalEngaged = false;
                        _stickVerticalRepeatTimer = 0f;
                    }
                    else if (Mathf.Abs(maxStickY) >= StickEngageThreshold)
                    {
                        if (!_stickVerticalEngaged)
                        {
                            vDir = (maxStickY > 0f) ? 1 : -1;
                            _stickVerticalEngaged = true;
                            _stickVerticalRepeatTimer = now + StickHoldInitialDelay;
                        }
                        else if (now >= _stickVerticalRepeatTimer)
                        {
                            vDir = (maxStickY > 0f) ? 1 : -1;
                            _stickVerticalRepeatTimer = now + StickRepeatInterval;
                        }
                    }
                }
            }

            if (vDir != 0)
            {
                int newRow = (vDir > 0) ? FocusedRowIndex - 1 : FocusedRowIndex + 1;
                if (newRow < 0) newRow = TotalRows - 1;
                else if (newRow >= TotalRows) newRow = 0;
                SetFocusedRow(newRow);
            }

            // 2. Horizontal Adjustment (Left / Right)
            int hDir = 0;
            int kb1X = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile1);
            int kb2X = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile2);
            if (kb1X != 0) hDir = kb1X;
            else if (kb2X != 0) hDir = kb2X;

            if (hDir == 0)
            {
                // A. Check discrete D-Pad
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad == null) continue;
                    int dpadX = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.GamepadDevice, pad);
                    if (dpadX != 0) { hDir = dpadX; break; }
                }

                // B. Check Analog Stick with Discrete Edge-Trigger State Machine
                if (hDir == 0)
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
                            hDir = (maxStickX > 0f) ? 1 : -1;
                            _stickHorizontalEngaged = true;
                            _stickHorizontalRepeatTimer = now + StickHoldInitialDelay;
                        }
                        else if (now >= _stickHorizontalRepeatTimer)
                        {
                            hDir = (maxStickX > 0f) ? 1 : -1;
                            _stickHorizontalRepeatTimer = now + StickRepeatInterval;
                        }
                    }
                }
            }

            if (hDir != 0)
            {
                HandleHorizontalStep(hDir);
            }

            // 3. Confirm (A / Enter / Space)
            bool confirm = PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile1) ||
                           PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile2);
            if (!confirm)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        confirm = true;
                        break;
                    }
                }
            }

            if (confirm)
            {
                if (FocusedRowIndex == 4) // Fullscreen
                {
                    ToggleFullscreen();
                }
                else if (FocusedRowIndex == 6) // Back
                {
                    HandleBack();
                    return;
                }
            }

            // 4. Back (B / Q / Backspace / Esc / Start)
            bool back = PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile1) ||
                        PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile2) ||
                        PlayerActionMapping.IsAnyPausePressed();
            if (!back)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuBackPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        back = true;
                        break;
                    }
                }
            }

            if (back)
            {
                HandleBack();
            }
        }

        private void HandleHorizontalStep(int dir)
        {
            switch (FocusedRowIndex)
            {
                case 0: AdjustMasterVolume(dir * 0.05f); break;
                case 1: AdjustMusicVolume(dir * 0.05f); break;
                case 2: AdjustSfxVolume(dir * 0.05f); break;
                case 3: AdjustQuality(dir); break;
                case 4: ToggleFullscreen(); break;
                case 5: AdjustCamSens(dir * 0.1f); break;
            }
        }

        public void AdjustMasterVolume(float delta)
        {
            float newVal = Mathf.Clamp01(SettingsService.MasterVolume + delta);
            SettingsService.SetMasterVolume(newVal);
            _suppressSliderCallbacks = true;
            if (masterSlider != null) masterSlider.value = newVal;
            _suppressSliderCallbacks = false;
            UpdateMasterDisplay();
        }

        public void AdjustMusicVolume(float delta)
        {
            float newVal = Mathf.Clamp01(SettingsService.MusicVolume + delta);
            SettingsService.SetMusicVolume(newVal);
            _suppressSliderCallbacks = true;
            if (musicSlider != null) musicSlider.value = newVal;
            _suppressSliderCallbacks = false;
            UpdateMusicDisplay();
        }

        public void AdjustSfxVolume(float delta)
        {
            float newVal = Mathf.Clamp01(SettingsService.SfxVolume + delta);
            SettingsService.SetSfxVolume(newVal);
            _suppressSliderCallbacks = true;
            if (sfxSlider != null) sfxSlider.value = newVal;
            _suppressSliderCallbacks = false;
            UpdateSfxDisplay();
        }

        public void AdjustQuality(int delta)
        {
            int maxPresetIndex = SettingsService.QualityPresetNames.Length - 1;
            int current = SettingsService.QualityLevel;
            int next = Mathf.Clamp(current + delta, 0, maxPresetIndex);
            SettingsService.SetQualityPreset(next);
            UpdateQualityDisplay();
        }

        public void ToggleFullscreen()
        {
            bool next = !SettingsService.IsFullscreen;
            SettingsService.SetFullscreen(next);
            UpdateFullscreenDisplay();
        }

        public void AdjustCamSens(float delta)
        {
            float newVal = Mathf.Clamp(SettingsService.CameraSensitivity + delta, SettingsService.MinCamSens, SettingsService.MaxCamSens);
            SettingsService.SetCameraSensitivity(newVal);
            _suppressSliderCallbacks = true;
            if (camSensSlider != null) camSensSlider.value = newVal;
            _suppressSliderCallbacks = false;
            UpdateCamSensDisplay();
        }

        public void HandleBack()
        {
            SettingsService.Save();
            gameObject.SetActive(false);
            OnBackClicked?.Invoke();
        }
    }
}
