using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.UI;

namespace Chapter3.NetFolding
{
    /// <summary>
    /// UI HUD Mini-game Pelipatan Jaring 2D Screen-Space Split-Screen.
    /// - Pemain 1 (Poly): Viewport kiri (Center X = 0.25).
    /// - Pemain 2 (Olly): Viewport kanan (Center X = 0.75).
    /// - Menampilkan Gauge Bar (Zona Merah, Oranye, Hijau Sweet Spot) dan Jarum Indikator.
    /// - Menampilkan feedback step hit (1/3, 2/3, 3/3), petunjuk tombol [X], dan peringatan cooldown penalty.
    /// - Plug-and-play: Otomatis membangun struktur hierarki Canvas jika belum di-assign di Inspector.
    /// - 0 Alokasi GC per frame di dalam Update.
    /// </summary>
    [DisallowMultipleComponent]
    public class NetFoldingSplitScreenHUD : MonoBehaviour
    {
        public static NetFoldingSplitScreenHUD Instance { get; private set; }
        public static bool HasInstance => Instance != null;

        [System.Serializable]
        public class PlayerHUDView
        {
            public PlayerType playerType;
            public GameObject rootContainer;
            public RectTransform panelRect;
            public TMP_Text titleText;
            public TMP_Text stepProgressText;
            public TMP_Text feedbackText;
            public TMP_Text promptHintText;
            public RectTransform gaugeBarRect;
            public RectTransform greenZoneRect;
            public RectTransform orangeZoneRect;
            public RectTransform needleRect;
            public Image panelBackground;
            public RawImage gradientGaugeImage;

            [System.NonSerialized] public float currentNeedleNorm = 0.5f;
            [System.NonSerialized] public float currentTargetCenterNorm = 0.5f;
            [System.NonSerialized] public float gaugeWidth = 360f;
            [System.NonSerialized] public Coroutine feedbackRoutine;
            [System.NonSerialized] public bool isLockedPenalty = false;
            [System.NonSerialized] public Texture2D gradientTexture;
            [System.NonSerialized] public Color32[] gradientPixels;
        }

        [Header("Player HUD Views")]
        [SerializeField] private PlayerHUDView polyView = new PlayerHUDView { playerType = PlayerType.Poly };
        [SerializeField] private PlayerHUDView ollyView = new PlayerHUDView { playerType = PlayerType.Olly };

        [Header("Visual Config")]
        [SerializeField] private Color polyThemeColor = new Color(0.1f, 0.85f, 1.0f, 1.0f);
        [SerializeField] private Color ollyThemeColor = new Color(1.0f, 0.25f, 0.85f, 1.0f);
        [SerializeField] private Color greenZoneColor = new Color(0.15f, 1.0f, 0.35f, 0.95f);
        [SerializeField] private Color orangeZoneColor = new Color(1.0f, 0.65f, 0.1f, 0.9f);
        [SerializeField] private Color redZoneColor = new Color(0.85f, 0.15f, 0.15f, 0.85f);
        [SerializeField] private Color needleColor = new Color(1.0f, 1.0f, 0.2f, 1.0f);

        private Canvas _canvas;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureCanvasAndViews();
            HideAllImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (polyView != null && polyView.gradientTexture != null) Destroy(polyView.gradientTexture);
            if (ollyView != null && ollyView.gradientTexture != null) Destroy(ollyView.gradientTexture);
        }

        public void ShowHUD(PlayerType player, string shapeTitle, int currentStep, int totalSteps, float greenTolerance, float orangeTolerance, string interactKeyOverride = null)
        {
            EnsureCanvasAndViews();

            PlayerHUDView view = GetView(player);
            if (view == null) return;

            if (view.rootContainer != null)
            {
                view.rootContainer.SetActive(true);
            }

            if (view.titleText != null)
            {
                string pName = (player == PlayerType.Poly) ? "POLY" : "OLLY";
                string colorHex = (player == PlayerType.Poly) ? "#1AE0FF" : "#FF40D8";
                view.titleText.text = $"<color={colorHex}><b>[{pName}]</b></color> {shapeTitle.ToUpper()}";
            }

            SetStepProgress(player, currentStep, totalSteps);
            UpdateZoneSizes(view, greenTolerance, orangeTolerance, view.currentTargetCenterNorm);

            if (view.promptHintText != null)
            {
                string keyLabel = !string.IsNullOrEmpty(interactKeyOverride)
                    ? interactKeyOverride
                    : (ActiveInputDeviceTracker.IsGamepadActive() ? "X" : (player == PlayerType.Olly ? "F" : "E"));
                view.promptHintText.text = $"<color=#FFDF59><b>[{keyLabel}]</b></color> Hijau: Cepat (3x) • Kuning: Sedang • Merah: Dikit";
            }

            if (view.feedbackText != null)
            {
                view.feedbackText.text = "";
            }

            view.isLockedPenalty = false;
        }

