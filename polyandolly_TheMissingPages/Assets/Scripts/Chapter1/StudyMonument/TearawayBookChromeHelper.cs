using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;

namespace Chapter1.StudyMonument
{
    /// <summary>
    /// Shared helper for rendering Page 04 Tearaway Scrapbook UI spreads and
    /// pixel-aligned interactive chrome (crimson ribbon close button, orange prev/next buttons,
    /// dynamic cream page pill, and warm leather control hint strip) across both
    /// GeometryStudyGuideUI and JournalPanelUI.
    /// </summary>
    public static class TearawayBookChromeHelper
    {
        public const float BookWidth = 1600f;
        public const float BookHeight = 960f;
        public const float BookAspect = BookWidth / BookHeight;

        // Exact normalized anchor rects inside the 1600x960 transparent book spread
        // accounting for each 2x retina chrome sprite's baked drop-shadow padding:
        // - btn_close_ribbon.png (296x220 @2x => 148x110 @1x at [1413..1561, 112..222])
        public static readonly Vector2 CloseAnchorMin = new Vector2(1413f / BookWidth, 1f - 222f / BookHeight);
        public static readonly Vector2 CloseAnchorMax = new Vector2(1561f / BookWidth, 1f - 112f / BookHeight);

        // - btn_prev_orange.png (204x204 @2x => 102x102 @1x at [62..164, 768..870])
        public static readonly Vector2 PrevAnchorMin = new Vector2(62f / BookWidth, 1f - 870f / BookHeight);
        public static readonly Vector2 PrevAnchorMax = new Vector2(164f / BookWidth, 1f - 768f / BookHeight);

        // - btn_next_orange.png (204x204 @2x => 102x102 @1x at [1440..1542, 768..870])
        public static readonly Vector2 NextAnchorMin = new Vector2(1440f / BookWidth, 1f - 870f / BookHeight);
        public static readonly Vector2 NextAnchorMax = new Vector2(1542f / BookWidth, 1f - 768f / BookHeight);

        // - pill_page_counter.png (264x104 @2x => 132x52 @1x at [1320..1452, 822..874])
        public static readonly Vector2 PillAnchorMin = new Vector2(1320f / BookWidth, 1f - 874f / BookHeight);
        public static readonly Vector2 PillAnchorMax = new Vector2(1452f / BookWidth, 1f - 822f / BookHeight);

        // Tearaway Page 04 canonical palette colors
        public static readonly Color BackdropDimColor = new Color(0.11f, 0.07f, 0.04f, 0.80f);
        public static readonly Color JournalBackdropColor = new Color(0.11f, 0.07f, 0.04f, 0.88f);
        public static readonly Color HeaderLeatherColor = new Color(0.36f, 0.23f, 0.14f, 0.96f);   // #5C3B22
        public static readonly Color FooterLeatherColor = new Color(0.36f, 0.23f, 0.14f, 0.92f);   // #5C3B22
        public static readonly Color TabActiveColor = new Color(0.96f, 0.81f, 0.27f, 1.00f);       // #F5CE46
        public static readonly Color TabInactiveColor = new Color(0.93f, 0.88f, 0.79f, 0.96f);     // #EDE0CA
        public static readonly Color InkDarkBrown = new Color(0.17f, 0.13f, 0.09f, 1.00f);         // #2B2118
        public static readonly Color InkMediumBrown = new Color(0.36f, 0.23f, 0.14f, 1.00f);       // #5C3B22
        public static readonly Color InkCreamWhite = new Color(0.98f, 0.96f, 0.92f, 1.00f);        // #FAF5EC
        public static readonly Color AccentGoldText = new Color(0.98f, 0.85f, 0.38f, 1.00f);       // #FAD961

        private static Sprite _closeSprite;
        private static Sprite _prevSprite;
        private static Sprite _nextSprite;
        private static Sprite _pillSprite;
        private static bool _spritesLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            _closeSprite = null;
            _prevSprite = null;
            _nextSprite = null;
            _pillSprite = null;
            _spritesLoaded = false;
        }

        public static void EnsureSpritesLoaded()
        {
            if (_spritesLoaded && _closeSprite != null && _prevSprite != null && _nextSprite != null && _pillSprite != null)
                return;

            _closeSprite = Resources.Load<Sprite>("UI/TearawayMateri/btn_close_ribbon");
            _prevSprite = Resources.Load<Sprite>("UI/TearawayMateri/btn_prev_orange");
            _nextSprite = Resources.Load<Sprite>("UI/TearawayMateri/btn_next_orange");
            _pillSprite = Resources.Load<Sprite>("UI/TearawayMateri/pill_page_counter");
            _spritesLoaded = true;
        }

