using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Chapter4.Printer;

namespace Chapter4.Editor
{
    public static class Chapter4PrinterSetup
    {
        private static GameObject CreateUIGameObject(string name, Transform parent)
        {
            Transform existing = parent != null ? parent.Find(name) : null;
            if (existing != null)
            {
                if (existing.GetComponent<RectTransform>() != null)
                    return existing.gameObject;
                Object.DestroyImmediate(existing.gameObject);
            }

            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 4/Setup Printer Conveyor and Modern UI")]
        public static void SetupScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            // SC_Chapter4 is already active

            var printerGo = GameObject.Find("Ufo_Floor_Printer_Console");
            if (printerGo == null)
            {
                Debug.LogError("[Chapter4PrinterSetup] Ufo_Floor_Printer_Console tidak ditemukan!");
                return;
            }

            var printerMachine = printerGo.GetComponent<UfoFloorPrinterMachine>();
            if (printerMachine == null)
            {
                printerMachine = printerGo.AddComponent<UfoFloorPrinterMachine>();
            }

            // Load Materials
            var matSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Industrial_DarkSteel.mat");
            var matRubber = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Industrial_RubberGrip.mat");
            var matYellow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Industrial_Yellow.mat");
            var matCyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter4/Mat_CH4_Scanner_Cyan.mat");

            // ==========================================
            // 1. SETUP CONVEYOR ASSEMBLY
            // ==========================================
            Transform conveyorT = printerGo.transform.Find("Conveyor_Assembly");
            GameObject conveyorGo;
            if (conveyorT != null)
            {
                conveyorGo = conveyorT.gameObject;
            }
            else
            {
                conveyorGo = new GameObject("Conveyor_Assembly");
                conveyorGo.transform.SetParent(printerGo.transform, false);
                conveyorGo.transform.localPosition = Vector3.zero;
                conveyorGo.transform.localRotation = Quaternion.identity;
            }

            // Bed
            var bedT = conveyorGo.transform.Find("Conveyor_Bed");
            GameObject bedGo = bedT != null ? bedT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            bedGo.name = "Conveyor_Bed";
            bedGo.transform.SetParent(conveyorGo.transform, false);
            bedGo.transform.localPosition = new Vector3(0f, 1.2f, 2.0f);
            bedGo.transform.localScale = new Vector3(2.6f, 0.2f, 3.2f);
            if (matSteel != null) bedGo.GetComponent<Renderer>().sharedMaterial = matSteel;
            var bedCol = bedGo.GetComponent<Collider>();
            if (bedCol != null) Object.DestroyImmediate(bedCol);

            // Belt Surface
            var beltT = conveyorGo.transform.Find("Conveyor_Belt_Surface");
            GameObject beltGo = beltT != null ? beltT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            beltGo.name = "Conveyor_Belt_Surface";
            beltGo.transform.SetParent(conveyorGo.transform, false);
            beltGo.transform.localPosition = new Vector3(0f, 1.31f, 2.0f);
            beltGo.transform.localScale = new Vector3(2.2f, 0.02f, 3.2f);
            if (matRubber != null) beltGo.GetComponent<Renderer>().sharedMaterial = matRubber;

            // Rollers
            var rearRollerT = conveyorGo.transform.Find("Conveyor_Roller_Rear");
            GameObject rearRollerGo = rearRollerT != null ? rearRollerT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rearRollerGo.name = "Conveyor_Roller_Rear";
            rearRollerGo.transform.SetParent(conveyorGo.transform, false);
            rearRollerGo.transform.localPosition = new Vector3(0f, 1.25f, 0.45f);
            rearRollerGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rearRollerGo.transform.localScale = new Vector3(0.35f, 1.1f, 0.35f);
            if (matYellow != null) rearRollerGo.GetComponent<Renderer>().sharedMaterial = matYellow;

            var frontRollerT = conveyorGo.transform.Find("Conveyor_Roller_Front");
            GameObject frontRollerGo = frontRollerT != null ? frontRollerT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            frontRollerGo.name = "Conveyor_Roller_Front";
            frontRollerGo.transform.SetParent(conveyorGo.transform, false);
            frontRollerGo.transform.localPosition = new Vector3(0f, 1.25f, 3.55f);
            frontRollerGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            frontRollerGo.transform.localScale = new Vector3(0.35f, 1.1f, 0.35f);
            if (matYellow != null) frontRollerGo.GetComponent<Renderer>().sharedMaterial = matYellow;
            var rearCol = rearRollerGo.GetComponent<Collider>();
            if (rearCol != null) Object.DestroyImmediate(rearCol);
            var frontCol = frontRollerGo.GetComponent<Collider>();
            if (frontCol != null) Object.DestroyImmediate(frontCol);

            // Rails
            var leftRailT = conveyorGo.transform.Find("Conveyor_Rail_Left");
            GameObject leftRailGo = leftRailT != null ? leftRailT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftRailGo.name = "Conveyor_Rail_Left";
            leftRailGo.transform.SetParent(conveyorGo.transform, false);
            leftRailGo.transform.localPosition = new Vector3(-1.25f, 1.45f, 2.0f);
            leftRailGo.transform.localScale = new Vector3(0.12f, 0.32f, 3.2f);
            if (matCyan != null) leftRailGo.GetComponent<Renderer>().sharedMaterial = matCyan;

            var rightRailT = conveyorGo.transform.Find("Conveyor_Rail_Right");
            GameObject rightRailGo = rightRailT != null ? rightRailT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightRailGo.name = "Conveyor_Rail_Right";
            rightRailGo.transform.SetParent(conveyorGo.transform, false);
            rightRailGo.transform.localPosition = new Vector3(1.25f, 1.45f, 2.0f);
            rightRailGo.transform.localScale = new Vector3(0.12f, 0.32f, 3.2f);
            if (matCyan != null) rightRailGo.GetComponent<Renderer>().sharedMaterial = matCyan;
            var leftRailCol = leftRailGo.GetComponent<Collider>();
            if (leftRailCol != null) Object.DestroyImmediate(leftRailCol);
            var rightRailCol = rightRailGo.GetComponent<Collider>();
            if (rightRailCol != null) Object.DestroyImmediate(rightRailCol);

            // Legs
            var leftLegT = conveyorGo.transform.Find("Conveyor_Leg_Left");
            GameObject leftLegGo = leftLegT != null ? leftLegT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftLegGo.name = "Conveyor_Leg_Left";
            leftLegGo.transform.SetParent(conveyorGo.transform, false);
            leftLegGo.transform.localPosition = new Vector3(-1.15f, 0.6f, 3.4f);
            leftLegGo.transform.localScale = new Vector3(0.2f, 1.2f, 0.2f);
            if (matSteel != null) leftLegGo.GetComponent<Renderer>().sharedMaterial = matSteel;

            var rightLegT = conveyorGo.transform.Find("Conveyor_Leg_Right");
            GameObject rightLegGo = rightLegT != null ? rightLegT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightLegGo.name = "Conveyor_Leg_Right";
            rightLegGo.transform.SetParent(conveyorGo.transform, false);
            rightLegGo.transform.localPosition = new Vector3(1.15f, 0.6f, 3.4f);
            rightLegGo.transform.localScale = new Vector3(0.2f, 1.2f, 0.2f);
            if (matSteel != null) rightLegGo.GetComponent<Renderer>().sharedMaterial = matSteel;
            var leftLegCol = leftLegGo.GetComponent<Collider>();
            if (leftLegCol != null) Object.DestroyImmediate(leftLegCol);
            var rightLegCol = rightLegGo.GetComponent<Collider>();
            if (rightLegCol != null) Object.DestroyImmediate(rightLegCol);

            // Pickup Tray & Anchor
            var trayT = conveyorGo.transform.Find("Conveyor_Pickup_Tray");
            GameObject trayGo = trayT != null ? trayT.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            trayGo.name = "Conveyor_Pickup_Tray";
            trayGo.transform.SetParent(conveyorGo.transform, false);
            trayGo.transform.localPosition = new Vector3(0f, 1.2f, 3.85f);
            trayGo.transform.localScale = new Vector3(2.6f, 0.2f, 0.5f);
            if (matSteel != null) trayGo.GetComponent<Renderer>().sharedMaterial = matSteel;

            var exitAnchorT = conveyorGo.transform.Find("Pickup_Tray_Anchor");
            GameObject exitAnchorGo = exitAnchorT != null ? exitAnchorT.gameObject : new GameObject("Pickup_Tray_Anchor");
            exitAnchorGo.name = "Pickup_Tray_Anchor";
            exitAnchorGo.transform.SetParent(conveyorGo.transform, false);
            exitAnchorGo.transform.localPosition = new Vector3(0f, 1.52f, 3.65f);

            // PrinterConveyorBelt component
            var conveyorBelt = conveyorGo.GetComponent<PrinterConveyorBelt>();
            if (conveyorBelt == null) conveyorBelt = conveyorGo.AddComponent<PrinterConveyorBelt>();

            var spawnPoint = printerGo.transform.Find("Print_Spawn_Point");

            var soConveyor = new SerializedObject(conveyorBelt);
            soConveyor.FindProperty("conveyorSpeed").floatValue = 2.2f;
            soConveyor.FindProperty("startPoint").objectReferenceValue = spawnPoint != null ? spawnPoint : bedGo.transform;
            soConveyor.FindProperty("exitPickupPoint").objectReferenceValue = exitAnchorGo.transform;
            soConveyor.FindProperty("beltRenderer").objectReferenceValue = beltGo.GetComponent<Renderer>();
            var rollersProp = soConveyor.FindProperty("driveRollers");
            rollersProp.ClearArray();
            rollersProp.InsertArrayElementAtIndex(0);
            rollersProp.GetArrayElementAtIndex(0).objectReferenceValue = rearRollerGo.transform;
            rollersProp.InsertArrayElementAtIndex(1);
            rollersProp.GetArrayElementAtIndex(1).objectReferenceValue = frontRollerGo.transform;
            soConveyor.ApplyModifiedProperties();

            // ==========================================
            // 2. SETUP MODERN UGUI PRINTER UI
            // ==========================================
            var canvasGo = GameObject.Find("Printer_Screen_UI");
            if (canvasGo != null)
            {
                Object.DestroyImmediate(canvasGo);
            }
            canvasGo = new GameObject("Printer_Screen_UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UfoPrinterUI));

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            var printerUI = canvasGo.GetComponent<UfoPrinterUI>();

            // Approach Prompt Panel (Storybook Origami Keycap + Cream Tag)
            var promptGo = CreateUIGameObject("Approach_Prompt_Panel", canvasGo.transform);
            var promptRect = promptGo.GetComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0.08f);
            promptRect.anchorMax = new Vector2(0.5f, 0.08f);
            promptRect.pivot = new Vector2(0.5f, 0.5f);
            promptRect.sizeDelta = new Vector2(460, 62);
            promptRect.anchoredPosition = Vector2.zero;

            var promptBg = promptGo.GetComponent<Image>() ?? promptGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(promptBg, "InGameHUD/hud_action_tag_cream", PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream);

            // Badge Key Icon (Origami Stamp)
            var keyBadgeGo = CreateUIGameObject("Key_Badge", promptGo.transform);
            var keyBadgeRect = keyBadgeGo.GetComponent<RectTransform>();
            keyBadgeRect.anchorMin = new Vector2(0.0f, 0.5f);
            keyBadgeRect.anchorMax = new Vector2(0.0f, 0.5f);
            keyBadgeRect.pivot = new Vector2(0.0f, 0.5f);
            keyBadgeRect.anchoredPosition = new Vector2(-12f, 0f);
            keyBadgeRect.sizeDelta = new Vector2(64f, 64f);
            var keyBadgeImg = keyBadgeGo.GetComponent<Image>() ?? keyBadgeGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(keyBadgeImg, "InGameHUD/hud_keycap_cobalt", PolyAndOlly.UI.TearawayHudThemeHelper.CrumpledCobalt);

            var keyBadgeTxtGo = CreateUIGameObject("Txt", keyBadgeGo.transform);
            var keyBadgeTxt = keyBadgeTxtGo.GetComponent<Text>() ?? keyBadgeTxtGo.AddComponent<Text>();
            keyBadgeTxt.rectTransform.anchorMin = Vector2.zero;
            keyBadgeTxt.rectTransform.anchorMax = Vector2.one;
            keyBadgeTxt.rectTransform.sizeDelta = Vector2.zero;
            keyBadgeTxt.text = "X";
            keyBadgeTxt.alignment = TextAnchor.MiddleCenter;
            keyBadgeTxt.fontSize = 24;
            keyBadgeTxt.fontStyle = FontStyle.Bold;
            keyBadgeTxt.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;

            // Action Text
            var promptTextGo = CreateUIGameObject("Text", promptGo.transform);
            var promptTextRect = promptTextGo.GetComponent<RectTransform>();
            promptTextRect.anchorMin = new Vector2(0.14f, 0f);
            promptTextRect.anchorMax = new Vector2(0.95f, 1f);
            promptTextRect.sizeDelta = Vector2.zero;
            var promptText = promptTextGo.GetComponent<Text>() ?? promptTextGo.AddComponent<Text>();
            promptText.text = "Gunakan Mesin Cetak Lantai 3D";
            promptText.alignment = TextAnchor.MiddleLeft;
            promptText.fontSize = 20;
            promptText.fontStyle = FontStyle.Bold;
            promptText.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkSepia;

            // Console HUD Panel
            var hudGo = CreateUIGameObject("Console_HUD_Panel", canvasGo.transform);
            var hudRect = hudGo.GetComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0.25f, 0.5f);
            hudRect.anchorMax = new Vector2(0.25f, 0.5f);
            hudRect.pivot = new Vector2(0.5f, 0.5f);
            hudRect.sizeDelta = new Vector2(460, 540);
            hudRect.anchoredPosition = Vector2.zero;

