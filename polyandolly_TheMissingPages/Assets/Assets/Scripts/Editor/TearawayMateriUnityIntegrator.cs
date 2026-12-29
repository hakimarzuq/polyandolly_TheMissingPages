using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.GlassBridge;
using Chapter1.StudyMonument;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Integrator otomatis untuk menerapkan seluruh 35 spread buku materi Tearaway (Page 04)
    /// dan 4 sprite chrome interaktif dari FigCraft ke Unity Chapter 1–5, StudyGuideCanvas,
    /// serta Jurnal Pembelajaran (PauseMenuCanvas).
    /// Tidak menghapus atau mengubah material Papan Tulis 3D Chapter 4 & 5.
    /// </summary>
    public static class TearawayMateriUnityIntegrator
    {
        private const string SpreadsRoot = "Assets/Assets/UI/TearawayMateri";
        private const string ChromeRoot = "Assets/Resources/UI/TearawayMateri";
        private const string StudyGuidePrefabPath = "Assets/Assets/Prefabs/StudyMonument/StudyGuideCanvas.prefab";

        private const string Ch1Scene = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string Ch2Scene = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string Ch3Scene = "Assets/Scenes/SC_Chapter3-Revisi.unity";
        private const string Ch4Scene = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string Ch5Scene = "Assets/Scenes/SC_Chapter5-Revisi.unity";

        [MenuItem("Tools/Poly & Olly/Integrate Tearaway Materi UI (Ch1-Ch5)", priority = 25)]
        public static string IntegrateAll()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            var report = new StringBuilder();
            report.AppendLine("=== TEARAWAY MATERI UI INTEGRATION REPORT ===");

            string previousScenePath = SceneManager.GetActiveScene().path;

            // 1. Import all 35 spreads + 4 chrome PNGs as crisp Sprites
            int importedCount = ConfigureAllSpriteImporters();
            report.AppendLine($"[1] Configured Sprite TextureImporters: {importedCount} textures.");

            // 2. Upgrade StudyGuideCanvas.prefab + rebuild PauseMenuCanvas prefabs
            UpgradeStudyGuideCanvasPrefab();
            PauseMenuPrefabBuilder.BuildPrefab();
            report.AppendLine("[2] Upgraded StudyGuideCanvas.prefab & rebuilt PauseMenuCanvas prefabs with Tearaway styling.");

            // 3. Wire all 5 Chapter scenes cleanly
            int totalTriggers = 0;
            int totalSpritesAssigned = 0;
            int missingSprites = 0;

            WireChapter1(report, ref totalTriggers, ref totalSpritesAssigned, ref missingSprites);
            WireChapter2(report, ref totalTriggers, ref totalSpritesAssigned, ref missingSprites);
            WireChapter3(report, ref totalTriggers, ref totalSpritesAssigned, ref missingSprites);
            WireChapter4(report, ref totalTriggers, ref totalSpritesAssigned, ref missingSprites);
            WireChapter5(report, ref totalTriggers, ref totalSpritesAssigned, ref missingSprites);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Restore previously open scene if valid
            if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            report.AppendLine($"=== SUMMARY: {totalTriggers} triggers wired | {totalSpritesAssigned} spread slots filled | {missingSprites} missing sprites ===");
            string finalReport = report.ToString();
            Debug.Log($"<color=green>{finalReport}</color>");

            if (missingSprites > 0)
            {
                Debug.LogError($"[TearawayMateriUnityIntegrator] Found {missingSprites} missing sprites! Check paths above.");
            }

            return finalReport;
        }

        public static int ConfigureAllSpriteImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int count = 0;
            string[] roots = { SpreadsRoot, ChromeRoot };

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string root in roots)
                {
                    if (!Directory.Exists(root)) continue;
                    string[] pngs = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories);
                    foreach (string rawPath in pngs)
                    {
                        string assetPath = rawPath.Replace("\\", "/");
                        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                        if (importer == null) continue;

                        bool dirty = false;
                        if (importer.textureType != TextureImporterType.Sprite)
                        {
                            importer.textureType = TextureImporterType.Sprite;
                            dirty = true;
                        }
                        if (importer.spriteImportMode != SpriteImportMode.Single)
                        {
                            importer.spriteImportMode = SpriteImportMode.Single;
                            dirty = true;
                        }
                        if (importer.maxTextureSize < 2048)
                        {
                            importer.maxTextureSize = 2048;
                            dirty = true;
                        }
                        if (importer.mipmapEnabled)
                        {
                            importer.mipmapEnabled = false;
                            dirty = true;
                        }
                        if (!importer.alphaIsTransparency)
                        {
                            importer.alphaIsTransparency = true;
                            dirty = true;
                        }
                        if (importer.filterMode != FilterMode.Bilinear)
                        {
                            importer.filterMode = FilterMode.Bilinear;
                            dirty = true;
                        }
                        if (importer.wrapMode != TextureWrapMode.Clamp)
                        {
                            importer.wrapMode = TextureWrapMode.Clamp;
                            dirty = true;
                        }
                        if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
                        {
                            importer.textureCompression = TextureImporterCompression.CompressedHQ;
                            dirty = true;
                        }
                        if (!importer.sRGBTexture)
                        {
                            importer.sRGBTexture = true;
                            dirty = true;
                        }

                        if (dirty)
                        {
                            importer.SaveAndReimport();
                        }
                        count++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return count;
        }

        private static void UpgradeStudyGuideCanvasPrefab()
        {
            if (!File.Exists(StudyGuidePrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(StudyGuidePrefabPath);
            try
            {
                var canvas = root.GetComponent<Canvas>();
                if (canvas != null) canvas.sortingOrder = 95;

                var ui = root.GetComponent<GeometryStudyGuideUI>();
                if (ui == null) return;

                var so = new SerializedObject(ui);
                Transform mainPanel = so.FindProperty("mainPanel")?.objectReferenceValue is GameObject mpGo
                    ? mpGo.transform
                    : (root.transform.childCount > 0 ? root.transform.GetChild(0) : root.transform);

                var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Fredoka SDF.asset")
                    ?? AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

                if (so.FindProperty("prevShapeButton").objectReferenceValue == null)
                {
                    var go = new GameObject("PrevPageButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    go.transform.SetParent(mainPanel, false);
                    so.FindProperty("prevShapeButton").objectReferenceValue = go.GetComponent<UnityEngine.UI.Button>();
                }
                if (so.FindProperty("nextShapeButton").objectReferenceValue == null)
                {
                    var go = new GameObject("NextPageButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                    go.transform.SetParent(mainPanel, false);
                    so.FindProperty("nextShapeButton").objectReferenceValue = go.GetComponent<UnityEngine.UI.Button>();
                }
                if (so.FindProperty("paginationText").objectReferenceValue == null)
                {
                    var go = new GameObject("PaginationText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                    go.transform.SetParent(mainPanel, false);
                    var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
                    if (font != null) tmp.font = font;
                    so.FindProperty("paginationText").objectReferenceValue = tmp;
                }
                if (so.FindProperty("footerHintText").objectReferenceValue == null)
                {
                    var go = new GameObject("FooterHintText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
                    go.transform.SetParent(mainPanel, false);
                    var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
                    if (font != null) tmp.font = font;
                    so.FindProperty("footerHintText").objectReferenceValue = tmp;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, StudyGuidePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Sprite LoadSpread(string relativePath, ref int missingSprites)
        {
            string fullPath = $"{SpreadsRoot}/{relativePath}";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (sp == null)
            {
                if (AssetImporter.GetAtPath(fullPath) is TextureImporter ti)
                {
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        ti.mipmapEnabled = false;
                        ti.SaveAndReimport();
                    }
                    sp = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
                }
            }
            if (sp == null)
            {
                Debug.LogError($"[TearawayMateriUnityIntegrator] Missing Sprite at: {fullPath}");
                missingSprites++;
            }
            return sp;
        }

        private static List<T> FindInScene<T>(Scene scene) where T : Component
        {
            var results = new List<T>();
            foreach (var root in scene.GetRootGameObjects())
            {
                results.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return results;
        }

        private static GeometryStudyGuideUI EnsureStudyGuideCanvasInScene(Scene scene, StringBuilder report)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyGuidePrefabPath);
            var existing = FindInScene<GeometryStudyGuideUI>(scene);
            if (existing.Count > 0)
            {
                bool isAlreadyPrefab = prefab != null && PrefabUtility.GetCorrespondingObjectFromSource(existing[0].gameObject) == prefab;
                if (isAlreadyPrefab || prefab == null)
                {
                    var canvas = existing[0].GetComponent<Canvas>();
                    if (canvas != null && canvas.sortingOrder < 90)
                    {
                        canvas.sortingOrder = 95;
                        EditorUtility.SetDirty(canvas);
                    }
                    return existing[0];
                }

                // Ganti StudyGuideCanvas prosedural lama dengan instance StudyGuideCanvas.prefab Tearaway
                for (int i = 0; i < existing.Count; i++)
                {
                    if (existing[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
                    }
                }
            }

            if (prefab == null)
            {
                Debug.LogError($"[TearawayMateriUnityIntegrator] StudyGuideCanvas prefab not found at {StudyGuidePrefabPath}!");
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance != null)
            {
                instance.name = "StudyGuideCanvas";
                var canvas = instance.GetComponent<Canvas>();
                if (canvas != null)
                {
                    canvas.sortingOrder = 95;
                }
                EditorUtility.SetDirty(instance);
                report?.AppendLine($"    + Instantiated StudyGuideCanvas prefab in {scene.name}.");
                return instance.GetComponent<GeometryStudyGuideUI>();
            }
            return null;
        }

        private static void AssignStudyMaterialSerialized(
            Component targetComponent,
            string configPropertyPath,
            string idMateri,
            string judulMateri,
            List<Sprite> sprites,
            bool allowSlide,
            bool saveToJournal,
            int? tutorialPhaseIndex = null)
        {
            var so = new SerializedObject(targetComponent);
            var cfg = so.FindProperty(configPropertyPath);
            if (cfg == null)
            {
                Debug.LogError($"[TearawayMateriUnityIntegrator] Property '{configPropertyPath}' not found on {targetComponent.GetType().Name} ({targetComponent.name}).");
                return;
            }

            if (!string.IsNullOrEmpty(idMateri))
                cfg.FindPropertyRelative("idMateri").stringValue = idMateri;
            if (!string.IsNullOrEmpty(judulMateri))
                cfg.FindPropertyRelative("judulMateri").stringValue = judulMateri;

            cfg.FindPropertyRelative("jumlahHalaman").intValue = sprites.Count;
            cfg.FindPropertyRelative("tombolGeserKiriKanan").boolValue = allowSlide;
            cfg.FindPropertyRelative("masukKeJurnal").boolValue = saveToJournal;

            var listProp = cfg.FindPropertyRelative("gambarHalaman");
            listProp.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }

            if (tutorialPhaseIndex.HasValue)
            {
                var phaseProp = so.FindProperty("studyPhaseIndex");
                if (phaseProp != null) phaseProp.intValue = tutorialPhaseIndex.Value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(targetComponent);
            if (PrefabUtility.IsPartOfPrefabInstance(targetComponent))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(targetComponent);
            }
        }

        private static readonly string[] Ch1AllSpreadNames =
        {
            "Ch1/Ch1_01_Lingkaran.png",
            "Ch1/Ch1_02_Elips.png",
            "Ch1/Ch1_03_Oval.png",
            "Ch1/Ch1_04_Persegi.png",
            "Ch1/Ch1_05_PersegiPanjang.png",
            "Ch1/Ch1_06_Jajargenjang.png",
            "Ch1/Ch1_07_Trapesium.png",
            "Ch1/Ch1_08_LayangLayang.png",
            "Ch1/Ch1_09_BelahKetupat.png",
            "Ch1/Ch1_10_SegitigaSamaSisi.png",
            "Ch1/Ch1_11_SegitigaSikuSiku.png",
            "Ch1/Ch1_12_SegitigaSamaKaki.png",
            "Ch1/Ch1_13_SegitigaLancip.png",
            "Ch1/Ch1_14_SegitigaTumpul.png",
            "Ch1/Ch1_15_SegitigaSembarang.png",
        };

        /// <summary>
        /// Sumber kebenaran tunggal untuk materi Tearaway pada gerbang fase Chapter 1 (Fase 1–3).
        /// </summary>
        public static int ApplyChapter1GateMaterial(PhaseCheckpointGateController gate, ref int missing)
        {
            if (gate == null) return 0;

            if (gate.PhaseIndex == 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch1/Ch1_01_Lingkaran.png", ref missing),
                    LoadSpread("Ch1/Ch1_02_Elips.png", ref missing),
                    LoadSpread("Ch1/Ch1_03_Oval.png", ref missing),
                };
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase1", "MATERI FASE 1: KURVA & LINGKARAN", list, true, true);
                return list.Count;
            }
            if (gate.PhaseIndex == 1)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch1/Ch1_10_SegitigaSamaSisi.png", ref missing),
                    LoadSpread("Ch1/Ch1_11_SegitigaSikuSiku.png", ref missing),
                    LoadSpread("Ch1/Ch1_12_SegitigaSamaKaki.png", ref missing),
                    LoadSpread("Ch1/Ch1_13_SegitigaLancip.png", ref missing),
                    LoadSpread("Ch1/Ch1_14_SegitigaTumpul.png", ref missing),
                    LoadSpread("Ch1/Ch1_15_SegitigaSembarang.png", ref missing),
                };
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase2", "MATERI FASE 2: KELUARGA SEGITIGA", list, true, true);
                return list.Count;
            }
            if (gate.PhaseIndex == 2)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch1/Ch1_04_Persegi.png", ref missing),
                    LoadSpread("Ch1/Ch1_05_PersegiPanjang.png", ref missing),
                    LoadSpread("Ch1/Ch1_06_Jajargenjang.png", ref missing),
                    LoadSpread("Ch1/Ch1_07_Trapesium.png", ref missing),
                    LoadSpread("Ch1/Ch1_08_LayangLayang.png", ref missing),
                    LoadSpread("Ch1/Ch1_09_BelahKetupat.png", ref missing),
                };
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase3", "MATERI FASE 3: KELUARGA SEGI EMPAT", list, true, true);
                return list.Count;
            }
            return 0;
        }

        /// <summary>
        /// Mengisi seluruh 15 spread Chapter 1 ke GeometryStudyMonument bila monumen ada di scene.
        /// </summary>
        public static int ApplyChapter1MonumentMaterial(GeometryStudyMonument monument, ref int missing)
        {
            if (monument == null) return 0;

            var list = new List<Sprite>(Ch1AllSpreadNames.Length);
            for (int i = 0; i < Ch1AllSpreadNames.Length; i++)
            {
                list.Add(LoadSpread(Ch1AllSpreadNames[i], ref missing));
            }
            AssignStudyMaterialSerialized(monument, "materiMonumen", "Materi_Monumen_Geometri", "ENSIKLOPEDIA GEOMETRI MATEMATIKA", list, true, true);
            return list.Count;
        }

        private static void WireChapter1(StringBuilder report, ref int triggers, ref int spritesTotal, ref int missing)
        {
            var scene = EditorSceneManager.OpenScene(Ch1Scene, OpenSceneMode.Single);
            report.AppendLine($"[Ch.1] {scene.name}");
            EnsureStudyGuideCanvasInScene(scene, report);

            var monuments = FindInScene<GeometryStudyMonument>(scene);
            foreach (var monument in monuments)
            {
                int count = ApplyChapter1MonumentMaterial(monument, ref missing);
                triggers++; spritesTotal += count;
                report.AppendLine($"    - {monument.name} (Monumen): {count} spreads assigned.");
            }

            var gates = FindInScene<PhaseCheckpointGateController>(scene);
            foreach (var gate in gates)
            {
                int count = ApplyChapter1GateMaterial(gate, ref missing);
                if (count > 0)
                {
                    triggers++; spritesTotal += count;
                    report.AppendLine($"    - {gate.name} (Fase {gate.PhaseIndex + 1}): {count} spreads assigned.");
                }
                else
                {
                    report.AppendLine($"    - {gate.name} (Fase {gate.PhaseIndex + 1}): left as 0-page mixed review.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Menerapkan sprite spread buku materi Tearaway Chapter 2 (FigCraft) ke PhaseCheckpointGateController.
        /// Mengembalikan jumlah spread yang berhasil dipasang.
        /// </summary>
        public static int ApplyChapter2GateMaterial(PhaseCheckpointGateController gate, ref int missing)
        {
            if (gate == null) return 0;

            string title = gate.MateriFase != null ? (gate.MateriFase.judulMateri ?? "") : "";
            string id = gate.MateriFase != null ? (gate.MateriFase.idMateri ?? "") : "";

            var group1 = new List<Sprite>
            {
                LoadSpread("Ch2/Ch2_01_Kubus.png", ref missing),
                LoadSpread("Ch2/Ch2_02_Balok.png", ref missing),
                LoadSpread("Ch2/Ch2_03_Tabung.png", ref missing),
            };
            var group2 = new List<Sprite>
            {
                LoadSpread("Ch2/Ch2_04_Bola.png", ref missing),
                LoadSpread("Ch2/Ch2_05_Kerucut.png", ref missing),
                LoadSpread("Ch2/Ch2_06_LimasSegiempat.png", ref missing),
            };

            if (title.IndexOf("EVALUASI", StringComparison.OrdinalIgnoreCase) >= 0 || id == "Materi_Fase3" || gate.PhaseIndex == 2)
            {
                var groupAll = new List<Sprite>(group1.Count + group2.Count);
                groupAll.AddRange(group1);
                groupAll.AddRange(group2);
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase3", "EVALUASI MATERI BANGUN RUANG", groupAll, true, true);
                return groupAll.Count;
            }
            if (title.IndexOf("BOLA", StringComparison.OrdinalIgnoreCase) >= 0 || id == "Materi_Fase2" || gate.PhaseIndex == 1)
            {
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase2", "MATERI BANGUN RUANG: BOLA, KERUCUT, LIMAS", group2, true, true);
                return group2.Count;
            }
            if (title.IndexOf("KUBUS", StringComparison.OrdinalIgnoreCase) >= 0 || id == "Materi_Fase1" || gate.PhaseIndex == 0)
            {
                AssignStudyMaterialSerialized(gate, "materiFase", "Materi_Fase1", "MATERI BANGUN RUANG: KUBUS, BALOK, TABUNG", group1, true, true);
                return group1.Count;
            }

            return 0;
        }

        private static void WireChapter2(StringBuilder report, ref int triggers, ref int spritesTotal, ref int missing)
        {
            var scene = EditorSceneManager.OpenScene(Ch2Scene, OpenSceneMode.Single);
            report.AppendLine($"[Ch.2] {scene.name}");
            EnsureStudyGuideCanvasInScene(scene, report);

            var gates = FindInScene<PhaseCheckpointGateController>(scene);
            foreach (var gate in gates)
            {
                int assigned = ApplyChapter2GateMaterial(gate, ref missing);
                if (assigned > 0)
                {
                    triggers++; spritesTotal += assigned;
                    report.AppendLine($"    - {gate.name} ({gate.MateriFase?.judulMateri ?? $"Phase {gate.PhaseIndex}"}): {assigned} spreads assigned.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void WireChapter3(StringBuilder report, ref int triggers, ref int spritesTotal, ref int missing)
        {
            var scene = EditorSceneManager.OpenScene(Ch3Scene, OpenSceneMode.Single);
            report.AppendLine($"[Ch.3] {scene.name}");
            EnsureStudyGuideCanvasInScene(scene, report);

            var npcs = FindInScene<TutorialNpc>(scene);
            foreach (var npc in npcs)
            {
                string id = npc.StudyMaterial != null ? (npc.StudyMaterial.idMateri ?? "") : "";
                string title = npc.NpcTitle ?? "";

                if (id == "Ch3_Materi_Fase1" || title.IndexOf("Bengkel", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var list = new List<Sprite> { LoadSpread("Ch3/Ch3_01_Fase1_JaringBalok.png", ref missing) };
                    AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch3_Materi_Fase1", "MATERI FASE 1: BAHAN TANGGA", list, true, true, 0);
                    triggers++; spritesTotal += list.Count;
                    report.AppendLine($"    - {npc.name} ({title}): {list.Count} spread assigned.");
                }
                else if (id == "Ch3_Materi_Fase2" || title.IndexOf("Jembatan", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var list = new List<Sprite> { LoadSpread("Ch3/Ch3_02_Fase2_JembatanTabungBalok.png", ref missing) };
                    AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch3_Materi_Fase2", "MATERI FASE 2: BAHAN JEMBATAN", list, true, true, 1);
                    triggers++; spritesTotal += list.Count;
                    report.AppendLine($"    - {npc.name} ({title}): {list.Count} spread assigned.");
                }
                else if (id == "Ch3_Materi_Fase3" || title.IndexOf("Istana", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var list = new List<Sprite> { LoadSpread("Ch3/Ch3_03_Fase3_BlueprintIstanaKerajaan.png", ref missing) };
                    AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch3_Materi_Fase3", "MATERI FASE 3: BAHAN ISTANA KERAJAAN", list, true, true, 2);
                    triggers++; spritesTotal += list.Count;
                    report.AppendLine($"    - {npc.name} ({title}): {list.Count} spread assigned.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static int ApplyChapter4NpcMaterial(TutorialNpc npc, ref int missing)
        {
            if (npc == null) return 0;

            string title = npc.NpcTitle ?? "";
            if (title.IndexOf("Budi", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Fase 1", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch4/Ch4_01_Persegi.png", ref missing),
                    LoadSpread("Ch4/Ch4_02_PersegiPanjang.png", ref missing),
                    LoadSpread("Ch4/Ch4_03_Lingkaran.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch4_Materi_Fase1", "MATERI FASE 1: PERSEGI, PERSEGI PANJANG & LINGKARAN", list, true, true, 0);
                return list.Count;
            }
            if (title.IndexOf("Sari", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Fase 2", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch4/Ch4_10_Volume_PrismaSegitiga.png", ref missing),
                    LoadSpread("Ch4/Ch4_11_LuasPermukaan_PrismaSegitiga.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch4_Materi_Fase2", "MATERI FASE 2: VOLUME & LUAS PERMUKAAN PRISMA SEGITIGA", list, true, true, 1);
                return list.Count;
            }
            if (title.IndexOf("Eko", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("Bima", StringComparison.OrdinalIgnoreCase) >= 0 ||
                title.IndexOf("Fase 3", StringComparison.OrdinalIgnoreCase) >= 0 ||
                npc.gameObject.name.IndexOf("Petani_3", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch4/Ch4_07_Catapult_Kubus.png", ref missing),
                    LoadSpread("Ch4/Ch4_08_Catapult_Balok.png", ref missing),
                    LoadSpread("Ch4/Ch4_09_Catapult_Bola.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch4_Materi_Fase3", "MATERI FASE 3: KATAPEL KUBUS, BALOK & BOLA", list, true, true, 2);
                return list.Count;
            }
            if (title.IndexOf("Surya", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Fase 4", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch5/Ch5_05_LuasPermukaan_Tabung.png", ref missing),
                    LoadSpread("Ch5/Ch5_06_Volume_Tabung.png", ref missing),
                    LoadSpread("Ch5/Ch5_07_Luas_PersegiPanjang.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch4_Materi_Fase4", "MATERI FASE 4: TABUNG & PERSEGI PANJANG", list, true, true, 3);
                return list.Count;
            }

            return 0;
        }

        private static void WireChapter4(StringBuilder report, ref int triggers, ref int spritesTotal, ref int missing)
        {
            var scene = EditorSceneManager.OpenScene(Ch4Scene, OpenSceneMode.Single);
            report.AppendLine($"[Ch.4] {scene.name}");
            EnsureStudyGuideCanvasInScene(scene, report);

            var npcs = FindInScene<TutorialNpc>(scene);
            foreach (var npc in npcs)
            {
                int assigned = ApplyChapter4NpcMaterial(npc, ref missing);
                if (assigned > 0)
                {
                    triggers++; spritesTotal += assigned;
                    report.AppendLine($"    - {npc.name} ({npc.NpcTitle}): {assigned} spreads assigned.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// Menerapkan sprite spread buku materi Tearaway Chapter 5 ke TutorialNpc berdasarkan nama/judul fasenya.
        /// Mengembalikan jumlah spread yang berhasil dipasang.
        /// </summary>
        public static int ApplyChapter5NpcMaterial(TutorialNpc npc, ref int missing)
        {
            if (npc == null) return 0;

            string title = npc.NpcTitle ?? "";
            if (title.IndexOf("Bagus", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Bagas", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch5/Ch5_01_LuasPermukaan_Kubus.png", ref missing),
                    LoadSpread("Ch5/Ch5_02_Volume_Kubus.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch5_Materi_Fase1", "MATERI FASE 1: LUAS PERMUKAAN & VOLUME KUBUS", list, true, true, 0);
                return list.Count;
            }
            if (title.IndexOf("Dedi", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch5/Ch5_03_Volume_PrismaSegitiga.png", ref missing),
                    LoadSpread("Ch5/Ch5_04_LuasPermukaan_PrismaSegitiga.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch5_Materi_Fase2", "MATERI FASE 2: VOLUME & LUAS PERMUKAAN PRISMA", list, true, true, 1);
                return list.Count;
            }
            if (title.IndexOf("Surya", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var list = new List<Sprite>
                {
                    LoadSpread("Ch5/Ch5_05_LuasPermukaan_Tabung.png", ref missing),
                    LoadSpread("Ch5/Ch5_06_Volume_Tabung.png", ref missing),
                    LoadSpread("Ch5/Ch5_07_Luas_PersegiPanjang.png", ref missing),
                };
                AssignStudyMaterialSerialized(npc, "studyMaterial", "Ch5_Materi_Fase3", "MATERI FASE 3: TABUNG & PERSEGI PANJANG", list, true, true, 2);
                return list.Count;
            }

            return 0;
        }

        private static void WireChapter5(StringBuilder report, ref int triggers, ref int spritesTotal, ref int missing)
        {
            var scene = EditorSceneManager.OpenScene(Ch5Scene, OpenSceneMode.Single);
            report.AppendLine($"[Ch.5] {scene.name}");
            EnsureStudyGuideCanvasInScene(scene, report);

            var npcs = FindInScene<TutorialNpc>(scene);
            foreach (var npc in npcs)
            {
                int assigned = ApplyChapter5NpcMaterial(npc, ref missing);
                if (assigned > 0)
                {
                    triggers++; spritesTotal += assigned;
                    report.AppendLine($"    - {npc.name} ({npc.NpcTitle}): {assigned} spreads assigned.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
