using System.Collections.Generic;
using Chapter1.RiverCrossing;
using Chapter4.Catapult;
using Chapter4.SkyAdventure;
using Chapter5.Ending;
using Chapter5.VacuumFinale;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder V2 untuk Chapter 4: "Winding Sky-Islands into the Massive Enterable Grand Sky-Castle"
    /// (~950m jalur berbelok siku 90° ala Chapter 1, 3 babak visual: Alami -> Arena Istana -> Masuk ke Dalam Istana 76x80m!).
    /// 100% Idempoten berbasis Canonical Target Alignment (aman dijalankan berulang kali dari state mana pun).
    /// </summary>
    public static class Chapter4SkyCitadelBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string KitModelsV2 = "Assets/TearawaySkyCitadelKit/Models_V2/";
        private const string KitMats = "Assets/TearawaySkyCitadelKit/Materials/";
        private const string GeneratedRootName = "Ch4_SkyCitadel_Generated";
        private const string PortalArrivalPrefabPath = "Assets/Prefabs/ChapterFlow/Variants/PF_PortalArrival_CloudCitadel_Ch5.prefab";

        // Canonical V2 Island Centers (matches Tools/Blender/build_ch4_sky_citadel_v2.py 1:1!)
        private static readonly Vector3 TargetIsland1 = new Vector3(47.5f, 7.5f, 12.0f);    // Entry/Exit lane X=+42, Y_top=+8
        private static readonly Vector3 TargetIsland2 = new Vector3(-48.0f, 21.5f, 178.0f); // Entry/Exit lane X=-48, Y_top=+22
        private static readonly Vector3 TargetIsland3 = new Vector3(0.0f, 37.5f, 358.0f);   // Grand Forecourt X=0, Y_top=+38
        private static readonly Vector3 TargetIsland4 = new Vector3(-5.5f, 47.5f, 456.0f);  // Shifts GiantTree & Vacuum dead-center to X=0!

        private const float WorldBelowY = -125.0f;

        [MenuItem("Poly & Olly/Chapter 4/Build Winding Sky-Castle V2")]
        public static void BuildMenu()
        {
            BuildInternal(saveScene: true);
        }

        public static void BuildFromBatch()
        {
            BuildInternal(saveScene: true);
        }

        public static string BuildInternal(bool saveScene = true)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            EnsureFolder("Assets/TearawaySkyCitadelKit", "Materials");
            var mats = CreateOrUpdateMaterialPalette();

            var worldRoot = GameObject.Find("Chapter4_World_Root");
            if (worldRoot == null)
            {
                Debug.LogError("[Ch4SkyV2] Chapter4_World_Root tidak ditemukan!");
                return "ERR: no Chapter4_World_Root";
            }

            // 1. Canonical Idempotent Alignment of ALL 4 Existing Puzzle Phases (+ Catapult, Cable, Checkpoints, NPCs, Ending Stage!)
            string alignReport = AlignAllPhasesToCanonicalV2(worldRoot.transform);

            // 2. Crisp Sunlit Skybox, Lighting, Fog, ACES Volume & Camera FarClip
            SetupAtmosphereAndLighting(mats);

            // 3. Clean & Rebuild Generated V2 Geometry, Winding 90° Route, Obstacles & Enterable Castle!
            var oldGen = GameObject.Find(GeneratedRootName);
            if (oldGen != null) Object.DestroyImmediate(oldGen);
            var genRoot = new GameObject(GeneratedRootName);
            Undo.RegisterCreatedObjectUndo(genRoot, "Build Ch4 Winding Sky-Castle V2");

            var legacyWater = FindChildRecursive(worldRoot.transform, "WaterLake_Visual");
            if (legacyWater != null) legacyWater.gameObject.SetActive(false);
            var legacyBridge12 = worldRoot.transform.Find("Bridge_1to2");
            if (legacyBridge12 != null) legacyBridge12.gameObject.SetActive(false);

            // 3a. World Below Emerald Archipelago Vista (1700x1800m at Y=-125)
            InstantiateKit("Ch4V2_WorldBelow_Vista", genRoot.transform, new Vector3(0f, WorldBelowY, 0f), mats, addCollider: false);

            // 3b. ACT 1 — Natural Floating Sky-Highlands (Arrival -> Adv 0 L-Turn -> Phase 1 Sky Farm!)
            BuildAct1_NaturalSkyHighlands(genRoot.transform, mats);

            // 3c. ACT 2 — Entering Castle Precinct (Grand Castle Entry Gate -> Adv 1 Aqueduct Z-Bend -> Phase 2 -> Adv 2 Clockwork Promenade -> Phase 3 Forecourt!)
            BuildAct2_CastlePrecinctAndPromenade(genRoot.transform, mats);

            // 3d. ACT 3 — Royal Garden -> Giant Tree -> MASSIVE ENTERABLE GRAND SKY-CASTLE + Doors + Reunion Altar!
            BuildAct3_EnterableGrandSkyCastle(genRoot.transform, mats);

            // 3e. Satellite Watchtowers (Act 2 & 3), 3D Waterfalls + Mist + Rainbows, Cloud-Sea Veil, Sky-Birds, Lantern Pools & Sun Shafts
            var isletItems = BuildSatelliteWatchtowers(genRoot.transform, mats);
            BuildSkyWaterfalls(genRoot.transform, mats["waterfall"], mats["waterfall_mist"]);
            var cloudItems = BuildCloudSea(genRoot.transform, mats);
            BuildVolumetricCloudSeaAndRainbows(genRoot.transform, mats, cloudItems);
            var birdItems = BuildSoaringSkyBirds(genRoot.transform, mats["bird_white"]);
            BuildWarmLanternPoolsAndSunMotes(genRoot.transform, mats["lantern_glow"]);
            BuildSunShafts(genRoot.transform, mats["sunshaft"]);

            var living = genRoot.AddComponent<Ch4LivingSkyController>();
            living.Configure(cloudItems, isletItems, birdItems);

            // 4. Wide Tiered SafetyKillZones covering entire X: -120..+120, Z: -170..+645
            RebuildTieredKillZones(genRoot.transform);

            // 5. Apply Idempotent Sky-Castle Theme to all 4 Puzzle Phases, Chalkboards, Keypads, NPCs & Plazas!
            Chapter4CastlePuzzleThemer.ApplyCastleTheme(genRoot.transform, mats);

            // 6. Populate Living Foliage, Hanging Vines, Storytelling Props & 60+ Fluttering Castle/Road Flags!
            string livingSummary = Chapter4FoliageAndFlagsBuilder.BuildAll(genRoot.transform, mats);

            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);

            string summary = $"[Ch4SkyV2] BUILT OK! {alignReport} | islets={isletItems.Count} clouds={cloudItems.Count} | {livingSummary}";
            Debug.Log(summary);
            return summary;
        }

        // =====================================================================
        // 1. CANONICAL IDEMPOTENT PHASE ALIGNMENT (SAFE FROM ANY PRIOR STATE!)
        // =====================================================================
        private static string AlignAllPhasesToCanonicalV2(Transform worldRoot)
        {
            // Phase 1 rigid alignment
            Vector3 d1 = ComputeDelta(worldRoot, "Island_Phase1", TargetIsland1);
            if (d1.sqrMagnitude > 0.0001f)
            {
                ShiftByName(worldRoot, "Island_Phase1", d1);
                ShiftByName(worldRoot, "Stage_Phase_1", d1);
                ShiftByName(worldRoot, "Bridge_1to2_Barrier", d1);
                ShiftByName(worldRoot, "Bridge_1to2", d1);
                ShiftRoot("Checkpoint_0_Start", d1);
                ShiftRoot("NPC_Petani_1", d1);
            }

            // Phase 2 rigid alignment
            Vector3 d2 = ComputeDelta(worldRoot, "Island_Phase2", TargetIsland2);
            if (d2.sqrMagnitude > 0.0001f)
            {
                ShiftByName(worldRoot, "Island_Phase2", d2);
                ShiftByName(worldRoot, "Stage_Phase_2", d2);
                ShiftByName(worldRoot, "Bridge_2to3_EntranceGate", d2);
                ShiftRoot("Checkpoint_1_Phase2", d2);
                ShiftRoot("NPC_Petani_2", d2);
            }

            // Phase 3 rigid alignment
            Vector3 d3 = ComputeDelta(worldRoot, "Island_Phase3", TargetIsland3);
            if (d3.sqrMagnitude > 0.0001f)
            {
                ShiftByName(worldRoot, "Island_Phase3", d3);
                ShiftByName(worldRoot, "Stage_Phase_3", d3);
                ShiftRoot("Checkpoint_2_Phase3", d3);
                ShiftRoot("NPC_Petani_3", d3);
            }

            // Phase 4 + GiantTree rigid alignment (shifts GiantTree & Vacuum dead-center to X = 0.0!)
            Vector3 d4 = ComputeDelta(worldRoot, "Island_Phase4", TargetIsland4);
            if (d4.sqrMagnitude > 0.0001f)
            {
                ShiftByName(worldRoot, "Island_Phase4", d4);
                ShiftByName(worldRoot, "Island_Phase4_GiantTree", d4);
                ShiftByName(worldRoot, "Chalkboard_Phase4", d4);
                ShiftByName(worldRoot, "PaperGrid_Phase4", d4);
                ShiftByName(worldRoot, "Plot_Phase4_CylinderSilo", d4);
                ShiftByName(worldRoot, "Finale_Vacuum_And_GiantTree", d4);
                ShiftRoot("Checkpoint_3_Phase4", d4);
                ShiftRoot("NPC_Surya_4", d4);

                var cable = Object.FindAnyObjectByType<Chapter5VacuumPowerCable>(FindObjectsInactive.Include);
                if (cable != null)
                {
                    var so = new SerializedObject(cable);
                    var wp = so.FindProperty("worldWaypoints");
                    if (wp != null && wp.isArray)
                    {
                        for (int i = 0; i < wp.arraySize; i++)
                            wp.GetArrayElementAtIndex(i).vector3Value += d4;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(cable);
                    }
                }
            }

            // Always enforce canonical Catapult landing onto Royal Garden Courtyard (X=0, Z=441, Y=49.55)!
            var cat = Object.FindAnyObjectByType<CatapultPhaseController>(FindObjectsInactive.Include);
            if (cat != null)
            {
                var so = new SerializedObject(cat);
                var pLand = so.FindProperty("island4LandingWorldPos");
                if (pLand != null) pLand.vector3Value = new Vector3(0.0f, 49.55f, 441.0f);
                var pApex = so.FindProperty("flightApexHeight");
                if (pApex != null) pApex.floatValue = 26.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cat);
            }

            // Enforce Checkpoint_3_Phase4 right at Royal Garden arrival (X=0, Y=48, Z=439.5)
            var cp3 = GameObject.Find("Checkpoint_3_Phase4");
            if (cp3 != null) cp3.transform.position = new Vector3(0.0f, 48.0f, 439.5f);

            // Relocate Finale_EndingCutscene_Stage (GiantStorybook + CamAnchor!) right onto the GRAND REUNION ALTAR INSIDE THE CASTLE!
            var endingStage = FindChildRecursive(worldRoot, "Finale_EndingCutscene_Stage");
            if (endingStage != null)
            {
                endingStage.position = new Vector3(0.0f, 53.6f, 606.0f);
                endingStage.rotation = Quaternion.Euler(0f, 180f, 0f);
                var camAnchor = FindChildRecursive(endingStage, "EndingCutscene_CamAnchor");
                if (camAnchor != null)
                {
                    camAnchor.position = new Vector3(0.0f, 55.8f, 588.5f);
                    camAnchor.LookAt(new Vector3(0.0f, 56.5f, 616.0f));
                }
            }

            // Set TheMissingPagesItem.deferVictoryToCastleAltar = true so taking the final page opens the Giant Castle Doors!
            var pages = Object.FindAnyObjectByType<TheMissingPagesItem>(FindObjectsInactive.Include);
            if (pages != null)
            {
                var so = new SerializedObject(pages);
                var prop = so.FindProperty("deferVictoryToCastleAltar");
                if (prop != null) prop.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pages);
            }

            return $"d1={d1} d2={d2} d3={d3} d4={d4}";
        }

        private static Vector3 ComputeDelta(Transform worldRoot, string islandName, Vector3 target)
        {
            var t = worldRoot.Find(islandName);
            return t != null ? target - t.position : Vector3.zero;
        }

        // =====================================================================
        // 2. MATERIAL PALETTE (Golden-Hour Calibrated + Shimmering Ocean, Mist, Rainbow!)
        // =====================================================================
        private static Dictionary<string, Material> CreateOrUpdateMaterialPalette()
        {
            var dict = new Dictionary<string, Material>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader wfShader = Shader.Find("PolyAndOlly/Ch4_SkyWaterfall");
            Shader skyShader = Shader.Find("PolyAndOlly/DreamyIslandSkybox");
            Shader beamShader = Shader.Find("PolyAndOlly/Ch3_SunShaftBeam");
            Shader oceanShader = Shader.Find("PolyAndOlly/Ch4_SkyOceanVista");
            Shader mistShader = Shader.Find("PolyAndOlly/Ch4_VolumetricCloudMist");
            Shader rainbowShader = Shader.Find("PolyAndOlly/Ch4_SkyRainbow");

            // Warm ivory limestone, richer sunset grass & deep cedar wood for Golden Hour harmony
            dict["stone_light"] = UpsertLit("Mat_Ch4Sky_LimestoneLight", lit, new Color(0.84f, 0.80f, 0.74f), 0.0f, 0.16f);
            dict["stone_mid"]   = UpsertLit("Mat_Ch4Sky_LimestoneMid", lit, new Color(0.54f, 0.54f, 0.57f), 0.0f, 0.18f);
            dict["stone_dark"]  = UpsertLit("Mat_Ch4Sky_SlateDark", lit, new Color(0.28f, 0.30f, 0.39f), 0.06f, 0.24f);
            dict["rock_under"]  = UpsertLit("Mat_Ch4Sky_RockUnderside", lit, new Color(0.32f, 0.31f, 0.38f), 0.0f, 0.12f);
            dict["moss_grass"]  = UpsertLit("Mat_Ch4Sky_MossGrass", lit, new Color(0.29f, 0.52f, 0.21f), 0.0f, 0.12f);
            dict["grass_deep"]  = UpsertLit("Mat_Ch4Sky_GrassDeep", lit, new Color(0.15f, 0.35f, 0.17f), 0.0f, 0.10f);
            dict["roof_slate"]  = UpsertLit("Mat_Ch4Sky_RoofSlateBlue", lit, new Color(0.20f, 0.32f, 0.58f), 0.12f, 0.34f);
            dict["brass_gold"]  = UpsertLit("Mat_Ch4Sky_BrassGold", lit, new Color(0.92f, 0.70f, 0.24f), 0.74f, 0.62f);
            dict["royal_blue"]  = UpsertLit("Mat_Ch4Sky_RoyalBlue", lit, new Color(0.14f, 0.32f, 0.70f), 0.0f, 0.20f);
            // Grand Castle Windows & Rose Window -> BRIGHT WARM CATHEDRAL CANDLELIGHT GLOW (triggers rich golden Bloom!)
            dict["cyan_gem"]    = UpsertLit("Mat_Ch4Sky_CyanGem", lit, new Color(1.0f, 0.90f, 0.60f), 0.05f, 0.55f, new Color(1.0f, 0.78f, 0.34f) * 3.40f);
            dict["lantern_glow"]= UpsertLit("Mat_Ch4Sky_LanternGlow", lit, new Color(1.0f, 0.92f, 0.58f), 0.0f, 0.35f, new Color(1.0f, 0.78f, 0.32f) * 3.30f);
            dict["sand_shore"]  = UpsertLit("Mat_Ch4Sky_SandShore", lit, new Color(0.80f, 0.70f, 0.50f), 0.0f, 0.14f);
            dict["cloud_white"] = UpsertLit("Mat_Ch4Sky_CloudWhite", lit, new Color(0.96f, 0.92f, 0.88f), 0.0f, 0.08f, new Color(0.24f, 0.18f, 0.14f) * 0.25f);
            dict["bird_white"]  = UpsertLit("Mat_Ch4Sky_BirdWhite", lit, new Color(0.98f, 0.95f, 0.90f), 0.0f, 0.15f, new Color(0.35f, 0.28f, 0.20f) * 0.30f);
            dict["wood_cedar"]  = UpsertLit("Mat_Ch4Sky_WoodCedar", lit, new Color(0.39f, 0.23f, 0.13f), 0.0f, 0.22f);
            dict["earth_soil"]  = UpsertLit("Mat_Ch4Sky_EarthSoil", lit, new Color(0.42f, 0.28f, 0.18f), 0.0f, 0.14f);
            dict["birch_bark"]  = UpsertLit("Mat_Ch4Sky_BirchBark", lit, new Color(0.85f, 0.81f, 0.74f), 0.0f, 0.16f);
            dict["flower_warm"] = UpsertLit("Mat_Ch4Sky_FlowerWarm", lit, new Color(0.96f, 0.58f, 0.26f), 0.0f, 0.22f);
            dict["ch1_emerald"] = UpsertLit("Mat_Ch4Sky_Ch1Emerald", lit, new Color(0.14f, 0.68f, 0.34f), 0.0f, 0.22f, new Color(0.08f, 0.36f, 0.18f) * 0.55f);
            dict["ch2_icecyan"] = UpsertLit("Mat_Ch4Sky_Ch2IceCyan", lit, new Color(0.42f, 0.82f, 0.98f), 0.05f, 0.35f, new Color(0.20f, 0.52f, 0.75f) * 0.60f);
            dict["ch3_amber"]   = UpsertLit("Mat_Ch4Sky_Ch3Amber", lit, new Color(0.86f, 0.44f, 0.16f), 0.05f, 0.26f, new Color(0.55f, 0.24f, 0.06f) * 0.55f);

            // Animated Shimmering Sapphire-Teal Ocean with Blazing Golden Sun Path & Invisible Alpha Horizon Melt!
            var oceanMat = LoadOrCreateMat("Mat_Ch4Sky_OceanBlue", oceanShader != null ? oceanShader : lit);
            if (oceanShader != null)
            {
                oceanMat.SetColor("_DeepColor", new Color(0.06f, 0.22f, 0.42f, 1.0f));
                oceanMat.SetColor("_ShallowColor", new Color(0.13f, 0.37f, 0.56f, 1.0f));
                oceanMat.SetColor("_SkyReflectColor", new Color(0.95f, 0.78f, 0.64f, 1.0f));
                oceanMat.SetColor("_HorizonColor", new Color(0.84f, 0.78f, 0.76f, 1.0f));
                oceanMat.SetColor("_SunSpecColor", new Color(1.0f, 0.91f, 0.64f, 1.0f));
                oceanMat.SetFloat("_WaveScale", 0.036f);
                oceanMat.SetFloat("_WaveSpeed", 0.45f);
                oceanMat.SetFloat("_SpecPower", 54.0f);
                oceanMat.SetFloat("_SpecIntensity", 2.65f);
                oceanMat.SetFloat("_FadeStart", 410.0f);
                oceanMat.SetFloat("_FadeEnd", 760.0f);
            }
            EditorUtility.SetDirty(oceanMat);
            dict["ocean_blue"] = oceanMat;

            var wfMat = LoadOrCreateMat("Mat_Ch4Sky_Waterfall", wfShader != null ? wfShader : lit);
            if (wfShader != null)
            {
                wfMat.SetColor("_BaseColor", new Color(0.62f, 0.80f, 0.90f, 0.76f));
                wfMat.SetColor("_FoamColor", new Color(1.0f, 0.97f, 0.90f, 0.96f));
                wfMat.SetColor("_SunTint", new Color(1.0f, 0.84f, 0.54f, 1.0f));
                wfMat.SetFloat("_ScrollSpeed", 1.85f);
                wfMat.SetFloat("_StreakFreq", 6.2f);
                wfMat.SetFloat("_FadeBottom", 0.14f);
            }
            EditorUtility.SetDirty(wfMat);
            dict["waterfall"] = wfMat;

            // Soft Volumetric Cloud-Sea Veil & Waterfall Mist Plumes
            var cloudMistMat = LoadOrCreateMat("Mat_Ch4Sky_CloudMistVeil", mistShader != null ? mistShader : lit);
            if (mistShader != null)
            {
                cloudMistMat.SetColor("_LitColor", new Color(1.0f, 0.93f, 0.84f, 1.0f));
                cloudMistMat.SetColor("_ShadowColor", new Color(0.74f, 0.68f, 0.80f, 1.0f));
                cloudMistMat.SetFloat("_Opacity", 0.74f);
                cloudMistMat.SetFloat("_NoiseScale", 2.3f);
                cloudMistMat.SetFloat("_DriftSpeed", 0.028f);
                cloudMistMat.SetFloat("_Softness", 1.75f);
            }
            EditorUtility.SetDirty(cloudMistMat);
            dict["cloud_mist"] = cloudMistMat;

            var wfMistMat = LoadOrCreateMat("Mat_Ch4Sky_WaterfallMist", mistShader != null ? mistShader : lit);
            if (mistShader != null)
            {
                wfMistMat.SetColor("_LitColor", new Color(1.0f, 0.97f, 0.92f, 1.0f));
                wfMistMat.SetColor("_ShadowColor", new Color(0.84f, 0.88f, 0.95f, 1.0f));
                wfMistMat.SetFloat("_Opacity", 0.78f);
                wfMistMat.SetFloat("_NoiseScale", 3.1f);
                wfMistMat.SetFloat("_DriftSpeed", 0.09f);
                wfMistMat.SetFloat("_Softness", 1.65f);
            }
            EditorUtility.SetDirty(wfMistMat);
            dict["waterfall_mist"] = wfMistMat;

            var rainbowMat = LoadOrCreateMat("Mat_Ch4Sky_Rainbow", rainbowShader != null ? rainbowShader : lit);
            if (rainbowShader != null)
            {
                rainbowMat.SetFloat("_Intensity", 0.34f);
                rainbowMat.SetFloat("_InnerRadius", 0.68f);
                rainbowMat.SetFloat("_OuterRadius", 0.94f);
            }
            EditorUtility.SetDirty(rainbowMat);
            dict["rainbow"] = rainbowMat;

            // Golden-Hour Blue-to-Rose-Gold Skybox (crisp periwinkle azure upper sky vs warm golden sunset beside castle spire!)
            var skyMat = LoadOrCreateMat("Ch4_SkyCitadel_Skybox", skyShader != null ? skyShader : RenderSettings.skybox.shader);
            if (skyShader != null)
            {
                skyMat.SetColor("_ZenithColor", new Color(0.18f, 0.38f, 0.74f));
                skyMat.SetColor("_MidSkyColor", new Color(0.45f, 0.56f, 0.78f));
                skyMat.SetColor("_HorizonUpperColor", new Color(0.95f, 0.76f, 0.64f));
                skyMat.SetColor("_HorizonColor", new Color(1.0f, 0.88f, 0.70f));
                skyMat.SetColor("_NadirColor", new Color(0.82f, 0.77f, 0.76f));
                skyMat.SetColor("_SunColor", new Color(1.0f, 0.95f, 0.76f));
                skyMat.SetFloat("_SunSize", 0.048f);
                skyMat.SetFloat("_SunHaloIntensity", 2.05f);
                skyMat.SetFloat("_HorizonGlowWidth", 0.22f);
                skyMat.SetFloat("_StarIntensity", 0.0f);
                skyMat.SetColor("_CloudTint", new Color(0.68f, 0.60f, 0.70f));
                skyMat.SetFloat("_CloudOpacity", 0.84f);
                skyMat.SetFloat("_NebulaStrength", 0.0f);
            }
            EditorUtility.SetDirty(skyMat);
            dict["skybox"] = skyMat;

            var beamMat = LoadOrCreateMat("Mat_Ch4Sky_SunShaft", beamShader != null ? beamShader : lit);
            if (beamShader != null)
            {
                beamMat.SetColor("_BaseColor", new Color(1.0f, 0.84f, 0.50f, 0.13f));
                beamMat.SetFloat("_Softness", 2.3f);
                beamMat.SetFloat("_NoiseScale", 2.6f);
                beamMat.SetFloat("_ScrollSpeed", 0.06f);
                beamMat.SetFloat("_Strength", 0.58f);
            }
            EditorUtility.SetDirty(beamMat);
            dict["sunshaft"] = beamMat;

            AssetDatabase.SaveAssets();
            return dict;
        }

        // =====================================================================
        // 3. ACT 1 — NATURAL FLOATING SKY-HIGHLANDS (ZERO CASTLE WALLS!)
        // =====================================================================
        private static void BuildAct1_NaturalSkyHighlands(Transform parent, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Act1_NaturalSkyHighlands");
            root.transform.SetParent(parent, false);

            // Arrival Meadow (-38, 0, -130) + Arrival Portal + Spawn Poly & Olly!
            InstantiateKit("Ch4V2_NaturalIsland_Arrival", root.transform, new Vector3(-38f, 0f, -130f), mats, addCollider: true);
            SpawnArrivalPortal(root.transform, new Vector3(-38f, 0f, -139.2f));
            PlacePlayersAt(new Vector3(-40.0f, 0.75f, -133.5f), new Vector3(-36.0f, 0.75f, -133.5f));

            // Natural trees & rocks framing Arrival
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(-49f, 0f, -138f), mats, 1.2f);
            PlaceProp(root.transform, "Ch4V2_SkyBirch_Tree", new Vector3(-27f, 0f, -139f), mats, 1.1f);
            PlaceProp(root.transform, "Ch4V2_SkyBirch_Tree", new Vector3(-49f, 0f, -122f), mats, 1.0f);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(-27f, 0f, -122f), mats, 1.15f);
            PlaceProp(root.transform, "Ch4V2_MossyRock_Cluster", new Vector3(-46f, 0f, -132f), mats, 1.0f);

            // Adv 0 — Natural Sky-Step L-Turn (+Z -> +X -> +Z) with 2x Co-Op Wood Sliding Bridge + 2x SkyPulleyLift (ZERO view blocking!)
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(-38f, 0.0f, -117f), new Vector3(-38f, 0.5f, -93f), mats);
            BuildCoopSlideBridgeAt(root.transform, "Ch4V2_CoopWoodSlideBridge", new Vector3(-38f, 0.5f, -87f), yawDeg: 0f, mats, idx: 1);
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(-38f, 0.5f, -81f), new Vector3(-38f, 1.0f, -64f), mats);

            // Corner C0 (-38, 1.0, -56)
            InstantiateKit("Ch4V2_CornerIsland_Natural", root.transform, new Vector3(-38f, 1.0f, -56f), mats, addCollider: true);
            PlaceProp(root.transform, "Ch4V2_SkyBirch_Tree", new Vector3(-44f, 1.0f, -50f), mats, 1.2f);
            PlaceProp(root.transform, "Ch4V2_MossyRock_Cluster", new Vector3(-44f, 1.0f, -61f), mats, 1.0f);

            // East Leg (+X): SkyPulleyLift #1 (Y: 1.0 -> 4.5, gap 0.15m anti-snag!) -> Mid Hub -> Co-Op Wood Sliding Bridge #2 -> Corner C1
            BuildPulleyLiftAt(root.transform, new Vector3(-26f, 1.0f, -56f), yawDeg: 90f, travelHeight: 3.5f, mats, phase: 0.0f, idx: 1);
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(-21.85f, 4.5f, -56f), new Vector3(-6f, 4.5f, -56f), mats);

            InstantiateKit("Ch4V2_CornerIsland_Natural", root.transform, new Vector3(2f, 4.5f, -56f), mats, addCollider: true);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(2f, 4.5f, -62f), mats, 1.25f);
            BuildCoopSlideBridgeAt(root.transform, "Ch4V2_CoopWoodSlideBridge", new Vector3(16f, 4.5f, -56f), yawDeg: 90f, mats, idx: 2);
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(22f, 4.5f, -56f), new Vector3(34f, 4.5f, -56f), mats);

            // Corner C1 (+42, 4.5, -56) -> North Leg (+Z) -> SkyPulleyLift #2 (Y: 4.5 -> 8.0) -> Phase 1 Sky Farm!
            InstantiateKit("Ch4V2_CornerIsland_Natural", root.transform, new Vector3(42f, 4.5f, -56f), mats, addCollider: true);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(48f, 4.5f, -61f), mats, 1.15f);
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(42f, 4.5f, -48f), new Vector3(42f, 4.5f, -29.15f), mats);
            BuildPulleyLiftAt(root.transform, new Vector3(42f, 4.5f, -25f), yawDeg: 0f, travelHeight: 3.5f, mats, phase: 1.8f, idx: 2);
            PlaceBridgeSpan("Ch4V2_NaturalBridge_Segment", root.transform, new Vector3(42f, 8.0f, -20.85f), new Vector3(42f, 8.0f, -11f), mats);

            // Phase 1 Natural Floating Underside & Sky Trees (NO castle walls!)
            InstantiateKit("Ch4V2_NaturalIsland_Phase1_Under", root.transform, new Vector3(47.5f, 8.0f, 12.0f), mats, addCollider: false);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(18f, 8f, -6f), mats, 1.2f);
            PlaceProp(root.transform, "Ch4V2_SkyBirch_Tree", new Vector3(18f, 8f, 28f), mats, 1.2f);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(78f, 8f, -6f), mats, 1.25f);
            PlaceProp(root.transform, "Ch4V2_SkyBirch_Tree", new Vector3(78f, 8f, 28f), mats, 1.15f);
            PlaceProp(root.transform, "Ch4V2_SkyPine_Tree", new Vector3(64f, 8f, 30f), mats, 1.1f);

            PlaceGuideMedallions(root.transform, new[]
            {
                new Vector3(-38f, 1.6f, -106f), new Vector3(-38f, 1.8f, -87f), new Vector3(-38f, 2.4f, -56f),
                new Vector3(-26f, 4.2f, -56f),  new Vector3(2f, 6.0f, -56f),   new Vector3(16f, 5.8f, -56f),
                new Vector3(42f, 6.0f, -56f),   new Vector3(42f, 7.6f, -25f),  new Vector3(42f, 9.4f, -16f)
            }, mats["brass_gold"]);
        }

        // =====================================================================
        // 4. ACT 2 — ENTERING CASTLE PRECINCT (PISTONS + DRAWBRIDGES + INTERLOCKING GEARS!)
        // =====================================================================
        private static void BuildAct2_CastlePrecinctAndPromenade(Transform parent, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Act2_CastlePrecinct");
            root.transform.SetParent(parent, false);

            // Adv 1: Bridge off Phase 1 (+42, +35) -> GRAND CASTLE ENTRY GATE at Corner C2 (+42, +68)!
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(42f, 8.0f, 35f), new Vector3(42f, 10.0f, 59f), mats);
            InstantiateKit("Ch4V2_CornerBastion_NE", root.transform, new Vector3(42f, 10.0f, 68f), mats, addCollider: true);
            InstantiateKit("Ch4V2_GrandCastle_EntryGate", root.transform, new Vector3(42f, 10.0f, 60.5f), mats, addCollider: false);

            // West Royal Aqueduct (-X: +33 -> -39, Z=+68) with 2x CastlePistonPusher + Royal Gazebo H1 + Castle Drawbridge #1!
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(33f, 10.0f, 68f), new Vector3(6f, 12.5f, 68f), mats, 1.06f);
            BuildPistonAt(root.transform, new Vector3(24f, 10.8f, 72.8f), pushYawDeg: 90f, mats, phase: 0.0f, idx: 1);  // Pushes South (-Z)
            BuildPistonAt(root.transform, new Vector3(14f, 11.7f, 63.2f), pushYawDeg: -90f, mats, phase: 2.3f, idx: 2); // Pushes North (+Z)

            InstantiateKit("Ch4V2_RoyalGazebo_Hub", root.transform, new Vector3(-3f, 12.5f, 68f), mats, addCollider: true);
            BuildCoopSlideBridgeAt(root.transform, "Ch4V2_CoopCastleSlideBridge", new Vector3(-18f, 12.5f, 68f), yawDeg: -90f, mats, idx: 3);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-24f, 12.5f, 68f), new Vector3(-26.8f, 12.5f, 68f), mats, 1.06f);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-26.8f, 12.5f, 68f), new Vector3(-39f, 15.0f, 68f), mats, 1.06f);

            // Corner Bastion C3 (-48, 15.0, 68) -> North Castle Viaduct (+Z: 77 -> 155) with 2x CastlePistonPusher + Co-Op Castle Sliding Bridge #4!
            InstantiateKit("Ch4V2_CornerBastion_SW", root.transform, new Vector3(-48f, 15.0f, 68f), mats, addCollider: true);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-48f, 15.0f, 77f), new Vector3(-48f, 18.0f, 103.2f), mats, 1.06f);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-48f, 18.0f, 103.2f), new Vector3(-48f, 18.0f, 106f), mats, 1.06f);
            BuildPistonAt(root.transform, new Vector3(-43.2f, 16.0f, 87f), pushYawDeg: 180f, mats, phase: 0.4f, idx: 3); // Pushes West (-X)
            BuildPistonAt(root.transform, new Vector3(-52.8f, 17.0f, 97f), pushYawDeg: 0f, mats, phase: 2.7f, idx: 4);   // Pushes East (+X)
            BuildCoopSlideBridgeAt(root.transform, "Ch4V2_CoopCastleSlideBridge", new Vector3(-48f, 18.0f, 112f), yawDeg: 0f, mats, idx: 4);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-48f, 18.0f, 118f), new Vector3(-48f, 18.0f, 120.8f), mats, 1.06f);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-48f, 18.0f, 120.8f), new Vector3(-48f, 22.0f, 155f), mats, 1.06f);

            // Phase 2 Outer Castle Courtyard Underside (-48, 22.0, 178)
            InstantiateKit("Ch4V2_CastleIsland_Phase2_Under", root.transform, new Vector3(-48f, 22.0f, 178f), mats, addCollider: false);

            // Adv 2 — Smooth Sloped Approach -> FLAT Y=28m 4x Interlocking Clockwork Gears (gap 0.8..1.8m!) -> Curtain Wall!
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(-48f, 22.0f, 214f), new Vector3(-48f, 28.0f, 243f), mats);
            InstantiateKit("Ch4V2_CornerBastion_NW", root.transform, new Vector3(-48f, 28.0f, 252f), mats, addCollider: true);

            // FLAT East Clockwork Promenade (ALL at Y=28.0m, dY=0.0m, gap <= 1.8m -> 100% Olly-friendly!)
            BuildGearDiskAt(root.transform, new Vector3(-31.2f, 28.0f, 252f), degPerSec: 20f, mats, 1);
            BuildGearDiskAt(root.transform, new Vector3(-17.0f, 28.0f, 252f), degPerSec: -22f, mats, 2);
            InstantiateKit("Ch4V2_RoyalGazebo_Hub", root.transform, new Vector3(0f, 28.0f, 252f), mats, addCollider: true);
            BuildGearDiskAt(root.transform, new Vector3(16.4f, 28.0f, 252f), degPerSec: 22f, mats, 3);
            BuildGearDiskAt(root.transform, new Vector3(30.0f, 28.0f, 252f), degPerSec: -24f, mats, 4);
            InstantiateKit("Ch4V2_CornerBastion_SE", root.transform, new Vector3(46f, 28.0f, 252f), mats, addCollider: true);

            // Curtain Wall North -> C6 -> West Curtain Wall -> Turn Plaza C7 -> Phase 3 (with 2x CastlePistonPusher!)
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(46f, 28.0f, 261f), new Vector3(46f, 33.0f, 297f), mats);
            BuildPistonAt(root.transform, new Vector3(50.8f, 30.5f, 279f), pushYawDeg: 180f, mats, phase: 0.6f, idx: 5); // Pushes West (-X)
            InstantiateKit("Ch4V2_CornerBastion_C6", root.transform, new Vector3(46f, 33.0f, 306f), mats, addCollider: true);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(37f, 33.0f, 306f), new Vector3(9f, 36.5f, 306f), mats);
            BuildPistonAt(root.transform, new Vector3(23f, 34.7f, 310.8f), pushYawDeg: 90f, mats, phase: 2.0f, idx: 6); // Pushes South (-Z)
            InstantiateKit("Ch4V2_CornerBastion_C7", root.transform, new Vector3(0f, 36.5f, 306f), mats, addCollider: true);
            PlaceBridgeSpan("Ch4V2_CastleBridge_Segment", root.transform, new Vector3(0f, 36.5f, 315f), new Vector3(0f, 38.0f, 330f), mats);

            // Phase 3 Grand Castle Forecourt Underside (0, 38.0, 358)
            InstantiateKit("Ch4V2_CastleIsland_Phase3_Under", root.transform, new Vector3(0f, 38.0f, 358f), mats, addCollider: false);

            // Royal Lanterns & Banners along castle bridges
            PlaceProp(root.transform, "Ch4V2_SkyBanner_RoyalBlue", new Vector3(37f, 9.2f, 47f), mats, 1.0f, 90f);
            PlaceProp(root.transform, "Ch4V2_SkyBanner_RoyalBlue", new Vector3(47f, 9.2f, 47f), mats, 1.0f, -90f);
            PlaceProp(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(-43.5f, 19.6f, 134f), mats, 1.0f);
            PlaceProp(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(-52.5f, 19.6f, 134f), mats, 1.0f);
            PlaceProp(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(41.5f, 29.6f, 270f), mats, 1.0f);
            PlaceProp(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(50.5f, 29.6f, 270f), mats, 1.0f);

            PlaceGuideMedallions(root.transform, new[]
            {
                new Vector3(42f, 11.4f, 54f),   new Vector3(19f, 12.6f, 68f),   new Vector3(-3f, 14.0f, 68f),
                new Vector3(-18f, 13.8f, 68f),  new Vector3(-48f, 17.8f, 92f),  new Vector3(-48f, 19.4f, 112f),
                new Vector3(-48f, 26.2f, 229f), new Vector3(-31.2f, 29.4f, 252f), new Vector3(-17.0f, 29.4f, 252f),
                new Vector3(0f, 29.4f, 252f),   new Vector3(16.4f, 29.4f, 252f),  new Vector3(30.0f, 29.4f, 252f),
                new Vector3(46f, 31.8f, 279f),  new Vector3(23f, 36.2f, 306f),    new Vector3(0f, 38.8f, 322f)
            }, mats["brass_gold"]);
        }

        // =====================================================================
        // 5. ACT 3 — ROYAL GARDEN -> GIANT TREE -> MASSIVE ENTERABLE GRAND CASTLE!
        // =====================================================================
        private static void BuildAct3_EnterableGrandSkyCastle(Transform parent, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Act3_EnterableGrandSkyCastle");
            root.transform.SetParent(parent, false);

            // Phase 4 Royal Garden Courtyard (aligned cleanly with Island_Phase4 at X=-5.5, Z=456!)
            InstantiateKit("Ch4V2_CastleOuter_Courtyard", root.transform, new Vector3(-5.5f, 48.0f, 456.0f), mats, addCollider: false);

            // Giant Tree Garden + South Royal Bridge (477..492) + North 16m Processional Bridge (518..540) — DEAD-CENTER X=0!
            InstantiateKit("Ch4V2_RoyalTree_Garden", root.transform, new Vector3(0f, 48.0f, 505.0f), mats, addCollider: false);
            var treeCols = new GameObject("TreeGarden_WalkColliders");
            treeCols.transform.SetParent(root.transform, false);
            treeCols.transform.position = new Vector3(0f, 48.0f, 505.0f);
            AddNamedBoxCollider(treeCols.transform, "WalkCol_Bridge_Phase4ToTree", new Vector3(0f, -0.75f, -20.5f), new Vector3(13.5f, 1.5f, 17.5f));
            AddNamedBoxCollider(treeCols.transform, "WalkCol_Bridge_ProcessionalToCastle", new Vector3(0f, -0.85f, 24.5f), new Vector3(17.0f, 1.7f, 25.0f));

            // MASSIVE ENTERABLE GRAND SKY-CASTLE (Center Z=+582, Y=+48 -> Z: 540..624, Interior 76x80m, Wingspan ~240m, Spires Y=+256m!)
            InstantiateKit("Ch4V2_EnterableGrandCastle", root.transform, new Vector3(0f, 48.0f, 582.0f), mats, addCollider: false);
            var castleCols = new GameObject("EnterableCastle_WalkColliders");
            castleCols.transform.SetParent(root.transform, false);
            castleCols.transform.position = new Vector3(0f, 48.0f, 582.0f);
            // Clean walkable interior physics in world-aligned (+Z North) local space (wide 20m open entrance at Z_local = -42!)
            AddNamedBoxCollider(castleCols.transform, "WalkCol_GrandHallFloor", new Vector3(0f, -1.0f, 0f), new Vector3(78f, 2.0f, 84f));
            var stairRamp = AddNamedBoxCollider(castleCols.transform, "WalkCol_GrandStairsRamp", new Vector3(0f, 0.52f, 10.0f), new Vector3(24f, 1.0f, 8.6f));
            stairRamp.transform.localRotation = Quaternion.Euler(-14.0f, 0f, 0f);
            AddNamedBoxCollider(castleCols.transform, "WalkCol_ReunionAltarPlatform", new Vector3(0f, 1.0f, 26.5f), new Vector3(46f, 2.0f, 26f));
            AddNamedBoxCollider(castleCols.transform, "WallCol_West", new Vector3(-38.5f, 14f, 0f), new Vector3(3.8f, 28f, 84f));
            AddNamedBoxCollider(castleCols.transform, "WallCol_East", new Vector3(+38.5f, 14f, 0f), new Vector3(3.8f, 28f, 84f));
            AddNamedBoxCollider(castleCols.transform, "WallCol_North", new Vector3(0f, 14f, 41.5f), new Vector3(80f, 28f, 5f));
            AddNamedBoxCollider(castleCols.transform, "WallCol_South_L", new Vector3(-26f, 14f, -42f), new Vector3(32f, 28f, 5.4f));
            AddNamedBoxCollider(castleCols.transform, "WallCol_South_R", new Vector3(+26f, 14f, -42f), new Vector3(32f, 28f, 5.4f));

            // Separate Swingable Twin Golden Castle Gate Doors at (0, 48.0, 540.0)!
            var doorsGo = InstantiateKit("Ch4V2_CastleGateDoors", root.transform, new Vector3(0f, 48.0f, 540.0f), mats, addCollider: false);
            Transform doorL = doorsGo != null ? FindChildContaining(doorsGo.transform, "Door_L") : null;
            Transform doorR = doorsGo != null ? FindChildContaining(doorsGo.transform, "Door_R") : null;

            // Invisible seal barrier blocking entry until final Missing Page is picked up!
            var sealBarrier = AddNamedBoxCollider(root.transform, "CastleDoor_SealBarrier", new Vector3(0f, 56f, 540.0f), new Vector3(20f, 18f, 2.0f));

            // Grand Reunion Altar Marker, Warm Cathedral Lights & Golden Sparkles INSIDE the Castle!
            var altarGo = new GameObject("GrandReunionAltar_Center");
            altarGo.transform.SetParent(root.transform, false);
            altarGo.transform.position = new Vector3(0f, 50.2f, 606.0f);

            var beaconGo = new GameObject("Altar_GoldenBeaconLight");
            beaconGo.transform.SetParent(altarGo.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 7.5f, 0f);
            var beaconLight = beaconGo.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = new Color(1.0f, 0.88f, 0.52f);
            beaconLight.intensity = 65f;
            beaconLight.range = 42f;
            beaconLight.enabled = false;

            // Warm interior cathedral ambient point lights so the 76x80m hall glows warmly!
            foreach (var lp in new[] { new Vector3(-18f, 64f, 565f), new Vector3(18f, 64f, 565f), new Vector3(0f, 70f, 610f) })
            {
                var lg = new GameObject("Cathedral_InteriorLight");
                lg.transform.SetParent(root.transform, false);
                lg.transform.position = lp;
                var lt = lg.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(0.86f, 0.92f, 1.0f);
                lt.intensity = 45f;
                lt.range = 55f;
            }

            // Golden rising sparkles on the Reunion Altar
            var spGo = new GameObject("Altar_ReunionSparkles");
            spGo.transform.SetParent(altarGo.transform, false);
            var sp = spGo.AddComponent<ParticleSystem>();
            var main = sp.main;
            main.playOnAwake = false;
            main.startLifetime = 2.4f;
            main.startSpeed = 3.2f;
            main.startSize = 0.45f;
            main.startColor = new Color(1.0f, 0.88f, 0.36f, 0.9f);
            var em = sp.emission; em.rateOverTime = 24f;
            var sh = sp.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 6.5f; sh.rotation = new Vector3(-90f, 0f, 0f);
            sp.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats["lantern_glow"];

            // Wire GrandCastleClimaxAltar controller!
            var pages = Object.FindAnyObjectByType<TheMissingPagesItem>(FindObjectsInactive.Include);
            var ending = Object.FindAnyObjectByType<VictoryEndingManager>(FindObjectsInactive.Include);
            var climax = root.AddComponent<GrandCastleClimaxAltar>();
            climax.Configure(doorL, doorR, sealBarrier, altarGo.transform, beaconLight, sp, pages, ending);
        }

        // =====================================================================
        // 6. CLEAN OBSTACLE BUILDERS (SKY PULLEY LIFT, DRAWBRIDGE, PISTON, GEARS!)
        // =====================================================================
        private static void BuildPulleyLiftAt(Transform parent, Vector3 pos, float yawDeg, float travelHeight, Dictionary<string, Material> mats, float phase, int idx)
        {
            var liftGo = InstantiateKit("Ch4V2_SkyPulleyLift", parent, pos, mats, addCollider: false);
            if (liftGo == null) return;
            liftGo.name = $"SkyPulleyLift_{idx:00}";
            liftGo.transform.rotation = Quaternion.Euler(0f, yawDeg + 180f, 0f);

            Transform platform = FindChildContaining(liftGo.transform, "_Platform");
            if (platform != null)
            {
                var bc = platform.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, -0.42f, 0f);
                bc.size = new Vector3(8.0f, 0.84f, 8.0f);
                var rb = platform.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                var comp = liftGo.AddComponent<SkyPulleyLift>();
                comp.Configure(platform, travelHeight, moveSec: 2.3f, dwellSec: 1.8f, phase: phase);
            }
        }

        private static void BuildCoopSlideBridgeAt(Transform parent, string fbxName, Vector3 pos, float yawDeg, Dictionary<string, Material> mats, int idx)
        {
            var go = InstantiateKit(fbxName, parent, pos, mats, addCollider: false);
            if (go == null) return;
            go.name = $"CoopSlideBridge_{idx:00}";
            go.transform.rotation = Quaternion.Euler(0f, yawDeg + 180f, 0f);

            Transform leafL = FindChildContaining(go.transform, "_LeafL");
            Transform leafR = FindChildContaining(go.transform, "_LeafR");
            Transform padEntry = FindChildContaining(go.transform, "_PadEntry");
            Transform padExit = FindChildContaining(go.transform, "_PadExit");

            BoxCollider SetupLeaf(Transform leaf)
            {
                if (leaf == null) return null;
                var mf = leaf.GetComponent<MeshFilter>();
                var bc = leaf.gameObject.AddComponent<BoxCollider>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Bounds lb = mf.sharedMesh.bounds;
                    bc.center = new Vector3(lb.center.x, -0.34f, lb.center.z);
                    bc.size = new Vector3(4.30f, 0.68f, 12.0f);
                }
                else
                {
                    bc.center = new Vector3(0f, -0.34f, 0f);
                    bc.size = new Vector3(4.30f, 0.68f, 12.0f);
                }
                var rb = leaf.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                return bc;
            }

            Light MakePadLight(Transform pad, string lName)
            {
                if (pad == null) return null;
                var ltGo = new GameObject(lName);
                ltGo.transform.SetParent(pad, false);
                ltGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                var lt = ltGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1.0f, 0.84f, 0.36f);
                lt.intensity = 4.5f;
                lt.range = 7.5f;
                lt.shadows = LightShadows.None;
                return lt;
            }

            var colL = SetupLeaf(leafL);
            var colR = SetupLeaf(leafR);
            var lEntry = MakePadLight(padEntry, "PadEntry_StatusLight");
            var lExit = MakePadLight(padExit, "PadExit_StatusLight");

            var comp = go.AddComponent<CoopSlidingSkyBridge>();
            comp.Configure(leafL, leafR, colL, colR, padEntry, padExit, lEntry, lExit);
        }

        private static void BuildPistonAt(Transform parent, Vector3 pos, float pushYawDeg, Dictionary<string, Material> mats, float phase, int idx)
        {
            // Wrapper root has transform.right = exact world push direction!
            var wrapper = new GameObject($"CastlePistonPusher_{idx:00}");
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = pos;
            wrapper.transform.rotation = Quaternion.Euler(0f, pushYawDeg, 0f);

            var inst = InstantiateKit("Ch4V2_CastlePistonPusher", wrapper.transform, pos, mats, addCollider: false);
            if (inst == null) return;
            // Blender FBX bake flips X & Z; 180 deg Y puts Housing OUTSIDE parapet (-X_local) & Ram extending INWARD (+X_local = wrapper.right)!
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            Transform ram = FindChildContaining(inst.transform, "_Ram");
            if (ram != null)
            {
                var bc = ram.gameObject.AddComponent<BoxCollider>();
                var mf = ram.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
                else
                {
                    bc.center = new Vector3(-2.6f, 0f, 0f);
                    bc.size = new Vector3(5.8f, 1.9f, 3.2f);
                }
                var rb = ram.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                var ltGo = new GameObject("PistonTelegraphLight");
                ltGo.transform.SetParent(wrapper.transform, false);
                ltGo.transform.localPosition = new Vector3(-1.4f, 4.8f, 0f);
                var lt = ltGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = new Color(1.0f, 0.72f, 0.16f);
                lt.intensity = 22f;
                lt.range = 14f;
                lt.enabled = false;

                var comp = wrapper.AddComponent<CastlePistonPusher>();
                comp.Configure(ram, lt, stroke: 5.6f, phase: phase, kbSpeed: 10.8f);
            }
        }

        private static void BuildGearDiskAt(Transform parent, Vector3 pos, float degPerSec, Dictionary<string, Material> mats, int idx)
        {
            var gear = InstantiateKit("Ch4V2_RotatingGear_Disk", parent, pos, mats, addCollider: false);
            if (gear == null) return;
            gear.name = $"RotatingSkyGear_{idx:00}";
            var bc = gear.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, -0.55f, 0f);
            bc.size = new Vector3(12.2f, 1.1f, 12.2f);
            // Low hop-bar collider (0.42m tall brass bar rotating across the disk!)
            var barCol = gear.AddComponent<BoxCollider>();
            barCol.center = new Vector3(0f, 0.24f, 0f);
            barCol.size = new Vector3(11.2f, 0.42f, 0.42f);

            var rb = gear.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var rot = gear.AddComponent<RotatingSkyGearDisk>();
            rot.Configure(degPerSec, radius: 6.35f);
        }

        // =====================================================================
        // 7. SATELLITE WATCHTOWERS, WATERFALLS, CLOUDS, GOD RAYS & KILL ZONES
        // =====================================================================
        private static List<Ch4LivingSkyController.BobbingIsletItem> BuildSatelliteWatchtowers(Transform parent, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Satellite_Watchtowers");
            root.transform.SetParent(parent, false);
            var list = new List<Ch4LivingSkyController.BobbingIsletItem>();
            var specs = new (Vector3 pos, bool tall, float amp, float freq, float phase)[]
            {
                (new Vector3(-86f, 22f,  95f), true,  1.0f, 0.48f, 0.4f),
                (new Vector3( 92f, 24f, 110f), false, 0.9f, 0.52f, 1.7f),
                (new Vector3(-96f, 34f, 215f), false, 1.0f, 0.46f, 2.2f),
                (new Vector3( 96f, 38f, 240f), true,  1.2f, 0.42f, 0.9f),
                (new Vector3(-74f, 48f, 348f), true,  1.1f, 0.44f, 1.3f),
                (new Vector3( 74f, 46f, 355f), false, 0.9f, 0.50f, 2.9f),
            };
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var islet = InstantiateKit(s.tall ? "Ch4V2_Watchtower_Islet_A" : "Ch4V2_Watchtower_Islet_B", root.transform, s.pos, mats, addCollider: false);
                if (islet == null) continue;
                islet.name = $"Watchtower_Islet_{i + 1:00}";
                list.Add(new Ch4LivingSkyController.BobbingIsletItem { target = islet.transform, origin = s.pos, amp = s.amp, freq = s.freq, phase = s.phase });
            }
            return list;
        }

        private static void BuildSkyWaterfalls(Transform parent, Material wfMat, Material mistMat)
        {
            var root = new GameObject("Vertical_Sky_Waterfalls");
            root.transform.SetParent(parent, false);
            var drops = new (Vector3 top, float width, float yaw)[]
            {
                (new Vector3(-52f, -1f, -130f), 3.6f, 90f),
                (new Vector3(-24f, -1f, -130f), 3.6f, 90f),
                (new Vector3( 14f,  7f,   12f), 4.8f, 90f),
                (new Vector3( 82f,  7f,   12f), 4.8f, 90f),
                (new Vector3(-75f, 21f,  178f), 4.8f, 90f),
                (new Vector3(-21f, 21f,  178f), 4.8f, 90f),
                (new Vector3(-28f, 37f,  358f), 5.2f, 90f),
                (new Vector3( 28f, 37f,  358f), 5.2f, 90f),
                // Colossal Enterable Grand Castle Double-Wing Waterfalls!
                (new Vector3(-116f, 98f, 575f), 6.2f, 180f),
                (new Vector3( 116f, 98f, 575f), 6.2f, 180f),
                (new Vector3( -74f, 80f, 581f), 7.2f, 180f),
                (new Vector3(  74f, 80f, 581f), 7.2f, 180f),
                (new Vector3( -42f, 47f, 558f), 6.4f, 90f),
                (new Vector3(  42f, 47f, 558f), 6.4f, 90f),
                (new Vector3( -42f, 47f, 604f), 6.4f, 90f),
                (new Vector3(  42f, 47f, 604f), 6.4f, 90f),
                // Watchtowers
                (new Vector3(-86f, 22f,  87f), 3.6f, 180f),
                (new Vector3( 92f, 24f, 102f), 3.6f, 180f),
                (new Vector3(-96f, 34f, 207f), 3.8f, 180f),
                (new Vector3( 96f, 38f, 232f), 3.8f, 180f),
                (new Vector3(-74f, 48f, 340f), 3.8f, 180f),
                (new Vector3( 74f, 46f, 347f), 3.6f, 180f),
            };
            for (int i = 0; i < drops.Length; i++)
            {
                var d = drops[i];
                float h = Mathf.Max(20f, d.top.y - WorldBelowY);
                Vector3 center = new Vector3(d.top.x, d.top.y - h * 0.5f, d.top.z);

                // Cross-quad 3D volumetric waterfall (2 crossed planes at 90 deg -> never vanishes edge-on!)
                for (int p = 0; p < 2; p++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = $"SkyWaterfall_{i + 1:00}_{(p == 0 ? "A" : "B")}";
                    q.transform.SetParent(root.transform, false);
                    q.transform.position = center;
                    q.transform.rotation = Quaternion.Euler(0f, d.yaw + p * 90f, 0f);
                    q.transform.localScale = new Vector3(d.width, h, 1f);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    var mr = q.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = wfMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }

                // Billowing splash foam ring on the ocean surface + rising vertical mist plume!
                float mistSize = d.width * 7.5f;
                var splashRing = GameObject.CreatePrimitive(PrimitiveType.Quad);
                splashRing.name = $"WaterfallSplash_{i + 1:00}";
                splashRing.transform.SetParent(root.transform, false);
                splashRing.transform.position = new Vector3(d.top.x, WorldBelowY + 1.6f, d.top.z);
                splashRing.transform.rotation = Quaternion.Euler(90f, (i * 37f) % 360f, 0f);
                splashRing.transform.localScale = new Vector3(mistSize, mistSize, 1f);
                Object.DestroyImmediate(splashRing.GetComponent<Collider>());
                var srMr = splashRing.GetComponent<MeshRenderer>();
                srMr.sharedMaterial = mistMat;
                srMr.shadowCastingMode = ShadowCastingMode.Off;

                var plume = GameObject.CreatePrimitive(PrimitiveType.Quad);
                plume.name = $"WaterfallPlume_{i + 1:00}";
                plume.transform.SetParent(root.transform, false);
                plume.transform.position = new Vector3(d.top.x, WorldBelowY + mistSize * 0.38f, d.top.z);
                plume.transform.rotation = Quaternion.Euler(0f, -24f + (i % 3) * 18f, 0f);
                plume.transform.localScale = new Vector3(mistSize * 1.15f, mistSize * 0.95f, 1f);
                Object.DestroyImmediate(plume.GetComponent<Collider>());
                var plMr = plume.GetComponent<MeshRenderer>();
                plMr.sharedMaterial = mistMat;
                plMr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void BuildVolumetricCloudSeaAndRainbows(Transform parent, Dictionary<string, Material> mats, List<Ch4LivingSkyController.CloudDriftItem> cloudItems)
        {
            var root = new GameObject("Volumetric_CloudSea_And_Rainbows");
            root.transform.SetParent(parent, false);

            // Soft sunlit volumetric cloud-sea banks wrapping the archipelago below & framing the horizon (ZERO walkway blocking!)
            var banks = new (Vector3 pos, Vector2 size, float yaw, float pitch, float speed, float range)[]
            {
                // Lower archipelago veil (Y: -108 .. -62)
                (new Vector3(-190f, -95f, -40f),  new Vector2(210f, 150f), 15f, 82f, 0.45f, 22f),
                (new Vector3( 195f, -92f, -20f),  new Vector2(220f, 155f), -18f, 84f, 0.40f, 24f),
                (new Vector3(-230f, -84f, 140f),  new Vector2(260f, 180f), 25f, 80f, 0.38f, 26f),
                (new Vector3( 235f, -80f, 175f),  new Vector2(265f, 180f), -22f, 82f, 0.42f, 26f),
                (new Vector3(-240f, -72f, 360f),  new Vector2(280f, 195f), 12f, 82f, 0.35f, 28f),
                (new Vector3( 245f, -68f, 390f),  new Vector2(280f, 195f), -14f, 84f, 0.36f, 28f),
                (new Vector3( -20f, -104f, 240f), new Vector2(210f, 160f), 8f, 88f, 0.30f, 18f),
                (new Vector3(  30f, -98f, 480f),  new Vector2(250f, 180f), -10f, 86f, 0.32f, 20f),
                // Mid-altitude dramatic side cumulus curtains flanking the sky corridor!
                (new Vector3(-260f,  18f, 110f),  new Vector2(210f, 115f), 22f, 12f, 0.30f, 20f),
                (new Vector3( 265f,  26f, 140f),  new Vector2(220f, 120f), -24f, 10f, 0.28f, 20f),
                (new Vector3(-290f,  58f, 380f),  new Vector2(260f, 145f), 18f, 8f, 0.26f, 22f),
                (new Vector3( 295f,  68f, 410f),  new Vector2(265f, 145f), -20f, 8f, 0.25f, 22f),
                (new Vector3(-220f,  72f, 640f),  new Vector2(290f, 165f), 10f, 6f, 0.22f, 24f),
                (new Vector3( 235f,  84f, 660f),  new Vector2(290f, 165f), -12f, 6f, 0.24f, 24f),
            };
            for (int i = 0; i < banks.Length; i++)
            {
                var b = banks[i];
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"CloudMistBank_{i + 1:00}";
                q.transform.SetParent(root.transform, false);
                q.transform.position = b.pos;
                q.transform.rotation = Quaternion.Euler(b.pitch, b.yaw, 0f);
                q.transform.localScale = new Vector3(b.size.x, b.size.y, 1f);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mats["cloud_mist"];
                mr.shadowCastingMode = ShadowCastingMode.Off;
                cloudItems.Add(new Ch4LivingSkyController.CloudDriftItem
                {
                    target = q.transform, origin = b.pos, speed = b.speed, range = b.range, phase = i * 0.73f
                });
            }

            // 2 Delicate Sun-Refracted Rainbows arching through the waterfall mist below the islands!
            var rainbows = new (Vector3 pos, Vector2 size, float yaw)[]
            {
                (new Vector3(-18f, -66f,  75f), new Vector2(145f, 82f), -18f),
                (new Vector3( 36f, -52f, 255f), new Vector2(160f, 90f),  16f),
            };
            for (int i = 0; i < rainbows.Length; i++)
            {
                var rb = rainbows[i];
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"WaterfallRainbow_{i + 1:00}";
                q.transform.SetParent(root.transform, false);
                q.transform.position = rb.pos;
                q.transform.rotation = Quaternion.Euler(0f, rb.yaw, 0f);
                q.transform.localScale = new Vector3(rb.size.x, rb.size.y, 1f);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mats["rainbow"];
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static List<Ch4LivingSkyController.SkyBirdItem> BuildSoaringSkyBirds(Transform parent, Material birdMat)
        {
            var root = new GameObject("Soaring_Sky_Birds");
            root.transform.SetParent(parent, false);
            var list = new List<Ch4LivingSkyController.SkyBirdItem>();

            // 3 Graceful Flocks (24 birds total): Act 1 Waterfalls, Act 2 Promenade Valley, & Grand Castle Spires!
            var flocks = new (Vector3 center, float rx, float rz, float speed, int count, float scale)[]
            {
                (new Vector3(  8f,  26f, -55f), 58f, 42f,  0.26f, 8, 1.05f),
                (new Vector3(-10f,  46f, 195f), 74f, 54f, -0.22f, 8, 1.15f),
                (new Vector3(  0f, 128f, 520f), 96f, 68f,  0.20f, 8, 1.35f),
            };

            int idx = 0;
            for (int f = 0; f < flocks.Length; f++)
            {
                var fl = flocks[f];
                for (int j = 0; j < fl.count; j++)
                {
                    idx++;
                    var birdGo = new GameObject($"SkyBird_{idx:00}");
                    birdGo.transform.SetParent(root.transform, false);
                    float phase = (j / (float)fl.count) * Mathf.PI * 2f + f * 1.1f;
                    float yOff = ((j % 3) - 1) * 6.5f;
                    float rScale = 0.82f + (j % 4) * 0.14f;
                    Vector3 orbCenter = fl.center + Vector3.up * yOff;
                    birdGo.transform.position = orbCenter + new Vector3(Mathf.Cos(phase) * fl.rx * rScale, 0f, Mathf.Sin(phase) * fl.rz * rScale);
                    birdGo.transform.localScale = Vector3.one * fl.scale;

                    // Sleek low-poly gull body
                    var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    body.name = "Body";
                    body.transform.SetParent(birdGo.transform, false);
                    body.transform.localScale = new Vector3(0.32f, 0.22f, 1.55f);
                    Object.DestroyImmediate(body.GetComponent<Collider>());
                    var bmr = body.GetComponent<MeshRenderer>();
                    bmr.sharedMaterial = birdMat;
                    bmr.shadowCastingMode = ShadowCastingMode.Off;

                    // Left & Right articulated wing pivots!
                    Transform MakeWing(string wName, float sideSign)
                    {
                        var piv = new GameObject(wName);
                        piv.transform.SetParent(birdGo.transform, false);
                        piv.transform.localPosition = new Vector3(sideSign * 0.14f, 0.04f, 0.10f);
                        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        w.name = "Mesh";
                        w.transform.SetParent(piv.transform, false);
                        w.transform.localPosition = new Vector3(sideSign * 0.92f, 0f, -0.06f);
                        w.transform.localRotation = Quaternion.Euler(0f, -sideSign * 14f, 0f);
                        w.transform.localScale = new Vector3(1.85f, 0.07f, 0.56f);
                        Object.DestroyImmediate(w.GetComponent<Collider>());
                        var wmr = w.GetComponent<MeshRenderer>();
                        wmr.sharedMaterial = birdMat;
                        wmr.shadowCastingMode = ShadowCastingMode.Off;
                        return piv.transform;
                    }

                    var lw = MakeWing("Wing_L", -1f);
                    var rw = MakeWing("Wing_R", +1f);

                    list.Add(new Ch4LivingSkyController.SkyBirdItem
                    {
                        root = birdGo.transform,
                        leftWing = lw,
                        rightWing = rw,
                        orbitCenter = orbCenter,
                        radiusX = fl.rx * rScale,
                        radiusZ = fl.rz * rScale,
                        orbitSpeed = fl.speed * (0.90f + (j % 3) * 0.09f),
                        verticalBob = 2.6f + (j % 3) * 1.1f,
                        flapSpeed = 5.2f + (j % 4) * 0.55f,
                        phase = phase
                    });
                }
            }
            return list;
        }

        private static void BuildWarmLanternPoolsAndSunMotes(Transform parent, Material glowMat)
        {
            var root = new GameObject("Warm_Lantern_Pools_And_SunMotes");
            root.transform.SetParent(parent, false);

            // 10 Lightweight Warm Amber Point Lights (no shadows!) creating cozy glowing pools on bridges & hubs!
            var pools = new (Vector3 pos, float intensity, float range)[]
            {
                (new Vector3(-38f,  4.8f, -105f), 26f, 22f),
                (new Vector3(-38f,  5.5f,  -56f), 28f, 24f),
                (new Vector3(  2f,  9.0f,  -56f), 28f, 24f),
                (new Vector3( 42f, 15.5f,   64f), 42f, 32f), // Grand Castle Entry Gate!
                (new Vector3( -3f, 18.0f,   68f), 32f, 26f), // Royal Gazebo H1
                (new Vector3(-48f, 25.5f,  134f), 30f, 24f),
                (new Vector3(  0f, 33.5f,  252f), 36f, 28f), // Clockwork Gazebo H2
                (new Vector3( 46f, 34.5f,  270f), 30f, 24f),
                (new Vector3(  0f, 55.0f,  526f), 48f, 34f), // Processional Bridge to Golden Doors!
                (new Vector3(  0f, 64.0f,  556f), 55f, 44f), // Warm glow spilling out of Castle Entrance!
            };
            for (int i = 0; i < pools.Length; i++)
            {
                var go = new GameObject($"WarmLanternPool_{i + 1:00}");
                go.transform.SetParent(root.transform, false);
                go.transform.position = pools[i].pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.75f, 0.36f);
                l.intensity = pools[i].intensity;
                l.range = pools[i].range;
                l.shadows = LightShadows.None;
            }

            // 3 Golden Sun-Mote Particle Volumes drifting across Act 1, Act 2 & Act 3!
            var moteZones = new (string name, Vector3 pos, Vector3 box, float rate)[]
            {
                ("SunMotes_Act1", new Vector3( 4f, 10f, -55f), new Vector3(110f, 22f, 160f), 14f),
                ("SunMotes_Act2", new Vector3(-4f, 28f, 200f), new Vector3(130f, 28f, 220f), 18f),
                ("SunMotes_Act3", new Vector3( 0f, 58f, 525f), new Vector3( 95f, 28f, 165f), 22f),
            };
            foreach (var mz in moteZones)
            {
                var pGo = new GameObject(mz.name);
                pGo.transform.SetParent(root.transform, false);
                pGo.transform.position = mz.pos;
                var ps = pGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.prewarm = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 9.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
                main.startColor = new Color(1.0f, 0.88f, 0.52f, 0.78f);
                main.maxParticles = 140;
                var em = ps.emission; em.rateOverTime = mz.rate;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = mz.box;
                var psr = pGo.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = glowMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static List<Ch4LivingSkyController.CloudDriftItem> BuildCloudSea(Transform parent, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Cloud_Sea_And_Bands");
            root.transform.SetParent(parent, false);
            var list = new List<Ch4LivingSkyController.CloudDriftItem>();
            var specs = new (Vector3 pos, float scale, float speed, float range)[]
            {
                (new Vector3(-12f, -4f, -88f), 1.4f, 0.7f, 6f),
                (new Vector3( 16f,  2f, -24f), 1.5f, 0.7f, 6f),
                (new Vector3(-78f, -14f,  20f), 2.8f, 1.2f, 18f),
                (new Vector3( 96f, -10f,  30f), 3.0f, 1.1f, 20f),
                (new Vector3(-92f,  -6f, 150f), 3.0f, 1.3f, 20f),
                (new Vector3( 86f,   6f, 185f), 2.8f, 1.0f, 18f),
                (new Vector3(-96f,  14f, 295f), 3.2f, 1.2f, 22f),
                (new Vector3( 98f,  18f, 315f), 3.0f, 1.1f, 20f),
                (new Vector3(-115f, -64f,  90f), 4.8f, 0.6f, 26f),
                (new Vector3( 120f, -68f, 220f), 4.8f, 0.5f, 28f),
                (new Vector3(   0f, -72f, 380f), 4.6f, 0.6f, 24f),
                (new Vector3(-145f,  46f, 610f), 3.4f, 0.8f, 16f),
                (new Vector3( 148f,  52f, 615f), 3.6f, 0.7f, 16f),
            };
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var cl = InstantiateKit("Ch4V2_CloudCluster_LowPoly", root.transform, s.pos, mats, addCollider: false);
                if (cl == null) continue;
                cl.name = $"CloudCluster_{i + 1:00}";
                cl.transform.localScale = Vector3.one * s.scale;
                cl.transform.rotation = Quaternion.Euler(0f, (i * 47f) % 360f, 0f);
                foreach (var mr in cl.GetComponentsInChildren<MeshRenderer>(true))
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                list.Add(new Ch4LivingSkyController.CloudDriftItem { target = cl.transform, origin = s.pos, speed = s.speed, range = s.range, phase = i * 0.9f });
            }
            return list;
        }

        private static void BuildSunShafts(Transform parent, Material beamMat)
        {
            var root = new GameObject("Ch4_SkyCitadel_SunShafts");
            root.transform.SetParent(parent, false);
            // Warm golden-hour god rays aligned with low West-North-West sun (pouring diagonally right-downward!)
            var spots = new (Vector3 pos, Vector3 scale, Vector3 rot)[]
            {
                (new Vector3(-68f, 128f, 470f), new Vector3(68f, 240f, 1f), new Vector3(14f, -18f, -34f)),
                (new Vector3( 22f, 122f, 495f), new Vector3(62f, 225f, 1f), new Vector3(14f, -18f, -34f)),
                (new Vector3(-32f,  78f, 175f), new Vector3(54f, 185f, 1f), new Vector3(14f, -18f, -34f)),
                // Dramatic Cathedral Skylight Sun-Shaft pouring right onto the Grand Reunion Altar!!
                (new Vector3( -4f,  94f, 602f), new Vector3(26f, 108f, 1f), new Vector3(12f, -14f, -26f)),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SunShaft_{i + 1:00}";
                q.transform.SetParent(root.transform, false);
                q.transform.position = spots[i].pos;
                q.transform.rotation = Quaternion.Euler(spots[i].rot);
                q.transform.localScale = spots[i].scale;
                Object.DestroyImmediate(q.GetComponent<Collider>());
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = beamMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void RebuildTieredKillZones(Transform parent)
        {
            var legacy = GameObject.Find("SafetyKillZone");
            if (legacy != null)
            {
                legacy.transform.position = new Vector3(0f, -18f, -75f);
                var bc = legacy.GetComponent<BoxCollider>();
                if (bc != null) { bc.center = Vector3.zero; bc.size = new Vector3(280f, 6f, 170f); bc.isTrigger = true; }
            }
            var tiers = new (string name, Vector3 pos, Vector3 size)[]
            {
                ("SkyKillZone_Tier1_Ph1Adv1", new Vector3(0f, -10f,  90f), new Vector3(280f, 6f, 185f)),
                ("SkyKillZone_Tier2_Ph2Adv2", new Vector3(0f,   4f, 255f), new Vector3(280f, 6f, 185f)),
                ("SkyKillZone_Tier3_Ph3Ph4",  new Vector3(0f,  20f, 495f), new Vector3(320f, 6f, 320f)),
            };
            foreach (var t in tiers)
            {
                var go = new GameObject(t.name);
                go.transform.SetParent(parent, false);
                go.transform.position = t.pos;
                var bc = go.AddComponent<BoxCollider>();
                bc.size = t.size; bc.isTrigger = true;
                go.AddComponent<WaterHazard>();
            }
        }

        // =====================================================================
        // ATMOSPHERE, GOLDEN-HOUR LIGHTING, 220m 4K SHADOWS & PERSISTENT VOLUME!
        // =====================================================================
        private static void SetupAtmosphereAndLighting(Dictionary<string, Material> mats)
        {
            // 1. Upgrade URP Shadow Distance (80m -> 220m) with tight 4K near cascades so distant bridges & castle cast Golden-Hour shadows!
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = 220f;
                urp.cascade4Split = new Vector3(0.06f, 0.18f, 0.44f);
                EditorUtility.SetDirty(urp);
            }

            // 2. Golden-Hour Directional Sun behind-left of Grand Castle (pitch 18 deg, yaw 154 deg!)
            Vector3 sunDirToSun = new Vector3(-0.42f, 0.31f, 0.854f).normalized;
            var sunGo = GameObject.Find("Directional Light");
            if (sunGo != null)
            {
                sunGo.transform.rotation = Quaternion.Euler(18.0f, 154.0f, 0f);
                sunDirToSun = -sunGo.transform.forward;
                var sun = sunGo.GetComponent<Light>();
                if (sun != null)
                {
                    sun.color = new Color(1.0f, 0.78f, 0.50f);
                    sun.intensity = 2.20f;
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = 0.82f;
                    sun.shadowBias = 0.04f;
                    sun.shadowNormalBias = 0.32f;
                }
                RenderSettings.sun = sun;
            }

            // Sync exact Sun Direction into BOTH Skybox & Shimmering Ocean Vista!
            if (mats.TryGetValue("skybox", out var skyMat) && skyMat != null)
            {
                skyMat.SetVector("_SunDirection", new Vector4(sunDirToSun.x, sunDirToSun.y, sunDirToSun.z, 0f));
                EditorUtility.SetDirty(skyMat);
            }
            if (mats.TryGetValue("ocean_blue", out var oceanMat) && oceanMat != null && oceanMat.HasProperty("_SunDirection"))
            {
                oceanMat.SetVector("_SunDirection", new Vector4(sunDirToSun.x, sunDirToSun.y, sunDirToSun.z, 0f));
                EditorUtility.SetDirty(oceanMat);
            }

            // 3. Warm-Cool Split Trilight Ambient & Golden-Peach Atmospheric Fog
            RenderSettings.skybox = mats["skybox"];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.54f, 0.78f);     // Cool periwinkle sky shadows
            RenderSettings.ambientEquatorColor = new Color(0.90f, 0.70f, 0.54f); // Warm sunset horizon bounce
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.23f, 0.35f);  // Deep twilight indigo under-cliffs
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.84f, 0.78f, 0.76f);
            RenderSettings.fogDensity = 0.00044f;

            // 4. Cool Lavender-Blue Opposite Rim Fill Light (gives crisp 3D separation on shadowed rock & marble!)
            var oldRim = GameObject.Find("RimFillLight_Ch4Sky");
            if (oldRim != null) Object.DestroyImmediate(oldRim);
            var rimGo = new GameObject("RimFillLight_Ch4Sky");
            rimGo.transform.rotation = Quaternion.Euler(30f, -26f, 0f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.52f, 0.66f, 0.96f);
            rim.intensity = 0.48f;
            rim.shadows = LightShadows.None;

            // 5. PERSISTENT VolumeProfile Asset (assigned to vol.sharedProfile so ACES + Bloom NEVER become null!)
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySkyCitadelKit/Lighting"))
                AssetDatabase.CreateFolder("Assets/TearawaySkyCitadelKit", "Lighting");
            string profPath = "Assets/TearawaySkyCitadelKit/Lighting/Ch4_SkyCitadel_VolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }

            T GetOrAddVolComp<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                {
                    comp = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                comp.active = true;
                return comp;
            }

            var tm = GetOrAddVolComp<Tonemapping>();
            tm.mode.Override(TonemappingMode.ACES);

            var bl = GetOrAddVolComp<Bloom>();
            bl.threshold.Override(0.86f);
            bl.intensity.Override(0.58f);
            bl.scatter.Override(0.72f);
            bl.tint.Override(new Color(1.0f, 0.90f, 0.72f));

            var ca = GetOrAddVolComp<ColorAdjustments>();
            ca.postExposure.Override(0.14f);
            ca.contrast.Override(12f);
            ca.saturation.Override(15f);
            ca.colorFilter.Override(new Color(1.0f, 0.97f, 0.93f));

            var st = GetOrAddVolComp<SplitToning>();
            st.shadows.Override(new Color(0.58f, 0.64f, 0.86f));
            st.highlights.Override(new Color(1.0f, 0.86f, 0.64f));
            st.balance.Override(8f);

            var vg = GetOrAddVolComp<Vignette>();
            vg.color.Override(new Color(0.14f, 0.10f, 0.18f));
            vg.intensity.Override(0.18f);
            vg.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var oldVol = GameObject.Find("Volume_Ch4_SkyCitadel");
            if (oldVol != null) Object.DestroyImmediate(oldVol);
            var volGo = new GameObject("Volume_Ch4_SkyCitadel");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 12f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                cam.farClipPlane = 2800f;
                var uacd = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uacd != null) uacd.renderPostProcessing = true;
                EditorUtility.SetDirty(cam);
            }
            DynamicGI.UpdateEnvironment();
        }

        private static void SpawnArrivalPortal(Transform parent, Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PortalArrivalPrefabPath);
            if (prefab == null) return;
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return;
            inst.name = "ArrivalPortal_FromCh3";
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 1.45f;
        }

        private static void PlacePlayersAt(Vector3 polyPos, Vector3 ollyPos)
        {
            var poly = GameObject.Find("Poly");
            if (poly != null) { poly.transform.position = polyPos; poly.transform.rotation = Quaternion.identity; }
            var olly = GameObject.Find("Olly");
            if (olly != null) { olly.transform.position = ollyPos; olly.transform.rotation = Quaternion.identity; }
        }

        private static void PlaceBridgeSpan(string fbxName, Transform parent, Vector3 p0, Vector3 p1, Dictionary<string, Material> mats, float widthScale = 1.0f)
        {
            Vector3 mid = 0.5f * (p0 + p1);
            Vector3 delta = p1 - p0;
            float horiz = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            float len = delta.magnitude;
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(delta.y, Mathf.Max(0.01f, horiz)) * Mathf.Rad2Deg;

            var seg = InstantiateKit(fbxName, parent, mid, mats, addCollider: false);
            if (seg == null) return;
            seg.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            seg.transform.localScale = new Vector3(widthScale, 1.0f, len / 20.0f);
            var bc = seg.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, -0.75f, 0f);
            bc.size = new Vector3(9.6f, 1.5f, 20.0f);
        }

        private static void PlaceProp(Transform parent, string fbxName, Vector3 pos, Dictionary<string, Material> mats, float scale = 1.0f, float yaw = 0f)
        {
            var p = InstantiateKit(fbxName, parent, pos, mats, addCollider: false);
            if (p == null) return;
            p.transform.localScale = Vector3.one * scale;
            p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static GameObject AddNamedBoxCollider(Transform parent, string name, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            return go;
        }

        private static void PlaceGuideMedallions(Transform parent, Vector3[] positions, Material goldMat)
        {
            var holder = new GameObject("Guide_Medallions");
            holder.transform.SetParent(parent, false);
            for (int i = 0; i < positions.Length; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                d.name = $"SkyMedallion_{i + 1:00}";
                d.transform.SetParent(holder.transform, false);
                d.transform.position = positions[i];
                d.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
                d.transform.localScale = Vector3.one * 0.62f;
                Object.DestroyImmediate(d.GetComponent<Collider>());
                d.GetComponent<Renderer>().sharedMaterial = goldMat;
            }
        }

        private static GameObject InstantiateKit(string fbxName, Transform parent, Vector3 pos, Dictionary<string, Material> mats, bool addCollider)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitModelsV2 + fbxName + ".fbx");
            if (prefab == null)
            {
                Debug.LogWarning("[Ch4SkyV2] FBX missing: " + fbxName);
                return null;
            }
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return null;
            inst.name = fbxName;
            inst.transform.position = pos;
            // Blender FBX bake_space_transform maps +Y_bl -> -Z_unity, so 180 deg Y aligns every asset 1:1 with Blender (+Y_bl = +Z_unity)!
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            RemapMaterials(inst, mats);
            if (addCollider)
            {
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
            return inst;
        }

        private static void RemapMaterials(GameObject go, Dictionary<string, Material> mats)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    string n = arr[i].name;
                    Material repl = null;
                    if (n.Contains("LimestoneLight")) repl = mats["stone_light"];
                    else if (n.Contains("LimestoneMid")) repl = mats["stone_mid"];
                    else if (n.Contains("SlateDark")) repl = mats["stone_dark"];
                    else if (n.Contains("RockUnderside")) repl = mats["rock_under"];
                    else if (n.Contains("MossGrass")) repl = mats["moss_grass"];
                    else if (n.Contains("GrassDeep")) repl = mats["grass_deep"];
                    else if (n.Contains("RoofSlateBlue")) repl = mats["roof_slate"];
                    else if (n.Contains("BrassGold")) repl = mats["brass_gold"];
                    else if (n.Contains("RoyalBlue")) repl = mats["royal_blue"];
                    else if (n.Contains("CyanGem")) repl = mats["cyan_gem"];
                    else if (n.Contains("Waterfall")) repl = mats["waterfall"];
                    else if (n.Contains("OceanBlue")) repl = mats["ocean_blue"];
                    else if (n.Contains("SandShore")) repl = mats["sand_shore"];
                    else if (n.Contains("CloudWhite")) repl = mats["cloud_white"];
                    else if (n.Contains("LanternGlow")) repl = mats["lantern_glow"];
                    else if (n.Contains("WoodCedar")) repl = mats["wood_cedar"];
                    else if (n.Contains("EarthSoil")) repl = mats["earth_soil"];
                    else if (n.Contains("BirchBark")) repl = mats["birch_bark"];
                    else if (n.Contains("FlowerWarm")) repl = mats["flower_warm"];
                    else if (n.Contains("Ch1Emerald")) repl = mats["ch1_emerald"];
                    else if (n.Contains("Ch2IceCyan")) repl = mats["ch2_icecyan"];
                    else if (n.Contains("Ch3Amber")) repl = mats["ch3_amber"];

                    if (repl != null && arr[i] != repl) { arr[i] = repl; changed = true; }
                }
                if (changed) r.sharedMaterials = arr;
            }
        }

        private static Material UpsertLit(string name, Shader shader, Color color, float metallic, float smoothness, Color? emission = null)
        {
            var m = LoadOrCreateMat(name, shader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material LoadOrCreateMat(string name, Shader shader)
        {
            string path = KitMats + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (shader != null && m.shader != shader) m.shader = shader;
            return m;
        }

        private static void ShiftByName(Transform parent, string childName, Vector3 delta)
        {
            var t = parent.Find(childName);
            if (t == null) return;
            Undo.RecordObject(t, "Shift " + childName);
            t.position += delta;
        }

        private static void ShiftRoot(string name, Vector3 delta)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            Undo.RecordObject(go.transform, "Shift " + name);
            go.transform.position += delta;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c.name == targetName) return c;
                var found = FindChildRecursive(c, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindChildContaining(Transform root, string substr)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c.name.Contains(substr)) return c;
                var found = FindChildContaining(c, substr);
                if (found != null) return found;
            }
            return null;
        }
    }
}