            var hudBg = hudGo.GetComponent<Image>() ?? hudGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplyPaperImage(hudBg, "InGameHUD/hud_paper_kraft", PolyAndOlly.UI.TearawayHudThemeHelper.KraftHardcover);

            // Header
            var headerGo = CreateUIGameObject("Header_Text", hudGo.transform);
            var headerRect = headerGo.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 0.87f);
            headerRect.anchorMax = new Vector2(1f, 0.97f);
            headerRect.sizeDelta = Vector2.zero;
            var headerText = headerGo.GetComponent<Text>() ?? headerGo.AddComponent<Text>();
            headerText.text = "MESIN PENCETAK LANTAI 3D\nPUZZLE BENTUK GEOMETRI";
            headerText.alignment = TextAnchor.MiddleCenter;
            headerText.fontSize = 18;
            headerText.fontStyle = FontStyle.Bold;
            headerText.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkSepia;

            // Shape Box
            var shapeBoxGo = CreateUIGameObject("Shape_Box", hudGo.transform);
            var shapeBoxRect = shapeBoxGo.GetComponent<RectTransform>();
            shapeBoxRect.anchorMin = new Vector2(0.06f, 0.62f);
            shapeBoxRect.anchorMax = new Vector2(0.94f, 0.85f);
            shapeBoxRect.sizeDelta = Vector2.zero;
            var shapeBoxBg = shapeBoxGo.GetComponent<Image>() ?? shapeBoxGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(shapeBoxBg, "InGameHUD/hud_action_tag_cream", PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream);

