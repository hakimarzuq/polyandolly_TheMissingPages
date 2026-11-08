using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Scene Builder that creates the SC_MainMenu scene and updates Build Settings.
    /// Assembles Main Menu UI, ConfirmDialog, and JoinManagerPanel prefab.
    /// Non-destructive: preserves original active scene.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_MainMenu.unity";
        private const string JoinManagerPrefabPath = "Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab";
        private const string SettingsPanelPrefabPath = "Assets/Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Poly & Olly/Build Main Menu Scene (SC_MainMenu)")]
        public static void BuildMainMenuScene()
        {
            Debug.Log("<color=cyan>[MainMenuSceneBuilder]</color> Starting SC_MainMenu scene generation...");

            // Make sure JoinManagerPanel and SettingsPanel prefabs are up to date
            if (!File.Exists(JoinManagerPrefabPath))
            {
                JoinManagerPrefabBuilder.BuildPrefab();
            }
            if (!File.Exists(SettingsPanelPrefabPath))
            {
                SettingsPanelPrefabBuilder.BuildPrefab();
            }

            Scene originalScene = SceneManager.GetActiveScene();
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(newScene);

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            // 1. Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.09f, 1f); // Deep Midnight Slate
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camObj.AddComponent<AudioListener>();

            // 2. EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // 3. Canvas
            GameObject canvasObj = new GameObject("MainMenuCanvas", typeof(RectTransform));
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 2f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // 4. Background
            GameObject bgObj = CreateUIElement("Background", canvasObj.transform);
            SetFullStretch(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.06f, 0.08f, 0.12f, 1f);

            // 5. Main Menu Container (Title + Menu Buttons)
            GameObject menuContainer = CreateUIElement("MainMenuPanel", canvasObj.transform);
            RectTransform menuRt = menuContainer.GetComponent<RectTransform>();
            SetFullStretch(menuRt);

            // Title Box
            GameObject titleBox = CreateUIElement("TitleBox", menuContainer.transform);
            RectTransform titleBoxRt = titleBox.GetComponent<RectTransform>();
            titleBoxRt.anchorMin = new Vector2(0.5f, 0.72f);
            titleBoxRt.anchorMax = new Vector2(0.5f, 0.72f);
            titleBoxRt.pivot = new Vector2(0.5f, 0.5f);
            titleBoxRt.sizeDelta = new Vector2(1200f, 240f);

            TMP_Text titleText = CreateText("GameTitle", titleBox.transform, font, 76f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            titleText.text = "POLY & OLLY";
            RectTransform tRt = titleText.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.45f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            TMP_Text subText = CreateText("GameSubtitle", titleBox.transform, font, 32f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center);
            subText.text = "THE MISSING PAGES";
            RectTransform sRt = subText.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.15f);
            sRt.anchorMax = new Vector2(1f, 0.50f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            TMP_Text taglineText = CreateText("Tagline", titleBox.transform, font, 20f, FontStyles.Italic,
                new Color(0.6f, 0.85f, 1f, 0.9f), TextAlignmentOptions.Center);
            taglineText.text = "â€” A Geometric Co-op Adventure â€”";
            RectTransform tagRt = taglineText.GetComponent<RectTransform>();
            tagRt.anchorMin = new Vector2(0f, 0f);
            tagRt.anchorMax = new Vector2(1f, 0.20f);
            tagRt.offsetMin = Vector2.zero;
            tagRt.offsetMax = Vector2.zero;

            // Buttons Container
            GameObject btnBox = CreateUIElement("ButtonsContainer", menuContainer.transform);
            RectTransform btnBoxRt = btnBox.GetComponent<RectTransform>();
            btnBoxRt.anchorMin = new Vector2(0.5f, 0.32f);
            btnBoxRt.anchorMax = new Vector2(0.5f, 0.32f);
            btnBoxRt.pivot = new Vector2(0.5f, 0.5f);
            btnBoxRt.sizeDelta = new Vector2(480f, 320f);

            var vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            Button btnNewGame = CreateMenuButton("Btn_NewGame", btnBox.transform, font, "NEW GAME", new Color(0.12f, 0.45f, 0.85f, 0.95f));
            Button btnContinue = CreateMenuButton("Btn_Continue", btnBox.transform, font, "CONTINUE", new Color(0.85f, 0.45f, 0.12f, 0.95f));
            Button btnSetting = CreateMenuButton("Btn_Setting", btnBox.transform, font, "SETTING", new Color(0.20f, 0.24f, 0.30f, 0.95f));
            Button btnExit = CreateMenuButton("Btn_Exit", btnBox.transform, font, "EXIT", new Color(0.35f, 0.15f, 0.15f, 0.95f));

            var menuNav = menuContainer.AddComponent<MenuNavigator>();
            var buttonsList = new List<Button> { btnNewGame, btnContinue, btnSetting, btnExit };
            SetField(menuNav, "menuButtons", buttonsList);

            // 6. Confirm Dialog Modal
            GameObject dialogRoot = CreateUIElement("ConfirmDialog", canvasObj.transform);
            SetFullStretch(dialogRoot.GetComponent<RectTransform>());
            Image dialogBackdrop = dialogRoot.AddComponent<Image>();
            dialogBackdrop.color = new Color(0f, 0f, 0f, 0.82f); // Modal overlay

            GameObject dialogBox = CreateUIElement("DialogBox", dialogRoot.transform);
            RectTransform boxRt = dialogBox.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(650f, 320f);
            Image boxImg = dialogBox.AddComponent<Image>();
            boxImg.color = new Color(0.12f, 0.15f, 0.20f, 0.98f);

            TMP_Text dTitle = CreateText("DialogTitle", dialogBox.transform, font, 28f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform dtRt = dTitle.GetComponent<RectTransform>();
            dtRt.anchorMin = new Vector2(0f, 0.75f);
            dtRt.anchorMax = new Vector2(1f, 1f);
            dtRt.offsetMin = Vector2.zero;
            dtRt.offsetMax = Vector2.zero;
            dTitle.text = "MULAI GAME BARU?";

            TMP_Text dMsg = CreateText("DialogMessage", dialogBox.transform, font, 20f, FontStyles.Normal,
                new Color(0.9f, 0.9f, 0.95f, 1f), TextAlignmentOptions.Center);
            RectTransform dmRt = dMsg.GetComponent<RectTransform>();
            dmRt.anchorMin = new Vector2(0.05f, 0.35f);
            dmRt.anchorMax = new Vector2(0.95f, 0.75f);
            dmRt.offsetMin = Vector2.zero;
            dmRt.offsetMax = Vector2.zero;
            dMsg.text = "Anda setuju untuk menghapus progress sebelumnya dan mengulang dari awal?";

            // Dialog Buttons Box
            GameObject dBtnBox = CreateUIElement("DialogButtonsBox", dialogBox.transform);
            RectTransform dBtnBoxRt = dBtnBox.GetComponent<RectTransform>();
            dBtnBoxRt.anchorMin = new Vector2(0.5f, 0.18f);
            dBtnBoxRt.anchorMax = new Vector2(0.5f, 0.18f);
            dBtnBoxRt.pivot = new Vector2(0.5f, 0.5f);
            dBtnBoxRt.sizeDelta = new Vector2(520f, 60f);

            Button btnCancel = CreateMenuButton("Btn_Cancel", dBtnBox.transform, font, "BATAL", new Color(0.25f, 0.28f, 0.35f, 0.95f));
            RectTransform cRt = btnCancel.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(0.48f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            Button btnConfirm = CreateMenuButton("Btn_Confirm", dBtnBox.transform, font, "YA, MULAI BARU", new Color(0.75f, 0.22f, 0.20f, 0.95f));
            RectTransform cfRt = btnConfirm.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.52f, 0f);
            cfRt.anchorMax = new Vector2(1f, 1f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;

            var dialogNav = dialogRoot.AddComponent<MenuNavigator>();
            SetField(dialogNav, "menuButtons", new List<Button> { btnCancel, btnConfirm });

            var confirmDialogComp = dialogRoot.AddComponent<ConfirmDialog>();
            SetField(confirmDialogComp, "titleText", dTitle);
            SetField(confirmDialogComp, "messageText", dMsg);
            SetField(confirmDialogComp, "confirmButton", btnConfirm);
            SetField(confirmDialogComp, "cancelButton", btnCancel);
            SetField(confirmDialogComp, "confirmButtonText", btnConfirm.GetComponentInChildren<TMP_Text>());
            SetField(confirmDialogComp, "cancelButtonText", btnCancel.GetComponentInChildren<TMP_Text>());
            SetField(confirmDialogComp, "navigator", dialogNav);

            dialogRoot.SetActive(false);

            // 7. Join Manager Panel Prefab Instance
            GameObject jmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JoinManagerPrefabPath);
            GameObject jmInstance = PrefabUtility.InstantiatePrefab(jmPrefab, canvasObj.transform) as GameObject;
            jmInstance.name = "JoinManagerPanel";
            jmInstance.SetActive(false);

            var jmController = jmInstance.GetComponent<JoinManagerController>();

            // 8. Settings Panel Prefab Instance
            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath);
            if (settingsPrefab == null)
            {
                settingsPrefab = SettingsPanelPrefabBuilder.BuildPrefab();
            }
            GameObject settingsInstance = PrefabUtility.InstantiatePrefab(settingsPrefab, canvasObj.transform) as GameObject;
            settingsInstance.name = "SettingsPanel";
            settingsInstance.SetActive(false);

            // 9. MainMenuController component on Canvas
            var mainController = canvasObj.AddComponent<MainMenuController>();
            SetField(mainController, "menuContainer", menuContainer);
            SetField(mainController, "menuNavigator", menuNav);
            SetField(mainController, "newGameButton", btnNewGame);
            SetField(mainController, "continueButton", btnContinue);
            SetField(mainController, "continueButtonText", btnContinue.GetComponentInChildren<TMP_Text>());
            SetField(mainController, "settingButton", btnSetting);
            SetField(mainController, "exitButton", btnExit);
            SetField(mainController, "joinManager", jmController);
            SetField(mainController, "confirmDialog", confirmDialogComp);
            SetField(mainController, "settingsPanel", settingsInstance);

            // Save Scene
            EditorSceneManager.SaveScene(newScene, ScenePath);
            Debug.Log($"<color=green>[MainMenuSceneBuilder]</color> Scene saved to '{ScenePath}'!");

            // Restore Active Scene
            if (originalScene.IsValid())
            {
                EditorSceneManager.CloseScene(newScene, true);
                SceneManager.SetActiveScene(originalScene);
            }

            // 9. Update EditorBuildSettings
            UpdateBuildSettings(ScenePath);
        }

        public static void UpdateBuildSettings(string mainScenePath)
        {
            var editorScenes = new List<EditorBuildSettingsScene>();

            // Scene 0: SC_MainMenu
            editorScenes.Add(new EditorBuildSettingsScene(mainScenePath, true));

            // Chapter scenes (Revisi versions first, then legacy as fallback)
            string[] chapters = new string[]
            {
                "Assets/Scenes/SC_Chapter1-Revisi.unity",
                "Assets/Scenes/SC_Chapter2-Revisi.unity",
                "Assets/Scenes/SC_Chapter3-Revisi.unity",
                "Assets/Scenes/SC_Chapter4-Revisi.unity",
                "Assets/Scenes/SC_Chapter5-Revisi.unity",
                "Assets/Scenes/SC_Chapter1.unity",
                "Assets/Scenes/SC_Chapter2.unity",
                "Assets/Scenes/SC_Chapter3.unity",
                "Assets/Scenes/SC_Chapter4.unity",
                "Assets/Scenes/SC_Chapter5.unity"
            };

            for (int i = 0; i < chapters.Length; i++)
            {
                if (File.Exists(chapters[i]))
                {
                    editorScenes.Add(new EditorBuildSettingsScene(chapters[i], true));
                }
            }

            EditorBuildSettings.scenes = editorScenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>[MainMenuSceneBuilder]</color> EditorBuildSettings updated! SC_MainMenu is now Index 0, total registered scenes: {editorScenes.Count}.");
        }

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIElement(name, parent);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.extraPadding = true;
            return tmp;
        }

        private static Button CreateMenuButton(string name, Transform parent, TMP_FontAsset font, string label, Color bgColor)
        {
            GameObject btnObj = CreateUIElement(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(380f, 65f);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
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
