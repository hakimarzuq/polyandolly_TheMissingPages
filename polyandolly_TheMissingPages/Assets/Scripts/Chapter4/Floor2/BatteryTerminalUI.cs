using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using PolyAndOlly.Player;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Antarmuka Sci-Fi Terminal HUD modern (Unity uGUI) untuk tantangan Baterai Tabung (Cylinder)
    /// dan Baterai Prisma (Balok). Menggantikan OnGUI lama dengan visual holografis,
    /// blueprint diagram geometri, kontrol stepper digital ramah gamepad/keyboard,
    /// indikator meteran pengisian daya, dan kunci gerak pemain saat beroperasi.
    /// </summary>
    public class BatteryTerminalUI : MonoBehaviour
    {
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
        [SerializeField] private Text volumeDisplay;

        [Header("Battery Charge Gauge")]
        [SerializeField] private GameObject gaugeContainer;
        [SerializeField] private Image chargeFillImage;
        [SerializeField] private Text chargePercentText;

        [Header("Feedback & Status")]
        [SerializeField] private Text feedbackText;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button closeButton;

        // Current Input Values
        private float _curRadius = 1f;
        private float _curHeight = 1f;
        private float _curLength = 1f;
        private float _curWidth = 1f;
        private float _curPrismHeight = 1f;
        private float _curVolume = 0f;

        private bool _isOpen = false;
        private Coroutine _chargeAnimRoutine;

        public bool IsOpen => _isOpen;
        public float CurrentRadius => _curRadius;
        public float CurrentHeight => _curHeight;
        public float CurrentLength => _curLength;
        public float CurrentWidth => _curWidth;
        public float CurrentPrismHeight => _curPrismHeight;
        public float CurrentVolume => _curVolume;

        private void Awake()
        {
            EnsureUIBuilt();
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Keyboard shortcut navigation
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Submit();
            }
        }

        public void Open(BatteryVolumeChallenge challenge)
        {
            EnsureUIBuilt();
            currentChallenge = challenge;
            _isOpen = true;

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

            // Kunci input pergerakan pemain agar tidak bergeser saat mengetik / menekan tombol
            SetPlayersMovementLocked(true);

            UpdateThemeAndTexts();
            UpdateDisplayValues();

            if (feedbackText != null)
            {
                feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan hitung volume baterai.";
                feedbackText.color = new Color(0.7f, 0.9f, 1f, 1f);
            }

            if (chargeFillImage != null) chargeFillImage.fillAmount = 0f;
            if (chargePercentText != null) chargePercentText.text = "DAYA: 0%";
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

            SetPlayersMovementLocked(false);
        }

        private void SetPlayersMovementLocked(bool locked)
        {
            var players = UnityEngine.Object.FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p != null) p.IsMovementLocked = locked;
            }
        }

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
                    feedbackText.text = "<color=#00ff88><b>✔ SUKSES! Daya Baterai Berhasil Terisi 100%!</b></color>";
                }
                if (_chargeAnimRoutine != null) StopCoroutine(_chargeAnimRoutine);
                _chargeAnimRoutine = StartCoroutine(AnimateChargeSuccess());
            }
            else
            {
                if (feedbackText != null)
                {
                    feedbackText.text = "<color=#ff4444><b>⚠ GAGAL! Nilai dimensi atau hasil volume belum tepat. Cek kembali papan petunjuk!</b></color>";
                }
            }
        }

        private IEnumerator AnimateChargeSuccess()
        {
            float elapsed = 0f;
            float duration = 1.0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (chargeFillImage != null) chargeFillImage.fillAmount = t;
                if (chargePercentText != null) chargePercentText.text = $"DAYA: {(t * 100f):F0}%";
                yield return null;
            }
            if (chargeFillImage != null) chargeFillImage.fillAmount = 1f;
            if (chargePercentText != null) chargePercentText.text = "DAYA: 100% (SELESAI)";

            yield return new WaitForSeconds(1.2f);
            Close();
        }

        /// <summary>
        /// Membangun struktur Canvas uGUI lengkap secara prosedural jika belum dibuat via Inspector/Prefab.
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

            // 3. Modal Dialog Window
            var modalGo = new GameObject("ModalDialog", typeof(RectTransform), typeof(Image), typeof(Outline));
            modalGo.transform.SetParent(dimGo.transform, false);
            var modalRt = modalGo.GetComponent<RectTransform>();
            modalRt.sizeDelta = new Vector2(680f, 640f);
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
            titleRt.anchoredPosition = new Vector2(0f, -20f);
            titleRt.sizeDelta = new Vector2(-40f, 40f);
            titleText = titleGo.GetComponent<Text>();
            titleText.font = defFont;
            titleText.fontSize = 22;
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
            subRt.anchoredPosition = new Vector2(0f, -60f);
            subRt.sizeDelta = new Vector2(-40f, 25f);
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
            bpRt.anchoredPosition = new Vector2(0f, -95f);
            bpRt.sizeDelta = new Vector2(620f, 110f);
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
            symRt.sizeDelta = new Vector2(120f, 80f);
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
            fRt.anchoredPosition = new Vector2(50f, -15f);
            fRt.sizeDelta = new Vector2(-150f, 40f);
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
            clueRt.anchoredPosition = new Vector2(50f, 15f);
            clueRt.sizeDelta = new Vector2(-150f, 30f);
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
            cylRt.anchoredPosition = new Vector2(0f, -220f);
            cylRt.sizeDelta = new Vector2(620f, 100f);

            radiusDisplay = CreateStepperRow("RowRadius", cylinderControls.transform, 0f, "Jari-jari Alas (r):", defFont, () => ModifyRadius(-0.5f), () => ModifyRadius(0.5f));
            heightDisplay = CreateStepperRow("RowHeight", cylinderControls.transform, -50f, "Tinggi Tabung (t):", defFont, () => ModifyHeight(-0.5f), () => ModifyHeight(0.5f));

            // 5. Prism Controls Container
            prismControls = new GameObject("PrismControls", typeof(RectTransform));
            prismControls.transform.SetParent(modalGo.transform, false);
            var prismRt = prismControls.GetComponent<RectTransform>();
            prismRt.anchorMin = new Vector2(0.5f, 1f);
            prismRt.anchorMax = new Vector2(0.5f, 1f);
            prismRt.pivot = new Vector2(0.5f, 1f);
            prismRt.anchoredPosition = new Vector2(0f, -220f);
            prismRt.sizeDelta = new Vector2(620f, 130f);

            lengthDisplay = CreateStepperRow("RowLength", prismControls.transform, 0f, "Panjang Balok (p):", defFont, () => ModifyLength(-0.5f), () => ModifyLength(0.5f));
            widthDisplay = CreateStepperRow("RowWidth", prismControls.transform, -42f, "Lebar Balok (l):", defFont, () => ModifyWidth(-0.5f), () => ModifyWidth(0.5f));
            prismHeightDisplay = CreateStepperRow("RowPrismHeight", prismControls.transform, -84f, "Tinggi Balok (t):", defFont, () => ModifyPrismHeight(-0.5f), () => ModifyPrismHeight(0.5f));

            // 6. Volume Stepper Row (Universal)
            var volRow = new GameObject("RowVolume", typeof(RectTransform));
            volRow.transform.SetParent(modalGo.transform, false);
            var volRt = volRow.GetComponent<RectTransform>();
            volRt.anchorMin = new Vector2(0.5f, 1f);
            volRt.anchorMax = new Vector2(0.5f, 1f);
            volRt.pivot = new Vector2(0.5f, 1f);
            volRt.anchoredPosition = new Vector2(0f, -360f);
            volRt.sizeDelta = new Vector2(620f, 45f);

            var volLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            volLbl.transform.SetParent(volRow.transform, false);
            var vLblRt = volLbl.GetComponent<RectTransform>();
            vLblRt.anchorMin = new Vector2(0f, 0.5f);
            vLblRt.anchorMax = new Vector2(0f, 0.5f);
            vLblRt.pivot = new Vector2(0f, 0.5f);
            vLblRt.anchoredPosition = new Vector2(10f, 0f);
            vLblRt.sizeDelta = new Vector2(220f, 35f);
            var vTxt = volLbl.GetComponent<Text>();
            vTxt.font = defFont;
            vTxt.fontSize = 16;
            vTxt.fontStyle = FontStyle.Bold;
            vTxt.alignment = TextAnchor.MiddleLeft;
            vTxt.color = Color.white;
            vTxt.text = "Hasil Volume (V):";

            CreateSmallButton("Sub10", volRow.transform, new Vector2(240f, 0f), "-10", defFont, () => ModifyVolume(-10f));
            CreateSmallButton("Sub1", volRow.transform, new Vector2(300f, 0f), "-1", defFont, () => ModifyVolume(-1f));

            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(volRow.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(405f, 0f);
            vbRt.sizeDelta = new Vector2(140f, 38f);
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
            volumeDisplay.fontSize = 18;
            volumeDisplay.fontStyle = FontStyle.Bold;
            volumeDisplay.alignment = TextAnchor.MiddleCenter;
            volumeDisplay.color = new Color(0.3f, 1f, 0.6f, 1f);
            volumeDisplay.text = "0.0 m³";

            CreateSmallButton("Add1", volRow.transform, new Vector2(510f, 0f), "+1", defFont, () => ModifyVolume(1f));
            CreateSmallButton("Add10", volRow.transform, new Vector2(570f, 0f), "+10", defFont, () => ModifyVolume(10f));

            // 7. Battery Charge Gauge
            gaugeContainer = new GameObject("ChargeGaugeContainer", typeof(RectTransform), typeof(Image), typeof(Outline));
            gaugeContainer.transform.SetParent(modalGo.transform, false);
            var gRt = gaugeContainer.GetComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.5f, 1f);
            gRt.anchorMax = new Vector2(0.5f, 1f);
            gRt.pivot = new Vector2(0.5f, 1f);
            gRt.anchoredPosition = new Vector2(0f, -425f);
            gRt.sizeDelta = new Vector2(620f, 36f);
            gaugeContainer.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.9f);
            gaugeContainer.GetComponent<Outline>().effectColor = new Color(0.2f, 0.5f, 0.7f, 0.5f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(gaugeContainer.transform, false);
            var fImgRt = fillGo.GetComponent<RectTransform>();
            fImgRt.anchorMin = Vector2.zero;
            fImgRt.anchorMax = Vector2.one;
            fImgRt.sizeDelta = Vector2.zero;
            chargeFillImage = fillGo.GetComponent<Image>();
            chargeFillImage.type = Image.Type.Filled;
            chargeFillImage.fillMethod = Image.FillMethod.Horizontal;
            chargeFillImage.fillOrigin = 0;
            chargeFillImage.fillAmount = 0f;
            chargeFillImage.color = new Color(0f, 0.9f, 0.45f, 0.85f);

            var pctGo = new GameObject("PercentText", typeof(RectTransform), typeof(Text));
            pctGo.transform.SetParent(gaugeContainer.transform, false);
            var pctRt = pctGo.GetComponent<RectTransform>();
            pctRt.anchorMin = Vector2.zero;
            pctRt.anchorMax = Vector2.one;
            pctRt.sizeDelta = Vector2.zero;
            chargePercentText = pctGo.GetComponent<Text>();
            chargePercentText.font = defFont;
            chargePercentText.fontSize = 15;
            chargePercentText.fontStyle = FontStyle.Bold;
            chargePercentText.alignment = TextAnchor.MiddleCenter;
            chargePercentText.color = Color.white;
            chargePercentText.text = "DAYA: 0%";

            // 8. Feedback Alert Text
            var fbGo = new GameObject("FeedbackText", typeof(RectTransform), typeof(Text));
            fbGo.transform.SetParent(modalGo.transform, false);
            var fbRt = fbGo.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.5f, 1f);
            fbRt.anchorMax = new Vector2(0.5f, 1f);
            fbRt.pivot = new Vector2(0.5f, 1f);
            fbRt.anchoredPosition = new Vector2(0f, -475f);
            fbRt.sizeDelta = new Vector2(620f, 50f);
            feedbackText = fbGo.GetComponent<Text>();
            feedbackText.font = defFont;
            feedbackText.fontSize = 14;
            feedbackText.alignment = TextAnchor.MiddleCenter;
            feedbackText.color = Color.white;
            feedbackText.text = "Masukkan parameter geometri alas, tinggi, dan hitung volume baterai.";

            // 9. Buttons Row
            submitButton = CreateActionButton("BtnSubmit", modalGo.transform, new Vector2(-110f, 35f), "⚡ ISI DAYA BATERAI", new Color(0f, 0.7f, 0.4f, 0.95f), defFont, Submit);
            closeButton = CreateActionButton("BtnClose", modalGo.transform, new Vector2(170f, 35f), "✕ BATAL / KELUAR", new Color(0.25f, 0.3f, 0.4f, 0.9f), defFont, Close);
        }

        private Text CreateStepperRow(string name, Transform parent, float yOffset, string label, Font font, Action onSub, Action onAdd)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rRt = row.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 1f);
            rRt.anchoredPosition = new Vector2(0f, yOffset);
            rRt.sizeDelta = new Vector2(620f, 40f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(row.transform, false);
            var lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0.5f);
            lRt.anchorMax = new Vector2(0f, 0.5f);
            lRt.pivot = new Vector2(0f, 0.5f);
            lRt.anchoredPosition = new Vector2(10f, 0f);
            lRt.sizeDelta = new Vector2(250f, 30f);
            var t = lblGo.GetComponent<Text>();
            t.font = font;
            t.fontSize = 15;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleLeft;
            t.text = label;

            CreateSmallButton("Sub", row.transform, new Vector2(300f, 0f), "-", font, onSub);

            var valBox = new GameObject("ValBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            valBox.transform.SetParent(row.transform, false);
            var vbRt = valBox.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0.5f, 0.5f);
            vbRt.anchoredPosition = new Vector2(405f, 0f);
            vbRt.sizeDelta = new Vector2(140f, 34f);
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

            CreateSmallButton("Add", row.transform, new Vector2(510f, 0f), "+", font, onAdd);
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
            bRt.sizeDelta = new Vector2(48f, 34f);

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

        private Button CreateActionButton(string name, Transform parent, Vector2 pos, string text, Color color, Font font, Action onClick)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            btnGo.transform.SetParent(parent, false);
            var bRt = btnGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = pos;
            bRt.sizeDelta = new Vector2(230f, 44f);

            btnGo.GetComponent<Image>().color = color;
            btnGo.GetComponent<Outline>().effectColor = Color.white * 0.8f;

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
    }
}
