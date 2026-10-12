using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.EditorTools
{
    public static class CharacterSelectUISetupTool
    {
        [MenuItem("Tools/Poly & Olly/Create Character Select Menu UI")]
        public static void CreateCharacterSelectMenuUI()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create Character Select Menu UI");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Locate or Create Canvas
            GameObject canvasObj = GameObject.Find("CharacterSelectCanvas");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("CharacterSelectCanvas");
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create CharacterSelectCanvas");
            }

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(canvasObj);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvasObj);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            {
                Undo.AddComponent<GraphicRaycaster>(canvasObj);
            }

            // Ensure EventSystem exists in the scene
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
                Undo.AddComponent<UnityEngine.EventSystems.EventSystem>(es);
                Undo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(es);
            }

            // 2. Main Container Panel
            GameObject mainPanel = CreateUIElement("MainPanel", canvasObj.transform);
            RectTransform mainRect = mainPanel.GetComponent<RectTransform>();
            SetFullStretch(mainRect);

            // 3. Top Banner "Select Character" (It Takes Two style orange banner)
            GameObject bannerObj = CreateUIElement("TopBanner", mainPanel.transform);
            RectTransform bannerRect = bannerObj.GetComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0.5f, 1.0f);
            bannerRect.anchorMax = new Vector2(0.5f, 1.0f);
            bannerRect.pivot = new Vector2(0.5f, 1.0f);
            bannerRect.anchoredPosition = new Vector2(0f, -40f);
            bannerRect.sizeDelta = new Vector2(480f, 90f);

            Image bannerImg = bannerObj.AddComponent<Image>();
            bannerImg.color = new Color(0.92f, 0.42f, 0.12f, 0.95f); // Warm Orange

            GameObject bannerTextObj = CreateUIElement("BannerText", bannerObj.transform);
            RectTransform bannerTextRect = bannerTextObj.GetComponent<RectTransform>();
            SetFullStretch(bannerTextRect);
            TMP_Text bannerText = bannerTextObj.AddComponent<TextMeshProUGUI>();
            bannerText.text = "Select Character";
            bannerText.fontSize = 38f;
            bannerText.fontStyle = FontStyles.Bold;
            bannerText.alignment = TextAlignmentOptions.Center;
            bannerText.color = Color.white;

            // 4. Character Cards Container
            GameObject cardsContainer = CreateUIElement("CardsContainer", mainPanel.transform);
            RectTransform cardsContainerRect = cardsContainer.GetComponent<RectTransform>();
            cardsContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardsContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardsContainerRect.pivot = new Vector2(0.5f, 0.5f);
            cardsContainerRect.anchoredPosition = new Vector2(0f, -100f);
            cardsContainerRect.sizeDelta = new Vector2(1000f, 400f);

            // Left Card: Poly (Blue accent)
            GameObject polyCard = CreateUIElement("PolyCard", cardsContainer.transform);
            RectTransform polyRect = polyCard.GetComponent<RectTransform>();
            polyRect.anchorMin = new Vector2(0f, 0.5f);
            polyRect.anchorMax = new Vector2(0f, 0.5f);
            polyRect.pivot = new Vector2(0.5f, 0.5f);
            polyRect.anchoredPosition = new Vector2(200f, 0f);
            polyRect.sizeDelta = new Vector2(300f, 260f);

            Image polyBg = polyCard.AddComponent<Image>();
            polyBg.color = new Color(0.12f, 0.63f, 0.95f, 0.95f); // Vibrant Blue
            CanvasGroup polyGroup = polyCard.AddComponent<CanvasGroup>();

            GameObject polyNameObj = CreateUIElement("NameText", polyCard.transform);
            RectTransform polyNameRect = polyNameObj.GetComponent<RectTransform>();
            polyNameRect.anchorMin = new Vector2(0.5f, 1f);
            polyNameRect.anchorMax = new Vector2(0.5f, 1f);
            polyNameRect.pivot = new Vector2(0.5f, 1f);
            polyNameRect.anchoredPosition = new Vector2(0f, -15f);
            polyNameRect.sizeDelta = new Vector2(250f, 40f);
            TMP_Text polyNameText = polyNameObj.AddComponent<TextMeshProUGUI>();
            polyNameText.text = "Poly";
            polyNameText.fontSize = 28f;
            polyNameText.fontStyle = FontStyles.Bold;
            polyNameText.alignment = TextAlignmentOptions.Center;
            polyNameText.color = Color.white;

            // Poly Slot Anchor (where the badge sits)
            GameObject polySlotAnchorObj = CreateUIElement("PolySlotAnchor", polyCard.transform);
            RectTransform polySlotAnchor = polySlotAnchorObj.GetComponent<RectTransform>();
            polySlotAnchor.anchorMin = new Vector2(0.5f, 0.45f);
            polySlotAnchor.anchorMax = new Vector2(0.5f, 0.45f);
            polySlotAnchor.pivot = new Vector2(0.5f, 0.5f);
            polySlotAnchor.sizeDelta = new Vector2(160f, 80f);

            // Poly Border/Glow Indicator
            GameObject polyBorder = CreateUIElement("BorderHighlight", polyCard.transform);
            RectTransform polyBorderRect = polyBorder.GetComponent<RectTransform>();
            SetFullStretch(polyBorderRect, -4f);
            Image polyBorderImg = polyBorder.AddComponent<Image>();
            polyBorderImg.color = new Color(1f, 1f, 1f, 0.35f);
            polyBorder.transform.SetAsFirstSibling();

            // Right Card: Olly (Lime/Green accent)
            GameObject ollyCard = CreateUIElement("OllyCard", cardsContainer.transform);
            RectTransform ollyRect = ollyCard.GetComponent<RectTransform>();
            ollyRect.anchorMin = new Vector2(1f, 0.5f);
            ollyRect.anchorMax = new Vector2(1f, 0.5f);
            ollyRect.pivot = new Vector2(0.5f, 0.5f);
            ollyRect.anchoredPosition = new Vector2(-200f, 0f);
            ollyRect.sizeDelta = new Vector2(300f, 260f);

            Image ollyBg = ollyCard.AddComponent<Image>();
            ollyBg.color = new Color(0.48f, 0.78f, 0.22f, 0.95f); // Lime Green
            CanvasGroup ollyGroup = ollyCard.AddComponent<CanvasGroup>();

            GameObject ollyNameObj = CreateUIElement("NameText", ollyCard.transform);
            RectTransform ollyNameRect = ollyNameObj.GetComponent<RectTransform>();
            ollyNameRect.anchorMin = new Vector2(0.5f, 1f);
            ollyNameRect.anchorMax = new Vector2(0.5f, 1f);
            ollyNameRect.pivot = new Vector2(0.5f, 1f);
            ollyNameRect.anchoredPosition = new Vector2(0f, -15f);
            ollyNameRect.sizeDelta = new Vector2(250f, 40f);
            TMP_Text ollyNameText = ollyNameObj.AddComponent<TextMeshProUGUI>();
            ollyNameText.text = "Olly";
            ollyNameText.fontSize = 28f;
            ollyNameText.fontStyle = FontStyles.Bold;
            ollyNameText.alignment = TextAlignmentOptions.Center;
            ollyNameText.color = Color.white;

            // Olly Slot Anchor (where the badge sits)
            GameObject ollySlotAnchorObj = CreateUIElement("OllySlotAnchor", ollyCard.transform);
            RectTransform ollySlotAnchor = ollySlotAnchorObj.GetComponent<RectTransform>();
            ollySlotAnchor.anchorMin = new Vector2(0.5f, 0.45f);
            ollySlotAnchor.anchorMax = new Vector2(0.5f, 0.45f);
            ollySlotAnchor.pivot = new Vector2(0.5f, 0.5f);
            ollySlotAnchor.sizeDelta = new Vector2(160f, 80f);

            // Olly Border/Glow Indicator
            GameObject ollyBorder = CreateUIElement("BorderHighlight", ollyCard.transform);
            RectTransform ollyBorderRect = ollyBorder.GetComponent<RectTransform>();
            SetFullStretch(ollyBorderRect, -4f);
            Image ollyBorderImg = ollyBorder.AddComponent<Image>();
            ollyBorderImg.color = new Color(1f, 1f, 1f, 0.35f);
            ollyBorder.transform.SetAsFirstSibling();

            // 5. Controller Badge (Sliding Gamepad Badge)
            GameObject badgeObj = CreateUIElement("ControllerBadge", cardsContainer.transform);
            RectTransform badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.sizeDelta = new Vector2(170f, 75f);
            badgeRect.position = polySlotAnchor.position;

            Image badgeImg = badgeObj.AddComponent<Image>();
            badgeImg.color = new Color(0.1f, 0.1f, 0.12f, 0.85f); // Dark translucent capsule

            // Gamepad icon text or placeholder
            GameObject badgeIconObj = CreateUIElement("ControllerIconText", badgeObj.transform);
            RectTransform iconRect = badgeIconObj.GetComponent<RectTransform>();
            SetFullStretch(iconRect);
            TMP_Text iconText = badgeIconObj.AddComponent<TextMeshProUGUI>();
            iconText.text = "[🎮]";
            iconText.fontSize = 32f;
            iconText.alignment = TextAlignmentOptions.Center;
            iconText.color = Color.white;

            // Left Arrow Indicator "<"
            GameObject leftArrowObj = CreateUIElement("LeftArrow", badgeObj.transform);
            RectTransform leftArrowRect = leftArrowObj.GetComponent<RectTransform>();
            leftArrowRect.anchorMin = new Vector2(0f, 0.5f);
            leftArrowRect.anchorMax = new Vector2(0f, 0.5f);
            leftArrowRect.pivot = new Vector2(1f, 0.5f);
            leftArrowRect.anchoredPosition = new Vector2(-10f, 0f);
            leftArrowRect.sizeDelta = new Vector2(30f, 30f);
            TMP_Text leftArrowText = leftArrowObj.AddComponent<TextMeshProUGUI>();
            leftArrowText.text = "◀";
            leftArrowText.fontSize = 24f;
            leftArrowText.alignment = TextAlignmentOptions.Center;
            leftArrowText.color = new Color(1f, 0.85f, 0.3f);

            // Right Arrow Indicator ">"
            GameObject rightArrowObj = CreateUIElement("RightArrow", badgeObj.transform);
            RectTransform rightArrowRect = rightArrowObj.GetComponent<RectTransform>();
            rightArrowRect.anchorMin = new Vector2(1f, 0.5f);
            rightArrowRect.anchorMax = new Vector2(1f, 0.5f);
            rightArrowRect.pivot = new Vector2(0f, 0.5f);
            rightArrowRect.anchoredPosition = new Vector2(10f, 0f);
            rightArrowRect.sizeDelta = new Vector2(30f, 30f);
            TMP_Text rightArrowText = rightArrowObj.AddComponent<TextMeshProUGUI>();
            rightArrowText.text = "▶";
            rightArrowText.fontSize = 24f;
            rightArrowText.alignment = TextAlignmentOptions.Center;
            rightArrowText.color = new Color(1f, 0.85f, 0.3f);

            // 6. Bottom Status / Prompt Text
            GameObject statusTextObj = CreateUIElement("StatusPromptText", mainPanel.transform);
            RectTransform statusRect = statusTextObj.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0f);
            statusRect.anchorMax = new Vector2(0.5f, 0f);
            statusRect.pivot = new Vector2(0.5f, 0f);
            statusRect.anchoredPosition = new Vector2(0f, 70f);
            statusRect.sizeDelta = new Vector2(800f, 60f);
            TMP_Text statusText = statusTextObj.AddComponent<TextMeshProUGUI>();
            statusText.text = "Press <color=#FFD54F>(A)</color> to Ready";
            statusText.fontSize = 32f;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.white;

            // 7. Attach CharacterSelectUI component and wire up references
            CharacterSelectUI uiScript = canvasObj.GetComponent<CharacterSelectUI>();
            if (uiScript == null) uiScript = Undo.AddComponent<CharacterSelectUI>(canvasObj);

            SerializedObject serializedUI = new SerializedObject(uiScript);
            serializedUI.FindProperty("gameplaySceneName").stringValue = "SampleScene";
            serializedUI.FindProperty("controllerBadge").objectReferenceValue = badgeRect;
            serializedUI.FindProperty("polySlotAnchor").objectReferenceValue = polySlotAnchor;
            serializedUI.FindProperty("ollySlotAnchor").objectReferenceValue = ollySlotAnchor;
            serializedUI.FindProperty("leftArrowPrompt").objectReferenceValue = leftArrowObj;
            serializedUI.FindProperty("rightArrowPrompt").objectReferenceValue = rightArrowObj;
            serializedUI.FindProperty("polyCardGroup").objectReferenceValue = polyGroup;
            serializedUI.FindProperty("ollyCardGroup").objectReferenceValue = ollyGroup;
            serializedUI.FindProperty("polyCardRect").objectReferenceValue = polyRect;
            serializedUI.FindProperty("ollyCardRect").objectReferenceValue = ollyRect;
            serializedUI.FindProperty("polyActiveIndicator").objectReferenceValue = polyBorder;
            serializedUI.FindProperty("ollyActiveIndicator").objectReferenceValue = ollyBorder;
            serializedUI.FindProperty("statusText").objectReferenceValue = statusText;
            serializedUI.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = canvasObj;

            Debug.Log("<color=green>[CharacterSelectUISetupTool]</color> Character Select UI Canvas created successfully!");
        }

        [MenuItem("Tools/Poly & Olly/Setup Coop Input Manager in Gameplay Scene")]
        public static void SetupCoopInputManagerInScene()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Coop Input Manager");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject gm = GameObject.Find("GameManager");
            if (gm == null)
            {
                gm = new GameObject("GameManager");
                Undo.RegisterCreatedObjectUndo(gm, "Create GameManager");
            }

            CoopInputManager inputMgr = gm.GetComponent<CoopInputManager>();
            if (inputMgr == null)
            {
                inputMgr = Undo.AddComponent<CoopInputManager>(gm);
            }

            PolyController poly = Object.FindAnyObjectByType<PolyController>();
            OllyController olly = Object.FindAnyObjectByType<OllyController>();

            SerializedObject so = new SerializedObject(inputMgr);
            if (poly != null)
            {
                so.FindProperty("polyController").objectReferenceValue = poly;
                so.FindProperty("polyPlayerInput").objectReferenceValue = poly.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            }
            if (olly != null)
            {
                so.FindProperty("ollyController").objectReferenceValue = olly;
                so.FindProperty("ollyPlayerInput").objectReferenceValue = olly.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            }
            so.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = gm;

            Debug.Log("<color=green>[CharacterSelectUISetupTool]</color> CoopInputManager configured on GameManager!");
        }

        [MenuItem("Tools/Poly & Olly/Spawn Telekinesable Test Cube")]
        public static void SpawnTelekinesableCube()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Spawn Telekinesable Test Cube");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Telekinesable_Cube";
            cube.tag = "Telekinesable";

            OllyController olly = Object.FindAnyObjectByType<OllyController>();
            if (olly != null)
            {
                cube.transform.position = olly.transform.position + olly.transform.forward * 3.5f + Vector3.up * 1.0f;
            }
            else
            {
                cube.transform.position = new Vector3(0f, 1.5f, 3.0f);
            }
            cube.transform.localScale = Vector3.one * 1.0f;

            Rigidbody rb = cube.GetComponent<Rigidbody>();
            if (rb == null) rb = cube.AddComponent<Rigidbody>();
            rb.mass = 1.0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            Renderer renderer = cube.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.2f, 0.85f, 1f);
                renderer.sharedMaterial = mat;
            }

            Undo.RegisterCreatedObjectUndo(cube, "Spawn Telekinesable Cube");
            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = cube;

            Debug.Log("<color=cyan>[CharacterSelectUISetupTool]</color> Telekinesable Test Cube created at: " + cube.transform.position);
        }

        [MenuItem("Tools/Poly & Olly/Attach OllyTelekinesis to Olly")]
        public static void AttachOllyTelekinesisToOlly()
        {
            OllyController olly = Object.FindAnyObjectByType<OllyController>();
            if (olly == null)
            {
                Debug.LogWarning("[CharacterSelectUISetupTool] OllyController not found in active scene!");
                return;
            }

            OllyTelekinesis tele = olly.GetComponent<OllyTelekinesis>();
            if (tele == null)
            {
                tele = Undo.AddComponent<OllyTelekinesis>(olly.gameObject);
                Debug.Log("<color=green>[CharacterSelectUISetupTool]</color> Added OllyTelekinesis component to Olly!");
            }
            else
            {
                Debug.Log("[CharacterSelectUISetupTool] Olly already has OllyTelekinesis component.");
            }
            Selection.activeGameObject = olly.gameObject;
        }

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
            return obj;
        }

        private static void SetFullStretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-padding, -padding);
            rect.offsetMax = new Vector2(padding, padding);
        }
    }
}
