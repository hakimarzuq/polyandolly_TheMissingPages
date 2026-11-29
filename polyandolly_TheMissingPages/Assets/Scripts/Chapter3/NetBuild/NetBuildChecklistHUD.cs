using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// HUD checklist target bangunan yang ditampilkan di bagian atas layar.
    /// Memperlihatkan kuota bangun ruang yang sedang dibutuhkan dan progres perakitannya.
    /// </summary>
    public class NetBuildChecklistHUD : MonoBehaviour
    {
        public static NetBuildChecklistHUD Instance { get; private set; }

        [Header("UI Root & Canvas")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private CanvasGroup hudCanvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Transform chipsContainer;

        private StructureBuilder _currentBuilder;
        private NetBuildPhaseConfig _currentConfig;
        private readonly Dictionary<NetBuildShape, TMP_Text> _chipTexts = new Dictionary<NetBuildShape, TMP_Text>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            EnsureCanvasStructure();
        }

        private void EnsureCanvasStructure()
        {
            if (hudCanvas == null)
            {
                hudCanvas = GetComponentInChildren<Canvas>();
                if (hudCanvas == null)
                {
                    GameObject cGo = new GameObject("Checklist_Canvas");
                    cGo.transform.SetParent(transform, false);
                    hudCanvas = cGo.AddComponent<Canvas>();
                    hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    hudCanvas.sortingOrder = 50;

                    var scaler = cGo.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 0.5f;

                    cGo.AddComponent<GraphicRaycaster>();
                }
            }

            if (hudCanvasGroup == null)
            {
                hudCanvasGroup = hudCanvas.GetComponent<CanvasGroup>();
                if (hudCanvasGroup == null) hudCanvasGroup = hudCanvas.gameObject.AddComponent<CanvasGroup>();
            }

            if (chipsContainer == null)
            {
                Transform panelTr = hudCanvas.transform.Find("Compact_Counter_Panel");
                if (panelTr == null)
                {
                    GameObject panel = new GameObject("Compact_Counter_Panel");
                    panel.transform.SetParent(hudCanvas.transform, false);

                    RectTransform rt = panel.AddComponent<RectTransform>();
                    // Posisi simpel di kiri agak atas (tanpa judul banner atas tengah)
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.anchoredPosition = new Vector2(24f, -24f);
                    rt.sizeDelta = new Vector2(215f, 44f);

                    Image img = panel.AddComponent<Image>();
                    Sprite paperKraft = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_paper_kraft");
                    if (paperKraft != null)
                    {
                        img.sprite = paperKraft;
                        img.color = Color.white;
                    }
                    else
                    {
                        img.color = new Color(0.24f, 0.16f, 0.11f, 0.92f);
                    }
                    img.raycastTarget = false;

                    var vlg = panel.AddComponent<VerticalLayoutGroup>();
                    vlg.padding = new RectOffset(12, 12, 8, 8);
                    vlg.spacing = 6f;
                    vlg.childAlignment = TextAnchor.UpperLeft;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = false;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;

                    var csf = panel.AddComponent<ContentSizeFitter>();
                    csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    chipsContainer = rt;
                }
            }
        }

        public void BindPhase(NetBuildPhaseConfig config, StructureBuilder builder)
        {
            _currentConfig = config;
            _currentBuilder = builder;

            if (_currentBuilder != null)
            {
                _currentBuilder.OnSlotFilled -= HandleSlotFilled;
                _currentBuilder.OnSlotFilled += HandleSlotFilled;
            }

            RefreshHUD();
        }

        private void HandleSlotFilled(StructureSlot slot, GameObject solid)
        {
            RefreshHUD();
        }

        public void RefreshHUD()
        {
            if (_currentConfig == null) return;
            EnsureCanvasStructure();

            if (chipsContainer == null) return;

            // Bersihkan baris lama
            foreach (Transform child in chipsContainer)
            {
                Destroy(child.gameObject);
            }
            _chipTexts.Clear();

            if (_currentConfig.required == null) return;

            for (int i = 0; i < _currentConfig.required.Count; i++)
            {
                NetBuildShape shape = _currentConfig.required[i].shape;
                int needed = _currentConfig.required[i].count;

                int current = 0;
                int totalInStructure = 0;
                if (_currentBuilder != null)
                {
                    _currentBuilder.GetProgress(shape, out current, out totalInStructure);
                }

                GameObject rowObj = new GameObject($"Row_{shape}");
                rowObj.transform.SetParent(chipsContainer, false);

                RectTransform crt = rowObj.AddComponent<RectTransform>();
                crt.sizeDelta = new Vector2(190f, 28f);

                TextMeshProUGUI tmp = rowObj.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 18;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;

                Color c = NetBuildHelper.GetShapeColor(shape);
                string shapeName = NetBuildHelper.GetShapeDisplayName(shape);
                bool done = current >= needed;
                string suffix = done ? " <color=#45FF75>✓</color>" : "";
                tmp.text = $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{shapeName}</color> <color=#FFFFFF>{current}/{needed}</color>{suffix}";

                _chipTexts[shape] = tmp;
            }
        }

        public void SetVisible(bool visible)
        {
            if (hudCanvasGroup != null)
            {
                hudCanvasGroup.alpha = visible ? 1f : 0f;
                hudCanvasGroup.blocksRaycasts = false;
            }
        }
    }
}