            // Shape Prev Button
            var shapePrevGo = CreateUIGameObject("Btn_Prev", shapeBoxGo.transform);
            var shapePrevRect = shapePrevGo.GetComponent<RectTransform>();
            shapePrevRect.anchorMin = new Vector2(0.05f, 0.46f);
            shapePrevRect.anchorMax = new Vector2(0.19f, 0.84f);
            shapePrevRect.sizeDelta = Vector2.zero;
            var shapePrevImg = shapePrevGo.GetComponent<Image>() ?? shapePrevGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(shapePrevImg, "InGameHUD/hud_craft_btn_cobalt", PolyAndOlly.UI.TearawayHudThemeHelper.CrumpledCobalt);

            var shapePrevTxtGo = CreateUIGameObject("Txt", shapePrevGo.transform);
            var shapePrevTxt = shapePrevTxtGo.GetComponent<Text>() ?? shapePrevTxtGo.AddComponent<Text>();
            shapePrevTxt.rectTransform.anchorMin = Vector2.zero;
            shapePrevTxt.rectTransform.anchorMax = Vector2.one;
            shapePrevTxt.rectTransform.sizeDelta = Vector2.zero;
            shapePrevTxt.text = "<";
            shapePrevTxt.alignment = TextAnchor.MiddleCenter;
            shapePrevTxt.fontSize = 22;
            shapePrevTxt.fontStyle = FontStyle.Bold;
            shapePrevTxt.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;