        public void SetPromptHint(PlayerType player, string hintText)
        {
            PlayerHUDView view = GetView(player);
            if (view != null && view.promptHintText != null && !string.IsNullOrEmpty(hintText))
            {
                view.promptHintText.text = hintText;
            }
        }

        public void HideHUD(PlayerType player)
        {
            PlayerHUDView view = GetView(player);
            if (view == null) return;

            if (view.feedbackRoutine != null)
            {
                StopCoroutine(view.feedbackRoutine);
                view.feedbackRoutine = null;
            }

            if (view.rootContainer != null)
            {
                view.rootContainer.SetActive(false);
            }
        }

        public void HideAllImmediate()
        {
            if (polyView.rootContainer != null) polyView.rootContainer.SetActive(false);
            if (ollyView.rootContainer != null) ollyView.rootContainer.SetActive(false);
        }

        public void UpdateNeedle(PlayerType player, float normalizedPos)
        {
            PlayerHUDView view = GetView(player);
            if (view == null || view.needleRect == null) return;

            view.currentNeedleNorm = Mathf.Clamp01(normalizedPos);
            float halfWidth = view.gaugeWidth * 0.5f;
            float posX = Mathf.Lerp(-halfWidth, halfWidth, view.currentNeedleNorm);

            Vector2 anchored = view.needleRect.anchoredPosition;
            anchored.x = posX;
            view.needleRect.anchoredPosition = anchored;
        }

        public void SetStepProgress(PlayerType player, int currentStep, int totalSteps)
        {
            PlayerHUDView view = GetView(player);
            if (view == null || view.stepProgressText == null) return;

            if (currentStep >= totalSteps)
            {
                view.stepProgressText.text = "<color=#38FF65><b>✓ SELESAI (100%)</b></color>";
            }
            else
            {
                float pct = (currentStep / (float)totalSteps) * 100f;
                view.stepProgressText.text = $"Tahap: <b>{currentStep}/{totalSteps}</b> ({pct:F0}%)";
            }
        }

        public void SetProgressPercent(PlayerType player, float percent)
        {
            PlayerHUDView view = GetView(player);
            if (view == null || view.stepProgressText == null) return;

            if (percent >= 99.95f)
            {
                view.stepProgressText.text = "<color=#38FF65><b>✓ SELESAI (100%)</b></color>";
            }
            else
            {
                view.stepProgressText.text = $"Progres: <b>{percent:F0}%</b>";
            }
        }

        public void ShowFeedback(PlayerType player, string message, Color color, float duration = 1.0f)
        {
            PlayerHUDView view = GetView(player);
            if (view == null || view.feedbackText == null) return;

            if (view.feedbackRoutine != null) StopCoroutine(view.feedbackRoutine);
            view.feedbackRoutine = StartCoroutine(FeedbackRoutine(view, message, color, duration));
        }

        public void SetPenaltyState(PlayerType player, bool penalty, float duration = 1.0f)
        {
            PlayerHUDView view = GetView(player);
            if (view == null) return;

            view.isLockedPenalty = penalty;
            if (penalty)
            {
                ShowFeedback(player, "⚠ MISS! COOLDOWN 1.0s", Color.red, duration);
            }
        }

        private IEnumerator FeedbackRoutine(PlayerHUDView view, string message, Color color, float duration)
        {
            view.feedbackText.text = message;
            view.feedbackText.color = color;

            yield return new WaitForSeconds(duration);

            if (view.feedbackText != null)
            {
                view.feedbackText.text = "";
            }
            view.feedbackRoutine = null;
        }

