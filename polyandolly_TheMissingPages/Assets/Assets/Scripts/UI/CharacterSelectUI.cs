using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Character Selection Menu Controller inspired by 'It Takes Two'.
    /// Accommodates solo testing with a single gamepad by allowing the controller badge
    /// to slide smoothly between Poly (Left) and Olly (Right).
    /// </summary>
    public class CharacterSelectUI : MonoBehaviour
    {
        public enum SelectionSlot
        {
            Poly,
            Olly
        }

        [Header("Scene Transition")]
        [Tooltip("The name of the gameplay scene to load upon confirmation.")]
        [SerializeField] private string gameplaySceneName = "SC_Chapter1";
        [Tooltip("Delay in seconds after pressing Confirm before loading scene (allows visual/audio feedback).")]
        [SerializeField] private float confirmDelay = 0.4f;

        [Header("Controller Badge (It Takes Two Style)")]
        [Tooltip("The moving UI badge/icon that represents the physical gamepad.")]
        [SerializeField] private RectTransform controllerBadge;
        [Tooltip("Target RectTransform anchor on Poly's card (left side).")]
        [SerializeField] private RectTransform polySlotAnchor;
        [Tooltip("Target RectTransform anchor on Olly's card (right side).")]
        [SerializeField] private RectTransform ollySlotAnchor;
        [Tooltip("Movement smoothing speed for sliding the badge between slots.")]
        [SerializeField] private float badgeSmoothSpeed = 14.0f;
        [Tooltip("Left arrow indicator on the controller badge.")]
        [SerializeField] private GameObject leftArrowPrompt;
        [Tooltip("Right arrow indicator on the controller badge.")]
        [SerializeField] private GameObject rightArrowPrompt;

        [Header("Character Cards Visuals")]
        [Tooltip("CanvasGroup for Poly's selection card (left).")]
        [SerializeField] private CanvasGroup polyCardGroup;
        [Tooltip("CanvasGroup for Olly's selection card (right).")]
        [SerializeField] private CanvasGroup ollyCardGroup;
        [Tooltip("Root RectTransform for Poly card (used for scale animations).")]
        [SerializeField] private RectTransform polyCardRect;
        [Tooltip("Root RectTransform for Olly card (used for scale animations).")]
        [SerializeField] private RectTransform ollyCardRect;
        [Tooltip("Highlight/glow border or active indicator for Poly.")]
        [SerializeField] private GameObject polyActiveIndicator;
        [Tooltip("Highlight/glow border or active indicator for Olly.")]
        [SerializeField] private GameObject ollyActiveIndicator;

        [Header("Visual Feedback Settings")]
        [SerializeField] private float activeCardAlpha = 1.0f;
        [SerializeField] private float inactiveCardAlpha = 0.55f;
        [SerializeField] private Vector3 activeCardScale = new Vector3(1.05f, 1.05f, 1.0f);
        [SerializeField] private Vector3 inactiveCardScale = new Vector3(0.95f, 0.95f, 1.0f);
        [SerializeField] private float cardScaleSmoothSpeed = 10.0f;

        [Header("Status & Prompts")]
        [Tooltip("Status text displaying 'Ready?' or confirmation status.")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private string readyPromptFormat = "Press <color=#FFD54F>(A)</color> or <color=#64B5F6>[Space / Click]</color> to Ready";
        [SerializeField] private string confirmedText = "<color=#69F0AE>READY!</color>";

        [Header("Audio Feedback (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip navigateClip;
        [SerializeField] private AudioClip confirmClip;

        [Header("Input Tuning")]
        [Tooltip("Stick deflection threshold required to trigger horizontal switch.")]
        [SerializeField] private float stickThreshold = 0.5f;
        [Tooltip("Cooldown in seconds between repeated stick inputs.")]
        [SerializeField] private float navigationCooldown = 0.25f;

        // Current runtime state
        private SelectionSlot currentSelection = SelectionSlot.Poly;
        private bool isConfirmed = false;
        private float lastNavTime = -1f;
        private bool stickInNeutral = true;
        private Vector3 badgeVelocity = Vector3.zero;

        private void Awake()
        {
            // Set initial state matching GameData
            if (GameData.IsOlly)
            {
                currentSelection = SelectionSlot.Olly;
            }
            else
            {
                currentSelection = SelectionSlot.Poly;
            }
        }

        private void Start()
        {
            // Ensure mouse cursor is visible for menu navigation
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            // Snap badge position to starting slot anchor immediately
            SnapBadgeToInitialSlot();
            UpdateVisuals(instant: true);
            UpdateStatusText();
        }

        private void Update()
        {
            if (isConfirmed)
            {
                SmoothMoveBadge();
                SmoothScaleCards();
                return;
            }

            HandleInput();
            SmoothMoveBadge();
            SmoothScaleCards();
        }

        /// <summary>
        /// Reads input from raw Gamepad (Gamepad.all[0]) and standalone Keyboard fallback.
        /// </summary>
        private void HandleInput()
        {
            Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            Keyboard kb = Keyboard.current;

            float horizontalInput = 0f;
            bool confirmPressed = false;

            // 1. Gamepad Input
            if (pad != null)
            {
                // Left Stick horizontal axis
                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > stickThreshold)
                {
                    horizontalInput = Mathf.Sign(stickX);
                }

                // D-Pad left/right
                if (pad.dpad.left.wasPressedThisFrame) horizontalInput = -1f;
                if (pad.dpad.right.wasPressedThisFrame) horizontalInput = 1f;

                // Button South ('A' on Xbox, 'Cross' on PS)
                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    confirmPressed = true;
                }
            }

            // 2. Keyboard Fallback (A / D, Left / Right arrows, Space / Enter)
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                {
                    horizontalInput = -1f;
                }
                else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    horizontalInput = 1f;
                }

                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                {
                    confirmPressed = true;
                }
            }

            // 3. Mouse & Pointer Input (Click on cards or ready prompt)
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (polyCardRect != null && RectTransformUtility.RectangleContainsScreenPoint(polyCardRect, mousePos))
                {
                    if (currentSelection == SelectionSlot.Poly)
                    {
                        confirmPressed = true;
                    }
                    else
                    {
                        SelectSlot(SelectionSlot.Poly);
                    }
                }
                else if (ollyCardRect != null && RectTransformUtility.RectangleContainsScreenPoint(ollyCardRect, mousePos))
                {
                    if (currentSelection == SelectionSlot.Olly)
                    {
                        confirmPressed = true;
                    }
                    else
                    {
                        SelectSlot(SelectionSlot.Olly);
                    }
                }
                else if (statusText != null && RectTransformUtility.RectangleContainsScreenPoint(statusText.rectTransform, mousePos))
                {
                    confirmPressed = true;
                }
            }

            // 4. Process Navigation with Debounce
            if (Mathf.Abs(horizontalInput) > 0.1f)
            {
                if (stickInNeutral || (Time.unscaledTime - lastNavTime >= navigationCooldown))
                {
                    if (horizontalInput < -0.1f && currentSelection != SelectionSlot.Poly)
                    {
                        SelectSlot(SelectionSlot.Poly);
                        lastNavTime = Time.unscaledTime;
                        stickInNeutral = false;
                    }
                    else if (horizontalInput > 0.1f && currentSelection != SelectionSlot.Olly)
                    {
                        SelectSlot(SelectionSlot.Olly);
                        lastNavTime = Time.unscaledTime;
                        stickInNeutral = false;
                    }
                }
            }
            else
            {
                stickInNeutral = true;
            }

            // 5. Process Confirmation
            if (confirmPressed)
            {
                ConfirmSelection();
            }
        }

        public void OnClickPolyCard()
        {
            if (currentSelection == SelectionSlot.Poly)
            {
                ConfirmSelection();
            }
            else
            {
                SelectSlot(SelectionSlot.Poly);
            }
        }

        public void OnClickOllyCard()
        {
            if (currentSelection == SelectionSlot.Olly)
            {
                ConfirmSelection();
            }
            else
            {
                SelectSlot(SelectionSlot.Olly);
            }
        }

        public void OnClickReady()
        {
            ConfirmSelection();
        }

        /// <summary>
        /// Selects the specified character slot, triggers audio, and updates visual state.
        /// </summary>
        public void SelectSlot(SelectionSlot slot)
        {
            if (isConfirmed) return;

            currentSelection = slot;
            PlaySound(navigateClip);
            UpdateVisuals(instant: false);
            UpdateStatusText();
        }

        /// <summary>
        /// Confirms the current selection, persists to GameData, and loads the gameplay scene.
        /// </summary>
        public void ConfirmSelection()
        {
            if (isConfirmed) return;

            isConfirmed = true;
            PlaySound(confirmClip);

            // Persist choice to GameData
            if (currentSelection == SelectionSlot.Poly)
            {
                GameData.SelectPoly();
                Debug.Log("<color=cyan>[CharacterSelectUI]</color> Confirmed selection: <b>POLY</b>");
            }
            else
            {
                GameData.SelectOlly();
                Debug.Log("<color=green>[CharacterSelectUI]</color> Confirmed selection: <b>OLLY</b>");
            }

            // Visual confirmation
            if (statusText != null)
            {
                statusText.text = confirmedText;
            }

            // Hide arrow prompts once confirmed
            if (leftArrowPrompt != null) leftArrowPrompt.SetActive(false);
            if (rightArrowPrompt != null) rightArrowPrompt.SetActive(false);

            // Punch scale badge for feedback
            StartCoroutine(PunchBadgeFeedback());

            // Transition to gameplay scene
            StartCoroutine(LoadGameplaySceneRoutine());
        }

        private IEnumerator LoadGameplaySceneRoutine()
        {
            yield return new WaitForSecondsRealtime(confirmDelay);

            if (!string.IsNullOrEmpty(gameplaySceneName))
            {
                LoadingScreenController.LoadScene(gameplaySceneName);
            }
            else
            {
                Debug.LogError("[CharacterSelectUI] gameplaySceneName is not configured!");
            }
        }

        private IEnumerator PunchBadgeFeedback()
        {
            if (controllerBadge == null) yield break;

            Vector3 originalScale = controllerBadge.localScale;
            Vector3 punchedScale = originalScale * 1.25f;

            float elapsed = 0f;
            float duration = 0.15f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                controllerBadge.localScale = Vector3.Lerp(originalScale, punchedScale, elapsed / duration);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                controllerBadge.localScale = Vector3.Lerp(punchedScale, originalScale, elapsed / duration);
                yield return null;
            }

            controllerBadge.localScale = originalScale;
        }

        private void SnapBadgeToInitialSlot()
        {
            if (controllerBadge == null) return;

            RectTransform targetSlot = (currentSelection == SelectionSlot.Poly) ? polySlotAnchor : ollySlotAnchor;
            if (targetSlot != null)
            {
                controllerBadge.position = targetSlot.position;
            }
        }

        private void SmoothMoveBadge()
        {
            if (controllerBadge == null) return;

            RectTransform targetSlot = (currentSelection == SelectionSlot.Poly) ? polySlotAnchor : ollySlotAnchor;
            if (targetSlot == null) return;

            controllerBadge.position = Vector3.Lerp(
                controllerBadge.position,
                targetSlot.position,
                Time.unscaledDeltaTime * badgeSmoothSpeed
            );
        }

        private void SmoothScaleCards()
        {
            float dt = Time.unscaledDeltaTime * cardScaleSmoothSpeed;

            if (polyCardRect != null)
            {
                Vector3 target = (currentSelection == SelectionSlot.Poly) ? activeCardScale : inactiveCardScale;
                polyCardRect.localScale = Vector3.Lerp(polyCardRect.localScale, target, dt);
            }

            if (ollyCardRect != null)
            {
                Vector3 target = (currentSelection == SelectionSlot.Olly) ? activeCardScale : inactiveCardScale;
                ollyCardRect.localScale = Vector3.Lerp(ollyCardRect.localScale, target, dt);
            }
        }

        private void UpdateVisuals(bool instant)
        {
            bool isPoly = (currentSelection == SelectionSlot.Poly);

            // Card Alpha / Dimming
            if (polyCardGroup != null)
            {
                polyCardGroup.alpha = isPoly ? activeCardAlpha : inactiveCardAlpha;
            }

            if (ollyCardGroup != null)
            {
                ollyCardGroup.alpha = !isPoly ? activeCardAlpha : inactiveCardAlpha;
            }

            // Active Border / Indicator Glow
            if (polyActiveIndicator != null)
            {
                polyActiveIndicator.SetActive(isPoly);
            }

            if (ollyActiveIndicator != null)
            {
                ollyActiveIndicator.SetActive(!isPoly);
            }

            // Arrow Indicators on Badge (It Takes Two style)
            // Poly is on the left -> arrow points Right towards Olly
            // Olly is on the right -> arrow points Left towards Poly
            if (leftArrowPrompt != null)
            {
                leftArrowPrompt.SetActive(!isPoly && !isConfirmed);
            }

            if (rightArrowPrompt != null)
            {
                rightArrowPrompt.SetActive(isPoly && !isConfirmed);
            }

            if (instant)
            {
                if (polyCardRect != null) polyCardRect.localScale = isPoly ? activeCardScale : inactiveCardScale;
                if (ollyCardRect != null) ollyCardRect.localScale = !isPoly ? activeCardScale : inactiveCardScale;
            }
        }

        private void UpdateStatusText()
        {
            if (statusText == null || isConfirmed) return;
            statusText.text = readyPromptFormat;
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
