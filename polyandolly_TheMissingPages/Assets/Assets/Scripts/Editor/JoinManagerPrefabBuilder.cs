using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builds the Tearaway Papercraft JoinManagerPanel prefab with:
    /// - Full 1920x1080 FigCraft Tearaway accordion board (coop_full_stage_bg.png)
    /// - Live 3D Idle Poly & Olly rendered via self-contained CoopCharacter3DStage (works in MainMenu & PauseMenu)
    /// - 4 fixed center device rows + stitched paper chips + craft action buttons.
    /// Prefab saved to: Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab.
    /// </summary>
    public static class JoinManagerPrefabBuilder
    {
        private const string PrefabDir = "Assets/Assets/Prefabs/UI";
        private const string PrefabPath = "Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string StageBgPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_full_stage_bg.png";
        private const string BadgeReadyPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_badge_green.png";
        private const string BadgeWaitingPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_badge_yellow.png";
        private const string IconGamepadPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_icon_gamepad.png";
        private const string IconKeyboardPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_icon_keyboard.png";
        private const string BtnBackPath = "Assets/Resources/UI/TearawayUI/ConfirmDialog/btn_cancel_bg.png";
        private const string BtnStartPath = "Assets/Resources/UI/TearawayUI/PauseMenu/pause_btn_green.png";

        private const string PolyPrefabPath = "Assets/Resources/Prefabs/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Resources/Prefabs/Olly_Player.prefab";

        [MenuItem("Tools/Poly & Olly/Build Join Manager Prefab")]
        public static GameObject BuildPrefab()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite stageBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StageBgPath);
            Sprite badgeReadySprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeReadyPath);
            Sprite badgeWaitingSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BadgeWaitingPath);
            Sprite gpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconGamepadPath);
            Sprite kbSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconKeyboardPath);
            Sprite btnBackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnBackPath);
            Sprite btnStartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnStartPath);

            GameObject polyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyPrefabPath);
            GameObject ollyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OllyPrefabPath);

            // 1. Root Panel (Full-screen Tearaway Papercraft Stage)
            GameObject root = new GameObject("JoinManagerPanel", typeof(RectTransform));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            SetFullStretch(rootRt);

            Image rootBg = root.AddComponent<Image>();
            rootBg.color = stageBgSprite != null ? Color.white : new Color(0.55f, 0.37f, 0.24f, 1f);
            if (stageBgSprite != null)
            {
                rootBg.sprite = stageBgSprite;
                rootBg.preserveAspect = false;
            }

            var controller = root.AddComponent<JoinManagerController>();
            var panel = root.AddComponent<JoinManagerPanel>();
            var stage3D = root.AddComponent<CoopCharacter3DStage>();

            // 2. Top Yellow Ribbon Title (matches coop_full_stage_bg.png yellow banner at figX=358..1554, figY=28..108)
            TMP_Text titleTmp = CreateText("TitleText", root.transform, font, 31f, FontStyles.Bold,
                new Color(0.14f, 0.10f, 0.07f, 1f), TextAlignmentOptions.Center);
            RectTransform titleRt = titleTmp.GetComponent<RectTransform>();
            SetCenterRect(titleRt, -4f, 472f, 1140f, 68f);
            titleTmp.text = "PILIH KARAKTER & KONTROLER";

            // Hidden/subtle instruction text kept wired for controller compatibility (already baked in stage header)
            TMP_Text instructionTmp = CreateText("InstructionText", root.transform, font, 14f, FontStyles.Normal,
                new Color(0.29f, 0.21f, 0.15f, 0f), TextAlignmentOptions.Center);
            SetCenterRect(instructionTmp.GetComponent<RectTransform>(), 0f, 340f, 520f, 24f);
            instructionTmp.text = string.Empty;

            // ================= LEFT COLUMN: POLY (3D IDLE + ATTACHED CHIP SLOT) =================
            // Transparent holder aligning with Poly's column
            GameObject polyCol = CreateUIObj("PolyColumn", root.transform);
            SetCenterRect(polyCol.GetComponent<RectTransform>(), -598f, 0f, 540f, 800f);
            Image polyBg = polyCol.AddComponent<Image>();
            polyBg.color = new Color(1f, 1f, 1f, 0f);
            polyBg.raycastTarget = false;

            // Poly Status Badge Pill (top-right inside Poly blue card above the crinkled box)
            GameObject polyBadgeObj = CreateUIObj("PolyStatusBadgeObj", root.transform);
            SetCenterRect(polyBadgeObj.GetComponent<RectTransform>(), -446f, 304f, 196f, 48f);
            Image polyBadgeImg = polyBadgeObj.AddComponent<Image>();
            polyBadgeImg.sprite = badgeWaitingSprite;
            polyBadgeImg.color = Color.white;
            polyBadgeImg.preserveAspect = true;
            polyBadgeImg.raycastTarget = false;

            TMP_Text polyStatusTmp = CreateText("PolyStatusBadge", polyBadgeObj.transform, font, 16f, FontStyles.Bold,
                new Color(0.14f, 0.10f, 0.07f, 1f), TextAlignmentOptions.Center);
            SetFullStretch(polyStatusTmp.GetComponent<RectTransform>());
            polyStatusTmp.text = "MENUNGGU...";

            // Poly 3D Idle Portrait RawImage (centered inside blue crinkled paper box: figX=114..610, figY=272..690)
            GameObject polyPortObj = CreateUIObj("PolyPortrait", root.transform);
            SetCenterRect(polyPortObj.GetComponent<RectTransform>(), -598f, 58f, 412f, 412f);
            RawImage polyRaw = polyPortObj.AddComponent<RawImage>();
            polyRaw.color = Color.white;
            polyRaw.raycastTarget = false;

            // Hidden Poly Name Text kept wired (POLY label is already styled on coop_full_stage_bg)
            TMP_Text polyNameTmp = CreateText("PolyHeader", polyCol.transform, font, 22f, FontStyles.Bold,
                new Color(0.10f, 0.25f, 0.45f, 0f), TextAlignmentOptions.Left);
            SetCenterRect(polyNameTmp.GetComponent<RectTransform>(), -180f, -195f, 180f, 36f);
            polyNameTmp.text = "POLY";

            // Poly Empty Prompt (shown when no device assigned to Poly)
            GameObject polyEmptyObj = CreateUIObj("PolyEmptyPrompt", root.transform);
            SetCenterRect(polyEmptyObj.GetComponent<RectTransform>(), -598f, -296f, 468f, 92f);
            Image pEmptyBg = polyEmptyObj.AddComponent<Image>();
            pEmptyBg.color = new Color(1f, 0.98f, 0.94f, 0.55f);
            pEmptyBg.raycastTarget = false;
            TMP_Text pEmptyTmp = CreateText("Text", polyEmptyObj.transform, font, 17f, FontStyles.Bold,
                new Color(0.16f, 0.28f, 0.46f, 0.95f), TextAlignmentOptions.Center);
            SetFullStretch(pEmptyTmp.GetComponent<RectTransform>());
            pEmptyTmp.text = "<< GESER KONTROLER KE SINI\n(Slot Player 1 — Poly)";

            // Poly Slot Anchor (where assigned chip docks below Poly name & heart patch)
            GameObject polySlotAnchorObj = CreateUIObj("PolySlotAnchor", root.transform);
            SetCenterRect(polySlotAnchorObj.GetComponent<RectTransform>(), -598f, -296f, 494f, 108f);

            // ================= CENTER COLUMN: DEVICE POOL (4 FIXED ROWS) =================
            GameObject poolContainerObj = CreateUIObj("CenterPoolContainer", root.transform);
            SetCenterRect(poolContainerObj.GetComponent<RectTransform>(), 0f, 78f, 540f, 404f);

            var vlg = poolContainerObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var rowAnchors = new List<RectTransform>();
            for (int r = 0; r < 4; r++)
            {
                GameObject rObj = CreateUIObj($"Row{r}_Anchor", poolContainerObj.transform);
                RectTransform rRt = rObj.GetComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(510f, 92f);
                rowAnchors.Add(rRt);
            }

            // ================= RIGHT COLUMN: OLLY (3D IDLE + ATTACHED CHIP SLOT) =================
            GameObject ollyCol = CreateUIObj("OllyColumn", root.transform);
            SetCenterRect(ollyCol.GetComponent<RectTransform>(), 596f, 0f, 540f, 800f);
            Image ollyBg = ollyCol.AddComponent<Image>();
            ollyBg.color = new Color(1f, 1f, 1f, 0f);
            ollyBg.raycastTarget = false;

            // Olly Status Badge Pill (top-right inside Olly pink card)
            GameObject ollyBadgeObj = CreateUIObj("OllyStatusBadgeObj", root.transform);
            SetCenterRect(ollyBadgeObj.GetComponent<RectTransform>(), 744f, 304f, 196f, 48f);
            Image ollyBadgeImg = ollyBadgeObj.AddComponent<Image>();
            ollyBadgeImg.sprite = badgeWaitingSprite;
            ollyBadgeImg.color = Color.white;
            ollyBadgeImg.preserveAspect = true;
            ollyBadgeImg.raycastTarget = false;

            TMP_Text ollyStatusTmp = CreateText("OllyStatusBadge", ollyBadgeObj.transform, font, 16f, FontStyles.Bold,
                new Color(0.14f, 0.10f, 0.07f, 1f), TextAlignmentOptions.Center);
            SetFullStretch(ollyStatusTmp.GetComponent<RectTransform>());
            ollyStatusTmp.text = "MENUNGGU...";

            // Olly 3D Idle Portrait RawImage (centered inside pink crinkled paper box: figX=1308..1804, figY=272..690)
            GameObject ollyPortObj = CreateUIObj("OllyPortrait", root.transform);
            SetCenterRect(ollyPortObj.GetComponent<RectTransform>(), 596f, 58f, 412f, 412f);
            RawImage ollyRaw = ollyPortObj.AddComponent<RawImage>();
            ollyRaw.color = Color.white;
            ollyRaw.raycastTarget = false;

            TMP_Text ollyNameTmp = CreateText("OllyHeader", ollyCol.transform, font, 22f, FontStyles.Bold,
                new Color(0.45f, 0.12f, 0.22f, 0f), TextAlignmentOptions.Left);
            SetCenterRect(ollyNameTmp.GetComponent<RectTransform>(), -180f, -195f, 180f, 36f);
            ollyNameTmp.text = "OLLY";

            // Olly Empty Prompt
            GameObject ollyEmptyObj = CreateUIObj("OllyEmptyPrompt", root.transform);
            SetCenterRect(ollyEmptyObj.GetComponent<RectTransform>(), 596f, -296f, 468f, 92f);
            Image oEmptyBg = ollyEmptyObj.AddComponent<Image>();
            oEmptyBg.color = new Color(1f, 0.97f, 0.95f, 0.55f);
            oEmptyBg.raycastTarget = false;
            TMP_Text oEmptyTmp = CreateText("Text", ollyEmptyObj.transform, font, 17f, FontStyles.Bold,
                new Color(0.46f, 0.14f, 0.22f, 0.95f), TextAlignmentOptions.Center);
            SetFullStretch(oEmptyTmp.GetComponent<RectTransform>());
            oEmptyTmp.text = "GESER KONTROLER KE SINI >>\n(Slot Player 2 — Olly)";

            // Olly Slot Anchor
            GameObject ollySlotAnchorObj = CreateUIObj("OllySlotAnchor", root.transform);
            SetCenterRect(ollySlotAnchorObj.GetComponent<RectTransform>(), 596f, -296f, 494f, 108f);

            // ================= BOTTOM BAR: STATUS STRIP + CRAFT ACTION BUTTONS =================
            TMP_Text bottomStatusTmp = CreateText("BottomStatusText", root.transform, font, 17.5f, FontStyles.Bold,
                new Color(0.98f, 0.96f, 0.90f, 1f), TextAlignmentOptions.Center);
            SetCenterRect(bottomStatusTmp.GetComponent<RectTransform>(), 0f, -451f, 1040f, 46f);
            bottomStatusTmp.text = "Geser perangkat ke kiri (Poly) atau kanan (Olly) — kedua karakter wajib terisi";

            // Back Button (Left of bottom status ribbon)
            GameObject backBtnObj = CreateUIObj("Btn_Back", root.transform);
            SetCenterRect(backBtnObj.GetComponent<RectTransform>(), -706f, -451f, 212f, 64f);
            Image backImg = backBtnObj.AddComponent<Image>();
            backImg.sprite = btnBackSprite;
            backImg.color = Color.white;
            backImg.preserveAspect = false;
            Button backBtn = backBtnObj.AddComponent<Button>();
            TMP_Text backTxt = CreateText("Text", backBtnObj.transform, font, 19f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center);
            SetFullStretch(backTxt.GetComponent<RectTransform>());
            backTxt.text = "[Esc] KEMBALI";

            // Start Button (Right of bottom status ribbon)
            GameObject startBtnObj = CreateUIObj("Btn_Start", root.transform);
            SetCenterRect(startBtnObj.GetComponent<RectTransform>(), 700f, -451f, 236f, 64f);
            Image startImg = startBtnObj.AddComponent<Image>();
            startImg.sprite = btnStartSprite;
            startImg.color = Color.white;
            startImg.preserveAspect = false;
            Button startBtn = startBtnObj.AddComponent<Button>();
            startBtn.interactable = false;
            var startColors = startBtn.colors;
            startColors.disabledColor = new Color(0.68f, 0.68f, 0.68f, 0.72f);
            startBtn.colors = startColors;
            TMP_Text startTxt = CreateText("Text", startBtnObj.transform, font, 18.5f, FontStyles.Bold,
                Color.white, TextAlignmentOptions.Center);
            SetFullStretch(startTxt.GetComponent<RectTransform>());
            startTxt.text = "MULAI GAME";

            // 5. Template Chip View
            GameObject templateChip = ProceduralChipViewBuilder.BuildChipGameObject(poolContainerObj.transform);
            templateChip.name = "ChipView_Template";
            templateChip.SetActive(false);

            // 6. Wire CoopCharacter3DStage
            SetField(stage3D, "polyTargetImage", polyRaw);
            SetField(stage3D, "ollyTargetImage", ollyRaw);
            SetField(stage3D, "polyPrefab", polyPrefab);
            SetField(stage3D, "ollyPrefab", ollyPrefab);

            // 7. Wire JoinManagerPanel
            SetField(panel, "polySlotAnchor", polySlotAnchorObj.GetComponent<RectTransform>());
            SetField(panel, "centerPoolContainer", poolContainerObj.GetComponent<RectTransform>());
            SetField(panel, "ollySlotAnchor", ollySlotAnchorObj.GetComponent<RectTransform>());

            SetField(panel, "polyCardBackground", polyBg);
            SetField(panel, "polyPortraitImage", polyRaw);
            SetField(panel, "polyNameText", polyNameTmp);
            SetField(panel, "polyStatusBadgeBg", polyBadgeImg);
            SetField(panel, "polyStatusText", polyStatusTmp);
            SetField(panel, "polyEmptyPrompt", polyEmptyObj);

            SetField(panel, "ollyCardBackground", ollyBg);
            SetField(panel, "ollyPortraitImage", ollyRaw);
            SetField(panel, "ollyNameText", ollyNameTmp);
            SetField(panel, "ollyStatusBadgeBg", ollyBadgeImg);
            SetField(panel, "ollyStatusText", ollyStatusTmp);
            SetField(panel, "ollyEmptyPrompt", ollyEmptyObj);

            SetField(panel, "character3DStage", stage3D);
            SetField(panel, "badgeReadySprite", badgeReadySprite);
            SetField(panel, "badgeWaitingSprite", badgeWaitingSprite);

            SetField(panel, "titleText", titleTmp);
            SetField(panel, "instructionText", instructionTmp);
            SetField(panel, "bottomStatusText", bottomStatusTmp);

            SetField(panel, "startButton", startBtn);
            SetField(panel, "startButtonText", startTxt);
            SetField(panel, "backButton", backBtn);
            SetField(panel, "backButtonText", backTxt);
            SetField(panel, "chipViewTemplate", templateChip);
            SetField(panel, "centerPoolRows", rowAnchors);

            SetField(panel, "gamepadSprite", gpSprite);
            SetField(panel, "keyboardSprite", kbSprite);

            // Connect JoinManagerController fields
            SetField(controller, "panel", panel);

            // Save Prefab
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[JoinManagerPrefabBuilder]</color> Tearaway 3D-Idle Prefab created at '{PrefabPath}'!");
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
