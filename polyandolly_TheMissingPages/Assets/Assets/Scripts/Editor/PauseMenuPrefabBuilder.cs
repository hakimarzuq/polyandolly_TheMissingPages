using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builds the authentic Tearaway Papercraft PauseMenuCanvas prefab:
    /// - Torn kraft vertical scroll with curved crimson header ribbon & Poly/Olly stickers (pause_scroll_panel.png)
    /// - 5 tactile torn-paper strip buttons (Resume/Green, Jurnal/Blue, Atur Kontroler/Orange, Pengaturan/Kraft, Menu Utama/Crimson)
    /// - Bottom taped hint ribbon (pause_hint_ribbon.png)
    /// - Embedded updated JoinManagerPanel (3D Idle Poly/Olly), 3-Tab SettingsPanel, and JournalPanelUI.
    /// Saves to BOTH:
    /// - Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab
    /// - Assets/Resources/Prefabs/PauseMenuCanvas.prefab
    /// </summary>
    public static class PauseMenuPrefabBuilder
    {
        private const string MainPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";
        private const string ResourcesPrefabPath = "Assets/Resources/Prefabs/PauseMenuCanvas.prefab";
        private const string JoinManagerPrefabPath = "Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab";
        private const string SettingsPanelPrefabPath = "Assets/Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string BoldFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";

        private const string PauseScrollPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_scroll_panel.png";
        private const string PauseHintRibbonPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_hint_ribbon.png";
        private const string PauseBtnGreenPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_green.png";
        private const string PauseBtnBluePath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_blue.png";
        private const string PauseBtnOrangePath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_orange.png";
        private const string PauseBtnKraftPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_corrugated.png";
        private const string PauseBtnCrimsonPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_crimson.png";
        private const string JournalBookShellPath = "Assets/Resources/UI/TearawayUI/Journal/journal_book_shell.png";
        private const string JournalHintBarPath = "Assets/Resources/UI/TearawayUI/Journal/journal_hint_bar.png";

        [MenuItem("Tools/Poly & Olly/Build Pause Menu Canvas Prefab")]
        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath)
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            TMP_FontAsset regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) ?? font;

            Sprite spScroll = AssetDatabase.LoadAssetAtPath<Sprite>(PauseScrollPath);
            Sprite spHintRibbon = AssetDatabase.LoadAssetAtPath<Sprite>(PauseHintRibbonPath);
            Sprite spBtnGreen = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnGreenPath);
            Sprite spBtnBlue = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnBluePath);
            Sprite spBtnOrange = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnOrangePath);
            Sprite spBtnKraft = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnKraftPath);
            Sprite spBtnCrimson = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnCrimsonPath);
            Sprite spJournalShell = AssetDatabase.LoadAssetAtPath<Sprite>(JournalBookShellPath);
            Sprite spJournalHint = AssetDatabase.LoadAssetAtPath<Sprite>(JournalHintBarPath);

            // 1. Root Canvas (sortingOrder = 100 to stay above gameplay HUD)
            GameObject root = new GameObject("PauseMenuCanvas", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            var controller = root.AddComponent<PauseMenuController>();

            // 2. Warm Storybook Scrim Backdrop
            GameObject backdropObj = CreateUIObj("ModalBackdrop", root.transform);
            SetFullStretch(backdropObj.GetComponent<RectTransform>());
            Image backdropImg = backdropObj.AddComponent<Image>();
            backdropImg.color = new Color(0.08f, 0.05f, 0.03f, 0.72f);

            // 3. Pause Menu Panel Container (Full-screen overlay holder so scroll + bottom hint ribbon stay aligned)
            GameObject boxObj = CreateUIObj("PauseMenuPanel", backdropObj.transform);
            SetFullStretch(boxObj.GetComponent<RectTransform>());

            // Torn Kraft Vertical Scroll Panel (with baked "PERMAINAN DIJEDA" crimson ribbon & Poly/Olly stickers)
            GameObject scrollObj = CreateUIObj("TearawayPauseScroll", boxObj.transform);
            SetCenterRect(scrollObj.GetComponent<RectTransform>(), 0f, 34f, 880f, 860f);
            Image scrollImg = scrollObj.AddComponent<Image>();
            scrollImg.sprite = spScroll;
            scrollImg.color = spScroll != null ? Color.white : new Color(0.65f, 0.48f, 0.34f, 0.98f);
            scrollImg.preserveAspect = true;
            scrollImg.raycastTarget = false;

            // Buttons Container inside the torn kraft scroll
            GameObject btnBox = CreateUIObj("ButtonsContainer", scrollObj.transform);
            SetFullStretch(btnBox.GetComponent<RectTransform>());

            Color creamText = new Color(0.99f, 0.97f, 0.92f, 1f);
            Color darkSepia = new Color(0.18f, 0.11f, 0.07f, 1f);

            Button btnResume = CreateTearawayPauseButton("Btn_Resume", btnBox.transform, spBtnGreen, font,
                "LANJUTKAN", new Vector2(0f, 174f), new Vector2(520f, 118f), -1.1f, creamText);
            Button btnJournal = CreateTearawayPauseButton("Btn_Journal", btnBox.transform, spBtnBlue, font,
                "BUKA JURNAL", new Vector2(0f, 66f), new Vector2(520f, 116f), 0.7f, creamText);
            Button btnControl = CreateTearawayPauseButton("Btn_Control", btnBox.transform, spBtnOrange, font,
                "ATUR KONTROLER", new Vector2(0f, -42f), new Vector2(520f, 116f), -0.8f, creamText);
            Button btnSetting = CreateTearawayPauseButton("Btn_Setting", btnBox.transform, spBtnKraft, font,
                "PENGATURAN", new Vector2(0f, -150f), new Vector2(520f, 116f), 0.6f, darkSepia);
            Button btnBack = CreateTearawayPauseButton("Btn_Back", btnBox.transform, spBtnCrimson, font,
                "KEMBALI KE MENU", new Vector2(0f, -258f), new Vector2(520f, 116f), -0.9f, creamText);

            var menuNav = boxObj.AddComponent<MenuNavigator>();
            var btnList = new List<Button> { btnResume, btnJournal, btnControl, btnSetting, btnBack };
            SetField(menuNav, "menuButtons", btnList);
            SetField(menuNav, "useScaleHighlight", true);
            SetField(menuNav, "useColorHighlight", false);
            SetField(menuNav, "normalScale", 1.0f);
            SetField(menuNav, "highlightScale", 1.06f);

            // Bottom Taped Hint Ribbon
            GameObject hintBgObj = CreateUIObj("FooterHintRibbon", boxObj.transform);
            SetCenterRect(hintBgObj.GetComponent<RectTransform>(), 0f, -460f, 980f, 82f);
            Image hintBgImg = hintBgObj.AddComponent<Image>();
            hintBgImg.sprite = spHintRibbon;
            hintBgImg.color = spHintRibbon != null ? Color.white : new Color(0.18f, 0.13f, 0.10f, 0.90f);
            hintBgImg.preserveAspect = true;
            hintBgImg.raycastTarget = false;

            TMP_Text hintTmp = CreateText("FooterHintText", hintBgObj.transform, regularFont, 16.5f, FontStyles.Bold,
                new Color(0.98f, 0.95f, 0.88f, 1f), TextAlignmentOptions.Center);
            SetFullStretch(hintTmp.GetComponent<RectTransform>());
            hintTmp.text = "<color=#FFE066>[Esc]</color> Lanjut   |   <color=#FFE066>[W / S / Panah]</color> Navigasi   |   <color=#FFE066>[Enter / Space]</color> Pilih";

            // 4. Embedded JoinManagerPanel for in-game Reassign (with 3D Idle Poly & Olly)
            GameObject jmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JoinManagerPrefabPath) ?? JoinManagerPrefabBuilder.BuildPrefab();
            GameObject jmInstance = PrefabUtility.InstantiatePrefab(jmPrefab, root.transform) as GameObject;
            jmInstance.name = "JoinManagerOverlay";
            jmInstance.SetActive(false);
            var jmController = jmInstance.GetComponent<JoinManagerController>();

            // 5. Embedded 3-Tab Tearaway SettingsPanel
            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath) ?? SettingsPanelPrefabBuilder.BuildPrefab();
            GameObject settingsInstance = PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform) as GameObject;
            settingsInstance.name = "SettingsPanel";
            settingsInstance.SetActive(false);

            // 6. Embedded Tearaway JournalPanel
            GameObject journalInstance = BuildJournalPanel(root.transform, font, regularFont, spJournalShell, spJournalHint);

            // 7. Connect PauseMenuController references
            SetField(controller, "pauseCanvasRoot", backdropObj);
            SetField(controller, "pauseMenuPanel", boxObj);
            SetField(controller, "menuNavigator", menuNav);
            SetField(controller, "resumeButton", btnResume);
            SetField(controller, "journalButton", btnJournal);
            SetField(controller, "controlButton", btnControl);
            SetField(controller, "settingButton", btnSetting);
            SetField(controller, "backButton", btnBack);
            SetField(controller, "tampilkanMenuJurnal", true);
            SetField(controller, "joinManagerOverlay", jmController);
            SetField(controller, "settingsPanel", settingsInstance);
            SetField(controller, "journalPanel", journalInstance.GetComponent<JournalPanelUI>());
            SetField(controller, "footerHintText", hintTmp);

            // Initially deactivate the canvas root so it's hidden on spawn
            backdropObj.SetActive(false);

            // Save Prefab to BOTH UI prefabs and Resources prefabs
            Directory.CreateDirectory(Path.GetDirectoryName(MainPrefabPath));
            Directory.CreateDirectory(Path.GetDirectoryName(ResourcesPrefabPath));
            GameObject mainPrefab = PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, ResourcesPrefabPath);

            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[PauseMenuPrefabBuilder]</color> Built Tearaway PauseMenuCanvas prefab at '{MainPrefabPath}' and '{ResourcesPrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return mainPrefab;
        }

        private static Button CreateTearawayPauseButton(string name, Transform parent, Sprite bgSprite, TMP_FontAsset font,
            string label, Vector2 pos, Vector2 size, float tiltDeg, Color labelColor)
        {
            GameObject btnObj = CreateUIObj(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            SetCenterRect(rt, pos.x, pos.y, size.x, size.y);

            Image img = btnObj.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = true;

            Button btn = btnObj.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 26f, FontStyles.Bold, labelColor, TextAlignmentOptions.Center);
            RectTransform trt = txt.GetComponent<RectTransform>();
            SetCenterRect(trt, 0f, 3f, 410f, 52f);
            trt.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
            txt.text = label;
            txt.raycastTarget = false;

            return btn;
        }

        private static GameObject BuildJournalPanel(Transform parent, TMP_FontAsset font, TMP_FontAsset regularFont, Sprite bookShell, Sprite hintBarSprite)
        {
            GameObject panelObj = CreateUIObj("JournalPanel", parent);
            SetFullStretch(panelObj.GetComponent<RectTransform>());

            GameObject boxObj = CreateUIObj("JournalBox", panelObj.transform);
            SetFullStretch(boxObj.GetComponent<RectTransform>());

            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.11f, 0.07f, 0.04f, 0.88f);

            TMP_Text titleTmp = CreateText("JournalTitle", boxObj.transform, font, 22f, FontStyles.Bold, new Color(0.98f, 0.85f, 0.38f, 1f), TextAlignmentOptions.MidlineLeft);
            RectTransform tRt = titleTmp.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.02f, 0.922f);
            tRt.anchorMax = new Vector2(0.28f, 0.992f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            titleTmp.text = "JURNAL PEMBELAJARAN";

            GameObject tabsObj = CreateUIObj("MaterialTabsContainer", boxObj.transform);
            RectTransform tabsRt = tabsObj.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0.29f, 0.924f);
            tabsRt.anchorMax = new Vector2(0.985f, 0.988f);
            tabsRt.offsetMin = Vector2.zero;
            tabsRt.offsetMax = Vector2.zero;

            var hlg = tabsObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            GameObject cardObj = CreateUIObj("ContentCardRoot", boxObj.transform);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0f, 0.070f);
            cardRt.anchorMax = new Vector2(1f, 0.912f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;
            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.color = new Color(0f, 0f, 0f, 0f);
            cardImg.raycastTarget = false;

            TMP_Text matTitleTmp = CreateText("MaterialTitle", cardObj.transform, font, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform mtRt = matTitleTmp.GetComponent<RectTransform>();
            mtRt.anchorMin = new Vector2(0f, 0.92f);
            mtRt.anchorMax = new Vector2(1f, 1f);
            mtRt.offsetMin = Vector2.zero;
            mtRt.offsetMax = Vector2.zero;

            GameObject imgObj = CreateUIObj("PageImageDisplay", cardObj.transform);
            RectTransform imgRt = imgObj.GetComponent<RectTransform>();
            imgRt.anchorMin = new Vector2(0.005f, 0.005f);
            imgRt.anchorMax = new Vector2(0.995f, 0.995f);
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            Image pageImg = imgObj.AddComponent<Image>();
            pageImg.preserveAspect = true;

            TMP_Text fallbackTmp = CreateText("PageFallbackText", cardObj.transform, regularFont, 22f, FontStyles.Normal, new Color(0.96f, 0.92f, 0.84f), TextAlignmentOptions.Center);
            SetFullStretch(fallbackTmp.GetComponent<RectTransform>(), 40f);
            fallbackTmp.gameObject.SetActive(false);

            GameObject prevBtnObj = CreateUIObj("Btn_PrevPage", cardObj.transform);
            RectTransform pRt = prevBtnObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.01f, 0.42f);
            pRt.anchorMax = new Vector2(0.05f, 0.58f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            Image pImg = prevBtnObj.AddComponent<Image>();
            pImg.color = new Color(0.84f, 0.48f, 0.16f, 0.95f);
            Button prevBtn = prevBtnObj.AddComponent<Button>();
            TMP_Text pTxt = CreateText("Label", prevBtnObj.transform, font, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(pTxt.GetComponent<RectTransform>());
            pTxt.text = "<";

            GameObject nextBtnObj = CreateUIObj("Btn_NextPage", cardObj.transform);
            RectTransform nRt = nextBtnObj.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.95f, 0.42f);
            nRt.anchorMax = new Vector2(0.99f, 0.58f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;
            Image nImg = nextBtnObj.AddComponent<Image>();
            nImg.color = new Color(0.84f, 0.48f, 0.16f, 0.95f);
            Button nextBtn = nextBtnObj.AddComponent<Button>();
            TMP_Text nTxt = CreateText("Label", nextBtnObj.transform, font, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(nTxt.GetComponent<RectTransform>());
            nTxt.text = ">";

            TMP_Text pageIndTmp = CreateText("PageIndicatorText", boxObj.transform, font, 18f, FontStyles.Bold, new Color(1f, 0.88f, 0.45f), TextAlignmentOptions.MidlineLeft);
            RectTransform piRt = pageIndTmp.GetComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0.02f, 0.015f);
            piRt.anchorMax = new Vector2(0.20f, 0.065f);
            piRt.offsetMin = Vector2.zero;
            piRt.offsetMax = Vector2.zero;

            // Empty Message Root with Tearaway Book Shell backdrop
            GameObject emptyObj = CreateUIObj("EmptyMessageRoot", boxObj.transform);
            SetFullStretch(emptyObj.GetComponent<RectTransform>(), 0f);
            if (bookShell != null)
            {
                GameObject shellBg = CreateUIObj("EmptyBookShell", emptyObj.transform);
                SetCenterRect(shellBg.GetComponent<RectTransform>(), 0f, 10f, 1520f, 860f);
                Image shImg = shellBg.AddComponent<Image>();
                shImg.sprite = bookShell;
                shImg.color = new Color(1f, 1f, 1f, 0.95f);
                shImg.preserveAspect = true;
                shImg.raycastTarget = false;
            }
            TMP_Text emptyTmp = CreateText("EmptyText", emptyObj.transform, font, 25f, FontStyles.Bold, new Color(0.24f, 0.16f, 0.10f, 1f), TextAlignmentOptions.Center);
            SetCenterRect(emptyTmp.GetComponent<RectTransform>(), 0f, 10f, 920f, 220f);
            emptyTmp.text = "Belum ada materi yang dipelajari.\nSelesaikan checkpoint untuk mengumpulkan materi di jurnal.";
            emptyObj.SetActive(false);

            // Back Button
            GameObject backBtnObj = CreateUIObj("Btn_Back", boxObj.transform);
            RectTransform bRt = backBtnObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.80f, 0.015f);
            bRt.anchorMax = new Vector2(0.98f, 0.065f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            Image bImg = backBtnObj.AddComponent<Image>();
            bImg.color = new Color(0.75f, 0.18f, 0.22f, 0.96f);
            Button backBtn = backBtnObj.AddComponent<Button>();
            TMP_Text bTxt = CreateText("Label", backBtnObj.transform, font, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(bTxt.GetComponent<RectTransform>());
            bTxt.text = "[Esc] TUTUP";

            // Footer Hint with subtle Tearaway ribbon
            GameObject footerBgObj = CreateUIObj("FooterHintBg", boxObj.transform);
            RectTransform fhBgRt = footerBgObj.GetComponent<RectTransform>();
            fhBgRt.anchorMin = new Vector2(0.20f, 0.010f);
            fhBgRt.anchorMax = new Vector2(0.80f, 0.070f);
            fhBgRt.offsetMin = Vector2.zero;
            fhBgRt.offsetMax = Vector2.zero;
            if (hintBarSprite != null)
            {
                Image fhImg = footerBgObj.AddComponent<Image>();
                fhImg.sprite = hintBarSprite;
                fhImg.preserveAspect = false;
                fhImg.raycastTarget = false;
            }

            TMP_Text hintTmp = CreateText("FooterHintText", footerBgObj.transform, regularFont, 15.5f, FontStyles.Bold, new Color(0.98f, 0.95f, 0.88f, 1f), TextAlignmentOptions.Center);
            SetFullStretch(hintTmp.GetComponent<RectTransform>());

            var journalUI = panelObj.AddComponent<JournalPanelUI>();
            SetField(journalUI, "journalTitleText", titleTmp);
            SetField(journalUI, "materialTabsContainer", tabsObj.transform);
            SetField(journalUI, "contentCardRoot", cardObj);
            SetField(journalUI, "emptyMessageRoot", emptyObj);
            SetField(journalUI, "emptyMessageText", emptyTmp);
            SetField(journalUI, "activeMaterialTitleText", matTitleTmp);
            SetField(journalUI, "pageImageDisplay", pageImg);
            SetField(journalUI, "pageFallbackText", fallbackTmp);
            SetField(journalUI, "pageIndicatorText", pageIndTmp);
            SetField(journalUI, "prevPageButton", prevBtn);
            SetField(journalUI, "nextPageButton", nextBtn);
            SetField(journalUI, "backButton", backBtn);
            SetField(journalUI, "footerHintText", hintTmp);

            panelObj.SetActive(false);
            return panelObj;
        }

        private static GameObject CreateUIObj(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIObj(name, parent);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.extraPadding = true;
            return tmp;
        }

        private static void SetCenterRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetFullStretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-padding, -padding);
            rt.offsetMax = new Vector2(padding, padding);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
