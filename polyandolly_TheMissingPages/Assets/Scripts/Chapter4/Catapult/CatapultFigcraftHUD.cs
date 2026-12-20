using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter4.Catapult
{
    /// <summary>
    /// HUD bertema Figcraft / Papercraft untuk Fase 3 Katapel Bola Kardus:
    /// - Header coklat kardus + isi krem bergaris putus-putus + bar tekanan akordeon hijau SIAP.
    /// - Lencana status naik Poly & Olly + hitung mundur besar 3..2..1.. MELUNCUR!
    /// Hanya aktif saat fase pompa/boarding/peluncuran di Pulau 3.
    /// </summary>
    public class CatapultFigcraftHUD : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _panelRoot;
        private Image _pressureFill;
        private TextMeshProUGUI _pressureLabel;
        private GameObject _countdownBanner;
        private TextMeshProUGUI _countdownText;
        private static Sprite s_WhiteSprite;

        private static readonly Color CardboardBrown = new Color(0.43f, 0.28f, 0.16f, 0.96f);
        private static readonly Color CreamParchment = new Color(0.98f, 0.95f, 0.89f, 0.97f);
        private static readonly Color HeaderGold = new Color(0.95f, 0.78f, 0.27f, 1f);
        private static readonly Color BarCyan = new Color(0.24f, 0.72f, 0.88f, 1f);
        private static readonly Color BarReadyGreen = new Color(0.22f, 0.76f, 0.36f, 1f);

        private void Awake()
        {
            BuildUiHierarchy();
            HideAll();
        }

        private static Sprite GetOrCreateWhiteSprite()
        {
            if (s_WhiteSprite != null) return s_WhiteSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            s_WhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return s_WhiteSprite;
        }

        private void BuildUiHierarchy()
        {
            if (_panelRoot != null) return;

            GameObject canvasGo = new GameObject("CatapultFigcraftCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 45;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Top-Center Compact Papercraft Pressure Gauge Card
            _panelRoot = CreatePanel(canvasGo.transform, "CardboardStatusCard",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), new Vector2(540f, 96f), CardboardBrown);

            GameObject innerParchment = CreatePanel(_panelRoot.transform, "ParchmentInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -15f), new Vector2(516f, 46f), CreamParchment);

            GameObject headerRibbon = CreatePanel(_panelRoot.transform, "GoldHeaderBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(516f, 32f), HeaderGold);

            CreateTMP(headerRibbon.transform, "HeaderLabel", "TEKANAN DONGKRAK KATAPEL",
                18f, FontStyles.Bold, new Color(0.24f, 0.14f, 0.06f, 1f),
                new Vector2(0f, 0f), new Vector2(500f, 28f));

            // Pressure Bar Track (with real white sprite so Filled works cleanly from 0% -> 100%)
            GameObject track = CreatePanel(innerParchment.transform, "PressureTrack",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(486f, 30f), new Color(0.82f, 0.77f, 0.69f, 1f));

            GameObject fillGo = new GameObject("PressureFill");
            fillGo.transform.SetParent(track.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = new Vector2(3f, 3f);
            fillRt.offsetMax = new Vector2(-3f, -3f);
            _pressureFill = fillGo.AddComponent<Image>();
            _pressureFill.sprite = GetOrCreateWhiteSprite();
            _pressureFill.type = Image.Type.Filled;
            _pressureFill.fillMethod = Image.FillMethod.Horizontal;
            _pressureFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _pressureFill.fillAmount = 0f;
            _pressureFill.color = BarCyan;

            _pressureLabel = CreateTMP(track.transform, "PressurePct", "0%",
                16f, FontStyles.Bold, new Color(0.14f, 0.11f, 0.09f, 1f),
                new Vector2(0f, 0f), new Vector2(476f, 26f));

            // 2. Center Giant Launch Countdown Banner (3... 2... 1... MELUNCUR!)
            _countdownBanner = CreatePanel(canvasGo.transform, "CountdownBanner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 95f), new Vector2(460f, 128f), CardboardBrown);
            GameObject cdInner = CreatePanel(_countdownBanner.transform, "CountdownInner",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(436f, 104f), HeaderGold);
            _countdownText = CreateTMP(cdInner.transform, "CountdownTMP", "3",
                56f, FontStyles.Bold, new Color(0.22f, 0.11f, 0.04f, 1f),
                Vector2.zero, new Vector2(420f, 96f));
            _countdownBanner.SetActive(false);
        }

        public void ShowPumpAndBoardState(float pressure01, bool readyToBoard, bool polyInside, bool ollyInside)
        {
            HideAll();
        }

        public void ShowCountdown(string bigLabel)
        {
            HideAll();
        }

        public void HideAll()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
            if (_countdownBanner != null) _countdownBanner.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private static TextMeshProUGUI CreateTMP(Transform parent, string name, string txt, float fontSize, FontStyles style, Color col, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = txt;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = fontSize;
            return tmp;
        }
    }
}