        public void SetTargetCenter(PlayerType player, float targetCenterNorm, float greenTolerance, float orangeTolerance)
        {
            PlayerHUDView view = GetView(player);
            if (view == null) return;

            UpdateZoneSizes(view, greenTolerance, orangeTolerance, targetCenterNorm);
        }

        private void UpdateZoneSizes(PlayerHUDView view, float greenTolerance, float orangeTolerance, float targetCenterNorm = 0.5f)
        {
            if (view.gaugeBarRect == null) return;

            view.gaugeWidth = view.gaugeBarRect.rect.width > 10f ? view.gaugeBarRect.rect.width : 360f;
            view.currentTargetCenterNorm = Mathf.Clamp(targetCenterNorm, 0.08f, 0.92f);

            float halfWidth = view.gaugeWidth * 0.5f;
            float targetOffsetX = Mathf.Lerp(-halfWidth, halfWidth, view.currentTargetCenterNorm);

            if (view.greenZoneRect != null)
            {
                float greenWidth = view.gaugeWidth * (greenTolerance * 2f);
                view.greenZoneRect.sizeDelta = new Vector2(greenWidth, view.gaugeBarRect.rect.height + 6f);
                Vector2 gPos = view.greenZoneRect.anchoredPosition;
                gPos.x = targetOffsetX;
                view.greenZoneRect.anchoredPosition = gPos;
            }

            if (view.orangeZoneRect != null)
            {
                float orangeWidth = view.gaugeWidth * (orangeTolerance * 2f);
                view.orangeZoneRect.sizeDelta = new Vector2(orangeWidth, view.gaugeBarRect.rect.height);
                Vector2 oPos = view.orangeZoneRect.anchoredPosition;
                oPos.x = targetOffsetX;
                view.orangeZoneRect.anchoredPosition = oPos;
            }

            RegenerateGradientTexture(view, view.currentTargetCenterNorm, greenTolerance, orangeTolerance);
        }

