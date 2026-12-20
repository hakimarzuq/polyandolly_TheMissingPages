#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter2.Obstacles;
using PolyAndOlly.Puzzle;
using PolyAndOlly.VFX;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder rintangan Chapter 2 (Snow Valley Overhaul):
    /// - Rintangan diperpanjang (+Z) tanpa pelebaran jalur (X); seluruh titik rintangan berupa choke sempit agar tidak bisa dilewati pinggir.
    /// - Seluruh prop non-salju (pendulum merah, pearl/coral tropis, trampolin merah, log belang merah, kayu kejar) diganti FBX tema salju Blender-First.
    /// - Variasi aksi & puzzle co-op berevolusi dari mekanik Poly (0.333x / 1.5x) & Olly (Telekinesis) dengan tingkat kesulitan lebih menantang & berbeda dari Chapter 1.
    /// </summary>
    public static class Chapter2SnowObstaclesTool
    {
        private const string ObstaclesPrefabDir = "Assets/Assets/Prefabs/Obstacles";
        private const string PropFbxDir = "Assets/TearawaySnowKit/Models/Props";
        public const string IntroGliderPrefabPath = "Assets/TearawaySnowKit/Prefabs/Ch2_IntroGlider_Wooden.prefab";

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade Coins & Plates to Ch1 Design (Non-Destructive)", priority = 37)]
        public static void UpgradeCoinsAndPlatesToChapter1DesignMenu()
        {
            const string ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
            var active = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (active.path != ch2ScenePath && System.IO.File.Exists(ch2ScenePath))
            {
                active = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ch2ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }

            int coinsUpgraded = 0;
            foreach (var coin in UnityEngine.Object.FindObjectsByType<SimpleCollectibleBreadcrumb>(FindObjectsInactive.Include))
            {
                if (coin == null || coin.gameObject.scene != active) continue;
                ApplyChapter1CoinStyle(coin.gameObject);
                coinsUpgraded++;
            }

            int platesUpgraded = 0;
            int hiddenTriggersClean = 0;
            var processedPlates = new HashSet<Transform>();
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null || t.gameObject.scene != active) continue;
                if (t.name == "PlateRim" && t.parent != null && processedPlates.Add(t.parent))
                {
                    ApplyChapter1PlateStyle(t.parent);
                    platesUpgraded++;
                }
                else if (t.name == "HiddenPlateTrigger")
                {
                    foreach (var mr in t.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr != null && mr.enabled)
                        {
                            mr.enabled = false;
                            EditorUtility.SetDirty(mr);
                            hiddenTriggersClean++;
                        }
                    }
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(active);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Chapter2SnowObstaclesTool] Upgrade Ch1 Design selesai: Coins={coinsUpgraded}, Plates={platesUpgraded}, HiddenTriggersCleaned={hiddenTriggersClean}");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Rebuild All Adventure Zones Only (0..4)", priority = 20)]
        public static void RebuildAllAdventureZonesMenu()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            RebuildZone0_LandingCove(palette);
            RebuildZone1_IceCavern(palette);
            RebuildZone2_GlacialGorge(palette);
            RebuildZone3_BlizzardCliffs(palette);
            RebuildZone4_FrostMeltFinale(palette);
            MarkDirtyAndSave();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Rebuild Zone 0 (Landing Cove)", priority = 30)]
        public static void RebuildZone0Menu() { RebuildZone0_LandingCove(Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette()); MarkDirtyAndSave(); }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Rebuild Zone 1 (Goa Es & Canyon)", priority = 31)]
        public static void RebuildZone1Menu() { RebuildZone1_IceCavern(Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette()); MarkDirtyAndSave(); }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Rebuild Zone 2 (Glacial Gorge)", priority = 32)]
        public static void RebuildZone2Menu() { RebuildZone2_GlacialGorge(Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette()); MarkDirtyAndSave(); }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Rebuild Zone 3 (Blizzard Cliffs)", priority = 33)]
        public static void RebuildZone3Menu() { RebuildZone3_BlizzardCliffs(Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette()); MarkDirtyAndSave(); }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Rebuild Zone 4 (Y-Fork Finale)", priority = 34)]
        public static void RebuildZone4Menu() { RebuildZone4_FrostMeltFinale(Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette()); MarkDirtyAndSave(); }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Zones/Replace Adv1 Exit Seesaw With Rising Geyser Only", priority = 35)]
        public static void ReplaceAdv1ExitObstacleOnlyMenu()
        {
            var z1 = GameObject.Find("Zone_Adventure_01_IceCavern");
            if (z1 == null)
            {
                Debug.LogWarning("[Chapter2SnowObstaclesTool] Zone_Adventure_01_IceCavern tidak ditemukan.");
                return;
            }
            foreach (string oldName in new[] { "Adv1_Exit_FrostSeesaw", "Adv1_Exit_AssistRamp", "Adv1_Exit_ThermalPillarGeyser", "Adv1_Exit_RisingAssistBridge" })
            {
                var old = z1.transform.Find(oldName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            Physics.SyncTransforms();
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            BuildThermalGeyserAndRisingAssistBridge(z1.transform, palette);

            // Pastikan ordering child tetap rapi di Zone 1 sebelum Exit_GlacialPendulum
            var puzPillar = z1.transform.Find("Adv1_Exit_ThermalPillarGeyser");
            var puzBridge = z1.transform.Find("Adv1_Exit_RisingAssistBridge");
            var pendulum = z1.transform.Find("Adv1_Exit_GlacialPendulum");
            if (pendulum != null)
            {
                int idx = pendulum.GetSiblingIndex();
                if (puzPillar != null) puzPillar.SetSiblingIndex(idx);
                if (puzBridge != null) puzBridge.SetSiblingIndex(idx + 1);
            }
            Chapter2SnowDressingBuilder.EnsureAdv1ExitGeyserCoinsOnly();
            MarkDirtyAndSave();
        }

        // =========================================================================
        // ZONE 0: NATURAL MOUNTAIN CLIMB (0.85 -> 10.6m SUMMIT) -> SNOW DESCENT (10.6 -> 1.15m)
        // (ZERO Wind at start! Angin kencang baru diperkenalkan di Zona 3!)
        // =========================================================================

        public static GameObject EnsureIntroGliderPrefab(Dictionary<string, Material> palette, bool forceRebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(IntroGliderPrefabPath);
            if (existing != null && !forceRebuild) return existing;

            string fbxPath = $"{PropFbxDir}/Ch2_WoodenGlider.fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogWarning($"[Chapter2SnowObstaclesTool] Glider FBX belum tersedia di: {fbxPath}");
                return null;
            }
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySnowKit/Prefabs"))
                AssetDatabase.CreateFolder("Assets/TearawaySnowKit", "Prefabs");

            var temp = (GameObject)UnityEngine.Object.Instantiate(fbx);
            temp.name = "Ch2_IntroGlider_Wooden";
            RemapMaterials(temp, palette);
            foreach (var col in temp.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            var bodyCol = temp.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 0.72f, 0.1f);
            bodyCol.size = new Vector3(1.6f, 1.35f, 4.4f);

            var wingCol = temp.AddComponent<BoxCollider>();
            wingCol.center = new Vector3(0f, 1.38f, 0.35f);
            wingCol.size = new Vector3(8.2f, 0.25f, 1.85f);

            var saved = PrefabUtility.SaveAsPrefabAsset(temp, IntroGliderPrefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            AssetDatabase.SaveAssets();
            return saved;
        }

        public static SimpleCheckpoint RebuildZone0_LandingCove(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Adventure_00_LandingCove");
            Physics.SyncTransforms();

            var startFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0ClimbCtrl, -134f).Grounded();
            var cp0 = CreateCheckpoint(root, "Checkpoint_0_Start", 0,
                startFrame.Offset(0f, 0f, 0.05f),
                startFrame.Offset(-2.2f, 0f, 0.15f),
                startFrame.Offset(+2.2f, 0f, 0.15f),
                isInitial: true, rot: startFrame.YawRot);
            var bc0 = cp0.GetComponent<BoxCollider>();
            if (bc0 != null) bc0.size = new Vector3(26f, 5f, 12f);

            var gliderFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0ClimbCtrl, -141f).Grounded();
            Quaternion gliderRot = Quaternion.Euler(6f, gliderFrame.YawDeg, 0f);
            var gliderPrefab = EnsureIntroGliderPrefab(palette);
            if (gliderPrefab != null)
            {
                var gliderGO = (GameObject)PrefabUtility.InstantiatePrefab(gliderPrefab, root);
                gliderGO.name = "Ch2_IntroGlider_Vehicle";
                gliderGO.transform.SetPositionAndRotation(gliderFrame.Offset(0f, 0f, 0.03f), gliderRot);
            }
            else
            {
                InstantiateSnowProp("Ch2_WoodenGlider", root, "Ch2_IntroGlider_Vehicle",
                    gliderFrame.Offset(0f, 0f, 0.03f), gliderRot, true, palette);
            }

            // Beat 0A (Climb 1: Z = -95..-83, Y = 3.8 -> 5.4m): Grounded Co-op Plates (▼ + ■) + Rising Stone-Wood Bridge!
            float p1Y = Chapter2LaneSymmetry.MaxFloorY(-1.9f, -95.6f, 1.25f, 3.84f) + 0.06f;
            float p2Y = Chapter2LaneSymmetry.MaxFloorY(1.9f, -95.6f, 1.25f, 3.84f) + 0.06f;
            float signY = Chapter2LaneSymmetry.SnapFloorY(-5.4f, -95.2f, 5.05f) + 2.0f;
            BuildTwinSymbolRisingBridge(root, "Z0_Climb_RisingBridge",
                plate1Pos: new Vector3(-1.9f, p1Y, -95.6f), icon1: "▼",
                plate2Pos: new Vector3(1.9f, p2Y, -95.6f), icon2: "■",
                closedWorldPos: new Vector3(0f, 2.58f, -86.5f),
                openWorldPos: new Vector3(0f, 4.38f, -86.5f),
                bridgeEuler: new Vector3(-11.5f, 0f, 0f),
                bridgeSize: new Vector3(7.2f, 0.46f, 10.6f),
                signPos: new Vector3(-5.4f, signY, -95.2f),
                signRot: Quaternion.Euler(0f, 14f, 0f),
                signText: "GERBANG PENDAKIAN\n<size=72%>Injak simbol ▼ + ■ bersama untuk menaikkan jembatan tebing!</size>",
                palette: palette);

            var cp0bFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0UpperClimbCtrl, -74f).Grounded();
            CreateCheckpoint(root, "Checkpoint_0B_MidClimb", 0,
                cp0bFrame.Offset(0f, 0f, 0.08f),
                cp0bFrame.Offset(-2.0f, 0f, 0.10f),
                cp0bFrame.Offset(+2.0f, 0f, 0.10f),
                isSubCheckpoint: true, rot: cp0bFrame.YawRot);

            // Beat 0B (Climb 2: Z = -68..-24, Y = 5.6 -> 10.6m): Shared 1.5x Cracked Ice Boulder -> Ice Geyser to Pine Summit!
            var boulderFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0UpperClimbCtrl, -56f).Grounded();
            BuildBreakableIceWall(root, "Z0_Climb_CrackedBoulder",
                boulderFrame.Offset(0f, 0f, 1.05f), new Vector3(9.4f, 3.6f, 1.8f), boulderFrame.YawRot, palette);

            var geyserFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0UpperClimbCtrl, -38.5f).Grounded();
            var geyserAim = Chapter2LaneSymmetry.FrameBetween(geyserFrame.Center, new Vector3(-2f, 10.6f, -16f));
            InstantiateSnowIceGeyser(root, "Z0_Summit_IceGeyser",
                pos: geyserFrame.Offset(0f, 0f, 0.05f), rot: geyserAim.YawRot,
                bounceVel: 13.8f, fwdBoost: 6.4f, scale: new Vector3(1.55f, 1.15f, 1.55f), palette: palette);

            // Beat 0C (Pine Summit Z = -16, Y = 10.6m -> Natural Downhill Slide Chute Z = +2..+38 -> Alpine Bridge -> SnowKeep Z = 70)
            var sumSignFrame = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0DescentCtrl, -6f);
            Vector3 sumSignPos = sumSignFrame.Offset(-6.2f, 0f, 0f);
            sumSignPos.y = Chapter2LaneSymmetry.SnapFloorY(sumSignPos.x, sumSignPos.z, 10.5f) + 1.85f;
            CreateSimpleSign(root, "Z0_SummitSign", sumSignPos, Quaternion.Euler(0f, sumSignFrame.YawDeg + 18f, 0f),
                "PUNCAK HUTAN SALJU\n<size=72%>Meluncur turun lewat jalur es menuju Menara Salju!</size>", palette);

            BuildSlideStripVisual(root, "Z0_Downhill_IceSlide_A", new Vector3(0f, 10.50f, 2f), new Vector3(4f, 7.10f, 20f), 4.2f, palette["Mat_Ch2_IceCyan"]);
            BuildSlideStripVisual(root, "Z0_Downhill_IceSlide_B", new Vector3(4f, 7.10f, 20f), new Vector3(0f, 3.70f, 38f), 4.2f, palette["Mat_Ch2_IceCyan"]);

            InstantiateSnowProp("Ch2_Reunion_SnowKeep", root, "Ch2_Reunion_SnowKeep",
                new Vector3(0f, 1.15f, 70f), Quaternion.identity, false, palette);

            return cp0;
        }

        // =========================================================================
        // ZONE 1: GOA ES CAVERN, TIGHT PENDULUMS & SUB-ZERO CANYON (Z = 70 .. 490)
        // =========================================================================

        public static void RebuildZone1_IceCavern(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Adventure_01_IceCavern");

            Vector3 gateHinge = new Vector3(-4.290f, 1.60f, 119.338f);
            var gateFrame = Chapter2LaneSymmetry.FrameFromYaw(gateHinge, 22.78f);

            var cp1Frame = gateFrame.Offset(0f, -25.0f, 0f);
            cp1Frame.y = Chapter2LaneSymmetry.SnapFloorY(cp1Frame.x, cp1Frame.z, 1.4f);
            var cp1LF = Chapter2LaneSymmetry.FrameFromYaw(cp1Frame, 22.78f);
            CreateCheckpoint(root, "Checkpoint_1_Adv1", 1,
                cp1LF.Center, cp1LF.Offset(-2.2f), cp1LF.Offset(+2.2f), rot: cp1LF.YawRot);

            // Beat 1A: Entrance Plates (▼ + ■) simetris tegak lurus sumbu gerbang Goa Es (yaw 22.78°)
            Vector3 p1Raw = gateFrame.Offset(-3.8f, -16.8f);
            Vector3 p2Raw = gateFrame.Offset(+3.8f, -16.8f);
            Vector3 sign1Raw = gateFrame.Offset(-8.6f, -18.0f);
            p1Raw.y = Chapter2LaneSymmetry.MaxFloorY(p1Raw.x, p1Raw.z, 1.25f, 1.4f) + 0.06f;
            p2Raw.y = Chapter2LaneSymmetry.MaxFloorY(p2Raw.x, p2Raw.z, 1.25f, 1.4f) + 0.06f;
            sign1Raw.y = Chapter2LaneSymmetry.SnapFloorY(sign1Raw.x, sign1Raw.z, 1.4f) + 1.95f;

            BuildTwinSymbolDrawbridge(root, "Adv1_GoaEsEntrance_Plates",
                plate1Pos: p1Raw, icon1: "▼",
                plate2Pos: p2Raw, icon2: "■",
                hingeWorldPos: gateHinge,
                bridgeEulerClosed: new Vector3(89f, 22.78f, 0f),
                bridgeEulerOpen: new Vector3(0f, 22.78f, 0f),
                bridgeSize: new Vector3(9.6f, 0.56f, 13.0f),
                bridgeLocalCenterOffset: new Vector3(0f, -0.28f, -6.50f),
                signPos: sign1Raw,
                signText: "PINTU GOA ES\n<size=72%>Injak simbol ▼ + ■ bersama untuk membuka gerbang goa!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 36f, 0f));

            // Beat 1B: Inside Goa Es — 10 Floating Jagged Ice Blocks sejajar sumbu ruang goa (11.5,126.5)->(32,132)
            Vector3 caveTileDir = new Vector3(20.5f, 0f, 5.5f).normalized;
            BuildPatternTilesFromCh1(root, "Adv1_GoaEs_CrystalPatternTiles",
                startPos: new Vector3(11.5f, 1.6f, 126.5f), stepDir: caveTileDir,
                rows: 5, spacing: 4.5f, palette: palette, useFloatingIceBlocks: true);

            // Beat 1C: Tightened Crystal Cavern Causeway — 3 Counter-Phase Glacial Pendulums tepat di tengah & tegak lurus kurva goa
            var pend1F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 158f).Grounded();
            var pend2F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 176f).Grounded();
            var pend3F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 194f).Grounded();
            InstantiateGlacialPendulum(root, "Adv1_GoaEs_IcePendulum_1", pend1F.Center, pend1F.YawRot, 1.85f, 0.0f, palette);
            InstantiateGlacialPendulum(root, "Adv1_GoaEs_IcePendulum_2", pend2F.Center, pend2F.YawRot, 1.95f, 3.14f, palette);
            InstantiateGlacialPendulum(root, "Adv1_GoaEs_IcePendulum_3", pend3F.Center, pend3F.YawRot, 2.10f, 1.57f, palette);

            var cp1bF = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 214f).Grounded();
            CreateCheckpoint(root, "Checkpoint_1B_CaveMid", 1,
                cp1bF.Center, cp1bF.Offset(-2.0f), cp1bF.Offset(+2.0f), isSubCheckpoint: true, rot: cp1bF.YawRot);

            // Beat 1D: Sub-Zero Lock Corridor (mengikuti tangen kurva keluar Goa Es — tidak lagi miring +34°!)
            var wall1F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 228f).Grounded();
            BuildBreakableIceWall(root, "Adv1_GoaEs_BreakableIceWall", wall1F.Offset(0f, 0f, 1.65f), new Vector3(10.6f, 3.8f, 1.6f), wall1F.YawRot, palette);

            var slab1F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 244f).Grounded();
            var slab2F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 258f).Grounded();
            BuildSlidingMonolith(root, "Adv1_GoaEs_SlideSlab_1", slab1F.Offset(0f, 0f, 2.15f), new Vector3(5.6f, 4.4f, 1.3f), slab1F.YawRot, new Vector3(4.8f, 0f, 0f), 0.65f, 0.0f, palette);
            BuildSlidingMonolith(root, "Adv1_GoaEs_SlideSlab_2", slab2F.Offset(0f, 0f, 2.15f), new Vector3(5.6f, 4.4f, 1.3f), slab2F.YawRot, new Vector3(4.8f, 0f, 0f), 0.65f, 0.5f, palette);

            var portalF = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 276f).Grounded();
            InstantiateFrostArchBeam(root, "Adv1_GoaEs_FrostExitPortal", portalF.Center, portalF.YawRot, false, 2.55f, 10.6f, palette);

            // Beat 1E: Extended Exit Gorge — Grounded Thermal Geyser Pillar + Rising Ice-Stone Bridge (menggantikan seesaw melayang!)
            BuildThermalGeyserAndRisingAssistBridge(root, palette);

            var exitPendF = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1ExitRibbonCtrl, 412f).Grounded();
            InstantiateGlacialPendulum(root, "Adv1_Exit_GlacialPendulum", exitPendF.Center, exitPendF.YawRot, 1.95f, 0.7f, palette);

            var exitGeyserPos = new Vector3(12f, 2.12f, 454f);
            var exitGeyserAim = Chapter2LaneSymmetry.FrameBetween(exitGeyserPos, new Vector3(18f, 0.45f, 476f));
            InstantiateSnowIceGeyser(root, "Adv1_Exit_IceGeyser",
                pos: exitGeyserPos, rot: exitGeyserAim.YawRot,
                bounceVel: 14.5f, fwdBoost: 7.4f, scale: new Vector3(1.55f, 1.15f, 1.55f), palette: palette);

            // Ambient ice/amber lights tepat di tengah langit-langit kurva Goa Es (Z = 128..276)
            float[] caveLightZs = { 129f, 166f, 204f, 246f, 276f };
            for (int i = 0; i < caveLightZs.Length; i++)
            {
                Vector3 lPos = i == 0
                    ? new Vector3(16f, 6.8f, 129f)
                    : Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, caveLightZs[i]).Grounded(5.0f).Center;
                var lGo = new GameObject($"GoaEs_AmbientGlow_{i + 1}");
                lGo.transform.SetParent(root, false);
                lGo.transform.position = lPos;
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = (i % 2 == 0) ? new Color(0.32f, 0.88f, 1.0f) : new Color(1.0f, 0.68f, 0.28f);
                l.range = 28f;
                l.intensity = 8.5f;
                l.shadows = LightShadows.None;
            }
        }

        // =========================================================================
        // ZONE 2: GLACIAL GORGE, ACTION SLED RAFT, PINE CHASM LOGS, PING-PONG & CRYO MAZE (Z = 900 .. 1350)
        // =========================================================================

        public static void RebuildZone2_GlacialGorge(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Adventure_02_GlacialGorge");

            // Beat 2A: Action River Sled Raft (Z = 920 -> 1000) segaris penuh sesuai vektor jalur sungai
            var riverF = Chapter2LaneSymmetry.FrameBetween(new Vector3(28f, -1.6f, 920f), new Vector3(66f, -1.6f, 1000f), 0.0f);
            var raftGO = InstantiateSnowProp("Ch2_Snow_SledRaft", root, "Adv2_CoopRiverRaft",
                riverF.Center, riverF.YawRot, false, palette);
            var raftCol = raftGO.AddComponent<BoxCollider>();
            raftCol.size = new Vector3(4.2f, 1.0f, 5.6f);
            raftCol.center = new Vector3(0f, 0.35f, 0f);
            var raftRb = raftGO.AddComponent<Rigidbody>();
            raftRb.isKinematic = true;
            var raft = raftGO.AddComponent<CoopMovingRaft>();
            raft.Configure(new Vector3(38f, 0f, 80f), 7.2f, null);

            var riverArchF = Chapter2LaneSymmetry.FrameBetween(new Vector3(28f, -0.85f, 920f), new Vector3(66f, -0.85f, 1000f), 0.30f);
            var riverPend1F = Chapter2LaneSymmetry.FrameBetween(new Vector3(28f, -1.4f, 920f), new Vector3(66f, -1.4f, 1000f), 0.55f);
            var riverPend2F = Chapter2LaneSymmetry.FrameBetween(new Vector3(28f, -1.4f, 920f), new Vector3(66f, -1.4f, 1000f), 0.80f);
            InstantiateFrostArchBeam(root, "Adv2_River_FrostArch_Portal", riverArchF.Center, riverArchF.YawRot, true, 2.85f, 13.5f, palette);
            InstantiateGlacialPendulum(root, "Adv2_River_GlacialPendulum_1", riverPend1F.Center, riverPend1F.YawRot, 1.75f, 0.0f, palette);
            InstantiateGlacialPendulum(root, "Adv2_River_GlacialPendulum_2", riverPend2F.Center, riverPend2F.YawRot, 1.90f, 3.14f, palette);

            var cp4F = Chapter2LaneSymmetry.FrameFromYaw(new Vector3(68f, 1.4f, 1015f), -26f);
            CreateCheckpoint(root, "Checkpoint_4_Adv2", 4, cp4F.Center, cp4F.Offset(-2.0f), cp4F.Offset(+2.0f), rot: cp4F.YawRot);

            // Beat 2B: 3 Rotating Snow-Crusted Pine Logs berpusat tepat di garis tengah tiap celah antar-plaza
            var log1F = Chapter2LaneSymmetry.FrameBetween(new Vector3(55f, 2.05f, 1030f), new Vector3(43f, 2.05f, 1054f), 0.5f);
            var log2F = Chapter2LaneSymmetry.FrameBetween(new Vector3(43f, 2.25f, 1054f), new Vector3(29f, 2.25f, 1080f), 0.5f);
            var log3F = Chapter2LaneSymmetry.FrameBetween(new Vector3(29f, 2.35f, 1080f), new Vector3(16f, 2.35f, 1106f), 0.5f);
            InstantiateFrostPineLog(root, "Adv2_FrostPineLog_1", log1F.Center, log1F.YawRot, 40f, palette);
            InstantiateFrostPineLog(root, "Adv2_FrostPineLog_2", log2F.Center, log2F.YawRot, -45f, palette);
            InstantiateFrostPineLog(root, "Adv2_FrostPineLog_3", log3F.Center, log3F.YawRot, 48f, palette);

            var cp4bF = Chapter2LaneSymmetry.FrameFromYaw(new Vector3(14f, 2.2f, 1118f), -24f);
            CreateCheckpoint(root, "Checkpoint_4B_StairsBase", 4, cp4bF.Center, cp4bF.Offset(-2.0f), cp4bF.Offset(+2.0f), isSubCheckpoint: true, rot: cp4bF.YawRot);

            // Beat 2C: Rhythmic Dual Ice Geyser Ascent membidik pusat plaza berikutnya + Cryo Drawbridge simetris
            var g1Pos = new Vector3(12f, 2.3f, 1126f);
            var g2Pos = new Vector3(4f, 5.85f, 1149f);
            InstantiateSnowIceGeyser(root, "Adv2_Climb_IceGeyser_1", g1Pos, Chapter2LaneSymmetry.FrameBetween(g1Pos, g2Pos).YawRot, 13.0f, 5.2f, new Vector3(1.5f, 1.15f, 1.5f), palette);
            InstantiateSnowIceGeyser(root, "Adv2_Climb_IceGeyser_2", g2Pos, Chapter2LaneSymmetry.FrameBetween(g2Pos, new Vector3(-2f, 7.6f, 1166f)).YawRot, 12.0f, 4.4f, new Vector3(1.5f, 1.15f, 1.5f), palette);

            var cryo1F = Chapter2LaneSymmetry.FrameBetween(new Vector3(-2f, 7.6f, 1166f), new Vector3(-8f, 8.8f, 1182f), 0.0f);
            Vector3 orb1Pos = cryo1F.Offset(+2.6f, -1.5f); orb1Pos.y = Chapter2LaneSymmetry.SnapFloorY(orb1Pos.x, orb1Pos.z, 7.6f) + 0.05f;
            Vector3 sock1Pos = cryo1F.Offset(-2.6f, 0.5f); sock1Pos.y = Chapter2LaneSymmetry.SnapFloorY(sock1Pos.x, sock1Pos.z, 7.6f);
            Vector3 sign1Cryo = cryo1F.Offset(+4.6f, -2.2f); sign1Cryo.y = Chapter2LaneSymmetry.SnapFloorY(sign1Cryo.x, sign1Cryo.z, 7.6f) + 1.85f;
            BuildCryoDrawbridgePuzzle(root, "Adv2_Climb_CryoDrawbridge",
                orbPos: orb1Pos,
                socketPos: sock1Pos,
                hingeWorldPos: new Vector3(-8.0f, 8.8f, 1182f),
                closedEuler: new Vector3(86f, cryo1F.YawDeg, 0f),
                openEuler: new Vector3(-4.2f, cryo1F.YawDeg, 0f),
                deckSize: new Vector3(5.6f, 0.46f, 16.8f),
                signPos: sign1Cryo,
                signText: "ALTAR JEMBATAN CRYO\n<size=72%>Olly pasang Inti Cryo ke Altar untuk menurunkan jembatan!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, cryo1F.YawDeg - 16f, 0f));

            var accF = Chapter2LaneSymmetry.FrameBetween(new Vector3(-10f, 8.8f, 1196f), new Vector3(-14f, 12.2f, 1228f), 0.5f);
            InstantiateSnowProp("Ch2_AccordionRamp", root, "Adv2_Climb_AccordionRamp",
                new Vector3(-13f, 8.8f, 1212f), accF.YawRot, true, palette);

            BuildFoldingOrigamiBridge(root, "Adv2_FoldingSnowBridge",
                startPos: new Vector3(-10f, 11.8f, 1234f), endPos: new Vector3(20f, 10.2f, 1266f), tileCount: 8, palette: palette);

            // Beat 2D: Cryo Core Through Moving Frost Maze -> Hinged Drawbridge to Station B2 (Z = 1350)
            var mazeSlabF = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv2MazeCtrl, 1312f).Grounded();
            BuildSlidingMonolith(root, "Adv2_CryoMaze_SlideSlab", mazeSlabF.Offset(0f, 0f, 2.0f), new Vector3(5.2f, 4.0f, 1.2f), mazeSlabF.YawRot, new Vector3(4.5f, 0f, 0f), 0.62f, 0f, palette);

            var gate2F = Chapter2LaneSymmetry.FrameBetween(new Vector3(46f, 1.8f, 1327f), new Vector3(58f, 0.45f, 1348f), 0.0f);
            Vector3 orb2Pos = new Vector3(26f, Chapter2LaneSymmetry.SnapFloorY(26f, 1296f, 4.2f) + 0.05f, 1296f);
            Vector3 sock2Pos = gate2F.Offset(-2.8f, -1.0f); sock2Pos.y = Chapter2LaneSymmetry.SnapFloorY(sock2Pos.x, sock2Pos.z, 2.4f);
            BuildCryoDrawbridgePuzzle(root, "Adv2_CryoBridgeGate",
                orbPos: orb2Pos,
                socketPos: sock2Pos,
                hingeWorldPos: new Vector3(57.5f, 0.45f, 1347f),
                closedEuler: new Vector3(86f, gate2F.YawDeg, 0f),
                openEuler: new Vector3(5.0f, gate2F.YawDeg, 0f),
                deckSize: new Vector3(5.6f, 0.46f, 22.8f),
                signPos: null, signText: null,
                palette: palette);
        }

        // =========================================================================
        // ZONE 3: BLIZZARD CLIFFS, PARALLEL CONDUIT LOCK & BLIZZARD TURBIN (Z = 1770 .. 2240)
        // (TANPA ChasingFrostLog — Rintangan salju murni berkesulitan tinggi!)
        // =========================================================================

        public static void RebuildZone3_BlizzardCliffs(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Adventure_03_BlizzardCliffs");

            Vector3 g3Pos = new Vector3(48f, 1.45f, 1790f);
            var g3Aim = Chapter2LaneSymmetry.FrameBetween(g3Pos, new Vector3(26f, 4.8f, 1818f));
            InstantiateSnowIceGeyser(root, "Adv3_EntryGeyser", g3Pos, g3Aim.YawRot, 16.5f, 7.5f, new Vector3(1.6f, 1.15f, 1.6f), palette);

            var cp7F = Chapter2LaneSymmetry.FrameBetween(new Vector3(26f, 4.8f, 1818f), new Vector3(64f, 5.2f, 1854f), 0.0f);
            CreateCheckpoint(root, "Checkpoint_7_Adv3", 7, cp7F.Center, cp7F.Offset(-2.0f), cp7F.Offset(+2.0f), rot: cp7F.YawRot);

            // Beat 3A: 90° Blizzard Crosswind Switchbacks — tepat mengikuti sumbu masing-masing dermaga kayu!
            var wind1F = Chapter2LaneSymmetry.FrameBetween(new Vector3(28f, 4.85f, 1822f), new Vector3(64f, 5.2f, 1854f), 0.5f);
            var wind2F = Chapter2LaneSymmetry.FrameBetween(new Vector3(62f, 5.25f, 1862f), new Vector3(36f, 6.4f, 1898f), 0.5f);
            InstantiateCh1WindZone(root, "Adv3_BlizzardWind_1", wind1F.Center, wind1F.YawRot, Vector3.right, 8.2f, palette);
            InstantiateCh1WindZone(root, "Adv3_BlizzardWind_2", wind2F.Center, wind2F.YawRot, Vector3.left, 8.6f, palette);

            // Beat 3B: Guarded Sequence Drawbridge (● -> ▼ -> ■) simetris di pusat plaza (48, 1924) menghadap jembatan (52, 1948)
            var seqHubF = Chapter2LaneSymmetry.FrameBetween(new Vector3(48f, 7.6f, 1922f), new Vector3(52f, 8.0f, 1948f), 0.0f);
            Vector3 sp1 = seqHubF.Offset(-3.8f, -3.5f); sp1.y = Chapter2LaneSymmetry.MaxFloorY(sp1.x, sp1.z, 1.2f, 7.6f) + 0.06f;
            Vector3 sp2 = seqHubF.Offset(0.0f, -3.5f); sp2.y = Chapter2LaneSymmetry.MaxFloorY(sp2.x, sp2.z, 1.2f, 7.6f) + 0.06f;
            Vector3 sp3 = seqHubF.Offset(+3.8f, -3.5f); sp3.y = Chapter2LaneSymmetry.MaxFloorY(sp3.x, sp3.z, 1.2f, 7.6f) + 0.06f;
            Vector3 seqSignPos = seqHubF.Offset(-7.2f, -3.5f); seqSignPos.y = Chapter2LaneSymmetry.SnapFloorY(seqSignPos.x, seqSignPos.z, 7.6f) + 1.95f;
            Vector3 guardSlabPos = seqHubF.Offset(0f, +3.2f);
            guardSlabPos.y = Chapter2LaneSymmetry.SnapFloorY(guardSlabPos.x, guardSlabPos.z, 7.6f) + 1.4f;

            BuildSlidingMonolith(root, "Adv3_PlateGuardSlab",
                guardSlabPos,
                new Vector3(2.8f, 2.8f, 1.0f), seqHubF.YawRot, new Vector3(4.6f, 0f, 0f), 0.58f, 0f, palette);
            BuildSequenceDrawbridge(root, "Adv3_SequenceDrawbridge",
                p1: sp1, i1: "●",
                p2: sp2, i2: "▼",
                p3: sp3, i3: "■",
                hingeWorldPos: new Vector3(52f, 8.0f, 1948f),
                closedEuler: new Vector3(85f, 0f, 0f),
                openEuler: new Vector3(-22f, 0f, 0f),
                deckSize: new Vector3(7.6f, 0.45f, 16.0f),
                deckOffset: new Vector3(0f, -0.22f, -8.0f),
                signPos: seqSignPos,
                signText: "URUTAN IKON BADAI:\n<size=115%>1. ●  ->  2. ▼  ->  3. ■</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, seqHubF.YawDeg + 18f, 0f));

            // Tight 5.0m Slammer Corridor (Z = 1954..2008) — berpusat di X = 52
            InstantiateGlacialPendulum(root, "Adv3_Corridor_Pendulum_1", new Vector3(52f, 8.0f, 1962f), Quaternion.identity, 2.0f, 0.0f, palette);
            BuildSlidingMonolith(root, "Adv3_Corridor_SlideSlab", new Vector3(52f, 10.2f, 1980f), new Vector3(5.4f, 4.4f, 1.2f), Quaternion.identity, new Vector3(4.8f, 0f, 0f), 0.72f, 0.25f, palette);
            InstantiateGlacialPendulum(root, "Adv3_Corridor_Pendulum_2", new Vector3(52f, 8.0f, 1998f), Quaternion.identity, 2.15f, 3.14f, palette);

            // Beat 3C: Parallel Cliffside Conduit Unlock (X=41 & X=63 simetris mengapit sumbu X=52)
            CreateCheckpoint(root, "Checkpoint_7B_ConduitStart", 7, new Vector3(52f, 8.0f, 2014f), new Vector3(49f, 8.0f, 2014f), new Vector3(55f, 8.0f, 2014f), isSubCheckpoint: true);
            BuildParallelConduitPuzzle(root, palette);

            // Beat 3D: Blizzard Turbin Summit (Ch2_BlizzardWindTurbin) + tombol L/R simetris terhadap arah ke Sky Rings!
            var turbinF = Chapter2LaneSymmetry.FrameBetween(new Vector3(56f, 8.0f, 2138f), new Vector3(60f, 8.0f, 2162f), 0.5f).Grounded();
            var turbinGO = InstantiateSnowProp("Ch2_BlizzardWindTurbin", root, "Adv3_DualWindBeacon", turbinF.Center, turbinF.YawRot, false, palette);
            Vector3 btnLPos = turbinF.Offset(-4.8f); btnLPos.y = Chapter2LaneSymmetry.SnapFloorY(btnLPos.x, btnLPos.z, 8.0f);
            Vector3 btnRPos = turbinF.Offset(+4.8f); btnRPos.y = Chapter2LaneSymmetry.SnapFloorY(btnRPos.x, btnRPos.z, 8.0f);
            var btnL = CreateSlamButtonActor(root, "Adv3_DualBtn_L", btnLPos, false, palette);
            var btnR = CreateSlamButtonActor(root, "Adv3_DualBtn_R", btnRPos, false, palette);
            btnL.ConfigureBehavior(false, true, 1.15f);
            btnR.ConfigureBehavior(false, true, 1.15f);

            var updraftCol = new GameObject("UpdraftTrigger").AddComponent<BoxCollider>();
            updraftCol.transform.SetParent(turbinGO.transform, false);
            updraftCol.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            updraftCol.size = new Vector3(7.5f, 12f, 7.5f);
            updraftCol.isTrigger = true;

            var gen = turbinGO.AddComponent<DualSlamWindGenerator>();
            var blades = FindChildByPrefix(turbinGO.transform, "Ch2_BlizzardWindTurbin_Blades");
            gen.Configure(btnL, btnR, blades, updraftCol, null, null, 15.0f, new Vector3(4.5f, 0f, 12.5f), 1.15f, 16.5f);

            var ringAim = Chapter2LaneSymmetry.FrameBetween(new Vector3(60f, 13f, 2162f), new Vector3(72f, 13f, 2206f));
            for (int r = 0; r < 5; r++)
            {
                float t = r / 4f;
                string ringName = $"Adv3_SkyBoostRing_{r + 1}";
                CreateSkyRing(root, ringName,
                    new Vector3(Mathf.Lerp(60f, 72f, t), 13.0f + Mathf.Sin(t * Mathf.PI) * 3.2f, 2162f + r * 11f),
                    Quaternion.Euler(46f, ringAim.YawDeg, 0f),
                    (r % 2 == 0) ? palette["Mat_Ch2_CoralCyan"] : palette["Mat_Ch2_ChevronGold"]);
            }
            gen.ConfigureNaturalWindThrow(new Vector3(82.0f, 3.8f, 2224.0f), 16.5f);
        }

        // =========================================================================
        // ZONE 4: MUTUAL-DEPENDENCY Y-FORK FROST-MELT FINALE (Z = 2810 .. 3170)
        // =========================================================================

        public static void RebuildZone4_FrostMeltFinale(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Adventure_04_FrostMeltFinale");

            CreateCheckpoint(root, "Checkpoint_10_Delta", 10, new Vector3(92f, 1.4f, 2828f), new Vector3(89f, 1.4f, 2828f), new Vector3(95f, 1.4f, 2828f));

            // Mutual-Dependency Co-op Y-Fork: West (Poly) & East (Olly) simetris mengikuti arah masing-masing cabang!
            var wGeyF = Chapter2LaneSymmetry.FrameBetween(new Vector3(92f, 2.2f, 2874f), new Vector3(62f, 2.4f, 2920f), 0.60f);
            wGeyF.Center.y = Chapter2LaneSymmetry.SnapFloorY(wGeyF.Center.x, wGeyF.Center.z, 2.3f);
            var wGeyAim = Chapter2LaneSymmetry.FrameBetween(wGeyF.Center, new Vector3(62f, 2.4f, 2925.5f));
            InstantiateSnowIceGeyser(root, "Adv4_WestFork_IceGeyser", wGeyF.Center, wGeyAim.YawRot, 11.8f, 5.0f, new Vector3(1.5f, 1.1f, 1.5f), palette);

            BuildPatternTilesFromCh1(root, "Adv4_WestFork_PatternTiles", new Vector3(62f, 2.4f, 2925.5f), Vector3.forward, 6, 4.6f, palette, useFloatingIceBlocks: true);
            InstantiateFrostArchBeam(root, "Adv4_WestFork_CrawlArch", new Vector3(62f, 2.4f, 2992f), Quaternion.identity, false, 1.22f, 9.4f, palette);

            var eLog1F = Chapter2LaneSymmetry.FrameBetween(new Vector3(116f, 2.4f, 2912f), new Vector3(122f, 2.4f, 2942f), 0.5f);
            eLog1F.Center.y = 2.45f;
            InstantiateFrostPineLog(root, "Adv4_EastFork_Log1", eLog1F.Center, eLog1F.YawRot, 42f, palette);
            BuildSlidingMonolith(root, "Adv4_EastFork_SlideSlab_1", new Vector3(122f, 4.6f, 2956f), new Vector3(5.2f, 4.4f, 1.2f), Quaternion.identity, new Vector3(4.8f, 0f, 0f), 0.65f, 0.0f, palette, true);
            BuildSlidingMonolith(root, "Adv4_EastFork_SlideSlab_2", new Vector3(122f, 4.6f, 2978f), new Vector3(5.2f, 4.4f, 1.2f), Quaternion.identity, new Vector3(4.8f, 0f, 0f), 0.65f, 0.5f, palette, true);

            var eLog2F = Chapter2LaneSymmetry.FrameBetween(new Vector3(122f, 2.4f, 2994f), new Vector3(114f, 2.4f, 3024f), 0.5f);
            eLog2F.Center.y = 2.45f;
            InstantiateFrostPineLog(root, "Adv4_EastFork_Log2", eLog2F.Center, eLog2F.YawRot, -44f, palette);

            // West Plate membuka Gerbang Timur yang kini TEGAK LURUS terhadap lengkungan cabang timur (-20.8°)!
            var eGateF = Chapter2LaneSymmetry.FrameBetween(new Vector3(114f, 2.4f, 3024f), new Vector3(92f, 2.4f, 3082f), 0.34f);
            Vector3 wPlate = new Vector3(62f, Chapter2LaneSymmetry.MaxFloorY(62f, 3014f, 1.2f, 2.4f) + 0.06f, 3014f);
            Vector3 wGateSign = new Vector3(56.6f, Chapter2LaneSymmetry.SnapFloorY(56.6f, 3012f, 2.4f) + 1.95f, 3012f);
            BuildSinglePlateBridge(root, "Adv4_WestUnlocksEastGate",
                platePos: wPlate, icon: "▲",
                hingeWorldPos: new Vector3(eGateF.Center.x, 4.6f, eGateF.Center.z),
                closedEuler: new Vector3(0f, eGateF.YawDeg, 0f), openEuler: new Vector3(0f, eGateF.YawDeg, -86f),
                deckSize: new Vector3(9.6f, 4.2f, 1.0f), deckOffset: Vector3.zero,
                signPos: wGateSign,
                signText: "BUKA JALUR TIMUR\n<size=72%>Injak ▲ agar rekan di timur bisa lewat!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 16f, 0f));

            // East Telekinesis Core menurunkan Jembatan Barat sejajar cabang barat (62,3024)->(66,3046) (+10.3°)
            var wDockF = Chapter2LaneSymmetry.FrameBetween(new Vector3(62f, 2.4f, 3024f), new Vector3(66f, 2.4f, 3046f), 1.0f);
            var eAltarHubF = Chapter2LaneSymmetry.FrameBetween(new Vector3(122f, 2.4f, 2994f), new Vector3(114f, 2.4f, 3024f), 1.0f);
            Vector3 orb4Pos = eAltarHubF.Offset(+3.2f, 1.5f); orb4Pos.y = Chapter2LaneSymmetry.SnapFloorY(orb4Pos.x, orb4Pos.z, 2.4f) + 0.05f;
            Vector3 sock4Pos = eAltarHubF.Offset(-3.2f, 3.5f); sock4Pos.y = Chapter2LaneSymmetry.SnapFloorY(sock4Pos.x, sock4Pos.z, 2.4f);
            Vector3 sign4Pos = eAltarHubF.Offset(-5.8f, 0.5f); sign4Pos.y = Chapter2LaneSymmetry.SnapFloorY(sign4Pos.x, sign4Pos.z, 2.4f) + 1.95f;
            BuildCryoDrawbridgePuzzle(root, "Adv4_WestGap_Dock",
                orbPos: orb4Pos,
                socketPos: sock4Pos,
                hingeWorldPos: new Vector3(wDockF.Center.x, 2.4f, wDockF.Center.z),
                closedEuler: new Vector3(86f, wDockF.YawDeg, 0f),
                openEuler: new Vector3(0f, wDockF.YawDeg, 0f),
                deckSize: new Vector3(5.4f, 0.46f, 22.0f),
                signPos: sign4Pos,
                signText: "TURUNKAN JEMBATAN BARAT\n<size=72%>Olly pasang Inti Cryo ke Altar!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, eAltarHubF.YawDeg, 0f));

            // Merge Plaza -> Twin Victory Plates (● + ■) simetris mengapit X=92, Papan di bahu kiri agar tidak menutup gerbang
            CreateCheckpoint(root, "Checkpoint_11_PreGate", 11, new Vector3(92f, 2.4f, 3095f), new Vector3(89f, 2.4f, 3095f), new Vector3(95f, 2.4f, 3095f), isSubCheckpoint: true);

            float vp1Y = Chapter2LaneSymmetry.MaxFloorY(88.5f, 3132f, 1.2f, 2.4f) + 0.06f;
            float vp2Y = Chapter2LaneSymmetry.MaxFloorY(95.5f, 3132f, 1.2f, 2.4f) + 0.06f;
            float vSignY = Chapter2LaneSymmetry.SnapFloorY(83.2f, 3132f, 2.4f) + 1.95f;
            BuildTwinSymbolDrawbridge(root, "Adv4_VictoryPlates_Gate",
                plate1Pos: new Vector3(88.5f, vp1Y, 3132f), icon1: "●",
                plate2Pos: new Vector3(95.5f, vp2Y, 3132f), icon2: "■",
                hingeWorldPos: new Vector3(92f, 4.6f, 3148f),
                bridgeEulerClosed: Vector3.zero, bridgeEulerOpen: new Vector3(-86f, 0f, 0f),
                bridgeSize: new Vector3(12.0f, 4.4f, 1.0f), bridgeLocalCenterOffset: Vector3.zero,
                signPos: new Vector3(83.2f, vSignY, 3132f),
                signText: "GERBANG FROST-MELT (2/2)\n<size=72%>Berdiri di ● & ■ bersama menuju Chapter 3!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 18f, 0f));

            var borderGate = InstantiateSnowProp("Ch2_BorderGate_ToCh3", root, "Ch2_BorderGate_ToCh3",
                new Vector3(92f, 2.4f, 3158f), Quaternion.identity, false, palette);
            var portalGO = new GameObject("Portal_To_Chapter3");
            portalGO.transform.SetParent(borderGate.transform, false);
            portalGO.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            var pCol = portalGO.AddComponent<BoxCollider>(); pCol.isTrigger = true; pCol.size = new Vector3(9f, 6f, 3f);
            var trig = portalGO.AddComponent<SceneTransitionTrigger>();
            trig.TargetSceneName = "SC_Chapter3-Revisi";
        }

        // =========================================================================
        // SNOW-NATIVE OBSTACLE INSTANTIATORS (BLENDER-FIRST FBX -> RUNTIME)
        // =========================================================================

        public static BouncyPadObstacle InstantiateSnowIceGeyser(
            Transform parent, string name, Vector3 pos, Quaternion rot, float bounceVel, float fwdBoost, Vector3 scale, Dictionary<string, Material> palette)
        {
            var go = InstantiateSnowProp("Ch2_IceGeyser_Pad", parent, name, pos, rot, false, palette);
            if (go == null) go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;

            var baseT = FindChildByPrefix(go.transform, "GeyserCrater_Base");
            if (baseT != null)
            {
                var bc = GetOrAdd<BoxCollider>(baseT.gameObject);
                bc.center = new Vector3(0f, 0.22f, 0f);
                bc.size = new Vector3(3.2f, 0.44f, 3.2f);
            }

            var capT = FindChildByPrefix(go.transform, "GeyserPad_Cap");
            var accT = FindChildByPrefix(go.transform, "GeyserSpring_Accord");
            if (capT != null)
            {
                var cc = GetOrAdd<BoxCollider>(capT.gameObject);
                cc.center = new Vector3(0f, 0.72f, 0f);
                cc.size = new Vector3(2.6f, 0.28f, 2.6f);
            }

            var trigCol = GetOrAdd<BoxCollider>(go);
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 0.90f, 0f);
            trigCol.size = new Vector3(2.7f, 0.72f, 2.7f);

            var pad = GetOrAdd<BouncyPadObstacle>(go);
            pad.NormalBounceVelocity = bounceVel;
            pad.SlamSuperBounceVelocity = bounceVel + 3.5f;
            pad.ForwardBoost = fwdBoost;
            if (capT != null) pad.SetVisual(capT, accT);
            return pad;
        }

        public static void InstantiateGlacialPendulum(
            Transform parent, string name, Vector3 pos, Quaternion rot, float speed, float phase, Dictionary<string, Material> palette)
        {
            var go = InstantiateSnowProp("Ch2_GlacialPendulum", parent, name, pos, rot, false, palette);
            if (go == null) return;

            // Keep stationary rock towers separate from oscillating PivotArm rigidbody so pillars never trigger knockback!
            var frameT = FindChildByPrefix(go.transform, "Ch2_GlacialPendulum_Frame");
            if (frameT != null)
            {
                foreach (float sx in new[] { -5.1f, 5.1f })
                {
                    var postCol = frameT.gameObject.AddComponent<BoxCollider>();
                    postCol.center = new Vector3(sx, 3.85f, 0f);
                    postCol.size = new Vector3(1.75f, 7.7f, 1.85f);
                }
            }

            var pivotT = FindChildByPrefix(go.transform, "PivotArm");
            var swingActor = new GameObject("PendulumSwingActor");
            swingActor.transform.SetParent(go.transform, false);
            swingActor.transform.localPosition = Vector3.zero;
            swingActor.transform.localRotation = Quaternion.identity;

            var rb = swingActor.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            if (pivotT != null)
            {
                pivotT.SetParent(swingActor.transform, worldPositionStays: true);
                var bladeT = FindChildByPrefix(pivotT, "Ch2_GlacialPendulum_CrystalBlade");
                if (bladeT != null)
                {
                    bladeT.localPosition = Vector3.zero;
                    bladeT.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
                // Attach collider directly on PivotArm (localRot=0, localPos=(0,7.6,0)) so blade hitbox always aligns cleanly regardless of baked FBX mesh Euler!
                var bc = GetOrAdd<BoxCollider>(pivotT.gameObject);
                bc.center = new Vector3(0f, -5.45f, 0f);
                bc.size = new Vector3(4.35f, 1.55f, 0.85f);
            }

            var sw = swingActor.AddComponent<SwingingPendulumObstacle>();
            if (pivotT != null) sw.PivotArm = pivotT;
            sw.SwingSpeed = speed;
            sw.PhaseOffset = phase;
            sw.MaxAngle = 30f;
        }

        public static void InstantiateCh1WeightSeesaw(
            Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 landingWorldPos, Dictionary<string, Material> palette)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ObstaclesPrefabDir}/Obstacle_WeightSeesaw.prefab");
            GameObject go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : new GameObject(name);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(1.15f, 1.15f, 1.35f);

            var lt = go.transform.Find("LandingTarget");
            if (lt != null) lt.position = landingWorldPos;

            ReskinPrefabPart(go.transform, "FulcrumCylinder", palette["Mat_Ch2_IndigoCliff"]);
            ReskinPrefabPart(go.transform, "PlankMesh", palette["Mat_Ch2_WinterWood"]);
            ReskinPrefabPart(go.transform, "LaunchPadVisual", palette["Mat_Ch2_CoralCyan"]);
            ReskinPrefabPart(go.transform, "SlamPadVisual", palette["Mat_Ch2_ChevronGold"]);
        }

        public static void InstantiateFrostPineLog(
            Transform parent, string name, Vector3 pos, Quaternion rot, float spinSpeed, Dictionary<string, Material> palette)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var capCol = go.AddComponent<CapsuleCollider>();
            capCol.direction = 2; // Along local Z across the chasm bridge
            capCol.radius = 0.72f;
            capCol.height = 6.2f;
            capCol.center = new Vector3(0f, 0.72f, 0f);

            var rl = go.AddComponent<RotatingLogObstacle>();
            rl.AngularSpeedDeg = spinSpeed;
            rl.TangentialDriftSpeed = 2.3f;

            var fbxInst = InstantiateSnowProp("Ch2_FrostPineLog", go.transform, "LogVisualWrapper", pos, rot, false, palette);
            if (fbxInst != null)
            {
                var logCyl = FindChildByPrefix(fbxInst.transform, "LogCylinder");
                if (logCyl != null)
                {
                    logCyl.SetParent(go.transform, false);
                    logCyl.name = "LogCylinder";
                    logCyl.localPosition = new Vector3(0f, 0.72f, 0f);
                    logCyl.localRotation = Quaternion.Euler(90f, 0f, 0f); // Align lengthwise cylinder axis with Z; rotates cleanly on self Y!
                    rl.SetVisual(logCyl);
                }
                UnityEngine.Object.DestroyImmediate(fbxInst);
            }
        }

        public static void InstantiateFrostArchBeam(
            Transform parent, string name, Vector3 pos, Quaternion rot, bool riverVariant, float clearanceY, float spanWidth, Dictionary<string, Material> palette)
        {
            string fbxName = riverVariant ? "Ch2_FrostArchBeam_River" : "Ch2_FrostArchBeam";
            var go = InstantiateSnowProp(fbxName, parent, name, pos, rot, false, palette);
            if (go == null) return;

            foreach (float sx in new[] { -spanWidth * 0.5f, spanWidth * 0.5f })
            {
                var sideCol = go.AddComponent<BoxCollider>();
                sideCol.center = new Vector3(sx, 1.9f, 0f);
                sideCol.size = new Vector3(2.2f, 3.8f, 2.5f);
            }
            var beamCol = go.AddComponent<BoxCollider>();
            beamCol.center = new Vector3(0f, clearanceY + 0.85f, 0f);
            beamCol.size = new Vector3(spanWidth + 0.6f, 1.7f, 2.1f);
        }

        public static void InstantiateCh1WindZone(
            Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 localDir, float speed, Dictionary<string, Material> palette)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ObstaclesPrefabDir}/Obstacle_WindZone_Tearaway.prefab");
            if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ObstaclesPrefabDir}/Obstacle_WindZone.prefab");
            GameObject go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : new GameObject(name);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = rot;

            // Remove Chapter 1 tropical jungle palm fan towers & floor indicators from snow chapter
            var toStrip = new List<GameObject>();
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t != go.transform && (t.name.Contains("CanyonFan") || t.name.Contains("WindFan") || t.name.Contains("Leaf") || t.name.Contains("WindFloorIndicator")))
                    toStrip.Add(t.gameObject);
            }
            for (int i = 0; i < toStrip.Count; i++)
            {
                if (toStrip[i] != null) UnityEngine.Object.DestroyImmediate(toStrip[i]);
            }

            // Spawn snow-native Ch2_SnowWindEmitter pair seated right onto the ±2.6m wooden pier edge!
            Vector3 blowDir = localDir.sqrMagnitude > 0.01f ? localDir.normalized : Vector3.right;
            Quaternion emitterRot = Quaternion.LookRotation(blowDir, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);
            foreach (float sz in new[] { -4.2f, 4.2f })
            {
                Vector3 localEmitterPos = blowDir * -2.25f + new Vector3(0f, 0.02f, sz);
                var emitterPos = pos + rot * localEmitterPos;
                InstantiateSnowProp("Ch2_SnowWindEmitter", go.transform, $"Ch2_SnowWindEmitter_{(sz < 0 ? "A" : "B")}",
                    emitterPos, rot * emitterRot, true, palette);
            }

            // Strip any CanyonFan_VerticalRotor / CanyonFan_VerticalRotor_Blades carried inside Ch2_SnowWindEmitter FBX too
            toStrip.Clear();
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t != go.transform && (t.name.Contains("CanyonFan") || t.name.Contains("WindFan") || t.name.Contains("Leaf") || t.name.Contains("WindFloorIndicator")))
                    toStrip.Add(t.gameObject);
            }
            for (int i = 0; i < toStrip.Count; i++)
            {
                if (toStrip[i] != null) UnityEngine.Object.DestroyImmediate(toStrip[i]);
            }

            var wz = go.GetComponent<PeriodicWindZoneObstacle>();
            if (wz != null)
            {
                var so = new SerializedObject(wz);
                var rotorsProp = so.FindProperty("sideFanRotors");
                if (rotorsProp != null && rotorsProp.isArray)
                {
                    rotorsProp.ClearArray();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                wz.LocalWindDirection = blowDir;
                wz.WindPushSpeed = speed;
                wz.AlwaysActive = false;
                var windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
                if (windSpellMat != null)
                {
                    wz.UseWindSpellSheet = true;
                    wz.CustomWindSpellMaterial = windSpellMat;
                }
                wz.RefreshStylizedWindVisuals(palette["Mat_Ch2_VioletWind"], palette["Mat_Ch2_SnowWhite"]);
            }
        }

        private static void BuildSlideStripVisual(Transform parent, string name, Vector3 startPos, Vector3 endPos, float width, Material mat)
        {
            Vector3 delta = endPos - startPos;
            float len = delta.magnitude;
            if (len < 0.1f) return;
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = name;
            strip.transform.SetParent(parent, false);
            strip.transform.position = (startPos + endPos) * 0.5f;
            strip.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            strip.transform.localScale = new Vector3(width, 0.06f, len + 0.4f);
            UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public static void BuildCryoDrawbridgePuzzle(
            Transform parent, string name,
            Vector3 orbPos, Vector3 socketPos,
            Vector3 hingeWorldPos, Vector3 closedEuler, Vector3 openEuler, Vector3 deckSize,
            Vector3? signPos, string signText, Dictionary<string, Material> palette, Quaternion? signRot = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var orbGO = InstantiateSnowProp("Ch2_CryoCore_Orb", root.transform, $"{name}_CryoCoreOrb", orbPos, Quaternion.identity, false, palette);
            orbGO.tag = "Telekinesable";
            var orbCol = orbGO.AddComponent<SphereCollider>();
            orbCol.radius = 1.0f;
            orbCol.center = new Vector3(0f, 0.86f, 0f);
            orbGO.AddComponent<Rigidbody>();
            var anchor = orbGO.AddComponent<TelekinesisAnchorItem>();

            var sockGO = InstantiateSnowProp("Ch2_FrozenRelic_Pedestal", root.transform, $"{name}_RelicPedestal", socketPos, Quaternion.identity, true, palette);
            var snapPt = new GameObject("OrbSnapPoint").transform;
            snapPt.SetParent(sockGO.transform, false);
            snapPt.localPosition = new Vector3(0f, 0.85f, 0f);
            anchor.Configure(snapPt, 2.5f, true, true, true);

            // Hinge at cliff lip facing closedEuler (hanging vertically down cliff), swinging up to openEuler (flat bridge)
            var pivot = new GameObject($"{name}_Pivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.position = hingeWorldPos;
            pivot.transform.localRotation = Quaternion.Euler(closedEuler);

            Vector3 deckLocalOffset = new Vector3(0f, -deckSize.y * 0.5f, deckSize.z * 0.5f);
            CreateDrawbridgeDeckMesh(pivot.transform, $"{name}_Deck", deckLocalOffset, deckSize, palette);

            var anim = pivot.AddComponent<AnimatedBridgeOrLadder>();
            anim.Configure(pivot.transform, pivot.transform.localPosition, openEuler, delayCollider: false);
            UnityEventTools.AddVoidPersistentListener(anchor.OnSnappedEvent, anim.Activate);

            if (signPos.HasValue && !string.IsNullOrEmpty(signText))
                CreateSimpleSign(root.transform, $"{name}_Sign", signPos.Value, signRot ?? Quaternion.Euler(0f, -20f, 0f), signText, palette);
        }

        private static void BuildParallelConduitPuzzle(Transform parent, Dictionary<string, Material> palette)
        {
            var root = new GameObject("Adv3_ParallelConduitLock");
            root.transform.SetParent(parent, false);

            // 1. West Ledge (Poly, X=41): Low Arch Crawl (0.333x) -> Plate drops Olly's East Barrier (Z=2046)
            InstantiateFrostArchBeam(root.transform, "Conduit_West_FrostArch", new Vector3(41f, 8.0f, 2036f), Quaternion.identity, false, 1.22f, 8.6f, palette);

            GameObject eastGate;
            var castleGatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/PF_Ch2_CastleBarrierGate.prefab")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawaySnowKit/Models/Props/Ch2_CastleBarrierGate.fbx");
            AnimatedBridgeOrLadder eastGateAnim;
            if (castleGatePrefab != null)
            {
                eastGate = (GameObject)PrefabUtility.InstantiatePrefab(castleGatePrefab, root.transform);
                eastGate.name = "Conduit_East_BarrierGate";
                eastGate.transform.position = new Vector3(63f, 8.0f, 2046f);
                eastGate.transform.localScale = new Vector3(0.85f, 0.90f, 1.0f);
                var shutter = eastGate.transform.Find("Ch2_CastleBarrierGate_Root/Gate_ShutterDoor")
                    ?? eastGate.transform.Find("Gate_ShutterDoor");
                eastGateAnim = eastGate.GetComponent<AnimatedBridgeOrLadder>() ?? eastGate.AddComponent<AnimatedBridgeOrLadder>();
                if (shutter != null)
                {
                    eastGateAnim.ConfigureGateShutter(shutter, shutter.localPosition, Vector3.zero, new Vector3(1f, 1f, 0.04f));
                }
            }
            else
            {
                eastGate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                eastGate.name = "Conduit_East_BarrierGate";
                eastGate.transform.SetParent(root.transform, false);
                eastGate.transform.position = new Vector3(63f, 10.2f, 2046f);
                eastGate.transform.localScale = new Vector3(8.8f, 4.4f, 1.0f);
                eastGate.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IceCyan"];
                eastGateAnim = eastGate.AddComponent<AnimatedBridgeOrLadder>();
                eastGateAnim.Configure(eastGate.transform, new Vector3(63f, 3.8f, 2046f), Vector3.zero, delayCollider: false);
            }

            float pWest1Y = Chapter2LaneSymmetry.MaxFloorY(41f, 2045f, 1.2f, 8.0f) + 0.06f;
            BuildSinglePlateBridge(root.transform, "Conduit_WestOpensEastGate",
                platePos: new Vector3(41f, pWest1Y, 2045f), icon: "●",
                hingeWorldPos: new Vector3(63f, 10.2f, 2046f),
                closedEuler: Vector3.zero, openEuler: new Vector3(0f, 0f, -86f),
                deckSize: new Vector3(0.01f, 0.01f, 0.01f), deckOffset: Vector3.zero,
                signPos: new Vector3(36.2f, 10.0f, 2044f),
                signText: "Jalur Paralel:\n<size=72%>Injak ● membukakan gerbang Olly di kanan!</size>",
                palette: palette, customActivateTarget: eastGateAnim,
                signRot: Quaternion.Euler(0f, 14f, 0f));

            // 2. East Ledge (Olly, X=63) places CryoCore into Relic Pedestal -> lowers West Hinged Drawbridge across Z=2052..2068!
            BuildCryoDrawbridgePuzzle(root.transform, "Conduit_EastDropsWestDrawbridge",
                orbPos: new Vector3(60.5f, 8.05f, 2070f),
                socketPos: new Vector3(65.5f, 8.0f, 2078f),
                hingeWorldPos: new Vector3(41f, 8.0f, 2068f),
                closedEuler: new Vector3(86f, 0f, 0f),
                openEuler: Vector3.zero,
                deckSize: new Vector3(6.2f, 0.46f, 16.5f),
                signPos: new Vector3(67.8f, 10.0f, 2072f),
                signText: "ALTAR KONDUIT:\n<size=72%>Olly pasang Inti Cryo untuk menurunkan jembatan rekan!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, -14f, 0f));

            // 3. West Ledge (Poly, X=41) smashes Cracked Ice Boulder (1.5x) & steps on ■ -> extends East Snow Bridge (Z=2088..2106)!
            BuildBreakableIceWall(root.transform, "Conduit_West_BreakWall", new Vector3(41f, 9.8f, 2078f), new Vector3(8.8f, 3.8f, 1.5f), Quaternion.identity, palette);
            float pWest2Y = Chapter2LaneSymmetry.MaxFloorY(41f, 2088f, 1.2f, 8.0f) + 0.06f;
            BuildSinglePlateBridge(root.transform, "Conduit_WestDropsEastDrawbridge",
                platePos: new Vector3(41f, pWest2Y, 2088f), icon: "■",
                hingeWorldPos: new Vector3(63f, 8.0f, 2106f),
                closedEuler: Vector3.zero, openEuler: Vector3.zero,
                deckSize: new Vector3(6.8f, 0.46f, 18.6f), deckOffset: new Vector3(0f, -0.23f, -9.3f),
                signPos: new Vector3(36.2f, 10.0f, 2088f),
                signText: "Pecahkan Es & Injak ■\n<size=72%>Turunkan jembatan es timur!</size>",
                palette: palette, useHorizontalSlideExtend: true,
                signRot: Quaternion.Euler(0f, 14f, 0f));
        }

        public static void BuildPatternTilesFromCh1(
            Transform parent, string name, Vector3 startPos, Vector3 stepDir, int rows, float spacing, Dictionary<string, Material> palette, bool useFloatingIceBlocks = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var tiles = new List<TimingPatternTilesObstacle.PatternTile>();

            for (int i = 0; i < rows; i++)
            {
                Vector3 rowCenter = startPos + stepDir * (i * spacing);
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    bool isGroupA = ((i + (lane > 0 ? 1 : 0)) % 2 == 0);
                    Vector3 offsetSide = Vector3.Cross(Vector3.up, stepDir).normalized * (lane * 2.1f);
                    Vector3 worldTilePos = rowCenter + offsetSide;
                    Quaternion worldTileRot = Quaternion.LookRotation(stepDir, Vector3.up);

                    GameObject tile;
                    Collider tileCol;
                    if (useFloatingIceBlocks)
                    {
                        tile = new GameObject($"IceTile_{i}_{(lane < 0 ? "L" : "R")}");
                        tile.transform.SetParent(root.transform, false);
                        tile.transform.position = worldTilePos;
                        tile.transform.rotation = worldTileRot;

                        var bc = tile.AddComponent<BoxCollider>();
                        bc.size = new Vector3(3.2f, 0.72f, 3.2f);
                        bc.center = new Vector3(0f, -0.35f, 0f);
                        tileCol = bc;

                        var visual = InstantiateSnowProp("Ch2_FloatingIceBlock", tile.transform, "FloatingIceVisual",
                            worldTilePos, Quaternion.identity, false, palette);
                        if (visual != null)
                        {
                            visual.transform.localPosition = Vector3.zero;
                            visual.transform.localRotation = Quaternion.Euler(0f, (i * 90f) + (lane > 0 ? 180f : 90f), 0f);
                            float icicleScaleY = 0.88f + ((i * 5 + (lane > 0 ? 2 : 0)) % 4) * 0.12f;
                            visual.transform.localScale = new Vector3(1f, icicleScaleY, 1f);
                        }
                    }
                    else
                    {
                        tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        tile.name = $"IceTile_{i}_{(lane < 0 ? "L" : "R")}";
                        tile.transform.SetParent(root.transform, false);
                        tile.transform.position = worldTilePos;
                        tile.transform.rotation = worldTileRot;
                        tile.transform.localScale = new Vector3(3.3f, 0.55f, 3.3f);
                        tile.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];
                        tileCol = tile.GetComponent<Collider>();
                    }

                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = "GlowCrystalBar";
                    bar.transform.SetParent(tile.transform, false);
                    if (useFloatingIceBlocks)
                    {
                        bar.transform.localPosition = new Vector3(0f, 0.035f, 0f);
                        bar.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                        bar.transform.localScale = new Vector3(1.15f, 0.08f, 1.15f);
                    }
                    else
                    {
                        bar.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                        bar.transform.localScale = new Vector3(0.75f, 0.14f, 0.45f);
                    }
                    UnityEngine.Object.DestroyImmediate(bar.GetComponent<Collider>());
                    var barMat = new Material(palette["Mat_Ch2_ChevronGold"]);
                    bar.GetComponent<Renderer>().sharedMaterial = barMat;

                    tiles.Add(new TimingPatternTilesObstacle.PatternTile
                    {
                        tileRoot = tile.transform,
                        barIndicatorRenderer = bar.GetComponent<Renderer>(),
                        solidCollider = tileCol,
                        isGroupA = isGroupA
                    });
                }
            }
            var comp = root.AddComponent<TimingPatternTilesObstacle>();
            comp.Configure(tiles, 2.45f);
        }

        private static GameObject CreateDrawbridgeDeckMesh(
            Transform parent, string name, Vector3 localOffset, Vector3 deckSize, Dictionary<string, Material> palette)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localOffset;

            var bc = holder.AddComponent<BoxCollider>();
            bc.size = deckSize;

            var fbxGo = InstantiateSnowProp("Ch2_TimberIce_BridgeDeck", holder.transform, "DrawbridgeVisual",
                Vector3.zero, Quaternion.identity, false, palette);
            if (fbxGo != null)
            {
                fbxGo.transform.localPosition = Vector3.zero;
                fbxGo.transform.localRotation = Quaternion.identity;
                fbxGo.transform.localScale = new Vector3(deckSize.x / 8.4f, Mathf.Max(0.75f, deckSize.y / 0.46f), deckSize.z / 12.0f);
            }
            else
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "DrawbridgeFallback";
                fallback.transform.SetParent(holder.transform, false);
                fallback.transform.localScale = deckSize;
                UnityEngine.Object.DestroyImmediate(fallback.GetComponent<Collider>());
                fallback.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IceCyan"];
            }
            return holder;
        }

        private static void BuildThermalGeyserAndRisingAssistBridge(Transform parent, Dictionary<string, Material> palette)
        {
            Vector3 pierEnd = new Vector3(-15.0f, 2.45f, 353.0f);
            Vector3 cliffEdge = new Vector3(-6.0f, 5.40f, 376.0f);
            var spanF = Chapter2LaneSymmetry.FrameBetween(pierEnd, cliffEdge, 0.5f);
            float horizDist = Vector2.Distance(new Vector2(pierEnd.x, pierEnd.z), new Vector2(cliffEdge.x, cliffEdge.z));
            float pitchDeg = -Mathf.Atan2(cliffEdge.y - pierEnd.y, horizDist) * Mathf.Rad2Deg;

            // 1. Pulau Pilar Batu-Es + Ice Geyser (berpijak kokoh ke dasar kolam Y=-2.95m di sisi kanan ujung dermaga)
            var geyserRoot = new GameObject("Adv1_Exit_ThermalPillarGeyser");
            geyserRoot.transform.SetParent(parent, false);

            var pierEndF = Chapter2LaneSymmetry.FrameFromYaw(pierEnd, spanF.YawDeg);
            Vector3 islandTop = pierEndF.Offset(+4.6f, +4.2f);
            islandTop.y = 2.45f;

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "ThermalIsland_StonePillar";
            pillar.transform.SetParent(geyserRoot.transform, false);
            pillar.transform.SetPositionAndRotation(new Vector3(islandTop.x, islandTop.y - 2.70f, islandTop.z), spanF.YawRot);
            pillar.transform.localScale = new Vector3(4.8f, 5.40f, 4.8f);
            pillar.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

            var snowTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snowTop.name = "ThermalIsland_SnowDeck";
            snowTop.transform.SetParent(geyserRoot.transform, false);
            snowTop.transform.SetPositionAndRotation(new Vector3(islandTop.x, islandTop.y - 0.08f, islandTop.z), spanF.YawRot);
            snowTop.transform.localScale = new Vector3(4.95f, 0.24f, 4.95f);
            snowTop.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];

            // Jembatan kayu penghubung pendek dari ujung dermaga menuju Pulau Pilar Geyser
            Vector3 catwalkStart = pierEndF.Offset(+1.6f, -1.2f);
            var catF = Chapter2LaneSymmetry.FrameBetween(catwalkStart, islandTop, 0.5f);
            float catLen = Vector2.Distance(new Vector2(catwalkStart.x, catwalkStart.z), new Vector2(islandTop.x, islandTop.z));
            var catwalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            catwalk.name = "ThermalIsland_DockLink";
            catwalk.transform.SetParent(geyserRoot.transform, false);
            catwalk.transform.SetPositionAndRotation(new Vector3(catF.Center.x, 2.34f, catF.Center.z), catF.YawRot);
            catwalk.transform.localScale = new Vector3(2.8f, 0.24f, catLen + 0.6f);
            catwalk.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_WinterWood"];

            var geyserAim = Chapter2LaneSymmetry.FrameBetween(islandTop, cliffEdge);
            InstantiateSnowIceGeyser(geyserRoot.transform, "Adv1_Exit_IceGeyser_Launch",
                pos: new Vector3(islandTop.x, islandTop.y + 0.05f, islandTop.z),
                rot: geyserAim.YawRot,
                bounceVel: 14.2f, fwdBoost: 7.2f, scale: new Vector3(1.50f, 1.15f, 1.50f), palette: palette);

            // 2. Jembatan Batu-Es Naik dari Dasar Kolam (tidak lagi menembus bukit di belakang tombol!)
            var bridgeRoot = new GameObject("Adv1_Exit_RisingAssistBridge");
            bridgeRoot.transform.SetParent(parent, false);

            var upperF = Chapter2LaneSymmetry.FrameFromYaw(cliffEdge, spanF.YawDeg);
            Vector3 platePos = upperF.Offset(0f, 5.2f);
            platePos.y = Chapter2LaneSymmetry.MaxFloorY(platePos.x, platePos.z, 1.2f, 5.4f) + 0.06f;
            var slot = CreateFloorPlate("SinglePlate_1", bridgeRoot.transform, platePos, "▲", palette["Mat_Ch2_CoralCyan"], palette["Mat_Ch2_IndigoCliff"]);

            Vector3 signPos = upperF.Offset(-4.8f, 5.2f);
            signPos.y = Chapter2LaneSymmetry.SnapFloorY(signPos.x, signPos.z, 5.4f) + 1.95f;
            var status = CreateSimpleSign(bridgeRoot.transform, "PuzzleSign", signPos, Quaternion.Euler(0f, spanF.YawDeg + 14f, 0f),
                "JEMBATAN UAP ES\n<size=72%>Meloncat lewat geyser lalu injak ▲ untuk menaikkan jembatan rekan!</size>", palette);

            // Bollard batu bersalju kembar L/R di pangkal dermaga & bibir tebing atas
            foreach (var endAnchor in new[] { pierEndF, upperF })
            {
                foreach (float sgn in new[] { -1f, 1f })
                {
                    Vector3 bp = endAnchor.Offset(sgn * 3.35f, endAnchor.Center.z < 360f ? -0.8f : +0.8f);
                    bp.y = Chapter2LaneSymmetry.SnapFloorY(bp.x, bp.z, endAnchor.Center.y);
                    var bol = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bol.name = "ChasmStoneBollard";
                    bol.transform.SetParent(bridgeRoot.transform, false);
                    bol.transform.SetPositionAndRotation(bp + Vector3.up * 0.65f, endAnchor.YawRot);
                    bol.transform.localScale = new Vector3(1.05f, 1.50f, 1.05f);
                    bol.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

                    var sc = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sc.name = "SnowCap";
                    sc.transform.SetParent(bol.transform, false);
                    sc.transform.localPosition = new Vector3(0f, 0.54f, 0f);
                    sc.transform.localScale = new Vector3(1.06f, 0.14f, 1.06f);
                    UnityEngine.Object.DestroyImmediate(sc.GetComponent<Collider>());
                    sc.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];
                }
            }

            Vector3 closedWorldPos = new Vector3(spanF.Center.x, -2.25f, spanF.Center.z);
            Vector3 openWorldPos = new Vector3(spanF.Center.x, 3.68f, spanF.Center.z);
            Vector3 bridgeEuler = new Vector3(pitchDeg, spanF.YawDeg, 0f);
            Vector3 bridgeSize = new Vector3(5.2f, 0.48f, horizDist + 0.5f);

            var bridgeActor = new GameObject("RisingBridge_Actor");
            bridgeActor.transform.SetParent(bridgeRoot.transform, false);
            bridgeActor.transform.position = closedWorldPos;
            bridgeActor.transform.rotation = Quaternion.Euler(bridgeEuler);

            CreateDrawbridgeDeckMesh(bridgeActor.transform, "RisingBridge_TopDeck", Vector3.zero, bridgeSize, palette);

            var pierBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pierBase.name = "RisingBridge_StoneFoundation";
            pierBase.transform.SetParent(bridgeActor.transform, false);
            pierBase.transform.localPosition = new Vector3(0f, -3.65f, 0f);
            pierBase.transform.localScale = new Vector3(bridgeSize.x * 0.86f, 6.8f, bridgeSize.z * 0.90f);
            pierBase.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

            var puz = bridgeRoot.AddComponent<SimpleSymbolPlatePuzzle>();
            Vector3 activeLocalPos = bridgeActor.transform.parent.InverseTransformPoint(openWorldPos);
            puz.Configure(true, bridgeActor.transform, activeLocalPos, bridgeEuler, status,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { slot }, 1.65f, enableColOnSolve: false);
        }

        public static void BuildSinglePlateBridge(
            Transform parent, string name, Vector3 platePos, string icon,
            Vector3 hingeWorldPos, Vector3 closedEuler, Vector3 openEuler,
            Vector3 deckSize, Vector3 deckOffset, Vector3 signPos, string signText,
            Dictionary<string, Material> palette, AnimatedBridgeOrLadder customActivateTarget = null, bool useHorizontalSlideExtend = false, Quaternion? signRot = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var slot = CreateFloorPlate("SinglePlate_1", root.transform, platePos, icon, palette["Mat_Ch2_CoralCyan"], palette["Mat_Ch2_IndigoCliff"]);

            var status = CreateSimpleSign(root.transform, "PuzzleSign", signPos, signRot ?? Quaternion.identity, signText, palette);
            if (customActivateTarget != null)
            {
                var trigBtn = CreateSlamButtonActor(root.transform, "HiddenPlateTrigger", platePos, true, palette);
                trigBtn.transform.localScale = Vector3.one * 0.6f;
                DisableSlamMeshRenderers(trigBtn.gameObject);
                UnityEventTools.AddVoidPersistentListener(trigBtn.OnButtonPressed, customActivateTarget.Activate);
                return;
            }

            if (useHorizontalSlideExtend && deckSize.sqrMagnitude > 0.01f)
            {
                Quaternion openRot = Quaternion.Euler(openEuler);
                Vector3 backDir = openRot * Vector3.back;
                Vector3 extendedCenter = hingeWorldPos + backDir * (deckSize.z * 0.5f) - (openRot * Vector3.up) * (deckSize.y * 0.5f);
                Vector3 dockedCenter = hingeWorldPos - backDir * (deckSize.z * 0.45f) + (openRot * Vector3.up) * (deckSize.y * 0.52f);

                var deckGO = CreateDrawbridgeDeckMesh(root.transform, "BridgeDeck", Vector3.zero, deckSize, palette);
                deckGO.transform.position = dockedCenter;
                deckGO.transform.rotation = openRot;

                Vector3 activeLocalPos = deckGO.transform.parent.InverseTransformPoint(extendedCenter);
                var slideAnim = deckGO.AddComponent<AnimatedBridgeOrLadder>();
                slideAnim.Configure(deckGO.transform, activeLocalPos, openEuler, delayCollider: false);

                var trigBtn = CreateSlamButtonActor(root.transform, "HiddenPlateTrigger", platePos, true, palette);
                trigBtn.transform.localScale = Vector3.one * 0.6f;
                DisableSlamMeshRenderers(trigBtn.gameObject);
                UnityEventTools.AddVoidPersistentListener(trigBtn.OnButtonPressed, slideAnim.Activate);
                return;
            }

            Transform pivot = new GameObject("BridgePivot").transform;
            pivot.SetParent(root.transform, false);

            var castleGatePrefab = (deckSize.y >= 2.5f && deckSize.z <= 2.0f && deckSize.sqrMagnitude > 0.01f)
                ? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/PF_Ch2_CastleBarrierGate.prefab")
                : null;

            if (castleGatePrefab != null)
            {
                float floorY = Chapter2LaneSymmetry.SnapFloorY(hingeWorldPos.x, hingeWorldPos.z, hingeWorldPos.y - deckSize.y * 0.5f);
                pivot.position = new Vector3(hingeWorldPos.x, floorY, hingeWorldPos.z);
                pivot.localRotation = Quaternion.Euler(0f, closedEuler.y, 0f);

                var gateInst = (GameObject)PrefabUtility.InstantiatePrefab(castleGatePrefab, pivot);
                gateInst.name = "Ch2_CastleBarrierGate";
                gateInst.transform.localPosition = Vector3.zero;
                gateInst.transform.localRotation = Quaternion.identity;
                gateInst.transform.localScale = new Vector3(0.92f, 0.92f, 1.0f);

                var shutter = gateInst.transform.Find("Ch2_CastleBarrierGate_Root/Gate_ShutterDoor")
                    ?? gateInst.transform.Find("Gate_ShutterDoor");

                var puz = root.AddComponent<SimpleSymbolPlatePuzzle>();
                if (shutter != null)
                {
                    puz.Configure(true, shutter, shutter.localPosition, Vector3.zero, status,
                        new List<SimpleSymbolPlatePuzzle.PlateSlot> { slot }, 1.65f, enableColOnSolve: false);
                    var pso = new SerializedObject(puz);
                    pso.FindProperty("useSolvedScale").boolValue = true;
                    pso.FindProperty("solvedLocalScale").vector3Value = new Vector3(1f, 1f, 0.04f);
                    pso.FindProperty("disableTargetColliderOnSolve").boolValue = true;
                    pso.FindProperty("playHeavyDoorDropAudio").boolValue = true;
                    pso.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    puz.Configure(true, pivot, pivot.localPosition, openEuler, status,
                        new List<SimpleSymbolPlatePuzzle.PlateSlot> { slot }, 1.65f, enableColOnSolve: false);
                }
            }
            else
            {
                pivot.position = hingeWorldPos;
                pivot.localRotation = Quaternion.Euler(closedEuler);

                if (deckSize.sqrMagnitude > 0.01f)
                {
                    CreateDrawbridgeDeckMesh(pivot, "BridgeDeck", deckOffset, deckSize, palette);
                }

                var puz = root.AddComponent<SimpleSymbolPlatePuzzle>();
                puz.Configure(true, pivot, hingeWorldPos, openEuler, status,
                    new List<SimpleSymbolPlatePuzzle.PlateSlot> { slot }, 1.65f, enableColOnSolve: false);
            }
        }

        private static float SnapFloorY(float x, float z, float fallbackY)
            => Chapter2LaneSymmetry.SnapFloorY(x, z, fallbackY);

        private static float MaxFloorY(float x, float z, float radius, float fallbackY)
            => Chapter2LaneSymmetry.MaxFloorY(x, z, radius, fallbackY);

        public static void BuildTwinSymbolRisingBridge(
            Transform parent, string name,
            Vector3 plate1Pos, string icon1, Vector3 plate2Pos, string icon2,
            Vector3 closedWorldPos, Vector3 openWorldPos, Vector3 bridgeEuler, Vector3 bridgeSize,
            Vector3 signPos, Quaternion signRot, string signText, Dictionary<string, Material> palette)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var s1 = CreateFloorPlate($"Plate_{icon1}", root.transform, plate1Pos, icon1, palette["Mat_Ch2_CoralCyan"], palette["Mat_Ch2_IndigoCliff"]);
            var s2 = CreateFloorPlate($"Plate_{icon2}", root.transform, plate2Pos, icon2, palette["Mat_Ch2_ChevronGold"], palette["Mat_Ch2_IndigoCliff"]);

            // Low grounded stone framing bollards beside chasm lip (zero tall monolith!)
            foreach (float sgn in new[] { -1f, 1f })
            {
                float bx = openWorldPos.x + sgn * (bridgeSize.x * 0.5f + 0.85f);
                foreach (float bz in new[] { -91.5f, -82.0f })
                {
                    float by = SnapFloorY(bx, bz, bz < -86f ? 3.8f : 5.4f);
                    var bollard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bollard.name = "ChasmStoneBollard";
                    bollard.transform.SetParent(root.transform, false);
                    bollard.transform.position = new Vector3(bx, by + 0.65f, bz);
                    bollard.transform.localScale = new Vector3(1.15f, 1.55f, 1.15f);
                    bollard.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

                    var snowCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    snowCap.name = "SnowCap";
                    snowCap.transform.SetParent(bollard.transform, false);
                    snowCap.transform.localPosition = new Vector3(0f, 0.54f, 0f);
                    snowCap.transform.localScale = new Vector3(1.06f, 0.14f, 1.06f);
                    UnityEngine.Object.DestroyImmediate(snowCap.GetComponent<Collider>());
                    snowCap.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];
                }
            }

            // Rising Bridge assembly: sculpted FrostDrawbridge_Deck riding atop a grounded Indigo Stone Pier Base!
            var bridgeActor = new GameObject("RisingBridge_Actor");
            bridgeActor.transform.SetParent(root.transform, false);
            bridgeActor.transform.position = closedWorldPos;
            bridgeActor.transform.rotation = Quaternion.Euler(bridgeEuler);

            CreateDrawbridgeDeckMesh(bridgeActor.transform, "RisingBridge_TopDeck", Vector3.zero, bridgeSize, palette);

            var pierBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pierBase.name = "RisingBridge_StoneFoundation";
            pierBase.transform.SetParent(bridgeActor.transform, false);
            pierBase.transform.localPosition = new Vector3(0f, -3.95f, 0f);
            pierBase.transform.localScale = new Vector3(bridgeSize.x * 0.86f, 7.5f, bridgeSize.z * 0.90f);
            pierBase.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

            var status = CreateSimpleSign(root.transform, "PuzzleSign", signPos, signRot, signText, palette);
            var puz = root.AddComponent<SimpleSymbolPlatePuzzle>();
            Vector3 activeLocalPos = bridgeActor.transform.parent.InverseTransformPoint(openWorldPos);
            puz.Configure(true, bridgeActor.transform, activeLocalPos, bridgeEuler, status,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { s1, s2 }, 1.65f, enableColOnSolve: false);
        }

        public static void BuildTwinSymbolDrawbridge(
            Transform parent, string name,
            Vector3 plate1Pos, string icon1, Vector3 plate2Pos, string icon2,
            Vector3 hingeWorldPos, Vector3 bridgeEulerClosed, Vector3 bridgeEulerOpen,
            Vector3 bridgeSize, Vector3 bridgeLocalCenterOffset, Vector3 signPos, string signText,
            Dictionary<string, Material> palette, bool addHingeTowers = false, Quaternion? signRot = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            var s1 = CreateFloorPlate($"Plate_{icon1}", root.transform, plate1Pos, icon1, palette["Mat_Ch2_CoralCyan"], palette["Mat_Ch2_IndigoCliff"]);
            var s2 = CreateFloorPlate($"Plate_{icon2}", root.transform, plate2Pos, icon2, palette["Mat_Ch2_ChevronGold"], palette["Mat_Ch2_IndigoCliff"]);

            if (addHingeTowers)
            {
                Quaternion towerRot = Quaternion.Euler(0f, bridgeEulerOpen.y, 0f);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tower.name = sgn < 0 ? "DrawbridgeTower_L" : "DrawbridgeTower_R";
                    tower.transform.SetParent(root.transform, false);
                    tower.transform.position = hingeWorldPos + towerRot * new Vector3(sgn * (bridgeSize.x * 0.5f + 1.0f), bridgeSize.z * 0.35f, 0f);
                    tower.transform.rotation = towerRot;
                    tower.transform.localScale = new Vector3(1.8f, bridgeSize.z * 0.85f, 2.0f);
                    tower.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];
                }
            }

            var pivot = new GameObject("DrawbridgePivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.position = hingeWorldPos;
            pivot.localRotation = Quaternion.Euler(bridgeEulerClosed);

            if (bridgeEulerClosed.x > 45f && !addHingeTowers)
            {
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.name = "Drawbridge_Deck";
                deck.transform.SetParent(pivot, false);
                deck.transform.localPosition = bridgeLocalCenterOffset;
                deck.transform.localScale = Vector3.one;
                deck.GetComponent<Renderer>().enabled = false;
                var bc = deck.GetComponent<BoxCollider>();
                if (bc != null) bc.size = bridgeSize;

                void AddDoorTrim(string n, Vector3 lp, Vector3 ls, Quaternion lr, string matKey)
                {
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    p.name = n;
                    p.transform.SetParent(deck.transform, false);
                    p.transform.localPosition = lp;
                    p.transform.localScale = ls;
                    p.transform.localRotation = lr;
                    UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
                    p.GetComponent<Renderer>().sharedMaterial = palette[matKey];
                }
                float hw = bridgeSize.x * 0.5f - 0.35f;
                float hl = bridgeSize.z * 0.5f;
                AddDoorTrim("DoorPanel", Vector3.zero, bridgeSize, Quaternion.identity, "Mat_Ch2_WinterWood");
                AddDoorTrim("DoorFrame_L", new Vector3(-hw, 0f, 0f), new Vector3(0.75f, bridgeSize.y + 0.24f, bridgeSize.z + 0.1f), Quaternion.identity, "Mat_Ch2_DarkBranch");
                AddDoorTrim("DoorFrame_R", new Vector3(+hw, 0f, 0f), new Vector3(0.75f, bridgeSize.y + 0.24f, bridgeSize.z + 0.1f), Quaternion.identity, "Mat_Ch2_DarkBranch");
                AddDoorTrim("DoorCross_Bot", new Vector3(0f, 0f, -hl * 0.65f), new Vector3(bridgeSize.x + 0.1f, bridgeSize.y + 0.26f, 0.7f), Quaternion.identity, "Mat_Ch2_IndigoCliff");
                AddDoorTrim("DoorCross_Top", new Vector3(0f, 0f, +hl * 0.65f), new Vector3(bridgeSize.x + 0.1f, bridgeSize.y + 0.26f, 0.7f), Quaternion.identity, "Mat_Ch2_IndigoCliff");
                AddDoorTrim("DoorCrest_Diamond", new Vector3(0f, -0.05f, 0f), new Vector3(2.8f, bridgeSize.y + 0.34f, 2.8f), Quaternion.Euler(0f, 45f, 0f), "Mat_Ch2_CoralCyan");
            }
            else
            {
                CreateDrawbridgeDeckMesh(pivot, "Drawbridge_Deck", bridgeLocalCenterOffset, bridgeSize, palette);
            }

            var status = CreateSimpleSign(root.transform, "PuzzleSign", signPos, signRot ?? Quaternion.identity, signText, palette);
            var puz = root.AddComponent<SimpleSymbolPlatePuzzle>();
            puz.Configure(true, pivot, hingeWorldPos, bridgeEulerOpen, status,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { s1, s2 }, 1.65f, enableColOnSolve: false);
        }

        public static void BuildDualSlamCastleGate(
            Transform parent, string name,
            Vector3 btn1Pos, Vector3 btn2Pos,
            Vector3 gatePos, Quaternion gateRot, Vector3 gateScale,
            Vector3 signPos, string signText, Dictionary<string, Material> palette, Quaternion? signRot = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            SlamButton SpawnDualButton(string btnName, string pfPath, Vector3 bPos, string fallbackLabel)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
                if (pf != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform);
                    inst.name = btnName;
                    inst.transform.position = bPos;
                    var slam = inst.GetComponent<SlamButton>();
                    if (slam != null)
                    {
                        slam.AllowStepActivation = false;
                        slam.ConfigureBehavior(false, true, 1.15f);
                        return slam;
                    }
                }
                var fb = CreateSlamButtonActor(root.transform, btnName, bPos, false, palette);
                fb.ConfigureBehavior(false, true, 1.15f);
                return fb;
            }

            var btnL = SpawnDualButton("Adv4_VictoryBtn_L", "Assets/Prefabs/Chapter2/Plates/PF_Ch2_Plate_DualBtn_L.prefab", btn1Pos, "●");
            var btnR = SpawnDualButton("Adv4_VictoryBtn_R", "Assets/Prefabs/Chapter2/Plates/PF_Ch2_Plate_DualBtn_R.prefab", btn2Pos, "■");

            var status = CreateSimpleSign(root.transform, "PuzzleSign", signPos, signRot ?? Quaternion.identity, signText, palette);

            var castlePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/PF_Ch2_CastleBarrierGate.prefab");
            Transform shutter = null;
            if (castlePf != null)
            {
                var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(castlePf, root.transform);
                gateGo.name = "Ch2_CastleBarrierGate";
                gateGo.transform.position = gatePos;
                gateGo.transform.rotation = gateRot;
                gateGo.transform.localScale = gateScale;
                shutter = gateGo.transform.Find("Ch2_CastleBarrierGate_Root/Gate_ShutterDoor");
                if (shutter == null) shutter = gateGo.transform.Find("Gate_ShutterDoor");
            }

            var ctrl = root.AddComponent<DualSlamCastleGate>();
            ctrl.Configure(btnL, btnR, shutter, status, 1.15f);
        }

        public static void BuildSequenceDrawbridge(
            Transform parent, string name,
            Vector3 p1, string i1, Vector3 p2, string i2, Vector3 p3, string i3,
            Vector3 hingeWorldPos, Vector3 closedEuler, Vector3 openEuler,
            Vector3 deckSize, Vector3 deckOffset, Vector3 signPos, string signText, Dictionary<string, Material> palette, Quaternion? signRot = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var s1 = CreateFloorPlate("SeqPlate_1", root.transform, p1, i1, palette["Mat_Ch2_CoralCyan"], palette["Mat_Ch2_IndigoCliff"]);
            var s2 = CreateFloorPlate("SeqPlate_2", root.transform, p2, i2, palette["Mat_Ch2_ChevronGold"], palette["Mat_Ch2_IndigoCliff"]);
            var s3 = CreateFloorPlate("SeqPlate_3", root.transform, p3, i3, palette["Mat_Ch2_VioletGlow"], palette["Mat_Ch2_IndigoCliff"]);

            var pivot = new GameObject("SeqBridgePivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.position = hingeWorldPos;
            pivot.localRotation = Quaternion.Euler(closedEuler);

            CreateDrawbridgeDeckMesh(pivot, "SeqBridge_Deck", deckOffset, deckSize, palette);

            var status = CreateSimpleSign(root.transform, "SeqSign", signPos, signRot ?? Quaternion.Euler(0f, 18f, 0f), signText, palette);
            var puz = root.AddComponent<SimpleSymbolPlatePuzzle>();
            puz.Configure(false, pivot, hingeWorldPos, openEuler, status,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { s1, s2, s3 }, 1.65f, enableColOnSolve: false);
        }

        public static void BuildFoldingOrigamiBridge(Transform parent, string name, Vector3 startPos, Vector3 endPos, int tileCount, Dictionary<string, Material> palette)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Vector3 dir = (endPos - startPos).normalized;
            float segLen = Vector3.Distance(startPos, endPos) / Mathf.Max(1, tileCount);
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);

            // Pasangan bollard batu bersalju simetris di kedua ujung jembatan lipat
            var spanFrameStart = Chapter2LaneSymmetry.FrameBetween(startPos, endPos, 0f);
            var spanFrameEnd = Chapter2LaneSymmetry.FrameBetween(startPos, endPos, 1f);
            foreach (var endF in new[] { spanFrameStart, spanFrameEnd })
            {
                foreach (float sgn in new[] { -1f, 1f })
                {
                    Vector3 bp = endF.Offset(sgn * 3.1f);
                    bp.y = Chapter2LaneSymmetry.SnapFloorY(bp.x, bp.z, endF.Center.y);
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = "FoldingAnchorBollard";
                    b.transform.SetParent(root.transform, false);
                    b.transform.SetPositionAndRotation(bp + Vector3.up * 0.65f, endF.YawRot);
                    b.transform.localScale = new Vector3(1.05f, 1.45f, 1.05f);
                    b.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

                    var sc = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sc.name = "SnowCap";
                    sc.transform.SetParent(b.transform, false);
                    sc.transform.localPosition = new Vector3(0f, 0.54f, 0f);
                    sc.transform.localScale = new Vector3(1.06f, 0.14f, 1.06f);
                    UnityEngine.Object.DestroyImmediate(sc.GetComponent<Collider>());
                    sc.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];
                }
            }

            for (int i = 0; i < tileCount; i++)
            {
                Vector3 tilePos = Vector3.Lerp(startPos, endPos, (i + 0.5f) / tileCount);
                var holder = new GameObject($"FoldingTile_{i + 1}");
                holder.transform.SetParent(root.transform, false);
                holder.transform.position = tilePos;
                holder.transform.rotation = look;

                var pivot = new GameObject("FoldPivot").transform;
                pivot.SetParent(holder.transform, false);

                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "OrigamiSnowTile";
                plank.transform.SetParent(pivot, false);
                plank.transform.localScale = new Vector3(4.5f, 0.42f, segLen * 0.92f);
                plank.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? palette["Mat_Ch2_SnowWhite"] : palette["Mat_Ch2_LavenderMist"];

                var ft = holder.AddComponent<OrigamiFoldingTile>();
                AttachFracturedTileShards(ft, pivot, plank, palette);
            }
        }

        public static void BuildSlidingMonolith(
            Transform parent, string name, Vector3 pos, Vector3 size, Quaternion rot, Vector3 slideOffset, float speed, float phase, Dictionary<string, Material> palette, bool useRedesignVisual = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = size;

            var fbx = useRedesignVisual ? AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFbxDir}/Ch2_SlideSlab_Redesign.fbx") : null;
            if (fbx != null)
            {
                if (go.TryGetComponent<MeshRenderer>(out var rootMr)) rootMr.enabled = false;
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(fbx, go.transform);
                vis.name = "SlideSlabVisual";
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = new Vector3(
                    size.x != 0f ? 1f / size.x : 1f,
                    size.y != 0f ? 1f / size.y : 1f,
                    size.z != 0f ? 1f / size.z : 1f);
                foreach (var col in vis.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
            }
            else
            {
                go.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];

                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "SnowCapTrim";
                cap.transform.SetParent(go.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                cap.transform.localScale = new Vector3(1.02f, 0.08f, 1.05f);
                UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
                cap.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];

                var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crystal.name = "FrostEdgeTrim";
                crystal.transform.SetParent(go.transform, false);
                crystal.transform.localPosition = Vector3.zero;
                crystal.transform.localScale = new Vector3(1.04f, 0.20f, 1.04f);
                UnityEngine.Object.DestroyImmediate(crystal.GetComponent<Collider>());
                crystal.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IceCyan"];
            }

            // Visual track groove anchored statically under slide sweep
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = $"{name}_IceSlideTrack";
            rail.transform.SetParent(parent, false);
            rail.transform.position = pos - new Vector3(0f, size.y * 0.5f - 0.04f, 0f);
            rail.transform.rotation = rot;
            rail.transform.localScale = new Vector3(size.x + Mathf.Abs(slideOffset.x) * 2.0f, 0.12f, 0.45f);
            UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
            rail.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_DeepIndigo"];

            var sb = go.AddComponent<SlidingLaneBarrier>();
            sb.Configure(slideOffset, speed, phase);
        }

        public static BreakableOrigamiBarrier BuildBreakableIceWall(
            Transform parent, string name, Vector3 pos, Vector3 size, Quaternion rot, Dictionary<string, Material> palette)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var bc = go.AddComponent<BoxCollider>();
            bc.center = Vector3.zero;
            bc.size = size;

            var visual = InstantiateSnowProp("Ch2_CrackedIceBoulder", go.transform, "CrackedBoulderVisual",
                Vector3.zero, Quaternion.identity, false, palette);
            if (visual != null)
            {
                visual.transform.localPosition = new Vector3(0f, -size.y * 0.5f, 0f);
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = new Vector3(size.x / 9.2f, size.y / 3.6f, size.z / 1.8f);
                AttachFracturedIceVisual(go, visual, palette);
            }
            else
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "IceWallFallback";
                fallback.transform.SetParent(go.transform, false);
                fallback.transform.localScale = size;
                UnityEngine.Object.DestroyImmediate(fallback.GetComponent<Collider>());
                fallback.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IceCyan"];
            }

            foreach (float sgn in new[] { -1f, 1f })
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = sgn < 0 ? "StoneFrame_L" : "StoneFrame_R";
                post.transform.SetParent(parent, false);
                post.transform.position = pos + rot * new Vector3(sgn * (size.x * 0.5f + 0.9f), 0f, 0f);
                post.transform.rotation = rot;
                post.transform.localScale = new Vector3(2.2f, size.y + 1.2f, size.z + 0.8f);
                post.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_IndigoCliff"];
            }

            return go.AddComponent<BreakableOrigamiBarrier>();
        }

        public static void CreateSkyRing(Transform parent, string name, Vector3 pos, Quaternion rot, Material glowMat)
        {
            var ringRoot = new GameObject(name);
            ringRoot.transform.SetParent(parent, false);
            ringRoot.transform.position = pos;
            ringRoot.transform.rotation = rot;
            for (int s = 0; s < 12; s++)
            {
                float a = (s / 12f) * Mathf.PI * 2f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = $"Seg_{s}";
                seg.transform.SetParent(ringRoot.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f, 0f);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                seg.transform.localScale = new Vector3(0.55f, 1.75f, 0.55f);
                UnityEngine.Object.DestroyImmediate(seg.GetComponent<Collider>());
                seg.GetComponent<Renderer>().sharedMaterial = glowMat;
            }
        }

        private static SimpleSymbolPlatePuzzle.PlateSlot CreateFloorPlate(
            string name, Transform parent, Vector3 pos, string icon, Material glowMat, Material stoneMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = "PlateRim";
            rim.transform.SetParent(root.transform, false);
            rim.transform.localPosition = Vector3.zero;
            rim.transform.localScale = new Vector3(2.4f, 0.14f, 2.4f);
            UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
            if (stoneMat != null) rim.GetComponent<Renderer>().sharedMaterial = stoneMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "PlateCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            cap.transform.localScale = new Vector3(1.9f, 0.14f, 1.9f);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
            if (glowMat != null) cap.GetComponent<Renderer>().sharedMaterial = new Material(glowMat);

            var lbl = new GameObject("Icon");
            lbl.transform.SetParent(cap.transform, false);
            lbl.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            lbl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tmp = lbl.AddComponent<TextMeshPro>();
            tmp.text = icon;
            tmp.fontSize = 9.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(2f, 2f);

            Material overrideGlow = (glowMat != null && glowMat.name.Contains("Violet")) ? glowMat : null;
            ApplyChapter1PlateStyle(root.transform, overrideGlow);

            return new SimpleSymbolPlatePuzzle.PlateSlot
            {
                plateRoot = root.transform,
                plateGlowRenderer = cap.GetComponent<Renderer>(),
                visualCap = cap.transform,
                symbolLabel = icon
            };
        }

        private static void DisableSlamMeshRenderers(GameObject go)
        {
            if (go == null) return;
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null) mr.enabled = false;
            }
        }

        internal static void ApplyChapter1CoinStyle(GameObject coin)
        {
            if (coin == null) return;

            Mesh starMesh = LoadFirstFbxMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_StarCoin.fbx");
            Material goldMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter1/Expansion/Mat_Origami_GoldGlow.mat");
            Material limeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Leaf_Lime.mat");

            if (starMesh != null)
            {
                var mf = GetOrAdd<MeshFilter>(coin);
                mf.sharedMesh = starMesh;
            }

            var mr = GetOrAdd<MeshRenderer>(coin);
            if (starMesh != null && starMesh.subMeshCount >= 2 && goldMat != null && limeMat != null)
            {
                mr.sharedMaterials = new[] { goldMat, limeMat };
            }
            else if (goldMat != null)
            {
                mr.sharedMaterials = new[] { goldMat };
            }

            coin.transform.localScale = new Vector3(0.65f, 0.10f, 0.65f);
            coin.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // Tambahkan SphereCollider dulu sebelum menghapus CapsuleCollider agar [RequireComponent(typeof(Collider))] terpenuhi.
            var sc = GetOrAdd<SphereCollider>(coin);
            sc.isTrigger = true;
            sc.radius = 0.8f;
            sc.center = Vector3.zero;

            foreach (var col in coin.GetComponents<Collider>())
            {
                if (col != null && !(col is SphereCollider))
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
            }

            EditorUtility.SetDirty(coin);
        }

        internal static void ApplyChapter1PlateStyle(Transform plateRoot, Material capGlowOverride = null)
        {
            if (plateRoot == null) return;

            Mesh rimMesh = LoadFirstFbxMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_SymbolPlate_Rim.fbx");
            Mesh capMesh = LoadFirstFbxMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_SymbolPlate_Cap.fbx");

            Material mossMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Stone_Moss.mat");
            Material grassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Grass_Mid.mat");
            Material barkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Kraft_Bark.mat");
            Material ch1Gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter1/Expansion/Mat_Origami_GoldGlow.mat");
            Material ch1Cyan = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter1/Expansion/Mat_Origami_CyanGlow.mat");

            Transform rim = plateRoot.Find("PlateRim");
            if (rim != null)
            {
                rim.localPosition = Vector3.zero;
                rim.localRotation = Quaternion.identity;
                rim.localScale = new Vector3(2.40f, 0.14f, 2.40f);
                foreach (var c in rim.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);

                if (rimMesh != null) GetOrAdd<MeshFilter>(rim.gameObject).sharedMesh = rimMesh;
                var rimMr = GetOrAdd<MeshRenderer>(rim.gameObject);
                if (mossMat != null && grassMat != null && barkMat != null)
                {
                    rimMr.sharedMaterials = new[] { mossMat, grassMat, barkMat };
                }
                EditorUtility.SetDirty(rim.gameObject);
            }

            Transform cap = plateRoot.Find("PlateCap");
            if (cap != null)
            {
                cap.localPosition = new Vector3(0f, 0.10f, 0f);
                cap.localRotation = Quaternion.identity;
                cap.localScale = new Vector3(1.90f, 0.14f, 1.90f);
                foreach (var c in cap.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);

                if (capMesh != null) GetOrAdd<MeshFilter>(cap.gameObject).sharedMesh = capMesh;
                var capMr = GetOrAdd<MeshRenderer>(cap.gameObject);

                Transform iconTf = cap.Find("Icon");
                string iconStr = string.Empty;
                if (iconTf != null)
                {
                    iconTf.localPosition = new Vector3(0f, 0.60f, 0f);
                    iconTf.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    iconTf.localScale = Vector3.one;
                    var tmp = iconTf.GetComponent<TextMeshPro>();
                    if (tmp != null) iconStr = tmp.text ?? string.Empty;
                    EditorUtility.SetDirty(iconTf.gameObject);
                }

                Material existingCapMat = capMr.sharedMaterial;
                Material chosenCapMat = capGlowOverride;
                if (chosenCapMat == null)
                {
                    if (existingCapMat != null && existingCapMat.name.Contains("Violet"))
                    {
                        chosenCapMat = existingCapMat;
                    }
                    else if (iconStr.Contains("■") || (existingCapMat != null && existingCapMat.name.Contains("Gold")))
                    {
                        chosenCapMat = ch1Gold != null ? ch1Gold : existingCapMat;
                    }
                    else
                    {
                        chosenCapMat = ch1Cyan != null ? ch1Cyan : existingCapMat;
                    }
                }
                if (chosenCapMat != null) capMr.sharedMaterials = new[] { chosenCapMat };
                EditorUtility.SetDirty(cap.gameObject);
            }

            EditorUtility.SetDirty(plateRoot.gameObject);
        }

        private static Mesh LoadFirstFbxMesh(string assetPath)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (m != null) return m;
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (sub is Mesh sm) return sm;
            }
            return null;
        }

        public static TextMeshPro CreateSimpleSign(Transform parent, string name, Vector3 pos, Quaternion rot, string text, Dictionary<string, Material> palette)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "Board";
            b.transform.SetParent(root.transform, false);
            b.transform.localScale = new Vector3(6.8f, 2.1f, 0.22f);
            UnityEngine.Object.DestroyImmediate(b.GetComponent<Collider>());
            b.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_WinterWood"];

            var snowCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snowCap.name = "SnowCap";
            snowCap.transform.SetParent(root.transform, false);
            snowCap.transform.localPosition = new Vector3(0f, 1.10f, 0f);
            snowCap.transform.localScale = new Vector3(7.0f, 0.16f, 0.30f);
            UnityEngine.Object.DestroyImmediate(snowCap.GetComponent<Collider>());
            snowCap.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_SnowWhite"];

            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, -1.65f, 0.06f);
            post.transform.localScale = new Vector3(0.34f, 2.6f, 0.28f);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            post.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_WinterWood"];

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(root.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0f, -0.15f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.1f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(6.4f, 1.9f);
            return tmp;
        }

        public static SlamButton CreateSlamButtonActor(Transform parent, string name, Vector3 pos, bool allowStep, Dictionary<string, Material> palette)
        {
            var go = InstantiateSnowProp("Ch2_SlamButton", parent, name, pos, Quaternion.identity, false, palette);
            go.tag = "SlamButton";
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 1.4f, 2.4f);
            col.center = new Vector3(0f, 0.6f, 0f);
            var btn = go.AddComponent<SlamButton>();
            btn.AllowStepActivation = allowStep;
            btn.ConfigureBehavior(true, false);
            return btn;
        }

        public static SimpleCheckpoint CreateCheckpoint(
            Transform parent, string name, int index, Vector3 worldPos, Vector3 p1Pos, Vector3 p2Pos, bool isInitial = false, bool isSubCheckpoint = false, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = rot ?? Quaternion.identity;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(12f, 4f, 6f);

            var sp1 = new GameObject("Spawn_P1").transform;
            sp1.SetParent(go.transform, false);
            sp1.position = p1Pos;

            var sp2 = new GameObject("Spawn_P2").transform;
            sp2.SetParent(go.transform, false);
            sp2.position = p2Pos;

            var cp = go.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = index;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
            so.FindProperty("isInitialCheckpoint").boolValue = isInitial;
            so.FindProperty("isAdventureSubCheckpoint").boolValue = isSubCheckpoint;
            so.ApplyModifiedPropertiesWithoutUndo();
            return cp;
        }

        public static GameObject InstantiateSnowProp(
            string fbxName, Transform parent, string instanceName, Vector3 pos, Quaternion rot, bool addCollider, Dictionary<string, Material> palette)
        {
            string path = $"{PropFbxDir}/{fbxName}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                string livingPath = $"Assets/TearawaySnowKit/Models/LivingProps/{fbxName}.fbx";
                asset = AssetDatabase.LoadAssetAtPath<GameObject>(livingPath);
                if (asset == null)
                {
                    Debug.LogWarning($"[Chapter2SnowObstaclesTool] Missing Prop FBX: {path}");
                    return null;
                }
            }
            var go = UnityEngine.Object.Instantiate(asset, parent);
            go.name = instanceName;
            go.transform.position = pos;
            go.transform.rotation = rot;
            RemapMaterials(go, palette);

            if (addCollider)
            {
                bool hasRb = go.GetComponentInParent<Rigidbody>() != null;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = GetOrAdd<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = hasRb;
                }
            }
            return go;
        }

        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        public static void RemapMaterials(GameObject root, Dictionary<string, Material> palette)
        {
            if (root == null || palette == null) return;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string key = mats[i].name;
                    int dotIdx = key.IndexOf('.');
                    if (dotIdx > 0) key = key.Substring(0, dotIdx);
                    int spIdx = key.IndexOf(' ');
                    if (spIdx > 0) key = key.Substring(0, spIdx);
                    if (palette.TryGetValue(key, out Material mapped))
                    {
                        mats[i] = mapped;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
            }
        }

        private static void ReskinPrefabPart(Transform root, string childName, Material mat)
        {
            if (root == null || mat == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == childName)
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = mat;
                }
            }
        }

        public static Transform FindChildByPrefix(Transform root, string prefix)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != root && (t.name == prefix || t.name.StartsWith(prefix + ".") || t.name.StartsWith(prefix + " ")))
                    return t;
            }
            return null;
        }

        public static Transform ResetZoneRoot(string rootName)
        {
            var old = GameObject.Find(rootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var go = new GameObject(rootName);
            return go.transform;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Wire Fractured Ice Boulders")]
        public static string WireFracturedIceBouldersInScene()
        {
            const string ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
            string previousScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ch2ScenePath
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ch2ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

            var palette = new Dictionary<string, Material>
            {
                { "Mat_Ch2_IceCyan", AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter2/SnowValley/Mat_Ch2_IceCyan.mat") },
                { "Mat_Ch2_SnowWhite", AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter2/SnowValley/Mat_Ch2_SnowWhite.mat") },
                { "Mat_Ch2_IndigoCliff", AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter2/SnowValley/Mat_Ch2_IndigoCliff.mat") },
                { "Mat_Ch2_ChevronGold", AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter2/SnowValley/Mat_Ch2_ChevronGold.mat") },
            };

            int wired = 0;
            foreach (var barrier in UnityEngine.Object.FindObjectsByType<BreakableOrigamiBarrier>(FindObjectsInactive.Include))
            {
                Transform visualT = barrier.transform.Find("CrackedBoulderVisual");
                if (visualT == null)
                {
                    foreach (Transform t in barrier.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "Ch2_CrackedIceBoulder_Mesh")
                        {
                            visualT = t.parent != null && t.parent != barrier.transform ? t.parent : t;
                            break;
                        }
                    }
                }
                if (visualT == null) continue;

                if (AttachFracturedIceVisual(barrier.gameObject, visualT.gameObject, palette))
                {
                    EditorUtility.SetDirty(barrier.gameObject);
                    wired++;
                }
            }

            if (wired > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != ch2ScenePath && System.IO.File.Exists(previousScenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(previousScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }

            string summary = $"[Chapter2SnowObstaclesTool] Wired fractured ice boulders in SC_Chapter2-Revisi: {wired}";
            Debug.Log(summary);
            return summary;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Refresh Blizzard Wind Flipbook VFX")]
        public static string UpgradeBlizzardWindZonesInScene()
        {
            const string ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
            string previousScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ch2ScenePath
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                : UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ch2ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);

            Material windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
            int refreshed = 0;
            foreach (var wz in UnityEngine.Object.FindObjectsByType<PeriodicWindZoneObstacle>(FindObjectsInactive.Include))
            {
                if (!wz.UseWindSpellSheet) continue;
                if (windSpellMat != null) wz.CustomWindSpellMaterial = windSpellMat;
                wz.RefreshStylizedWindVisuals(windSpellMat);

                foreach (var ps in wz.GetComponentsInChildren<ParticleSystem>(true))
                {
                    EditorUtility.SetDirty(ps);
                    EditorUtility.SetDirty(ps.transform);
                    var pr = ps.GetComponent<ParticleSystemRenderer>();
                    if (pr != null) EditorUtility.SetDirty(pr);
                    if (PrefabUtility.IsPartOfPrefabInstance(ps))
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(ps.transform);
                        if (pr != null) PrefabUtility.RecordPrefabInstancePropertyModifications(pr);
                    }
                }
                EditorUtility.SetDirty(wz);
                if (PrefabUtility.IsPartOfPrefabInstance(wz))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(wz);
                }
                refreshed++;
            }

            if (refreshed > 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != ch2ScenePath && System.IO.File.Exists(previousScenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(previousScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            string summary = $"[Chapter2SnowObstaclesTool] Refreshed Blizzard Wind 4x2 flipbook VFX on {refreshed} wind zones.";
            Debug.Log(summary);
            return summary;
        }

        private static bool AttachFracturedIceVisual(GameObject wallGo, GameObject intactVisual, Dictionary<string, Material> palette)
        {
            if (wallGo == null || intactVisual == null) return false;

            Transform existingFrac = wallGo.transform.Find("FracturedBoulderShards");
            if (existingFrac != null) UnityEngine.Object.DestroyImmediate(existingFrac.gameObject);

            var fractured = InstantiateSnowProp("Ch2_CrackedIceBoulder_Fractured", wallGo.transform, "FracturedBoulderShards",
                Vector3.zero, Quaternion.identity, true, palette);
            if (fractured == null) return false;

            fractured.transform.localPosition = intactVisual.transform.localPosition;
            fractured.transform.localRotation = intactVisual.transform.localRotation;
            fractured.transform.localScale = intactVisual.transform.localScale;

            var ctrl = GetOrAdd<IceBoulderFractureController>(wallGo);
            ctrl.Configure(intactVisual, fractured);
            EditorUtility.SetDirty(ctrl);
            return true;
        }

        private static bool AttachFracturedTileShards(
            OrigamiFoldingTile ft, Transform pivot, GameObject plank, Dictionary<string, Material> palette)
        {
            if (ft == null || pivot == null || plank == null) return false;

            var old = pivot.Find("OrigamiSnowTile_Fractured");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var fractured = InstantiateSnowProp(
                "Ch2_OrigamiSnowTile_Fractured", pivot, "OrigamiSnowTile_Fractured",
                Vector3.zero, Quaternion.identity, true, palette);
            if (fractured == null)
            {
                ft.Configure(pivot, plank.GetComponent<Collider>(), plank, null);
                EditorUtility.SetDirty(ft);
                return false;
            }

            fractured.transform.localPosition = Vector3.zero;
            fractured.transform.localRotation = Quaternion.identity;
            Vector3 ps = plank.transform.localScale;
            fractured.transform.localScale = new Vector3(
                Mathf.Max(0.1f, ps.x / 4.5f),
                Mathf.Max(0.1f, ps.y / 0.42f),
                Mathf.Max(0.1f, ps.z / 5.05f));

            var plankRend = plank.GetComponent<Renderer>();
            if (plankRend != null && plankRend.sharedMaterial != null)
            {
                foreach (var r in fractured.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = plankRend.sharedMaterial;
            }

            ft.Configure(pivot, plank.GetComponent<Collider>(), plank, fractured);
            EditorUtility.SetDirty(ft);
            return true;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade OrigamiSnowTile Fracture (In-Place)", priority = 25)]
        public static void UpgradeOrigamiTilesInPlaceMenu()
        {
            int count = UpgradeOrigamiTilesInPlace();
            MarkDirtyAndSave();
            Debug.Log($"[Chapter2SnowObstaclesTool] Upgraded {count} OrigamiFoldingTile objects in-place.");
        }

        public static int UpgradeOrigamiTilesInPlace()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var tiles = UnityEngine.Object.FindObjectsByType<OrigamiFoldingTile>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int updated = 0;
            foreach (var ft in tiles)
            {
                if (ft == null) continue;
                Transform pivot = ft.transform.Find("FoldPivot") ?? ft.transform;
                Transform plankT = pivot.Find("OrigamiSnowTile") ?? ft.transform.Find("OrigamiSnowTile");
                if (plankT == null) continue;

                if (AttachFracturedTileShards(ft, pivot, plankT.gameObject, palette))
                    updated++;
            }
            return updated;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade Glider & BlizzardWindTurbin (In-Place)", priority = 29)]
        public static void UpgradeGliderAndWindTurbinInPlaceMenu()
        {
            string res = UpgradeGliderAndWindTurbinInPlace();
            MarkDirtyAndSave();
            Debug.Log($"[Chapter2SnowObstaclesTool] {res}");
        }

        public static string UpgradeGliderAndWindTurbinInPlace()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var gliderPrefab = EnsureIntroGliderPrefab(palette, forceRebuild: true);

            bool updatedGlider = false;
            var gliderGo = GameObject.Find("Ch2_IntroGlider_Vehicle");
            if (gliderGo != null)
            {
                Vector3 wPos = gliderGo.transform.position;
                Quaternion wRot = gliderGo.transform.rotation;
                Vector3 lScale = gliderGo.transform.localScale;

                for (int i = gliderGo.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(gliderGo.transform.GetChild(i).gameObject);

                var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFbxDir}/Ch2_WoodenGlider.fbx");
                if (fbxAsset != null)
                {
                    var inst = (GameObject)UnityEngine.Object.Instantiate(fbxAsset, gliderGo.transform, false);
                    inst.name = "Ch2_WoodenGlider_Mesh";
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = Vector3.one;
                    foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                        UnityEngine.Object.DestroyImmediate(col);
                    RemapMaterials(inst, palette);
                    updatedGlider = true;
                }

                gliderGo.transform.SetPositionAndRotation(wPos, wRot);
                gliderGo.transform.localScale = lScale;
                EditorUtility.SetDirty(gliderGo);
            }

            var skyIntro = UnityEngine.Object.FindAnyObjectByType<SkyDropPodIntro>(FindObjectsInactive.Include);
            if (skyIntro != null)
            {
                var sso = new SerializedObject(skyIntro);
                sso.FindProperty("hidePlayersUntilLanded").boolValue = true;
                if (gliderPrefab != null) sso.FindProperty("customVehiclePrefab").objectReferenceValue = gliderPrefab;
                if (gliderGo != null) sso.FindProperty("sceneVehicleAnchor").objectReferenceValue = gliderGo.transform;
                sso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(skyIntro);
            }

            bool updatedWind = false;
            var beaconGo = GameObject.Find("Adv3_DualWindBeacon");
            if (beaconGo != null)
            {
                Vector3 wPos = beaconGo.transform.position;
                Quaternion wRot = beaconGo.transform.rotation;
                Vector3 lScale = beaconGo.transform.localScale;

                var oldWell = FindChildByPrefix(beaconGo.transform, "Ch2_BlizzardWindTurbin_Well");
                if (oldWell != null) UnityEngine.Object.DestroyImmediate(oldWell.gameObject);
                var oldBlades = FindChildByPrefix(beaconGo.transform, "Ch2_BlizzardWindTurbin_Blades");
                if (oldBlades != null) UnityEngine.Object.DestroyImmediate(oldBlades.gameObject);

                var windFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFbxDir}/Ch2_BlizzardWindTurbin.fbx");
                if (windFbx != null)
                {
                    var inst = (GameObject)UnityEngine.Object.Instantiate(windFbx, beaconGo.transform, false);
                    inst.name = "__TempWindRoot__";
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = Vector3.one;
                    foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                        UnityEngine.Object.DestroyImmediate(col);
                    RemapMaterials(inst, palette);

                    var newWell = FindChildByPrefix(inst.transform, "Ch2_BlizzardWindTurbin_Well");
                    var newBlades = FindChildByPrefix(inst.transform, "Ch2_BlizzardWindTurbin_Blades");
                    if (newWell != null) newWell.SetParent(beaconGo.transform, true);
                    if (newBlades != null) newBlades.SetParent(beaconGo.transform, true);
                    UnityEngine.Object.DestroyImmediate(inst);

                    var gen = beaconGo.GetComponent<DualSlamWindGenerator>();
                    if (gen != null && newBlades != null)
                    {
                        var gso = new SerializedObject(gen);
                        gso.FindProperty("fanBlades").objectReferenceValue = newBlades;
                        gso.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(gen);
                    }
                    updatedWind = (newWell != null && newBlades != null);
                }

                beaconGo.transform.SetPositionAndRotation(wPos, wRot);
                beaconGo.transform.localScale = lScale;
                EditorUtility.SetDirty(beaconGo);
            }

            return $"UpdatedGlider={updatedGlider}, UpdatedWindTurbin={updatedWind}";
        }

        private static void MarkDirtyAndSave()
        {
            if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
#endif
