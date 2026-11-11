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
    /// Builds the PauseMenuCanvas prefab with full pause menu UI, MenuNavigator,
    /// and embedded JoinManagerPanel overlay (for in-game Reassign).
    /// Saves to:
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

        [MenuItem("Tools/Poly & Olly/Build Pause Menu Canvas Prefab")]
        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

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

            // 2. Modal Backdrop
            GameObject backdropObj = CreateUIObj("ModalBackdrop", root.transform);
            SetFullStretch(backdropObj.GetComponent<RectTransform>());
            Image backdropImg = backdropObj.AddComponent<Image>();
            backdropImg.color = new Color(0.02f, 0.03f, 0.05f, 0.85f);

            // 3. Pause Menu Box Panel
            GameObject boxObj = CreateUIObj("PauseMenuPanel", backdropObj.transform);
            RectTransform boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(560f, 580f);

            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.10f, 0.13f, 0.18f, 0.98f);

            // Title "PAUSED"
            TMP_Text titleTmp = CreateText("TitleText", boxObj.transform, font, 52f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform tRt = titleTmp.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -24f);
            tRt.sizeDelta = new Vector2(-40f, 65f);
            titleTmp.text = "PAUSED";

            // Buttons Container
            GameObject btnBox = CreateUIObj("ButtonsContainer", boxObj.transform);
            RectTransform btnBoxRt = btnBox.GetComponent<RectTransform>();
            btnBoxRt.anchorMin = new Vector2(0.5f, 0.46f);
            btnBoxRt.anchorMax = new Vector2(0.5f, 0.46f);
            btnBoxRt.pivot = new Vector2(0.5f, 0.5f);
            btnBoxRt.sizeDelta = new Vector2(420f, 380f);

            var vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            Button btnResume = CreateMenuButton("Btn_Resume", btnBox.transform, font, "RESUME", new Color(0.12f, 0.45f, 0.85f, 0.95f));
            Button btnJournal = CreateMenuButton("Btn_Journal", btnBox.transform, font, "JURNAL", new Color(0.15f, 0.65f, 0.45f, 0.95f));
            Button btnControl = CreateMenuButton("Btn_Control", btnBox.transform, font, "KONTROL", new Color(0.85f, 0.65f, 0.12f, 0.95f));
            Button btnSetting = CreateMenuButton("Btn_Setting", btnBox.transform, font, "SETTING", new Color(0.20f, 0.24f, 0.30f, 0.95f));
            Button btnBack = CreateMenuButton("Btn_Back", btnBox.transform, font, "KEMBALI KE MENU", new Color(0.40f, 0.14f, 0.14f, 0.95f));

            var menuNav = boxObj.AddComponent<MenuNavigator>();
            var btnList = new List<Button> { btnResume, btnJournal, btnControl, btnSetting, btnBack };
            SetField(menuNav, "menuButtons", btnList);

            // Footer Control Hint
            TMP_Text hintTmp = CreateText("FooterHintText", boxObj.transform, font, 15f, FontStyles.Normal,
                new Color(0.75f, 0.82f, 0.92f, 0.95f), TextAlignmentOptions.Center);
            RectTransform hRt = hintTmp.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 16f);
            hRt.sizeDelta = new Vector2(-30f, 32f);
            hintTmp.text = "<color=#FFE066>[Esc] / [☰]</color> Lanjut   |   <color=#FFE066>[W/S] / [D-Pad]</color> Navigasi   |   <color=#FFE066>[Space] / [A]</color> Pilih";

            // 4. Embedded JoinManagerPanel for in-game Reassign
            GameObject jmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JoinManagerPrefabPath);
            if (jmPrefab == null)
            {
                jmPrefab = JoinManagerPrefabBuilder.BuildPrefab();
            }

            GameObject jmInstance = PrefabUtility.InstantiatePrefab(jmPrefab, root.transform) as GameObject;
            jmInstance.name = "JoinManagerOverlay";
            jmInstance.SetActive(false);

            var jmController = jmInstance.GetComponent<JoinManagerController>();

            // 5. Embedded SettingsPanel
            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath);
            if (settingsPrefab == null)
            {
                settingsPrefab = SettingsPanelPrefabBuilder.BuildPrefab();
            }

            GameObject settingsInstance = PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform) as GameObject;
            settingsInstance.name = "SettingsPanel";
            settingsInstance.SetActive(false);

            // 6. Embedded JournalPanel
            GameObject journalInstance = BuildJournalPanel(root.transform, font);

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

            // Save Prefab to UI prefabs and Resources prefabs
            GameObject mainPrefab = PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
            PrefabUtility.SaveAsPrefabAsset(root, ResourcesPrefabPath);

            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[PauseMenuPrefabBuilder]</color> Successfully built PauseMenuCanvas prefab at '{MainPrefabPath}' and '{ResourcesPrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return mainPrefab;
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
            return tmp;
        }

        private static Button CreateMenuButton(string name, Transform parent, TMP_FontAsset font, string label, Color bgColor)
        {
            GameObject btnObj = CreateUIObj(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 60f);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txt.GetComponent<RectTransform>());
            txt.text = label;

            return btn;
        }

        private static GameObject BuildJournalPanel(Transform parent, TMP_FontAsset font)
        {
            GameObject panelObj = CreateUIObj("JournalPanel", parent);
            SetFullStretch(panelObj.GetComponent<RectTransform>());

            // Background Card - 100% Fullscreen
            GameObject boxObj = CreateUIObj("JournalBox", panelObj.transform);
            SetFullStretch(boxObj.GetComponent<RectTransform>());

            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.04f, 0.05f, 0.08f, 0.98f);

            // Header Title "JURNAL PEMBELAJARAN"
            TMP_Text titleTmp = CreateText("JournalTitle", boxObj.transform, font, 24f, FontStyles.Bold, new Color(0.2f, 0.9f, 1.0f, 1f), TextAlignmentOptions.MidlineLeft);
            RectTransform tRt = titleTmp.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.02f, 0.93f);
            tRt.anchorMax = new Vector2(0.35f, 0.99f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            titleTmp.text = "JURNAL PEMBELAJARAN";

            // Material Tabs Container (Horizontal)
            GameObject tabsObj = CreateUIObj("MaterialTabsContainer", boxObj.transform);
            RectTransform tabsRt = tabsObj.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0.35f, 0.93f);
            tabsRt.anchorMax = new Vector2(0.98f, 0.99f);
            tabsRt.offsetMin = Vector2.zero;
            tabsRt.offsetMax = Vector2.zero;

            var hlg = tabsObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Content Card Root
            GameObject cardObj = CreateUIObj("ContentCardRoot", boxObj.transform);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.01f, 0.075f);
            cardRt.anchorMax = new Vector2(0.99f, 0.93f);
            cardRt.offsetMin = Vector2.zero;
            cardRt.offsetMax = Vector2.zero;

            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.color = new Color(0.02f, 0.03f, 0.05f, 0.95f);

            // Active Material Title
            TMP_Text matTitleTmp = CreateText("MaterialTitle", cardObj.transform, font, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform mtRt = matTitleTmp.GetComponent<RectTransform>();
            mtRt.anchorMin = new Vector2(0f, 0.92f);
            mtRt.anchorMax = new Vector2(1f, 1f);
            mtRt.offsetMin = Vector2.zero;
            mtRt.offsetMax = Vector2.zero;

            // Image Display
            GameObject imgObj = CreateUIObj("PageImageDisplay", cardObj.transform);
            RectTransform imgRt = imgObj.GetComponent<RectTransform>();
            imgRt.anchorMin = new Vector2(0.005f, 0.005f);
            imgRt.anchorMax = new Vector2(0.995f, 0.995f);
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            Image pageImg = imgObj.AddComponent<Image>();
            pageImg.preserveAspect = true;

            // Fallback Text if no sprite
            TMP_Text fallbackTmp = CreateText("PageFallbackText", cardObj.transform, font, 22f, FontStyles.Normal, new Color(0.8f, 0.85f, 0.95f), TextAlignmentOptions.Center);
            SetFullStretch(fallbackTmp.GetComponent<RectTransform>(), 40f);
            fallbackTmp.gameObject.SetActive(false);

            // Prev Button (<)
            GameObject prevBtnObj = CreateUIObj("Btn_PrevPage", cardObj.transform);
            RectTransform pRt = prevBtnObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.01f, 0.42f);
            pRt.anchorMax = new Vector2(0.05f, 0.58f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            Image pImg = prevBtnObj.AddComponent<Image>();
            pImg.color = new Color(0.2f, 0.3f, 0.45f, 0.9f);
            Button prevBtn = prevBtnObj.AddComponent<Button>();
            TMP_Text pTxt = CreateText("Label", prevBtnObj.transform, font, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(pTxt.GetComponent<RectTransform>());
            pTxt.text = "<";

            // Next Button (>)
            GameObject nextBtnObj = CreateUIObj("Btn_NextPage", cardObj.transform);
            RectTransform nRt = nextBtnObj.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.95f, 0.42f);
            nRt.anchorMax = new Vector2(0.99f, 0.58f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;
            Image nImg = nextBtnObj.AddComponent<Image>();
            nImg.color = new Color(0.2f, 0.3f, 0.45f, 0.9f);
            Button nextBtn = nextBtnObj.AddComponent<Button>();
            TMP_Text nTxt = CreateText("Label", nextBtnObj.transform, font, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(nTxt.GetComponent<RectTransform>());
            nTxt.text = ">";

            // Page Indicator Text
            TMP_Text pageIndTmp = CreateText("PageIndicatorText", boxObj.transform, font, 18f, FontStyles.Bold, new Color(0.2f, 0.9f, 1.0f), TextAlignmentOptions.MidlineLeft);
            RectTransform piRt = pageIndTmp.GetComponent<RectTransform>();
            piRt.anchorMin = new Vector2(0.02f, 0.015f);
            piRt.anchorMax = new Vector2(0.20f, 0.065f);
            piRt.offsetMin = Vector2.zero;
            piRt.offsetMax = Vector2.zero;

            // Empty Message Root
            GameObject emptyObj = CreateUIObj("EmptyMessageRoot", boxObj.transform);
            SetFullStretch(emptyObj.GetComponent<RectTransform>(), 40f);
            TMP_Text emptyTmp = CreateText("EmptyText", emptyObj.transform, font, 24f, FontStyles.Normal, new Color(0.7f, 0.75f, 0.85f), TextAlignmentOptions.Center);
            SetFullStretch(emptyTmp.GetComponent<RectTransform>());
            emptyTmp.text = "Belum ada materi yang dipelajari.\nSelesaikan checkpoint untuk mengumpulkan materi di jurnal.";
            emptyObj.SetActive(false);

            // Back Button
            Button backBtn = CreateMenuButton("Btn_Back", boxObj.transform, font, "[Y] TUTUP", new Color(0.40f, 0.14f, 0.14f, 0.95f));
            RectTransform bRt = backBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.80f, 0.015f);
            bRt.anchorMax = new Vector2(0.98f, 0.065f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            // Footer Hint
            TMP_Text hintTmp = CreateText("FooterHintText", boxObj.transform, font, 15f, FontStyles.Normal, new Color(0.75f, 0.82f, 0.92f, 0.95f), TextAlignmentOptions.Center);
            RectTransform fhRt = hintTmp.GetComponent<RectTransform>();
            fhRt.anchorMin = new Vector2(0.22f, 0.015f);
            fhRt.anchorMax = new Vector2(0.78f, 0.065f);
            fhRt.offsetMin = Vector2.zero;
            fhRt.offsetMax = Vector2.zero;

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
