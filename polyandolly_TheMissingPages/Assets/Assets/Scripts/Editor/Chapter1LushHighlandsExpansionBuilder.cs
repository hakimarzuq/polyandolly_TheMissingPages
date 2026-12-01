using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter1.RiverCrossing;
using Chapter1.SwampLeaves;
using PolyAndOlly.Player;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder Lengkap Ekspansi Chapter 1: "Lush Origami Highlands" pada SC_Chapter1-Revisi.unity.
    /// - Membuat 5 Prefab Rintangan Modular (SwingingPendulum, WeightSeesaw, BouncyPad, RotatingLog, WindZone).
    /// - Memisahkan 4 Arena Puzzle Glass Bridge ke pulau-pulau elevasi berbeda (Stage_Puzzle_01..04)
    ///   dengan sekat tengah agar Poly & Olly wajib berkomunikasi, 100% tanpa mengubah logika puzzle.
    /// - Membangun 5 Zona Adventure Co-op dalam satu jalur bersama yang seru, dinamis, dan ramah Game Feel.
    /// INI REVISI DARI DOSEN, JANGAN DIUBAH! (Konstanta dimensi tile, rel, & pool bangun datar mengacu Chapter1RevisiBuilder).
    /// </summary>
    public static class Chapter1LushHighlandsExpansionBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string ObstaclesPrefabDir = "Assets/Assets/Prefabs/Obstacles";
        private const string ObstaclesMatDir = "Assets/Materials/Chapter1/Expansion";

        [MenuItem("Tools/Poly & Olly/Build Chapter 1 Lush Origami Highlands Expansion", priority = 18)]
        public static void BuildExpansionFromMenu()
        {
            BuildChapter1Expansion(true);
        }

        public static void BuildChapter1Expansion(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            EnsureDirectories();
            EnsureProjectTags(new[] { "Telekinesable", "SlamButton" });

            // 1. Bersihkan sisa Zona Adventure atau Stage wrapper lama agar build selalu idempoten
            CleanupPreviousExpansionHierarchy();

            // 1b. Terapkan dimensi tile baru (1.70x2.90m), rel ±5.0m, HintText besar, ShapeTileVisual 1.20m, & palet non-ungu/pink
            // INI REVISI DARI DOSEN, JANGAN DIUBAH!
            Chapter1RevisiBuilder.UpdateTileDimensionsInScene();

            // 2. Bangun / Update 5 Prefab Modular Rintangan
            var prefabs = CreateAll5ObstaclePrefabs();

            // 3. Terapkan Atmosfer Lush Origami Highlands (Langit Biru Cerah & Cahaya Hangat)
            SetupLushOrigamiAtmosphere();

            // 4. Kelompokkan & Pindahkan 4 Arena Puzzle + EndGoal ke Koordinat & Elevasi Terpisah
            var puzzleNodes = RestructureAndRelocatePuzzleStages();

            // 5. Bangun 5 Zona Adventure S-Curve dengan Split-Lane Co-op Jobs
            SimpleCheckpoint cpAdv1Intro = BuildZoneAdventure1_AwakeningWoods();
            SimpleCheckpoint cpAdv2Landing = BuildZoneAdventure2_PendulumAndSeesaw(puzzleNodes.Landing1, prefabs);
            SimpleCheckpoint cpAdv3Landing = BuildZoneAdventure3_SteppeCliffs(puzzleNodes.Landing2, prefabs);
            SimpleCheckpoint cpAdv4Landing = BuildZoneAdventure4_WindCanyon(puzzleNodes.Landing3, prefabs);
            SimpleCheckpoint cpAdv5Landing = BuildZoneAdventure5_OrigamiClimax(puzzleNodes.Landing4, prefabs);

            // 6. Tambahkan Dekorasi Bioma (Awan Mengambang, Pilar Tebing Latar)
            BuildHighlandsBackdropScenery();

            // 7. Atur Ulang SafetyKillZone Bertingkat (8m di bawah tiap zona), Posisi Awal Karakter, NPC & GlassBridgeManager
            SetupKillZonesAndSpawns(cpAdv1Intro, cpAdv5Landing, puzzleNodes);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green>[Chapter1LushHighlandsExpansionBuilder]</color> SELESAI! Ekspansi Chapter 1 (Lush Origami Highlands S-Curve) berhasil dibangun!");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Chapter 1 Lush Origami Highlands Selesai!",
                    "Ekspansi SC_Chapter1-Revisi S-Curve (Z=0..+560) selesai dibangun:\n\n" +
                    "• 4 Arena Puzzle Terpisah (X:+35/-45/+50/-50 | Y=0..40) menghadap Z+ dengan sekat tengah\n" +
                    "• 5 Zona Adventure S-Curve berbelok Kiri/Kanan dengan Split-Lane Co-op Jobs (Biped 2 Style)\n" +
                    "• 5 Prefab Rintangan Modular tersimpan di Assets/Assets/Prefabs/Obstacles/\n" +
                    "• WaterHazard 8m di bawah masing-masing elevasi zona siap diuji!",
                    "Siap Uji!"
                );
            }
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(ObstaclesPrefabDir))
                AssetDatabase.CreateFolder("Assets/Assets/Prefabs", "Obstacles");

            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Chapter1"))
                AssetDatabase.CreateFolder("Assets/Materials", "Chapter1");
            if (!AssetDatabase.IsValidFolder(ObstaclesMatDir))
                AssetDatabase.CreateFolder("Assets/Materials/Chapter1", "Expansion");
        }

        private static void EnsureProjectTags(string[] requiredTags)
        {
            var tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAsset == null || tagManagerAsset.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(tagManagerAsset[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            bool changed = false;

            foreach (string tag in requiredTags)
            {
                bool found = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                    tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
                    changed = true;
                }
            }

            if (changed) tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CleanupPreviousExpansionHierarchy()
        {
            // Jika sebelumnya pernah dibungkus ke Stage_Puzzle_01..04 & Stage_EndGoal, keluarkan dulu elemen aslinya ke root
            string[] stageNames = { "Stage_Puzzle_01", "Stage_Puzzle_02", "Stage_Puzzle_03", "Stage_Puzzle_04", "Stage_EndGoal" };
            var bridgesRoot = GameObject.Find("SquidGame_GlassBridges");
            if (bridgesRoot == null)
            {
                bridgesRoot = new GameObject("SquidGame_GlassBridges");
                bridgesRoot.transform.position = Vector3.zero;
            }

            foreach (var sName in stageNames)
            {
                var st = GameObject.Find(sName);
                if (st == null) continue;

                var children = new List<Transform>();
                for (int i = 0; i < st.transform.childCount; i++) children.Add(st.transform.GetChild(i));

                foreach (var ch in children)
                {
                    if (ch.name.StartsWith("Platform_0") || ch.name.StartsWith("Platform_1_Phase") ||
                        ch.name.StartsWith("Platform_2_Phase") || ch.name.StartsWith("Platform_3_Phase") ||
                        ch.name == "Platform_4_Finish")
                    {
                        ch.SetParent(null, true);
                        ch.position = new Vector3(0f, 0f, GetOriginalPlatformZ(ch.name));

                        // Bersihkan anak dekorasi tambahan hasil build sebelumnya & rapikan NeonRailing gerbang bawaan
                        var toDestroy = new List<GameObject>();
                        for (int ci = 0; ci < ch.childCount; ci++)
                        {
                            Transform sub = ch.GetChild(ci);
                            if (sub.name == "TerracottaIslandSkirt" || sub.name == "CenterDividerRail_Platform" || sub.name == "PuzzleStageBanner")
                            {
                                toDestroy.Add(sub.gameObject);
                            }
                        }
                        foreach (var d in toDestroy) UnityEngine.Object.DestroyImmediate(d);

                        foreach (Transform t in ch.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name == "NeonRailing" && t.parent != null &&
                                (t.parent.lossyScale.x > 5f || t.parent.lossyScale.y > 2f))
                            {
                                Vector3 ls = t.localScale;
                                Vector3 lp = t.localPosition;
                                Vector3 ps = t.parent.lossyScale;
                                if (Mathf.Abs(lp.x) > 1f || Mathf.Abs(lp.y) > 1f || ls.x > 1.5f || ls.y > 1.5f)
                                {
                                    t.localScale = new Vector3(
                                        ps.x > 0.01f ? ls.x / ps.x : ls.x,
                                        ps.y > 0.01f ? ls.y / ps.y : ls.y,
                                        ps.z > 0.01f ? ls.z / ps.z : ls.z);
                                    t.localPosition = new Vector3(
                                        ps.x > 0.01f ? lp.x / ps.x : lp.x,
                                        ps.y > 0.01f ? lp.y / ps.y : lp.y,
                                        ps.z > 0.01f ? lp.z / ps.z : lp.z);
                                }
                            }
                        }
                    }
                    else if (ch.name.StartsWith("BridgeSegment_Phase"))
                    {
                        var segChildren = new List<Transform>();
                        for (int ci = 0; ci < ch.childCount; ci++) segChildren.Add(ch.GetChild(ci));

                        foreach (var bChild in segChildren)
                        {
                            if (bChild.name == "CenterDividerRail_Bridge" || bChild.name == "NeonRailing")
                            {
                                UnityEngine.Object.DestroyImmediate(bChild.gameObject);
                                continue;
                            }

                            bChild.SetParent(bridgesRoot.transform, false);
                            ResetStepGroupToCanonical(bChild);
                        }
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }
                UnityEngine.Object.DestroyImmediate(st);
            }

            // Pastikan seluruh sisa NeonRailing/Step_* di SquidGame_GlassBridges bersih & berada di koordinat kanonik Y=0
            if (bridgesRoot != null)
            {
                var bgChildren = new List<Transform>();
                for (int i = 0; i < bridgesRoot.transform.childCount; i++) bgChildren.Add(bridgesRoot.transform.GetChild(i));
                foreach (var c in bgChildren)
                {
                    if (c.name == "NeonRailing" || c.name == "CenterDividerRail_Bridge")
                    {
                        UnityEngine.Object.DestroyImmediate(c.gameObject);
                    }
                    else if (c.name.StartsWith("Step_"))
                    {
                        ResetStepGroupToCanonical(c);
                    }
                }
            }

            string[] tempRoots =
            {
                "Zone_Adventure_01_AwakeningWoods",
                "Zone_Adventure_02_PendulumGorge",
                "Zone_Adventure_03_SteppeCliffs",
                "Zone_Adventure_04_WindCanyon",
                "Zone_Adventure_05_OrigamiClimax",
                "Highlands_Backdrop_Scenery",
                "Adventure_KillZones"
            };

            foreach (var r in tempRoots)
            {
                var go = GameObject.Find(r);
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void ResetStepGroupToCanonical(Transform stepGroup)
        {
            if (stepGroup == null || !stepGroup.name.StartsWith("Step_")) return;
            // Format nama: Step_{stepIndex:D2}_Bridge_{bridgeId}
            string[] parts = stepGroup.name.Split('_');
            if (parts.Length < 4) return;
            if (!int.TryParse(parts[1], out int stepIndex)) return;
            if (!int.TryParse(parts[3], out int bridgeId)) return;

            stepGroup.position = Vector3.zero;
            stepGroup.rotation = Quaternion.identity;
            stepGroup.localScale = Vector3.one;

            // Hitung posisi baris kanonik mengikuti Chapter1RevisiBuilder.StepSpacingZ (2.15m gap = 4.65m spacing)
            int phase = stepIndex / 8;
            int localStep = stepIndex % 8;
            float phaseSpan = 10.0f + (1.70f * 2f) + (8 * Chapter1RevisiBuilder.TileLengthZ) + (7 * (Chapter1RevisiBuilder.StepSpacingZ - Chapter1RevisiBuilder.TileLengthZ));
            float stepZ = (phase * phaseSpan) + 5.0f + 1.70f + (Chapter1RevisiBuilder.TileLengthZ * 0.5f) + (localStep * Chapter1RevisiBuilder.StepSpacingZ);
            float centerX = (bridgeId == 0) ? Chapter1RevisiBuilder.BridgeAX : Chapter1RevisiBuilder.BridgeBX;

            for (int i = 0; i < stepGroup.childCount; i++)
            {
                Transform tile = stepGroup.GetChild(i);
                int lane = 1;
                if (tile.name.EndsWith("Lane0")) lane = 0;
                else if (tile.name.EndsWith("Lane1")) lane = 1;
                else if (tile.name.EndsWith("Lane2")) lane = 2;

                float laneX = centerX + ((lane - 1) * Chapter1RevisiBuilder.LaneOffset);
                tile.position = new Vector3(laneX, 0f, stepZ);
                tile.rotation = Quaternion.identity;
                tile.localScale = Vector3.one;
            }
        }

        private static float GetOriginalPlatformZ(string platName)
        {
            if (platName.Contains("Platform_0")) return 0f;
            if (platName.Contains("Platform_1")) return 38.8f;
            if (platName.Contains("Platform_2")) return 77.6f;
            if (platName.Contains("Platform_3")) return 116.4f;
            if (platName.Contains("Platform_4")) return 155.2f;
            return 0f;
        }

        // =========================================================================
        // 1. ATMOSFER & MATERIAL LUSH ORIGAMI HIGHLANDS
        // =========================================================================

        private static void SetupLushOrigamiAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.80f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.78f, 0.65f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.25f, 0.16f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.66f, 0.87f, 0.98f);
            RenderSettings.fogDensity = 0.0012f;

            var dirLight = GameObject.Find("Directional Light")?.GetComponent<Light>();
            if (dirLight != null)
            {
                dirLight.color = new Color(1.0f, 0.97f, 0.90f);
                dirLight.intensity = 1.3f;
                dirLight.shadows = LightShadows.Soft;
                dirLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cam == null) continue;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.46f, 0.79f, 0.99f);
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 650f);
            }
        }

        private static Material GetOrCreateMat(string assetName, Color color, float smoothness = 0.22f, bool transparent = false, bool unlit = false)
        {
            string path = $"{ObstaclesMatDir}/{assetName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader sh = unlit
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"))
                : (Shader.Find("PolyAndOlly/Cardboard_Triplanar") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh && sh != null)
            {
                mat.shader = sh;
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Tiling"))
            {
                mat.SetFloat("_Tiling", 1.3f);
                mat.SetFloat("_Space", 0f);
            }

            if (!unlit)
            {
                Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Cardboard/T_Cardboard_Albedo.png");
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Cardboard/T_Cardboard_Normal.png");
                if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (normal != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }

            if (transparent && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.renderQueue = 3000;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static class Palette
        {
            public static Material GrassTop => GetOrCreateMat("Mat_Origami_GrassTop", new Color(0.30f, 0.72f, 0.31f));       // #4CAF50
            public static Material CliffOrange => GetOrCreateMat("Mat_Origami_CliffOrange", new Color(0.88f, 0.49f, 0.14f)); // #E67E22
            public static Material CliffBrown => GetOrCreateMat("Mat_Origami_CliffBrown", new Color(0.58f, 0.30f, 0.14f));
            public static Material DirtTrail => GetOrCreateMat("Mat_Origami_DirtTrail", new Color(0.95f, 0.73f, 0.34f));
            public static Material TimberWood => GetOrCreateMat("Mat_Origami_TimberWood", new Color(0.65f, 0.42f, 0.22f));
            public static Material DarkWood => GetOrCreateMat("Mat_Origami_DarkWood", new Color(0.40f, 0.24f, 0.13f));
            public static Material FoliageGreen => GetOrCreateMat("Mat_Origami_FoliageGreen", new Color(0.18f, 0.78f, 0.44f));
            public static Material FoliageAutumn => GetOrCreateMat("Mat_Origami_FoliageAutumn", new Color(0.96f, 0.62f, 0.12f));
            public static Material RiverCyan => GetOrCreateMat("Mat_Origami_RiverCyan", new Color(0.15f, 0.78f, 0.94f, 0.85f), 0.75f, true);
            public static Material GoldGlow => GetOrCreateMat("Mat_Origami_GoldGlow", new Color(1.0f, 0.84f, 0.15f), 0.3f, false, true);
            public static Material CyanGlow => GetOrCreateMat("Mat_Origami_CyanGlow", new Color(0.08f, 0.94f, 1.0f), 0.3f, false, true);
            public static Material DangerRed => GetOrCreateMat("Mat_Origami_DangerRed", new Color(0.92f, 0.24f, 0.24f));
            public static Material CloudWhite => GetOrCreateMat("Mat_Origami_CloudWhite", new Color(0.97f, 0.99f, 1.0f), 0.1f);
            public static Material StoneGate => GetOrCreateMat("Mat_Origami_StoneGate", new Color(0.45f, 0.48f, 0.54f));
            public static Material SteelTrim => GetOrCreateMat("Mat_Origami_SteelTrim", new Color(0.24f, 0.28f, 0.36f), 0.55f);
        }

        // =========================================================================
        // 2. PEMBUATAN 5 PREFAB RINTANGAN MODULAR
        // =========================================================================

        private struct ObstaclePrefabPack
        {
            public GameObject Pendulum;
            public GameObject WeightSeesaw;
            public GameObject BouncyPad;
            public GameObject RotatingLog;
            public GameObject WindZone;
        }

        private static ObstaclePrefabPack CreateAll5ObstaclePrefabs()
        {
            return new ObstaclePrefabPack
            {
                Pendulum = BuildPendulumPrefab(),
                WeightSeesaw = BuildWeightSeesawPrefab(),
                BouncyPad = BuildBouncyPadPrefab(),
                RotatingLog = BuildRotatingLogPrefab(),
                WindZone = BuildWindZonePrefab()
            };
        }

        private static GameObject BuildPendulumPrefab()
        {
            string path = $"{ObstaclesPrefabDir}/Obstacle_SwingingPendulum.prefab";
            GameObject root = new GameObject("Obstacle_SwingingPendulum");

            // Frame gantungan atas
            CreatePrimitivePart(root.transform, "FramePost_Left", PrimitiveType.Cube, new Vector3(-3.3f, 3.0f, 0f), new Vector3(0.45f, 6.0f, 0.45f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "FramePost_Right", PrimitiveType.Cube, new Vector3(3.3f, 3.0f, 0f), new Vector3(0.45f, 6.0f, 0.45f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "FrameTopBeam", PrimitiveType.Cube, new Vector3(0f, 6.0f, 0f), new Vector3(7.2f, 0.5f, 0.55f), Palette.TimberWood);

            // Pivot arm
            GameObject pivot = new GameObject("PivotArm");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 5.8f, 0f);

            CreatePrimitivePart(pivot.transform, "RopeShaft", PrimitiveType.Cylinder, new Vector3(0f, -2.35f, 0f), new Vector3(0.16f, 2.35f, 0.16f), Palette.SteelTrim, removeCollider: true);

            GameObject bob = CreatePrimitivePart(pivot.transform, "PendulumHammer", PrimitiveType.Cylinder, new Vector3(0f, -4.6f, 0f), new Vector3(1.55f, 0.75f, 1.55f), Palette.DangerRed);
            bob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bob.AddComponent<PendulumBobRelay>();

            // Accent ring on hammer
            CreatePrimitivePart(bob.transform, "HammerBand", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.06f, 0.35f, 1.06f), Palette.GoldGlow, removeCollider: true);

            var comp = root.AddComponent<SwingingPendulumObstacle>();
            comp.PivotArm = pivot.transform;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildWeightSeesawPrefab()
        {
            string path = $"{ObstaclesPrefabDir}/Obstacle_WeightSeesaw.prefab";
            GameObject root = new GameObject("Obstacle_WeightSeesaw");

            // Fulcrum poros segitiga/silinder di tengah
            GameObject fulcrum = CreatePrimitivePart(root.transform, "FulcrumCylinder", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 2.2f, 0.9f), Palette.StoneGate);
            fulcrum.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Papan jungkat-jungkit memanjang sumbu Z (Z=-2.9 Slam Zone TINGGI, Z=+2.9 Launch Seat BAWAH)
            GameObject plank = new GameObject("SeesawPlank");
            plank.transform.SetParent(root.transform, false);
            plank.transform.localPosition = new Vector3(0f, 0.90f, 0f);
            plank.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            CreatePrimitivePart(plank.transform, "PlankMesh", PrimitiveType.Cube, Vector3.zero, new Vector3(3.4f, 0.28f, 7.6f), Palette.TimberWood);

            // Launch Seat di sisi depan (+Z, posisi rendah dekat lantai)
            Transform launchZone = new GameObject("LaunchZone_Olly").transform;
            launchZone.SetParent(plank.transform, false);
            launchZone.localPosition = new Vector3(0f, 0.22f, 2.9f);
            CreatePrimitivePart(launchZone, "LaunchPadVisual", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.2f, 0.1f, 2.2f), Palette.CyanGlow, removeCollider: true);

            // Slam Pad di sisi belakang (-Z, posisi tinggi di udara siap di-Slam)
            Transform slamZone = new GameObject("SlamZone_Poly").transform;
            slamZone.SetParent(plank.transform, false);
            slamZone.localPosition = new Vector3(0f, 0.22f, -2.9f);
            CreatePrimitivePart(slamZone, "SlamPadVisual", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.2f, 0.1f, 2.2f), Palette.GoldGlow, removeCollider: true);

            // Floating sign
            TextMeshPro statusTMP = CreateWorldLabel(root.transform, "SeesawStatusText", new Vector3(0f, 3.6f, 0f),
                "1) Olly di Bawah (Depan)  2) Poly <b>Raksasa (1.5x)</b> + <b>SLAM</b> Ujung Tinggi!", 3.4f, Color.white);

            // Default Landing Target child (bisa disesuaikan di instance scene)
            Transform landingTarget = new GameObject("LandingTarget").transform;
            landingTarget.SetParent(root.transform, false);
            landingTarget.localPosition = new Vector3(0f, 6.4f, 9.5f);

            root.AddComponent<AudioSource>();
            var seesaw = root.AddComponent<WeightSeesawObstacle>();
            seesaw.Configure(plank.transform, launchZone, slamZone, landingTarget, statusTMP);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildBouncyPadPrefab()
        {
            string path = $"{ObstaclesPrefabDir}/Obstacle_BouncyPad.prefab";
            GameObject root = new GameObject("Obstacle_BouncyPad");

            // Hapus CapsuleCollider bawaan silinder agar kubahnya tidak menutupi trigger pinggir trampolin
            CreatePrimitivePart(root.transform, "PadBaseFrame", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(2.8f, 0.24f, 2.8f), Palette.SteelTrim, removeCollider: true);
            GameObject cap = CreatePrimitivePart(root.transform, "BounceCap", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(2.35f, 0.22f, 2.35f), Palette.FoliageAutumn, removeCollider: true);
            CreatePrimitivePart(cap.transform, "BounceGlowRing", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.75f, 0.1f, 0.75f), Palette.GoldGlow, removeCollider: true);

            // Collider pijakan padat yang rata mengikuti tinggi fisik trampolin
            BoxCollider solid = root.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.23f, 0f);
            solid.size = new Vector3(2.8f, 0.46f, 2.8f);

            // Trigger lebar tepat di atas seluruh mesh trampolin (mencakup dari pinggir ke pinggir)
            BoxCollider trig = root.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.65f, 0f);
            trig.size = new Vector3(3.0f, 0.85f, 3.0f);

            root.AddComponent<AudioSource>();
            var bouncy = root.AddComponent<BouncyPadObstacle>();
            bouncy.SetVisual(cap.transform);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildRotatingLogPrefab()
        {
            string path = $"{ObstaclesPrefabDir}/Obstacle_RotatingLog.prefab";
            GameObject root = new GameObject("Obstacle_RotatingLog");

            // Box collider lebar di atas agar nyaman dipijak sambil bergeser
            BoxCollider floorProxy = root.AddComponent<BoxCollider>();
            floorProxy.center = new Vector3(0f, 0.0f, 0f);
            floorProxy.size = new Vector3(2.15f, 1.85f, 9.8f);

            GameObject cyl = CreatePrimitivePart(root.transform, "LogCylinder", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.3f, 5.0f, 2.3f), Palette.TimberWood, removeCollider: true);
            cyl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Garis warna kontras supaya pemain melihat jelas arah rotasi batang pohon!
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * 0.51f;
                GameObject stripe = CreatePrimitivePart(cyl.transform, $"BarkStripe_{i}", PrimitiveType.Cube, dir, new Vector3(0.12f, 1.98f, 0.06f), Palette.DarkWood, removeCollider: true);
                stripe.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
            }

            var rotLog = root.AddComponent<RotatingLogObstacle>();
            rotLog.SetVisual(cyl.transform);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildWindZonePrefab()
        {
            string path = $"{ObstaclesPrefabDir}/Obstacle_WindZone.prefab";
            GameObject root = new GameObject("Obstacle_WindZone");

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.8f, 0f);
            box.size = new Vector3(5.5f, 3.6f, 9.5f);

            // Indikator lantai transparan arah hembusan angin
            GameObject stripe = CreatePrimitivePart(root.transform, "WindFloorIndicator", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(4.8f, 0.04f, 9.0f), Palette.RiverCyan, removeCollider: true);

            // Particle System pita angin & helai daun origami (zero default square quads)
            GameObject psGO = new GameObject("WindParticles");
            psGO.transform.SetParent(root.transform, false);
            ParticleSystem ps = psGO.AddComponent<ParticleSystem>();

            TextMeshPro statusTMP = CreateWorldLabel(root.transform, "WindStatusText", new Vector3(0f, 3.4f, 0f),
                "<color=#00E5FF>ANGIN KENCANG TERUS-MENERUS!\nPoly Besar (1.5x) Jadi Perisai bagi Olly!</color>", 3.2f, Color.white);

            var windZone = root.AddComponent<PeriodicWindZoneObstacle>();
            windZone.ConfigureVisuals(ps, stripe.GetComponent<Renderer>(), statusTMP);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        // =========================================================================
        // 3. RESTRUKTURISASI 4 ARENA PUZZLE TERPISAH (S-CURVE, 100% UTUH LOGIKA ASLI)
        // =========================================================================

        private struct PuzzleRestructureResult
        {
            public Transform Landing1;
            public Transform Landing2;
            public Transform Landing3;
            public Transform Landing4;
            public Transform FinishIsland;
            public SimpleCheckpoint CheckpointFinish;
            public SimpleCheckpoint CheckpointPhase0;
        }

        private static PuzzleRestructureResult RestructureAndRelocatePuzzleStages()
        {
            var res = new PuzzleRestructureResult();
            var bridgesRoot = GameObject.Find("SquidGame_GlassBridges");

            GameObject plat0 = GameObject.Find("Platform_0_Start");
            GameObject plat1 = GameObject.Find("Platform_1_Phase1End");
            GameObject plat2 = GameObject.Find("Platform_2_Phase2End");
            GameObject plat3 = GameObject.Find("Platform_3_Phase3End");
            GameObject plat4 = GameObject.Find("Platform_4_Finish");

            // Kumpulkan elemen SquidGame_GlassBridges ke 4 grup fase (hanya Step_00..31)
            List<Transform> seg0 = CollectBridgeSegment(bridgesRoot, 0, 7);
            List<Transform> seg1 = CollectBridgeSegment(bridgesRoot, 8, 15);
            List<Transform> seg2 = CollectBridgeSegment(bridgesRoot, 16, 23);
            List<Transform> seg3 = CollectBridgeSegment(bridgesRoot, 24, 31);

            // URUTAN 2: Stage_Puzzle_01 [Biru] (X: +35, Z: +70 -> +110, Y: 0) -> Keluar Kiri ke Zona 2
            res.Landing1 = WrapAndShiftPuzzleStage(
                "Stage_Puzzle_01", 0, plat0, seg0,
                new Vector3(35f, 0f, 70f),
                Palette.CliffOrange, new Color(0.04f, 0.48f, 0.56f),
                openLeftExit: true, openRightExit: false,
                out SimpleCheckpoint cp0);
            res.CheckpointPhase0 = cp0;
            if (cp0 != null)
            {
                var soCp0 = new SerializedObject(cp0);
                soCp0.FindProperty("isInitialCheckpoint").boolValue = false;
                soCp0.ApplyModifiedPropertiesWithoutUndo();
            }

            // URUTAN 4: Stage_Puzzle_02 [Pink] (X: -45, Z: +190 -> +230, Y: +10) -> Keluar Kanan ke Zona 3
            res.Landing2 = WrapAndShiftPuzzleStage(
                "Stage_Puzzle_02", 1, plat1, seg1,
                new Vector3(-45f, 10f, 190f - 38.8f),
                Palette.CliffOrange, new Color(0.85f, 0.08f, 0.45f),
                openLeftExit: false, openRightExit: true,
                out _);

            // URUTAN 6: Stage_Puzzle_03 [Oranye] (X: +50, Z: +320 -> +360, Y: +25) -> Keluar Kiri ke Zona 4
            res.Landing3 = WrapAndShiftPuzzleStage(
                "Stage_Puzzle_03", 2, plat2, seg2,
                new Vector3(50f, 25f, 320f - 77.6f),
                Palette.CliffOrange, new Color(0.96f, 0.58f, 0.05f),
                openLeftExit: true, openRightExit: false,
                out _);

            // URUTAN 8: Stage_Puzzle_04 [Hijau] (X: -50, Z: +440 -> +480, Y: +40) -> Keluar Depan ke Zona 5
            res.Landing4 = WrapAndShiftPuzzleStage(
                "Stage_Puzzle_04", 3, plat3, seg3,
                new Vector3(-50f, 40f, 440f - 116.4f),
                Palette.CliffOrange, new Color(0.03f, 0.72f, 0.46f),
                openLeftExit: false, openRightExit: false,
                out _);

            // URUTAN 9B: Stage_EndGoal [Podium Ungu] (X: 0, Z: +540 -> +560, Y: +45)
            GameObject endGoal = new GameObject("Stage_EndGoal");
            if (plat4 != null)
            {
                plat4.transform.SetParent(endGoal.transform, true);
                plat4.transform.position = new Vector3(0f, 45f, 550f);
                CreateTerracottaIslandSkirt(plat4.transform, new Vector3(20f, 8f, 12f), Palette.CliffBrown);
                res.FinishIsland = plat4.transform;
                res.CheckpointFinish = plat4.GetComponentInChildren<SimpleCheckpoint>(true);
            }

            if (bridgesRoot != null && bridgesRoot.transform.childCount == 0)
            {
                UnityEngine.Object.DestroyImmediate(bridgesRoot);
            }

            return res;
        }

        private static List<Transform> CollectBridgeSegment(GameObject bridgesRoot, int stepStart, int stepEnd)
        {
            var list = new List<Transform>();
            if (bridgesRoot == null) return list;

            for (int i = 0; i < bridgesRoot.transform.childCount; i++)
            {
                Transform ch = bridgesRoot.transform.GetChild(i);
                for (int s = stepStart; s <= stepEnd; s++)
                {
                    if (ch.name.StartsWith($"Step_{s:D2}_"))
                    {
                        list.Add(ch);
                        break;
                    }
                }
            }
            return list;
        }

        private static Transform WrapAndShiftPuzzleStage(
            string stageName,
            int phaseIndex,
            GameObject startPlatform,
            List<Transform> bridgeChildren,
            Vector3 shiftOffset,
            Material skirtMat,
            Color landingAccentColor,
            bool openLeftExit,
            bool openRightExit,
            out SimpleCheckpoint outCp)
        {
            outCp = null;
            GameObject stageRoot = new GameObject(stageName);
            stageRoot.transform.position = Vector3.zero;

            if (startPlatform != null)
            {
                startPlatform.transform.SetParent(stageRoot.transform, true);
                startPlatform.transform.position += shiftOffset;
                CreateTerracottaIslandSkirt(startPlatform.transform, new Vector3(20f, 7f, 10f), skirtMat);
                outCp = startPlatform.GetComponentInChildren<SimpleCheckpoint>(true);

                // Sekat pemisah tengah TINGGI (5.0m) penuh pada StartPlatform agar Poly (kiri) dan Olly (kanan) benar-benar terpisah
                GameObject startDivider = CreatePrimitivePart(startPlatform.transform, "CenterDividerRail_Platform", PrimitiveType.Cube,
                    new Vector3(0f, 2.5f, 0f), new Vector3(0.55f, 5.0f, 10.0f), Palette.SteelTrim);
                CreatePrimitivePart(startDivider.transform, "DividerGlow", PrimitiveType.Cube,
                    new Vector3(0f, 0.51f, 0f), new Vector3(1.05f, 0.03f, 1.0f), Palette.CyanGlow, removeCollider: true);

                CreateWorldLabel(startPlatform.transform, "PuzzleStageBanner", new Vector3(0f, 5.7f, 4.4f),
                    $"<b>ARENA PUZZLE FASE {phaseIndex + 1} (TERPISAH)</b>\n<size=65%>Poly (Kiri) & Olly (Kanan): Diskusikan Jawaban Geometri!</size>", 3.2f, Color.white);
            }

            // Segmen jembatan kaca
            GameObject segRoot = new GameObject($"BridgeSegment_Phase{phaseIndex + 1}");
            segRoot.transform.SetParent(stageRoot.transform, false);
            foreach (var c in bridgeChildren)
            {
                if (c != null)
                {
                    c.SetParent(segRoot.transform, true);
                    c.position += shiftOffset;
                }
            }

            // INI REVISI DARI DOSEN, JANGAN DIUBAH! (Rel neon mengikuti BridgeAX/BX ±4.00m -> -9.00/-1.00/+1.00/+9.00 untuk tile 2.50x2.50m)
            // Pagar pembatas tengah tinggi + neon guide rails kanan-kiri kedua jembatan tepat mengikuti shiftOffset.x
            float bridgeCenterZ = (phaseIndex * 38.8f) + 19.4f + shiftOffset.z;
            float bridgeX = shiftOffset.x;
            float bridgeY = shiftOffset.y;
            GameObject bridgeDivider = CreatePrimitivePart(segRoot.transform, "CenterDividerRail_Bridge", PrimitiveType.Cube,
                new Vector3(bridgeX, bridgeY + 1.75f, bridgeCenterZ), new Vector3(0.45f, 3.5f, 28.8f), Palette.SteelTrim);
            var dividerRend = bridgeDivider.GetComponent<Renderer>();
            if (dividerRend != null) dividerRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CreatePrimitivePart(segRoot.transform, "NeonRailing", PrimitiveType.Cube,
                new Vector3(bridgeX + Chapter1RevisiBuilder.BridgeAX - 4.00f, bridgeY + 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, 28.8f), Palette.DangerRed, removeCollider: true);
            CreatePrimitivePart(segRoot.transform, "NeonRailing", PrimitiveType.Cube,
                new Vector3(bridgeX + Chapter1RevisiBuilder.BridgeAX + 4.00f, bridgeY + 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, 28.8f), Palette.CyanGlow, removeCollider: true);
            CreatePrimitivePart(segRoot.transform, "NeonRailing", PrimitiveType.Cube,
                new Vector3(bridgeX + Chapter1RevisiBuilder.BridgeBX - 4.00f, bridgeY + 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, 28.8f), Palette.CyanGlow, removeCollider: true);
            CreatePrimitivePart(segRoot.transform, "NeonRailing", PrimitiveType.Cube,
                new Vector3(bridgeX + Chapter1RevisiBuilder.BridgeBX + 4.00f, bridgeY + 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, 28.8f), Palette.DangerRed, removeCollider: true);

            // Platform Pendaratan di Ujung Jembatan dengan bukaan sisi kiri/kanan sesuai arah belokan S-Curve!
            float landingZ = (phaseIndex * 38.8f) + 38.8f + shiftOffset.z;
            GameObject landing = new GameObject($"Platform_{phaseIndex + 1}_Landing");
            landing.transform.SetParent(stageRoot.transform, false);
            landing.transform.position = new Vector3(bridgeX, bridgeY, landingZ);

            Material landingFloorMat = GetOrCreateMat($"Mat_PuzzleLanding_{phaseIndex + 1}", landingAccentColor);
            CreatePrimitivePart(landing.transform, "FloorMesh", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1.0f, 10f), landingFloorMat);
            if (!openLeftExit)
                CreatePrimitivePart(landing.transform, "RailLeft", PrimitiveType.Cube, new Vector3(-9.85f, 0.45f, 0f), new Vector3(0.3f, 0.9f, 10f), Palette.GoldGlow);
            if (!openRightExit)
                CreatePrimitivePart(landing.transform, "RailRight", PrimitiveType.Cube, new Vector3(9.85f, 0.45f, 0f), new Vector3(0.3f, 0.9f, 10f), Palette.GoldGlow);
            CreateTerracottaIslandSkirt(landing.transform, new Vector3(20f, 7f, 10f), skirtMat);

            string dirHint = openLeftExit ? "Belok Kiri!" : (openRightExit ? "Belok Kanan!" : "Lanjut Klimaks!");
            CreateWorldLabel(landing.transform, "ReuniteSign", new Vector3(0f, 2.6f, 2.5f),
                $"<color=#7CFF6B>FASE {phaseIndex + 1} SELESAI!</color>\n<size=65%>{dirHint}</size>", 3.0f, Color.white);

            return landing.transform;
        }

        // =========================================================================
        // 4. ZONA ADVENTURE 1 - 5 (S-CURVE + SPLIT-LANE CO-OP JOBS ALA BIPED 2)
        // =========================================================================

        // URUTAN 1: Zona Adventure 1 — The Awakening Woods (X: -25 belok 90° ke +35, Z: 0 -> +70, Y: 0)
        private static SimpleCheckpoint BuildZoneAdventure1_AwakeningWoods()
        {
            GameObject root = new GameObject("Zone_Adventure_01_AwakeningWoods");

            // --- 1A (X: -25, Z: 0 -> +25, Y: 0): Crane Drop-In & Breakable Props ---
            CreateGrassPlateau(root.transform, "Forest_StartMeadow_1A", new Vector3(-25f, 0f, 12f), new Vector3(16f, 1.0f, 26f), 7f);
            CreatePrimitivePart(root.transform, "DirtTrail_1A", PrimitiveType.Cube, new Vector3(-25f, 0.02f, 12f), new Vector3(5.4f, 0.04f, 24f), Palette.DirtTrail, removeCollider: true);

            // Menara Derek Origami (Crane Drop-In) di sisi kiri spawn
            CreatePrimitivePart(root.transform, "CraneTower_Mast", PrimitiveType.Cube, new Vector3(-31.2f, 4.5f, 2.0f), new Vector3(1.1f, 9.0f, 1.1f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "CraneTower_Boom", PrimitiveType.Cube, new Vector3(-27.2f, 8.8f, 2.0f), new Vector3(9.0f, 0.8f, 0.9f), Palette.TimberWood, removeCollider: true);
            CreatePrimitivePart(root.transform, "CraneDrop_RopeL", PrimitiveType.Cylinder, new Vector3(-27.0f, 5.2f, 2.0f), new Vector3(0.1f, 3.6f, 0.1f), Palette.SteelTrim, removeCollider: true);
            CreatePrimitivePart(root.transform, "CraneDrop_RopeR", PrimitiveType.Cylinder, new Vector3(-23.0f, 5.2f, 2.0f), new Vector3(0.1f, 3.6f, 0.1f), Palette.SteelTrim, removeCollider: true);

            SimpleCheckpoint introCp = CreateCheckpointBox(root.transform, "Checkpoint_Adv1_Start",
                new Vector3(-25f, 0f, 4.5f), new Vector3(14f, 3f, 6f),
                new Vector3(-27.0f, 0.3f, 4.5f), new Vector3(-23.0f, 0.3f, 4.5f),
                cpIndex: 0, isInitial: true, isAdventureZone: true, requireBoth: false);

            CreateWorldLabel(root.transform, "IntroBanner", new Vector3(-25f, 3.3f, 8.0f),
                "<b>ZONA 1: THE AWAKENING WOODS</b>\n<size=65%>Pecahkan kendi/kotak dengan <b>GROUND SLAM</b>!</size>", 3.2f, Color.white);

            SpawnOrigamiTree(root.transform, new Vector3(-31.2f, 0f, 9f), 1.15f, true);
            SpawnOrigamiTree(root.transform, new Vector3(-18.6f, 0f, 10f), 1.25f, false);
            SpawnOrigamiTree(root.transform, new Vector3(-31.0f, 0f, 18f), 1.05f, true);
            SpawnOrigamiTree(root.transform, new Vector3(-18.8f, 0f, 21f), 1.15f, false);

            Vector3[] propPositions =
            {
                new Vector3(-26.8f, 0f, 10.5f), new Vector3(-23.2f, 0f, 11.5f), new Vector3(-25.0f, 0f, 14.0f),
                new Vector3(-22.8f, 0f, 16.5f), new Vector3(-27.2f, 0f, 18.0f), new Vector3(-24.8f, 0f, 20.5f)
            };
            for (int i = 0; i < propPositions.Length; i++)
            {
                CreateBreakablePotOrCrate(root.transform, propPositions[i], i % 2 == 0);
            }

            // --- 1B (X: -25, Z: +25 -> +50, Y: 0): Split-Lane Zig-Zag Fence ---
            CreateGrassPlateau(root.transform, "Forest_ZigZagFence_1B", new Vector3(-25f, 0f, 38.0f), new Vector3(18f, 1.0f, 26f), 7f);

            // Sekat Tengah TINGGI (6m) memisahkan penuh Koridor Kiri Poly (X:-34..-25) & Koridor Kanan Olly (X:-25..-16)
            CreatePrimitivePart(root.transform, "SplitRail_1B", PrimitiveType.Cube, new Vector3(-25.0f, 3.0f, 38.0f), new Vector3(0.6f, 6.0f, 24.0f), Palette.DarkWood);

            // Pagar Zig-Zag 1 & 2 menempel penuh ke bibir samping luar platform (-34 / -16) & tembok tengah (-25)
            CreatePrimitivePart(root.transform, "ZigZagFence_P1", PrimitiveType.Cube, new Vector3(-30.9f, 1.1f, 30.0f), new Vector3(6.2f, 2.2f, 0.6f), Palette.TimberWood);
            CreatePrimitivePart(root.transform, "ZigZagFence_P2", PrimitiveType.Cube, new Vector3(-28.1f, 1.1f, 36.0f), new Vector3(6.2f, 2.2f, 0.6f), Palette.TimberWood);
            CreatePrimitivePart(root.transform, "ZigZagFence_O1", PrimitiveType.Cube, new Vector3(-19.1f, 1.1f, 30.0f), new Vector3(6.2f, 2.2f, 0.6f), Palette.TimberWood);
            CreatePrimitivePart(root.transform, "ZigZagFence_O2", PrimitiveType.Cube, new Vector3(-21.9f, 1.1f, 36.0f), new Vector3(6.2f, 2.2f, 0.6f), Palette.TimberWood);

            // Pagar ke-3 di Z = 43: Penuh ke samping (lebar 9.0m per sisi, tinggi puncak 6.0m), kolong bawah 0.78m (0.333x) untuk Poly!
            CreatePrimitivePart(root.transform, "LowFence3_PolyCrawl", PrimitiveType.Cube, new Vector3(-29.5f, 3.38f, 43.0f), new Vector3(9.0f, 5.2f, 0.65f), Palette.DarkWood);
            GameObject ollyFenceGate = CreatePrimitivePart(root.transform, "OllyFence3_LockedGate", PrimitiveType.Cube, new Vector3(-20.5f, 3.0f, 43.0f), new Vector3(9.0f, 6.0f, 0.65f), Palette.DangerRed);
            var ollyFenceAnim = ollyFenceGate.AddComponent<AnimatedBridgeOrLadder>();
            ollyFenceAnim.Configure(ollyFenceGate.transform, new Vector3(-20.5f, -3.2f, 43.0f), Vector3.zero, delayCollider: false);

            SlamButton fenceUnlockBtn = CreateSlamButton(root.transform, "SlamButton_1B_OpenOllyGate", new Vector3(-29.5f, 0f, 47.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(fenceUnlockBtn.OnButtonPressed, new UnityAction(ollyFenceAnim.Activate));

            CreateWorldLabel(root.transform, "FenceSplitGuide", new Vector3(-25f, 6.9f, 41.5f),
                "<b>PAGAR ZIG-ZAG TERPISAH</b>\n<size=65%>Poly (Kiri): Mengecil (0.333x) di kolong & tekan tombol buka gerbang Olly (Kanan)!</size>", 2.8f, Color.white);

            // --- 1C (X: -25 -> +35, Z: +50 -> +70, Y: 0): Belok 90 deg Kanan (X+) + Jembatan Sungai + Gerbang Batu Kuno ---
            CreateGrassPlateau(root.transform, "TurnEast_Corner_1C", new Vector3(-25f, 0f, 56.0f), new Vector3(14f, 1.0f, 12f), 7f);

            // Sungai mengalir Utara-Selatan yang diseberangi jembatan ke Timur (X: -18 -> +6)
            CreatePrimitivePart(root.transform, "OrigamiRiver_1C_Water", PrimitiveType.Cube, new Vector3(-6f, -1.2f, 54.0f), new Vector3(24f, 0.8f, 28f), Palette.RiverCyan, removeCollider: true);
            CreatePrimitivePart(root.transform, "OrigamiRiver_1C_Bed", PrimitiveType.Cube, new Vector3(-6f, -2.1f, 54.0f), new Vector3(24f, 0.8f, 28f), Palette.CliffBrown);

            // Jembatan Gantung Kayu membentang ke Kanan (X+) di Z = 54
            CreateRampBridge(root.transform, "RiverSuspensionBridge_East", new Vector3(-18.5f, 0.05f, 54.0f), new Vector3(5.5f, 0.05f, 54.0f), 5.6f, Palette.TimberWood);
            // Pagar tali jembatan gantung sisi utara & selatan
            CreatePrimitivePart(root.transform, "SuspBridge_RailN", PrimitiveType.Cube, new Vector3(-6.5f, 0.7f, 56.7f), new Vector3(24f, 0.55f, 0.2f), Palette.DarkWood, removeCollider: true);
            CreatePrimitivePart(root.transform, "SuspBridge_RailS", PrimitiveType.Cube, new Vector3(-6.5f, 0.7f, 51.3f), new Vector3(24f, 0.55f, 0.2f), Palette.DarkWood, removeCollider: true);

            // Halaman Gerbang Batu Kuno di Timur (X: +5.0 .. +13.0)
            CreateGrassPlateau(root.transform, "AncientGate_WestEntry", new Vector3(9.0f, 0f, 54.0f), new Vector3(8f, 1.0f, 14f), 7f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv1_Gate",
                new Vector3(9.0f, 0f, 52.5f), new Vector3(6f, 3f, 8f),
                new Vector3(8.5f, 0.3f, 50.8f), new Vector3(8.5f, 0.3f, 53.2f),
                cpIndex: 0, isInitial: false, isAdventureZone: true, requireBoth: false);

            // Pemisahan Jalur 1C yang Rapi (tanpa bidang Y=0 yang bertumpuk!):
            // 1) Jalur Bawah Poly (X: 13.0 .. 28.5, Z: 47.5 .. 55.5, Y: 0)
            CreateGrassPlateau(root.transform, "AncientGate_LowerPath_Poly", new Vector3(20.75f, 0f, 51.5f), new Vector3(15.5f, 1.0f, 8.0f), 7f);

            // 2) Tangga naik & Balkon Tinggi Olly digeser ke Barat (X: 11.5 .. 17.5, Z: 56.0 .. 61.0, Y: +2.5) agar jurang depan Olly = 11.0 meter!
            CreateGrassPlateau(root.transform, "AncientGate_SteppingLedge_1", new Vector3(10.0f, 0.85f, 57.5f), new Vector3(3.4f, 0.5f, 3.4f), 4f);
            CreateGrassPlateau(root.transform, "AncientGate_SteppingLedge_2", new Vector3(11.6f, 1.70f, 58.5f), new Vector3(3.0f, 0.5f, 3.6f), 4f);
            CreateGrassPlateau(root.transform, "AncientGate_OllyBalcony", new Vector3(14.5f, 2.5f, 58.5f), new Vector3(6.0f, 1.0f, 5.0f), 7f);

            // Beban Pintu (Telekinesis_CounterweightStone) di pedestal balkon: Olly cukup melepas/menarik beban keluar pedestal (tanpa perlu diarahkan ke atas!)
            CreatePrimitivePart(root.transform, "CounterweightPedestal", PrimitiveType.Cylinder, new Vector3(15.2f, 2.85f, 57.3f), new Vector3(1.6f, 0.7f, 1.6f), Palette.StoneGate);
            GameObject cwStone = CreateTelekinesableCube(root.transform, "Telekinesis_CounterweightStone", new Vector3(15.2f, 3.85f, 57.3f), new Vector3(1.25f, 1.25f, 1.25f), Palette.CyanGlow);
            var cwAnchor = cwStone.AddComponent<TelekinesisAnchorItem>();
            cwAnchor.Configure(null, 0f, returnHome: false, lockKinematic: true, proximitySnap: false);

            // Gerbang Batu Kuno pada Jalur Bawah Poly (X = +15.5, Z = 51.5)
            CreatePrimitivePart(root.transform, "GatePillar_South", PrimitiveType.Cube, new Vector3(15.5f, 2.25f, 47.9f), new Vector3(1.2f, 4.5f, 1.0f), Palette.StoneGate);
            CreatePrimitivePart(root.transform, "GatePillar_North", PrimitiveType.Cube, new Vector3(15.5f, 2.25f, 55.1f), new Vector3(1.2f, 4.5f, 1.0f), Palette.StoneGate);
            CreatePrimitivePart(root.transform, "GateLintel_1C", PrimitiveType.Cube, new Vector3(15.5f, 4.75f, 51.5f), new Vector3(1.4f, 0.8f, 8.4f), Palette.StoneGate);
            GameObject stoneDoor = CreatePrimitivePart(root.transform, "AncientStoneDoor", PrimitiveType.Cube, new Vector3(15.5f, 2.0f, 51.5f), new Vector3(0.8f, 4.0f, 6.4f), Palette.CliffBrown);

            // Dinding Pengapit Samping Koridor Poly (Z = 47.7 dan Z = 55.3, X: 15.5 .. 28.5)
            CreatePrimitivePart(root.transform, "CorridorWall_South_1C", PrimitiveType.Cube, new Vector3(22.0f, 2.25f, 47.7f), new Vector3(13.0f, 4.5f, 0.55f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "CorridorWall_North_1C", PrimitiveType.Cube, new Vector3(22.0f, 3.5f, 55.3f), new Vector3(13.0f, 7.0f, 0.55f), Palette.DarkWood);

            // Pagar samping utara balkon Olly saja (tanpa gerbang merah di timur — jurang 11m di depan sudah menahan Olly tidak bisa melompat!)
            CreatePrimitivePart(root.transform, "BalconyWall_North_1C", PrimitiveType.Cube, new Vector3(14.5f, 4.75f, 60.8f), new Vector3(6.0f, 4.5f, 0.5f), Palette.DarkWood);

            // Tembok Kolong Kecil Poly (0.333x) di X = +24.5: Penuh Z = 47.4 .. 55.6 tanpa celah samping sedikit pun, kolong bawah = 0.78m
            CreatePrimitivePart(root.transform, "LowGateBeam_1C", PrimitiveType.Cube, new Vector3(24.5f, 2.64f, 51.5f), new Vector3(0.75f, 3.72f, 8.2f), Palette.DarkWood);

            var gateCtrl = root.AddComponent<TelekinesisCounterweightGate>();
            gateCtrl.Configure(stoneDoor.transform, cwAnchor, closedY: 2.0f, openY: 5.8f);

            // Platform penyatuan depan Stage_Puzzle_01 (X: 28.5 .. 45.0, Z: 47.5 .. 65.0, Y: 0) -> menyambung persis di Z = 65.0 tanpa Z-fighting!
            CreateGrassPlateau(root.transform, "Puzzle1_EntryApron", new Vector3(36.75f, 0f, 56.25f), new Vector3(16.5f, 1.0f, 17.5f), 7f);

            // Jembatan keluar untuk Olly membentang 11.0m dari Balkon (+17.5, +2.5, 58.5) ke Puzzle1_EntryApron (+28.5, 0.0, 58.5)
            // Sebelum tombol di-Slam, jembatan menggantung rapi ke bawah (-85 deg) dengan collider mati; saat di-Slam, naik mulus ke -12.80 deg!
            GameObject ollyBridge1C = new GameObject("OllyExitBridge_1C_Pivot");
            ollyBridge1C.transform.SetParent(root.transform, false);
            ollyBridge1C.transform.position = new Vector3(17.5f, 2.5f, 58.5f);
            ollyBridge1C.transform.localRotation = Quaternion.Euler(0f, 0f, -85f);
            CreatePrimitivePart(ollyBridge1C.transform, "BridgeDeck", PrimitiveType.Cube, new Vector3(5.75f, -0.18f, 0f), new Vector3(11.5f, 0.36f, 3.2f), Palette.TimberWood);
            var ollyBridgeAnim = ollyBridge1C.AddComponent<AnimatedBridgeOrLadder>();
            ollyBridgeAnim.Configure(ollyBridge1C.transform, new Vector3(17.5f, 2.5f, 58.5f), new Vector3(0f, 0f, -12.80f), delayCollider: true);

            // Tombol pengunci gerbang permanen Poly di balik kolong kecil (X = +31.0, Z = 51.5) - Wajib Ground Slam!
            SlamButton gateLockBtn = CreateSlamButton(root.transform, "SlamButton_GateLock", new Vector3(31.0f, 0f, 51.5f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(gateLockBtn.OnButtonPressed, new UnityAction(gateCtrl.LockOpenPermanently));
            UnityEventTools.AddPersistentListener(gateLockBtn.OnButtonPressed, new UnityAction(ollyBridgeAnim.Activate));

            var gateLabel = CreateWorldLabel(root.transform, "AncientGateGuide", new Vector3(14.5f, 6.2f, 54.0f),
                "<b>GERBANG BATU KUNO (TERPISAH)</b>\n<size=65%>1) Olly naik balkon & LEPAS/TARIK beban keluar pedestal!\n2) Poly lewat bawah, mengecil (0.33x) & SLAM tombol angkat jembatan Olly!</size>", 2.7f, Color.white);
            gateLabel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            return introCp;
        }

        // URUTAN 3: Zona Adventure 2 — Pendulum Island & Seesaw Crossing (X: +35 -> -45, Z: +110 -> +190, Y: 0 -> +10)
        private static SimpleCheckpoint BuildZoneAdventure2_PendulumAndSeesaw(Transform startLanding, ObstaclePrefabPack prefabs)
        {
            GameObject root = new GameObject("Zone_Adventure_02_PendulumGorge");

            SimpleCheckpoint cpAdv2 = CreateCheckpointBox(root.transform, "Checkpoint_Adv2_Start",
                startLanding.position, new Vector3(16f, 3f, 6f),
                startLanding.position + new Vector3(-2f, 0.3f, 0f),
                startLanding.position + new Vector3(2f, 0.3f, 0f),
                cpIndex: 1, isInitial: false, isAdventureZone: true, requireBoth: false);

            // --- 3A (X: +35 -> -15, Z: +115 -> +145, Y: 0): Keluar Lurus Kiri -> Sudut 90 deg Utara -> Split Oval Island + 4 Pendulum ---
            CreateRampBridge(root.transform, "OvalEntryBridge_West",
                new Vector3(25.0f, -0.01f, 108.8f), new Vector3(20.0f, -0.01f, 108.8f), 5.6f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "OvalEntry_Corner_3A", new Vector3(16.0f, 0f, 108.8f), new Vector3(8f, 1.0f, 8f), 7f);
            CreateRampBridge(root.transform, "OvalEntryBridge_North",
                new Vector3(16.0f, -0.01f, 112.8f), new Vector3(16.0f, -0.01f, 114.0f), 5.6f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "OvalEast_SplitHub", new Vector3(16.0f, 0f, 127.0f), new Vector3(9f, 1.0f, 26f), 7f);

            // Sekat pemisah di East Hub agar Poly diarahkan ke Busur Utara (Z=138) dan Olly ke Busur Selatan (Z=116)
            CreateWorldLabel(root.transform, "Zona2Banner", new Vector3(15.0f, 3.6f, 127.0f),
                "<b>ZONA 2: SPLIT OVAL ISLAND (TERPISAH JURANG!)</b>\n<size=65%>Poly (Busur Utara) & Olly (Busur Selatan): Saling bukakan jembatan di tengah!</size>", 2.9f, Color.white);

            // BUSUR UTARA (POLY, Z: +138, X: +12 -> -18):
            CreateGrassPlateau(root.transform, "OvalNorth_EastArm_Poly", new Vector3(7.5f, 0f, 138.0f), new Vector3(11f, 1.0f, 5.8f), 6f);
            // Celah jembatan Poly di X: -3 .. +2 yang ditarik & di-snap Olly dari Busur Selatan!
            Transform northPlankDock = new GameObject("OvalNorth_PlankDock").transform;
            northPlankDock.SetParent(root.transform, false);
            northPlankDock.position = new Vector3(-0.5f, -0.35f, 138.0f);
            CreatePrimitivePart(northPlankDock, "DockGlow", PrimitiveType.Cube, Vector3.zero, new Vector3(4.8f, 0.15f, 4.6f), Palette.CyanGlow, removeCollider: true);

            GameObject northPlank = CreateTelekinesableCube(root.transform, "Telekinesis_OvalNorthPlank",
                new Vector3(-0.5f, 0.35f, 132.5f), new Vector3(4.6f, 0.7f, 4.4f), Palette.GoldGlow);
            var northPlankAnchor = northPlank.AddComponent<TelekinesisAnchorItem>();
            northPlankAnchor.Configure(northPlankDock, 2.4f, returnHome: true, lockKinematic: true, proximitySnap: true);

            CreateGrassPlateau(root.transform, "OvalNorth_WestArm_Poly", new Vector3(-11.0f, 0f, 138.0f), new Vector3(16f, 1.0f, 5.8f), 6f);

            // BUSUR SELATAN (OLLY, Z: +116, X: +12 -> -18):
            CreateGrassPlateau(root.transform, "OvalSouth_EastArm_Olly", new Vector3(4.5f, 0f, 116.0f), new Vector3(17f, 1.0f, 5.8f), 6f);

            // Jembatan lipat di Busur Selatan Olly (X: -4 .. -10) yang hanya turun bila Poly Slam tombol di Busur Utara!
            GameObject southBridgePivot = new GameObject("OvalSouth_FoldBridge_Pivot");
            southBridgePivot.transform.SetParent(root.transform, false);
            southBridgePivot.transform.position = new Vector3(-3.8f, 0f, 116.0f);
            southBridgePivot.transform.localRotation = Quaternion.Euler(0f, 0f, -78f);
            CreatePrimitivePart(southBridgePivot.transform, "SouthDeck", PrimitiveType.Cube, new Vector3(-3.4f, -0.2f, 0f), new Vector3(6.8f, 0.4f, 4.6f), Palette.TimberWood);
            var southBridgeAnim = southBridgePivot.AddComponent<AnimatedBridgeOrLadder>();
            southBridgeAnim.Configure(southBridgePivot.transform, new Vector3(-3.8f, 0f, 116.0f), Vector3.zero, delayCollider: true);

            CreateGrassPlateau(root.transform, "OvalSouth_WestArm_Olly", new Vector3(-14.5f, 0f, 116.0f), new Vector3(9f, 1.0f, 5.8f), 6f);

            // Tombol di Busur Utara Poly (X: -6.5, Z: 138) untuk membuka jembatan Busur Selatan Olly & mengunci balok utara
            SlamButton ovalSouthBtn = CreateSlamButton(root.transform, "SlamButton_OvalSouthBridge", new Vector3(-6.5f, 0f, 138.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(ovalSouthBtn.OnButtonPressed, new UnityAction(southBridgeAnim.Activate));
            UnityEventTools.AddPersistentListener(ovalSouthBtn.OnButtonPressed, new UnityAction(northPlankAnchor.SnapIntoTarget));

            // 4 Ayunan Pendulum selang-seling menghadap Barat (Y = -90) pada Busur Utara & Selatan
            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3A_North1", new Vector3(8.5f, 0f, 138.0f), Quaternion.Euler(0f, -90f, 0f), 0f, 2.0f);
            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3A_North2", new Vector3(-12.0f, 0f, 138.0f), Quaternion.Euler(0f, -90f, 0f), 3.14f, 2.25f);
            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3A_South1", new Vector3(6.5f, 0f, 116.0f), Quaternion.Euler(0f, -90f, 0f), 1.57f, 2.05f);
            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3A_South2", new Vector3(-14.0f, 0f, 116.0f), Quaternion.Euler(0f, -90f, 0f), 4.71f, 2.25f);

            // Hub Barat Oval & Jalur Siku 90 deg ke Utara (X = -45) menuju Seesaw
            CreateGrassPlateau(root.transform, "OvalWest_ReunionHub", new Vector3(-23.0f, 0f, 127.0f), new Vector3(9f, 1.0f, 26f), 7f);
            CreateRampBridge(root.transform, "SeesawTurn_BridgeW", new Vector3(-27.5f, -0.01f, 136.0f), new Vector3(-41.0f, -0.01f, 136.0f), 5.6f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "SeesawTurn_Corner_3B", new Vector3(-45.0f, 0f, 136.0f), new Vector3(8f, 1.0f, 8f), 7f);
            CreateRampBridge(root.transform, "SeesawTurn_BridgeN", new Vector3(-45.0f, -0.01f, 139.5f), new Vector3(-45.0f, -0.01f, 140.2f), 5.6f, Palette.TimberWood);

            // --- 3B (X: -45, Z: +140 -> +171, Y: 0 -> +6): Belok Utara + Weight Seesaw + Jurang 9m & Jembatan Naik Poly ---
            CreateGrassPlateau(root.transform, "Seesaw_LowerDeck_3B", new Vector3(-45f, 0f, 146.5f), new Vector3(14f, 1.0f, 13f), 7f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv2_Seesaw",
                new Vector3(-45f, 0f, 144.0f), new Vector3(12f, 3f, 4.0f),
                new Vector3(-47f, 0.3f, 144.0f), new Vector3(-43f, 0.3f, 144.0f),
                cpIndex: 1, isInitial: false, isAdventureZone: true, requireBoth: false);

            // Tebing atas di Z = 162.0 .. 171.0 (terpisah jurang terbuka 9.0 meter dari platform bawah!)
            CreateGrassPlateau(root.transform, "Seesaw_UpperCliff_3B", new Vector3(-45f, 6.0f, 166.5f), new Vector3(14f, 1.0f, 9f), 8f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv2_UpperCliff",
                new Vector3(-45f, 6.0f, 167.5f), new Vector3(12f, 3f, 4f),
                new Vector3(-47f, 6.3f, 167.5f), new Vector3(-43f, 6.3f, 167.5f),
                cpIndex: 1, isInitial: false, isAdventureZone: true, requireBoth: false);

            GameObject seesawGO = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.WeightSeesaw, root.transform);
            seesawGO.transform.position = new Vector3(-47.2f, 0f, 148.5f);
            Transform landingTgt = seesawGO.transform.Find("LandingTarget");
            if (landingTgt != null) landingTgt.position = new Vector3(-47.2f, 6.4f, 165.0f);

            // Jembatan tanjakan Poly melintasi jurang 9.0m (Z = 162.0 -> 153.0, turun 6.0m -> panjang 10.82m, sudut landai 33.69 deg)
            GameObject ladderRamp = new GameObject("CoopLadderRamp_Pivot");
            ladderRamp.transform.SetParent(root.transform, false);
            ladderRamp.transform.position = new Vector3(-40.8f, 6.0f, 162.0f);
            ladderRamp.transform.localRotation = Quaternion.Euler(-75f, 0f, 0f);
            CreatePrimitivePart(ladderRamp.transform, "RampDeck", PrimitiveType.Cube, new Vector3(0f, -0.175f, -5.5f), new Vector3(3.6f, 0.35f, 11.2f), Palette.TimberWood);
            var ladderAnim = ladderRamp.AddComponent<AnimatedBridgeOrLadder>();
            ladderAnim.Configure(ladderRamp.transform, new Vector3(-40.8f, 6.0f, 162.0f), new Vector3(-33.69f, 0f, 0f), delayCollider: true);

            SlamButton ladderBtn = CreateSlamButton(root.transform, "SlamButton_DropKickableLadder", new Vector3(-40.8f, 6.0f, 165.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(ladderBtn.OnButtonPressed, new UnityAction(ladderAnim.Activate));

            // --- 3C (X: -45, Z: +171 -> +185, Y: +6 -> +10): Co-op Moving Raft (Dek Terbelah + Palang 0.333x + 2 Pendulum) ---
            GameObject raft = new GameObject("CoopMovingRaft");
            raft.transform.SetParent(root.transform, false);
            raft.transform.position = new Vector3(-45f, 5.8f, 174.2f);

            CreatePrimitivePart(raft.transform, "RaftDeck", PrimitiveType.Cube, Vector3.zero, new Vector3(7.2f, 0.4f, 5.6f), Palette.TimberWood, removeCollider: true);
            CreatePrimitivePart(raft.transform, "RaftCenterRail", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(0.3f, 1.0f, 5.4f), Palette.SteelTrim);
            CreatePrimitivePart(raft.transform, "RaftRimLeft", PrimitiveType.Cube, new Vector3(-3.5f, 0.3f, 0f), new Vector3(0.25f, 0.35f, 5.6f), Palette.GoldGlow, removeCollider: true);
            CreatePrimitivePart(raft.transform, "RaftRimRight", PrimitiveType.Cube, new Vector3(3.5f, 0.3f, 0f), new Vector3(0.25f, 0.35f, 5.6f), Palette.GoldGlow, removeCollider: true);
            var raftCol = raft.AddComponent<BoxCollider>();
            raftCol.size = new Vector3(7.2f, 0.4f, 5.6f);
            var raftRb = raft.AddComponent<Rigidbody>();
            raftRb.isKinematic = true;

            TextMeshPro raftLbl = CreateWorldLabel(raft.transform, "RaftStatusLabel", new Vector3(0f, 2.5f, 0f), "NAIK BERDUA (0/2)", 2.5f, Color.white);
            var raftCtrl = raft.AddComponent<CoopMovingRaft>();
            raftCtrl.Configure(new Vector3(0f, 4.0f, 7.8f), 3.2f, raftLbl);

            // Palang rendah di sisi kiri lintasan rakit (Poly 0.333x) & 2 ayunan pendulum di sepanjang lintasan rakit
            CreatePrimitivePart(root.transform, "RaftHazardPillar_L", PrimitiveType.Cube, new Vector3(-48.8f, 9.2f, 178.5f), new Vector3(0.4f, 3.0f, 0.4f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "RaftLowFence_Left", PrimitiveType.Cube, new Vector3(-46.8f, 9.85f, 178.5f), new Vector3(3.6f, 2.2f, 0.45f), Palette.DangerRed);
            CreateWorldLabel(root.transform, "RaftDuckLabel", new Vector3(-46.8f, 10.6f, 177.8f), "<color=#00E5FF>POLY 0.333x!</color>", 2.2f, Color.white);

            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3C_Raft1", new Vector3(-45f, 7.2f, 175.8f), Quaternion.identity, 0f, 2.0f);
            SpawnPendulum(prefabs.Pendulum, root.transform, "Pendulum_3C_Raft2", new Vector3(-45f, 8.8f, 181.2f), Quaternion.identity, 2.4f, 2.15f);

            SpawnOrigamiTree(root.transform, new Vector3(-50.2f, 6.0f, 169.5f), 1.15f, true);
            SpawnOrigamiTree(root.transform, new Vector3(-39.5f, 6.0f, 169.5f), 1.1f, false);

            return cpAdv2;
        }

        // URUTAN 5: Zona Adventure 3 — Steppe Cliffs, Rhythm Blocks & Hollow Trunk (X: -45 -> +50, Z: +230 -> +320, Y: +10 -> +25)
        private static SimpleCheckpoint BuildZoneAdventure3_SteppeCliffs(Transform startLanding, ObstaclePrefabPack prefabs)
        {
            GameObject root = new GameObject("Zone_Adventure_03_SteppeCliffs");

            SimpleCheckpoint cpAdv3 = CreateCheckpointBox(root.transform, "Checkpoint_Adv3_Start",
                startLanding.position, new Vector3(16f, 3f, 6f),
                startLanding.position + new Vector3(-2f, 0.3f, 0f),
                startLanding.position + new Vector3(2f, 0.3f, 0f),
                cpIndex: 2, isInitial: false, isAdventureZone: true, requireBoth: false);

            // --- 5A (X: -45 -> -9, Z: +228 -> +267, Y: +10 -> +20): Tanjakan Siku 90 deg (Timur X+ lalu Utara Z+) + 3 BouncyPads ---
            CreateWorldLabel(root.transform, "Zona3Banner", new Vector3(-31f, 13.0f, 228.8f),
                "<b>ZONA 3: STEPPE CLIFFS (SIKU 90° + BOUNCY PADS)</b>\n<size=65%>Ikuti teras siku ke Timur lalu belok Utara dengan 3 Bantalan Pegas!</size>", 3.0f, Color.white);

            // Teras keluar kanan Landing 2 (-31.5, 10, 228.8) -> Timur Cliff 1 (-20, 13.3, 228.8) -> Sudut Cliff 2 (-9, 16.6, 228.8) -> Utara Plateau 3 (-9, 20, 256.5)
            CreateOrangeTerrace(root.transform, "Terrace_LaunchApron_5A", new Vector3(-31.5f, 10.0f, 228.8f), new Vector3(7f, 1.0f, 7f), 5f);
            SpawnBouncyPadDirectional(prefabs.BouncyPad, root.transform, new Vector3(-30.0f, 10.0f, 228.8f), new Vector3(-20.0f, 13.3f, 228.8f), 12.2f, 8.2f);

            CreateOrangeTerrace(root.transform, "Terrace_Cliff_1", new Vector3(-20.0f, 13.3f, 228.8f), new Vector3(10f, 1.0f, 8.5f), 5.5f);
            SpawnBouncyPadDirectional(prefabs.BouncyPad, root.transform, new Vector3(-18.0f, 13.3f, 228.8f), new Vector3(-9.0f, 16.6f, 228.8f), 12.2f, 8.2f);

            CreateOrangeTerrace(root.transform, "Terrace_Cliff_2_Corner", new Vector3(-9.0f, 16.6f, 228.8f), new Vector3(10f, 1.0f, 9f), 6f);
            SpawnBouncyPadDirectional(prefabs.BouncyPad, root.transform, new Vector3(-9.0f, 16.6f, 231.0f), new Vector3(-9.0f, 20.0f, 246.0f), 12.8f, 9.2f);

            CreateOrangeTerrace(root.transform, "Terrace_Cliff_3_Plateau", new Vector3(-9.0f, 20.0f, 256.5f), new Vector3(12f, 1.0f, 27f), 6.5f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv3_Mid",
                new Vector3(-9f, 20.0f, 260.0f), new Vector3(10f, 3f, 8f),
                new Vector3(-10f, 20.3f, 261f), new Vector3(-8f, 20.3f, 259f),
                cpIndex: 2, isInitial: false, isAdventureZone: true, requireBoth: false);

            // --- 5B (X: -9 -> +25, Z: +261 -> +293, Y: +20 -> +25): Ping-Pong Co-op Relay 2 Tahap (Terpisah Ketat!) ---
            // Dinding pemisah cabang masuk Poly (Utara Z=272) vs Olly (Selatan Z=264)
            CreatePrimitivePart(root.transform, "SplitWall_5B", PrimitiveType.Cube, new Vector3(-4.0f, 22.5f, 267.8f), new Vector3(2.5f, 5.0f, 3.6f), Palette.DarkWood);

            // JALUR SELATAN OLLY (Z: 261.5 .. 266.5, Y: 20.5)
            CreateRampBridge(root.transform, "OllyBalconyRamp_5B", new Vector3(-3.0f, 20.0f, 264.0f), new Vector3(0.0f, 20.5f, 264.0f), 4.4f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "OllyControlBalcony_5B", new Vector3(10.25f, 20.5f, 264.0f), new Vector3(20.5f, 1.0f, 5.0f), 7f);
            CreatePrimitivePart(root.transform, "BalconyEdgeRail_5B", PrimitiveType.Cube, new Vector3(10.25f, 21.0f, 266.6f), new Vector3(20.5f, 1.0f, 0.3f), Palette.DarkWood);

            // Gerbang tengah di balkon Olly (X = 6.5) -> baru terbuka setelah Poly menyeberang Blok A dan Slam tombol tengah!
            GameObject ollyMidGate = CreatePrimitivePart(root.transform, "OllyMidBalcony_Gate", PrimitiveType.Cube, new Vector3(6.5f, 22.5f, 264.0f), new Vector3(0.7f, 4.0f, 5.2f), Palette.DangerRed);
            var ollyMidGateAnim = ollyMidGate.AddComponent<AnimatedBridgeOrLadder>();
            ollyMidGateAnim.Configure(ollyMidGate.transform, new Vector3(6.5f, 17.5f, 264.0f), Vector3.zero, delayCollider: false);

            // JALUR UTARA POLY (Z: 270.0 .. 274.0): Kolong Masuk 0.78m khusus Poly 0.333x + Pulau Tengah + Lompatan ke Tebing Atas
            CreateRampBridge(root.transform, "PolyEntryApproach_5B", new Vector3(-6.5f, 20.0f, 272.0f), new Vector3(-4.5f, 21.0f, 272.0f), 4.0f, Palette.GrassTop);
            CreateGrassPlateau(root.transform, "PolyEntryDeck_5B", new Vector3(-2.5f, 21.0f, 272.0f), new Vector3(4.5f, 1.0f, 4.4f), 7f);
            CreatePrimitivePart(root.transform, "PolyCrawlEntry_5B", PrimitiveType.Cube, new Vector3(-2.2f, 23.28f, 272.0f), new Vector3(0.7f, 3.0f, 4.6f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "PolyEntryWall_S_5B", PrimitiveType.Cube, new Vector3(-2.5f, 22.9f, 269.75f), new Vector3(4.5f, 3.8f, 0.4f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "PolyEntryWall_N_5B", PrimitiveType.Cube, new Vector3(-2.5f, 22.9f, 274.25f), new Vector3(4.5f, 3.8f, 0.4f), Palette.DarkWood);

            // TAHAP 1: Balok Telekinesis A (di jarak 4-5.5m dari Olly!) -> Snap ke Dock_A (2.0, 21.6, 272.0)
            CreatePrimitivePart(root.transform, "BlockA_SupportPillar", PrimitiveType.Cube, new Vector3(2.0f, 20.75f, 268.2f), new Vector3(2.4f, 1.0f, 2.4f), Palette.StoneGate);
            Transform blockADock = new GameObject("StepBlockA_DockTarget").transform;
            blockADock.SetParent(root.transform, false);
            blockADock.position = new Vector3(2.0f, 21.6f, 272.0f);
            CreatePrimitivePart(blockADock, "DockOutline", PrimitiveType.Cube, Vector3.zero, new Vector3(3.6f, 0.16f, 3.4f), Palette.CyanGlow, removeCollider: true);

            GameObject teleBlockA = CreateTelekinesableCube(root.transform, "Telekinesis_SteppingBlock_A",
                new Vector3(2.0f, 21.6f, 268.2f), new Vector3(3.4f, 0.7f, 3.2f), Palette.GoldGlow);
            var blockAAnchor = teleBlockA.AddComponent<TelekinesisAnchorItem>();
            blockAAnchor.Configure(blockADock, 2.2f, returnHome: true, lockKinematic: true, proximitySnap: true);

            // TAHAP 2: Pulau Tengah Poly (6.5, 22.3, 272.0) dengan tombol pembuka OllyMidBalcony_Gate!
            CreateGrassPlateau(root.transform, "PolyMidIsland_5B", new Vector3(6.5f, 22.3f, 272.0f), new Vector3(4.2f, 1.0f, 4.4f), 7f);
            SlamButton midGateBtn = CreateSlamButton(root.transform, "SlamButton_5B_OpenOllyMidGate", new Vector3(6.5f, 22.3f, 272.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(midGateBtn.OnButtonPressed, new UnityAction(ollyMidGateAnim.Activate));
            UnityEventTools.AddPersistentListener(midGateBtn.OnButtonPressed, new UnityAction(blockAAnchor.SnapIntoTarget));

            // TAHAP 3: Balok Telekinesis B -> Olly maju melewati gerbang tengah lalu snap Blok B ke Dock_B (11.5, 23.0, 272.0)
            CreatePrimitivePart(root.transform, "BlockB_SupportPillar", PrimitiveType.Cube, new Vector3(11.5f, 21.45f, 268.2f), new Vector3(2.4f, 2.4f, 2.4f), Palette.StoneGate);
            Transform blockBDock = new GameObject("StepBlockB_DockTarget").transform;
            blockBDock.SetParent(root.transform, false);
            blockBDock.position = new Vector3(11.5f, 23.0f, 272.0f);
            CreatePrimitivePart(blockBDock, "DockOutline", PrimitiveType.Cube, Vector3.zero, new Vector3(3.6f, 0.16f, 3.4f), Palette.CyanGlow, removeCollider: true);

            GameObject teleBlockB = CreateTelekinesableCube(root.transform, "Telekinesis_SteppingBlock_B",
                new Vector3(11.5f, 23.0f, 268.2f), new Vector3(3.4f, 0.7f, 3.2f), Palette.GoldGlow);
            var blockBAnchor = teleBlockB.AddComponent<TelekinesisAnchorItem>();
            blockBAnchor.Configure(blockBDock, 2.2f, returnHome: true, lockKinematic: true, proximitySnap: true);

            // TAHAP 4: Tebing Puncak Y=25 (PolyCliffSpur_5B + Steppe_HighCliff_5B) tanpa Z-fighting menuju Area 5C (Z = 293.0)
            CreateGrassPlateau(root.transform, "PolyCliffSpur_5B", new Vector3(15.2f, 25.0f, 272.0f), new Vector3(3.6f, 1.0f, 5.0f), 9f);
            CreateGrassPlateau(root.transform, "Steppe_HighCliff_5B", new Vector3(19.5f, 25.0f, 283.75f), new Vector3(12f, 1.0f, 18.5f), 9f);

            // Jembatan lurus ke Utara (+Z) bagi Olly dari balkon timur (19.0, 20.5, 266.5) naik ke Steppe_HighCliff_5B (19.0, 25.0, 274.5)
            GameObject bridgeStepUp = new GameObject("Bridge_UpForOlly_Pivot");
            bridgeStepUp.transform.SetParent(root.transform, false);
            bridgeStepUp.transform.position = new Vector3(19.0f, 25.0f, 274.5f);
            bridgeStepUp.transform.localRotation = Quaternion.Euler(-75f, 0f, 0f);
            CreatePrimitivePart(bridgeStepUp.transform, "StepUpDeck", PrimitiveType.Cube, new Vector3(0f, -0.2f, -4.6f), new Vector3(4.2f, 0.4f, 9.2f), Palette.TimberWood);
            var upAnim = bridgeStepUp.AddComponent<AnimatedBridgeOrLadder>();
            upAnim.Configure(bridgeStepUp.transform, new Vector3(19.0f, 25.0f, 274.5f), new Vector3(-29.36f, 0f, 0f), delayCollider: true);

            SlamButton stepUpBtn = CreateSlamButton(root.transform, "SlamButton_LowerStepUpBridge", new Vector3(19.0f, 25.0f, 277.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(stepUpBtn.OnButtonPressed, new UnityAction(upAnim.Activate));
            UnityEventTools.AddPersistentListener(stepUpBtn.OnButtonPressed, new UnityAction(blockBAnchor.SnapIntoTarget));

            CreateWorldLabel(root.transform, "RhythmGuide", new Vector3(6.5f, 25.6f, 268.2f),
                "<size=68%><b>CO-OP PING-PONG RELAY:</b>\n1) Olly snap Blok A ➔ Poly (0.33x) lewat & SLAM tombol tengah\n2) Gerbang Olly terbuka ➔ Olly snap Blok B ➔ Poly SLAM jembatan Olly!</size>", 2.6f, Color.white);

            // --- 5C (X: +16 -> +50, Z: +293 -> +315, Y: +25): Hollow Trunk Split Path ke Timur ---
            CreateGrassPlateau(root.transform, "HollowTrunk_Plateau_5C", new Vector3(33.0f, 25.0f, 304.0f), new Vector3(34f, 1.0f, 22f), 9f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv3_HighCliff",
                new Vector3(19.5f, 25.0f, 285.5f), new Vector3(10f, 3f, 6f),
                new Vector3(17.5f, 25.3f, 285.5f), new Vector3(21.5f, 25.3f, 285.5f),
                cpIndex: 2, isInitial: false, isAdventureZone: true, requireBoth: false);

            // Dinding batang pohon tumbang raksasa di tengah lapangan (Z = 303, X: +25..+45) memisahkan Lorong Dalam Poly (Utara) vs Jalur Luar Olly (Selatan)!
            CreatePrimitivePart(root.transform, "HollowLog_CenterDivider", PrimitiveType.Cube, new Vector3(35.0f, 27.0f, 303.0f), new Vector3(19f, 4.0f, 1.2f), Palette.DarkWood);
            // Atap terowongan batang pohon di sisi Utara (X: +28..+37, Z: 303.5..314.7) menutup penuh hingga sekat tengah & dinding utara dengan kolong 0.78m (Poly 0.333x), lalu terbuka ke langit di X = 40 untuk Ground Slam!
            CreatePrimitivePart(root.transform, "HollowLog_RoofShell", PrimitiveType.Cube, new Vector3(32.5f, 27.78f, 309.1f), new Vector3(9.0f, 4.0f, 11.2f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "HollowLog_NorthWall", PrimitiveType.Cube, new Vector3(35.25f, 27.0f, 314.6f), new Vector3(14.5f, 4.0f, 0.8f), Palette.DarkWood);
            CreateWorldLabel(root.transform, "HollowTrunkLabel", new Vector3(31.0f, 30.2f, 309.0f),
                "<color=#00E5FF>TEROWONGAN POHON (0.333x)</color>\n<size=65%>Poly mengecil masuk kolong lalu SLAM tombol buka sekat Olly!</size>", 2.5f, Color.white);

            // Sekat merah yang menghalangi jalur luar Olly (Z = 292.5..302.5, X = 37.5) sampai Poly Slam tombol di ujung terowongan
            GameObject trunkBarrier = CreatePrimitivePart(root.transform, "EnergyCorridor_Barrier", PrimitiveType.Cube, new Vector3(37.5f, 27.0f, 297.5f), new Vector3(0.8f, 4.0f, 10.0f), Palette.DangerRed);
            var barrierAnim = trunkBarrier.AddComponent<AnimatedBridgeOrLadder>();
            barrierAnim.Configure(trunkBarrier.transform, new Vector3(37.5f, 22.0f, 297.5f), Vector3.zero, delayCollider: false);
            SlamButton openBarrierBtn = CreateSlamButton(root.transform, "SlamButton_OpenTrunkBarrier", new Vector3(40.0f, 25.0f, 309.0f), null, allowStep: false);
            UnityEventTools.AddPersistentListener(openBarrierBtn.OnButtonPressed, new UnityAction(barrierAnim.Activate));

            // Olly di Jalur Luar Selatan (Z = 297) membawa Bola Kunci Energi (Walk + Telekinesis Blend) ke soket di (+47, 26.1, 304)
            GameObject energyBall = CreateTelekinesableSphere(root.transform, "Telekinesis_EnergyKeyBall", new Vector3(26.5f, 25.8f, 297.5f), 1.1f, Palette.CyanGlow);
            Transform energySocket = new GameObject("EnergyKeySocket").transform;
            energySocket.SetParent(root.transform, false);
            energySocket.position = new Vector3(47.0f, 26.1f, 304.0f);
            CreatePrimitivePart(energySocket, "SocketPedestal", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.8f, 0.6f, 1.8f), Palette.GoldGlow, removeCollider: true);
            var ballAnchor = energyBall.AddComponent<TelekinesisAnchorItem>();
            ballAnchor.Configure(energySocket, 2.2f, returnHome: false, lockKinematic: true, proximitySnap: true);

            // Apron masuk penuh menuju Stage_Puzzle_03 (X: 50.0 .. 60.0, Z: 305.0 .. 315.0) tanpa menumpuk bidang Y=25
            CreateGrassPlateau(root.transform, "Puzzle3_EntryApron", new Vector3(55.0f, 25.0f, 310.0f), new Vector3(10.0f, 1.0f, 10.0f), 9f);

            // Gerbang masuk Stage_Puzzle_03 (X: +50, Z: +314.5)
            GameObject finalGate3 = CreatePrimitivePart(root.transform, "Phase3_EntranceGate", PrimitiveType.Cube, new Vector3(50.0f, 27.2f, 314.0f), new Vector3(15.5f, 4.4f, 0.8f), Palette.StoneGate);
            var gate3Anim = finalGate3.AddComponent<AnimatedBridgeOrLadder>();
            gate3Anim.Configure(finalGate3.transform, new Vector3(50.0f, 32.0f, 314.0f), Vector3.zero, delayCollider: false);
            UnityEventTools.AddPersistentListener(ballAnchor.OnSnappedEvent, new UnityAction(gate3Anim.Activate));

            CreateWorldLabel(root.transform, "OllyCarryHint", new Vector3(31.0f, 28.0f, 297.5f),
                "<color=#FFE082>OLLY: Bawa Bola Energi (Walk + Telekinesis)\nke Soket di Timur!</color>", 2.5f, Color.white);

            return cpAdv3;
        }

        // URUTAN 7: Zona Adventure 4 — Twin Rolling Logs & Wind Generator Canyon (X: +50 -> -50, Z: +360 -> +440, Y: +25 -> +40)
        private static SimpleCheckpoint BuildZoneAdventure4_WindCanyon(Transform startLanding, ObstaclePrefabPack prefabs)
        {
            GameObject root = new GameObject("Zone_Adventure_04_WindCanyon");

            SimpleCheckpoint cpAdv4 = CreateCheckpointBox(root.transform, "Checkpoint_Adv4_Start",
                startLanding.position, new Vector3(16f, 3f, 6f),
                startLanding.position + new Vector3(-2f, 0.3f, 0f),
                startLanding.position + new Vector3(2f, 0.3f, 0f),
                cpIndex: 3, isInitial: false, isAdventureZone: true, requireBoth: false);

            // --- 7A (X: +35 -> -18, Z: +377, Y: +25): Lintasan Tunggal 4 Log Pohon Besar (Putar Kiri/Kanan) + Swinging Hammer ---
            CreateRampBridge(root.transform, "LogsEntryBridge_West",
                new Vector3(40.0f, 24.99f, 358.8f), new Vector3(38.5f, 24.99f, 358.8f), 5.6f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "LogsEntry_Corner_7A", new Vector3(35.0f, 25.0f, 358.8f), new Vector3(7f, 1.0f, 7f), 8f);
            CreateRampBridge(root.transform, "LogsEntryBridge_North",
                new Vector3(35.0f, 24.99f, 362.3f), new Vector3(35.0f, 24.99f, 365.0f), 5.6f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "LogsEast_StartHub", new Vector3(35.0f, 25.0f, 377.0f), new Vector3(8f, 1.0f, 24f), 8f);

            CreateWorldLabel(root.transform, "Zona4Banner", new Vector3(35.0f, 29.2f, 377.0f),
                "<b>ZONA 4: LINTASAN 4 LOG RAKSASA!</b>\n<size=65%>Lompat langsung antar log yang berputar Kiri/Kanan & hindari Swinging Hammer!</size>", 2.8f, Color.white);

            // 4 Log Besar berurutan tanpa pijakan perantara -> wajib melompat ~1.98m antar log sambil menahan putaran Kiri/Kanan!
            float[] logCenterX = { 25.50f, 14.90f, 4.30f, -6.30f };
            float[] logSpinDeg = { 62f, -62f, 65f, -65f };
            float[] hammerPhases = { 0f, 1.57f, 3.14f, 4.71f };

            for (int i = 0; i < 4; i++)
            {
                float lx = logCenterX[i];

                GameObject giantLog = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.RotatingLog, root.transform);
                giantLog.name = $"GiantRotatingLog_{i + 1}";
                giantLog.transform.position = new Vector3(lx, 23.75f, 377.0f);
                giantLog.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                giantLog.transform.localScale = new Vector3(1.65f, 1.35f, 0.88f);
                var logComp = giantLog.GetComponent<RotatingLogObstacle>();
                logComp.AngularSpeedDeg = logSpinDeg[i];
                logComp.TangentialDriftSpeed = 2.15f;
                EditorUtility.SetDirty(logComp);

                // Swinging Hammer tepat di atas masing-masing Log Besar (mengayun Utara <-> Selatan melintasi jalur lari)
                SpawnPendulum(prefabs.Pendulum, root.transform, $"LogHammer_{i + 1}",
                    new Vector3(lx, 25.0f, 377.0f), Quaternion.Euler(0f, -90f, 0f),
                    hammerPhases[i], 2.15f + i * 0.08f, maxAngle: 48f);

                // Gawang kayu penyangga di sisi Utara & Selatan log untuk menahan poros Swinging Hammer
                CreatePrimitivePart(root.transform, $"HammerGantry_PillarN_{i + 1}", PrimitiveType.Cube,
                    new Vector3(lx, 28.0f, 380.4f), new Vector3(0.55f, 6.2f, 0.55f), Palette.DarkWood);
                CreatePrimitivePart(root.transform, $"HammerGantry_PillarS_{i + 1}", PrimitiveType.Cube,
                    new Vector3(lx, 28.0f, 373.6f), new Vector3(0.55f, 6.2f, 0.55f), Palette.DarkWood);
                CreatePrimitivePart(root.transform, $"HammerGantry_TopBeam_{i + 1}", PrimitiveType.Cube,
                    new Vector3(lx, 30.95f, 377.0f), new Vector3(0.65f, 0.5f, 7.4f), Palette.TimberWood);
            }

            // Penyatuan di Barat (X: -24..-12, Z: 365..389)
            CreateGrassPlateau(root.transform, "LogsWest_ReunionHub", new Vector3(-18.0f, 25.0f, 377.0f), new Vector3(12f, 1.0f, 24f), 8f);
            CreateCheckpointBox(root.transform, "Checkpoint_Adv4_WindCanyon",
                new Vector3(-18.0f, 25.0f, 383.5f), new Vector3(10f, 3f, 7f),
                new Vector3(-19.8f, 25.3f, 383.5f), new Vector3(-16.2f, 25.3f, 383.5f),
                cpIndex: 3, isInitial: false, isAdventureZone: true, requireBoth: false);

            // --- 7B (X: -24 -> -50, Z: +386 -> +416, Y: +25 -> +28): Continuous Wind Canyon Siku 90 deg (Kedua Lane Terpapar Angin Penuh!) ---
            Vector3 wcWestStart = new Vector3(-24.0f, 25.0f, 386.0f);
            Vector3 wcWestEnd = new Vector3(-46.0f, 26.5f, 386.0f);
            CreateRampBridge(root.transform, "WindCanyonBridge_West_7B", wcWestStart, wcWestEnd, 5.4f, Palette.CliffOrange);
            CreateGrassPlateau(root.transform, "WindCanyon_Corner_7B", new Vector3(-50.0f, 26.5f, 386.0f), new Vector3(8f, 1.0f, 8f), 8f);

            Vector3 wcNorthStart = new Vector3(-50.0f, 26.5f, 390.0f);
            Vector3 wcNorthEnd = new Vector3(-50.0f, 28.0f, 416.0f);
            CreateRampBridge(root.transform, "WindCanyonBridge_North_7B", wcNorthStart, wcNorthEnd, 5.4f, Palette.CliffOrange);

            // Zona Angin 1 mencakup hampir seluruh jembatan Barat (panjang ~20.9m), angin terus menerus Utara -> Selatan (-Z)
            GameObject wz1 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.WindZone, root.transform);
            wz1.name = "WindZone_Canyon_1";
            wz1.transform.position = Vector3.Lerp(wcWestStart, wcWestEnd, 0.5f);
            wz1.transform.rotation = Quaternion.LookRotation((wcWestEnd - wcWestStart).normalized, Vector3.up);
            wz1.transform.localScale = new Vector3(1.0f, 1.0f, 2.2f);
            var w1Comp = wz1.GetComponent<PeriodicWindZoneObstacle>();
            w1Comp.AlwaysActive = true;
            w1Comp.WindPushSpeed = 7.4f;
            w1Comp.LocalWindDirection = Vector3.left;

            // Zona Angin 2 mencakup hampir seluruh jembatan Utara (panjang ~24.7m), angin terus menerus Barat -> Timur (+X)
            GameObject wz2 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.WindZone, root.transform);
            wz2.name = "WindZone_Canyon_2";
            wz2.transform.position = Vector3.Lerp(wcNorthStart, wcNorthEnd, 0.5f);
            wz2.transform.rotation = Quaternion.LookRotation((wcNorthEnd - wcNorthStart).normalized, Vector3.up);
            wz2.transform.localScale = new Vector3(1.0f, 1.0f, 2.6f);
            var w2Comp = wz2.GetComponent<PeriodicWindZoneObstacle>();
            w2Comp.AlwaysActive = true;
            w2Comp.WindPushSpeed = 7.4f;
            w2Comp.LocalWindDirection = Vector3.right;

            CreateWorldLabel(root.transform, "WindCanyonGuide", new Vector3(-23.0f, 28.5f, 386.0f),
                "<b>ANGIN KENCANG TERUS-MENERUS!</b>\n<size=65%>Poly membesar (1.5x) berjalan di sisi angin menjadi perisai Olly!</size>", 2.8f, Color.white);

            // --- 7C (X: -50, Z: +415 -> +440, Y: +28 -> +40): Split-Pillar Dual Slam Wind Generator (1.8s Sync) ---
            CreateGrassPlateau(root.transform, "WindGenerator_MainDeck_7C", new Vector3(-50.0f, 28.0f, 424.0f), new Vector3(12f, 1.0f, 16f), 8f);
            // 2 Pilar Pasak Terpisah di Kiri & Kanan (X = -56.5 dan X = -43.5), permukaan atas tepat di Y = 28.3f
            CreateGrassPlateau(root.transform, "SlamPillar_Left_Poly", new Vector3(-56.5f, 28.4f, 421.5f), new Vector3(3.6f, 0.8f, 3.6f), 6f);
            CreateGrassPlateau(root.transform, "SlamPillar_Right_Olly", new Vector3(-43.5f, 28.4f, 421.5f), new Vector3(3.6f, 0.8f, 3.6f), 6f);
            CreateRampBridge(root.transform, "PillarWalkway_L", new Vector3(-54.8f, 28.15f, 421.5f), new Vector3(-52.5f, 28.0f, 421.5f), 2.2f, Palette.TimberWood);
            CreateRampBridge(root.transform, "PillarWalkway_R", new Vector3(-45.2f, 28.15f, 421.5f), new Vector3(-47.5f, 28.0f, 421.5f), 2.2f, Palette.TimberWood);

            // Cincin housing kipas & baling-baling terangkat bersih di atas dek Y=28.0 (tanpa collider cylinder yang menggelembung!)
            CreatePrimitivePart(root.transform, "FanHousingBase", PrimitiveType.Cylinder, new Vector3(-50.0f, 28.12f, 428.0f), new Vector3(8.4f, 0.14f, 8.4f), Palette.SteelTrim, removeCollider: true);
            GameObject fanBlades = new GameObject("GiantFanBlades");
            fanBlades.transform.SetParent(root.transform, false);
            fanBlades.transform.position = new Vector3(-50.0f, 28.42f, 428.0f);
            CreatePrimitivePart(fanBlades.transform, "FanHub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.5f, 0.35f, 1.5f), Palette.SteelTrim, removeCollider: true);
            CreatePrimitivePart(fanBlades.transform, "BladeA", PrimitiveType.Cube, Vector3.zero, new Vector3(7.6f, 0.16f, 0.95f), Palette.GoldGlow, removeCollider: true);
            CreatePrimitivePart(fanBlades.transform, "BladeB", PrimitiveType.Cube, Vector3.zero, new Vector3(0.95f, 0.16f, 7.6f), Palette.GoldGlow, removeCollider: true);

            // Trigger kolom updraft berada tepat di atas kipas (Z: 422.9..433.1, bebas dari UpdraftCatchApron Z >= 433.5!) dan tinggi hingga Y=45.25
            GameObject updraftGO = new GameObject("UpdraftColumnTrigger");
            updraftGO.transform.SetParent(root.transform, false);
            updraftGO.transform.position = new Vector3(-50.0f, 36.25f, 428.0f);
            BoxCollider updraftBox = updraftGO.AddComponent<BoxCollider>();
            updraftBox.isTrigger = true;
            updraftBox.size = new Vector3(11.5f, 18.0f, 10.2f);

            GameObject psUpGO = new GameObject("UpdraftParticles");
            psUpGO.transform.SetParent(updraftGO.transform, false);
            psUpGO.transform.localPosition = new Vector3(0f, -7.8f, 0f);
            psUpGO.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem updraftPs = psUpGO.AddComponent<ParticleSystem>();
            PolyAndOlly.VFX.StylizedWindVfxHelper.ConfigureVerticalUpdraft(updraftPs, updraftBox);

            TextMeshPro genLbl = CreateWorldLabel(root.transform, "DualSlamLabel", new Vector3(-50.0f, 32.8f, 422.5f),
                "<b>KIPAS RAKSASA (PILAR TERPISAH)</b>\n<size=65%>Hitung 1-2-3 & <b>GROUND SLAM BERSAMAAN (1.8s)</b>!</size>", 3.0f, Color.white);

            var genCtrl = root.AddComponent<DualSlamWindGenerator>();
            SlamButton fanL = CreateSlamButton(root.transform, "SlamButton_FanLeft", new Vector3(-56.5f, 28.3f, 421.5f), null, allowStep: false);
            SlamButton fanR = CreateSlamButton(root.transform, "SlamButton_FanRight", new Vector3(-43.5f, 28.3f, 421.5f), null, allowStep: false);
            foreach (var fb in new[] { fanL, fanR })
            {
                var fbSo = new SerializedObject(fb);
                fbSo.FindProperty("oneTimeUse").boolValue = false;
                fbSo.FindProperty("autoReset").boolValue = true;
                fbSo.FindProperty("resetDelay").floatValue = 1.8f;
                fbSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(fb);
            }

            genCtrl.Configure(fanL, fanR, fanBlades.transform, updraftBox, updraftPs, genLbl,
                riseSpeed: 14.5f, carryDir: new Vector3(0f, 0f, 7.8f), syncWindow: 1.8f, clearY: 40.6f);
            AttachWindFanRibbonRing(root.transform, genCtrl, fanBlades.transform, updraftPs);
            UnityEventTools.AddPersistentListener(fanL.OnButtonPressed, new UnityAction(genCtrl.NotifyLeftSlammed));
            UnityEventTools.AddPersistentListener(fanR.OnButtonPressed, new UnityAction(genCtrl.NotifyRightSlammed));
            EditorUtility.SetDirty(genCtrl);

            // Apron pendaratan rapat ke bibir Stage_Puzzle_04 (Z: 433.5..435.5) sehingga tidak menaungi jalur terbang naik kipas (Z <= 433.1)
            CreatePrimitivePart(root.transform, "UpdraftCatchApron", PrimitiveType.Cube, new Vector3(-50.0f, 39.5f, 434.5f), new Vector3(14f, 1.0f, 2.0f), Palette.GrassTop);

            return cpAdv4;
        }

        public static WindFanRibbonVisual AttachWindFanRibbonRing(
            Transform sectionRoot,
            DualSlamWindGenerator genCtrl,
            Transform fanBlades = null,
            ParticleSystem oldUpdraftPs = null)
        {
            if (sectionRoot == null || genCtrl == null) return null;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Models/VFX/WindFan_Ribbons.fbx");
            if (fbx == null)
            {
                Debug.LogWarning("[Chapter1LushHighlandsExpansionBuilder] WindFan_Ribbons.fbx not found at Assets/Assets/Models/VFX/WindFan_Ribbons.fbx");
                return null;
            }

            Transform existing = sectionRoot.Find("WindFan_RibbonRing");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            GameObject ringRoot = new GameObject("WindFan_RibbonRing");
            ringRoot.transform.SetParent(sectionRoot, false);
            Vector3 centerWorld = fanBlades != null ? fanBlades.position : sectionRoot.TransformPoint(new Vector3(-50f, 28.42f, 428f));
            // 3 pita besar di atas kipas (Y=29.68, di atas Fan_InnerCounterRotor maxY=29.67 & GiantFanBlades maxY=28.81)
            ringRoot.transform.position = centerWorld + new Vector3(0f, 1.26f, 0f);
            ringRoot.transform.rotation = Quaternion.identity;

            string[] colors = { "Red", "Yellow", "Blue" };
            float[] anglesDeg = { 60f, 180f, 300f };
            const int ribbonCount = 3;
            const float hubRingRadius = 1.30f;
            const float largeRibbonScale = 2.15f;

            for (int i = 0; i < ribbonCount; i++)
            {
                string col = colors[i];
                float angleDeg = anglesDeg[i];
                float angleRad = angleDeg * Mathf.Deg2Rad;

                GameObject slot = new GameObject($"Ribbon_{i:00}_{col}");
                slot.transform.SetParent(ringRoot.transform, false);
                slot.transform.localPosition = new Vector3(Mathf.Sin(angleRad) * hubRingRadius, 0f, Mathf.Cos(angleRad) * hubRingRadius);
                slot.transform.localRotation = Quaternion.Euler(0f, angleDeg, 0f);
                slot.transform.localScale = Vector3.one * largeRibbonScale;

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, slot.transform);
                inst.name = $"Model_{col}";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                string keepRig = $"Rig_WindRibbon_{col}";
                string keepMesh = $"WindRibbon_{col}";
                var toDelete = new List<GameObject>();
                foreach (Transform c in inst.transform)
                {
                    if (c.name != keepRig && c.name != keepMesh)
                    {
                        toDelete.Add(c.gameObject);
                    }
                    else
                    {
                        Vector3 lp = c.localPosition;
                        c.localPosition = new Vector3(0f, lp.y, lp.z);
                    }
                }
                foreach (var d in toDelete) UnityEngine.Object.DestroyImmediate(d);
            }

            var ribbonVis = ringRoot.AddComponent<WindFanRibbonVisual>();
            ribbonVis.CollectSlotsFromChildren();
            ribbonVis.ApplyImmediatePose(0f);

            var so = new SerializedObject(genCtrl);
            var prop = so.FindProperty("ribbonVisual");
            if (prop != null)
            {
                prop.objectReferenceValue = ribbonVis;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(genCtrl);
            EditorUtility.SetDirty(ribbonVis);

            if (oldUpdraftPs != null)
            {
                oldUpdraftPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                oldUpdraftPs.gameObject.SetActive(false);
                EditorUtility.SetDirty(oldUpdraftPs.gameObject);
            }

            return ribbonVis;
        }

        // URUTAN 9A: Zona Adventure 5 (Klimaks) — Kejar-Kejaran Log Pohon Raksasa Rata di Y=45 menuju Stage_EndGoal (X: -50 -> 0, Z: +480 -> +545, Y: +40 -> +45)
        private static SimpleCheckpoint BuildZoneAdventure5_OrigamiClimax(Transform startLanding, ObstaclePrefabPack prefabs)
        {
            GameObject root = new GameObject("Zone_Adventure_05_OrigamiClimax");

            SimpleCheckpoint cpAdv5 = CreateCheckpointBox(root.transform, "Checkpoint_Adv5_Start",
                startLanding.position, new Vector3(16f, 3f, 6f),
                startLanding.position + new Vector3(-2f, 0.3f, 0f),
                startLanding.position + new Vector3(2f, 0.3f, 0f),
                cpIndex: 4, isInitial: false, isAdventureZone: true, requireBoth: false);

            // Jalur Siku 90 deg + Tanjakan Halus ke ketinggian rata podium finish (Y: 40.0 -> 45.0):
            CreateRampBridge(root.transform, "ClimaxBridge_North",
                new Vector3(-50f, 39.99f, 483.8f), new Vector3(-50f, 39.99f, 486.0f), 6.0f, Palette.TimberWood);
            CreateGrassPlateau(root.transform, "ClimaxTurn_Corner", new Vector3(-50f, 40.0f, 490.0f), new Vector3(8f, 1.0f, 8f), 7f);
            CreateRampBridge(root.transform, "ClimaxTurn_East",
                new Vector3(-46.0f, 40.0f, 490.0f), new Vector3(-10.0f, 45.0f, 490.0f), 6.4f, Palette.TimberWood);

            // Hub Awal Kejar-Kejaran di Y=45 rata (X: -10..+10, Z: 483..495) + Checkpoint Aman Hub
            CreateGrassPlateau(root.transform, "Climax_ForkHub", new Vector3(0f, 45.0f, 489.0f), new Vector3(20f, 1.0f, 12f), 8f);
            SimpleCheckpoint hubCp = CreateCheckpointBox(root.transform, "Checkpoint_Adv5_ForkHub",
                new Vector3(0f, 45.0f, 490.5f), new Vector3(18f, 3.5f, 6f),
                new Vector3(-3.8f, 45.3f, 490.5f), new Vector3(3.8f, 45.3f, 490.5f),
                cpIndex: 4, isInitial: false, isAdventureZone: true, requireBoth: false);

            TextMeshPro zona5Banner = CreateWorldLabel(root.transform, "Zona5Banner", new Vector3(0f, 49.0f, 495.0f),
                "<b>ZONA 5 (KLIMAKS): KEJAR-KEJARAN LOG POHON RAKSASA!</b>\n<size=65%>Siap-siap berlari ke Utara (Z+) begitu kalian maju melewati garis start!</size>", 3.2f, Color.white);

            // DUA JALUR LARI RATA (Y = 45.0, Z = 495.0 .. 540.0):
            CreateGrassPlateau(root.transform, "Poly_ChaseTrack", new Vector3(-4.5f, 45.0f, 517.5f), new Vector3(6.8f, 1.0f, 45.0f), 8f);
            CreateOrangeTerrace(root.transform, "Olly_ChaseTrack", new Vector3(4.5f, 45.0f, 517.5f), new Vector3(6.8f, 1.0f, 45.0f), 8f);

            // Dinding Sekat Tengah Setinggi 2.8m (agar terpisah jalur tetapi tetap bisa melihat rekan & log raksasa)
            CreatePrimitivePart(root.transform, "Climax_CenterSplitWall", PrimitiveType.Cube,
                new Vector3(0f, 46.4f, 517.0f), new Vector3(0.55f, 2.8f, 43.0f), Palette.DarkWood);

            // Penutup Finish Rata (Z: 540.0 .. 545.0) menyambung mulus ke Stage_EndGoal (Z: 545.0 .. 555.0, Y = 45.0)
            CreateGrassPlateau(root.transform, "Climax_FinishApron", new Vector3(0f, 45.0f, 542.5f), new Vector3(20.0f, 1.0f, 5.0f), 8f);
            CreatePrimitivePart(root.transform, "LogStopperPillar_Left", PrimitiveType.Cube,
                new Vector3(-9.1f, 47.2f, 540.2f), new Vector3(1.8f, 4.4f, 1.6f), Palette.StoneGate);
            CreatePrimitivePart(root.transform, "LogStopperPillar_Right", PrimitiveType.Cube,
                new Vector3(9.1f, 47.2f, 540.2f), new Vector3(1.8f, 4.4f, 1.6f), Palette.StoneGate);

            // --- RINTANGAN TAHAP 1 (Z = 503.0): Poly Kolong 0.333x | Olly Lompati Palang ---
            CreatePrimitivePart(root.transform, "Poly_ChaseCrawlBeam", PrimitiveType.Cube,
                new Vector3(-4.5f, 47.20f, 503.0f), new Vector3(6.6f, 2.8f, 1.4f), Palette.DarkWood);
            CreatePrimitivePart(root.transform, "Olly_ChaseHurdle", PrimitiveType.Cube,
                new Vector3(4.5f, 45.45f, 503.0f), new Vector3(6.6f, 0.9f, 1.1f), Palette.TimberWood);

            // --- RINTANGAN TAHAP 2 (Z = 511.0): Poly Dobrak 1.5x | Olly Tarik Geser Blok ke Samping ---
            GameObject breakWall = CreatePrimitivePart(root.transform, "Poly_ChaseBreakWall", PrimitiveType.Cube,
                new Vector3(-4.5f, 46.6f, 511.0f), new Vector3(6.6f, 3.2f, 0.7f), Palette.DangerRed);
            var breakWallComp = breakWall.AddComponent<BreakableOrigamiBarrier>();

            CreatePrimitivePart(root.transform, "Olly_RipBlockShelf", PrimitiveType.Cube,
                new Vector3(9.6f, 44.8f, 512.0f), new Vector3(3.0f, 0.4f, 4.2f), Palette.SteelTrim);
            Transform chaseBlockDock = new GameObject("ChaseRipBlock_Dock").transform;
            chaseBlockDock.SetParent(root.transform, false);
            chaseBlockDock.position = new Vector3(9.4f, 45.6f, 512.0f);
            CreatePrimitivePart(chaseBlockDock, "DockGlow", PrimitiveType.Cube, Vector3.zero, new Vector3(2.4f, 0.16f, 2.8f), Palette.CyanGlow, removeCollider: true);

            GameObject chaseRipBlock = CreateTelekinesableCube(root.transform, "Telekinesis_ChaseRipBlock",
                new Vector3(4.5f, 46.1f, 511.0f), new Vector3(6.2f, 2.2f, 1.3f), Palette.CyanGlow);
            var chaseRipAnchor = chaseRipBlock.AddComponent<TelekinesisAnchorItem>();
            chaseRipAnchor.Configure(chaseBlockDock, 3.8f, returnHome: false, lockKinematic: true, proximitySnap: true);

            // --- RINTANGAN TAHAP 3 (Z = 518..530): Saling Membukakan Gerbang dengan Ground Slam ---
            SlamButton openOllyChaseBtn = CreateSlamButton(root.transform, "SlamButton_OpenOllyChaseGate", new Vector3(-4.5f, 45.0f, 518.0f), null, allowStep: false);
            GameObject ollyChaseGate = CreatePrimitivePart(root.transform, "Olly_ChaseGate", PrimitiveType.Cube,
                new Vector3(4.5f, 47.0f, 521.0f), new Vector3(6.6f, 4.0f, 0.8f), Palette.DangerRed);
            var ollyGateAnim = ollyChaseGate.AddComponent<AnimatedBridgeOrLadder>();
            ollyGateAnim.Configure(ollyChaseGate.transform, new Vector3(4.5f, 42.8f, 521.0f), Vector3.zero, delayCollider: false);
            UnityEventTools.AddPersistentListener(openOllyChaseBtn.OnButtonPressed, new UnityAction(ollyGateAnim.Activate));

            SlamButton openPolyChaseBtn = CreateSlamButton(root.transform, "SlamButton_OpenPolyChaseGate", new Vector3(4.5f, 45.0f, 527.0f), null, allowStep: false);
            GameObject polyChaseGate = CreatePrimitivePart(root.transform, "Poly_ChaseGate", PrimitiveType.Cube,
                new Vector3(-4.5f, 47.0f, 530.0f), new Vector3(6.6f, 4.0f, 0.8f), Palette.DangerRed);
            var polyGateAnim = polyChaseGate.AddComponent<AnimatedBridgeOrLadder>();
            polyGateAnim.Configure(polyChaseGate.transform, new Vector3(-4.5f, 42.8f, 530.0f), Vector3.zero, delayCollider: false);
            UnityEventTools.AddPersistentListener(openPolyChaseBtn.OnButtonPressed, new UnityAction(polyGateAnim.Activate));

            // --- LOG POHON RAKSASA PENGEJAR (Z = 485.8 -> Z = 538.9) ---
            GameObject logBody = new GameObject("GiantChasingLog");
            logBody.transform.SetParent(root.transform, false);
            logBody.transform.position = new Vector3(0f, 46.35f, 485.8f);

            GameObject logVisualSpin = new GameObject("LogVisualSpin");
            logVisualSpin.transform.SetParent(logBody.transform, false);
            GameObject trunkCyl = CreatePrimitivePart(logVisualSpin.transform, "LogTrunkBody", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(2.7f, 8.6f, 2.7f), Palette.DarkWood, removeCollider: true);
            trunkCyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (float rx = -6.5f; rx <= 6.51f; rx += 3.25f)
            {
                GameObject barkRing = CreatePrimitivePart(logVisualSpin.transform, $"BarkBand_{rx:F0}", PrimitiveType.Cylinder,
                    new Vector3(rx, 0f, 0f), new Vector3(2.86f, 0.35f, 2.86f), Palette.TimberWood, removeCollider: true);
                barkRing.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            GameObject coreL = CreatePrimitivePart(logVisualSpin.transform, "LogCap_Left", PrimitiveType.Cylinder,
                new Vector3(-8.65f, 0f, 0f), new Vector3(2.2f, 0.12f, 2.2f), Palette.GoldGlow, removeCollider: true);
            coreL.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            GameObject coreR = CreatePrimitivePart(logVisualSpin.transform, "LogCap_Right", PrimitiveType.Cylinder,
                new Vector3(8.65f, 0f, 0f), new Vector3(2.2f, 0.12f, 2.2f), Palette.GoldGlow, removeCollider: true);
            coreR.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var chaseCtrl = root.AddComponent<ChasingLogObstacle>();
            chaseCtrl.Configure(logBody.transform, logVisualSpin.transform, hubCp, zona5Banner,
                triggerZ: 495.5f, stopZ: 538.9f, safeZ: 540.0f, speed: 3.55f);
            chaseCtrl.SetResettableObstacles(
                new[] { breakWallComp },
                new[] { ollyGateAnim, polyGateAnim },
                new[] { openOllyChaseBtn, openPolyChaseBtn },
                new[] { chaseRipAnchor });
            EditorUtility.SetDirty(chaseCtrl);

            CreateWorldLabel(root.transform, "ClimaxCoopLabel", new Vector3(0f, 49.0f, 517.0f),
                "<color=#FFE082>KERJA SAMA DI KEJAR LOG!</color>\n<size=65%>1) Poly (0.33x) kolong & Olly lompat  2) Poly (1.5x) dobrak & Olly tarik balok biru\n3) Saling SLAM tombol buka gerbang merah rekanmu menuju Podium Finish!</size>", 2.7f, Color.white);

            return cpAdv5;
        }

        // =========================================================================
        // 5. DEKORASI LUSH ORIGAMI HIGHLANDS, KILLZONES (8M BAWAH TIAP ZONA) & WIRING
        // =========================================================================

        private static void BuildHighlandsBackdropScenery()
        {
            GameObject root = new GameObject("Highlands_Backdrop_Scenery");

            // Pilar tebing latar & awan ditempatkan aman di luar koridor S-Curve (jarak lateral >= 36m atau di tepi terluar)
            float[] curveZ = { 20, 60, 100, 140, 180, 220, 260, 300, 340, 380, 420, 460, 500, 540 };
            float[] curveX = { -25, 35, 35, -15, -45, -45, -10, 40, 50, -10, -50, -50, -25, 0 };

            System.Random rng = new System.Random(2026);
            for (int i = 0; i < curveZ.Length; i++)
            {
                float z = curveZ[i];
                float cx = curveX[i];
                float elev = Mathf.Clamp((z / 540f) * 42f, 0f, 43f);

                for (int side = -1; side <= 1; side += 2)
                {
                    float offset = rng.Next(32, 48);
                    float x = (side < 0)
                        ? Mathf.Min(cx - offset, -68f)
                        : Mathf.Max(cx + offset, 68f);
                    // Khusus area dengan X yang sempit (mis. Z=20/540), cukup berjarak 34m dari cx jika sudah aman dari seksi tetangga
                    if (z < 30f || z > 515f) x = cx + side * rng.Next(34, 48);

                    float h = rng.Next(14, 28);
                    float r = rng.Next(7, 14);

                    GameObject pillar = CreatePrimitivePart(root.transform, $"BackdropCliff_{i}_{side}", PrimitiveType.Cylinder,
                        new Vector3(x, elev - h * 0.35f, z), new Vector3(r, h * 0.5f, r), Palette.CliffOrange, removeCollider: true);
                    CreatePrimitivePart(pillar.transform, "GrassCap", PrimitiveType.Cylinder,
                        new Vector3(0f, 1.01f, 0f), new Vector3(1.04f, 0.08f, 1.04f), Palette.GrassTop, removeCollider: true);
                }

                if (i % 2 == 0)
                {
                    float cloudSide = (i % 4 == 0) ? -1f : 1f;
                    Vector3 cloudPos = new Vector3(cx + cloudSide * rng.Next(30, 50), elev + rng.Next(12, 22), z + 6f);
                    SpawnLowPolyCloud(root.transform, cloudPos, (float)rng.Next(12, 20) / 10f);
                }
            }
        }

        private static void SetupKillZonesAndSpawns(SimpleCheckpoint cpIntro, SimpleCheckpoint cpAdv5, PuzzleRestructureResult puzzleNodes)
        {
            var oldKz = GameObject.Find("SafetyKillZone");
            if (oldKz != null) UnityEngine.Object.DestroyImmediate(oldKz);

            // Collider WaterHazard / SafetyKillZone mengikuti ketinggian tiap zona (TEPAT 8m di bawah elevasi zona!)
            GameObject kzRoot = new GameObject("Adventure_KillZones");
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z1_P1_Y0", new Vector3(5f, -8f, 55f), new Vector3(160f, 3f, 140f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z2_Low_Y0", new Vector3(-12f, -8f, 145f), new Vector3(160f, 3f, 70f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z2Mid_P2_Y10", new Vector3(-45f, 2f, 205f), new Vector3(90f, 3f, 70f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z3_Low_Y10", new Vector3(-28f, 2f, 250f), new Vector3(90f, 3f, 52f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z3High_P3_Y25", new Vector3(25f, 17f, 320f), new Vector3(130f, 3f, 120f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z4_Canyon_Y25", new Vector3(-5f, 17f, 405f), new Vector3(160f, 3f, 88f));
            CreateKillZoneBox(kzRoot.transform, "KillZone_Z4P4_Z5_Y40", new Vector3(-25f, 32f, 502f), new Vector3(120f, 3f, 145f));

            // Pindahkan Poly, Olly & NPC Tutorial ke Zona 1 Start (X = -25, Z = +4.5)
            var poly = UnityEngine.Object.FindAnyObjectByType<PolyController>();
            var olly = UnityEngine.Object.FindAnyObjectByType<OllyController>();
            if (poly != null) poly.transform.position = new Vector3(-27.0f, 0.5f, 4.5f);
            if (olly != null) olly.transform.position = new Vector3(-23.0f, 0.5f, 4.5f);

            var npc = GameObject.Find("NPC_Tutorial_Ch1");
            if (npc != null) npc.transform.position = new Vector3(-19.5f, 0.0f, 5.5f);

            // Hubungkan Intro & Post-Phase4 Adventure Checkpoints di GlassBridgeManager + sinkronkan puzzle terbaru
            var bridgeMgr = UnityEngine.Object.FindAnyObjectByType<GlassBridgeManager>();
            if (bridgeMgr != null)
            {
                bridgeMgr.SetAdventureCheckpoints(cpIntro, cpAdv5);
                bridgeMgr.InitializeAllPhases();
                bridgeMgr.SetCurrentPhase(0);
                EditorUtility.SetDirty(bridgeMgr);
            }
        }

        // =========================================================================
        // HELPERS PEMBENTUK GEOMETRI, TOMBOL, CHECKPOINT & PROP
        // =========================================================================

        private static GameObject CreatePrimitivePart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat, bool removeCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (removeCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void CreateGrassPlateau(Transform parent, string name, Vector3 centerPos, Vector3 size, float skirtDepth)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centerPos;

            CreatePrimitivePart(go.transform, "GrassTop", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), size, Palette.GrassTop);
            CreateTerracottaIslandSkirt(go.transform, new Vector3(size.x, skirtDepth, size.z), Palette.CliffOrange);
        }

        private static void CreateOrangeTerrace(Transform parent, string name, Vector3 centerPos, Vector3 size, float skirtDepth)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centerPos;

            CreatePrimitivePart(go.transform, "TerraceGrassCap", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), size, Palette.GrassTop);
            CreateTerracottaIslandSkirt(go.transform, new Vector3(size.x, skirtDepth, size.z), Palette.CliffOrange);
        }

        private static void CreateTerracottaIslandSkirt(Transform parent, Vector3 size, Material cliffMat)
        {
            CreatePrimitivePart(parent, "CliffSkirtBody", PrimitiveType.Cube,
                new Vector3(0f, -(size.y * 0.5f) - 1.0f, 0f), new Vector3(size.x * 0.94f, size.y, size.z * 0.94f), cliffMat, removeCollider: true);
        }

        private static void CreateRampBridge(Transform parent, string name, Vector3 startPos, Vector3 endPos, float width, Material mat)
        {
            Vector3 mid = (startPos + endPos) * 0.5f;
            float dist = Vector3.Distance(startPos, endPos);
            GameObject go = CreatePrimitivePart(parent, name, PrimitiveType.Cube, mid - Vector3.up * 0.25f, new Vector3(width, 0.5f, dist + 0.6f), mat);
            go.transform.rotation = Quaternion.LookRotation((endPos - startPos).normalized, Vector3.up);
        }

        private static void SpawnPendulum(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, float phaseOffset, float swingSpeed, float maxAngle = 52f)
        {
            GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            p.name = name;
            p.transform.position = pos;
            p.transform.rotation = rot;
            var comp = p.GetComponent<SwingingPendulumObstacle>();
            comp.PhaseOffset = phaseOffset;
            comp.SwingSpeed = swingSpeed;
            comp.MaxAngle = maxAngle;
        }

        private static void SpawnFoldingPaperTile(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Color color)
        {
            GameObject tileGO = new GameObject(name);
            tileGO.transform.SetParent(parent, false);
            tileGO.transform.position = pos;
            tileGO.transform.rotation = rot;

            GameObject pivot = new GameObject("FoldPivot");
            pivot.transform.SetParent(tileGO.transform, false);
            string safeKey = name.Replace(" ", "_");
            Material pMat = GetOrCreateMat($"Mat_OrigamiPaper_{safeKey}", color);
            GameObject plate = CreatePrimitivePart(pivot.transform, "PaperPlate", PrimitiveType.Cube, Vector3.zero, scale, pMat);

            var foldComp = tileGO.AddComponent<OrigamiFoldingTile>();
            foldComp.Configure(pivot.transform, plate.GetComponent<Collider>());
        }

        private static void SpawnOrigamiTree(Transform parent, Vector3 pos, float scale, bool autumn)
        {
            GameObject tree = new GameObject("OrigamiTree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            CreatePrimitivePart(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), new Vector3(0.48f, 1.2f, 0.48f), Palette.DarkWood);
            Material leafMat = autumn ? Palette.FoliageAutumn : Palette.FoliageGreen;
            CreatePrimitivePart(tree.transform, "CanopyMain", PrimitiveType.Sphere, new Vector3(0f, 2.75f, 0f), new Vector3(2.2f, 1.75f, 2.2f), leafMat, removeCollider: true);
            CreatePrimitivePart(tree.transform, "CanopyTop", PrimitiveType.Sphere, new Vector3(0.35f, 3.35f, -0.25f), new Vector3(1.5f, 1.25f, 1.5f), leafMat, removeCollider: true);
        }

        private static void SpawnLowPolyCloud(Transform parent, Vector3 pos, float scale)
        {
            GameObject c = new GameObject("OrigamiCloud");
            c.transform.SetParent(parent, false);
            c.transform.position = pos;
            c.transform.localScale = Vector3.one * scale;
            CreatePrimitivePart(c.transform, "PuffA", PrimitiveType.Sphere, Vector3.zero, new Vector3(4.5f, 2.4f, 3.0f), Palette.CloudWhite, removeCollider: true);
            CreatePrimitivePart(c.transform, "PuffB", PrimitiveType.Sphere, new Vector3(-2.1f, -0.3f, 0.2f), new Vector3(3.0f, 1.9f, 2.4f), Palette.CloudWhite, removeCollider: true);
            CreatePrimitivePart(c.transform, "PuffC", PrimitiveType.Sphere, new Vector3(2.0f, -0.25f, -0.2f), new Vector3(3.1f, 2.0f, 2.5f), Palette.CloudWhite, removeCollider: true);
        }

        private static void CreateBreakablePotOrCrate(Transform parent, Vector3 pos, bool isPot)
        {
            GameObject go = new GameObject(isPot ? "BreakablePot" : "BreakableCrate");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Color c = isPot ? new Color(0.82f, 0.41f, 0.22f) : new Color(0.70f, 0.48f, 0.24f);
            Material m = isPot ? Palette.CliffOrange : Palette.TimberWood;
            CreatePrimitivePart(go.transform, "Mesh", isPot ? PrimitiveType.Cylinder : PrimitiveType.Cube,
                new Vector3(0f, 0.45f, 0f), isPot ? new Vector3(0.75f, 0.45f, 0.75f) : new Vector3(0.85f, 0.85f, 0.85f), m);

            var comp = go.AddComponent<BreakableForestProp>();
            comp.SetShardColor(c);
        }

        private static GameObject CreateTelekinesableCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = CreatePrimitivePart(parent, name, PrimitiveType.Cube, pos, scale, mat);
            go.tag = "Telekinesable";
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return go;
        }

        private static GameObject CreateTelekinesableSphere(Transform parent, string name, Vector3 pos, float diameter, Material mat)
        {
            GameObject go = CreatePrimitivePart(parent, name, PrimitiveType.Sphere, pos, Vector3.one * diameter, mat);
            go.tag = "Telekinesable";
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return go;
        }

        private static void SpawnBouncyPad(GameObject prefab, Transform parent, Vector3 pos, float normalBounceVel, float fwdBoost)
        {
            GameObject pad = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            pad.transform.position = pos;
            var comp = pad.GetComponent<BouncyPadObstacle>();
            comp.NormalBounceVelocity = normalBounceVel;
            comp.SlamSuperBounceVelocity = normalBounceVel + 3.5f;
            comp.ForwardBoost = fwdBoost;
        }

        private static void SpawnBouncyPadDirectional(GameObject prefab, Transform parent, Vector3 pos, Vector3 targetLookPos, float normalBounceVel, float fwdBoost)
        {
            GameObject pad = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            pad.transform.position = pos;
            Vector3 flatDir = targetLookPos - pos;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.01f)
            {
                pad.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            }
            var comp = pad.GetComponent<BouncyPadObstacle>();
            comp.NormalBounceVelocity = normalBounceVel;
            comp.SlamSuperBounceVelocity = normalBounceVel + 3.5f;
            comp.ForwardBoost = fwdBoost;
        }

        private static void CreateMovingSteppingBlock(Transform parent, string name, Vector3 pos, MovementAxis axis, float dist, float speed)
        {
            GameObject blk = CreatePrimitivePart(parent, name, PrimitiveType.Cube, pos, new Vector3(3.2f, 0.7f, 2.8f), Palette.CliffOrange);
            var leaf = blk.AddComponent<MovingLeaf>();
            SerializedObject so = new SerializedObject(leaf);
            so.FindProperty("movementAxis").enumValueIndex = (int)axis;
            so.FindProperty("moveDistance").floatValue = dist;
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("pauseAtEnds").floatValue = 0.4f;
            so.FindProperty("enableBounce").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SlamButton CreateSlamButton(Transform parent, string name, Vector3 pos, Action _, bool allowStep)
        {
            GameObject go = new GameObject(name);
            go.tag = "SlamButton";
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            CreatePrimitivePart(go.transform, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(1.6f, 0.08f, 1.6f), Palette.SteelTrim, removeCollider: true);
            GameObject cap = CreatePrimitivePart(go.transform, "Cap", PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(1.2f, 0.12f, 1.2f), Palette.GoldGlow, removeCollider: true);

            BoxCollider solid = go.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.09f, 0f);
            solid.size = new Vector3(1.5f, 0.18f, 1.5f);

            BoxCollider trig = go.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.35f, 0f);
            trig.size = new Vector3(1.5f, 0.65f, 1.5f);

            SlamButton btn = go.AddComponent<SlamButton>();
            SerializedObject so = new SerializedObject(btn);
            so.FindProperty("buttonVisual").objectReferenceValue = cap.transform;
            so.FindProperty("pressDepth").floatValue = 0.09f;
            so.FindProperty("allowStepActivation").boolValue = false;
            so.FindProperty("oneTimeUse").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return btn;
        }

        private static SimpleCheckpoint CreateCheckpointBox(
            Transform parent,
            string name,
            Vector3 centerPos,
            Vector3 boxSize,
            Vector3 spawn1World,
            Vector3 spawn2World,
            int cpIndex,
            bool isInitial,
            bool isAdventureZone,
            bool requireBoth)
        {
            GameObject cpGO = new GameObject(name);
            cpGO.transform.SetParent(parent, false);
            cpGO.transform.position = centerPos;

            BoxCollider col = cpGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, boxSize.y * 0.5f, 0f);
            col.size = boxSize;

            Transform sp1 = new GameObject("Spawn_P1").transform;
            sp1.SetParent(cpGO.transform, false);
            sp1.position = spawn1World;

            Transform sp2 = new GameObject("Spawn_P2").transform;
            sp2.SetParent(cpGO.transform, false);
            sp2.position = spawn2World;

            SimpleCheckpoint cp = cpGO.AddComponent<SimpleCheckpoint>();
            SerializedObject so = new SerializedObject(cp);
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
            so.FindProperty("checkpointIndex").intValue = cpIndex;
            so.FindProperty("isInitialCheckpoint").boolValue = isInitial;
            so.FindProperty("isAdventureSubCheckpoint").boolValue = isAdventureZone;
            so.FindProperty("requireBothPlayers").boolValue = requireBoth;
            so.ApplyModifiedPropertiesWithoutUndo();

            return cp;
        }

        private static void CreateKillZoneBox(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject kz = new GameObject(name);
            kz.transform.SetParent(parent, false);
            kz.transform.position = pos;
            BoxCollider col = kz.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            kz.AddComponent<WaterHazard>();
        }

        private static TextMeshPro CreateWorldLabel(Transform parent, string name, Vector3 localPos, string text, float fontSize, Color col)
        {
            GameObject go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(12f, 4f);

            TextMeshPro tmp = go.GetComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = col;
            return tmp;
        }
    }
}
