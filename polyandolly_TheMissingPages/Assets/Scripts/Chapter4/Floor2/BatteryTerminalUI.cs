using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Antarmuka Sci-Fi Terminal HUD modern (Unity uGUI) untuk tantangan Baterai Tabung (Cylinder)
    /// dan Baterai Prisma (Balok). Menggantikan OnGUI lama dengan visual holografis,
    /// blueprint diagram geometri, kontrol stepper digital ramah gamepad/keyboard,
    /// navigasi bersama Player 1 & 2, tombol keluar Gamepad [X], serta kunci gerak pemain total saat beroperasi.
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

        [Header("Header Text")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;

        [Header("Blueprint & Formula")]
        [SerializeField] private GameObject blueprintContainer;
        [SerializeField] private Text shapeSymbolText;
        [SerializeField] private Text formulaText;
        [SerializeField] private Text clueText;

        [Header("Cylinder Input Controls")]
        [SerializeField] private GameObject cylinderControls;
        [SerializeField] private Text radiusDisplay;
        [SerializeField] private Text heightDisplay;

        [Header("Prism Input Controls")]
        [SerializeField] private GameObject prismControls;
        [SerializeField] private Text lengthDisplay;
        [SerializeField] private Text widthDisplay;
        [SerializeField] private Text prismHeightDisplay;

        [Header("Volume Control")]
        [SerializeField] private GameObject volumeRowContainer;
        [SerializeField] private Text volumeDisplay;

        [Header("Feedback & Status")]
        [SerializeField] private Text feedbackText;
        [SerializeField] private Text footerHintText;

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

        private void Awake()
        {
            Instance = this;
            EnsureUIBuilt();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Kunci posisi pemain setiap frame selama terminal terbuka
            EnforcePlayerLock();

            // Handle dual-player inputs (Keyboard P1 & P2, serta semua Gamepad)
            HandleDualPlayerInput();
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
                if (rb != null && (rb.linearVelocity.sqrMagnitude > 0.001f || rb.angularVelocity.sqrMagnitude > 0.001f))
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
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

            if (feedbackText != null)
            {
                feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan tentukan volume baterai.";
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
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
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
            int submitRowIndex = maxRows - 2;

            if (_selectedRowIndex == closeRowIndex)
            {
                Close();
            }
            else
            {
                // Menekan Confirm pada stepper atau tombol Submit akan langsung menguji jawaban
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
                    ? "Pembangkit Daya Reaktor Alpha • Formula Silinder Berporos"
                    : "Pembangkit Daya Reaktor Beta • Formula Prisma Segiempat / Balok";
            }

            if (modalBorder != null)
            {
                modalBorder.color = themeColor;
            }

            if (shapeSymbolText != null)
            {
                shapeSymbolText.text = isCylinder ? "⌸ TABUNG" : "⬢ PRISMA";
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
                    ? "<i>Petunjuk: Amati papan data 'Battery1_Sign' di samping stasiun!</i>"
                    : "<i>Petunjuk: Amati papan data 'Battery2_Sign' di samping stasiun!</i>";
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

            if (volumeDisplay != null) volumeDisplay.text = _curVolume.ToString("F1") + " m³";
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
            _curVolume = Mathf.Clamp(_curVolume + delta, 0f, 500f);
            // Bulatkan ke 1 tempat desimal
            _curVolume = Mathf.Round(_curVolume * 10f) / 10f;
            UpdateDisplayValues();
        }

        public void SetInputValuesDirect(float v1, float v2, float v3, float vol)
        {
            if (currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder)
            {
                _curRadius = v1;
                _curHeight = v2;
                _curVolume = vol;
            }
            else
            {
                _curLength = v1;
                _curWidth = v2;
                _curPrismHeight = v3;
                _curVolume = vol;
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
                    feedbackText.text = "<color=#00ff88><b>✔ SUKSES! Perhitungan Baterai Benar! Reaktor Menyala...</b></color>";
                }
                if (_chargeAnimRoutine != null) StopCoroutine(_chargeAnimRoutine);
                _chargeAnimRoutine = StartCoroutine(AnimateSuccessAndClose());
            }
            else
            {
                if (feedbackText != null)
                {
                    feedbackText.text = "<color=#ff4444><b>⚠ GAGAL! Nilai dimensi atau hasil volume belum tepat. Cek kembali papan petunjuk!</b></color>";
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
        /// Membangun struktur Canvas uGUI lengkap secara prosedural jika belum dibuat via Inspector/Prefab.
        /// Menghapus sepenuhnya meteran persentase baterai lama dan menyiapkan layout kompak bernavigasi.
        /// </summary>
        public void EnsureUIBuilt()
        {
            if (panelRoot != null) return;

            // 1. Buat / Ambil Canvas
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                var canvasGo = new GameObject("BatteryTerminalCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 95;

                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                transform.SetParent(canvasGo.transform, false);
            }

            // Default Font
            Font defFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (defFont == null) defFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 2. Panel Dim Overlay
            var dimGo = new GameObject("DimOverlay", typeof(RectTransform), typeof(Image));
            dimGo.transform.SetParent(canvas.transform, false);
            var dimRt = dimGo.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.sizeDelta = Vector2.zero;
            var dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.72f);
            dimImg.raycastTarget = true;
            panelRoot = dimGo;

            // 3. Modal Dialog Window (Tinggi lebih ramping tanpa persentase baterai)
            var modalGo = new GameObject("ModalDialog", typeof(RectTransform), typeof(Image), typeof(Outline));
            modalGo.transform.SetParent(dimGo.transform, false);
            var modalRt = modalGo.GetComponent<RectTransform>();
            modalRt.sizeDelta = new Vector2(680f, 540f);
            modalRt.anchoredPosition = Vector2.zero;

            modalBackground = modalGo.GetComponent<Image>();
            modalBackground.color = new Color(0.04f, 0.08f, 0.14f, 0.96f);

            var outline = modalGo.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0.85f, 1f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            modalBorder = modalBackground;

            // Header Title
            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(modalGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -18f);
            titleRt.sizeDelta = new Vector2(-40f, 36f);
            titleText = titleGo.GetComponent<Text>();
            titleText.font = defFont;
            titleText.fontSize = 21;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.text = "TERMINAL DAYA: BATERAI GEOMETRI";

            // Subtitle
            var subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(modalGo.transform, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 1f);
            subRt.anchorMax = new Vector2(1f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -54f);
            subRt.sizeDelta = new Vector2(-40f, 24f);
            subtitleText = subGo.GetComponent<Text>();
            subtitleText.font = defFont;
            subtitleText.fontSize = 13;
            subtitleText.color = new Color(0.75f, 0.85f, 0.95f, 0.85f);
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.text = "Sistem Pengisian Daya Reaktor • Masukkan Parameter Geometri";

            // Blueprint Box
            var bpGo = new GameObject("BlueprintCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            bpGo.transform.SetParent(modalGo.transform, false);
            var bpRt = bpGo.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.5f, 1f);
            bpRt.anchorMax = new Vector2(0.5f, 1f);
            bpRt.pivot = new Vector2(0.5f, 1f);
            bpRt.anchoredPosition = new Vector2(0f, -82f);
            bpRt.sizeDelta = new Vector2(630f, 100f);
            var bpImg = bpGo.GetComponent<Image>();
            bpImg.color = new Color(0.02f, 0.12f, 0.22f, 0.85f);
            var bpOutline = bpGo.GetComponent<Outline>();
            bpOutline.effectColor = new Color(0f, 0.7f, 0.9f, 0.5f);
            blueprintContainer = bpGo;

            // Shape Symbol
            var symGo = new GameObject("ShapeSymbol", typeof(RectTransform), typeof(Text));
            symGo.transform.SetParent(bpGo.transform, false);
            var symRt = symGo.GetComponent<RectTransform>();
            symRt.anchorMin = new Vector2(0f, 0.5f);
            symRt.anchorMax = new Vector2(0f, 0.5f);
            symRt.pivot = new Vector2(0f, 0.5f);
            symRt.anchoredPosition = new Vector2(15f, 0f);
            symRt.sizeDelta = new Vector2(110f, 70f);
            shapeSymbolText = symGo.GetComponent<Text>();
            shapeSymbolText.font = defFont;
            shapeSymbolText.fontSize = 20;
            shapeSymbolText.fontStyle = FontStyle.Bold;
            shapeSymbolText.alignment = TextAnchor.MiddleCenter;
            shapeSymbolText.text = "⌸ TABUNG";

            // Formula Text
            var fGo = new GameObject("FormulaText", typeof(RectTransform), typeof(Text));
            fGo.transform.SetParent(bpGo.transform, false);
            var fRt = fGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 1f);
            fRt.anchorMax = new Vector2(1f, 1f);
            fRt.pivot = new Vector2(0.5f, 1f);
            fRt.anchoredPosition = new Vector2(40f, -12f);
            fRt.sizeDelta = new Vector2(-140f, 38f);
            formulaText = fGo.GetComponent<Text>();
            formulaText.font = defFont;
            formulaText.fontSize = 15;
            formulaText.color = Color.white;
            formulaText.alignment = TextAnchor.MiddleLeft;
            formulaText.text = "Rumus Volume: V = π × r² × t (π ≈ 3.14)";

            // Clue Text
            var clueGo = new GameObject("ClueText", typeof(RectTransform), typeof(Text));
            clueGo.transform.SetParent(bpGo.transform, false);
            var clueRt = clueGo.GetComponent<RectTransform>();
            clueRt.anchorMin = new Vector2(0f, 0f);
            clueRt.anchorMax = new Vector2(1f, 0f);
            clueRt.pivot = new Vector2(0.5f, 0f);
            clueRt.anchoredPosition = new Vector2(40f, 12f);
            clueRt.sizeDelta = new Vector2(-140f, 28f);
            clueText = clueGo.GetComponent<Text>();
            clueText.font = defFont;
            clueText.fontSize = 13;
            clueText.color = new Color(1f, 0.85f, 0.4f, 0.9f);
            clueText.alignment = TextAnchor.MiddleLeft;
            clueText.text = "Petunjuk: Periksa papan stasiun di sebelah baterai!";

            // 4. Cylinder Controls Container
            cylinderControls = new GameObject("CylinderControls", typeof(RectTransform));
            cylinderControls.transform.SetParent(modalGo.transform, false);
            var cylRt = cylinderControls.GetComponent<RectTransform>();
            cylRt.anchorMin = new Vector2(0.5f, 1f);
            cylRt.anchorMax = new Vector2(0.5f, 1f);
            cylRt.pivot = new Vector2(0.5f, 1f);
            cylRt.anchoredPosition = new Vector2(0f, -195f);
            cylRt.sizeDelta = new Vector2(630f, 95f);

            _cylRowOutlines = new Outline[2];
            radiusDisplay = CreateStepperRow("RowRadius", cylinderControls.transform, 0f, 0, "Jari-jari Alas (r):", defFont, () => ModifyRadius(-0.5f), () => ModifyRadius(0.5f), out _cylRowOutlines[0]);
            heightDisplay = CreateStepperRow("RowHeight", cylinderControls.transform, -48f, 1, "Tinggi Tabung (t):", defFont, () => ModifyHeight(-0.5f), () => ModifyHeight(0.5f), out _cylRowOutlines[1]);

            // 5. Prism Controls Container
            prismControls = new GameObject("PrismControls", typeof(RectTransform));
            prismControls.transform.SetParent(modalGo.transform, false);
            var prismRt = prismControls.GetComponent<RectTransform>();
            prismRt.anchorMin = new Vector2(0.5f, 1f);
            prismRt.anchorMax = new Vector2(0.5f, 1f);
            prismRt.pivot = new Vector2(0.5f, 1f);
            prismRt.anchoredPosition = new Vector2(0f, -195f);
            prismRt.sizeDelta = new Vector2(630f, 135f);

            _prismRowOutlines = new Outline[3];
            lengthDisplay = CreateStepperRow("RowLength", prismControls.transform, 0f, 0, "Panjang Balok (p):", defFont, () => ModifyLength(-0.5f), () => ModifyLength(0.5f), out _prismRowOutlines[0]);
            widthDisplay = CreateStepperRow("RowWidth", prismControls.transform, -44f, 1, "Lebar Balok (l):", defFont, () => ModifyWidth(-0.5f), () => ModifyWidth(0.5f), out _prismRowOutlines[1]);
            prismHeightDisplay = CreateStepperRow("RowPrismHeight", prismControls.transform, -88f, 2, "Tinggi Balok (t):", defFont, () => ModifyPrismHeight(-0.5f), () => ModifyPrismHeight(0.5f), out _prismRowOutlines[2]);

            // 6. Volume Stepper Row (Universal)
            volumeRowContainer = new GameObject("RowVolume", typeof(RectTransform), typeof(Image), typeof(Outline));
            volumeRowContainer.transform.SetParent(modalGo.transform, false);
            var volRt = volumeRowContainer.GetComponent<RectTransform>();
            volRt.anchorMin = new Vector2(0.5f, 1f);
            volRt.anchorMax = new Vector2(0.5f, 1f);
            volRt.pivot = new Vector2(0.5f, 1f);
            volRt.anchoredPosition = new Vector2(0f, -305f);
            volRt.sizeDelta = new Vector2(630f, 44f);
            volumeRowContainer.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.15f, 0.6f);
            _volRowOutline = volumeRowContainer.GetComponent<Outline>();
            _volRowOutline.effectColor = new Color(0.12f, 0.38f, 0.58f, 0.45f);
            _volRowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var volLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            volLbl.transform.SetParent(volumeRowContainer.transform, false);
            var vLblRt = volLbl.GetComponent<RectTransform>();
            vLblRt.anchorMin = new Vector2(0f, 0.5f);
            vLblRt.anchorMax = new Vector2(0f, 0.5f);
            vLblRt.pivot = new Vector2(0f, 0.5f);
            vLblRt.anchoredPosition = new Vector2(12f, 0f);
            vLblRt.sizeDelta = new Vector2(200f, 32f);
            var vTxt = volLbl.GetComponent<Text>();
            vTxt.font = defFont;
            vTxt.fontSize = 15;
            vTxt.fontStyle = FontStyle.Bold;
            vTxt.alignment = TextAnchor.MiddleLeft;
            vTxt.color = Color.white;
            vTxt.text = "Hasil Volume (V):";

            CreateSmallButton("Sub10", volumeRowContainer.transform, new Vector2(235f, 0f), "-10", defFont, () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(-10f); });
            CreateSmallButton("Sub1", volumeRowContainer.transform, new Vector2(295f, 0f), "-1", defFont, () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(-1f); });

            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(volumeRowContainer.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(405f, 0f);
            vbRt.sizeDelta = new Vector2(140f, 36f);
            valBox.GetComponent<Image>().color = new Color(0.08f, 0.16f, 0.28f, 0.95f);
            valBox.GetComponent<Outline>().effectColor = new Color(0f, 0.85f, 1f, 0.6f);

            var valTextGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            valTextGo.transform.SetParent(valBox.transform, false);
            var vtRt = valTextGo.GetComponent<RectTransform>();
            vtRt.anchorMin = Vector2.zero;
            vtRt.anchorMax = Vector2.one;
            vtRt.sizeDelta = Vector2.zero;
            volumeDisplay = valTextGo.GetComponent<Text>();
            volumeDisplay.font = defFont;
            volumeDisplay.fontSize = 17;
            volumeDisplay.fontStyle = FontStyle.Bold;
            volumeDisplay.alignment = TextAnchor.MiddleCenter;
            volumeDisplay.color = new Color(0.3f, 1f, 0.6f, 1f);
            volumeDisplay.text = "0.0 m³";

            CreateSmallButton("Add1", volumeRowContainer.transform, new Vector2(515f, 0f), "+1", defFont, () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(1f); });
            CreateSmallButton("Add10", volumeRowContainer.transform, new Vector2(575f, 0f), "+10", defFont, () => { SelectRow(currentChallenge != null && currentChallenge.shape == BatteryShape.Cylinder ? 2 : 3); ModifyVolume(10f); });

            // 7. Feedback Alert Text
            var fbGo = new GameObject("FeedbackText", typeof(RectTransform), typeof(Text));
            fbGo.transform.SetParent(modalGo.transform, false);
            var fbRt = fbGo.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.5f, 1f);
            fbRt.anchorMax = new Vector2(0.5f, 1f);
            fbRt.pivot = new Vector2(0.5f, 1f);
            fbRt.anchoredPosition = new Vector2(0f, -360f);
            fbRt.sizeDelta = new Vector2(630f, 42f);
            feedbackText = fbGo.GetComponent<Text>();
            feedbackText.font = defFont;
            feedbackText.fontSize = 14;
            feedbackText.alignment = TextAnchor.MiddleCenter;
            feedbackText.color = Color.white;
            feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan tentukan volume baterai.";

            // 8. Action Buttons Row (Submit & Close)
            submitButton = CreateActionButton("BtnSubmit", modalGo.transform, new Vector2(-110f, 52f), "⚡ ISI DAYA BATERAI", new Color(0f, 0.7f, 0.4f, 0.95f), defFont, Submit, out _submitOutline);
            closeButton = CreateActionButton("BtnClose", modalGo.transform, new Vector2(170f, 52f), "✕ BATAL / KELUAR", new Color(0.25f, 0.3f, 0.4f, 0.9f), defFont, Close, out _closeOutline);

            // 9. Navigation Footer Hints
            var footerGo = new GameObject("FooterHintText", typeof(RectTransform), typeof(Text));
            footerGo.transform.SetParent(modalGo.transform, false);
            var footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.anchoredPosition = new Vector2(0f, 12f);
            footerRt.sizeDelta = new Vector2(-30f, 26f);
            footerHintText = footerGo.GetComponent<Text>();
            footerHintText.font = defFont;
            footerHintText.fontSize = 12;
            footerHintText.alignment = TextAnchor.MiddleCenter;
            footerHintText.color = new Color(0.65f, 0.8f, 0.95f, 0.85f);
            footerHintText.text = "P1/P2: [W/S / Panah / D-Pad] Pilih Baris  •  [A/D / ◄ ►] Ubah Nilai  •  [ENTER / A] Submit  •  [X] Gamepad / [ESC / X] Keyboard Keluar";
        }

        private Text CreateStepperRow(string name, Transform parent, float yOffset, int rowIndex, string label, Font font, Action onSub, Action onAdd, out Outline rowOutline)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            row.transform.SetParent(parent, false);
            var rRt = row.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 1f);
            rRt.anchoredPosition = new Vector2(0f, yOffset);
            rRt.sizeDelta = new Vector2(630f, 40f);

            row.GetComponent<Image>().color = new Color(0.03f, 0.08f, 0.15f, 0.55f);
            rowOutline = row.GetComponent<Outline>();
            rowOutline.effectColor = new Color(0.12f, 0.38f, 0.58f, 0.45f);
            rowOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(row.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0.5f);
            lRt.anchorMax = new Vector2(0f, 0.5f);
            lRt.pivot = new Vector2(0f, 0.5f);
            lRt.anchoredPosition = new Vector2(12f, 0f);
            lRt.sizeDelta = new Vector2(250f, 30f);
            var t = lblGo.GetComponent<Text>();
            t.font = font;
            t.fontSize = 15;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleLeft;
            t.text = label;

            CreateSmallButton("Sub", row.transform, new Vector2(295f, 0f), "-", font, () => { SelectRow(rowIndex); onSub?.Invoke(); });

            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(row.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(405f, 0f);
            vbRt.sizeDelta = new Vector2(140f, 32f);
            valBox.GetComponent<Image>().color = new Color(0.08f, 0.16f, 0.28f, 0.95f);
            valBox.GetComponent<Outline>().effectColor = new Color(0f, 0.85f, 1f, 0.5f);

            var valTxt = new GameObject("Text", typeof(RectTransform), typeof(Text));
            valTxt.transform.SetParent(valBox.transform, false);
            var vtRt = valTxt.GetComponent<RectTransform>();
            vtRt.anchorMin = Vector2.zero;
            vtRt.anchorMax = Vector2.one;
            vtRt.sizeDelta = Vector2.zero;
            var vt = valTxt.GetComponent<Text>();
            vt.font = font;
            vt.fontSize = 16;
            vt.fontStyle = FontStyle.Bold;
            vt.alignment = TextAnchor.MiddleCenter;
            vt.color = Color.white;
            vt.text = "1.0 m";

            CreateSmallButton("Add", row.transform, new Vector2(515f, 0f), "+", font, () => { SelectRow(rowIndex); onAdd?.Invoke(); });
            return vt;
        }

        private Button CreateSmallButton(string name, Transform parent, Vector2 pos, string text, Font font, Action onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            btnGo.transform.SetParent(parent, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = pos;
            bRt.sizeDelta = new Vector2(48f, 32f);

            btnGo.GetComponent<Image>().color = new Color(0.12f, 0.28f, 0.48f, 0.95f);
            btnGo.GetComponent<Outline>().effectColor = new Color(0f, 0.85f, 1f, 0.7f);

            var btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(btnGo.transform, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            var t = tGo.GetComponent<Text>();
            t.font = font;
            t.fontSize = 16;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text;

            return btn;
        }

        private Button CreateActionButton(string name, Transform parent, Vector2 pos, string text, Color color, Font font, Action onClick, out Outline buttonOutline)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            btnGo.transform.SetParent(parent, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = pos;
            bRt.sizeDelta = new Vector2(230f, 42f);

            btnGo.GetComponent<Image>().color = color;
            buttonOutline = btnGo.GetComponent<Outline>();
            buttonOutline.effectColor = Color.white * 0.8f;
            buttonOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var tGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(btnGo.transform, false);
            var tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            var t = tGo.GetComponent<Text>();
            t.font = font;
            t.fontSize = 15;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text;

            return btn;
        }

        #endregion
    }
}
