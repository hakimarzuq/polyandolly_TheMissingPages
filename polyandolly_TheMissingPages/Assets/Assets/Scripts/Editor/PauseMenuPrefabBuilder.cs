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
            boxRt.sizeDelta = new Vector2(540f, 520f);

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
            btnBoxRt.sizeDelta = new Vector2(420f, 310f);

            var vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            Button btnResume = CreateMenuButton("Btn_Resume", btnBox.transform, font, "RESUME", new Color(0.12f, 0.45f, 0.85f, 0.95f));
            Button btnControl = CreateMenuButton("Btn_Control", btnBox.transform, font, "KONTROL", new Color(0.85f, 0.65f, 0.12f, 0.95f));
            Button btnSetting = CreateMenuButton("Btn_Setting", btnBox.transform, font, "SETTING", new Color(0.20f, 0.24f, 0.30f, 0.95f));
            Button btnBack = CreateMenuButton("Btn_Back", btnBox.transform, font, "KEMBALI KE MENU", new Color(0.40f, 0.14f, 0.14f, 0.95f));

            var menuNav = boxObj.AddComponent<MenuNavigator>();
            var btnList = new List<Button> { btnResume, btnControl, btnSetting, btnBack };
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

            // 6. Connect PauseMenuController references
            SetField(controller, "pauseCanvasRoot", backdropObj);
            SetField(controller, "pauseMenuPanel", boxObj);
            SetField(controller, "menuNavigator", menuNav);
            SetField(controller, "resumeButton", btnResume);
            SetField(controller, "controlButton", btnControl);
            SetField(controller, "settingButton", btnSetting);
            SetField(controller, "backButton", btnBack);
            SetField(controller, "joinManagerOverlay", jmController);
            SetField(controller, "settingsPanel", settingsInstance);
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
