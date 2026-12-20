using System.Collections;
using System.Collections.Generic;
using PolyAndOlly.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// HUD checklist target bangunan Tearaway Papercraft untuk Chapter 3 Fase 1, 2, & 3.
    /// Menampilkan target tiap fase beserta ikon bangun ruang papercraft dan progresnya,
    /// serta otomatis memudar & menghilang ketika seluruh kebutuhan pada fase aktif telah lengkap.
    /// </summary>
    public class NetBuildChecklistHUD : MonoBehaviour
    {
        public static NetBuildChecklistHUD Instance { get; private set; }

        [Header("UI Root & Canvas")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private CanvasGroup hudCanvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Transform chipsContainer;

        [Header("Auto-Hide Completion Rule")]
        [SerializeField] private float completeHoldSeconds = 0.85f;
        [SerializeField] private float completeFadeOutSeconds = 0.40f;

        private StructureBuilder _currentBuilder;
        private NetBuildPhaseConfig _currentConfig;
        private readonly Dictionary<NetBuildShape, TMP_Text> _chipTexts = new Dictionary<NetBuildShape, TMP_Text>();
        private Image _headerRibbonImg;
        private TextMeshProUGUI _headerRibbonText;
        private Image _totalPillImg;
        private TextMeshProUGUI _totalPillText;
        private Transform _rowsContainer;

        private bool _isLogicallyVisible;
        private bool _autoHiddenForCompletedPhase;
        private Coroutine _autoHideRoutine;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            EnsureCanvasStructure();
        }

        private void OnDisable()
        {
            StopAutoHideRoutine();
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
                hudCanvasGroup.blocksRaycasts = false;
            }

            if (_rowsContainer == null)
            {
                Transform existingCard = hudCanvas.transform.Find("Compact_Counter_Panel");
                if (existingCard != null && existingCard.Find("RowsContainer") == null)
                {
                    // Upgrade legacy flat counter panel cleanly
                    Destroy(existingCard.gameObject);
                    existingCard = null;
                }

                if (existingCard == null)
                {
                    BuildTearawayChecklistCard();
                }
                else
                {
                    chipsContainer = existingCard;
                    _rowsContainer = existingCard.Find("RowsContainer");
                    Transform hdrT = existingCard.Find("HeaderRow/HeaderRibbon");
                    if (hdrT != null)
                    {
                        _headerRibbonImg = hdrT.GetComponent<Image>();
                        _headerRibbonText = hdrT.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                    Transform totT = existingCard.Find("HeaderRow/TotalPill");
                    if (totT != null)
                    {
                        _totalPillImg = totT.GetComponent<Image>();
                        _totalPillText = totT.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                }
            }
        }

        private void BuildTearawayChecklistCard()
        {
            // Card root top-left
            GameObject card = new GameObject("Compact_Counter_Panel", typeof(RectTransform));
            card.transform.SetParent(hudCanvas.transform, false);

            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0f, 1f);
            cardRt.anchorMax = new Vector2(0f, 1f);
            cardRt.pivot = new Vector2(0f, 1f);
            cardRt.anchoredPosition = new Vector2(24f, -20f);
            cardRt.sizeDelta = new Vector2(316f, 96f);

            // Warm cardboard rim backing via Outline/Shadow feel + Cream Paper backdrop
            Image cardBg = card.AddComponent<Image>();
            Sprite creamSp = TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_paper_cream");
            if (creamSp != null)
            {
                cardBg.sprite = creamSp;
                cardBg.color = new Color(0.99f, 0.97f, 0.93f, 0.98f);
            }
            else
            {
                cardBg.color = TearawayHudThemeHelper.PaperCream;
            }
            cardBg.raycastTarget = false;

            Outline cardBorder = card.AddComponent<Outline>();
            cardBorder.effectColor = new Color(0.48f, 0.31f, 0.19f, 0.85f);
            cardBorder.effectDistance = new Vector2(2.2f, -2.2f);

            Shadow cardShadow = card.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0.18f, 0.10f, 0.05f, 0.35f);
            cardShadow.effectDistance = new Vector2(4f, -5f);

            var cardVlg = card.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(10, 10, 9, 10);
            cardVlg.spacing = 7f;
            cardVlg.childAlignment = TextAnchor.UpperLeft;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            var cardFitter = card.AddComponent<ContentSizeFitter>();
            cardFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            cardFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 1. Header Row: Phase Ribbon + Total Count Pill
            GameObject headerRow = new GameObject("HeaderRow", typeof(RectTransform));
            headerRow.transform.SetParent(card.transform, false);
            headerRow.GetComponent<RectTransform>().sizeDelta = new Vector2(296f, 32f);

            var hlg = headerRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Phase ribbon
            GameObject ribbonGo = new GameObject("HeaderRibbon", typeof(RectTransform));
            ribbonGo.transform.SetParent(headerRow.transform, false);
            var ribbonLe = ribbonGo.AddComponent<LayoutElement>();
            ribbonLe.flexibleWidth = 1f;
            ribbonLe.minHeight = 32f;

            _headerRibbonImg = ribbonGo.AddComponent<Image>();
            TearawayHudThemeHelper.ApplySlicedSprite(_headerRibbonImg, "InGameHUD/hud_strip_green", TearawayHudThemeHelper.LeafGreen);
            _headerRibbonImg.raycastTarget = false;

            GameObject ribbonTxtGo = new GameObject("HeaderText", typeof(RectTransform));
            ribbonTxtGo.transform.SetParent(ribbonGo.transform, false);
            RectTransform rtxtRt = ribbonTxtGo.GetComponent<RectTransform>();
            rtxtRt.anchorMin = Vector2.zero;
            rtxtRt.anchorMax = Vector2.one;
            rtxtRt.offsetMin = new Vector2(10f, 2f);
            rtxtRt.offsetMax = new Vector2(-8f, -2f);

            _headerRibbonText = ribbonTxtGo.AddComponent<TextMeshProUGUI>();
            _headerRibbonText.text = "FASE 1 : TANGGA BALOK";
            _headerRibbonText.fontSize = 13.5f;
            _headerRibbonText.fontStyle = FontStyles.Bold;
            _headerRibbonText.color = Color.white;
            _headerRibbonText.alignment = TextAlignmentOptions.Left;
            _headerRibbonText.textWrappingMode = TextWrappingModes.NoWrap;
            _headerRibbonText.overflowMode = TextOverflowModes.Ellipsis;
            _headerRibbonText.raycastTarget = false;
            titleText = _headerRibbonText;

            // Total Progress Pill
            GameObject totalPillGo = new GameObject("TotalPill", typeof(RectTransform));
            totalPillGo.transform.SetParent(headerRow.transform, false);
            var pillLe = totalPillGo.AddComponent<LayoutElement>();
            pillLe.preferredWidth = 74f;
            pillLe.minWidth = 74f;
            pillLe.minHeight = 32f;

            _totalPillImg = totalPillGo.AddComponent<Image>();
            _totalPillImg.color = TearawayHudThemeHelper.InkSepia;
            _totalPillImg.raycastTarget = false;

            GameObject pillTxtGo = new GameObject("TotalText", typeof(RectTransform));
            pillTxtGo.transform.SetParent(totalPillGo.transform, false);
            RectTransform ptxtRt = pillTxtGo.GetComponent<RectTransform>();
            ptxtRt.anchorMin = Vector2.zero;
            ptxtRt.anchorMax = Vector2.one;
            ptxtRt.sizeDelta = Vector2.zero;

            _totalPillText = pillTxtGo.AddComponent<TextMeshProUGUI>();
            _totalPillText.text = "0/6";
            _totalPillText.fontSize = 13.5f;
            _totalPillText.fontStyle = FontStyles.Bold;
            _totalPillText.color = TearawayHudThemeHelper.SunflowerGold;
            _totalPillText.alignment = TextAlignmentOptions.Center;
            _totalPillText.textWrappingMode = TextWrappingModes.NoWrap;
            _totalPillText.raycastTarget = false;

            // 2. Rows Container
            GameObject rowsGo = new GameObject("RowsContainer", typeof(RectTransform));
            rowsGo.transform.SetParent(card.transform, false);
            var rowsVlg = rowsGo.AddComponent<VerticalLayoutGroup>();
            rowsVlg.spacing = 6f;
            rowsVlg.childAlignment = TextAnchor.UpperLeft;
            rowsVlg.childControlWidth = true;
            rowsVlg.childControlHeight = false;
            rowsVlg.childForceExpandWidth = true;
            rowsVlg.childForceExpandHeight = false;

            var rowsFitter = rowsGo.AddComponent<ContentSizeFitter>();
            rowsFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            rowsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _rowsContainer = rowsGo.transform;
            chipsContainer = card.transform;
        }

        public void BindPhase(NetBuildPhaseConfig config, StructureBuilder builder)
        {
            bool phaseChanged = _currentConfig != config || _currentBuilder != builder;
            _currentConfig = config;
            _currentBuilder = builder;

            if (phaseChanged)
            {
                _autoHiddenForCompletedPhase = false;
                StopAutoHideRoutine();
            }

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

        public bool AreAllRequirementsComplete()
        {
            if (_currentBuilder != null && _currentBuilder.IsCompleted) return true;
            if (_currentConfig == null || _currentConfig.required == null || _currentConfig.required.Count == 0)
                return false;

            for (int i = 0; i < _currentConfig.required.Count; i++)
            {
                var req = _currentConfig.required[i];
                if (req.count <= 0) continue;

                int current = 0;
                if (_currentBuilder != null)
                {
                    _currentBuilder.GetProgress(req.shape, out current, out _);
                }
                if (current < req.count) return false;
            }
            return true;
        }

        public void RefreshHUD()
        {
            if (_currentConfig == null) return;
            EnsureCanvasStructure();

            if (_rowsContainer == null) return;

            for (int i = _rowsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_rowsContainer.GetChild(i).gameObject);
            }
            _chipTexts.Clear();

            int totalCurrent = 0;
            int totalNeeded = 0;
            bool allComplete = AreAllRequirementsComplete();

            // Header appearance by phase (1: Green, 2: Cobalt Blue, 3: Amber Orange)
            if (_headerRibbonImg != null)
            {
                if (allComplete)
                {
                    TearawayHudThemeHelper.ApplySlicedSprite(_headerRibbonImg, "InGameHUD/hud_strip_green", TearawayHudThemeHelper.LeafGreen);
                }
                else
                {
                    switch (_currentConfig.phaseIndex)
                    {
                        case 1:
                            TearawayHudThemeHelper.ApplyPaperImage(_headerRibbonImg, "InGameHUD/hud_paper_blue", TearawayHudThemeHelper.CrumpledCobalt);
                            break;
                        case 2:
                            TearawayHudThemeHelper.ApplySlicedSprite(_headerRibbonImg, "InGameHUD/hud_strip_orange", TearawayHudThemeHelper.OllyOrange);
                            break;
                        default:
                            TearawayHudThemeHelper.ApplySlicedSprite(_headerRibbonImg, "InGameHUD/hud_strip_green", TearawayHudThemeHelper.LeafGreen);
                            break;
                    }
                }
            }

            if (_headerRibbonText != null)
            {
                _headerRibbonText.text = ResolveHeaderTitle(_currentConfig);
            }

            if (_currentConfig.required != null)
            {
                for (int i = 0; i < _currentConfig.required.Count; i++)
                {
                    NetBuildShape shape = _currentConfig.required[i].shape;
                    int needed = _currentConfig.required[i].count;

                    int current = 0;
                    if (_currentBuilder != null)
                    {
                        _currentBuilder.GetProgress(shape, out current, out _);
                    }
                    int clampedCurrent = Mathf.Clamp(current, 0, needed);
                    totalCurrent += clampedCurrent;
                    totalNeeded += needed;

                    bool rowDone = current >= needed;
                    BuildChecklistRow(shape, clampedCurrent, needed, rowDone);
                }
            }

            if (_totalPillImg != null)
            {
                _totalPillImg.color = allComplete
                    ? new Color(0.11f, 0.37f, 0.13f, 1f)
                    : TearawayHudThemeHelper.InkSepia;
            }
            if (_totalPillText != null)
            {
                _totalPillText.text = allComplete ? "LENGKAP" : $"{totalCurrent}/{totalNeeded}";
                _totalPillText.color = allComplete
                    ? new Color(0.75f, 0.99f, 0.78f, 1f)
                    : TearawayHudThemeHelper.SunflowerGold;
            }

            // Completion Auto-Hide Rule:
            // When everything required for the active phase is complete, briefly show completion then fade & hide cleanly.
            if (allComplete)
            {
                if (!_autoHiddenForCompletedPhase)
                {
                    _autoHiddenForCompletedPhase = true;
                    if (_isLogicallyVisible && gameObject.activeInHierarchy && hudCanvasGroup != null && hudCanvasGroup.alpha > 0.05f)
                    {
                        StopAutoHideRoutine();
                        _autoHideRoutine = StartCoroutine(AutoHideAfterCompleteRoutine());
                    }
                    else
                    {
                        ApplyCanvasAlphaImmediate(0f);
                    }
                }
            }
            else if (_autoHiddenForCompletedPhase)
            {
                _autoHiddenForCompletedPhase = false;
                StopAutoHideRoutine();
                if (_isLogicallyVisible)
                {
                    ApplyCanvasAlphaImmediate(1f);
                }
            }
        }

        private void BuildChecklistRow(NetBuildShape shape, int current, int needed, bool done)
        {
            GameObject rowObj = new GameObject($"Row_{shape}", typeof(RectTransform));
            rowObj.transform.SetParent(_rowsContainer, false);
            rowObj.GetComponent<RectTransform>().sizeDelta = new Vector2(296f, 38f);

            Image rowBg = rowObj.AddComponent<Image>();
            Sprite creamSp = TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_paper_cream");
            if (creamSp != null)
            {
                rowBg.sprite = creamSp;
                rowBg.color = done ? new Color(0.74f, 0.89f, 0.70f, 1f) : GetRowPastelTint(shape);
            }
            else
            {
                rowBg.color = done ? new Color(0.74f, 0.89f, 0.70f, 1f) : GetRowPastelTint(shape);
            }
            rowBg.raycastTarget = false;

            var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 10, 4, 4);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // 1. Papercraft 3D Shape Icon
            GameObject iconGo = new GameObject("ShapeIcon", typeof(RectTransform));
            iconGo.transform.SetParent(rowObj.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(28f, 28f);
            var iconLe = iconGo.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 28f;
            iconLe.preferredHeight = 28f;

            Image iconImg = iconGo.AddComponent<Image>();
            Sprite shapeSprite = LoadShapeIconSprite(shape);
            if (shapeSprite != null)
            {
                iconImg.sprite = shapeSprite;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
            }
            else
            {
                iconImg.color = NetBuildHelper.GetShapeColor(shape);
            }
            iconImg.raycastTarget = false;

            // 2. Shape Display Name
            GameObject nameGo = new GameObject("ShapeName", typeof(RectTransform));
            nameGo.transform.SetParent(rowObj.transform, false);
            nameGo.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 28f);
            var nameLe = nameGo.AddComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.preferredHeight = 28f;

            TextMeshProUGUI nameTmp = nameGo.AddComponent<TextMeshProUGUI>();
            nameTmp.text = NetBuildHelper.GetShapeDisplayName(shape);
            nameTmp.fontSize = 16f;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.color = TearawayHudThemeHelper.InkSepia;
            nameTmp.alignment = TextAlignmentOptions.Left;
            nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
            nameTmp.overflowMode = TextOverflowModes.Ellipsis;
            nameTmp.raycastTarget = false;

            // 3. Progress Count (ASCII-only to prevent missing TMP glyph warnings)
            GameObject cntGo = new GameObject("ShapeCount", typeof(RectTransform));
            cntGo.transform.SetParent(rowObj.transform, false);
            cntGo.GetComponent<RectTransform>().sizeDelta = new Vector2(82f, 28f);
            var cntLe = cntGo.AddComponent<LayoutElement>();
            cntLe.preferredWidth = 82f;
            cntLe.preferredHeight = 28f;

            TextMeshProUGUI cntTmp = cntGo.AddComponent<TextMeshProUGUI>();
            cntTmp.text = done ? $"{current}/{needed} OK" : $"{current}/{needed}";
            cntTmp.fontSize = 16f;
            cntTmp.fontStyle = FontStyles.Bold;
            cntTmp.color = done ? new Color(0.11f, 0.37f, 0.13f, 1f) : TearawayHudThemeHelper.InkSepia;
            cntTmp.alignment = TextAlignmentOptions.Right;
            cntTmp.textWrappingMode = TextWrappingModes.NoWrap;
            cntTmp.raycastTarget = false;

            _chipTexts[shape] = cntTmp;
        }

        private static string ResolveHeaderTitle(NetBuildPhaseConfig cfg)
        {
            if (cfg != null && !string.IsNullOrEmpty(cfg.phaseTitle))
            {
                return cfg.phaseTitle.ToUpperInvariant();
            }
            int idx = cfg != null ? cfg.phaseIndex : 0;
            switch (idx)
            {
                case 0: return "FASE 1 : TANGGA BALOK";
                case 1: return "FASE 2 : JEMBATAN PILAR";
                default: return "FASE 3 : ISTANA KERAJAAN";
            }
        }

        private static Color GetRowPastelTint(NetBuildShape shape)
        {
            switch (shape)
            {
                case NetBuildShape.Balok:   return new Color(0.99f, 0.91f, 0.80f, 1f); // Soft Orange cream
                case NetBuildShape.Tabung:  return new Color(0.85f, 0.94f, 0.98f, 1f); // Soft Cyan cream
                case NetBuildShape.Kerucut: return new Color(0.99f, 0.95f, 0.78f, 1f); // Soft Sunflower yellow
                case NetBuildShape.Prisma:  return new Color(0.98f, 0.86f, 0.91f, 1f); // Soft Rose magenta
                default:                    return TearawayHudThemeHelper.PaperCream;
            }
        }

        private static Sprite LoadShapeIconSprite(NetBuildShape shape)
        {
            switch (shape)
            {
                case NetBuildShape.Balok:   return TearawayHudThemeHelper.LoadSprite("InGameHUD/icon_net_balok");
                case NetBuildShape.Tabung:  return TearawayHudThemeHelper.LoadSprite("InGameHUD/icon_net_tabung");
                case NetBuildShape.Kerucut: return TearawayHudThemeHelper.LoadSprite("InGameHUD/icon_net_kerucut");
                case NetBuildShape.Prisma:  return TearawayHudThemeHelper.LoadSprite("InGameHUD/icon_net_prisma");
                default: return null;
            }
        }

        private void StopAutoHideRoutine()
        {
            if (_autoHideRoutine != null)
            {
                StopCoroutine(_autoHideRoutine);
                _autoHideRoutine = null;
            }
        }

        private IEnumerator AutoHideAfterCompleteRoutine()
        {
            if (completeHoldSeconds > 0f)
            {
                yield return new WaitForSeconds(completeHoldSeconds);
            }

            float fadeDur = Mathf.Max(0.05f, completeFadeOutSeconds);
            float elapsed = 0f;
            float startAlpha = hudCanvasGroup != null ? hudCanvasGroup.alpha : 1f;
            while (elapsed < fadeDur)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / fadeDur));
                ApplyCanvasAlphaImmediate(a);
                yield return null;
            }

            ApplyCanvasAlphaImmediate(0f);
            _isLogicallyVisible = false;
            _autoHideRoutine = null;
        }

        private void ApplyCanvasAlphaImmediate(float alpha)
        {
            if (hudCanvasGroup != null)
            {
                hudCanvasGroup.alpha = alpha;
                hudCanvasGroup.blocksRaycasts = false;
            }
        }

        public void SetVisible(bool visible)
        {
            EnsureCanvasStructure();
            if (visible && AreAllRequirementsComplete())
            {
                // Auto-hide rule: never keep checklist visible if the phase requirements are already complete
                _isLogicallyVisible = false;
                _autoHiddenForCompletedPhase = true;
                StopAutoHideRoutine();
                ApplyCanvasAlphaImmediate(0f);
                return;
            }

            _isLogicallyVisible = visible;
            StopAutoHideRoutine();
            if (visible)
            {
                _autoHiddenForCompletedPhase = false;
            }
            ApplyCanvasAlphaImmediate(visible ? 1f : 0f);
        }
    }
}
