#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;
using PolyAndOlly.Puzzle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Membangun Base Prefab Plate_▼ beserta Prefab Variants per tombol bangun ruang (Fase 1 & 2)
    /// serta Adv3_DualBtn_L/R, dengan warna PlateCap mengikuti material Gate_Row* (Ruang_*_mat),
    /// lalu menghubungkannya ke instance di SC_Chapter2-Revisi.unity tanpa mengubah transform maupun fungsi.
    /// </summary>
    public static class Chapter2PlatePrefabTool
    {
        private const string PlateMatDir = "Assets/Materials/Chapter2/Plates";
        private const string PlatePrefabDir = "Assets/Prefabs/Chapter2/Plates";
        private const string Ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";

        private static readonly BangunRuangType[] ButtonShapes =
        {
            BangunRuangType.Kubus,
            BangunRuangType.Balok,
            BangunRuangType.Tabung,
            BangunRuangType.Bola,
            BangunRuangType.Kerucut,
            BangunRuangType.Limas
        };

        [MenuItem("Tools/Poly & Olly/Chapter 2/Standardize Plate Buttons & Prefabs", priority = 50)]
        public static void BuildAndApplyPlatePrefabs()
        {
            EnsureFolder(PlateMatDir);
            EnsureFolder(PlatePrefabDir);

            // 1. Muat aset referensi milik Plate_▼
            Mesh rimMesh = LoadFirstMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_SymbolPlate_Rim.fbx");
            Mesh capMesh = LoadFirstMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_SymbolPlate_Cap.fbx");
            Material mossMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Stone_Moss.mat");
            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Grass_Mid.mat");
            Material barkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Kraft_Bark.mat");
            Material defaultCapMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter1/Expansion/Mat_Origami_CyanGlow.mat");
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Fredoka SDF.asset")
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            AudioClip pressureClip = FindAudioClip("SFX_PressureButton_Press");
            AudioClip slamPressClip = FindAudioClip("SFX_SlamButton_Press_01");
            AudioClip slamResetClip = FindAudioClip("SFX_SlamButton_Reset");

            if (rimMesh == null || capMesh == null)
            {
                Debug.LogError("[Chapter2PlatePrefabTool] Mesh M_Ch1_SymbolPlate_Rim / M_Ch1_SymbolPlate_Cap tidak ditemukan!");
                return;
            }

            // 2. Buat / perbarui Material PlateCap per bentuk sesuai warna Gate (Ruang_<Shape>_mat)
            var shapeColors = new Dictionary<BangunRuangType, Color>();
            var shapeCapMats = new Dictionary<BangunRuangType, Material>();
            foreach (var shape in ButtonShapes)
            {
                Color c = ResolveGateShapeColor(shape);
                shapeColors[shape] = c;
                shapeCapMats[shape] = EnsureSolidPlateCapMaterial($"{PlateMatDir}/Mat_Ch2_PlateCap_{shape}.mat", c);
            }

            Color dualCyan = new Color(0.20f, 0.88f, 1.0f, 1.0f); // #33E0FF
            Material dualMatL = EnsureSolidPlateCapMaterial($"{PlateMatDir}/Mat_Ch2_PlateCap_DualL.mat", dualCyan);
            Material dualMatR = EnsureSolidPlateCapMaterial($"{PlateMatDir}/Mat_Ch2_PlateCap_DualR.mat", dualCyan);

            // 3. Buat Base Prefab (PF_Ch2_Plate_Base.prefab) identik dengan Plate_▼
            string basePrefabPath = $"{PlatePrefabDir}/PF_Ch2_Plate_Base.prefab";
            GameObject basePrefab = BuildBasePlatePrefab(
                basePrefabPath, rimMesh, capMesh,
                new[] { mossMat, grassMat, barkMat },
                defaultCapMat, fontAsset);

            // 4. Buat Prefab Variants untuk ke-6 Bangun Ruang & DualBtn L/R
            var shapeVariants = new Dictionary<BangunRuangType, GameObject>();
            foreach (var shape in ButtonShapes)
            {
                string varPath = $"{PlatePrefabDir}/PF_Ch2_Plate_{shape}.prefab";
                shapeVariants[shape] = BuildShapeButtonVariant(
                    basePrefab, varPath, shape, shapeColors[shape], shapeCapMats[shape], pressureClip);
            }

            GameObject dualVarL = BuildDualButtonVariant(
                basePrefab, $"{PlatePrefabDir}/PF_Ch2_Plate_DualBtn_L.prefab",
                "<b>TOMBOL\nKIRI</b>", dualCyan, dualMatL, slamPressClip, slamResetClip);
            GameObject dualVarR = BuildDualButtonVariant(
                basePrefab, $"{PlatePrefabDir}/PF_Ch2_Plate_DualBtn_R.prefab",
                "<b>TOMBOL\nKANAN</b>", dualCyan, dualMatR, slamPressClip, slamResetClip);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Terapkan ke SC_Chapter2-Revisi.unity sambil menjaga posisi/rotasi/skala, label, dan koneksi
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid() || activeScene.path != Ch2ScenePath)
            {
                activeScene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            var refMap = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            int replacedShapeBtns = 0;
            int replacedDualBtns = 0;

            var oldShapeBtns = UnityEngine.Object.FindObjectsByType<ShapePressureButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var oldBtn in oldShapeBtns)
            {
                if (oldBtn == null || oldBtn.gameObject.scene != activeScene) continue;
                if (!oldBtn.gameObject.name.StartsWith("Button_", StringComparison.Ordinal)) continue;

                BangunRuangType shape = oldBtn.BangunRuangType;
                if (!shapeVariants.TryGetValue(shape, out GameObject varPrefab) || varPrefab == null) continue;

                ReplaceWithShapeVariant(oldBtn, varPrefab, shapeColors[shape], refMap);
                replacedShapeBtns++;
            }

            var oldSlamBtns = UnityEngine.Object.FindObjectsByType<SlamButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var oldSlam in oldSlamBtns)
            {
                if (oldSlam == null || oldSlam.gameObject.scene != activeScene) continue;
                if (oldSlam.gameObject.name == "Adv3_DualBtn_L")
                {
                    ReplaceWithSlamVariant(oldSlam, dualVarL, refMap);
                    replacedDualBtns++;
                }
                else if (oldSlam.gameObject.name == "Adv3_DualBtn_R")
                {
                    ReplaceWithSlamVariant(oldSlam, dualVarR, refMap);
                    replacedDualBtns++;
                }
            }

            int remappedProps = RemapAllSceneObjectReferences(activeScene, refMap);

            // Bersihkan old GameObjects setelah seluruh referensi scene selesai dipindahkan
            foreach (var oldObj in refMap.Keys)
            {
                if (oldObj is GameObject go && go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=green>[Chapter2PlatePrefabTool]</color> Selesai! Prefab base + 8 variant dibuat; " +
                      $"diganti {replacedShapeBtns} Button_* & {replacedDualBtns} Adv3_DualBtn_*, {remappedProps} referensi scene dipetakan ulang.");
        }

        private static GameObject BuildBasePlatePrefab(
            string path,
            Mesh rimMesh,
            Mesh capMesh,
            Material[] rimMaterials,
            Material capMat,
            TMP_FontAsset fontAsset)
        {
            GameObject root = new GameObject("PF_Ch2_Plate_Base");

            GameObject rimGo = new GameObject("PlateRim");
            rimGo.transform.SetParent(root.transform, false);
            rimGo.transform.localPosition = Vector3.zero;
            rimGo.transform.localRotation = Quaternion.identity;
            rimGo.transform.localScale = new Vector3(2.40f, 0.14f, 2.40f);
            rimGo.AddComponent<MeshFilter>().sharedMesh = rimMesh;
            var rimMr = rimGo.AddComponent<MeshRenderer>();
            rimMr.sharedMaterials = FilterValidMaterials(rimMaterials);

            GameObject capGo = new GameObject("PlateCap");
            capGo.transform.SetParent(root.transform, false);
            capGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            capGo.transform.localRotation = Quaternion.identity;
            capGo.transform.localScale = new Vector3(1.90f, 0.14f, 1.90f);
            capGo.AddComponent<MeshFilter>().sharedMesh = capMesh;
            var capMr = capGo.AddComponent<MeshRenderer>();
            if (capMat != null) capMr.sharedMaterial = capMat;
            var capCol = capGo.AddComponent<BoxCollider>();
            capCol.isTrigger = false;
            capCol.center = Vector3.zero;
            capCol.size = Vector3.one;

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(capGo.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            iconGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            iconGo.transform.localScale = Vector3.one;
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(0.88f, 0.88f);
            var tmp = iconGo.AddComponent<TextMeshPro>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.text = "<b>▼</b>";
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.65f;
            tmp.fontSizeMax = 2.60f;
            tmp.fontSize = 2.35f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildShapeButtonVariant(
            GameObject basePrefab,
            string variantPath,
            BangunRuangType shape,
            Color idleColor,
            Material capMat,
            AudioClip clickClip)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            inst.name = $"PF_Ch2_Plate_{shape}";

            var capTf = inst.transform.Find("PlateCap");
            if (capTf != null)
            {
                var capMr = capTf.GetComponent<MeshRenderer>();
                if (capMr != null && capMat != null) capMr.sharedMaterial = capMat;

                var tmp = capTf.Find("Icon")?.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    string raw = BangunRuangMetadata.GetIndonesianName(shape);
                    if (raw.Length > 10 && raw.Contains(" "))
                    {
                        int idx = raw.IndexOf(' ');
                        raw = raw.Substring(0, idx) + "\n" + raw.Substring(idx + 1);
                    }
                    tmp.text = $"<b>{raw.ToUpperInvariant()}</b>";
                }
            }

            var trigCol = inst.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 0.20f, 0f);
            trigCol.size = new Vector3(1.75f, 0.36f, 1.75f);

            var audio = inst.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;

            var btn = inst.AddComponent<ShapePressureButton>();
            var so = new SerializedObject(btn);
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)shape;
            so.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
            so.FindProperty("buttonCap").objectReferenceValue = capTf;
            so.FindProperty("pressDepth").floatValue = 0.06f;
            so.FindProperty("pressSpeed").floatValue = 12f;
            so.FindProperty("boxHoldRadiusXZ").floatValue = 0.90f;
            so.FindProperty("allowStepActivation").boolValue = true;
            so.FindProperty("buttonRenderer").objectReferenceValue = capTf != null ? capTf.GetComponent<Renderer>() : null;
            so.FindProperty("idleShapeColor").colorValue = idleColor;
            so.FindProperty("activeEmissionColor").colorValue = new Color(0.15f, 1.0f, 0.4f, 1f);
            so.FindProperty("showWorldUI").boolValue = false;
            so.FindProperty("audioSource").objectReferenceValue = audio;
            if (clickClip != null) so.FindProperty("buttonClickSound").objectReferenceValue = clickClip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(inst, variantPath);
            UnityEngine.Object.DestroyImmediate(inst);
            return saved;
        }

        private static GameObject BuildDualButtonVariant(
            GameObject basePrefab,
            string variantPath,
            string labelText,
            Color idleColor,
            Material capMat,
            AudioClip pressClip,
            AudioClip resetClip)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            inst.name = System.IO.Path.GetFileNameWithoutExtension(variantPath);
            inst.tag = "SlamButton";

            var capTf = inst.transform.Find("PlateCap");
            if (capTf != null)
            {
                var capMr = capTf.GetComponent<MeshRenderer>();
                if (capMr != null && capMat != null) capMr.sharedMaterial = capMat;

                var tmp = capTf.Find("Icon")?.GetComponent<TMP_Text>();
                if (tmp != null) tmp.text = labelText;
            }

            var trigCol = inst.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 0.25f, 0f);
            trigCol.size = new Vector3(1.75f, 0.50f, 1.75f);

            var audio = inst.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;

            var slam = inst.AddComponent<SlamButton>();
            var so = new SerializedObject(slam);
            so.FindProperty("buttonVisual").objectReferenceValue = capTf;
            so.FindProperty("pressDepth").floatValue = 0.06f;
            so.FindProperty("pressSpeed").floatValue = 12f;
            so.FindProperty("oneTimeUse").boolValue = false;
            so.FindProperty("autoReset").boolValue = true;
            so.FindProperty("resetDelay").floatValue = 1.15f;
            so.FindProperty("resetSpeed").floatValue = 6f;
            so.FindProperty("allowStepActivation").boolValue = false;
            so.FindProperty("audioSource").objectReferenceValue = audio;
            if (pressClip != null) so.FindProperty("pressSound").objectReferenceValue = pressClip;
            if (resetClip != null) so.FindProperty("resetSound").objectReferenceValue = resetClip;
            so.FindProperty("buttonRenderer").objectReferenceValue = capTf != null ? capTf.GetComponent<Renderer>() : null;
            if (capMat != null) so.FindProperty("normalMaterial").objectReferenceValue = capMat;
            so.FindProperty("useZ0PlateColorFeedback").boolValue = true;
            so.FindProperty("idleGlowColor").colorValue = idleColor;
            so.FindProperty("pressedGlowColor").colorValue = new Color(0.25f, 0.96f, 0.45f, 1f);
            so.FindProperty("requireFootNearSurface").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(inst, variantPath);
            UnityEngine.Object.DestroyImmediate(inst);
            return saved;
        }

        private static void ReplaceWithShapeVariant(
            ShapePressureButton oldBtn,
            GameObject varPrefab,
            Color gateIdleColor,
            Dictionary<UnityEngine.Object, UnityEngine.Object> refMap)
        {
            GameObject oldGo = oldBtn.gameObject;
            Transform parent = oldGo.transform.parent;
            int siblingIdx = oldGo.transform.GetSiblingIndex();

            GameObject newGo = (GameObject)PrefabUtility.InstantiatePrefab(varPrefab, parent);
            newGo.name = oldGo.name;
            newGo.tag = oldGo.tag;
            newGo.layer = oldGo.layer;
            newGo.transform.localPosition = oldGo.transform.localPosition;
            newGo.transform.localRotation = oldGo.transform.localRotation;
            newGo.transform.localScale = oldGo.transform.localScale;
            newGo.transform.SetSiblingIndex(siblingIdx);

            // Salin tulisan Icon dari tombol lama bila sudah dikustom
            var oldTmp = oldGo.transform.Find("PlateCap/Icon")?.GetComponent<TMP_Text>();
            var newTmp = newGo.transform.Find("PlateCap/Icon")?.GetComponent<TMP_Text>();
            if (oldTmp != null && newTmp != null && !string.IsNullOrEmpty(oldTmp.text))
            {
                newTmp.text = oldTmp.text;
            }

            // Salin properti serialized & referensi gate dari ShapePressureButton lama
            var newBtn = newGo.GetComponent<ShapePressureButton>();
            EditorUtility.CopySerialized(oldBtn, newBtn);

            var capTf = newGo.transform.Find("PlateCap");
            var newAudio = newGo.GetComponent<AudioSource>();
            var soNew = new SerializedObject(newBtn);
            soNew.FindProperty("buttonCap").objectReferenceValue = capTf;
            soNew.FindProperty("buttonRenderer").objectReferenceValue = capTf != null ? capTf.GetComponent<Renderer>() : null;
            soNew.FindProperty("audioSource").objectReferenceValue = newAudio;
            soNew.FindProperty("idleShapeColor").colorValue = gateIdleColor;
            soNew.FindProperty("showWorldUI").boolValue = false;
            soNew.FindProperty("shapeLabelText").objectReferenceValue = null;
            soNew.FindProperty("slamParticles").objectReferenceValue = null;
            soNew.ApplyModifiedPropertiesWithoutUndo();
            newBtn.RefreshFloorTileLabel();

            refMap[oldGo] = newGo;
            refMap[oldGo.transform] = newGo.transform;
            refMap[oldBtn] = newBtn;
            var oldCol = oldGo.GetComponent<BoxCollider>();
            var newCol = newGo.GetComponent<BoxCollider>();
            if (oldCol != null && newCol != null) refMap[oldCol] = newCol;
            var oldAudio = oldGo.GetComponent<AudioSource>();
            if (oldAudio != null && newAudio != null) refMap[oldAudio] = newAudio;

            EditorUtility.SetDirty(newGo);
        }

        private static void ReplaceWithSlamVariant(
            SlamButton oldSlam,
            GameObject varPrefab,
            Dictionary<UnityEngine.Object, UnityEngine.Object> refMap)
        {
            GameObject oldGo = oldSlam.gameObject;
            Transform parent = oldGo.transform.parent;
            int siblingIdx = oldGo.transform.GetSiblingIndex();

            GameObject newGo = (GameObject)PrefabUtility.InstantiatePrefab(varPrefab, parent);
            newGo.name = oldGo.name;
            newGo.tag = oldGo.tag;
            newGo.layer = oldGo.layer;
            newGo.transform.localPosition = oldGo.transform.localPosition;
            newGo.transform.localRotation = oldGo.transform.localRotation;
            newGo.transform.localScale = oldGo.transform.localScale;
            newGo.transform.SetSiblingIndex(siblingIdx);

            var oldTmp = oldGo.transform.Find("PlateCap/Icon")?.GetComponent<TMP_Text>();
            var newTmp = newGo.transform.Find("PlateCap/Icon")?.GetComponent<TMP_Text>();
            if (oldTmp != null && newTmp != null && !string.IsNullOrEmpty(oldTmp.text))
            {
                newTmp.text = oldTmp.text;
            }

            var newSlam = newGo.GetComponent<SlamButton>();
            EditorUtility.CopySerialized(oldSlam, newSlam);

            var capTf = newGo.transform.Find("PlateCap");
            var capMr = capTf != null ? capTf.GetComponent<MeshRenderer>() : null;
            var newAudio = newGo.GetComponent<AudioSource>();
            var soNew = new SerializedObject(newSlam);
            soNew.FindProperty("buttonVisual").objectReferenceValue = capTf;
            soNew.FindProperty("buttonRenderer").objectReferenceValue = capMr;
            if (capMr != null && capMr.sharedMaterial != null)
            {
                soNew.FindProperty("normalMaterial").objectReferenceValue = capMr.sharedMaterial;
            }
            soNew.FindProperty("audioSource").objectReferenceValue = newAudio;
            soNew.ApplyModifiedPropertiesWithoutUndo();

            refMap[oldGo] = newGo;
            refMap[oldGo.transform] = newGo.transform;
            refMap[oldSlam] = newSlam;
            var oldCol = oldGo.GetComponent<BoxCollider>();
            var newCol = newGo.GetComponent<BoxCollider>();
            if (oldCol != null && newCol != null) refMap[oldCol] = newCol;
            var oldAudio = oldGo.GetComponent<AudioSource>();
            if (oldAudio != null && newAudio != null) refMap[oldAudio] = newAudio;

            EditorUtility.SetDirty(newGo);
        }

        private static int RemapAllSceneObjectReferences(
            UnityEngine.SceneManagement.Scene scene,
            Dictionary<UnityEngine.Object, UnityEngine.Object> refMap)
        {
            if (refMap.Count == 0) return 0;
            int updatedCount = 0;

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var comp in root.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform) continue;
                    var so = new SerializedObject(comp);
                    var it = so.GetIterator();
                    bool modified = false;

                    while (it.NextVisible(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var val = it.objectReferenceValue;
                        if (val != null && refMap.TryGetValue(val, out UnityEngine.Object replacement))
                        {
                            it.objectReferenceValue = replacement;
                            modified = true;
                            updatedCount++;
                        }
                    }

                    if (modified)
                    {
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(comp);
                    }
                }
            }

            return updatedCount;
        }

        private static Color ResolveGateShapeColor(BangunRuangType shape)
        {
            string[] guids = AssetDatabase.FindAssets($"Ruang_{shape}_mat t:Material");
            if (guids != null && guids.Length > 0)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
                if (m != null)
                {
                    return m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                }
            }
            return BangunRuangMetadata.GetTemplateColor(shape);
        }

        private static Material EnsureSolidPlateCapMaterial(string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != lit && lit != null)
            {
                mat.shader = lit;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material[] FilterValidMaterials(Material[] mats)
        {
            var list = new List<Material>();
            foreach (var m in mats)
            {
                if (m != null) list.Add(m);
            }
            return list.ToArray();
        }

        private static Mesh LoadFirstMesh(string fbxPath)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(fbxPath);
            if (m != null) return m;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (sub is Mesh sm) return sm;
            }
            return null;
        }

        private static AudioClip FindAudioClip(string clipName)
        {
            string[] guids = AssetDatabase.FindAssets($"{clipName} t:AudioClip");
            if (guids == null || guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }
    }
}
#endif
