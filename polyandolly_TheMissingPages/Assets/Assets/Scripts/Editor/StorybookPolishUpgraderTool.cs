using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using PolyAndOlly.UI;
using Chapter4.AreaPerimeter;
using Chapter4.Editor;
using Chapter5.SurfaceVolume;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Non-destructive upgrader that applies:
    /// 1) Calibrated InteractableUI / TutorialNpc prompt heights & clean emoji-free titles across Chapter scenes
    /// 2) Original Storybook Craft Prompt & Button sprites across UI assets and UfoPrinter setup
    /// 3) Simplified Materi-style Chalkboards (Left Blueprint + Right Cream Note Card + Bottom Hint Strip)
    ///    across SC_Chapter4-Revisi and SC_Chapter5-Revisi without overwriting manual world transforms.
    /// </summary>
    public static class StorybookPolishUpgraderTool
    {
        private static readonly Color BoardHeaderInk = new Color(0.23f, 0.12f, 0.05f, 1f);
        private static readonly Color BoardBodyInk = new Color(0.14f, 0.10f, 0.07f, 1f);
        private static readonly Color BoardFeedbackInk = new Color(0.22f, 0.15f, 0.10f, 1f);
        private static readonly Color BoardAnswerNavy = new Color(0.06f, 0.17f, 0.36f, 1f);

        private const string KraftBackingTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Board_KraftBacking.png";
        private const string RightNoteCardTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Board_RightNoteCard.png";
        private const string BottomStripTexPath = "Assets/Resources/UI/TearawayUI/InGameHUD/hud_action_tag_cream.png";

        [MenuItem("Tools/Poly & Olly/Apply Storybook Prompts & Chalkboards")]
        public static void ApplyAllNonDestructiveUpgrades()
        {
            string prevScene = EditorSceneManager.GetActiveScene().path;

            // 1. Re-import all sprites (with 9-slice borders) and high-res 1024px chalkboard textures
            TearawayUiSpriteConfigTool.ConfigureAllTearawayUiSprites();

            // 2. Refresh TutorialNpc prefab with calibrated 0.70m offset above head collider
            TutorialNpcSetup.CreateOrUpdateNpcPrefab();

            // 3. Upgrade shared Ch4 & Ch5 chalkboard materials & blueprint textures
            var mats = EnsureUpgradedBoardMaterials();

            // 4. Sweep all Chapter scenes cleanly without losing existing transforms
            string[] chapterScenes =
            {
                "Assets/Scenes/SC_Chapter1-Revisi.unity",
                "Assets/Scenes/SC_Chapter2-Revisi.unity",
                "Assets/Scenes/SC_Chapter3-Revisi.unity",
                "Assets/Scenes/SC_Chapter4.unity",
                "Assets/Scenes/SC_Chapter4-Revisi.unity",
                "Assets/Scenes/SC_Chapter5-Revisi.unity",
            };

            foreach (string scenePath in chapterScenes)
            {
                if (!File.Exists(scenePath)) continue;
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool modified = false;

                modified |= UpgradeScenePromptsAndNpcs();

                if (scenePath.EndsWith("SC_Chapter4.unity", StringComparison.OrdinalIgnoreCase))
                {
                    if (GameObject.Find("Ufo_Floor_Printer_Console") != null)
                    {
                        Chapter4PrinterSetup.SetupScene();
                        modified = true;
                    }
                }
                else if (scenePath.EndsWith("SC_Chapter4-Revisi.unity", StringComparison.OrdinalIgnoreCase))
                {
                    modified |= UpgradeChapter4Chalkboards(mats);
                }
                else if (scenePath.EndsWith("SC_Chapter5-Revisi.unity", StringComparison.OrdinalIgnoreCase))
                {
                    modified |= UpgradeChapter5Chalkboards(mats);
                }

                if (modified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            Debug.Log("<color=green>[StorybookPolishUpgraderTool]</color> Successfully upgraded NPC prompt heights, Storybook UI sprites, and Ch4/Ch5 chalkboards across all scenes!");
        }

        private struct BoardMaterials
        {
            public Material ch4KraftSlate;
            public Material ch5KraftSlate;
            public Material ch4WarmWood;
            public Material ch4DarkWood;
            public Material ch4RightNote;
            public Material ch5RightNote;
            public Material ch4BottomStrip;
            public Material ch5BottomStrip;
            public Material ch4Persegi1;
            public Material ch4PersegiPanjang2;
            public Material ch4Sumur1;
            public Material ch4Sumur2;
            public Material ch4PondBlockLp;
            public Material ch4PondSiku1;
            public Material ch4PondBrick;
            public Material ch4PondSiku2;
            public Material ch4PondKaki1;
            public Material ch4PondKaki2;
            public Material ch5Cube1;
            public Material ch5Cube2;
            public Material ch5Prism1;
            public Material ch5Prism2;
            public Material ch5Cyl1;
            public Material ch5Cyl2;
            public Material ch4Check;
            public Material ch4Wrong;
            public Material ch5Check;
            public Material ch5Wrong;
        }

        private static BoardMaterials EnsureUpgradedBoardMaterials()
        {
            Texture2D kraftTex = LoadTex(KraftBackingTexPath, repeat: true, alpha: false);
            Texture2D rightTex = LoadTex(RightNoteCardTexPath, repeat: false, alpha: true);
            Texture2D stripTex = LoadTex(BottomStripTexPath, repeat: false, alpha: true);

            const string ch4Dir = "Assets/Assets/Materials/Chapter4Revisi";
            const string ch5Dir = "Assets/Assets/Materials/Chapter5Revisi";
            const string ch4BoardTex = "Assets/Assets/Textures/Chapter4/Chalkboard";
            const string ch5BoardTex = "Assets/Assets/Textures/Chapter5";

            BoardMaterials m = new BoardMaterials();
            m.ch4KraftSlate = UpdateLitTexturedMat($"{ch4Dir}/Mat_Ch4_ChalkSlate.mat", kraftTex, Color.white, new Vector2(3f, 2f));
            m.ch5KraftSlate = UpdateLitTexturedMat($"{ch5Dir}/Mat_Ch5_ChalkSlate.mat", kraftTex, Color.white, new Vector2(3f, 2f));
            m.ch4WarmWood = AssetDatabase.LoadAssetAtPath<Material>($"{ch4Dir}/Mat_Ch4_WarmWood.mat");
            m.ch4DarkWood = AssetDatabase.LoadAssetAtPath<Material>($"{ch4Dir}/Mat_Ch4_DarkWood.mat");

            m.ch4RightNote = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Board_RightNoteCard.mat", rightTex);
            m.ch5RightNote = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Board_RightNoteCard.mat", rightTex);
            m.ch4BottomStrip = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Board_BottomStrip.mat", stripTex);
            m.ch5BottomStrip = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Board_BottomStrip.mat", stripTex);

            m.ch4Persegi1 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_Persegi1.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_Persegi_K.png", false, true));
            m.ch4PersegiPanjang2 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_PersegiPanjang2.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_PersegiPanjang_L.png", false, true));
            m.ch4Sumur1 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_Sumur1.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_SelimutTabung.png", false, true));
            m.ch4Sumur2 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_Sumur2.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_Lingkaran_L.png", false, true));
            m.ch4PondBlockLp = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_BalokCorLp.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_LuasPermukaanBalokCor.png", false, true));
            m.ch4PondSiku1 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_KolamSiku1.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_SegitigaSiku_K.png", false, true));
            m.ch4PondBrick = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_BalokBataKolam.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_BalokBataKolam.png", false, true));
            m.ch4PondSiku2 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_KolamSiku2.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_SegitigaSiku_L.png", false, true));
            m.ch4PondKaki1 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_KolamSamaKaki1.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_SegitigaKaki_K.png", false, true));
            m.ch4PondKaki2 = EnsureUnlitTransparentMat($"{ch4Dir}/Mat_Ch4_Blueprint_KolamSamaKaki2.mat", LoadTex($"{ch4BoardTex}/Tex_Ch4_Mat_SegitigaKaki_L.png", false, true));

            m.ch5Cube1 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Cube1.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Cube_1.png", false, true));
            m.ch5Cube2 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Cube2.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Cube_2.png", false, true));
            m.ch5Prism1 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Prism1.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Prism_1.png", false, true));
            m.ch5Prism2 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Prism2.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Prism_2.png", false, true));
            m.ch5Cyl1 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Cylinder1.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Cylinder_1.png", false, true));
            m.ch5Cyl2 = EnsureUnlitTransparentMat($"{ch5Dir}/Mat_Ch5_Bp_Cylinder2.mat", LoadTex($"{ch5BoardTex}/Tex_Ch5_Bp_Cylinder_2.png", false, true));

            m.ch4Check = SetSolidColor($"{ch4Dir}/Mat_Ch4_ChalkCheck.mat", new Color(0.14f, 0.76f, 0.28f));
            m.ch4Wrong = SetSolidColor($"{ch4Dir}/Mat_Ch4_ChalkWrong.mat", new Color(0.86f, 0.18f, 0.18f));
            m.ch5Check = SetSolidColor($"{ch5Dir}/Mat_Ch5_ChalkCheck.mat", new Color(0.14f, 0.76f, 0.28f));
            m.ch5Wrong = SetSolidColor($"{ch5Dir}/Mat_Ch5_ChalkWrong.mat", new Color(0.86f, 0.18f, 0.18f));

            return m;
        }

        private static bool UpgradeScenePromptsAndNpcs()
        {
            bool modified = false;

            foreach (var npc in UnityEngine.Object.FindObjectsByType<TutorialNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc == null) continue;
                var so = new SerializedObject(npc);
                bool dirty = false;

                var offsetProp = so.FindProperty("promptOffset");
                if (offsetProp != null && (offsetProp.vector3Value.y > 1.4f || Mathf.Abs(offsetProp.vector3Value.y - 0.70f) < 0.05f))
                {
                    offsetProp.vector3Value = new Vector3(offsetProp.vector3Value.x, 1.25f, offsetProp.vector3Value.z);
                    dirty = true;
                }

                var titleProp = so.FindProperty("npcTitle");
                if (titleProp != null && !string.IsNullOrEmpty(titleProp.stringValue))
                {
                    string sanitized = TearawayHudThemeHelper.SanitizeSupportedDisplayText(titleProp.stringValue);
                    if (sanitized != titleProp.stringValue)
                    {
                        titleProp.stringValue = sanitized;
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    so.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
                    EditorUtility.SetDirty(npc);
                    modified = true;
                }
            }

            foreach (var ui in UnityEngine.Object.FindObjectsByType<InteractableUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ui == null) continue;
                var so = new SerializedObject(ui);
                var offsetProp = so.FindProperty("promptOffset");
                if (offsetProp != null && offsetProp.vector3Value.y > 1.2f && ui.GetComponent<Collider>() != null)
                {
                    offsetProp.vector3Value = new Vector3(offsetProp.vector3Value.x, 0.70f, offsetProp.vector3Value.z);
                    so.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
                    EditorUtility.SetDirty(ui);
                    modified = true;
                }
            }

            return modified;
        }

        private static bool UpgradeChapter4Chalkboards(BoardMaterials m)
        {
            bool modified = false;

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase1",
                m.ch4KraftSlate, m.ch4WarmWood, m.ch4DarkWood,
                m.ch4RightNote, m.ch4BottomStrip,
                m.ch4Persegi1, m.ch4PersegiPanjang2,
                m.ch4Check, m.ch4Wrong,
                ensureBlueprintQuadAndAnswer: true);

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase2",
                m.ch4KraftSlate, m.ch4WarmWood, m.ch4DarkWood,
                m.ch4RightNote, m.ch4BottomStrip,
                m.ch4Sumur1, m.ch4Sumur2,
                m.ch4Check, m.ch4Wrong,
                ensureBlueprintQuadAndAnswer: true);

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase3",
                m.ch4KraftSlate, m.ch4WarmWood, m.ch4DarkWood,
                m.ch4RightNote, m.ch4BottomStrip,
                m.ch4PondBlockLp, m.ch4PondSiku1,
                m.ch4Check, m.ch4Wrong,
                ensureBlueprintQuadAndAnswer: true,
                bpStage3Mat: m.ch4PondSiku2);

            return modified;
        }

        private static bool UpgradeChapter5Chalkboards(BoardMaterials m)
        {
            bool modified = false;

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase1",
                m.ch5KraftSlate, null, null,
                m.ch5RightNote, m.ch5BottomStrip,
                m.ch5Cube1, m.ch5Cube2,
                m.ch5Check, m.ch5Wrong,
                ensureBlueprintQuadAndAnswer: false);

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase2",
                m.ch5KraftSlate, null, null,
                m.ch5RightNote, m.ch5BottomStrip,
                m.ch5Prism1, m.ch5Prism2,
                m.ch5Check, m.ch5Wrong,
                ensureBlueprintQuadAndAnswer: false);

            modified |= UpgradeBoardObject(
                "Chalkboard_Phase3",
                m.ch5KraftSlate, null, null,
                m.ch5RightNote, m.ch5BottomStrip,
                m.ch5Cyl1, m.ch5Cyl2,
                m.ch5Check, m.ch5Wrong,
                ensureBlueprintQuadAndAnswer: false);

            foreach (var inst in UnityEngine.Object.FindObjectsByType<Chapter5PhaseInstance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (inst == null) continue;
                var so = new SerializedObject(inst);
                bool changed = false;
                foreach (string field in new[] { "customStage1Formula", "customStage2Formula" })
                {
                    var prop = so.FindProperty(field);
                    if (prop != null && !string.IsNullOrEmpty(prop.stringValue) && prop.stringValue.Contains("t△"))
                    {
                        prop.stringValue = prop.stringValue.Replace("t△", "ta");
                        changed = true;
                    }
                }
                if (changed)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(inst);
                    modified = true;
                }
            }

            return modified;
        }

        private static bool UpgradeBoardObject(
            string boardName,
            Material slateMat,
            Material warmWoodMat,
            Material darkWoodMat,
            Material rightNoteMat,
            Material bottomStripMat,
            Material bpStage1Mat,
            Material bpStage2Mat,
            Material checkMat,
            Material wrongMat,
            bool ensureBlueprintQuadAndAnswer,
            Material bpStage3Mat = null)
        {
            GameObject root = GameObject.Find(boardName);
            if (root == null) return false;

            ChalkboardController ctrl = root.GetComponent<ChalkboardController>();
            if (ctrl == null) return false;

            // 1. Standardize Board Frame / Slate / Legs to 7.90 x 5.75
            foreach (int side in new[] { -1, 1 })
            {
                Transform leg = root.transform.Find($"Leg_{(side < 0 ? "L" : "R")}");
                if (leg != null)
                {
                    leg.localPosition = new Vector3(side * 3.55f, 3.05f, 0f);
                    leg.localScale = new Vector3(0.28f, 6.1f, 0.28f);
                    if (darkWoodMat != null) leg.GetComponent<Renderer>().sharedMaterial = darkWoodMat;
                }
            }

            Transform frame = root.transform.Find("ChalkboardFrame");
            if (frame != null)
            {
                frame.localPosition = new Vector3(0f, 3.55f, 0f);
                frame.localScale = new Vector3(7.90f, 5.75f, 0.22f);
                if (warmWoodMat != null) frame.GetComponent<Renderer>().sharedMaterial = warmWoodMat;
            }

            Transform slate = root.transform.Find("ChalkboardSlate");
            if (slate != null)
            {
                slate.localPosition = new Vector3(0f, 3.55f, -0.09f);
                slate.localScale = new Vector3(7.42f, 5.26f, 0.08f);
                if (slateMat != null) slate.GetComponent<Renderer>().sharedMaterial = slateMat;
            }

            // Remove old brass pins that would sit on top of masking tape
            for (int px = -1; px <= 1; px += 2)
            {
                for (int py = -1; py <= 1; py += 2)
                {
                    Transform oldPin = root.transform.Find($"BlueprintPin_{px}_{py}");
                    if (oldPin != null) UnityEngine.Object.DestroyImmediate(oldPin.gameObject);
                }
            }

            const float bpSize = 4.25f;
            Vector3 bpCenter = new Vector3(-1.26f, 3.74f, -0.145f);

            // 2. Ensure BlueprintQuad exists and carries upgraded 1024px material
            Transform bpT = root.transform.Find("BlueprintQuad");
            if (bpT == null && ensureBlueprintQuadAndAnswer)
            {
                GameObject bpQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                bpQuad.name = "BlueprintQuad";
                bpQuad.transform.SetParent(root.transform, false);
                UnityEngine.Object.DestroyImmediate(bpQuad.GetComponent<Collider>());
                bpT = bpQuad.transform;
            }
            Renderer bpRend = bpT != null ? bpT.GetComponent<Renderer>() : null;
            if (bpT != null)
            {
                bpT.localPosition = bpCenter;
                bpT.localScale = new Vector3(bpSize, bpSize, 1f);
                if (bpRend != null && bpStage1Mat != null)
                {
                    bpRend.sharedMaterial = bpStage1Mat;
                    bpRend.sortingOrder = 0;
                }
            }

            // 3. Ensure RightNoteCard & BottomHintStrip exist
            EnsureChildQuad(root.transform, "RightNoteCard", new Vector3(2.26f, 3.74f, -0.145f), new Vector3(2.68f, bpSize, 1f), rightNoteMat);
            EnsureChildQuad(root.transform, "BottomHintStrip", new Vector3(0f, 1.15f, -0.145f), new Vector3(7.14f, 0.72f, 1f), bottomStripMat);

            // 4. Align Right-Column TMP texts with dark Storybook ink colors
            TextMeshPro headerTxt = EnsureOrUpdateBoardText(root.transform, "HeaderText", new Vector3(2.26f, 5.20f, -0.165f), 2.10f, BoardHeaderInk, new Vector2(2.22f, 0.62f));
            TextMeshPro formulaTxt = EnsureOrUpdateBoardText(root.transform, "FormulaText", new Vector3(2.26f, 3.60f, -0.165f), 2.25f, BoardBodyInk, new Vector2(2.36f, 2.15f));
            TextMeshPro feedbackTxt = EnsureOrUpdateBoardText(root.transform, "FeedbackText", new Vector3(0f, 1.15f, -0.165f), 1.42f, BoardFeedbackInk, new Vector2(6.40f, 0.58f));

            TextMeshPro answerTxt = null;
            Transform ansT = root.transform.Find("BlueprintAnswerText");
            Vector3 ansPos = bpCenter + new Vector3(0.228f * bpSize, -0.302f * bpSize, -0.025f);
            if (!ensureBlueprintQuadAndAnswer)
            {
                if (ansT != null) UnityEngine.Object.DestroyImmediate(ansT.gameObject);
            }
            else if (ansT == null)
            {
                answerTxt = EnsureOrUpdateBoardText(root.transform, "BlueprintAnswerText", ansPos, 2.8f, BoardAnswerNavy, new Vector2(0.84f, 0.25f));
                answerTxt.fontSizeMin = 1.5f;
                answerTxt.sortingOrder = 10;
                answerTxt.text = "...";
            }
            else
            {
                answerTxt = ansT.GetComponent<TextMeshPro>();
                if (answerTxt != null)
                {
                    answerTxt.rectTransform.localPosition = ansPos;
                    answerTxt.rectTransform.sizeDelta = new Vector2(0.84f, 0.25f);
                    answerTxt.alignment = TextAlignmentOptions.Center;
                    answerTxt.color = BoardAnswerNavy;
                    answerTxt.sortingOrder = 10;
                    EditorUtility.SetDirty(answerTxt.rectTransform);
                    EditorUtility.SetDirty(answerTxt.gameObject);
                    EditorUtility.SetDirty(answerTxt);
                }
            }

            // 5. Align 3D checkmark & crossmark in front of RightNoteCard
            Transform checkRoot = root.transform.Find("ChalkCheckmark_3D");
            if (checkRoot != null)
            {
                checkRoot.localPosition = new Vector3(2.26f, 2.15f, -0.21f);
                if (checkMat != null)
                    foreach (var r in checkRoot.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = checkMat;
            }
            Transform wrongRoot = root.transform.Find("ChalkWrongmark_3D");
            if (wrongRoot != null)
            {
                wrongRoot.localPosition = new Vector3(2.26f, 2.15f, -0.21f);
                if (wrongMat != null)
                    foreach (var r in wrongRoot.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = wrongMat;
            }

            var soCtrl = new SerializedObject(ctrl);
            if (headerTxt != null) soCtrl.FindProperty("headerText").objectReferenceValue = headerTxt;
            if (formulaTxt != null) soCtrl.FindProperty("formulaText").objectReferenceValue = formulaTxt;
            if (feedbackTxt != null) soCtrl.FindProperty("feedbackText").objectReferenceValue = feedbackTxt;
            if (bpRend != null) soCtrl.FindProperty("blueprintQuadRenderer").objectReferenceValue = bpRend;
            if (bpStage1Mat != null) soCtrl.FindProperty("blueprintStage1Material").objectReferenceValue = bpStage1Mat;
            if (bpStage2Mat != null) soCtrl.FindProperty("blueprintStage2Material").objectReferenceValue = bpStage2Mat;
            if (bpStage3Mat != null) soCtrl.FindProperty("blueprintStage3Material").objectReferenceValue = bpStage3Mat;
            soCtrl.FindProperty("blueprintAnswerText").objectReferenceValue = answerTxt;
            soCtrl.ApplyModifiedProperties();

            EditorUtility.SetDirty(root);
            return true;
        }

        private static void EnsureChildQuad(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            if (mat == null) return;
            Transform t = parent.Find(name);
            if (t == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                go.transform.SetParent(parent, false);
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                t = go.transform;
            }
            t.localPosition = localPos;
            t.localScale = localScale;
            Renderer r = t.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.sortingOrder = 0;
            }
        }

        private static TextMeshPro EnsureOrUpdateBoardText(Transform parent, string name, Vector3 localPos, float fontSize, Color color, Vector2 sizeDelta)
        {
            Transform t = parent.Find(name);
            TextMeshPro tmp;
            if (t == null)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshPro));
                go.transform.SetParent(parent, false);
                tmp = go.GetComponent<TextMeshPro>();
            }
            else
            {
                tmp = t.GetComponent<TextMeshPro>();
                if (tmp == null) tmp = t.gameObject.AddComponent<TextMeshPro>();
            }
            tmp.rectTransform.localPosition = localPos;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Max(1.05f, fontSize * 0.48f);
            tmp.enableAutoSizing = true;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = sizeDelta;
            EditorUtility.SetDirty(tmp);
            return tmp;
        }

        private static Texture2D LoadTex(string assetPath, bool repeat, bool alpha)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                bool dirty = false;
                if (ti.alphaIsTransparency != alpha) { ti.alphaIsTransparency = alpha; dirty = true; }
                TextureWrapMode targetWrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (ti.wrapMode != targetWrap) { ti.wrapMode = targetWrap; dirty = true; }
                // Aktifkan mipmap + Trilinear + Anisotropic Filtering agar tekstur papan 3D bebas efek Moire
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; dirty = true; }
                if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; dirty = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material UpdateLitTexturedMat(string path, Texture2D tex, Color tint, Vector2 tiling)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
                mat.mainTexture = tex;
                mat.mainTextureScale = tiling;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureUnlitTransparentMat(string path, Texture2D tex)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.color = Color.white;
            if (mat.HasProperty("_QueueOffset")) mat.SetFloat("_QueueOffset", -50f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 2950;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material SetSolidColor(string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return null;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
