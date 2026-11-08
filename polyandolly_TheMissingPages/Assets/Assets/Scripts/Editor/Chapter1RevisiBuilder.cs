using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter1.StudyMonument;
using Chapter1.RiverCrossing;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.Cameras;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder Otomatis untuk menyusun level Glass Bridge Geometri Matematika (Squid Game Style)
    /// di dalam scene Assets/Scenes/SC_Chapter1-Revisi.unity.
    /// Membangun 2 jembatan paralel, 32 langkah, 4 fase, 5 platform pulau warna-warni bersih tanpa decal,
    /// tugu monumen dan tombol slam seukuran karakter, serta 17 model 3D FBX Bangun Datar dan teks hint di ubin.
    /// </summary>
    public static class Chapter1RevisiBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";

        private const float BridgeAX = -4.6f;
        private const float BridgeBX = 4.6f;
        private const float StepSpacingZ = 3.6f;
        private const float IslandLengthZ = 10.0f;
        private const float LaneOffset = 1.50f;
        private const float TileWidthX = 1.35f;
        private const float TileLengthZ = 1.55f;

        [MenuItem("Tools/Poly & Olly/Build Chapter 1 Revisi Glass Bridge", priority = 16)]
        public static void BuildSceneFromMenu()
        {
            BuildChapter1Revisi(false);
        }

        public static void BuildChapter1Revisi(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            Debug.Log("<color=cyan>[Chapter1RevisiBuilder]</color> Memulai pembuatan arena Glass Bridge di SC_Chapter1-Revisi.unity...");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting, Skybox & Atmosphere (Squid Game Dark Arena)
            SetupAtmosphere();

            // 2. Kill Zone (WaterHazard)
            SetupSafetyKillZone();

            // 3. Bangun 5 Platform Pulau Utama Warna-Warni (Start, Phase 1 End, Phase 2 End, Phase 3 End, Finish)
            List<Vector3> islandPositions = CalculateIslandPositions();
            List<GameObject> islands = new List<GameObject>();
            List<SimpleCheckpoint> checkpoints = new List<SimpleCheckpoint>();

            for (int i = 0; i < islandPositions.Count; i++)
            {
                string islandName = (i == 0) ? "Platform_0_Start" :
                                    (i == islandPositions.Count - 1) ? "Platform_4_Finish" : $"Platform_{i}_Phase{i}End";

                var islandGO = CreateIslandPlatform(islandName, islandPositions[i], i);
                islands.Add(islandGO);

                var cp = CreateIslandCheckpoint(islandGO, i);
                checkpoints.Add(cp);
            }

            // 4. Bangun Tugu Monumen Geometri & Tombol Slam Seukuran Karakter di Pulau Belajar
            SetupStudyMonumentAndUI(islands[0]);

            // 5. Bangun 2 Jembatan Kaca Paralel (Poly di Kiri, Olly di Kanan - 32 Langkah)
            List<GlassBridgeTile> tilesA = new List<GlassBridgeTile>();
            List<GlassBridgeTile> tilesB = new List<GlassBridgeTile>();
            BuildParallelBridges(islandPositions, tilesA, tilesB);

            // 6. Victory Portal di Platform Finish
            GameObject victoryPortal = CreateVictoryPortal(islands[islands.Count - 1]);

            // 7. Karakter Poly & Olly
            GameObject polyGO, ollyGO;
            PolyController polyCtrl;
            OllyController ollyCtrl;
            SetupCharacters(out polyGO, out ollyGO, out polyCtrl, out ollyCtrl);

            // 8. Kamera Split-Screen
            SetupSplitScreen(polyGO, ollyGO, polyCtrl, ollyCtrl);

            // 9. Pause Menu & EventSystem
            SetupUI();

            // 10. Load 17 Model FBX Bangun Datar
            Dictionary<Geometry2DShapeType, GameObject> shapeFbxDict = Load17ShapeFbxPrefabs();

            // 11. GameManager (CoopInputManager + GlassBridgeManager + ProgressRestorer + PlayerRespawnSystem)
            GlassBridgeManager bridgeMgr = SetupGameManager(polyCtrl, ollyCtrl, polyGO, ollyGO, tilesA, tilesB, checkpoints, victoryPortal, shapeFbxDict);

            // 12. Inisialisasi susunan ubin & teks petunjuk Fase 1 langsung di Scene View (Edit Mode)
            bridgeMgr.InitializeAllPhases();
            bridgeMgr.SetCurrentPhase(0);

            // Simpan Scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green>[Chapter1RevisiBuilder]</color> BERHASIL! Arena Glass Bridge 32 Langkah telah selesai dibangun di SC_Chapter1-Revisi.unity!");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Chapter 1 Revisi Ready!",
                    "Berhasil membangun Glass Bridge Squid Game Geometri:\n\n" +
                    "• 4 Fase (32 Langkah total)\n" +
                    "• 2 Jembatan Paralel (Poly & Olly) dengan giliran bergantian\n" +
                    "• 17 Model 3D FBX Bangun Datar nyata di atas ubin\n" +
                    "• Teks Petunjuk (Hint) langsung tertulis di ubin pasangan\n" +
                    "• Tugu Monumen & Tombol Slam seukuran karakter (proporsional)\n" +
                    "• Platform warna-warni bersih tanpa decal\n" +
                    "• 5 Checkpoint Pulau Aman & Portal Kemenangan ke Chapter 2",
                    "Mantap!"
                );
            }
        }

        private static void SetupAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.09f);
            RenderSettings.fogDensity = 0.005f;

            GameObject lightGO = new GameObject("Directional Light");
            Light light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.95f, 0.95f, 1.0f);
            light.intensity = 0.9f;
            light.shadows = LightShadows.Soft;
            lightGO.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        }

        private static void SetupSafetyKillZone()
        {
            GameObject killZone = new GameObject("SafetyKillZone");
            killZone.transform.position = new Vector3(0f, -15f, 80f);
            BoxCollider col = killZone.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(300f, 4f, 350f);
            killZone.AddComponent<WaterHazard>();
        }

        private static List<Vector3> CalculateIslandPositions()
        {
            List<Vector3> list = new List<Vector3>();
            float currentZ = 0f;
            list.Add(new Vector3(0f, 0f, currentZ)); // Island 0 (Start)

            for (int phase = 0; phase < GlassBridgeManager.TotalPhases; phase++)
            {
                currentZ += (IslandLengthZ * 0.5f) + (GlassBridgeManager.StepsPerPhase * StepSpacingZ) + (IslandLengthZ * 0.5f);
                list.Add(new Vector3(0f, 0f, currentZ));
            }
            return list;
        }

        private struct IslandPalette
        {
            public Color floorColor;
            public Color railLeftColor;
            public Color railRightColor;
        }

        private static IslandPalette GetIslandPalette(int index)
        {
            switch (index)
            {
                case 0: // Start Island
                    return new IslandPalette
                    {
                        floorColor = new Color(0.04f, 0.48f, 0.56f),     // Electric Turquoise / Deep Teal
                        railLeftColor = new Color(1.0f, 0.85f, 0.1f),    // Lemon Gold
                        railRightColor = new Color(0.0f, 0.95f, 1.0f)    // Neon Cyan
                    };
                case 1: // Fase 1 End (Circle & Curves Family)
                    return new IslandPalette
                    {
                        floorColor = new Color(0.85f, 0.08f, 0.45f),     // Squid Game Hot Magenta / Neon Pink
                        railLeftColor = new Color(0.0f, 0.95f, 1.0f),    // Electric Cyan
                        railRightColor = new Color(0.0f, 0.95f, 1.0f)    // Electric Cyan
                    };
                case 2: // Fase 2 End (Triangle Family)
                    return new IslandPalette
                    {
                        floorColor = new Color(0.96f, 0.58f, 0.05f),     // Sunset Amber / Golden Yellow
                        railLeftColor = new Color(0.75f, 0.15f, 1.0f),   // Electric Violet
                        railRightColor = new Color(0.75f, 0.15f, 1.0f)   // Electric Violet
                    };
                case 3: // Fase 3 End (Quadrilateral Family)
                    return new IslandPalette
                    {
                        floorColor = new Color(0.03f, 0.72f, 0.46f),     // Vivid Mint / Emerald Neon
                        railLeftColor = new Color(1.0f, 0.15f, 0.65f),   // Hot Pink
                        railRightColor = new Color(1.0f, 0.15f, 0.65f)   // Hot Pink
                    };
                case 4: // Finish Island (Grand Finale / Victory)
                default:
                    return new IslandPalette
                    {
                        floorColor = new Color(0.38f, 0.18f, 0.75f),     // Celestial Royal Purple
                        railLeftColor = new Color(1.0f, 0.84f, 0.0f),    // Radiant Gold
                        railRightColor = new Color(1.0f, 0.84f, 0.0f)    // Radiant Gold
                    };
            }
        }

        private static Material CreateLitColorMaterial(string name, Color color, float smoothness = 0.20f, float metallic = 0.0f, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("PolyAndOlly/Cardboard_Triplanar") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            // Pasang tekstur kardus / craft paper & normal map serat kertas
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Cardboard/T_Cardboard_Albedo.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Cardboard/T_Cardboard_Normal.png");
            if (albedo != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.75f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mat.HasProperty("_Tiling"))
            {
                float tVal = tiling.HasValue ? Mathf.Max(0.5f, tiling.Value.x / 4.0f) : 1.2f;
                mat.SetFloat("_Tiling", tVal);
                mat.SetFloat("_BlendSharpness", 4.0f);
                mat.SetFloat("_Space", 0.0f); // Local scale-compensated (anti-stretch)
            }

            if (tiling.HasValue)
            {
                if (mat.HasProperty("_BaseMap_ST")) mat.SetVector("_BaseMap_ST", new Vector4(tiling.Value.x, tiling.Value.y, 0f, 0f));
                if (mat.HasProperty("_BumpMap_ST")) mat.SetVector("_BumpMap_ST", new Vector4(tiling.Value.x, tiling.Value.y, 0f, 0f));
                mat.mainTextureScale = tiling.Value;
            }

            return mat;
        }

        private static Material CreateUnlitGlowMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private static GameObject CreateIslandPlatform(string name, Vector3 pos, int index)
        {
            GameObject island = new GameObject(name);
            island.transform.position = pos;
            island.transform.localScale = Vector3.one;

            var palette = GetIslandPalette(index);
            Material floorMat = CreateLitColorMaterial($"Mat_Island_{index}", palette.floorColor, 0.20f, 0.0f, new Vector2(8f, 8f));

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "FloorMesh";
            floor.transform.SetParent(island.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1.0f, IslandLengthZ);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Border pembatas samping (Lantai bersih dan polos tanpa decal)
            CreateNeonRailing(island.transform, new Vector3(-10f, 0.5f, 0f), new Vector3(0.35f, 1.0f, IslandLengthZ), palette.railLeftColor);
            CreateNeonRailing(island.transform, new Vector3(10f, 0.5f, 0f), new Vector3(0.35f, 1.0f, IslandLengthZ), palette.railRightColor);

            return island;
        }

        private static void CreateNeonRailing(Transform parent, Vector3 localPos, Vector3 scale, Color glowCol)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "NeonRailing";
            rail.transform.SetParent(parent, false);
            rail.transform.localPosition = localPos;
            rail.transform.localScale = scale;

            Material glowMat = CreateUnlitGlowMaterial("Mat_NeonRailing", glowCol);
            rail.GetComponent<Renderer>().sharedMaterial = glowMat;
        }

        private static SimpleCheckpoint CreateIslandCheckpoint(GameObject island, int cpIndex)
        {
            GameObject cpGO = new GameObject($"Checkpoint_{cpIndex}");
            cpGO.transform.SetParent(island.transform, false);
            cpGO.transform.localPosition = Vector3.zero;
            cpGO.transform.localScale = Vector3.one;

            BoxCollider col = cpGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(18f, 3f, IslandLengthZ * 0.8f);

            GameObject sp1 = new GameObject("Spawn_P1");
            sp1.transform.SetParent(cpGO.transform, false);
            sp1.transform.localPosition = new Vector3(BridgeAX, 0.2f, 0f);

            GameObject sp2 = new GameObject("Spawn_P2");
            sp2.transform.SetParent(cpGO.transform, false);
            sp2.transform.localPosition = new Vector3(BridgeBX, 0.2f, 0f);

            SimpleCheckpoint cp = cpGO.AddComponent<SimpleCheckpoint>();
            SerializedObject so = new SerializedObject(cp);
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1.transform;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2.transform;
            so.FindProperty("checkpointIndex").intValue = cpIndex;
            so.FindProperty("isInitialCheckpoint").boolValue = (cpIndex == 0);
            so.FindProperty("requireBothPlayers").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            return cp;
        }

        private static void SetupStudyMonumentAndUI(GameObject startPlatform)
        {
            // 1. Buat Pulau Belajar (Study Island) di belakang Platform 0
            Vector3 startPos = startPlatform.transform.position;
            Vector3 studyIslandPos = new Vector3(0f, 0f, -13.0f);

            GameObject studyIsland = new GameObject("Study_Island");
            studyIsland.transform.position = studyIslandPos;

            GameObject studyFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            studyFloor.name = "Study_Island_Floor";
            studyFloor.transform.SetParent(studyIsland.transform, false);
            studyFloor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            studyFloor.transform.localScale = new Vector3(10.0f, 1.0f, 9.0f);

            Material studyFloorMat = CreateLitColorMaterial("Mat_StudyIsland_Floor", new Color(0.16f, 0.12f, 0.35f), 0.20f, 0.0f, new Vector2(6f, 6f)); // Royal Indigo
            studyFloor.GetComponent<Renderer>().sharedMaterial = studyFloorMat;

            // Railing keliling Pulau Belajar (Emas Mewah)
            Color goldRail = new Color(1.0f, 0.82f, 0.1f);
            CreateNeonRailing(studyIsland.transform, new Vector3(-5.0f, 0.5f, 0f), new Vector3(0.3f, 1.0f, 9.0f), goldRail); // Kiri
            CreateNeonRailing(studyIsland.transform, new Vector3(5.0f, 0.5f, 0f), new Vector3(0.3f, 1.0f, 9.0f), goldRail);  // Kanan
            CreateNeonRailing(studyIsland.transform, new Vector3(0f, 0.5f, -4.5f), new Vector3(10.0f, 1.0f, 0.3f), goldRail); // Belakang
            CreateNeonRailing(studyIsland.transform, new Vector3(-3.5f, 0.5f, 4.5f), new Vector3(3.0f, 1.0f, 0.3f), goldRail);
            CreateNeonRailing(studyIsland.transform, new Vector3(3.5f, 0.5f, 4.5f), new Vector3(3.0f, 1.0f, 0.3f), goldRail);

            // 2. Buat Jembatan Penghubung (Walkway) antara Platform 0 dan Pulau Belajar
            Vector3 walkwayPos = new Vector3(0f, -0.4f, -6.75f);
            GameObject walkway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkway.name = "Walkway_To_StudyIsland";
            walkway.transform.position = walkwayPos;
            walkway.transform.localScale = new Vector3(3.8f, 0.8f, 4.0f);

            Material walkwayMat = CreateLitColorMaterial("Mat_Walkway_Floor", new Color(0.22f, 0.28f, 0.42f), 0.20f, 0.0f, new Vector2(3f, 3f));
            walkway.GetComponent<Renderer>().sharedMaterial = walkwayMat;

            CreateNeonRailing(walkway.transform, new Vector3(-1.9f, 0.9f, 0f), new Vector3(0.25f, 1.0f, 4.0f), goldRail);
            CreateNeonRailing(walkway.transform, new Vector3(1.9f, 0.9f, 0f), new Vector3(0.25f, 1.0f, 4.0f), goldRail);

            // 3. Tugu Monumen Geometri (Seukuran Karakter: total tinggi ~1.45m)
            GameObject monument = new GameObject("Tugu_Monumen_Geometri");
            monument.transform.SetParent(studyIsland.transform, false);
            monument.transform.localPosition = new Vector3(0f, 0f, -2.5f);

            // Pedestal Bertingkat Kompak
            GameObject pedTier1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedTier1.name = "Pedestal_Tier1";
            pedTier1.transform.SetParent(monument.transform, false);
            pedTier1.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            pedTier1.transform.localScale = new Vector3(0.90f, 0.15f, 0.90f);
            pedTier1.GetComponent<Renderer>().sharedMaterial = CreateLitColorMaterial("Mat_Mon_DarkSlate", new Color(0.12f, 0.14f, 0.18f), 0.20f, 0.0f, new Vector2(2f, 2f));

            GameObject pedTier2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedTier2.name = "Pedestal_Tier2";
            pedTier2.transform.SetParent(monument.transform, false);
            pedTier2.transform.localPosition = new Vector3(0f, 0.21f, 0f);
            pedTier2.transform.localScale = new Vector3(0.65f, 0.12f, 0.65f);
            pedTier2.GetComponent<Renderer>().sharedMaterial = CreateLitColorMaterial("Mat_Mon_GoldTrim", new Color(0.85f, 0.7f, 0.15f), 0.25f, 0.10f, new Vector2(2f, 2f));

            // Pilar Obelisk Seukuran Badan Karakter (~0.9m)
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "Obelisk_Column";
            pillar.transform.SetParent(monument.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            pillar.transform.localScale = new Vector3(0.35f, 0.90f, 0.35f);
            pillar.GetComponent<Renderer>().sharedMaterial = CreateLitColorMaterial("Mat_Mon_ObeliskPillar", new Color(0.08f, 0.1f, 0.15f), 0.20f, 0.0f, new Vector2(2f, 3f));

            // Garis Neon Inlay
            CreateNeonRailing(pillar.transform, new Vector3(0f, 0f, 0.18f), new Vector3(0.06f, 0.85f, 0.02f), new Color(0.1f, 0.95f, 1.0f));

            // Kristal Berlian Mengambang di Puncak (Y = 1.35m, sejajar mata karakter)
            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "Hovering_Geometry_Crystal";
            crystal.transform.SetParent(monument.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            crystal.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            crystal.GetComponent<Renderer>().sharedMaterial = CreateUnlitGlowMaterial("Mat_Mon_CrystalGlow", new Color(0.2f, 0.95f, 1.0f));

            // Plakat Teks 3D di Obelisk (Y = 0.95m)
            GameObject plaqueGO = new GameObject("Plaque_Text", typeof(TextMeshPro));
            plaqueGO.transform.SetParent(monument.transform, false);
            plaqueGO.transform.localPosition = new Vector3(0f, 0.95f, 0.20f);
            TextMeshPro plaqueTmp = plaqueGO.GetComponent<TextMeshPro>();
            plaqueTmp.text = "MONUMEN GEOMETRI\n<size=70%>Injak Tombol di Depan</size>";
            plaqueTmp.fontSize = 1.8f;
            plaqueTmp.alignment = TextAlignmentOptions.Center;
            plaqueTmp.color = Color.white;

            var monumentComp = monument.AddComponent<GeometryStudyMonument>();

            // 4. Tombol Slam Seukuran Karakter (Diameter Cap 0.65m, Rim 0.85m)
            GameObject slamBtnGO = new GameObject("SlamButton_StudyMonument");
            slamBtnGO.tag = "SlamButton";
            slamBtnGO.transform.SetParent(studyIsland.transform, false);
            slamBtnGO.transform.localPosition = new Vector3(0f, 0f, 0.5f); // 3m di depan tugu (pada lantai z=-12.5)

            // Base Rim Frame Tombol
            GameObject btnBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btnBase.name = "ButtonBase_Frame";
            btnBase.transform.SetParent(slamBtnGO.transform, false);
            btnBase.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            btnBase.transform.localScale = new Vector3(0.85f, 0.06f, 0.85f);
            btnBase.GetComponent<Renderer>().sharedMaterial = CreateLitColorMaterial("Mat_SlamBtn_Base", new Color(0.2f, 0.22f, 0.28f), 0.20f, 0.0f, new Vector2(2f, 2f));

            // Cap Tombol Bergerak
            GameObject btnCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            btnCap.name = "ButtonVisual_Cap";
            btnCap.transform.SetParent(slamBtnGO.transform, false);
            btnCap.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            btnCap.transform.localScale = new Vector3(0.65f, 0.10f, 0.65f);
            Material capMat = CreateLitColorMaterial("Mat_SlamBtn_Cap", new Color(1.0f, 0.70f, 0.0f), 0.20f, 0.0f, new Vector2(2f, 2f));
            btnCap.GetComponent<Renderer>().sharedMaterial = capMat;

            // Trigger BoxCollider presisi
            BoxCollider slamCol = slamBtnGO.AddComponent<BoxCollider>();
            slamCol.isTrigger = true;
            slamCol.center = new Vector3(0f, 0.18f, 0f);
            slamCol.size = new Vector3(0.70f, 0.35f, 0.70f);

            SlamButton slamBtn = slamBtnGO.AddComponent<SlamButton>();
            SerializedObject slamSO = new SerializedObject(slamBtn);
            slamSO.FindProperty("buttonVisual").objectReferenceValue = btnCap.transform;
            slamSO.FindProperty("pressDepth").floatValue = 0.06f;
            slamSO.FindProperty("autoReset").boolValue = true;
            slamSO.FindProperty("resetDelay").floatValue = 2.0f;
            slamSO.FindProperty("allowStepActivation").boolValue = false; // Wajib di-Ground Slam!
            slamSO.ApplyModifiedPropertiesWithoutUndo();

            monumentComp.LinkedButton = slamBtn;

            // 5. GUI Canvas Ensiklopedia Studi Geometri
            CreateStudyGuideUICanvas();
        }

        private static void CreateStudyGuideUICanvas()
        {
            GameObject canvasGO = new GameObject("StudyGuideCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            // Panel Root
            GameObject panelRoot = new GameObject("StudyGuidePanel");
            panelRoot.transform.SetParent(canvasGO.transform, false);
            RectTransform rootRect = panelRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.12f, 0.08f);
            rootRect.anchorMax = new Vector2(0.88f, 0.92f);
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            Image bg = panelRoot.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.06f, 0.12f, 0.95f);
            CanvasGroup cg = panelRoot.AddComponent<CanvasGroup>();

            // Header Title
            GameObject titleGO = new GameObject("TitleText", typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(panelRoot.transform, false);
            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.05f, 0.88f);
            titleRect.anchorMax = new Vector2(0.95f, 0.98f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            TextMeshProUGUI titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
            titleTMP.text = "ENSIKLOPEDIA GEOMETRI MATEMATIKA (17 BANGUN DATAR)";
            titleTMP.fontSize = 26;
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.color = new Color(0.1f, 0.95f, 1.0f);

            // Content Card
            GameObject cardGO = new GameObject("CardContainer");
            cardGO.transform.SetParent(panelRoot.transform, false);
            RectTransform cardRect = cardGO.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.05f, 0.14f);
            cardRect.anchorMax = new Vector2(0.95f, 0.78f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            Image cardBg = cardGO.AddComponent<Image>();
            cardBg.color = new Color(0.08f, 0.12f, 0.22f, 0.92f);

            // Shape Name
            GameObject shapeNameGO = new GameObject("ShapeName", typeof(TextMeshProUGUI));
            shapeNameGO.transform.SetParent(cardGO.transform, false);
            RectTransform nameRect = shapeNameGO.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.05f, 0.78f);
            nameRect.anchorMax = new Vector2(0.95f, 0.96f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            TextMeshProUGUI nameTMP = shapeNameGO.GetComponent<TextMeshProUGUI>();
            nameTMP.text = "Nama Bangun Datar";
            nameTMP.fontSize = 32;
            nameTMP.alignment = TextAlignmentOptions.Left;
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = Color.white;

            // Details Text
            GameObject descGO = new GameObject("ShapeDescription", typeof(TextMeshProUGUI));
            descGO.transform.SetParent(cardGO.transform, false);
            RectTransform descRect = descGO.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0.05f, 0.05f);
            descRect.anchorMax = new Vector2(0.95f, 0.75f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            TextMeshProUGUI descTMP = descGO.GetComponent<TextMeshProUGUI>();
            descTMP.text = "Ciri-ciri dan rumus matematis geometri.";
            descTMP.fontSize = 20;
            descTMP.alignment = TextAlignmentOptions.TopLeft;
            descTMP.color = new Color(0.9f, 0.9f, 0.95f);

            // Close Button
            GameObject closeBtnGO = new GameObject("CloseButton", typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(panelRoot.transform, false);
            RectTransform closeRect = closeBtnGO.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.38f, 0.02f);
            closeRect.anchorMax = new Vector2(0.62f, 0.10f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;
            closeBtnGO.GetComponent<Image>().color = new Color(0.9f, 0.15f, 0.3f);
            Button closeBtn = closeBtnGO.GetComponent<Button>();

            GameObject closeLabelGO = new GameObject("Label", typeof(TextMeshProUGUI));
            closeLabelGO.transform.SetParent(closeBtnGO.transform, false);
            RectTransform clRect = closeLabelGO.GetComponent<RectTransform>();
            clRect.anchorMin = Vector2.zero;
            clRect.anchorMax = Vector2.one;
            clRect.offsetMin = Vector2.zero;
            clRect.offsetMax = Vector2.zero;
            TextMeshProUGUI clTMP = closeLabelGO.GetComponent<TextMeshProUGUI>();
            clTMP.text = "<b>[ESC] TUTUP</b>";
            clTMP.fontSize = 18;
            clTMP.alignment = TextAlignmentOptions.Center;
            clTMP.color = Color.white;

            var studyUI = canvasGO.AddComponent<GeometryStudyGuideUI>();
            SerializedObject so = new SerializedObject(studyUI);
            var pCanvas = so.FindProperty("canvas");
            if (pCanvas != null) pCanvas.objectReferenceValue = canvas;
            var pCg = so.FindProperty("canvasGroup");
            if (pCg != null) pCg.objectReferenceValue = cg;
            var pMain = so.FindProperty("mainPanel");
            if (pMain != null) pMain.objectReferenceValue = panelRoot;
            var pCloseLbl = so.FindProperty("closeButtonLabel");
            if (pCloseLbl != null) pCloseLbl.objectReferenceValue = clTMP;
            var pName = so.FindProperty("shapeTitleText");
            if (pName != null) pName.objectReferenceValue = nameTMP;
            var pDesc = so.FindProperty("shapePropertiesText");
            if (pDesc != null) pDesc.objectReferenceValue = descTMP;
            var pClose = so.FindProperty("closeButton");
            if (pClose != null) pClose.objectReferenceValue = closeBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panelRoot.SetActive(false);
        }

        private static void BuildParallelBridges(List<Vector3> islands, List<GlassBridgeTile> outTilesA, List<GlassBridgeTile> outTilesB)
        {
            GameObject bridgesRoot = new GameObject("SquidGame_GlassBridges");

            // 4 Palet Warna Kaca Sesuai Desain Pengguna (#89F336, #38A711, #F23598, #A835F2)
            Material matLime = CreateLitColorMaterial("Mat_Glass_Lime", new Color(0.537f, 0.953f, 0.212f, 0.78f), 0.25f, 0.0f, new Vector2(2f, 2f));
            Material matEmerald = CreateLitColorMaterial("Mat_Glass_Emerald", new Color(0.220f, 0.655f, 0.067f, 0.78f), 0.25f, 0.0f, new Vector2(2f, 2f));
            Material matPink = CreateLitColorMaterial("Mat_Glass_Pink", new Color(0.949f, 0.208f, 0.596f, 0.78f), 0.25f, 0.0f, new Vector2(2f, 2f));
            Material matPurple = CreateLitColorMaterial("Mat_Glass_Purple", new Color(0.659f, 0.208f, 0.949f, 0.78f), 0.25f, 0.0f, new Vector2(2f, 2f));
            Material[] glassPalette = new Material[] { matLime, matEmerald, matPink, matPurple };

            Color bridgeRailPink = new Color(0.95f, 0.15f, 0.55f); // Squid Game Hot Pink
            Color bridgeRailCyan = new Color(0.1f, 0.95f, 1.0f);   // Electric White-Cyan

            int globalStep = 0;

            for (int phase = 0; phase < GlassBridgeManager.TotalPhases; phase++)
            {
                Vector3 currentIsland = islands[phase];
                float bridgeStartZ = currentIsland.z + (IslandLengthZ * 0.5f) + (StepSpacingZ * 0.5f);
                float totalSpanZ = GlassBridgeManager.StepsPerPhase * StepSpacingZ;
                float bridgeCenterZ = currentIsland.z + (IslandLengthZ * 0.5f) + (totalSpanZ * 0.5f);

                // Rel Neon Samping & Pembatas Tengah (Aksen Khas Squid Game Glass Bridge)
                // Bridge A (Poly): X = -4.6m, batas luar X = -6.75m, batas dalam X = -2.45m
                CreateNeonRailing(bridgesRoot.transform, new Vector3(BridgeAX - 2.15f, 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, totalSpanZ), bridgeRailPink);
                CreateNeonRailing(bridgesRoot.transform, new Vector3(BridgeAX + 2.15f, 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, totalSpanZ), bridgeRailCyan);

                // Bridge B (Olly): X = +4.6m, batas dalam X = +2.45m, batas luar X = +6.75m
                CreateNeonRailing(bridgesRoot.transform, new Vector3(BridgeBX - 2.15f, 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, totalSpanZ), bridgeRailCyan);
                CreateNeonRailing(bridgesRoot.transform, new Vector3(BridgeBX + 2.15f, 0.12f, bridgeCenterZ), new Vector3(0.12f, 0.24f, totalSpanZ), bridgeRailPink);

                for (int s = 0; s < GlassBridgeManager.StepsPerPhase; s++)
                {
                    float stepZ = bridgeStartZ + (s * StepSpacingZ);

                    // Buat 3 ubin jalur untuk Jembatan A (Poly) dengan palet warna mosaik
                    CreateStepTiles(bridgesRoot.transform, 0, globalStep, BridgeAX, stepZ, glassPalette, outTilesA);

                    // Buat 3 ubin jalur untuk Jembatan B (Olly) dengan palet warna mosaik
                    CreateStepTiles(bridgesRoot.transform, 1, globalStep, BridgeBX, stepZ, glassPalette, outTilesB);

                    globalStep++;
                }
            }
        }

        private static void CreateStepTiles(Transform parent, int bridgeId, int stepIndex, float centerX, float z, Material[] glassPalette, List<GlassBridgeTile> outList)
        {
            GameObject stepGroup = new GameObject($"Step_{stepIndex:D2}_Bridge_{bridgeId}");
            stepGroup.transform.SetParent(parent, false);

            for (int lane = 0; lane < 3; lane++)
            {
                float x = centerX + ((lane - 1) * LaneOffset);
                GameObject tileGO = new GameObject($"Tile_Step{stepIndex}_Lane{lane}");
                tileGO.transform.SetParent(stepGroup.transform, false);
                tileGO.transform.position = new Vector3(x, 0f, z);
                tileGO.transform.localScale = Vector3.one;

                // Pelat Kaca Utama Warna-Warni Mosaik
                Material tileMat = (glassPalette != null && glassPalette.Length > 0) ? glassPalette[(stepIndex + lane) % glassPalette.Length] : null;

                GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "GlassPlate";
                plate.transform.SetParent(tileGO.transform, false);
                plate.transform.localPosition = Vector3.zero;
                plate.transform.localScale = new Vector3(TileWidthX, 0.12f, TileLengthZ);
                if (tileMat != null) plate.GetComponent<Renderer>().sharedMaterial = tileMat;

                // Bersihkan collider primitif bawaan dari plate agar BoxCollider hanya ada di root
                Collider plateCol = plate.GetComponent<Collider>();
                if (plateCol != null) UnityEngine.Object.DestroyImmediate(plateCol);

                // 1. Solid BoxCollider untuk menahan fisik pemain agar tidak tembus
                BoxCollider boxCol = tileGO.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(TileWidthX, 0.12f, TileLengthZ);
                boxCol.center = Vector3.zero;

                // 2. Trigger BoxCollider di atas permukaan kaca untuk deteksi injakan seketika
                BoxCollider triggerCol = tileGO.AddComponent<BoxCollider>();
                triggerCol.isTrigger = true;
                triggerCol.size = new Vector3(TileWidthX - 0.05f, 0.14f, TileLengthZ - 0.05f);
                triggerCol.center = new Vector3(0f, 0.08f, 0f);

                var visual = tileGO.AddComponent<ShapeTileVisual>();
                var tile = tileGO.AddComponent<GlassBridgeTile>();
                tile.SetIdentity(bridgeId, stepIndex, lane);

                // Teks Petunjuk TextMeshPro 3D di atas permukaan kaca (Y = 0.072m)
                GameObject hintGO = new GameObject("HintText", typeof(TextMeshPro));
                hintGO.transform.SetParent(tileGO.transform, false);
                hintGO.transform.localPosition = new Vector3(0f, 0.072f, 0f);
                hintGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                hintGO.transform.localScale = Vector3.one;

                RectTransform hintRt = hintGO.GetComponent<RectTransform>();
                hintRt.sizeDelta = new Vector2(1.25f, 1.45f);

                TextMeshPro tmp = hintGO.GetComponent<TextMeshPro>();
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 0.35f;
                tmp.fontSizeMax = 1.4f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.margin = new Vector4(0.04f, 0.04f, 0.04f, 0.04f);
                tmp.color = Color.white;
                tmp.outlineColor = new Color32(10, 15, 25, 255);
                tmp.outlineWidth = 0.25f;
                tmp.text = "";
                hintGO.SetActive(false);

                SerializedObject tileSo = new SerializedObject(tile);
                tileSo.FindProperty("bridgeId").intValue = bridgeId;
                tileSo.FindProperty("stepIndex").intValue = stepIndex;
                tileSo.FindProperty("laneIndex").intValue = lane;
                tileSo.FindProperty("glassRenderer").objectReferenceValue = plate.GetComponent<Renderer>();
                tileSo.FindProperty("tileCollider").objectReferenceValue = boxCol;
                tileSo.FindProperty("shapeVisual").objectReferenceValue = visual;
                tileSo.FindProperty("hintTileText").objectReferenceValue = tmp;
                tileSo.FindProperty("initialMaterial").objectReferenceValue = tileMat;
                tileSo.ApplyModifiedPropertiesWithoutUndo();

                outList.Add(tile);
            }
        }

        [MenuItem("Tools/Poly & Olly/Update Tile Dimensions in Scene")]
        public static void UpdateTileDimensionsInScene()
        {
            var tiles = UnityEngine.Object.FindObjectsByType<GlassBridgeTile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (tiles == null || tiles.Length == 0)
            {
                Debug.LogWarning("[Chapter1RevisiBuilder] Tidak ada GlassBridgeTile ditemukan di scene.");
                return;
            }

            int count = 0;
            foreach (var tile in tiles)
            {
                // Update posisi X ubin sesuai LaneOffset baru (1.50m)
                float centerX = (tile.BridgeId == 0) ? BridgeAX : BridgeBX;
                Vector3 curPos = tile.transform.position;
                float newX = centerX + ((tile.LaneIndex - 1) * LaneOffset);
                tile.transform.position = new Vector3(newX, curPos.y, curPos.z);

                // Update GlassPlate mesh
                var plate = tile.transform.Find("GlassPlate");
                if (plate != null)
                {
                    plate.localScale = new Vector3(TileWidthX, 0.12f, TileLengthZ);
                }

                // Update BoxColliders
                var boxCols = tile.GetComponents<BoxCollider>();
                foreach (var col in boxCols)
                {
                    if (col.isTrigger)
                    {
                        col.size = new Vector3(TileWidthX - 0.05f, 0.14f, TileLengthZ - 0.05f);
                        col.center = new Vector3(0f, 0.08f, 0f);
                    }
                    else
                    {
                        col.size = new Vector3(TileWidthX, 0.12f, TileLengthZ);
                        col.center = Vector3.zero;
                    }
                }

                // Update HintText rect
                var hintGO = tile.transform.Find("HintText");
                if (hintGO != null)
                {
                    var rt = hintGO.GetComponent<RectTransform>();
                    if (rt != null) rt.sizeDelta = new Vector2(1.25f, 1.45f);
                    var tmp = hintGO.GetComponent<TextMeshPro>();
                    if (tmp != null)
                    {
                        tmp.fontSizeMin = 0.35f;
                        tmp.fontSizeMax = 1.4f;
                    }
                }

                EditorUtility.SetDirty(tile);
                count++;
            }

            // Update Railing posisi jika ada
            var bridgesRoot = GameObject.Find("SquidGame_GlassBridges");
            if (bridgesRoot != null)
            {
                var railings = bridgesRoot.GetComponentsInChildren<Transform>();
                foreach (var r in railings)
                {
                    if (r.name.Contains("NeonRailing"))
                    {
                        Vector3 pos = r.position;
                        if (pos.x < -4.0f)
                        {
                            if (pos.x < -4.6f) r.position = new Vector3(BridgeAX - 2.15f, pos.y, pos.z);
                            else r.position = new Vector3(BridgeAX + 2.15f, pos.y, pos.z);
                        }
                        else if (pos.x > 4.0f)
                        {
                            if (pos.x < 4.6f) r.position = new Vector3(BridgeBX - 2.15f, pos.y, pos.z);
                            else r.position = new Vector3(BridgeBX + 2.15f, pos.y, pos.z);
                        }
                    }
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }

            Debug.Log($"<color=green>[Chapter1RevisiBuilder]</color> Berhasil memperlebar & memperpanjang {count} ubin kaca ke {TileWidthX}m x {TileLengthZ}m!");
        }

        private static GameObject CreateVictoryPortal(GameObject finishIsland)
        {
            GameObject portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            portal.name = "VictoryPortal_To_Chapter2";
            portal.transform.SetParent(finishIsland.transform, false);
            portal.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            portal.transform.localScale = new Vector3(3.5f, 0.2f, 3.5f);
            portal.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Material portalMat = CreateUnlitGlowMaterial("Mat_VictoryPortal_Gold", new Color(1.0f, 0.85f, 0.2f));
            portal.GetComponent<Renderer>().sharedMaterial = portalMat;

            BoxCollider trigger = portal.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3.5f, 1.0f, 3.5f);

            SceneTransitionTrigger stt = portal.AddComponent<SceneTransitionTrigger>();
            SerializedObject so = new SerializedObject(stt);
            so.FindProperty("targetSceneName").stringValue = "SC_Chapter2-Revisi";
            so.ApplyModifiedPropertiesWithoutUndo();

            portal.SetActive(false);
            return portal;
        }

        private static Dictionary<Geometry2DShapeType, GameObject> Load17ShapeFbxPrefabs()
        {
            var dict = new Dictionary<Geometry2DShapeType, GameObject>();
            foreach (Geometry2DShapeType shape in (Geometry2DShapeType[])System.Enum.GetValues(typeof(Geometry2DShapeType)))
            {
                string fbxName = GlassBridgeManager.GetFbxNameForShape(shape);
                string fbxPath = $"Assets/Assets/Prefabs/BangunDatar/{fbxName}.fbx";
                GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxPrefab != null)
                {
                    dict[shape] = fbxPrefab;
                }
                else
                {
                    Debug.LogWarning($"<color=orange>[Chapter1RevisiBuilder]</color> FBX tidak ditemukan untuk {shape} di {fbxPath}");
                }
            }
            return dict;
        }

        private static void SetupCharacters(out GameObject polyGO, out GameObject ollyGO, out PolyController polyCtrl, out OllyController ollyCtrl)
        {
            GameObject polyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyPrefabPath);
            GameObject ollyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OllyPrefabPath);

            polyGO = (GameObject)PrefabUtility.InstantiatePrefab(polyPrefab);
            polyGO.name = "Poly";
            polyGO.transform.position = new Vector3(BridgeAX, 0.2f, -1.0f);

            ollyGO = (GameObject)PrefabUtility.InstantiatePrefab(ollyPrefab);
            ollyGO.name = "Olly";
            ollyGO.transform.position = new Vector3(BridgeBX, 0.2f, -1.0f);

            polyCtrl = polyGO.GetComponent<PolyController>();
            ollyCtrl = ollyGO.GetComponent<OllyController>();
        }

        private static void SetupSplitScreen(GameObject polyGO, GameObject ollyGO, PolyController polyCtrl, OllyController ollyCtrl)
        {
            GameObject splitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SplitScreenPrefabPath);
            GameObject splitGO = (GameObject)PrefabUtility.InstantiatePrefab(splitPrefab);
            splitGO.name = "CoopSplitScreen_System";

            var camCtrls = splitGO.GetComponentsInChildren<CameraController>();
            if (camCtrls.Length >= 2)
            {
                SerializedObject soP = new SerializedObject(camCtrls[0]);
                soP.FindProperty("target").objectReferenceValue = polyGO.transform;
                soP.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject soO = new SerializedObject(camCtrls[1]);
                soO.FindProperty("target").objectReferenceValue = ollyGO.transform;
                soO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupUI()
        {
            GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (pausePrefab != null)
            {
                GameObject pauseGO = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab);
                pauseGO.name = "PauseMenuCanvas";
            }

            if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        private static GlassBridgeManager SetupGameManager(
            PolyController polyCtrl,
            OllyController ollyCtrl,
            GameObject polyGO,
            GameObject ollyGO,
            List<GlassBridgeTile> tilesA,
            List<GlassBridgeTile> tilesB,
            List<SimpleCheckpoint> cps,
            GameObject victoryPortal,
            Dictionary<Geometry2DShapeType, GameObject> shapeFbxDict)
        {
            GameObject gm = new GameObject("GameManager");
            CoopInputManager coopInput = gm.AddComponent<CoopInputManager>();
            SerializedObject ciSO = new SerializedObject(coopInput);
            ciSO.FindProperty("polyController").objectReferenceValue = polyCtrl;
            ciSO.FindProperty("polyPlayerInput").objectReferenceValue = polyGO.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            ciSO.FindProperty("ollyController").objectReferenceValue = ollyCtrl;
            ciSO.FindProperty("ollyPlayerInput").objectReferenceValue = ollyGO.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            ciSO.ApplyModifiedPropertiesWithoutUndo();

            gm.AddComponent<PlayerRespawnSystem>();

            GlassBridgeManager bridgeMgr = gm.AddComponent<GlassBridgeManager>();
            bridgeMgr.RegisterTiles(tilesA, tilesB);
            bridgeMgr.SetCheckpoints(cps[0], cps[1], cps[2], cps[3], cps[4]);
            bridgeMgr.SetVictoryPortal(victoryPortal);
            bridgeMgr.RegisterShapePrefabs(shapeFbxDict);
            return bridgeMgr;
        }
    }
}
