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

        [Header("Mouse Action Buttons")]
        [SerializeField] private Button moveLeftButton;
        [SerializeField] private Button moveRightButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonText;

        [Header("Colors")]
        [SerializeField] private Color centerColor = new Color(0.14f, 0.17f, 0.22f, 0.95f);
        [SerializeField] private Color polyColor = new Color(0.10f, 0.45f, 0.90f, 0.98f);
        [SerializeField] private Color ollyColor = new Color(0.22f, 0.65f, 0.18f, 0.98f);
        [SerializeField] private Color ghostColor = new Color(0.08f, 0.10f, 0.14f, 0.55f);
        [SerializeField] private Color disconnectedColor = new Color(0.08f, 0.09f, 0.12f, 0.45f);
        [SerializeField] private Color readyGlowColor = new Color(0.20f, 1.0f, 0.40f, 1.0f);
        [SerializeField] private Color blockedFlashColor = new Color(0.95f, 0.25f, 0.20f, 1.0f);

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
            // 1. DISCONNECTED STATE (e.g. Gamepad 2 unplugged)
            if (_isDisconnected)
            {
                if (backgroundImage != null) backgroundImage.color = disconnectedColor;
                if (outlineImage != null) outlineImage.color = new Color(0.4f, 0.4f, 0.5f, 0.15f);

                if (nameText != null)
                    nameText.text = $"<color=#777777>{_disconnectedName}</color>";

                if (statusBadgeText != null)
                    statusBadgeText.text = "<color=#666666>[TIDAK TERHUBUNG]</color>";

                if (controlsHintText != null)
                    controlsHintText.text = "<color=#555555>Sambungkan controller untuk mengaktifkan slot</color>";

                if (deviceIconImage != null)
                {
                    deviceIconImage.gameObject.SetActive(true);
                    if (gamepadSprite != null) deviceIconImage.sprite = gamepadSprite;
                    deviceIconImage.color = new Color(0.4f, 0.4f, 0.5f, 0.35f);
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
                if (backgroundImage != null) backgroundImage.color = ghostColor;
                if (outlineImage != null) outlineImage.color = new Color(0.3f, 0.6f, 1f, 0.25f);

                if (nameText != null && ChipData != null)
                    nameText.text = $"<color=#88AACC>{ChipData.DisplayName}</color>";

                string charLabel = string.IsNullOrEmpty(_ghostAssignee) ? "KARAKTER" : _ghostAssignee.ToUpperInvariant();
                Color assignCol = (charLabel == "POLY") ? new Color(0.3f, 0.7f, 1f) : new Color(0.4f, 0.9f, 0.3f);
                string colHex = ColorUtility.ToHtmlStringRGB(assignCol);

                if (statusBadgeText != null)
                    statusBadgeText.text = $"<color=#{colHex}><b>[ DIPAKAI OLEH {charLabel} ]</b></color>";

                if (controlsHintText != null)
                    controlsHintText.text = "<color=#778899>Perangkat sedang aktif di slot karakter</color>";

                if (deviceIconImage != null)
                {
                    deviceIconImage.gameObject.SetActive(true);
                    deviceIconImage.sprite = (ChipData != null && ChipData.IsGamepad) ? gamepadSprite : keyboardSprite;
                    deviceIconImage.color = new Color(0.6f, 0.75f, 0.9f, 0.45f);
                }

                if (moveLeftButton != null) moveLeftButton.gameObject.SetActive(false);
                if (moveRightButton != null) moveRightButton.gameObject.SetActive(false);
                if (readyButton != null) readyButton.gameObject.SetActive(false);
                if (readyCheckIcon != null) readyCheckIcon.SetActive(false);
                return;
            }

            // 3. NORMAL ACTIVE CHIP STATE
            if (ChipData == null) return;

            // Name
            if (nameText != null)
            {
                nameText.text = ChipData.DisplayName;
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

            // Color tint based on column location
            Color baseColor = centerColor;
            switch (ChipData.Location)
            {
                case ChipLocation.Poly:
                    baseColor = polyColor;
                    break;
                case ChipLocation.Olly:
                    baseColor = ollyColor;
                    break;
                case ChipLocation.Center:
                default:
                    baseColor = centerColor;
                    break;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = baseColor;
            }

            // Ready status
            bool isReady = ChipData.IsReady;
            if (statusBadgeText != null)
            {
                if (ChipData.Location == ChipLocation.Center)
                {
                    statusBadgeText.text = "<color=#B0BEC5>PILIH KARAKTER (GESER KIRI / KANAN)</color>";
                }
                else if (isReady)
                {
                    statusBadgeText.text = "<color=#39FF14><b>READY!</b></color>";
                }
                else
                {
                    string prompt = GetDynamicReadyPrompt(ChipData);
                    statusBadgeText.text = $"<color=#FFD700>{prompt}</color>";
                }
            }

            if (readyCheckIcon != null)
            {
                readyCheckIcon.SetActive(isReady);
            }

            if (outlineImage != null)
            {
                outlineImage.color = isReady ? readyGlowColor : new Color(1f, 1f, 1f, 0.25f);
            }

            // Ready button state (active when in Poly or Olly slot)
            if (readyButton != null)
            {
                bool canReady = (ChipData.Location != ChipLocation.Center);
                readyButton.gameObject.SetActive(canReady);
                readyButton.interactable = canReady;
                if (readyButtonText != null)
                {
                    readyButtonText.text = isReady ? "BATAL" : "READY";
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
                        return "<color=#FFE066>[D-Pad / Stick <]</color> Poly  |  <color=#FFE066>[>]</color> Olly";
                    case InputSourceType.KeyboardProfile1:
                        return "<color=#FFE066>[A]</color> Poly  |  <color=#FFE066>[D]</color> Olly";
                    case InputSourceType.KeyboardProfile2:
                        return "<color=#FFE066>[Panah <]</color> Poly  |  <color=#FFE066>[>]</color> Olly";
                }
            }
            else // In Poly or Olly slot
            {
                if (chip.IsReady)
                {
                    switch (chip.SourceType)
                    {
                        case InputSourceType.GamepadDevice:
                            return "<color=#39FF14>SIAP!</color> Tekan <color=#FF8888>[B]</color> atau <color=#FF8888>[A]</color> untuk Batal";
                        case InputSourceType.KeyboardProfile1:
                            return "<color=#39FF14>SIAP!</color> Tekan <color=#FF8888>[Q]</color> atau <color=#FF8888>[Space]</color> untuk Batal";
                        case InputSourceType.KeyboardProfile2:
                            return "<color=#39FF14>SIAP!</color> Tekan <color=#FF8888>[Backspace]</color> atau <color=#FF8888>[Enter]</color> untuk Batal";
                    }
                }
                else
                {
                    switch (chip.SourceType)
                    {
                        case InputSourceType.GamepadDevice:
                            return "Tekan <color=#FFE066>[A]</color> Ready  |  <color=#FF8888>[B]</color> Batal / Geser";
                        case InputSourceType.KeyboardProfile1:
                            return "Tekan <color=#FFE066>[Space]</color> Ready  |  <color=#FF8888>[Q]</color> Batal / Geser";
                        case InputSourceType.KeyboardProfile2:
                            return "Tekan <color=#FFE066>[Enter]</color> Ready  |  <color=#FF8888>[Backspace]</color> Batal / Geser";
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