        public static Sprite CloseRibbonSprite { get { EnsureSpritesLoaded(); return _closeSprite; } }
        public static Sprite PrevOrangeSprite { get { EnsureSpritesLoaded(); return _prevSprite; } }
        public static Sprite NextOrangeSprite { get { EnsureSpritesLoaded(); return _nextSprite; } }
        public static Sprite PagePillSprite { get { EnsureSpritesLoaded(); return _pillSprite; } }

        /// <summary>
        /// Ensures a BookStageArea -> BookStage (AspectRatioFitter 5:3 FitInParent) hierarchy exists under parent.
        /// Returns the BookStage RectTransform whose 0..1 anchors map 1:1 to the 1600x960 spread PNG.
        /// </summary>
        public static RectTransform EnsureBookStage(Transform parent, Vector2 areaAnchorMin, Vector2 areaAnchorMax)
        {
            if (parent == null) return null;

            Transform areaT = parent.Find("TearawayBookArea");
            if (areaT == null)
            {
                var areaGo = new GameObject("TearawayBookArea", typeof(RectTransform));
                areaGo.transform.SetParent(parent, false);
                areaT = areaGo.transform;
            }
            areaT.gameObject.SetActive(true);

            var areaRt = areaT.GetComponent<RectTransform>();
            areaRt.anchorMin = areaAnchorMin;
            areaRt.anchorMax = areaAnchorMax;
            areaRt.offsetMin = Vector2.zero;
            areaRt.offsetMax = Vector2.zero;
            areaRt.pivot = new Vector2(0.5f, 0.5f);

            bool isNewStage = false;
            Transform stageT = areaT.Find("TearawayBookStage");
            if (stageT == null)
            {
                var stageGo = new GameObject("TearawayBookStage", typeof(RectTransform), typeof(AspectRatioFitter));
                stageGo.transform.SetParent(areaT, false);
                stageT = stageGo.transform;
                isNewStage = true;
            }
            stageT.gameObject.SetActive(true);

            var stageRt = stageT.GetComponent<RectTransform>();
            if (stageRt.anchorMin != Vector2.zero) stageRt.anchorMin = Vector2.zero;
            if (stageRt.anchorMax != Vector2.one) stageRt.anchorMax = Vector2.one;
            if (stageRt.pivot != new Vector2(0.5f, 0.5f)) stageRt.pivot = new Vector2(0.5f, 0.5f);

            // Penting: JANGAN sentuh offsetMin/offsetMax karena AspectRatioFitter (FitInParent) mengontrol sizeDelta.
            // Cukup kunci anchoredPosition = (0, 0) agar buku selalu diam tepat di tengah layar.
            if (isNewStage)
            {
                stageRt.sizeDelta = Vector2.zero;
            }
            stageRt.anchoredPosition = Vector2.zero;
            stageRt.localScale = Vector3.one;
            stageRt.localRotation = Quaternion.identity;

            var fitter = stageT.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = stageT.gameObject.AddComponent<AspectRatioFitter>();
            if (fitter.aspectMode != AspectRatioFitter.AspectMode.FitInParent)
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            if (!Mathf.Approximately(fitter.aspectRatio, BookAspect))
                fitter.aspectRatio = BookAspect;

            return stageRt;
        }

        /// <summary>
        /// Positions a spread Image to fill the 5:3 BookStage cleanly.
        /// </summary>
        public static void AttachSpreadImage(Image spreadImage, RectTransform bookStage)
        {
            if (spreadImage == null || bookStage == null) return;

            if (spreadImage.transform.parent != bookStage)
            {
                spreadImage.transform.SetParent(bookStage, false);
            }
            spreadImage.transform.SetAsFirstSibling();

            var rt = spreadImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);

