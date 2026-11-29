using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PolyAndOlly.UI
{
    public enum PromptColorVariant
    {
        Cobalt,
        Orange,
        Green,
        Crimson
    }

    public struct KeyCapTagRefs
    {
        public Image keyCapImage;
        public RectTransform keyCapRect;
        public TextMeshProUGUI keyText;
        public Image actionTagImage;
        public RectTransform actionTagRect;
        public TextMeshProUGUI actionText;
    }

    /// <summary>
    /// Shared Storybook Papercraft theme colors & cached Resources sprite helpers
    /// used across runtime HUDs, World-Space prompts, Dialogs, and Ending overlays.
    /// </summary>
    public static class TearawayHudThemeHelper
    {
        public static readonly Color PaperCream     = new Color(0.980f, 0.965f, 0.933f, 1f); // #FAF6EE
        public static readonly Color PaperAmber     = new Color(0.980f, 0.910f, 0.729f, 1f); // #FAE8BA
        public static readonly Color InkSepia       = new Color(0.141f, 0.098f, 0.071f, 1f); // #241912
        public static readonly Color InkBrownSoft   = new Color(0.286f, 0.212f, 0.153f, 1f); // #493627
        public static readonly Color KraftHardcover = new Color(0.482f, 0.314f, 0.188f, 1f); // #7B5030
        public static readonly Color BlueprintNavy  = new Color(0.035f, 0.188f, 0.392f, 0.96f); // #093064
        public static readonly Color CrumpledCobalt = new Color(0.192f, 0.525f, 0.820f, 1f); // #3186D1
        public static readonly Color SunflowerGold  = new Color(0.961f, 0.808f, 0.275f, 1f); // #F5CE46
        public static readonly Color OllyOrange     = new Color(0.918f, 0.510f, 0.094f, 1f); // #EA8218
        public static readonly Color LeafGreen      = new Color(0.302f, 0.631f, 0.275f, 1f); // #4DA146
        public static readonly Color CrimsonRibbon  = new Color(0.847f, 0.208f, 0.298f, 1f); // #D8354C

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static string SanitizeSupportedDisplayText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                // Strip surrogate emoji pairs & unsupported pictographs (e.g., robot, lightning) so TMP never renders '□'
                if (char.IsSurrogate(ch)) continue;
                if (ch >= '\u2600' && ch <= '\u27BF') continue;
                if (ch >= '\uFE00' && ch <= '\uFE0F') continue;
                sb.Append(ch);
            }
            return sb.ToString().Trim();
        }

        public static Sprite LoadSprite(string relativeResourcePath)
        {
            if (string.IsNullOrEmpty(relativeResourcePath)) return null;
            if (_cache.TryGetValue(relativeResourcePath, out Sprite cached) && cached != null)
            {
                return cached;
            }

            string fullPath = "UI/TearawayUI/" + relativeResourcePath;
            Sprite sp = Resources.Load<Sprite>(fullPath);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(fullPath);
                if (tex != null)
                {
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }

            if (sp != null) _cache[relativeResourcePath] = sp;
            return sp;
        }

        public static Color GetVariantFallbackColor(PromptColorVariant variant)
        {
            switch (variant)
            {
                case PromptColorVariant.Orange: return OllyOrange;
                case PromptColorVariant.Green: return LeafGreen;
                case PromptColorVariant.Crimson: return CrimsonRibbon;
                default: return CrumpledCobalt;
            }
        }

        public static string GetKeyCapResourcePath(PromptColorVariant variant)
        {
            switch (variant)
            {
                case PromptColorVariant.Orange: return "InGameHUD/hud_keycap_orange";
                case PromptColorVariant.Green: return "InGameHUD/hud_keycap_green";
                case PromptColorVariant.Crimson: return "InGameHUD/hud_keycap_crimson";
                default: return "InGameHUD/hud_keycap_cobalt";
            }
        }

        public static string GetCraftButtonResourcePath(PromptColorVariant variant)
        {
            switch (variant)
            {
                case PromptColorVariant.Orange: return "InGameHUD/hud_craft_btn_amber";
                case PromptColorVariant.Green: return "InGameHUD/hud_craft_btn_green";
                case PromptColorVariant.Crimson: return "InGameHUD/hud_craft_btn_crimson";
                default: return "InGameHUD/hud_craft_btn_cobalt";
            }
        }

        /// <summary>
        /// Applies a Tearaway paper texture sprite onto a uGUI Image with graceful fallback tint.
        /// </summary>
        public static void ApplyPaperImage(Image img, string relativeResourcePath, Color fallbackColor, bool preserveAspect = false)
        {
            if (img == null) return;
            Sprite sp = LoadSprite(relativeResourcePath);
            if (sp != null)
            {
                img.sprite = sp;
                img.color = Color.white;
                img.preserveAspect = preserveAspect;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        /// <summary>
        /// Applies a 9-sliced Storybook Papercraft sprite onto an Image (for buttons and strips).
        /// </summary>
        public static void ApplySlicedSprite(Image img, string relativeResourcePath, Color fallbackColor)
        {
            if (img == null) return;
            Sprite sp = LoadSprite(relativeResourcePath);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        /// <summary>
        /// Styles an Image + optional Button with the unified Poly & Olly Storybook rounded cardstock look.
        /// </summary>
        public static void ApplyCraftButtonVisual(Image img, Button btn, PromptColorVariant variant)
        {
            if (img == null) return;
            ApplySlicedSprite(img, GetCraftButtonResourcePath(variant), GetVariantFallbackColor(variant));
            if (btn != null)
            {
                btn.transition = Selectable.Transition.ColorTint;
                btn.targetGraphic = img;
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1f, 0.96f, 0.85f, 1f);
                cb.pressedColor = new Color(0.84f, 0.80f, 0.72f, 1f);
                cb.selectedColor = new Color(1f, 0.96f, 0.85f, 1f);
                cb.disabledColor = new Color(0.65f, 0.65f, 0.65f, 0.6f);
                cb.colorMultiplier = 1f;
                cb.fadeDuration = 0.08f;
                btn.colors = cb;
            }
        }

        /// <summary>
        /// Builds or updates the original 2-part Poly & Olly Storybook prompt visual:
        /// Left Origami Keycap Stamp + Right Stitched Cream Bookmark Tag (no Tearaway hexagon).
        /// </summary>
        public static KeyCapTagRefs EnsureKeyCapTagVisual(
            Transform container,
            string keyText,
            string actionText,
            PromptColorVariant variant,
            float badgeHeight,
            float keyFontSize,
            float actionFontSize,
            out float computedWidth,
            string tagResourcePath = "InGameHUD/hud_action_tag_cream")
        {
            KeyCapTagRefs refs = new KeyCapTagRefs();
            computedWidth = badgeHeight;
            if (container == null) return refs;

            // Ensure Right Action Tag first (renders behind KeyCapBadge)
            Transform tagT = container.Find("ActionTagStrip");
            GameObject tagGo = tagT != null ? tagT.gameObject : new GameObject("ActionTagStrip", typeof(RectTransform));
            if (tagT == null) tagGo.transform.SetParent(container, false);
            refs.actionTagRect = tagGo.GetComponent<RectTransform>() ?? tagGo.AddComponent<RectTransform>();
            refs.actionTagImage = tagGo.GetComponent<Image>() ?? tagGo.AddComponent<Image>();
            ApplySlicedSprite(refs.actionTagImage, tagResourcePath, PaperCream);
            refs.actionTagImage.raycastTarget = true;

            Transform actTxtT = tagGo.transform.Find("ActionText");
            GameObject actTxtGo = actTxtT != null ? actTxtT.gameObject : new GameObject("ActionText", typeof(RectTransform));
            if (actTxtT == null) actTxtGo.transform.SetParent(tagGo.transform, false);
            RectTransform actTxtRt = actTxtGo.GetComponent<RectTransform>() ?? actTxtGo.AddComponent<RectTransform>();
            refs.actionText = actTxtGo.GetComponent<TextMeshProUGUI>() ?? actTxtGo.AddComponent<TextMeshProUGUI>();
            refs.actionText.fontSize = actionFontSize;
            refs.actionText.fontStyle = FontStyles.Bold;
            refs.actionText.alignment = TextAlignmentOptions.MidlineLeft;
            refs.actionText.textWrappingMode = TextWrappingModes.NoWrap;
            refs.actionText.color = InkSepia;
            refs.actionText.raycastTarget = false;

            // Ensure Left Origami Keycap Stamp on top
            Transform keyT = container.Find("KeyCapBadge");
            GameObject keyGo = keyT != null ? keyT.gameObject : new GameObject("KeyCapBadge", typeof(RectTransform));
            if (keyT == null) keyGo.transform.SetParent(container, false);
            keyGo.transform.SetAsLastSibling();
            refs.keyCapRect = keyGo.GetComponent<RectTransform>() ?? keyGo.AddComponent<RectTransform>();
            refs.keyCapImage = keyGo.GetComponent<Image>() ?? keyGo.AddComponent<Image>();
            ApplySlicedSprite(refs.keyCapImage, GetKeyCapResourcePath(variant), GetVariantFallbackColor(variant));
            refs.keyCapImage.raycastTarget = false;

            Transform keyTxtT = keyGo.transform.Find("KeyText");
            GameObject keyTxtGo = keyTxtT != null ? keyTxtT.gameObject : new GameObject("KeyText", typeof(RectTransform));
            if (keyTxtT == null) keyTxtGo.transform.SetParent(keyGo.transform, false);
            RectTransform keyTxtRt = keyTxtGo.GetComponent<RectTransform>() ?? keyTxtGo.AddComponent<RectTransform>();
            keyTxtRt.anchorMin = Vector2.zero;
            keyTxtRt.anchorMax = Vector2.one;
            keyTxtRt.offsetMin = new Vector2(4f, 3f);
            keyTxtRt.offsetMax = new Vector2(-4f, -1f);
            refs.keyText = keyTxtGo.GetComponent<TextMeshProUGUI>() ?? keyTxtGo.AddComponent<TextMeshProUGUI>();
            refs.keyText.fontSize = keyFontSize;
            refs.keyText.enableAutoSizing = true;
            refs.keyText.fontSizeMin = Mathf.Max(10f, keyFontSize * 0.55f);
            refs.keyText.fontSizeMax = keyFontSize;
            refs.keyText.fontStyle = FontStyles.Bold;
            refs.keyText.alignment = TextAlignmentOptions.Center;
            refs.keyText.textWrappingMode = TextWrappingModes.NoWrap;
            refs.keyText.color = PaperCream;
            refs.keyText.raycastTarget = false;

            string safeKey = SanitizeSupportedDisplayText(keyText);
            string safeAction = SanitizeSupportedDisplayText(actionText);
            refs.keyText.text = string.IsNullOrEmpty(safeKey) ? "E" : safeKey;
            refs.actionText.text = safeAction;

            float measuredKey = refs.keyText.GetPreferredValues(refs.keyText.text).x;
            float keyWidth = Mathf.Max(badgeHeight, measuredKey + badgeHeight * 0.45f);

            refs.keyCapRect.anchorMin = new Vector2(0f, 0.5f);
            refs.keyCapRect.anchorMax = new Vector2(0f, 0.5f);
            refs.keyCapRect.pivot = new Vector2(0f, 0.5f);
            refs.keyCapRect.anchoredPosition = Vector2.zero;
            refs.keyCapRect.sizeDelta = new Vector2(keyWidth, badgeHeight);

            bool hasAction = !string.IsNullOrEmpty(safeAction);
            tagGo.SetActive(hasAction);
            if (hasAction)
            {
                float overlap = badgeHeight * 0.24f;
                float tagHeight = badgeHeight * 0.88f;
                float leftPad = overlap + badgeHeight * 0.22f;
                float rightPad = badgeHeight * 0.54f;
                float measuredAct = refs.actionText.GetPreferredValues(safeAction).x;
                float tagWidth = Mathf.Max(badgeHeight * 1.4f, leftPad + measuredAct + rightPad);

                refs.actionTagRect.anchorMin = new Vector2(0f, 0.5f);
                refs.actionTagRect.anchorMax = new Vector2(0f, 0.5f);
                refs.actionTagRect.pivot = new Vector2(0f, 0.5f);
                refs.actionTagRect.anchoredPosition = new Vector2(keyWidth - overlap, -badgeHeight * 0.02f);
                refs.actionTagRect.sizeDelta = new Vector2(tagWidth, tagHeight);

                actTxtRt.anchorMin = Vector2.zero;
                actTxtRt.anchorMax = Vector2.one;
                actTxtRt.offsetMin = new Vector2(leftPad, 2f);
                actTxtRt.offsetMax = new Vector2(-rightPad * 0.65f, -2f);

                computedWidth = (keyWidth - overlap) + tagWidth;
            }
            else
            {
                computedWidth = keyWidth;
            }

            return refs;
        }
    }
}