            var shapePrevHlGo = CreateUIGameObject("Highlight", shapePrevGo.transform);
            var shapePrevHlRect = shapePrevHlGo.GetComponent<RectTransform>();
            shapePrevHlRect.anchorMin = new Vector2(-0.08f, -0.08f);
            shapePrevHlRect.anchorMax = new Vector2(1.08f, 1.08f);
            shapePrevHlRect.sizeDelta = Vector2.zero;
            var shapePrevHlImg = shapePrevHlGo.GetComponent<Image>() ?? shapePrevHlGo.AddComponent<Image>();
            shapePrevHlImg.color = PolyAndOlly.UI.TearawayHudThemeHelper.SunflowerGold;
            shapePrevHlGo.transform.SetAsFirstSibling();
            shapePrevHlGo.SetActive(false);

            // Shape Next Button
            var shapeNextGo = CreateUIGameObject("Btn_Next", shapeBoxGo.transform);
            var shapeNextRect = shapeNextGo.GetComponent<RectTransform>();
            shapeNextRect.anchorMin = new Vector2(0.81f, 0.46f);
            shapeNextRect.anchorMax = new Vector2(0.95f, 0.84f);
            shapeNextRect.sizeDelta = Vector2.zero;
            var shapeNextImg = shapeNextGo.GetComponent<Image>() ?? shapeNextGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(shapeNextImg, "InGameHUD/hud_craft_btn_cobalt", PolyAndOlly.UI.TearawayHudThemeHelper.CrumpledCobalt);