            spreadImage.preserveAspect = true;
            spreadImage.color = Color.white;
            spreadImage.raycastTarget = false;
        }

        /// <summary>
        /// Styles and anchors a Unity Button to an exact Tearaway chrome sprite inside BookStage.
        /// </summary>
        public static void ApplyChromeButton(
            Button button,
            Sprite chromeSprite,
            RectTransform bookStage,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool hideChildTextWhenSpritePresent = true)
        {
            if (button == null || bookStage == null) return;

            if (button.transform.parent != bookStage)
            {
                button.transform.SetParent(bookStage, false);
            }
            button.transform.SetAsLastSibling();

            var rt = button.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
            }

            var img = button.GetComponent<Image>();
            if (img != null)
            {
                if (chromeSprite != null)
                {
                    img.sprite = chromeSprite;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                img.raycastTarget = true;
            }

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.0f, 0.96f, 0.86f, 1.0f);
            colors.pressedColor = new Color(0.86f, 0.78f, 0.68f, 1.0f);
            colors.selectedColor = new Color(1.0f, 0.96f, 0.86f, 1.0f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (chromeSprite != null && hideChildTextWhenSpritePresent)
            {
                var childTexts = button.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < childTexts.Length; i++)
                {
                    if (childTexts[i] != null)
                    {
                        childTexts[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Ensures the cream paper page counter pill sits at the exact bottom-right of the book
        /// and hosts the dynamic TMP_Text ("1 / 3") cleanly centered inside it.
        /// </summary>
        public static Image EnsurePageCounterPill(RectTransform bookStage, TMP_Text pageText)
        {
            if (bookStage == null || pageText == null) return null;

            Transform pillT = bookStage.Find("TearawayPagePill");
            if (pillT == null)
            {
                var pillGo = new GameObject("TearawayPagePill", typeof(RectTransform), typeof(Image));
                pillGo.transform.SetParent(bookStage, false);
                pillT = pillGo.transform;
            }
            pillT.gameObject.SetActive(true);
            pillT.SetAsLastSibling();

            var pillRt = pillT.GetComponent<RectTransform>();
            pillRt.anchorMin = PillAnchorMin;
            pillRt.anchorMax = PillAnchorMax;
            pillRt.offsetMin = Vector2.zero;
            pillRt.offsetMax = Vector2.zero;
            pillRt.pivot = new Vector2(0.5f, 0.5f);

            var pillImg = pillT.GetComponent<Image>();
            var sprite = PagePillSprite;
            if (sprite != null)
            {
                pillImg.sprite = sprite;
                pillImg.type = Image.Type.Simple;
                pillImg.preserveAspect = true;
                pillImg.color = Color.white;
            }
            else
            {
                pillImg.color = InkCreamWhite;
            }
            pillImg.raycastTarget = false;

            if (pageText.transform.parent != pillT)
            {
                pageText.transform.SetParent(pillT, false);
            }
            pageText.gameObject.SetActive(true);

            // Center text inside the visible cream paper pill area above the bottom drop shadow
            var txtRt = pageText.rectTransform;
            txtRt.anchorMin = new Vector2(0.08f, 0.23f);
            txtRt.anchorMax = new Vector2(0.92f, 0.88f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            txtRt.pivot = new Vector2(0.5f, 0.5f);

            pageText.alignment = TextAlignmentOptions.Center;
            pageText.color = InkDarkBrown;
            pageText.fontStyle = FontStyles.Bold;
            pageText.enableAutoSizing = true;
            pageText.fontSizeMin = 11f;
            pageText.fontSizeMax = 24f;
            pageText.raycastTarget = false;

            return pillImg;
        }

        /// <summary>
        /// Places a warm stitched-leather strip behind the control hint text at the bottom edge.
        /// </summary>
        public static void EnsureFooterHintStrip(Transform parent, TMP_Text footerText, Vector2 anchorMin, Vector2 anchorMax)
        {
            if (parent == null || footerText == null) return;

            Transform stripT = parent.Find("TearawayFooterStrip");
            if (stripT == null)
            {
                var stripGo = new GameObject("TearawayFooterStrip", typeof(RectTransform), typeof(Image));
                stripGo.transform.SetParent(parent, false);
                stripT = stripGo.transform;
            }
            stripT.gameObject.SetActive(true);
            stripT.SetAsLastSibling();

            var sRt = stripT.GetComponent<RectTransform>();
            sRt.anchorMin = anchorMin;
            sRt.anchorMax = anchorMax;
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            sRt.pivot = new Vector2(0.5f, 0.5f);

            var sImg = stripT.GetComponent<Image>();
            sImg.color = FooterLeatherColor;
            sImg.raycastTarget = false;

            if (footerText.transform.parent != stripT)
            {
                footerText.transform.SetParent(stripT, false);
            }
            footerText.gameObject.SetActive(true);

            var fRt = footerText.rectTransform;
            fRt.anchorMin = new Vector2(0.03f, 0.08f);
            fRt.anchorMax = new Vector2(0.97f, 0.92f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            footerText.alignment = TextAlignmentOptions.Center;
            footerText.color = InkCreamWhite;
            footerText.enableAutoSizing = true;
            footerText.fontSizeMin = 13f;
            footerText.fontSizeMax = 20f;
            footerText.raycastTarget = false;
        }

        public struct BookFooterActionSpec
        {
            public string keyText;
            public string actionText;
            public PromptColorVariant variant;
            public Action onClick;

            public BookFooterActionSpec(string keyText, string actionText, PromptColorVariant variant, Action onClick)
            {
                this.keyText = keyText;
                this.actionText = actionText;
                this.variant = variant;
                this.onClick = onClick;
            }
        }

        /// <summary>
        /// Renders centered clickable Storybook Keycap-Tag Pills (matching TutorialGuideUI) along the bottom bar
        /// of Materi / Jurnal screens without "Keyboard"/"Gamepad" text clutter.
        /// </summary>
        public static void EnsureBookKeyCapFooter(
            Transform parent,
            TMP_Text legacyFooterText,
            Vector2 anchorMin,
            Vector2 anchorMax,
            IReadOnlyList<BookFooterActionSpec> actions)
        {
            if (parent == null) return;

            if (legacyFooterText != null)
            {
                legacyFooterText.gameObject.SetActive(false);
            }

            Transform stripT = parent.Find("TearawayFooterStrip");
            if (stripT != null)
            {
                var stripImg = stripT.GetComponent<Image>();
                if (stripImg != null) stripImg.color = Color.clear;
            }

            Transform barT = parent.Find("TearawayBookFooterBar");
            if (barT == null)
            {
                var barGo = new GameObject("TearawayBookFooterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                barGo.transform.SetParent(parent, false);
                barT = barGo.transform;
            }
            barT.gameObject.SetActive(true);
            barT.SetAsLastSibling();

            var barRt = barT.GetComponent<RectTransform>();
            barRt.anchorMin = anchorMin;
            barRt.anchorMax = anchorMax;
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;
            barRt.pivot = new Vector2(0.5f, 0.5f);

            var hlg = barT.GetComponent<HorizontalLayoutGroup>() ?? barT.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 18f;
            hlg.padding = new RectOffset(8, 8, 2, 2);
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            int count = actions != null ? actions.Count : 0;
            for (int i = 0; i < count; i++)
            {
                BookFooterActionSpec spec = actions[i];
                string childName = $"FooterPill_{i}";
                Transform pillT = barT.Find(childName);
                GameObject pillGo = pillT != null
                    ? pillT.gameObject
                    : new GameObject(childName, typeof(RectTransform), typeof(LayoutElement));
                if (pillT == null)
                {
                    pillGo.transform.SetParent(barT, false);
                }
                pillGo.SetActive(true);

                var pillRt = pillGo.GetComponent<RectTransform>() ?? pillGo.AddComponent<RectTransform>();
                var refs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    pillRt,
                    spec.keyText,
                    spec.actionText,
                    spec.variant,
                    40f,
                    16f,
                    16f,
                    out float pillW,
                    "TutorialDialog/dialog_prompt_pill");

                pillRt.sizeDelta = new Vector2(pillW, 40f);
                var le = pillGo.GetComponent<LayoutElement>() ?? pillGo.AddComponent<LayoutElement>();
                le.preferredWidth = pillW;
                le.minWidth = pillW;
                le.preferredHeight = 40f;

                var btn = pillGo.GetComponent<Button>() ?? pillGo.AddComponent<Button>();
                btn.transition = Selectable.Transition.ColorTint;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                if (refs.actionTagImage != null)
                {
                    btn.targetGraphic = refs.actionTagImage;
                }
                btn.onClick.RemoveAllListeners();
                if (spec.onClick != null)
                {
                    Action cb = spec.onClick;
                    btn.onClick.AddListener(() => cb.Invoke());
                }
            }

            for (int i = count; i < barT.childCount; i++)
            {
                Transform extra = barT.GetChild(i);
                if (extra != null) extra.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Hides the keycap pill footer bar and restores legacy text strip (e.g. non-config Encyclopedia mode).
        /// </summary>
        public static void HideBookKeyCapFooter(Transform parent, TMP_Text legacyFooterText)
        {
            if (parent == null) return;
            Transform barT = parent.Find("TearawayBookFooterBar");
            if (barT != null)
            {
                barT.gameObject.SetActive(false);
            }
            if (legacyFooterText != null)
            {
                legacyFooterText.gameObject.SetActive(true);
            }
        }
    }
}
