using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor tool that builds the JoinManagerPanel prefab with 3-column layout,
    /// Poly/Olly portraits, slot anchors, and full component wiring.
    /// Prefab saved to: Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab.
    /// </summary>
    public static class JoinManagerPrefabBuilder
    {
        private const string PrefabDir = "Assets/Assets/Prefabs/UI";
        private const string PrefabPath = "Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string PolyTexPath = "Assets/Assets/Characters/Poly/tripo_image_f374a5a4-bfb1-4339-95c0-c76fcf995f60_0_0.jpg";
        private const string OllyTexPath = "Assets/Assets/Characters/Olly/tripo_image_7421a43c-3080-44a6-a04d-c8911881e2af_0_0.jpg";

        [MenuItem("Tools/Poly & Olly/Build Join Manager Prefab")]
        public static GameObject BuildPrefab()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Texture2D polyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PolyTexPath);
            Texture2D ollyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OllyTexPath);

            // 1. Root Panel
            GameObject root = new GameObject("JoinManagerPanel", typeof(RectTransform));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            SetFullStretch(rootRt);

            Image rootBg = root.AddComponent<Image>();
            rootBg.color = new Color(0.05f, 0.07f, 0.10f, 0.96f);

            var controller = root.AddComponent<JoinManagerController>();
            var panel = root.AddComponent<JoinManagerPanel>();

            // 2. Header Panel
            GameObject headerObj = CreateUIObj("HeaderPanel", root.transform);
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -15f);
            headerRt.sizeDelta = new Vector2(0f, 90f);

            TMP_Text titleTmp = CreateText("TitleText", headerObj.transform, font, 32f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.25f, 1f), TextAlignmentOptions.Center);
            RectTransform titleRt = titleTmp.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            titleTmp.text = "JOIN & PILIH KARAKTER";

            TMP_Text instructionTmp = CreateText("InstructionText", headerObj.transform, font, 18f, FontStyles.Normal,
                new Color(0.85f, 0.88f, 0.92f, 1f), TextAlignmentOptions.Center);
            RectTransform instRt = instructionTmp.GetComponent<RectTransform>();
            instRt.anchorMin = new Vector2(0f, 0f);
            instRt.anchorMax = new Vector2(1f, 0.5f);
            instRt.offsetMin = Vector2.zero;
            instRt.offsetMax = Vector2.zero;
            instructionTmp.text = "Geser perangkat ke Poly atau Olly. Keduanya tekan Ready [A] / [Space] untuk Memulai!";

            // 3. Three Columns Container (Compact height 510px so bottom action buttons are never clipped)
            GameObject colsObj = CreateUIObj("ThreeColumnsContainer", root.transform);
            RectTransform colsRt = colsObj.GetComponent<RectTransform>();
            colsRt.anchorMin = new Vector2(0.5f, 0.5f);
            colsRt.anchorMax = new Vector2(0.5f, 0.5f);
            colsRt.pivot = new Vector2(0.5f, 0.5f);
            colsRt.anchoredPosition = new Vector2(0f, 10f);
            colsRt.sizeDelta = new Vector2(1540f, 510f);

            // ================= LEFT COLUMN: POLY =================
            GameObject polyCard = CreateUIObj("PolyColumn", colsObj.transform);
            RectTransform polyRt = polyCard.GetComponent<RectTransform>();
            polyRt.anchorMin = new Vector2(0f, 0.5f);
            polyRt.anchorMax = new Vector2(0f, 0.5f);
            polyRt.pivot = new Vector2(0.5f, 0.5f);
            polyRt.anchoredPosition = new Vector2(235f, 0f);
            polyRt.sizeDelta = new Vector2(440f, 490f);

            Image polyBg = polyCard.AddComponent<Image>();
            polyBg.color = new Color(0.08f, 0.28f, 0.55f, 0.95f);

            TMP_Text polyNameTmp = CreateText("PolyHeader", polyCard.transform, font, 28f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center);
            RectTransform pNameRt = polyNameTmp.GetComponent<RectTransform>();
            pNameRt.anchorMin = new Vector2(0f, 1f);
            pNameRt.anchorMax = new Vector2(1f, 1f);
            pNameRt.pivot = new Vector2(0.5f, 1f);
            pNameRt.anchoredPosition = new Vector2(0f, -10f);
            pNameRt.sizeDelta = new Vector2(-20f, 36f);
            polyNameTmp.text = "POLY";

            TMP_Text polySubTmp = CreateText("PolySubtitle", polyCard.transform, font, 17f, FontStyles.Bold,
                new Color(0.6f, 0.85f, 1.0f, 1f), TextAlignmentOptions.Center);
            RectTransform pSubRt = polySubTmp.GetComponent<RectTransform>();
            pSubRt.anchorMin = new Vector2(0f, 1f);
            pSubRt.anchorMax = new Vector2(1f, 1f);
            pSubRt.pivot = new Vector2(0.5f, 1f);
            pSubRt.anchoredPosition = new Vector2(0f, -44f);
            pSubRt.sizeDelta = new Vector2(-20f, 22f);
            polySubTmp.text = "[ SLOT PLAYER 1 ]";

            // Poly Portrait Box
            GameObject polyPortObj = CreateUIObj("PolyPortrait", polyCard.transform);
            RectTransform polyPortRt = polyPortObj.GetComponent<RectTransform>();
            polyPortRt.anchorMin = new Vector2(0.5f, 0.5f);
            polyPortRt.anchorMax = new Vector2(0.5f, 0.5f);
            polyPortRt.pivot = new Vector2(0.5f, 0.5f);
            polyPortRt.anchoredPosition = new Vector2(0f, 60f);
            polyPortRt.sizeDelta = new Vector2(170f, 170f);
            RawImage polyRaw = polyPortObj.AddComponent<RawImage>();
            if (polyTex != null) polyRaw.texture = polyTex;

            // Poly Empty Prompt
            GameObject polyEmptyObj = CreateUIObj("PolyEmptyPrompt", polyCard.transform);
            RectTransform pEmptyRt = polyEmptyObj.GetComponent<RectTransform>();
            pEmptyRt.anchorMin = new Vector2(0.5f, 0f);
            pEmptyRt.anchorMax = new Vector2(0.5f, 0f);
            pEmptyRt.pivot = new Vector2(0.5f, 0f);
            pEmptyRt.anchoredPosition = new Vector2(0f, 95f);
            pEmptyRt.sizeDelta = new Vector2(400f, 65f);
            TMP_Text pEmptyTmp = polyEmptyObj.AddComponent<TextMeshProUGUI>();
            pEmptyTmp.font = font;
            pEmptyTmp.fontSize = 17f;
            pEmptyTmp.fontStyle = FontStyles.Italic;
            pEmptyTmp.alignment = TextAlignmentOptions.Center;
            pEmptyTmp.color = new Color(0.85f, 0.85f, 0.85f, 0.8f);
            pEmptyTmp.text = "<< GESER PERANGKAT KE SINI\n(Slot Kosong)";

            // Poly Slot Anchor (where the chip will dock)
            GameObject polySlotAnchorObj = CreateUIObj("PolySlotAnchor", polyCard.transform);
            RectTransform polySlotAnchorRt = polySlotAnchorObj.GetComponent<RectTransform>();
            polySlotAnchorRt.anchorMin = new Vector2(0.5f, 0f);
            polySlotAnchorRt.anchorMax = new Vector2(0.5f, 0f);
            polySlotAnchorRt.pivot = new Vector2(0.5f, 0f);
            polySlotAnchorRt.anchoredPosition = new Vector2(0f, 85f);
            polySlotAnchorRt.sizeDelta = new Vector2(430f, 85f);

            // Poly Status Badge
            TMP_Text polyStatusTmp = CreateText("PolyStatusBadge", polyCard.transform, font, 18f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform pStatRt = polyStatusTmp.GetComponent<RectTransform>();
            pStatRt.anchorMin = new Vector2(0f, 0f);
            pStatRt.anchorMax = new Vector2(1f, 0f);
            pStatRt.pivot = new Vector2(0.5f, 0f);
            pStatRt.anchoredPosition = new Vector2(0f, 15f);
            pStatRt.sizeDelta = new Vector2(-20f, 36f);
            polyStatusTmp.text = "KOSONG";

            // ================= CENTER COLUMN: DEVICE POOL =================
            GameObject centerCol = CreateUIObj("CenterColumn", colsObj.transform);
            RectTransform centerRt = centerCol.GetComponent<RectTransform>();
            centerRt.anchorMin = new Vector2(0.5f, 0.5f);
            centerRt.anchorMax = new Vector2(0.5f, 0.5f);
            centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = new Vector2(0f, 0f);
            centerRt.sizeDelta = new Vector2(540f, 490f);

            Image centerBg = centerCol.AddComponent<Image>();
            centerBg.color = new Color(0.11f, 0.13f, 0.17f, 0.95f);

            TMP_Text poolHeaderTmp = CreateText("PoolHeader", centerCol.transform, font, 24f, FontStyles.Bold,
                new Color(1f, 0.9f, 0.5f, 1f), TextAlignmentOptions.Center);
            RectTransform poolHeadRt = poolHeaderTmp.GetComponent<RectTransform>();
            poolHeadRt.anchorMin = new Vector2(0f, 1f);
            poolHeadRt.anchorMax = new Vector2(1f, 1f);
            poolHeadRt.pivot = new Vector2(0.5f, 1f);
            poolHeadRt.anchoredPosition = new Vector2(0f, -10f);
            poolHeadRt.sizeDelta = new Vector2(-20f, 32f);
            poolHeaderTmp.text = "PERANGKAT INPUT";

            TMP_Text poolSubTmp = CreateText("PoolSubtitle", centerCol.transform, font, 13f, FontStyles.Normal,
                new Color(0.75f, 0.78f, 0.82f, 1f), TextAlignmentOptions.Center);
            RectTransform poolSubRt = poolSubTmp.GetComponent<RectTransform>();
            poolSubRt.anchorMin = new Vector2(0f, 1f);
            poolSubRt.anchorMax = new Vector2(1f, 1f);
            poolSubRt.pivot = new Vector2(0.5f, 1f);
            poolSubRt.anchoredPosition = new Vector2(0f, -42f);
            poolSubRt.sizeDelta = new Vector2(-20f, 20f);
            poolSubTmp.text = "<- Geser Kiri: Poly  |  Geser Kanan: Olly ->";

            // Center Pool Container (where 4 fixed device rows sit)
            GameObject poolContainerObj = CreateUIObj("CenterPoolContainer", centerCol.transform);
            RectTransform poolContRt = poolContainerObj.GetComponent<RectTransform>();
            poolContRt.anchorMin = new Vector2(0.5f, 0.5f);
            poolContRt.anchorMax = new Vector2(0.5f, 0.5f);
            poolContRt.pivot = new Vector2(0.5f, 0.5f);
            poolContRt.anchoredPosition = new Vector2(0f, -25f);
            poolContRt.sizeDelta = new Vector2(480f, 390f);

            var vlg = poolContainerObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // 4 Fixed Row Anchors for: KB Profile 1, KB Profile 2, Gamepad 1, Gamepad 2
            var rowAnchors = new System.Collections.Generic.List<RectTransform>();
            for (int r = 0; r < 4; r++)
            {
                GameObject rObj = CreateUIObj($"Row{r}_Anchor", poolContainerObj.transform);
                RectTransform rRt = rObj.GetComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(460f, 82f);
                rowAnchors.Add(rRt);
            }

            // ================= RIGHT COLUMN: OLLY =================
            GameObject ollyCard = CreateUIObj("OllyColumn", colsObj.transform);
            RectTransform ollyRt = ollyCard.GetComponent<RectTransform>();
            ollyRt.anchorMin = new Vector2(1f, 0.5f);
            ollyRt.anchorMax = new Vector2(1f, 0.5f);
            ollyRt.pivot = new Vector2(0.5f, 0.5f);
            ollyRt.anchoredPosition = new Vector2(-235f, 0f);
            ollyRt.sizeDelta = new Vector2(440f, 490f);

            Image ollyBg = ollyCard.AddComponent<Image>();
            ollyBg.color = new Color(0.18f, 0.44f, 0.12f, 0.95f);

            TMP_Text ollyNameTmp = CreateText("OllyHeader", ollyCard.transform, font, 28f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center);
            RectTransform oNameRt = ollyNameTmp.GetComponent<RectTransform>();
            oNameRt.anchorMin = new Vector2(0f, 1f);
            oNameRt.anchorMax = new Vector2(1f, 1f);
            oNameRt.pivot = new Vector2(0.5f, 1f);
            oNameRt.anchoredPosition = new Vector2(0f, -10f);
            oNameRt.sizeDelta = new Vector2(-20f, 36f);
            ollyNameTmp.text = "OLLY";

            TMP_Text ollySubTmp = CreateText("OllySubtitle", ollyCard.transform, font, 17f, FontStyles.Bold,
                new Color(0.75f, 1.0f, 0.65f, 1f), TextAlignmentOptions.Center);
            RectTransform oSubRt = ollySubTmp.GetComponent<RectTransform>();
            oSubRt.anchorMin = new Vector2(0f, 1f);
            oSubRt.anchorMax = new Vector2(1f, 1f);
            oSubRt.pivot = new Vector2(0.5f, 1f);
            oSubRt.anchoredPosition = new Vector2(0f, -44f);
            oSubRt.sizeDelta = new Vector2(-20f, 22f);
            ollySubTmp.text = "[ SLOT PLAYER 2 ]";

            // Olly Portrait Box
            GameObject ollyPortObj = CreateUIObj("OllyPortrait", ollyCard.transform);
            RectTransform ollyPortRt = ollyPortObj.GetComponent<RectTransform>();
            ollyPortRt.anchorMin = new Vector2(0.5f, 0.5f);
            ollyPortRt.anchorMax = new Vector2(0.5f, 0.5f);
            ollyPortRt.pivot = new Vector2(0.5f, 0.5f);
            ollyPortRt.anchoredPosition = new Vector2(0f, 60f);
            ollyPortRt.sizeDelta = new Vector2(170f, 170f);
            RawImage ollyRaw = ollyPortObj.AddComponent<RawImage>();
            if (ollyTex != null) ollyRaw.texture = ollyTex;

            // Olly Empty Prompt
            GameObject ollyEmptyObj = CreateUIObj("OllyEmptyPrompt", ollyCard.transform);
            RectTransform oEmptyRt = ollyEmptyObj.GetComponent<RectTransform>();
            oEmptyRt.anchorMin = new Vector2(0.5f, 0f);
            oEmptyRt.anchorMax = new Vector2(0.5f, 0f);
            oEmptyRt.pivot = new Vector2(0.5f, 0f);
            oEmptyRt.anchoredPosition = new Vector2(0f, 95f);
            oEmptyRt.sizeDelta = new Vector2(400f, 65f);
            TMP_Text oEmptyTmp = ollyEmptyObj.AddComponent<TextMeshProUGUI>();
            oEmptyTmp.font = font;
            oEmptyTmp.fontSize = 17f;
            oEmptyTmp.fontStyle = FontStyles.Italic;
            oEmptyTmp.alignment = TextAlignmentOptions.Center;
            oEmptyTmp.color = new Color(0.85f, 0.85f, 0.85f, 0.8f);
            oEmptyTmp.text = "GESER PERANGKAT KE SINI >>\n(Slot Kosong)";

            // Olly Slot Anchor (where the chip will dock)
            GameObject ollySlotAnchorObj = CreateUIObj("OllySlotAnchor", ollyCard.transform);
            RectTransform ollySlotAnchorRt = ollySlotAnchorObj.GetComponent<RectTransform>();
            ollySlotAnchorRt.anchorMin = new Vector2(0.5f, 0f);
            ollySlotAnchorRt.anchorMax = new Vector2(0.5f, 0f);
            ollySlotAnchorRt.pivot = new Vector2(0.5f, 0f);
            ollySlotAnchorRt.anchoredPosition = new Vector2(0f, 85f);
            ollySlotAnchorRt.sizeDelta = new Vector2(430f, 85f);

            // Olly Status Badge
            TMP_Text ollyStatusTmp = CreateText("OllyStatusBadge", ollyCard.transform, font, 18f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform oStatRt = ollyStatusTmp.GetComponent<RectTransform>();
            oStatRt.anchorMin = new Vector2(0f, 0f);
            oStatRt.anchorMax = new Vector2(1f, 0f);
            oStatRt.pivot = new Vector2(0.5f, 0f);
            oStatRt.anchoredPosition = new Vector2(0f, 15f);
            oStatRt.sizeDelta = new Vector2(-20f, 36f);
            ollyStatusTmp.text = "KOSONG";

            // 4. Bottom Panel & Action Buttons (Always clearly anchored at bottom with high contrast)
            GameObject bottomObj = CreateUIObj("BottomPanel", root.transform);
            RectTransform bottomRt = bottomObj.GetComponent<RectTransform>();
            bottomRt.anchorMin = new Vector2(0f, 0f);
            bottomRt.anchorMax = new Vector2(1f, 0f);
            bottomRt.pivot = new Vector2(0.5f, 0f);
            bottomRt.anchoredPosition = new Vector2(0f, 20f);
            bottomRt.sizeDelta = new Vector2(-80f, 70f);

            TMP_Text bottomStatusTmp = CreateText("BottomStatusText", bottomObj.transform, font, 18f, FontStyles.Bold,
                Color.yellow, TextAlignmentOptions.Center);
            RectTransform bStatRt = bottomStatusTmp.GetComponent<RectTransform>();
            bStatRt.anchorMin = new Vector2(0.2f, 0f);
            bStatRt.anchorMax = new Vector2(0.8f, 1f);
            bStatRt.offsetMin = Vector2.zero;
            bStatRt.offsetMax = Vector2.zero;
            bottomStatusTmp.text = "Geser perangkat untuk mengisi slot Poly dan Olly (Kedua slot wajib terisi)";

            // Back Button
            GameObject backBtnObj = CreateUIObj("Btn_Back", bottomObj.transform);
            RectTransform backRt = backBtnObj.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(10f, 0f);
            backRt.sizeDelta = new Vector2(220f, 55f);
            Image backImg = backBtnObj.AddComponent<Image>();
            backImg.color = new Color(0.28f, 0.12f, 0.12f, 0.95f);
            Button backBtn = backBtnObj.AddComponent<Button>();
            TMP_Text backTxt = CreateText("Text", backBtnObj.transform, font, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(backTxt.GetComponent<RectTransform>());
            backTxt.text = "[B] KEMBALI";

            // Start Button
            GameObject startBtnObj = CreateUIObj("Btn_Start", bottomObj.transform);
            RectTransform startRt = startBtnObj.GetComponent<RectTransform>();
            startRt.anchorMin = new Vector2(1f, 0.5f);
            startRt.anchorMax = new Vector2(1f, 0.5f);
            startRt.pivot = new Vector2(1f, 0.5f);
            startRt.anchoredPosition = new Vector2(-10f, 0f);
            startRt.sizeDelta = new Vector2(260f, 55f);
            Image startImg = startBtnObj.AddComponent<Image>();
            startImg.color = new Color(0.18f, 0.55f, 0.22f, 0.95f);
            Button startBtn = startBtnObj.AddComponent<Button>();
            startBtn.interactable = false;
            TMP_Text startTxt = CreateText("Text", startBtnObj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(startTxt.GetComponent<RectTransform>());
            startTxt.text = "MULAI GAME [A]";

            // 5. Template Chip View
            GameObject templateChip = ProceduralChipViewBuilder.BuildChipGameObject(poolContRt);
            templateChip.name = "ChipView_Template";
            templateChip.SetActive(false);

            // 6. Connect Serialized Fields on JoinManagerPanel
            SetField(panel, "polySlotAnchor", polySlotAnchorRt);
            SetField(panel, "centerPoolContainer", poolContRt);
            SetField(panel, "ollySlotAnchor", ollySlotAnchorRt);

            SetField(panel, "polyCardBackground", polyBg);
            SetField(panel, "polyPortraitImage", polyRaw);
            SetField(panel, "polyNameText", polyNameTmp);
            SetField(panel, "polyStatusText", polyStatusTmp);
            SetField(panel, "polyEmptyPrompt", polyEmptyObj);

            SetField(panel, "ollyCardBackground", ollyBg);
            SetField(panel, "ollyPortraitImage", ollyRaw);
            SetField(panel, "ollyNameText", ollyNameTmp);
            SetField(panel, "ollyStatusText", ollyStatusTmp);
            SetField(panel, "ollyEmptyPrompt", ollyEmptyObj);

            SetField(panel, "titleText", titleTmp);
            SetField(panel, "instructionText", instructionTmp);
            SetField(panel, "bottomStatusText", bottomStatusTmp);

            SetField(panel, "startButton", startBtn);
            SetField(panel, "startButtonText", startTxt);
            SetField(panel, "backButton", backBtn);
            SetField(panel, "backButtonText", backTxt);
            SetField(panel, "chipViewTemplate", templateChip);
            SetField(panel, "centerPoolRows", rowAnchors);

            Sprite gpSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Assets/Textures/UI/icon_gamepad.png");
            Sprite kbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Assets/Textures/UI/icon_keyboard.png");
            SetField(panel, "gamepadSprite", gpSprite);
            SetField(panel, "keyboardSprite", kbSprite);

            // Connect JoinManagerController fields
            SetField(controller, "panel", panel);

            // Save Prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[JoinManagerPrefabBuilder]</color> Prefab successfully created at '{PrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return prefab;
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