            var shapeNextTxtGo = CreateUIGameObject("Txt", shapeNextGo.transform);
            var shapeNextTxt = shapeNextTxtGo.GetComponent<Text>() ?? shapeNextTxtGo.AddComponent<Text>();
            shapeNextTxt.rectTransform.anchorMin = Vector2.zero;
            shapeNextTxt.rectTransform.anchorMax = Vector2.one;
            shapeNextTxt.rectTransform.sizeDelta = Vector2.zero;
            shapeNextTxt.text = ">";
            shapeNextTxt.alignment = TextAnchor.MiddleCenter;
            shapeNextTxt.fontSize = 22;
            shapeNextTxt.fontStyle = FontStyle.Bold;
            shapeNextTxt.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;

            var shapeNextHlGo = CreateUIGameObject("Highlight", shapeNextGo.transform);
            var shapeNextHlRect = shapeNextHlGo.GetComponent<RectTransform>();
            shapeNextHlRect.anchorMin = new Vector2(-0.08f, -0.08f);
            shapeNextHlRect.anchorMax = new Vector2(1.08f, 1.08f);
            shapeNextHlRect.sizeDelta = Vector2.zero;
            var shapeNextHlImg = shapeNextHlGo.GetComponent<Image>() ?? shapeNextHlGo.AddComponent<Image>();
            shapeNextHlImg.color = PolyAndOlly.UI.TearawayHudThemeHelper.SunflowerGold;
            shapeNextHlGo.transform.SetAsFirstSibling();
            shapeNextHlGo.SetActive(false);

            // Shape Name Text
            var shapeNameGo = CreateUIGameObject("Shape_Name", shapeBoxGo.transform);
            var shapeNameRect = shapeNameGo.GetComponent<RectTransform>();
            shapeNameRect.anchorMin = new Vector2(0.21f, 0.45f);
            shapeNameRect.anchorMax = new Vector2(0.79f, 0.92f);
            shapeNameRect.sizeDelta = Vector2.zero;
            var shapeNameText = shapeNameGo.GetComponent<Text>() ?? shapeNameGo.AddComponent<Text>();
            shapeNameText.text = "Persegi (Square)";
            shapeNameText.alignment = TextAnchor.MiddleCenter;
            shapeNameText.fontSize = 20;
            shapeNameText.fontStyle = FontStyle.Bold;
            shapeNameText.color = PolyAndOlly.UI.TearawayHudThemeHelper.BlueprintNavy;

            // Shape Formula Text
            var shapeFormulaGo = CreateUIGameObject("Shape_Formula", shapeBoxGo.transform);
            var shapeFormulaRect = shapeFormulaGo.GetComponent<RectTransform>();
            shapeFormulaRect.anchorMin = new Vector2(0.05f, 0.06f);
            shapeFormulaRect.anchorMax = new Vector2(0.95f, 0.42f);
            shapeFormulaRect.sizeDelta = Vector2.zero;
            var shapeFormulaText = shapeFormulaGo.GetComponent<Text>() ?? shapeFormulaGo.AddComponent<Text>();
            shapeFormulaText.text = "Rumus: Luas = Sisi x Sisi (s2)\nTarget Luas: 16 m2";
            shapeFormulaText.alignment = TextAnchor.MiddleCenter;
            shapeFormulaText.fontSize = 13;
            shapeFormulaText.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkBrownSoft;

