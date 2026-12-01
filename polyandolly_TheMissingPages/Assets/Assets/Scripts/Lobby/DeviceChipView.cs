using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Visual representation of a single DeviceChip in the Join Manager UI.
    /// Supports:
    /// - 2D Device Icon (Gamepad & Keyboard image)
    /// - Dynamic device-specific control hints (Keyboard WASD vs Panah vs Gamepad)
    /// - Mouse clicking (buttons <, >, Ready)
    /// - Ghost / Placeholder state for 4-row center pool tracking
    /// - Smooth positioning, ready status glow, and shake animation when a move is blocked.
    /// </summary>
    public class DeviceChipView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image outlineImage;
        [SerializeField] private Image deviceIconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text controlsHintText;
        [SerializeField] private TMP_Text statusBadgeText;
        [SerializeField] private GameObject readyCheckIcon;

        [Header("Device Icon Sprites")]
        [SerializeField] private Sprite gamepadSprite;
        [SerializeField] private Sprite keyboardSprite;
        [SerializeField] private Sprite centerChipBgSprite;
        [SerializeField] private Sprite attachedReadyBgSprite;
        [SerializeField] private Sprite attachedWaitingBgSprite;

        [Header("Mouse Action Buttons")]
        [SerializeField] private Button moveLeftButton;
        [SerializeField] private Button moveRightButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonText;

        [Header("Colors (Tearaway Papercraft)")]
        [SerializeField] private Color centerColor = new Color(1.00f, 1.00f, 1.00f, 1.00f);
        [SerializeField] private Color polyColor = new Color(1.00f, 1.00f, 1.00f, 1.00f);
        [SerializeField] private Color ollyColor = new Color(1.00f, 1.00f, 1.00f, 1.00f);
        [SerializeField] private Color ghostColor = new Color(0.92f, 0.87f, 0.78f, 0.65f);
        [SerializeField] private Color disconnectedColor = new Color(0.86f, 0.81f, 0.73f, 0.55f);
        [SerializeField] private Color readyGlowColor = new Color(0.24f, 0.69f, 0.35f, 1.0f);
        [SerializeField] private Color blockedFlashColor = new Color(0.85f, 0.24f, 0.20f, 1.0f);

        public DeviceChip ChipData { get; private set; }
        public string ChipId => ChipData != null ? ChipData.Id : string.Empty;

        public event Action<DeviceChip> OnClickMoveLeft;
        public event Action<DeviceChip> OnClickMoveRight;
        public event Action<DeviceChip> OnClickReady;

        private RectTransform _rectTransform;
        private Coroutine _shakeCoroutine;
        private Coroutine _flashCoroutine;
        private Vector2 _shakeOffset;
        private Transform _targetParent;

        private bool _isGhost = false;
        private string _ghostAssignee = "";
        private bool _isDisconnected = false;
        private string _disconnectedName = "";

        public void Initialize(DeviceChip chip)
        {
            ChipData = chip;
            _isGhost = false;
            _isDisconnected = false;
            _rectTransform = GetComponent<RectTransform>();

            if (moveLeftButton != null)
            {
                moveLeftButton.onClick.RemoveAllListeners();
                moveLeftButton.onClick.AddListener(() => OnClickMoveLeft?.Invoke(ChipData));
            }

            if (moveRightButton != null)
            {
                moveRightButton.onClick.RemoveAllListeners();
                moveRightButton.onClick.AddListener(() => OnClickMoveRight?.Invoke(ChipData));
            }

            if (readyButton != null)
            {
                readyButton.onClick.RemoveAllListeners();
                readyButton.onClick.AddListener(() => OnClickReady?.Invoke(ChipData));
            }

            UpdateDisplay();
        }

        public void SetSprites(Sprite gamepad, Sprite keyboard)
        {
            gamepadSprite = gamepad;
            keyboardSprite = keyboard;
            UpdateDisplay();
        }

        public void SetGhostState(bool isGhost, string assignee = "")
        {
            _isGhost = isGhost;
            _ghostAssignee = assignee;
            _isDisconnected = false;
            UpdateDisplay();
        }

        public void SetDisconnectedState(bool isDisconnected, string deviceName = "")
        {
            _isDisconnected = isDisconnected;
            _disconnectedName = deviceName;
            _isGhost = false;
            UpdateDisplay();
        }

        public void SetTargetAnchor(Transform parent, bool immediate = false)
        {
            _targetParent = parent;

            if (transform.parent != parent)
            {
                transform.SetParent(parent, false);
            }

            if (immediate && _rectTransform != null)
            {
                _rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        private void Update()
        {
            if (_rectTransform != null)
            {
                Vector2 currentPos = _rectTransform.anchoredPosition;
                Vector2 target = _shakeOffset;
                _rectTransform.anchoredPosition = Vector2.Lerp(currentPos, target, Time.unscaledDeltaTime * 15f);
            }
        }

        public void UpdateDisplay()
        {
            if (centerChipBgSprite == null)
                centerChipBgSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_device_chip_bg");
            if (attachedReadyBgSprite == null)
                attachedReadyBgSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_attached_green");
            if (attachedWaitingBgSprite == null)
                attachedWaitingBgSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_attached_yellow");

            // 1. DISCONNECTED STATE (e.g. Gamepad 2 unplugged)
            if (_isDisconnected)
            {
                if (backgroundImage != null)
                {
                    if (centerChipBgSprite != null) backgroundImage.sprite = centerChipBgSprite;
                    backgroundImage.color = disconnectedColor;
                }
                if (outlineImage != null) outlineImage.color = new Color(0.45f, 0.36f, 0.28f, 0.12f);

                if (nameText != null)
                    nameText.text = $"<color=#6E5B4B>{_disconnectedName}</color>";

                if (statusBadgeText != null)
                    statusBadgeText.text = "<color=#8B7562>[TIDAK TERHUBUNG]</color>";

                if (controlsHintText != null)
                    controlsHintText.text = "<color=#7A6857>Sambungkan controller untuk mengaktifkan slot</color>";

                if (deviceIconImage != null)
                {
                    deviceIconImage.gameObject.SetActive(true);
                    if (gamepadSprite != null) deviceIconImage.sprite = gamepadSprite;
                    deviceIconImage.color = new Color(0.55f, 0.48f, 0.40f, 0.45f);
                }

                if (moveLeftButton != null) moveLeftButton.gameObject.SetActive(false);
                if (moveRightButton != null) moveRightButton.gameObject.SetActive(false);
                if (readyButton != null) readyButton.gameObject.SetActive(false);
                if (readyCheckIcon != null) readyCheckIcon.SetActive(false);
                return;
            }

            // 2. GHOST STATE (Device moved to Poly or Olly, placeholder in center)
            if (_isGhost)
            {
                if (backgroundImage != null)
                {
                    if (centerChipBgSprite != null) backgroundImage.sprite = centerChipBgSprite;
                    backgroundImage.color = ghostColor;
                }
                if (outlineImage != null) outlineImage.color = new Color(0.20f, 0.48f, 0.78f, 0.18f);

                if (nameText != null && ChipData != null)
                    nameText.text = $"<color=#493627>{ChipData.DisplayName}</color>";

                string charLabel = string.IsNullOrEmpty(_ghostAssignee) ? "KARAKTER" : _ghostAssignee.ToUpperInvariant();
                string colHex = (charLabel == "POLY") ? "1A5699" : "A63446";

                if (statusBadgeText != null)
                    statusBadgeText.text = $"<color=#{colHex}><b>[ DIPAKAI OLEH {charLabel} ]</b></color>";

                if (controlsHintText != null)
                    controlsHintText.text = "<color=#5A4535>Perangkat sedang aktif di slot karakter</color>";

                if (deviceIconImage != null)
                {
                    deviceIconImage.gameObject.SetActive(true);
                    deviceIconImage.sprite = (ChipData != null && ChipData.IsGamepad) ? gamepadSprite : keyboardSprite;
                    deviceIconImage.color = new Color(0.65f, 0.58f, 0.50f, 0.65f);
                }

                if (moveLeftButton != null) moveLeftButton.gameObject.SetActive(false);
                if (moveRightButton != null) moveRightButton.gameObject.SetActive(false);
                if (readyButton != null) readyButton.gameObject.SetActive(false);
                if (readyCheckIcon != null) readyCheckIcon.SetActive(false);
                return;
            }

            // 3. NORMAL ACTIVE CHIP STATE
            if (ChipData == null) return;

            bool isReady = ChipData.IsReady;
            bool inCharacterSlot = (ChipData.Location != ChipLocation.Center);

            // Background sprite & tint
            if (backgroundImage != null)
            {
                if (inCharacterSlot)
                {
                    Sprite targetSprite = isReady ? attachedReadyBgSprite : attachedWaitingBgSprite;
                    if (targetSprite != null) backgroundImage.sprite = targetSprite;
                    backgroundImage.color = Color.white;
                }
                else
                {
                    if (centerChipBgSprite != null) backgroundImage.sprite = centerChipBgSprite;
                    backgroundImage.color = centerColor;
                }
            }

            // Name (white on green ready card, dark sepia on cream/yellow paper)
            string titleHex = (inCharacterSlot && isReady) ? "FFFDF7" : "241912";
            if (nameText != null)
            {
                nameText.text = $"<color=#{titleHex}>{ChipData.DisplayName}</color>";
            }

            // Icon Image
            if (deviceIconImage != null)
            {
                deviceIconImage.gameObject.SetActive(true);
                deviceIconImage.sprite = ChipData.IsGamepad ? gamepadSprite : keyboardSprite;
                deviceIconImage.color = Color.white;
            }

            // Controls Hint (Dynamic per device and location)
            if (controlsHintText != null)
            {
                controlsHintText.text = GetDynamicControlsHint(ChipData);
            }

            // Ready status
            if (statusBadgeText != null)
            {
                if (!inCharacterSlot)
                {
                    statusBadgeText.text = "<color=#6D4E35>GESER KIRI (POLY) / KANAN (OLLY)</color>";
                }
                else if (isReady)
                {
                    statusBadgeText.text = "<color=#FFFDF7><b>SIAP BERMAIN!</b></color>";
                }
                else
                {
                    string prompt = GetDynamicReadyPrompt(ChipData);
                    statusBadgeText.text = $"<color=#6B3800><b>{prompt}</b></color>";
                }
            }

            if (readyCheckIcon != null)
            {
                readyCheckIcon.SetActive(isReady);
            }

            if (outlineImage != null)
            {
                outlineImage.color = isReady ? readyGlowColor : new Color(0.55f, 0.42f, 0.30f, 0.0f);
            }

            // Ready button state (active when in Poly or Olly slot)
            if (readyButton != null)
            {
                bool canReady = inCharacterSlot;
                readyButton.gameObject.SetActive(canReady);
                readyButton.interactable = canReady;
                if (readyButtonText != null)
                {
                    readyButtonText.text = isReady ? "BATAL" : "SIAP";
                }
            }

            // Direction arrow buttons visibility based on location
            if (moveLeftButton != null)
            {
                moveLeftButton.gameObject.SetActive(ChipData.Location != ChipLocation.Poly && !isReady);
            }
            if (moveRightButton != null)
            {
                moveRightButton.gameObject.SetActive(ChipData.Location != ChipLocation.Olly && !isReady);
            }
        }

        public static string GetDynamicControlsHint(DeviceChip chip)
        {
            if (chip == null) return string.Empty;

            if (chip.Location == ChipLocation.Center)
            {
                switch (chip.SourceType)
                {
                    case InputSourceType.GamepadDevice:
                        return "<color=#1A5699><b>[D-Pad / Stick <]</b></color> <color=#493627>Poly  |</color>  <color=#A63446><b>[>]</b></color> <color=#493627>Olly</color>";
                    case InputSourceType.KeyboardProfile1:
                        return "<color=#1A5699><b>[A]</b></color> <color=#493627>Poly  |</color>  <color=#A63446><b>[D]</b></color> <color=#493627>Olly</color>";
                    case InputSourceType.KeyboardProfile2:
                        return "<color=#1A5699><b>[Panah <]</b></color> <color=#493627>Poly  |</color>  <color=#A63446><b>[>]</b></color> <color=#493627>Olly</color>";
                }
            }
            else // In Poly or Olly slot
            {
                if (chip.IsReady)
                {
                    switch (chip.SourceType)
                    {
                        case InputSourceType.GamepadDevice:
                            return "<color=#F0FFF0>Tekan <b>[B]</b> atau <b>[A]</b> untuk Batal</color>";
                        case InputSourceType.KeyboardProfile1:
                            return "<color=#F0FFF0>Tekan <b>[Q]</b> atau <b>[Space]</b> untuk Batal</color>";
                        case InputSourceType.KeyboardProfile2:
                            return "<color=#F0FFF0>Tekan <b>[Backspace]</b> untuk Batal</color>";
                    }
                }
                else
                {
                    switch (chip.SourceType)
                    {
                        case InputSourceType.GamepadDevice:
                            return "<color=#241912><b>[A]</b> Siap  |  <color=#A62424><b>[B]</b></color> Batal / Geser</color>";
                        case InputSourceType.KeyboardProfile1:
                            return "<color=#241912><b>[Space]</b> Siap  |  <color=#A62424><b>[Q]</b></color> Batal / Geser</color>";
                        case InputSourceType.KeyboardProfile2:
                            return "<color=#241912><b>[Enter]</b> Siap  |  <color=#A62424><b>[Backspace]</b></color> Batal / Geser</color>";
                    }
                }
            }

            return string.Empty;
        }

        public static string GetDynamicReadyPrompt(DeviceChip chip)
        {
            if (chip == null) return "Tekan Ready";
            switch (chip.SourceType)
            {
                case InputSourceType.GamepadDevice:
                    return "Tekan Ready [A]";
                case InputSourceType.KeyboardProfile1:
                    return "Tekan Ready [Space]";
                case InputSourceType.KeyboardProfile2:
                    return "Tekan Ready [Enter]";
                default:
                    return "Tekan Ready";
            }
        }

        public void PlayBlockedFeedback()
        {
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeHorizontalRoutine());

            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashOutlineRoutine());
        }

        private IEnumerator ShakeHorizontalRoutine()
        {
            float duration = 0.22f;
            float elapsed = 0f;
            float magnitude = 14f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;
                float damp = 1f - progress;
                float offsetX = Mathf.Sin(progress * Mathf.PI * 6f) * magnitude * damp;
                _shakeOffset = new Vector2(offsetX, 0f);
                yield return null;
            }

            _shakeOffset = Vector2.zero;
            _shakeCoroutine = null;
        }

        private IEnumerator FlashOutlineRoutine()
        {
            if (outlineImage == null) yield break;

            Color original = outlineImage.color;
            outlineImage.color = blockedFlashColor;

            float duration = 0.25f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                outlineImage.color = Color.Lerp(blockedFlashColor, original, elapsed / duration);
                yield return null;
            }

            outlineImage.color = original;
            _flashCoroutine = null;
        }
    }
}
