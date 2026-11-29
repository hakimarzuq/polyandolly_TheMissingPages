using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Antarmuka Sci-Fi Terminal HUD modern (Unity uGUI + TextMeshPro) untuk tantangan Baterai Tabung (Cylinder)
    /// dan Baterai Prisma (Balok). Menggunakan TMP SDF untuk teks tajam tanpa buram, warna hover/click interaktif
    /// pada tombol, blueprint diagram geometri, kontrol stepper digital ramah gamepad/keyboard, navigasi bersama
    /// Player 1 & 2, tombol keluar Gamepad [X], serta kunci gerak pemain total saat beroperasi.
    /// Hasil volume tabung berformat bilangan bulat murni (314 m³) tanpa koma.
    /// </summary>
    public class BatteryTerminalUI : MonoBehaviour
    {
        public static BatteryTerminalUI Instance { get; private set; }
        public static bool IsAnyTerminalOpen => Instance != null && Instance.IsOpen;

        [Header("Target & Challenge")]
        [SerializeField] private BatteryVolumeChallenge currentChallenge;

        [Header("UI Root & Panels")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image modalBackground;
        [SerializeField] private Image modalBorder;

        [Header("Header Text (TMP Sharp)")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;

        [Header("Blueprint & Formula (TMP Sharp)")]
        [SerializeField] private GameObject blueprintContainer;
        [SerializeField] private TextMeshProUGUI shapeSymbolText;
        [SerializeField] private TextMeshProUGUI formulaText;
        [SerializeField] private TextMeshProUGUI clueText;

        [Header("Cylinder Input Controls (TMP Sharp)")]
        [SerializeField] private GameObject cylinderControls;
        [SerializeField] private TextMeshProUGUI radiusDisplay;
        [SerializeField] private TextMeshProUGUI heightDisplay;

        [Header("Prism Input Controls (TMP Sharp)")]
        [SerializeField] private GameObject prismControls;
        [SerializeField] private TextMeshProUGUI lengthDisplay;
        [SerializeField] private TextMeshProUGUI widthDisplay;
        [SerializeField] private TextMeshProUGUI prismHeightDisplay;

        [Header("Volume Control (TMP Sharp)")]
        [SerializeField] private GameObject volumeRowContainer;
        [SerializeField] private TextMeshProUGUI volumeDisplay;

        [Header("Feedback & Status (TMP Sharp)")]
        [SerializeField] private TextMeshProUGUI feedbackText;
        [SerializeField] private TextMeshProUGUI footerHintText;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button closeButton;

        // Row Highlight Outlines for Keyboard & Gamepad Selection
        private Outline[] _cylRowOutlines;
        private Outline[] _prismRowOutlines;
        private Outline _volRowOutline;
        private Outline _submitOutline;
        private Outline _closeOutline;

        // Current Input Values
        private float _curRadius = 1f;
        private float _curHeight = 1f;
        private float _curLength = 1f;
        private float _curWidth = 1f;
        private float _curPrismHeight = 1f;
        private float _curVolume = 0f;

        private bool _isOpen = false;
        private PolyAndOlly.UI.InputPromptMode? _lastFooterPromptMode;
        private int _selectedRowIndex = 0;
        private float _stickRepeatTimer = 0f;
        private const float StickRepeatDelay = 0.22f;
        private Coroutine _chargeAnimRoutine;

        public bool IsOpen => _isOpen;
        public int SelectedRowIndex => _selectedRowIndex;
        public float CurrentRadius => _curRadius;
        public float CurrentHeight => _curHeight;
        public float CurrentLength => _curLength;
        public float CurrentWidth => _curWidth;
        public float CurrentPrismHeight => _curPrismHeight;
        public float CurrentVolume => _curVolume;

        // Public getters for tests
        public GameObject PanelRoot => panelRoot;
        public TextMeshProUGUI TitleText => titleText;
        public TextMeshProUGUI VolumeDisplay => volumeDisplay;
        public Button SubmitButton => submitButton;
        public Button CloseButton => closeButton;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureUIBuilt();
            if (panelRoot != null) panelRoot.SetActive(false);
            _isOpen = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_isOpen) return;

            UpdateDynamicFooterHints(false);

            // Kunci posisi pemain setiap frame selama terminal terbuka
            EnforcePlayerLock();

            // Handle dual-player inputs (Keyboard P1 & P2, serta semua Gamepad)
            HandleDualPlayerInput();
        }

        private void UpdateDynamicFooterHints(bool force = false)
        {
            if (footerHintText == null) return;
            PolyAndOlly.UI.InputPromptMode mode = PolyAndOlly.UI.ActiveInputDeviceTracker.GetSharedMenuMode();
            if (!force && _lastFooterPromptMode.HasValue && _lastFooterPromptMode.Value == mode)
            {
                return;
            }
            _lastFooterPromptMode = mode;

            footerHintText.text = mode == PolyAndOlly.UI.InputPromptMode.GamepadOnly
                ? "P1/P2: [D-Pad / L-Stick] Pilih & Ubah   •   [A] Submit   •   [X] Keluar"
                : "P1: [W/S, A/D]  •  P2: [Panah]   •   [Enter] Submit   •   [Esc] Keluar";
        }

        private void EnforcePlayerLock()
        {
            var players = UnityEngine.Object.FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null) continue;
                if (!p.IsMovementLocked) p.IsMovementLocked = true;

                var rb = p.GetComponent<Rigidbody>();
                if (rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    if (rb.linearVelocity.sqrMagnitude > 0.001f || rb.angularVelocity.sqrMagnitude > 0.001f)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
#else
                    if (rb.velocity.sqrMagnitude > 0.001f || rb.angularVelocity.sqrMagnitude > 0.001f)
                    {
                        rb.velocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
#endif
                }
            }
        }

        public void Open(BatteryVolumeChallenge challenge)
        {
            Instance = this;
            EnsureUIBuilt();
            currentChallenge = challenge;
            _isOpen = true;
            _selectedRowIndex = 0;

            if (panelRoot != null) panelRoot.SetActive(true);

            // Reset input values ke default awal yang wajar
            if (currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder)
            {
                _curRadius = 1f;
                _curHeight = 1f;
                _curVolume = 0f;
            }
            else
            {
                _curLength = 1f;
                _curWidth = 1f;
                _curPrismHeight = 1f;
                _curVolume = 0f;
            }

            // Kunci input pergerakan pemain dan bebaskan kursor mouse
            SetPlayersMovementLocked(true);

            UpdateThemeAndTexts();
            UpdateDisplayValues();
            UpdateRowHighlight();
            UpdateDynamicFooterHints(true);

            if (feedbackText != null)
            {
                feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan tentukan volume baterai bulat.";
                feedbackText.color = new Color(0.7f, 0.9f, 1f, 1f);
            }
        }

        public void Close()
        {
            _isOpen = false;
            if (_chargeAnimRoutine != null)
            {
                StopCoroutine(_chargeAnimRoutine);
                _chargeAnimRoutine = null;
            }

            if (panelRoot != null) panelRoot.SetActive(false);
            if (currentChallenge != null) currentChallenge.CloseBatteryUI();

            // Buka kembali kunci pergerakan pemain dan kembalikan kursor ke mode gameplay
            SetPlayersMovementLocked(false);
        }

        private void SetPlayersMovementLocked(bool locked)
        {
            var players = UnityEngine.Object.FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null) continue;
                p.IsMovementLocked = locked;
                var rb = p.GetComponent<Rigidbody>();
                if (rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
#else
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
#endif
                }
            }

            if (locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        #region Input Handling (Dual-Player Keyboard & Gamepad)

        private void HandleDualPlayerInput()
        {
            var kb = Keyboard.current;

            // 1. Check Exit / Cancel:
            // Gamepad: Button West ([X] Xbox / Square PS) atau Button East ([B])
            // Keyboard: Escape, X, E, Backspace
            bool exitTriggered = false;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Backspace))
            {
                exitTriggered = true;
            }
            else if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
            {
                exitTriggered = true;
            }

            foreach (var pad in Gamepad.all)
            {
                if (pad == null) continue;
                if (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)
                {
                    exitTriggered = true;
                    break;
                }
            }

            if (exitTriggered)
            {
                Close();
                return;
            }

            // 2. Vertical Navigation (Up / Down)
            bool up = false;
            bool down = false;

            // Keyboard P1: W / S
            // Keyboard P2: UpArrow / DownArrow
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) up = true;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) down = true;

            if (kb != null)
            {
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) up = true;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) down = true;
            }

            // Gamepad (D-Pad & Left Stick)
            bool stickActive = false;
            foreach (var pad in Gamepad.all)
            {
                if (pad == null) continue;
                if (pad.dpad.up.wasPressedThisFrame) up = true;
                if (pad.dpad.down.wasPressedThisFrame) down = true;

                float stickY = pad.leftStick.y.ReadValue();
                if (Mathf.Abs(stickY) > 0.5f)
                {
                    stickActive = true;
                    if (_stickRepeatTimer <= 0f)
                    {
                        if (stickY > 0.5f) up = true;
                        else if (stickY < -0.5f) down = true;
                        _stickRepeatTimer = StickRepeatDelay;
                    }
                }
            }

            if (!stickActive && _stickRepeatTimer > 0f)
            {
                _stickRepeatTimer = 0f;
            }
            else if (_stickRepeatTimer > 0f)
            {
                _stickRepeatTimer -= Time.unscaledDeltaTime;
            }

            if (up) NavigateVertical(-1);
            else if (down) NavigateVertical(1);

            // 3. Horizontal Navigation / Value Stepping (Left / Right)
            bool left = false;
            bool right = false;
            bool fastStep = false;

            // Shift modifier on keyboard for x10 volume step
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) fastStep = true;
            if (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) fastStep = true;

            // Shoulder / Trigger modifier on Gamepad for x10 volume step
            foreach (var pad in Gamepad.all)
            {
                if (pad == null) continue;
                if (pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
                    pad.leftTrigger.isPressed || pad.rightTrigger.isPressed)
                {
                    fastStep = true;
                    break;
                }
            }

            // Keyboard P1: A / D
            // Keyboard P2: LeftArrow / RightArrow
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) left = true;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) right = true;

            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) left = true;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) right = true;
            }

            // Gamepad (D-Pad & Left Stick)
            foreach (var pad in Gamepad.all)
            {
                if (pad == null) continue;
                if (pad.dpad.left.wasPressedThisFrame) left = true;
                if (pad.dpad.right.wasPressedThisFrame) right = true;

                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.5f)
                {
                    if (_stickRepeatTimer <= 0f)
                    {
                        if (stickX < -0.5f) left = true;
                        else if (stickX > 0.5f) right = true;
                        _stickRepeatTimer = StickRepeatDelay;
                    }
                }
            }

            // Shortcut keys for volume: [ and ] or - and +
            if (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.Minus)) ModifyVolume(fastStep ? -10f : -1f);
            if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.Equals)) ModifyVolume(fastStep ? 10f : 1f);

            if (left) NavigateHorizontal(-1, fastStep);
            else if (right) NavigateHorizontal(1, fastStep);

            // 4. Confirm / Submit
            bool confirm = false;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                confirm = true;
            }
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                confirm = true;
            }

            foreach (var pad in Gamepad.all)
            {
                if (pad == null) continue;
                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    confirm = true;
                    break;
                }
            }

            if (confirm)
            {
                ExecuteCurrentSelection();
            }
        }

        public void NavigateVertical(int delta)
        {
            int maxRows = GetMaxRows();
            _selectedRowIndex = (_selectedRowIndex + delta + maxRows) % maxRows;
            UpdateRowHighlight();
        }

        public void NavigateHorizontal(int delta, bool fastStep = false)
        {
            bool isCyl = currentChallenge == null || currentChallenge.shape == BatteryShape.Cylinder;
            float step = delta * 0.5f;

            if (isCyl)
            {
                switch (_selectedRowIndex)
                {
                    case 0: ModifyRadius(step); break;
                    case 1: ModifyHeight(step); break;
                    case 2: ModifyVolume(delta * (fastStep ? 10f : 1f)); break;
                    case 3: if (delta > 0) { _selectedRowIndex = 4; UpdateRowHighlight(); } break;
                    case 4: if (delta < 0) { _selectedRowIndex = 3; UpdateRowHighlight(); } break;
                }
            }
            else
            {
                switch (_selectedRowIndex)
                {
                    case 0: ModifyLength(step); break;
                    case 1: ModifyWidth(step); break;
                    case 2: ModifyPrismHeight(step); break;
                    case 3: ModifyVolume(delta * (fastStep ? 10f : 1f)); break;
                    case 4: if (delta > 0) { _selectedRowIndex = 5; UpdateRowHighlight(); } break;
                    case 5: if (delta < 0) { _selectedRowIndex = 4; UpdateRowHighlight(); } break;
                }
            }
        }

        public void ExecuteCurrentSelection()
        {
            int maxRows = GetMaxRows();
            int closeRowIndex = maxRows - 1;

            if (_selectedRowIndex == closeRowIndex)
            {
                Close();
            }
            else
            {
                Submit();
            }
        }

        private int GetMaxRows()
        {
            bool isCyl = currentChallenge == null || currentChallenge.shape == BatteryShape.Cylinder;
            // Cyl: 0=Radius, 1=Height, 2=Volume, 3=Submit, 4=Close (Total 5)
            // Prism: 0=Length, 1=Width, 2=Height, 3=Volume, 4=Submit, 5=Close (Total 6)
            return isCyl ? 5 : 6;
        }

        public void SelectRow(int index)
        {
            _selectedRowIndex = Mathf.Clamp(index, 0, GetMaxRows() - 1);
            UpdateRowHighlight();
        }

        private void UpdateRowHighlight()
        {
            bool isCyl = currentChallenge == null || currentChallenge.shape == BatteryShape.Cylinder;
            Color highlightColor = new Color(1f, 0.85f, 0.1f, 1f); // Glowing Yellow / Amber
            Color normalColor = new Color(0.12f, 0.38f, 0.58f, 0.45f);

            Outline[] currentOutlines = isCyl ? _cylRowOutlines : _prismRowOutlines;
            if (currentOutlines != null)
            {
                for (int i = 0; i < currentOutlines.Length; i++)
                {
                    if (currentOutlines[i] == null) continue;
                    bool active = (_selectedRowIndex == i);
                    currentOutlines[i].effectColor = active ? highlightColor : normalColor;
                    currentOutlines[i].effectDistance = active ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
                }
            }

            // Volume Row Outline (Row index: 2 for Cyl, 3 for Prism)
            int volRowIdx = isCyl ? 2 : 3;
            if (_volRowOutline != null)
            {
                bool active = (_selectedRowIndex == volRowIdx);
                _volRowOutline.effectColor = active ? highlightColor : normalColor;
                _volRowOutline.effectDistance = active ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
            }

            // Submit Button (Row index: 3 for Cyl, 4 for Prism)
            int submitRowIdx = isCyl ? 3 : 4;
            if (_submitOutline != null)
            {
                bool active = (_selectedRowIndex == submitRowIdx);
                _submitOutline.effectColor = active ? highlightColor : new Color(1f, 1f, 1f, 0.7f);
                _submitOutline.effectDistance = active ? new Vector2(3.5f, -3.5f) : new Vector2(1.5f, -1.5f);
            }

            // Close Button (Row index: 4 for Cyl, 5 for Prism)
            int closeRowIdx = isCyl ? 4 : 5;
            if (_closeOutline != null)
            {
                bool active = (_selectedRowIndex == closeRowIdx);
                _closeOutline.effectColor = active ? highlightColor : new Color(0.8f, 0.8f, 0.8f, 0.5f);
                _closeOutline.effectDistance = active ? new Vector2(3.5f, -3.5f) : new Vector2(1.5f, -1.5f);
            }
        }

        #endregion

        #region Theme & Texts

        private void UpdateThemeAndTexts()
        {
            bool isCylinder = currentChallenge == null || currentChallenge.shape == BatteryShape.Cylinder;
            Color themeColor = isCylinder ? new Color(0f, 0.9f, 1f, 1f) : new Color(1f, 0.75f, 0.15f, 1f);

            if (titleText != null)
            {
                titleText.text = isCylinder ? "TERMINAL DAYA: BATERAI TABUNG (CYLINDER)" : "TERMINAL DAYA: BATERAI PRISMA (BALOK)";
                titleText.color = themeColor;
            }

            if (subtitleText != null)
            {
                subtitleText.text = isCylinder
                    ? "Pembangkit Daya Reaktor Alpha • Formula Silinder Berporos (Bilangan Bulat)"
                    : "Pembangkit Daya Reaktor Beta • Formula Prisma Segiempat / Balok";
            }

            if (modalBorder != null)
            {
                modalBorder.color = themeColor;
            }

            if (shapeSymbolText != null)
            {
                shapeSymbolText.text = isCylinder ? "TABUNG" : "PRISMA";
                shapeSymbolText.color = themeColor;
            }

            if (formulaText != null)
            {
                formulaText.text = isCylinder
                    ? "<b>Rumus Volume:</b>  V = π × r² × t   <i>(Konstanta π ≈ 3.14)</i>"
                    : "<b>Rumus Volume:</b>  V = p × l × t   <i>(Panjang × Lebar × Tinggi)</i>";
            }

            if (clueText != null)
            {
                clueText.text = isCylinder
                    ? "<i>Petunjuk: r = 5 m, t = 4 m  •  V = 3.14 × 25 × 4 = 314 m³ (Amati papan Battery1_Sign!)</i>"
                    : "<i>Petunjuk: Amati dimensi pada papan data 'Battery2_Sign' di samping stasiun!</i>";
            }

            if (cylinderControls != null) cylinderControls.SetActive(isCylinder);
            if (prismControls != null) prismControls.SetActive(!isCylinder);

            // Posisikan Volume Row secara pas di bawah masing-masing kontrol
            if (volumeRowContainer != null)
            {
                var rt = volumeRowContainer.GetComponent<RectTransform>();
                rt.anchoredPosition = isCylinder ? new Vector2(0f, -305f) : new Vector2(0f, -345f);
            }

            if (feedbackText != null)
            {
                var rt = feedbackText.GetComponent<RectTransform>();
                rt.anchoredPosition = isCylinder ? new Vector2(0f, -360f) : new Vector2(0f, -395f);
            }
        }

        private void UpdateDisplayValues()
        {
            if (radiusDisplay != null) radiusDisplay.text = _curRadius.ToString("F1") + " m";
            if (heightDisplay != null) heightDisplay.text = _curHeight.ToString("F1") + " m";

            if (lengthDisplay != null) lengthDisplay.text = _curLength.ToString("F1") + " m";
            if (widthDisplay != null) widthDisplay.text = _curWidth.ToString("F1") + " m";
            if (prismHeightDisplay != null) prismHeightDisplay.text = _curPrismHeight.ToString("F1") + " m";

            // Format volume selalu bilangan bulat murni tanpa koma
            if (volumeDisplay != null) volumeDisplay.text = Mathf.RoundToInt(_curVolume).ToString() + " m³";
        }

        public void ModifyRadius(float delta)
        {
            _curRadius = Mathf.Clamp(_curRadius + delta, 0.5f, 20f);
            UpdateDisplayValues();
        }

        public void ModifyHeight(float delta)
        {
            _curHeight = Mathf.Clamp(_curHeight + delta, 0.5f, 20f);
            UpdateDisplayValues();
        }

        public void ModifyLength(float delta)
        {
            _curLength = Mathf.Clamp(_curLength + delta, 0.5f, 20f);
            UpdateDisplayValues();
        }

        public void ModifyWidth(float delta)
        {
            _curWidth = Mathf.Clamp(_curWidth + delta, 0.5f, 20f);
            UpdateDisplayValues();
        }

        public void ModifyPrismHeight(float delta)
        {
            _curPrismHeight = Mathf.Clamp(_curPrismHeight + delta, 0.5f, 20f);
            UpdateDisplayValues();
        }

        public void ModifyVolume(float delta)
        {
            _curVolume = Mathf.Clamp(Mathf.Round(_curVolume + delta), 0f, 1000f);
            UpdateDisplayValues();
        }

        public void SetInputValuesDirect(float v1, float v2, float v3, float vol)
        {
            if (currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder)
            {
                _curRadius = v1;
                _curHeight = v2;
                _curVolume = Mathf.Round(vol);
            }
            else
            {
                _curLength = v1;
                _curWidth = v2;
                _curPrismHeight = v3;
                _curVolume = Mathf.Round(vol);
            }
            UpdateDisplayValues();
        }

        public void Submit()
        {
            if (currentChallenge == null) return;

            bool isCyl = currentChallenge.shape == BatteryShape.Cylinder;
            bool ok = isCyl
                ? currentChallenge.SubmitAnswer(_curRadius, _curHeight, 0f, _curVolume)
                : currentChallenge.SubmitAnswer(_curLength, _curWidth, _curPrismHeight, _curVolume);

            if (ok)
            {
                if (feedbackText != null)
                {
                    feedbackText.text = "<color=#1B7A34><b>SUKSES! Perhitungan Baterai Benar! Reaktor Menyala...</b></color>";
                }
                if (_chargeAnimRoutine != null) StopCoroutine(_chargeAnimRoutine);
                _chargeAnimRoutine = StartCoroutine(AnimateSuccessAndClose());
            }
            else
            {
                if (feedbackText != null)
                {
                    feedbackText.text = "<color=#B81D24><b>GAGAL! Nilai dimensi atau hasil volume belum tepat. Cek kembali papan petunjuk!</b></color>";
                }
            }
        }

        private IEnumerator AnimateSuccessAndClose()
        {
            yield return new WaitForSeconds(1.2f);
            Close();
        }

        #endregion

        #region Procedural UI Builder

        /// <summary>
        /// Membangun struktur Canvas uGUI + TextMeshPro lengkap secara prosedural.
        /// Menggunakan SDF TextMeshPro untuk tampilan tajam tanpa buram dan ColorBlock hover pada tombol.
        /// </summary>
        public void EnsureUIBuilt()
        {
            if (panelRoot != null) return;

            // 1. Buat / Ambil Canvas langsung pada GameObject ini atau induknya
            Canvas canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 95;

                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                gameObject.AddComponent<GraphicRaycaster>();
            }

            // Ensure EventSystem exists for UI button hovering and clicking
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            // 2. Panel Dim Overlay (child langsung dari transform BatteryTerminalUI)
            var dimGo = new GameObject("DimOverlay", typeof(RectTransform), typeof(Image));
            dimGo.transform.SetParent(transform, false);
            var dimRt = dimGo.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.sizeDelta = Vector2.zero;
            var dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.72f);
            dimImg.raycastTarget = true;
            panelRoot = dimGo;

            // 3. Modal Dialog Window
            var modalGo = new GameObject("ModalDialog", typeof(RectTransform), typeof(Image), typeof(Outline));
            modalGo.transform.SetParent(dimGo.transform, false);
            var modalRt = modalGo.GetComponent<RectTransform>();
            modalRt.sizeDelta = new Vector2(700f, 550f);
            modalRt.anchoredPosition = Vector2.zero;

            modalBackground = modalGo.GetComponent<Image>();
            Sprite paperKraft = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_paper_kraft");
            if (paperKraft != null)
            {
                modalBackground.sprite = paperKraft;
                modalBackground.color = new Color(0.95f, 0.92f, 0.88f, 0.98f);
            }
            else
            {
                modalBackground.color = new Color(0.18f, 0.13f, 0.10f, 0.97f);
            }

            var outline = modalGo.GetComponent<Outline>();
            outline.effectColor = new Color(0.96f, 0.78f, 0.24f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);
            modalBorder = modalBackground;

            // Header Title (TMP Sharp)
            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(modalGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -16f);
            titleRt.sizeDelta = new Vector2(-40f, 38f);
            titleText = titleGo.GetComponent<TextMeshProUGUI>();
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.text = "TERMINAL DAYA: BATERAI GEOMETRI";

            // Subtitle (TMP Sharp)
            var subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(modalGo.transform, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 1f);
            subRt.anchorMax = new Vector2(1f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -54f);
            subRt.sizeDelta = new Vector2(-40f, 26f);
            subtitleText = subGo.GetComponent<TextMeshProUGUI>();
            subtitleText.fontSize = 13.5f;
            subtitleText.color = new Color(0.75f, 0.85f, 0.95f, 0.85f);
            subtitleText.alignment = TextAlignmentOptions.Center;
            subtitleText.textWrappingMode = TextWrappingModes.NoWrap;
            subtitleText.text = "Sistem Pengisian Daya Reaktor • Masukkan Parameter Geometri";

            // Blueprint Box
            var bpGo = new GameObject("BlueprintCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            bpGo.transform.SetParent(modalGo.transform, false);
            var bpRt = bpGo.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.5f, 1f);
            bpRt.anchorMax = new Vector2(0.5f, 1f);
            bpRt.pivot = new Vector2(0.5f, 1f);
            bpRt.anchoredPosition = new Vector2(0f, -82f);
            bpRt.sizeDelta = new Vector2(650f, 100f);
            var bpImg = bpGo.GetComponent<Image>();
            bpImg.color = new Color(0.02f, 0.12f, 0.22f, 0.85f);
            var bpOutline = bpGo.GetComponent<Outline>();
            bpOutline.effectColor = new Color(0f, 0.7f, 0.9f, 0.5f);
            blueprintContainer = bpGo;

            // Shape Symbol (TMP Sharp)
            var symGo = new GameObject("ShapeSymbol", typeof(RectTransform), typeof(TextMeshProUGUI));
            symGo.transform.SetParent(bpGo.transform, false);
            var symRt = symGo.GetComponent<RectTransform>();
            symRt.anchorMin = new Vector2(0f, 0.5f);
            symRt.anchorMax = new Vector2(0f, 0.5f);
            symRt.pivot = new Vector2(0f, 0.5f);
            symRt.anchoredPosition = new Vector2(15f, 0f);
            symRt.sizeDelta = new Vector2(110f, 70f);
            shapeSymbolText = symGo.GetComponent<TextMeshProUGUI>();
            shapeSymbolText.fontSize = 20;
            shapeSymbolText.fontStyle = FontStyles.Bold;
            shapeSymbolText.alignment = TextAlignmentOptions.Center;
            shapeSymbolText.text = "TABUNG";

            // Formula Text (TMP Sharp)
            var fGo = new GameObject("FormulaText", typeof(RectTransform), typeof(TextMeshProUGUI));
            fGo.transform.SetParent(bpGo.transform, false);
            var fRt = fGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 1f);
            fRt.anchorMax = new Vector2(1f, 1f);
            fRt.pivot = new Vector2(0.5f, 1f);
            fRt.anchoredPosition = new Vector2(40f, -12f);
            fRt.sizeDelta = new Vector2(-140f, 38f);
            formulaText = fGo.GetComponent<TextMeshProUGUI>();
            formulaText.fontSize = 15;
            formulaText.color = Color.white;
            formulaText.alignment = TextAlignmentOptions.MidlineLeft;
            formulaText.text = "Rumus Volume: V = π × r² × t (π ≈ 3.14)";

            // Clue Text (TMP Sharp)
            var clueGo = new GameObject("ClueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            clueGo.transform.SetParent(bpGo.transform, false);
            var clueRt = clueGo.GetComponent<RectTransform>();
            clueRt.anchorMin = new Vector2(0f, 0f);
            clueRt.anchorMax = new Vector2(1f, 0f);
            clueRt.pivot = new Vector2(0.5f, 0f);
            clueRt.anchoredPosition = new Vector2(40f, 12f);
            clueRt.sizeDelta = new Vector2(-140f, 28f);
            clueText = clueGo.GetComponent<TextMeshProUGUI>();
            clueText.fontSize = 13;
            clueText.color = new Color(1f, 0.85f, 0.4f, 0.9f);
            clueText.alignment = TextAlignmentOptions.MidlineLeft;
            clueText.text = "Petunjuk: Periksa papan stasiun di sebelah baterai!";

            // 4. Cylinder Controls Container
            cylinderControls = new GameObject("CylinderControls", typeof(RectTransform));
            cylinderControls.transform.SetParent(modalGo.transform, false);
            var cylRt = cylinderControls.GetComponent<RectTransform>();
            cylRt.anchorMin = new Vector2(0.5f, 1f);
            cylRt.anchorMax = new Vector2(0.5f, 1f);
            cylRt.pivot = new Vector2(0.5f, 1f);
            cylRt.anchoredPosition = new Vector2(0f, -195f);
            cylRt.sizeDelta = new Vector2(650f, 95f);

            _cylRowOutlines = new Outline[2];
            radiusDisplay = CreateStepperRow("RowRadius", cylinderControls.transform, 0f, 0, "Jari-jari Alas (r):", () => ModifyRadius(-0.5f), () => ModifyRadius(0.5f), out _cylRowOutlines[0]);
            heightDisplay = CreateStepperRow("RowHeight", cylinderControls.transform, -48f, 1, "Tinggi Tabung (t):", () => ModifyHeight(-0.5f), () => ModifyHeight(0.5f), out _cylRowOutlines[1]);

            // 5. Prism Controls Container
            prismControls = new GameObject("PrismControls", typeof(RectTransform));
            prismControls.transform.SetParent(modalGo.transform, false);
            var prismRt = prismControls.GetComponent<RectTransform>();
            prismRt.anchorMin = new Vector2(0.5f, 1f);
            prismRt.anchorMax = new Vector2(0.5f, 1f);
            prismRt.pivot = new Vector2(0.5f, 1f);
            prismRt.anchoredPosition = new Vector2(0f, -195f);
            prismRt.sizeDelta = new Vector2(650f, 135f);

            _prismRowOutlines = new Outline[3];
            lengthDisplay = CreateStepperRow("RowLength", prismControls.transform, 0f, 0, "Panjang Balok (p):", () => ModifyLength(-0.5f), () => ModifyLength(0.5f), out _prismRowOutlines[0]);
            widthDisplay = CreateStepperRow("RowWidth", prismControls.transform, -44f, 1, "Lebar Balok (l):", () => ModifyWidth(-0.5f), () => ModifyWidth(0.5f), out _prismRowOutlines[1]);
            prismHeightDisplay = CreateStepperRow("RowPrismHeight", prismControls.transform, -88f, 2, "Tinggi Balok (t):", () => ModifyPrismHeight(-0.5f), () => ModifyPrismHeight(0.5f), out _prismRowOutlines[2]);

            // 6. Volume Stepper Row (Universal with quick step buttons: -50, -10, -1, +1, +10, +50)
            volumeRowContainer = new GameObject("RowVolume", typeof(RectTransform), typeof(Image), typeof(Outline));
            volumeRowContainer.transform.SetParent(modalGo.transform, false);
            var volRt = volumeRowContainer.GetComponent<RectTransform>();
            volRt.anchorMin = new Vector2(0.5f, 1f);
            volRt.anchorMax = new Vector2(0.5f, 1f);
            volRt.pivot = new Vector2(0.5f, 1f);
            volRt.anchoredPosition = new Vector2(0f, -305f);
            volRt.sizeDelta = new Vector2(650f, 44f);
            volumeRowContainer.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.15f, 0.6f);
            _volRowOutline = volumeRowContainer.GetComponent<Outline>();
            _volRowOutline.effectColor = new Color(0.12f, 0.38f, 0.58f, 0.45f);
            _volRowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var volLbl = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            volLbl.transform.SetParent(volumeRowContainer.transform, false);
            var vLblRt = volLbl.GetComponent<RectTransform>();
            vLblRt.anchorMin = new Vector2(0f, 0.5f);
            vLblRt.anchorMax = new Vector2(0f, 0.5f);
            vLblRt.pivot = new Vector2(0f, 0.5f);
            vLblRt.anchoredPosition = new Vector2(12f, 0f);
            vLblRt.sizeDelta = new Vector2(160f, 32f);
            var vTxt = volLbl.GetComponent<TextMeshProUGUI>();
            vTxt.fontSize = 15;
            vTxt.fontStyle = FontStyles.Bold;
            vTxt.alignment = TextAlignmentOptions.MidlineLeft;
            vTxt.color = Color.white;
            vTxt.text = "Hasil Volume (V):";

            // Quick Step Buttons Left (-50, -10, -1)
            CreateSmallButton("Sub50", volumeRowContainer.transform, new Vector2(195f, 0f), new Vector2(38f, 32f), "-50", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(-50f); });
            CreateSmallButton("Sub10", volumeRowContainer.transform, new Vector2(240f, 0f), new Vector2(38f, 32f), "-10", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(-10f); });
            CreateSmallButton("Sub1", volumeRowContainer.transform, new Vector2(285f, 0f), new Vector2(36f, 32f), "-1", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(-1f); });

            // Value Display Box
            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(volumeRowContainer.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(385f, 0f);
            vbRt.sizeDelta = new Vector2(130f, 36f);
            valBox.GetComponent<Image>().color = new Color(0.08f, 0.16f, 0.28f, 0.95f);
            valBox.GetComponent<Outline>().effectColor = new Color(0f, 0.85f, 1f, 0.6f);

            var valTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            valTextGo.transform.SetParent(valBox.transform, false);
            var vtRt = valTextGo.GetComponent<RectTransform>();
            vtRt.anchorMin = Vector2.zero;
            vtRt.anchorMax = Vector2.one;
            vtRt.sizeDelta = Vector2.zero;
            volumeDisplay = valTextGo.GetComponent<TextMeshProUGUI>();
            volumeDisplay.fontSize = 17.5f;
            volumeDisplay.fontStyle = FontStyles.Bold;
            volumeDisplay.alignment = TextAlignmentOptions.Center;
            volumeDisplay.color = new Color(0.3f, 1f, 0.6f, 1f);
            volumeDisplay.text = "0 m³";

            // Quick Step Buttons Right (+1, +10, +50)
            CreateSmallButton("Add1", volumeRowContainer.transform, new Vector2(485f, 0f), new Vector2(36f, 32f), "+1", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(1f); });
            CreateSmallButton("Add10", volumeRowContainer.transform, new Vector2(530f, 0f), new Vector2(38f, 32f), "+10", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(10f); });
            CreateSmallButton("Add50", volumeRowContainer.transform, new Vector2(575f, 0f), new Vector2(38f, 32f), "+50", () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(50f); });

            // 7. Feedback Alert Text (TMP Sharp)
            var fbGo = new GameObject("FeedbackText", typeof(RectTransform), typeof(TextMeshProUGUI));
            fbGo.transform.SetParent(modalGo.transform, false);
            var fbRt = fbGo.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.5f, 1f);
            fbRt.anchorMax = new Vector2(0.5f, 1f);
            fbRt.pivot = new Vector2(0.5f, 1f);
            fbRt.anchoredPosition = new Vector2(0f, -360f);
            fbRt.sizeDelta = new Vector2(650f, 42f);
            feedbackText = fbGo.GetComponent<TextMeshProUGUI>();
            feedbackText.fontSize = 14;
            feedbackText.alignment = TextAlignmentOptions.Center;
            feedbackText.color = Color.white;
            feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan tentukan volume baterai bulat.";

            // 8. Action Buttons Row (Submit & Close) with Unified Storybook Craft Buttons
            submitButton = CreateActionButton("BtnSubmit", modalGo.transform, new Vector2(-120f, 52f), "ISI DAYA BATERAI",
                PolyAndOlly.UI.PromptColorVariant.Green, Submit, out _submitOutline);

            closeButton = CreateActionButton("BtnClose", modalGo.transform, new Vector2(160f, 52f), "BATAL / KELUAR",
                PolyAndOlly.UI.PromptColorVariant.Crimson, Close, out _closeOutline);

            // 9. Navigation Footer Hints (TMP Sharp)
            var footerGo = new GameObject("FooterHintText", typeof(RectTransform), typeof(TextMeshProUGUI));
            footerGo.transform.SetParent(modalGo.transform, false);
            var footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.anchoredPosition = new Vector2(0f, 12f);
            footerRt.sizeDelta = new Vector2(-30f, 26f);
            footerHintText = footerGo.GetComponent<TextMeshProUGUI>();
            footerHintText.fontSize = 12;
            footerHintText.alignment = TextAlignmentOptions.Center;
            footerHintText.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;
            UpdateDynamicFooterHints(true);

            // Pastikan kondisi awal selalu non-aktif / tertutup
            if (cylinderControls != null) cylinderControls.SetActive(false);
            if (prismControls != null) prismControls.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            _isOpen = false;
        }

        private TextMeshProUGUI CreateStepperRow(string name, Transform parent, float yOffset, int rowIndex, string label, Action onSub, Action onAdd, out Outline rowOutline)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            row.transform.SetParent(parent, false);
            var rRt = row.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 1f);
            rRt.anchoredPosition = new Vector2(0f, yOffset);
            rRt.sizeDelta = new Vector2(650f, 40f);

            row.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.15f, 0.55f);
            rowOutline = row.GetComponent<Outline>();
            rowOutline.effectColor = new Color(0.12f, 0.38f, 0.58f, 0.45f);
            rowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(row.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0.5f);
            lRt.anchorMax = new Vector2(0f, 0.5f);
            lRt.pivot = new Vector2(0f, 0.5f);
            lRt.anchoredPosition = new Vector2(12f, 0f);
            lRt.sizeDelta = new Vector2(250f, 30f);
            var t = lblGo.GetComponent<TextMeshProUGUI>();
            t.fontSize = 15;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = label;

            CreateSmallButton("Sub", row.transform, new Vector2(285f, 0f), new Vector2(40f, 32f), "-", () => { SelectRow(rowIndex); onSub?.Invoke(); });

            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(row.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(385f, 0f);
            vbRt.sizeDelta = new Vector2(130f, 32f);
            valBox.GetComponent<Image>().color = new Color(0.08f, 0.16f, 0.28f, 0.95f);
            valBox.GetComponent<Outline>().effectColor = new Color(0f, 0.85f, 1f, 0.5f);

            var valTxt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            valTxt.transform.SetParent(valBox.transform, false);
            var vtRt = valTxt.GetComponent<RectTransform>();
            vtRt.anchorMin = Vector2.zero;
            vtRt.anchorMax = Vector2.one;
            vtRt.sizeDelta = Vector2.zero;
            var vt = valTxt.GetComponent<TextMeshProUGUI>();
            vt.fontSize = 16;
            vt.fontStyle = FontStyles.Bold;
            vt.alignment = TextAlignmentOptions.Center;
            vt.color = Color.white;
            vt.text = "1.0 m";

            CreateSmallButton("Add", row.transform, new Vector2(485f, 0f), new Vector2(40f, 32f), "+", () => { SelectRow(rowIndex); onAdd?.Invoke(); });
            return vt;
        }

        private Button CreateSmallButton(string name, Transform parent, Vector2 pos, Vector2 size, string text, Action onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            btnGo.transform.SetParent(parent, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = pos;
            bRt.sizeDelta = size;

            var img = btnGo.GetComponent<Image>();
            var btn = btnGo.GetComponent<Button>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplyCraftButtonVisual(img, btn, PolyAndOlly.UI.PromptColorVariant.Cobalt);

            btn.onClick.AddListener(() => onClick?.Invoke());

            var outl = btnGo.GetComponent<Outline>();
            outl.effectColor = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream * 0.45f;
            outl.effectDistance = new Vector2(1f, -1f);
            outl.enabled = (img.sprite == null);

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(btnGo.transform, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            var t = tGo.GetComponent<TextMeshProUGUI>();
            t.fontSize = 15;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;
            t.text = text;

            return btn;
        }

        private Button CreateActionButton(string name, Transform parent, Vector2 pos, string text, PolyAndOlly.UI.PromptColorVariant variant, Action onClick, out Outline buttonOutline)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            btnGo.transform.SetParent(parent, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = pos;
            bRt.sizeDelta = new Vector2(246f, 52f);

            var img = btnGo.GetComponent<Image>();
            var btn = btnGo.GetComponent<Button>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplyCraftButtonVisual(img, btn, variant);

            buttonOutline = btnGo.GetComponent<Outline>();
            buttonOutline.effectColor = PolyAndOlly.UI.TearawayHudThemeHelper.SunflowerGold;
            buttonOutline.effectDistance = new Vector2(2f, -2f);
            buttonOutline.enabled = false;

            btn.onClick.AddListener(() => onClick?.Invoke());

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(btnGo.transform, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            var t = tGo.GetComponent<TextMeshProUGUI>();
            t.fontSize = 16f;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;
            t.text = text;

            return btn;
        }

        #endregion
    }
}