            // Area Box
            var areaBoxGo = CreateUIGameObject("Area_Box", hudGo.transform);
            var areaBoxRect = areaBoxGo.GetComponent<RectTransform>();
            areaBoxRect.anchorMin = new Vector2(0.06f, 0.36f);
            areaBoxRect.anchorMax = new Vector2(0.94f, 0.60f);
            areaBoxRect.sizeDelta = Vector2.zero;
            var areaBoxBg = areaBoxGo.GetComponent<Image>() ?? areaBoxGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(areaBoxBg, "InGameHUD/hud_action_tag_cream", PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream);

            // Area Label
            var areaLblGo = CreateUIGameObject("Label", areaBoxGo.transform);
            var areaLblRect = areaLblGo.GetComponent<RectTransform>();
            areaLblRect.anchorMin = new Vector2(0.04f, 0.68f);
            areaLblRect.anchorMax = new Vector2(0.96f, 0.94f);
            areaLblRect.sizeDelta = Vector2.zero;
            var areaLblTxt = areaLblGo.GetComponent<Text>() ?? areaLblGo.AddComponent<Text>();
            areaLblTxt.text = "MASUKKAN LUAS LANTAI:";
            areaLblTxt.alignment = TextAnchor.MiddleCenter;
            areaLblTxt.fontSize = 14;
            areaLblTxt.fontStyle = FontStyle.Bold;
            areaLblTxt.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkBrownSoft;

            // Area Stepper Buttons: -5, -1, +1, +5
            var sub5Go = CreateStepperButton(areaBoxGo, "Btn_Sub5", "-5", new Vector2(0.04f, 0.14f), new Vector2(0.20f, 0.65f), out var sub5Hl);
            var sub1Go = CreateStepperButton(areaBoxGo, "Btn_Sub1", "-1", new Vector2(0.22f, 0.14f), new Vector2(0.37f, 0.65f), out var sub1Hl);

            // Area Value Display
            var areaValGo = CreateUIGameObject("Area_Value", areaBoxGo.transform);
            var areaValRect = areaValGo.GetComponent<RectTransform>();
            areaValRect.anchorMin = new Vector2(0.39f, 0.12f);
            areaValRect.anchorMax = new Vector2(0.61f, 0.68f);
            areaValRect.sizeDelta = Vector2.zero;
            var areaValText = areaValGo.GetComponent<Text>() ?? areaValGo.AddComponent<Text>();
            areaValText.text = "16 m2";
            areaValText.alignment = TextAnchor.MiddleCenter;
            areaValText.fontSize = 23;
            areaValText.fontStyle = FontStyle.Bold;
            areaValText.color = PolyAndOlly.UI.TearawayHudThemeHelper.BlueprintNavy;

            var add1Go = CreateStepperButton(areaBoxGo, "Btn_Add1", "+1", new Vector2(0.63f, 0.14f), new Vector2(0.78f, 0.65f), out var add1Hl);
            var add5Go = CreateStepperButton(areaBoxGo, "Btn_Add5", "+5", new Vector2(0.80f, 0.14f), new Vector2(0.96f, 0.65f), out var add5Hl);

            // Action Print Button (Storybook Leaf Green Craft Button)
            var printBtnGo = CreateUIGameObject("Btn_Print", hudGo.transform);
            var printBtnRect = printBtnGo.GetComponent<RectTransform>();
            printBtnRect.anchorMin = new Vector2(0.08f, 0.22f);
            printBtnRect.anchorMax = new Vector2(0.92f, 0.34f);
            printBtnRect.sizeDelta = Vector2.zero;
            var printBtnImg = printBtnGo.GetComponent<Image>() ?? printBtnGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(printBtnImg, "InGameHUD/hud_craft_btn_green", PolyAndOlly.UI.TearawayHudThemeHelper.LeafGreen);