        private void RegenerateGradientTexture(PlayerHUDView view, float centerNorm, float greenTol, float orangeTol)
        {
            if (view == null || view.gradientGaugeImage == null) return;

            const int width = 256;
            if (view.gradientTexture == null)
            {
                view.gradientTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                view.gradientPixels = new Color32[width];
                view.gradientGaugeImage.texture = view.gradientTexture;
            }

            Color deepRed = new Color(0.68f, 0.10f, 0.16f, 1f);
            Color midRed = new Color(0.92f, 0.24f, 0.18f, 1f);
            Color warmOrange = new Color(1.00f, 0.62f, 0.12f, 1f);
            Color goldYellow = new Color(0.86f, 0.94f, 0.24f, 1f);
            Color neonGreen = new Color(0.14f, 0.98f, 0.42f, 1f);

            float gCore = Mathf.Max(0.01f, greenTol * 0.55f);
            float gEdge = Mathf.Max(gCore + 0.01f, greenTol * 1.15f);
            float oEdge = Mathf.Max(gEdge + 0.02f, orangeTol);
            float rEdge = Mathf.Min(0.95f, oEdge + 0.18f);

            for (int i = 0; i < width; i++)
            {
                float u = i / (float)(width - 1);
                float d = Mathf.Abs(u - centerNorm);

                Color c;
                if (d <= gCore)
                {
                    c = neonGreen;
                }
                else if (d <= gEdge)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (d - gCore) / (gEdge - gCore));
                    c = Color.Lerp(neonGreen, goldYellow, t);
                }
                else if (d <= oEdge)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (d - gEdge) / (oEdge - gEdge));
                    c = Color.Lerp(goldYellow, warmOrange, t);
                }
                else if (d <= rEdge)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (d - oEdge) / (rEdge - oEdge));
                    c = Color.Lerp(warmOrange, midRed, t);
                }
                else
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - rEdge) / 0.25f));
                    c = Color.Lerp(midRed, deepRed, t);
                }

                view.gradientPixels[i] = c;
            }

            view.gradientTexture.SetPixels32(view.gradientPixels);
            view.gradientTexture.Apply(false, false);
        }

        public PlayerHUDView GetView(PlayerType player)
        {
            return (player == PlayerType.Poly) ? polyView : ollyView;
        }

        #region Procedural View Builder (Plug & Play)

        private void EnsureCanvasAndViews()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null)
            {
                _canvas = gameObject.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.overrideSorting = true;
                _canvas.sortingOrder = 135;
            }

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = gameObject.AddComponent<CanvasScaler>();
            }
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            if (polyView.rootContainer == null)
            {
                polyView.rootContainer = CreatePlayerPanel(PlayerType.Poly, 0.25f);
            }

            if (ollyView.rootContainer == null)
            {
                ollyView.rootContainer = CreatePlayerPanel(PlayerType.Olly, 0.75f);
            }
        }

        private GameObject CreatePlayerPanel(PlayerType player, float viewportX)
        {
            string pName = player.ToString();
            GameObject root = new GameObject($"HUD_NetFolding_{pName}");
            root.transform.SetParent(transform, false);

            RectTransform panelRt = root.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(viewportX, 0.5f);
            panelRt.anchorMax = new Vector2(viewportX, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = new Vector2(0f, -140f);
            panelRt.sizeDelta = new Vector2(420f, 160f);

            Image panelBg = root.AddComponent<Image>();
            Sprite foldPaper = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite(
                player == PlayerType.Poly ? "InGameHUD/hud_paper_blue" : "InGameHUD/hud_paper_amber");
            if (foldPaper != null)
            {
                panelBg.sprite = foldPaper;
                panelBg.color = Color.white;
            }
            else
            {
                panelBg.color = new Color(0.22f, 0.15f, 0.10f, 0.94f);
            }
            panelBg.raycastTarget = false;

            // Header Title
            GameObject titleGo = new GameObject("TitleText");
            titleGo.transform.SetParent(root.transform, false);
            RectTransform titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 52f);
            titleRt.sizeDelta = new Vector2(390f, 32f);
            TMP_Text titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.fontSize = 17;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            titleTmp.raycastTarget = false;

            // Step Progress
            GameObject stepGo = new GameObject("StepText");
            stepGo.transform.SetParent(root.transform, false);
            RectTransform stepRt = stepGo.AddComponent<RectTransform>();
            stepRt.anchoredPosition = new Vector2(0f, 26f);
            stepRt.sizeDelta = new Vector2(390f, 24f);
            TMP_Text stepTmp = stepGo.AddComponent<TextMeshProUGUI>();
            stepTmp.fontSize = 13;
            stepTmp.alignment = TextAlignmentOptions.Center;
            stepTmp.color = Color.yellow;
            stepTmp.raycastTarget = false;

            // Gauge Bar Root (bingkai gelap halus)
            GameObject gaugeRoot = new GameObject("GaugeBar");
            gaugeRoot.transform.SetParent(root.transform, false);
            RectTransform gaugeRt = gaugeRoot.AddComponent<RectTransform>();
            gaugeRt.anchoredPosition = new Vector2(0f, -4f);
            gaugeRt.sizeDelta = new Vector2(360f, 26f);

            Image gaugeFrameImg = gaugeRoot.AddComponent<Image>();
            gaugeFrameImg.color = new Color(0.03f, 0.04f, 0.07f, 0.95f);
            gaugeFrameImg.raycastTarget = false;

            // Smooth Gradient Bar (RawImage berbasis Texture2D 256x1 halus)
            GameObject gradientGo = new GameObject("GradientBar");
            gradientGo.transform.SetParent(gaugeRoot.transform, false);
            RectTransform gradRt = gradientGo.AddComponent<RectTransform>();
            gradRt.anchorMin = Vector2.zero;
            gradRt.anchorMax = Vector2.one;
            gradRt.offsetMin = new Vector2(2f, 2f);
            gradRt.offsetMax = new Vector2(-2f, -2f);
            RawImage gradientImg = gradientGo.AddComponent<RawImage>();
            gradientImg.color = Color.white;
            gradientImg.raycastTarget = false;

            // Orange Zone (transparan tipis hanya untuk referensi posisi internal)
            GameObject orangeGo = new GameObject("OrangeZone");
            orangeGo.transform.SetParent(gaugeRoot.transform, false);
            RectTransform orangeRt = orangeGo.AddComponent<RectTransform>();
            orangeRt.anchorMin = new Vector2(0.5f, 0.5f);
            orangeRt.anchorMax = new Vector2(0.5f, 0.5f);
            orangeRt.pivot = new Vector2(0.5f, 0.5f);
            orangeRt.anchoredPosition = Vector2.zero;
            orangeRt.sizeDelta = new Vector2(180f, 22f);
            Image orangeImg = orangeGo.AddComponent<Image>();
            orangeImg.color = new Color(1f, 1f, 1f, 0f);
            orangeImg.raycastTarget = false;

            // Green Zone Bracket (penanda halus sweet spot bergerak kiri/tengah/kanan)
            GameObject greenGo = new GameObject("GreenZoneMarker");
            greenGo.transform.SetParent(gaugeRoot.transform, false);
            RectTransform greenRt = greenGo.AddComponent<RectTransform>();
            greenRt.anchorMin = new Vector2(0.5f, 0.5f);
            greenRt.anchorMax = new Vector2(0.5f, 0.5f);
            greenRt.pivot = new Vector2(0.5f, 0.5f);
            greenRt.anchoredPosition = Vector2.zero;
            greenRt.sizeDelta = new Vector2(50f, 30f);
            Image greenImg = greenGo.AddComponent<Image>();
            greenImg.color = new Color(0.25f, 1.0f, 0.48f, 0.22f);
            greenImg.raycastTarget = false;

            // Needle Indicator
            GameObject needleGo = new GameObject("Needle");
            needleGo.transform.SetParent(gaugeRoot.transform, false);
            RectTransform needleRt = needleGo.AddComponent<RectTransform>();
            needleRt.anchorMin = new Vector2(0.5f, 0.5f);
            needleRt.anchorMax = new Vector2(0.5f, 0.5f);
            needleRt.pivot = new Vector2(0.5f, 0.5f);
            needleRt.anchoredPosition = Vector2.zero;
            needleRt.sizeDelta = new Vector2(6f, 36f);
            Image needleImg = needleGo.AddComponent<Image>();
            needleImg.color = Color.white;
            needleImg.raycastTarget = false;

            // Feedback Text
            GameObject feedbackGo = new GameObject("FeedbackText");
            feedbackGo.transform.SetParent(root.transform, false);
            RectTransform fbRt = feedbackGo.AddComponent<RectTransform>();
            fbRt.anchoredPosition = new Vector2(0f, -34f);
            fbRt.sizeDelta = new Vector2(390f, 24f);
            TMP_Text fbTmp = feedbackGo.AddComponent<TextMeshProUGUI>();
            fbTmp.fontSize = 13;
            fbTmp.fontStyle = FontStyles.Bold;
            fbTmp.alignment = TextAlignmentOptions.Center;
            fbTmp.raycastTarget = false;

            // Prompt Hint Text
            GameObject hintGo = new GameObject("HintText");
            hintGo.transform.SetParent(root.transform, false);
            RectTransform hintRt = hintGo.AddComponent<RectTransform>();
            hintRt.anchoredPosition = new Vector2(0f, -58f);
            hintRt.sizeDelta = new Vector2(390f, 22f);
            TMP_Text hintTmp = hintGo.AddComponent<TextMeshProUGUI>();
            hintTmp.fontSize = 11;
            hintTmp.alignment = TextAlignmentOptions.Center;
            hintTmp.color = new Color(0.85f, 0.85f, 0.85f, 0.9f);
            hintTmp.raycastTarget = false;

            PlayerHUDView targetView = (player == PlayerType.Poly) ? polyView : ollyView;
            targetView.panelRect = panelRt;
            targetView.titleText = titleTmp;
            targetView.stepProgressText = stepTmp;
            targetView.feedbackText = fbTmp;
            targetView.promptHintText = hintTmp;
            targetView.gaugeBarRect = gaugeRt;
            targetView.orangeZoneRect = orangeRt;
            targetView.greenZoneRect = greenRt;
            targetView.needleRect = needleRt;
            targetView.panelBackground = panelBg;
            targetView.gradientGaugeImage = gradientImg;
            targetView.gaugeWidth = 360f;

            return root;
        }

        #endregion
    }
}
