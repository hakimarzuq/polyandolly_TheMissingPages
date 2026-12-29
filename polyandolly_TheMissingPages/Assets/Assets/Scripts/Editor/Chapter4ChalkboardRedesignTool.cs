using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Chapter4.AreaPerimeter;
using Chapter4.Catapult;
using Chapter5.SurfaceVolume;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    public static class Chapter4ChalkboardRedesignTool
    {
        private const string Ch4ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string Ch4MatDir = "Assets/Assets/Materials/Chapter4Revisi";
        private const string ChalkTexDir = "Assets/Assets/Textures/Chapter4/Chalkboard";

        private static readonly Color BoardAnswerNavy = new Color(0.06f, 0.17f, 0.36f, 1f);

        [MenuItem("Tools/Poly & Olly/Apply Chapter 4 Chalkboard & Materi Redesign", priority = 28)]
        public static string ApplyAll()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            TearawayMateriUnityIntegrator.ConfigureAllSpriteImporters();

            string[] boardTextures =
            {
                $"{ChalkTexDir}/Tex_Ch4_RightNoteCard.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_Persegi_K.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_PersegiPanjang_L.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_Lingkaran_K.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_Lingkaran_L.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_SelimutTabung.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_LuasPermukaanBalokCor.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_SegitigaSiku_K.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_BalokBataKolam.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_SegitigaSiku_L.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_SegitigaKaki_K.png",
                $"{ChalkTexDir}/Tex_Ch4_Mat_SegitigaKaki_L.png",
                $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_1.png",
                $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_2.png",
                $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_1.png",
                $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_2.png",
                $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_3.png",
                $"{ChalkTexDir}/Tex_Ch4_Catapult_Cube.png",
                $"{ChalkTexDir}/Tex_Ch4_Catapult_Balok.png",
                $"{ChalkTexDir}/Tex_Ch4_Catapult_Ball.png",
            };
            foreach (string texPath in boardTextures)
            {
                ConfigureBoardTextureImport(texPath);
            }

            Material rightNoteMat = EnsureBoardMaterial("Mat_Ch4_RightNoteCard", $"{ChalkTexDir}/Tex_Ch4_RightNoteCard.png");
            Material prism1Mat = EnsureBoardMaterial("Mat_Ch4_Blueprint_BridgePrism1", $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_1.png");
            Material prism2Mat = EnsureBoardMaterial("Mat_Ch4_Blueprint_BridgePrism2", $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_2.png");
            Material cyl1Mat = EnsureBoardMaterial("Mat_Ch4_Blueprint_WindmillCyl1", $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_1.png");
            Material cyl2Mat = EnsureBoardMaterial("Mat_Ch4_Blueprint_WindmillCyl2", $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_2.png");
            Material cyl3Mat = EnsureBoardMaterial("Mat_Ch4_Blueprint_WindmillCyl3", $"{ChalkTexDir}/Tex_Ch4_Bp_Cylinder_3.png");

            var scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);

            // 1. Upgrade all 4 Chalkboards in SC_Chapter4-Revisi
            UpgradeChalkboard("Chalkboard_Phase1", rightNoteMat, null, null, null);
            UpgradeChalkboard("Chalkboard_Phase2", rightNoteMat, prism1Mat, prism2Mat, null);
            UpgradeChalkboard("Chalkboard_Phase3", rightNoteMat, null, null, null);
            UpgradeChalkboard("Chalkboard_Phase4", rightNoteMat, cyl1Mat, cyl2Mat, cyl3Mat);

            // 2. Update Phase_2_Manager & Phase_4_Manager formulas to Diketahui-only + refresh EditMode previews
            var p2 = GameObject.Find("Phase_2_Manager")?.GetComponent<Chapter5PhaseInstance>();
            if (p2 != null)
            {
                var so2 = new SerializedObject(p2);
                so2.FindProperty("customStage1Header").stringValue = "Volume Prisma Segitiga";
                so2.FindProperty("customStage2Header").stringValue = "Luas Permukaan Prisma Segitiga";
                so2.FindProperty("customStage1Formula").stringValue = "Prisma Segitiga:\na = {a} m\nt1 = {t1} m\nt2 = {t2} m\nDitanya: Volume (V)";
                so2.FindProperty("customStage2Formula").stringValue = "Prisma Segitiga:\na = {a} m,  b = {b} m\nt1 = {t1} m,  t2 = {t2} m\nDitanya: Luas Permukaan";
                so2.ApplyModifiedPropertiesWithoutUndo();
                p2.ApplyEditModeChalkboardPreview(1, 0, false);
                EditorUtility.SetDirty(p2);
            }

            var p4 = GameObject.Find("Phase_4_Manager")?.GetComponent<Chapter5PhaseInstance>();
            if (p4 != null)
            {
                var so4 = new SerializedObject(p4);
                so4.FindProperty("customStage1Header").stringValue = "Luas Permukaan Tabung";
                so4.FindProperty("customStage2Header").stringValue = "Volume Tabung";
                so4.FindProperty("customStage3Header").stringValue = "Luas Persegi Panjang";
                so4.FindProperty("customStage1Formula").stringValue = "Tabung:\nr = {r} m\nt = {t} m\nπ = 22/7\nDitanya: Luas Permukaan";
                so4.FindProperty("customStage2Formula").stringValue = "Tabung:\nr = {r} m\nt = {t} m\nπ = 22/7\nDitanya: Volume (V)";
                so4.FindProperty("customStage3Formula").stringValue = "Persegi Panjang:\np = {1} m\nl = {2} m\nDitanya: Luas (L)";
                so4.ApplyModifiedPropertiesWithoutUndo();
                p4.ApplyEditModeChalkboardPreview(1, 0, false);
                EditorUtility.SetDirty(p4);
            }

            // 3. Re-wire TearawayMateri sprites on NPCs (Fase 1 3-tab spreads + Fase 2 t1/t2 spreads)
            int missing = 0;
            foreach (var npc in UnityEngine.Object.FindObjectsByType<TutorialNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc == null) continue;
                TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(npc, ref missing);
            }

            // Ensure NPC_Petani_1 dialog pages accurately describe Persegi -> Persegi Panjang -> Lingkaran
            var npc1 = GameObject.Find("NPC_Petani_1")?.GetComponent<TutorialNpc>();
            if (npc1 != null)
            {
                var soNpc1 = new SerializedObject(npc1);
                var pagesProp = soNpc1.FindProperty("pages");
                if (pagesProp != null)
                {
                    pagesProp.ClearArray();
                    pagesProp.InsertArrayElementAtIndex(0);
                    pagesProp.GetArrayElementAtIndex(0).FindPropertyRelative("pageTitle").stringValue = "Taman Herbal Kerajaan";
                    pagesProp.GetArrayElementAtIndex(0).FindPropertyRelative("pageContent").stringValue =
                        "Selamat datang di Taman Langit Kerajaan, Poly & Olly! Bantu aku mengukur Keliling Persegi lalu Luas Persegi Panjang pada petak taman agar seluruh bunga kerajaan kembali mekar.";
                    pagesProp.InsertArrayElementAtIndex(1);
                    pagesProp.GetArrayElementAtIndex(1).FindPropertyRelative("pageTitle").stringValue = "Sumur Mata Air Kerajaan";
                    pagesProp.GetArrayElementAtIndex(1).FindPropertyRelative("pageContent").stringValue =
                        "Setelah taman subur, tantangan Sumur Mata Air otomatis muncul di papan! Hitung Luas Penutup Lingkaran (L = π × r²), lalu injak Pompa Biru bergantian untuk mengalirkan air ke Kawasan Istana!";
                    soNpc1.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(npc1);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            string msg = $"OK: Chapter4ChalkboardRedesignTool complete! Missing sprites: {missing}";
            Debug.Log($"<color=green>[Chapter4ChalkboardRedesignTool]</color> {msg}");
            return msg;
        }

        private static void ConfigureBoardTextureImport(string path)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; dirty = true; }
            if (!imp.sRGBTexture) { imp.sRGBTexture = true; dirty = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (imp.maxTextureSize < 1024) { imp.maxTextureSize = 1024; dirty = true; }

            if (dirty) imp.SaveAndReimport();
        }

        private static Material EnsureBoardMaterial(string matName, string texPath)
        {
            string matPath = $"{Ch4MatDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            if (mat == null)
            {
                Material template = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_Board_RightNoteCard.mat");
                Shader shader = template != null ? template.shader : (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent"));
                mat = template != null ? new Material(template) : new Material(shader);
                mat.name = matName;
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                mat.mainTexture = tex;
            }
            mat.renderQueue = 2950;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void UpgradeChalkboard(
            string boardName,
            Material rightNoteMat,
            Material stage1Mat,
            Material stage2Mat,
            Material stage3Mat)
        {
            GameObject root = GameObject.Find(boardName);
            if (root == null) return;

            var ctrl = root.GetComponent<ChalkboardController>();
            if (ctrl == null) return;

            Transform rightCard = root.transform.Find("RightNoteCard");
            if (rightCard != null)
            {
                rightCard.localPosition = new Vector3(2.26f, 3.74f, -0.145f);
                rightCard.localScale = new Vector3(2.68f, 4.25f, 1f);
                var rRend = rightCard.GetComponent<Renderer>();
                if (rRend != null && rightNoteMat != null)
                {
                    rRend.sharedMaterial = rightNoteMat;
                    rRend.sortingOrder = 0;
                }
            }

            // Header in Yellow Ribbon
            TextMeshPro headerTxt = root.transform.Find("HeaderText")?.GetComponent<TextMeshPro>();
            if (headerTxt != null)
            {
                headerTxt.rectTransform.localPosition = new Vector3(2.26f, 5.24f, -0.165f);
                headerTxt.rectTransform.sizeDelta = new Vector2(2.24f, 0.56f);
                EditorUtility.SetDirty(headerTxt.rectTransform);
                EditorUtility.SetDirty(headerTxt);
            }

            // DIKETAHUI body text
            TextMeshPro formulaTxt = root.transform.Find("FormulaText")?.GetComponent<TextMeshPro>();
            if (formulaTxt != null)
            {
                formulaTxt.rectTransform.localPosition = new Vector3(2.26f, 4.00f, -0.165f);
                formulaTxt.rectTransform.sizeDelta = new Vector2(2.24f, 1.06f);
                formulaTxt.alignment = TextAlignmentOptions.TopLeft;
                formulaTxt.textWrappingMode = TextWrappingModes.Normal;
                formulaTxt.fontSize = 1.90f;
                formulaTxt.enableAutoSizing = true;
                formulaTxt.fontSizeMin = 1.15f;
                formulaTxt.fontSizeMax = 1.95f;
                formulaTxt.sortingOrder = 10;
                EditorUtility.SetDirty(formulaTxt.rectTransform);
                EditorUtility.SetDirty(formulaTxt);
            }

            // JAWABAN KAMU digits box moved onto Right Panel white box!
            TextMeshPro answerTxt = EnsureOrCloneBoardTmp(
                root.transform,
                "BlueprintAnswerText",
                headerTxt ?? formulaTxt,
                new Vector3(1.912f, 2.707f, -0.170f),
                new Vector2(1.26f, 0.42f),
                2.8f, 1.5f, 2.95f,
                TextAlignmentOptions.Center,
                "...");

            // Unit text right next to the white answer box on Right Panel
            TextMeshPro unitTxt = EnsureOrCloneBoardTmp(
                root.transform,
                "BlueprintAnswerUnitText",
                answerTxt ?? headerTxt ?? formulaTxt,
                new Vector3(2.945f, 2.707f, -0.170f),
                new Vector2(0.62f, 0.40f),
                2.05f, 1.25f, 2.15f,
                TextAlignmentOptions.MidlineLeft,
                "");

            // Check/Wrong marks neatly on right side of DIKETAHUI box
            foreach (string markName in new[] { "ChalkCheckmark_3D", "ChalkWrongmark_3D" })
            {
                Transform mk = root.transform.Find(markName);
                if (mk != null)
                {
                    mk.localPosition = new Vector3(3.22f, 4.46f, -0.21f);
                    mk.localScale = Vector3.one * 0.78f;
                }
            }

            var soCtrl = new SerializedObject(ctrl);
            if (stage1Mat != null) soCtrl.FindProperty("blueprintStage1Material").objectReferenceValue = stage1Mat;
            if (stage2Mat != null) soCtrl.FindProperty("blueprintStage2Material").objectReferenceValue = stage2Mat;
            if (stage3Mat != null) soCtrl.FindProperty("blueprintStage3Material").objectReferenceValue = stage3Mat;
            if (answerTxt != null) soCtrl.FindProperty("blueprintAnswerText").objectReferenceValue = answerTxt;
            if (unitTxt != null) soCtrl.FindProperty("blueprintAnswerUnitText").objectReferenceValue = unitTxt;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            Transform bpQ = root.transform.Find("BlueprintQuad");
            if (bpQ != null && stage1Mat != null)
            {
                var bpR = bpQ.GetComponent<Renderer>();
                if (bpR != null) bpR.sharedMaterial = stage1Mat;
            }

            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(root);
        }

        private static TextMeshPro EnsureOrCloneBoardTmp(
            Transform parent,
            string name,
            TextMeshPro fontTemplate,
            Vector3 localPos,
            Vector2 sizeDelta,
            float fontSize,
            float minSize,
            float maxSize,
            TextAlignmentOptions align,
            string defaultText)
        {
            Transform existing = parent.Find(name);
            TextMeshPro tmp = existing != null ? existing.GetComponent<TextMeshPro>() : null;
            if (tmp == null)
            {
                GameObject go = new GameObject(name, typeof(TextMeshPro));
                go.transform.SetParent(parent, false);
                tmp = go.GetComponent<TextMeshPro>();
                if (fontTemplate != null && fontTemplate.font != null)
                {
                    tmp.font = fontTemplate.font;
                    tmp.fontSharedMaterial = fontTemplate.fontSharedMaterial;
                }
                tmp.text = defaultText;
            }

            tmp.rectTransform.localPosition = localPos;
            tmp.rectTransform.localRotation = Quaternion.identity;
            tmp.rectTransform.localScale = Vector3.one;
            tmp.rectTransform.sizeDelta = sizeDelta;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minSize;
            tmp.fontSizeMax = maxSize;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = BoardAnswerNavy;
            tmp.sortingOrder = 10;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            EditorUtility.SetDirty(tmp.rectTransform);
            EditorUtility.SetDirty(tmp.gameObject);
            EditorUtility.SetDirty(tmp);
            return tmp;
        }
    }
}