            var printHlGo = CreateUIGameObject("Highlight", printBtnGo.transform);
            var printHlRect = printHlGo.GetComponent<RectTransform>();
            printHlRect.anchorMin = new Vector2(-0.04f, -0.1f);
            printHlRect.anchorMax = new Vector2(1.04f, 1.1f);
            printHlRect.sizeDelta = Vector2.zero;
            var printHlImg = printHlGo.GetComponent<Image>() ?? printHlGo.AddComponent<Image>();
            printHlImg.color = PolyAndOlly.UI.TearawayHudThemeHelper.SunflowerGold;
            printHlGo.transform.SetAsFirstSibling();
            printHlGo.SetActive(false);

            var printTxtGo = CreateUIGameObject("Txt", printBtnGo.transform);
            var printTxtRect = printTxtGo.GetComponent<RectTransform>();
            printTxtRect.anchorMin = Vector2.zero;
            printTxtRect.anchorMax = Vector2.one;
            printTxtRect.sizeDelta = Vector2.zero;
            var printTxt = printTxtGo.GetComponent<Text>() ?? printTxtGo.AddComponent<Text>();
            printTxt.text = "CETAK UBIN LANTAI";
            printTxt.alignment = TextAnchor.MiddleCenter;
            printTxt.fontSize = 19;
            printTxt.fontStyle = FontStyle.Bold;
            printTxt.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;

            // Laser Progress Slider
            var progContainerGo = CreateUIGameObject("Progress_Container", hudGo.transform);
            var progContainerRect = progContainerGo.GetComponent<RectTransform>();
            progContainerRect.anchorMin = new Vector2(0.08f, 0.17f);
            progContainerRect.anchorMax = new Vector2(0.92f, 0.20f);
            progContainerRect.sizeDelta = Vector2.zero;
            var progBgImg = progContainerGo.GetComponent<Image>() ?? progContainerGo.AddComponent<Image>();
            progBgImg.color = new Color(0.1f, 0.15f, 0.22f, 0.9f);

            var progFillGo = CreateUIGameObject("Fill", progContainerGo.transform);
            var progFillRect = progFillGo.GetComponent<RectTransform>();
            progFillRect.anchorMin = new Vector2(0f, 0f);
            progFillRect.anchorMax = new Vector2(0f, 1f);
            progFillRect.pivot = new Vector2(0f, 0.5f);
            progFillRect.sizeDelta = new Vector2(0f, 0f);
            var progFillImg = progFillGo.GetComponent<Image>() ?? progFillGo.AddComponent<Image>();
            progFillImg.color = new Color(0f, 0.9f, 1f, 1f);
            progContainerGo.SetActive(false);

