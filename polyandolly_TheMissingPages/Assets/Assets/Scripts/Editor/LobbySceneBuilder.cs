using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Scene Builder that creates the LocalLobbyPrototype scene with full UI layout,
    /// device scanner, join manager, and UI controller properly wired.
    /// Non-destructive: saves to Assets/Scenes/LocalLobbyPrototype.unity without modifying other scenes.
    /// </summary>
    [InitializeOnLoad]
    public static class LobbySceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/LocalLobbyPrototype.unity";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        static LobbySceneBuilder()
        {
            // Automatically build the prototype scene on next editor tick if it does not exist yet
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath))
                {
                    BuildLobbyScene();
                }
            };
        }

        [MenuItem("Tools/Poly & Olly/Build Local Lobby Prototype Scene")]
        public static void BuildLobbyScene()
        {
            Debug.Log("<color=cyan>[LobbySceneBuilder]</color> Starting Lobby Prototype Scene generation...");

            // 1. Create a clean scene additively so we don't disturb the user's active scene
            Scene originalActiveScene = SceneManager.GetActiveScene();
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(newScene);

            // 2. Load default TMP Font
            TMP_FontAsset defaultFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (defaultFont == null)
            {
                defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            // 3. Create Camera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f, 1f); // Deep Midnight Blue
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camObj.AddComponent<AudioListener>();

            // 4. Create EventSystem with New Input System Module
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            // 5. Create Canvas
            GameObject canvasObj = new GameObject("LobbyCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // 6. Background Image
            GameObject bgObj = CreateUIObj("Background", canvasObj.transform);
            SetStretch(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.06f, 0.08f, 0.12f, 1f);

            // 7. Header Panel (Title & Subtitle)
            GameObject headerObj = CreateUIObj("HeaderPanel", canvasObj.transform);
            RectTransform headerRect = headerObj.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.5f, 1f);
            headerRect.anchorMax = new Vector2(0.5f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -25f);
            headerRect.sizeDelta = new Vector2(1800f, 110f);

            TMP_Text titleText = CreateText(headerObj.transform, "TitleText", "LOCAL CO-OP LOBBY", 50f, FontStyles.Bold, new Color(0.97f, 0.98f, 0.99f), TextAlignmentOptions.Center, defaultFont);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.45f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            TMP_Text subtitleText = CreateText(headerObj.transform, "SubtitleText", "Poly & Olly: The Missing Pages • Dynamic Device Detection & Local Player Joining", 20f, FontStyles.Normal, new Color(0.58f, 0.64f, 0.72f), TextAlignmentOptions.Center, defaultFont);
            RectTransform subRect = subtitleText.GetComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(1f, 0.45f);
            subRect.offsetMin = Vector2.zero;
            subRect.offsetMax = Vector2.zero;

            // 8. Device Status Box (Top Bar)
            GameObject devBoxObj = CreateUIObj("DeviceStatusPanel", canvasObj.transform);
            RectTransform devBoxRect = devBoxObj.GetComponent<RectTransform>();
            devBoxRect.anchorMin = new Vector2(0.5f, 1f);
            devBoxRect.anchorMax = new Vector2(0.5f, 1f);
            devBoxRect.pivot = new Vector2(0.5f, 1f);
            devBoxRect.anchoredPosition = new Vector2(0f, -145f);
            devBoxRect.sizeDelta = new Vector2(1480f, 80f);

            Image devBoxBg = devBoxObj.AddComponent<Image>();
            devBoxBg.color = new Color(0.09f, 0.13f, 0.20f, 0.95f); // Slate-900

            TMP_Text devCountText = CreateText(devBoxObj.transform, "DeviceCountText", "1 Keyboard • 0 Controllers", 20f, FontStyles.Bold, new Color(0.22f, 0.74f, 0.97f), TextAlignmentOptions.Left, defaultFont);
            RectTransform devCountRect = devCountText.GetComponent<RectTransform>();
            devCountRect.anchorMin = new Vector2(0.02f, 0.5f);
            devCountRect.anchorMax = new Vector2(0.35f, 1f);
            devCountRect.offsetMin = Vector2.zero;
            devCountRect.offsetMax = Vector2.zero;

            TMP_Text devListText = CreateText(devBoxObj.transform, "DeviceListText", "• Keyboard: Connected | • Controllers: None Connected", 17f, FontStyles.Normal, new Color(0.85f, 0.89f, 0.94f), TextAlignmentOptions.Left, defaultFont);
            RectTransform devListRect = devListText.GetComponent<RectTransform>();
            devListRect.anchorMin = new Vector2(0.02f, 0f);
            devListRect.anchorMax = new Vector2(0.98f, 0.5f);
            devListRect.offsetMin = Vector2.zero;
            devListRect.offsetMax = Vector2.zero;

            // 9. Player Slot Cards Container
            GameObject slotsContainerObj = CreateUIObj("SlotsContainer", canvasObj.transform);
            RectTransform slotsContainerRect = slotsContainerObj.GetComponent<RectTransform>();
            slotsContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            slotsContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            slotsContainerRect.pivot = new Vector2(0.5f, 0.5f);
            slotsContainerRect.anchoredPosition = new Vector2(0f, -20f);
            slotsContainerRect.sizeDelta = new Vector2(1480f, 480f);

            // SLOT 1 CARD (Left)
            GameObject slot1Card = CreateSlotCard(
                slotsContainerObj.transform,
                "Slot1_Card",
                -375f,
                "PLAYER 1",
                new Color(0.22f, 0.74f, 0.97f), // Cyan Header
                "Press SPACE / ENTER or Gamepad (A) to Join",
                defaultFont,
                out TMP_Text s1Title,
                out TMP_Text s1BadgeText,
                out Image s1BadgeBg,
                out TMP_Text s1DeviceText,
                out TMP_Text s1PromptText,
                out TMP_Text s1ControlsText);

            // SLOT 2 CARD (Right)
            GameObject slot2Card = CreateSlotCard(
                slotsContainerObj.transform,
                "Slot2_Card",
                375f,
                "PLAYER 2",
                new Color(0.96f, 0.25f, 0.37f), // Rose Header
                "Press R-SHIFT / NUM-ENTER or Gamepad (A) to Join",
                defaultFont,
                out TMP_Text s2Title,
                out TMP_Text s2BadgeText,
                out Image s2BadgeBg,
                out TMP_Text s2DeviceText,
                out TMP_Text s2PromptText,
                out TMP_Text s2ControlsText);

            // 10. Bottom Banner & Instructions Panel
            GameObject bottomObj = CreateUIObj("BottomPanel", canvasObj.transform);
            RectTransform bottomRect = bottomObj.GetComponent<RectTransform>();
            bottomRect.anchorMin = new Vector2(0.5f, 0f);
            bottomRect.anchorMax = new Vector2(0.5f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = new Vector2(0f, 25f);
            bottomRect.sizeDelta = new Vector2(1480f, 130f);

            Image bottomBg = bottomObj.AddComponent<Image>();
            bottomBg.color = new Color(0.09f, 0.13f, 0.20f, 0.95f);

            TMP_Text lobbyStatusText = CreateText(bottomObj.transform, "LobbyStatusText", "Waiting for players to join... (0/2)", 24f, FontStyles.Bold, new Color(0.98f, 0.75f, 0.14f), TextAlignmentOptions.Center, defaultFont);
            RectTransform statusRect = lobbyStatusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.02f, 0.55f);
            statusRect.anchorMax = new Vector2(0.98f, 0.95f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            TMP_Text bottomInstructionText = CreateText(bottomObj.transform, "BottomInstructionText",
                "<b>Profile 1 (WASD):</b> [Space / Enter] to Join | [Esc] to Leave   •   " +
                "<b>Profile 2 (Arrows):</b> [R-Shift / Num-Enter] to Join | [Del] to Leave   •   " +
                "<b>Gamepad:</b> [A / Start] to Join | [B / Back] to Leave",
                16f, FontStyles.Normal, new Color(0.58f, 0.64f, 0.72f), TextAlignmentOptions.Center, defaultFont);
            RectTransform instrRect = bottomInstructionText.GetComponent<RectTransform>();
            instrRect.anchorMin = new Vector2(0.02f, 0.08f);
            instrRect.anchorMax = new Vector2(0.98f, 0.52f);
            instrRect.offsetMin = Vector2.zero;
            instrRect.offsetMax = Vector2.zero;

            // 11. Create Lobby Managers GameObject & Components
            GameObject managerObj = new GameObject("LobbyManagers");
            DeviceScanner scanner = managerObj.AddComponent<DeviceScanner>();
            LocalPlayerJoinManager joinMgr = managerObj.AddComponent<LocalPlayerJoinManager>();
            LobbyUIController uiCtrl = managerObj.AddComponent<LobbyUIController>();

            // Wire up SerializedFields via SerializedObject
            SerializedObject joinMgrSO = new SerializedObject(joinMgr);
            joinMgrSO.FindProperty("deviceScanner").objectReferenceValue = scanner;
            joinMgrSO.ApplyModifiedProperties();

            SerializedObject uiCtrlSO = new SerializedObject(uiCtrl);
            uiCtrlSO.FindProperty("joinManager").objectReferenceValue = joinMgr;
            uiCtrlSO.FindProperty("deviceScanner").objectReferenceValue = scanner;

            uiCtrlSO.FindProperty("deviceListText").objectReferenceValue = devListText;
            uiCtrlSO.FindProperty("deviceHeaderCountText").objectReferenceValue = devCountText;

            uiCtrlSO.FindProperty("slot1Panel").objectReferenceValue = slot1Card;
            uiCtrlSO.FindProperty("slot1PlayerTitleText").objectReferenceValue = s1Title;
            uiCtrlSO.FindProperty("slot1StatusBadgeText").objectReferenceValue = s1BadgeText;
            uiCtrlSO.FindProperty("slot1BadgeBackground").objectReferenceValue = s1BadgeBg;
            uiCtrlSO.FindProperty("slot1DeviceNameText").objectReferenceValue = s1DeviceText;
            uiCtrlSO.FindProperty("slot1PromptText").objectReferenceValue = s1PromptText;
            uiCtrlSO.FindProperty("slot1ControlsSummaryText").objectReferenceValue = s1ControlsText;

            uiCtrlSO.FindProperty("slot2Panel").objectReferenceValue = slot2Card;
            uiCtrlSO.FindProperty("slot2PlayerTitleText").objectReferenceValue = s2Title;
            uiCtrlSO.FindProperty("slot2StatusBadgeText").objectReferenceValue = s2BadgeText;
            uiCtrlSO.FindProperty("slot2BadgeBackground").objectReferenceValue = s2BadgeBg;
            uiCtrlSO.FindProperty("slot2DeviceNameText").objectReferenceValue = s2DeviceText;
            uiCtrlSO.FindProperty("slot2PromptText").objectReferenceValue = s2PromptText;
            uiCtrlSO.FindProperty("slot2ControlsSummaryText").objectReferenceValue = s2ControlsText;

            uiCtrlSO.FindProperty("lobbyStatusText").objectReferenceValue = lobbyStatusText;
            uiCtrlSO.FindProperty("bottomInstructionText").objectReferenceValue = bottomInstructionText;
            uiCtrlSO.ApplyModifiedProperties();

            // 12. Save Scene
            string dir = Path.GetDirectoryName(ScenePath);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            EditorSceneManager.SaveScene(newScene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Restore original active scene and close newScene so user's workspace is undisturbed
            if (originalActiveScene.IsValid() && originalActiveScene != newScene)
            {
                SceneManager.SetActiveScene(originalActiveScene);
                EditorSceneManager.CloseScene(newScene, true);
            }

            Debug.Log($"<color=green>[LobbySceneBuilder]</color> Scene successfully created and saved to: <b>{ScenePath}</b>");
        }

        private static GameObject CreateSlotCard(
            Transform parent,
            string cardName,
            float posX,
            string defaultTitle,
            Color titleColor,
            string defaultPrompt,
            TMP_FontAsset font,
            out TMP_Text titleText,
            out TMP_Text badgeText,
            out Image badgeBg,
            out TMP_Text deviceText,
            out TMP_Text promptText,
            out TMP_Text controlsText)
        {
            GameObject cardObj = CreateUIObj(cardName, parent);
            RectTransform cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(posX, 0f);
            cardRect.sizeDelta = new Vector2(710f, 480f);

            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.09f, 0.13f, 0.20f, 0.95f); // Slate-900

            // Header Bar
            GameObject headerBar = CreateUIObj("CardHeader", cardObj.transform);
            RectTransform headerRect = headerBar.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 0.82f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(24f, 0f);
            headerRect.offsetMax = new Vector2(-24f, -16f);

            titleText = CreateText(headerBar.transform, "PlayerTitle", defaultTitle, 32f, FontStyles.Bold, titleColor, TextAlignmentOptions.Left, font);
            RectTransform titleRect = titleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0.6f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            // Status Badge (Pill shape)
            GameObject badgeObj = CreateUIObj("StatusBadge", headerBar.transform);
            RectTransform badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 0.5f);
            badgeRect.anchorMax = new Vector2(1f, 0.5f);
            badgeRect.pivot = new Vector2(1f, 0.5f);
            badgeRect.anchoredPosition = Vector2.zero;
            badgeRect.sizeDelta = new Vector2(150f, 42f);

            badgeBg = badgeObj.AddComponent<Image>();
            badgeBg.color = new Color(0.95f, 0.65f, 0.15f, 1f); // Warm Amber

            badgeText = CreateText(badgeObj.transform, "BadgeText", "[WAITING]", 19f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, font);
            SetStretch(badgeText.GetComponent<RectTransform>());

            // Device Name
            deviceText = CreateText(cardObj.transform, "DeviceText", "No device assigned", 22f, FontStyles.Bold, new Color(0.58f, 0.64f, 0.72f), TextAlignmentOptions.Left, font);
            RectTransform devRect = deviceText.GetComponent<RectTransform>();
            devRect.anchorMin = new Vector2(0f, 0.68f);
            devRect.anchorMax = new Vector2(1f, 0.82f);
            devRect.offsetMin = new Vector2(28f, 0f);
            devRect.offsetMax = new Vector2(-28f, 0f);

            // Join / Leave Prompt
            promptText = CreateText(cardObj.transform, "PromptText", defaultPrompt, 20f, FontStyles.Normal, new Color(0.98f, 0.75f, 0.14f), TextAlignmentOptions.Left, font);
            RectTransform promptRect = promptText.GetComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0f, 0.50f);
            promptRect.anchorMax = new Vector2(1f, 0.68f);
            promptRect.offsetMin = new Vector2(28f, 0f);
            promptRect.offsetMax = new Vector2(-28f, 0f);

            // Divider Line
            GameObject dividerObj = CreateUIObj("Divider", cardObj.transform);
            RectTransform divRect = dividerObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 0.48f);
            divRect.anchorMax = new Vector2(1f, 0.48f);
            divRect.pivot = new Vector2(0.5f, 0.5f);
            divRect.sizeDelta = new Vector2(-56f, 2f);
            Image divImg = dividerObj.AddComponent<Image>();
            divImg.color = new Color(0.20f, 0.27f, 0.38f, 0.6f);

            // Controls Preview Title
            TMP_Text ctrlTitle = CreateText(cardObj.transform, "ControlsTitle", "ASSIGNED CONTROLS & TELEKINESIS:", 16f, FontStyles.Bold, new Color(0.58f, 0.64f, 0.72f), TextAlignmentOptions.Left, font);
            RectTransform ctrlTitleRect = ctrlTitle.GetComponent<RectTransform>();
            ctrlTitleRect.anchorMin = new Vector2(0f, 0.36f);
            ctrlTitleRect.anchorMax = new Vector2(1f, 0.46f);
            ctrlTitleRect.offsetMin = new Vector2(28f, 0f);
            ctrlTitleRect.offsetMax = new Vector2(-28f, 0f);

            // Controls Summary Text
            controlsText = CreateText(cardObj.transform, "ControlsSummary", "Waiting for player input...", 17f, FontStyles.Normal, new Color(0.40f, 0.48f, 0.60f), TextAlignmentOptions.Left, font);
            RectTransform ctrlRect = controlsText.GetComponent<RectTransform>();
            ctrlRect.anchorMin = new Vector2(0f, 0.05f);
            ctrlRect.anchorMax = new Vector2(1f, 0.35f);
            ctrlRect.offsetMin = new Vector2(28f, 0f);
            ctrlRect.offsetMax = new Vector2(-28f, 0f);

            return cardObj;
        }

        private static GameObject CreateUIObj(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject obj = CreateUIObj(name, parent);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static void SetStretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