            // Status Message
            var statusGo = CreateUIGameObject("Status_Message", hudGo.transform);
            var statusRect = statusGo.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.05f, 0.08f);
            statusRect.anchorMax = new Vector2(0.95f, 0.16f);
            statusRect.sizeDelta = Vector2.zero;
            var statusText = statusGo.GetComponent<Text>() ?? statusGo.AddComponent<Text>();
            statusText.text = "<color=#0F4C81><b>SIAP CETAK</b></color> - Cocokkan bentuk & luas";
            statusText.alignment = TextAnchor.MiddleCenter;
            statusText.fontSize = 14;
            statusText.fontStyle = FontStyle.Bold;
            statusText.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkSepia;

            // Footer Hints
            var footerGo = CreateUIGameObject("Footer_Hints", hudGo.transform);
            var footerRect = footerGo.GetComponent<RectTransform>();
            footerRect.anchorMin = new Vector2(0.04f, 0.01f);
            footerRect.anchorMax = new Vector2(0.96f, 0.07f);
            footerRect.sizeDelta = Vector2.zero;
            var footerText = footerGo.GetComponent<Text>() ?? footerGo.AddComponent<Text>();
            footerText.text = "Navigasi: <b>[WASD]</b>   Ubah/Cetak: <b>[Space]</b>   Keluar: <b>[X / Esc]</b>";
            footerText.alignment = TextAnchor.MiddleCenter;
            footerText.fontSize = 11;
            footerText.color = PolyAndOlly.UI.TearawayHudThemeHelper.InkBrownSoft;

            // Wire Serialized Properties on UfoPrinterUI
            var soUI = new SerializedObject(printerUI);
            soUI.FindProperty("consoleHUDPanel").objectReferenceValue = hudGo;
            soUI.FindProperty("hudRectTransform").objectReferenceValue = hudRect;
            soUI.FindProperty("approachPromptPanel").objectReferenceValue = promptGo;
            soUI.FindProperty("promptKeyBadgeLegacy").objectReferenceValue = keyBadgeTxt;
            soUI.FindProperty("promptActionTextLegacy").objectReferenceValue = promptText;
            soUI.FindProperty("promptBadgeBg").objectReferenceValue = keyBadgeImg;
            soUI.FindProperty("shapeNameLegacy").objectReferenceValue = shapeNameText;
            soUI.FindProperty("shapeFormulaLegacy").objectReferenceValue = shapeFormulaText;
            soUI.FindProperty("shapePrevHighlight").objectReferenceValue = shapePrevHlImg;
            soUI.FindProperty("shapeNextHighlight").objectReferenceValue = shapeNextHlImg;
            soUI.FindProperty("areaValueLegacy").objectReferenceValue = areaValText;
            soUI.FindProperty("areaSub5Highlight").objectReferenceValue = sub5Hl;
            soUI.FindProperty("areaSub1Highlight").objectReferenceValue = sub1Hl;
            soUI.FindProperty("areaAdd1Highlight").objectReferenceValue = add1Hl;
            soUI.FindProperty("areaAdd5Highlight").objectReferenceValue = add5Hl;
            soUI.FindProperty("printButtonBackground").objectReferenceValue = printBtnImg;
            soUI.FindProperty("printButtonHighlight").objectReferenceValue = printHlImg;
            soUI.FindProperty("printButtonLegacy").objectReferenceValue = printTxt;
            soUI.FindProperty("progressContainer").objectReferenceValue = progContainerGo;
            soUI.FindProperty("progressFillRect").objectReferenceValue = progFillRect;
            soUI.FindProperty("maxProgressWidth").floatValue = 370f;
            soUI.FindProperty("statusMessageLegacy").objectReferenceValue = statusText;
            soUI.FindProperty("footerHintsLegacy").objectReferenceValue = footerText;
            soUI.ApplyModifiedProperties();

            // Wire UfoFloorPrinterMachine references
            var soMachine = new SerializedObject(printerMachine);
            soMachine.FindProperty("printerUI").objectReferenceValue = printerUI;
            soMachine.FindProperty("conveyorBelt").objectReferenceValue = conveyorBelt;
            soMachine.FindProperty("tileMaterial").objectReferenceValue = matCyan;
            soMachine.ApplyModifiedProperties();

            // Set initial state
            hudGo.SetActive(false);
            promptGo.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            // EditorSceneManager.SaveScene(scene); // Saved via MCP tool save_scene to avoid timeout
            Debug.Log("<color=green>[Chapter4PrinterSetup]</color> Sukses menata Conveyor Assembly dan Modern Sci-Fi Printer UI!");
        }

        private static GameObject CreateStepperButton(GameObject parent, string name, string label, Vector2 min, Vector2 max, out Image highlight)
        {
            var btnGo = CreateUIGameObject(name, parent.transform);
            var rect = btnGo.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.sizeDelta = Vector2.zero;
            var img = btnGo.GetComponent<Image>() ?? btnGo.AddComponent<Image>();
            PolyAndOlly.UI.TearawayHudThemeHelper.ApplySlicedSprite(img, "InGameHUD/hud_craft_btn_cobalt", PolyAndOlly.UI.TearawayHudThemeHelper.CrumpledCobalt);

            var hlGo = CreateUIGameObject("Highlight", btnGo.transform);
            var hlRect = hlGo.GetComponent<RectTransform>();
            hlRect.anchorMin = new Vector2(-0.08f, -0.08f);
            hlRect.anchorMax = new Vector2(1.08f, 1.08f);
            hlRect.sizeDelta = Vector2.zero;
            highlight = hlGo.GetComponent<Image>() ?? hlGo.AddComponent<Image>();
            highlight.color = PolyAndOlly.UI.TearawayHudThemeHelper.SunflowerGold;
            hlGo.transform.SetAsFirstSibling();
            hlGo.SetActive(false);

            var txtGo = CreateUIGameObject("Txt", btnGo.transform);
            var txt = txtGo.GetComponent<Text>() ?? txtGo.AddComponent<Text>();
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.sizeDelta = Vector2.zero;
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 18;
            txt.fontStyle = FontStyle.Bold;
            txt.color = PolyAndOlly.UI.TearawayHudThemeHelper.PaperCream;

            return btnGo;
        }
    }
}
