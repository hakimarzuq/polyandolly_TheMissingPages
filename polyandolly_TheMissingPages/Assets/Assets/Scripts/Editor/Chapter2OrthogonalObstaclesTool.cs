#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter2.Obstacles;
using PolyAndOlly.ChapterFlow;
using PolyAndOlly.Puzzle;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder M3 Chapter 2 Orthogonal (90° Grid Edition):
    /// - Memasang seluruh rintangan Zona 0..4 sejajar Chapter2GridSymmetry (0°, +90°, -90°) via SnapFloorY.
    /// - Memasang 2 mekanik eksklusif baru: SlipperyIceZone (Ice Skating Z1 & Z2) & RollingSnowballSpawner (Adv3).
    /// - Memasang 5 Mr. Kalkulator NPC (Start, Fase1, Fase2, Fase3, Penutup) & Portal_To_SC_Chapter3-Revisi
    ///   (1-pemain, tegak, tanpa label status).
    /// </summary>
    public static class Chapter2OrthogonalObstaclesTool
    {
        private const string LivingPropDir = "Assets/TearawaySnowKit/Models/LivingProps";
        private const string PortalVariantDir = "Assets/Prefabs/ChapterFlow/Variants";

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/2. Build Zones 0..4 Obstacles + Mechanics + NPCs + Portal (M3)", priority = 3)]
        public static void BuildAllM3Menu()
        {
            BuildAllZonesAndFlow();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        public static void BuildAllZonesAndFlow()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            Physics.SyncTransforms();

            RebuildZone0(palette);
            RebuildZone1(palette);
            RebuildZone2(palette);
            RebuildZone3(palette);
            RebuildZone4(palette);
            InstallMrKalkulatorNpcs();
            Physics.SyncTransforms();

            Debug.Log("<color=green>[Chapter2OrthogonalObstaclesTool]</color> M3 selesai: Zona 0..4 + SlipperyIceZone + RollingSnowball + 5 NPC + Portal_To_SC_Chapter3-Revisi!");
        }

        // =========================================================================
        // ZONE 0 — ARRIVAL SUMMIT, GEISERS & OVERLOOK (Z = 0 -> 190, ~280m)
        // =========================================================================

        public static void RebuildZone0(Dictionary<string, Material> palette)
        {
            Transform root = Chapter2SnowObstaclesTool.ResetZoneRoot("Zone_Adventure_00_LandingCove");

            // Twin Symbol Bridge crossing Z = 48..56 gap (Y = 16 -> 16m)
            float p1Y = Chapter2GridSymmetry.SnapFloorY(-2.0f, 44f, 15.8f) + 0.06f;
            float p2Y = Chapter2GridSymmetry.SnapFloorY(+2.0f, 44f, 15.8f) + 0.06f;
            Chapter2SnowObstaclesTool.BuildTwinSymbolRisingBridge(root, "Z0_Climb_RisingBridge",
                plate1Pos: new Vector3(-2.0f, p1Y, 44f), icon1: "▼",
                plate2Pos: new Vector3(+2.0f, p2Y, 44f), icon2: "■",
                closedWorldPos: new Vector3(0f, 12.8f, 52f),
                openWorldPos: new Vector3(0f, 15.85f, 52f),
                bridgeEuler: Vector3.zero,
                bridgeSize: new Vector3(7.6f, 0.48f, 8.8f),
                signPos: new Vector3(-5.5f, p1Y + 1.9f, 43.5f),
                signRot: Quaternion.Euler(0f, 16f, 0f),
                signText: "GERBANG SALJU\n<size=72%>Injak simbol ▼ + ■ bersama untuk menaikkan jembatan!</size>",
                palette: palette);

            // Warmup Geyser launching across Z=76..92 (16m chasm) onto P0_Overlook (0, 20, 102)
            float gY = Chapter2GridSymmetry.SnapFloorY(0f, 73f, 16f) + 0.05f;
            Chapter2SnowObstaclesTool.InstantiateSnowIceGeyser(root, "Z0_Summit_IceGeyser",
                new Vector3(0f, gY, 73f), Quaternion.identity,
                bounceVel: 14.5f, fwdBoost: 7.2f, scale: new Vector3(1.55f, 1.15f, 1.55f), palette: palette);

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_0B_Overlook", 1,
                new Vector3(0f, 20.05f, 102f), new Vector3(-2f, 20.1f, 102f), new Vector3(+2f, 20.1f, 102f), isSubCheckpoint: true);

            // Breakable Cracked Ice Wall along +X overlook traverse (X=44, Z=102)
            float wY = Chapter2GridSymmetry.SnapFloorY(44f, 102f, 20f);
            Chapter2SnowObstaclesTool.BuildBreakableIceWall(root, "Z0_Overlook_CrackedBoulder",
                new Vector3(44f, wY + 1.4f, 102f), new Vector3(10.8f, 3.6f, 1.6f), Quaternion.Euler(0f, 90f, 0f), palette);

            Chapter2SnowObstaclesTool.CreateSimpleSign(root, "Z0_OverlookSign",
                new Vector3(36f, wY + 1.95f, 96.5f), Quaternion.Euler(0f, 110f, 0f),
                "DINDING ES RETAK\n<size=72%>Berubah menjadi Poly Raksasa (1.5x) untuk menghancurkan es!</size>", palette);

            // Z0 Downhill Rolling Snowball challenge (Z = 114..178, Y = 20 -> 8m)
            CreateSnowballSpawner(root, "Z0_RollingSnowball_Spawner",
                new Vector3(88f, 19.9f, 118f), Vector3.forward, interval: 4.2f, speed: 9.2f, maxDist: 58f, palette);
            float zsY = Chapter2GridSymmetry.SnapFloorY(81.8f, 112f, 20f);
            Chapter2SnowObstaclesTool.CreateSimpleSign(root, "Z0_SnowballWarningSign",
                new Vector3(81.8f, zsY + 1.85f, 112f), Quaternion.Euler(0f, 25f, 0f),
                "BOLA SALJU AWAL!\n<size=72%>Berlindung di ceruk tebing atau hancurkan sebagai Poly (1.5x)!</size>", palette);

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_1_PreF1", 1,
                new Vector3(88f, 8.05f, 190f), new Vector3(86f, 8.1f, 188f), new Vector3(90f, 8.1f, 192f),
                isSubCheckpoint: true, rot: Quaternion.Euler(0f, 90f, 0f));
        }

        // =========================================================================
        // ZONE 1 — ICE SKATING, 104M GOA ES CATHEDRAL & SEESAW CANYON (~498m)
        // =========================================================================

        public static void RebuildZone1(Dictionary<string, Material> palette)
        {
            Transform root = Chapter2SnowObstaclesTool.ResetZoneRoot("Zone_Adventure_01_IceCavern");

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_3B_Adv1Start", 3,
                new Vector3(590f, 4.05f, 204f), new Vector3(588f, 4.1f, 204f), new Vector3(592f, 4.1f, 204f), isSubCheckpoint: true);

            // 1. Exclusive Area #1 (Skating floor dihapus atas permintaan user): Slalom rintangan di Ch2_Adv1_Seg0 (Z = 212..276, X = 590)
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_CrystalCluster_Ice", root, "Adv1_Skate_IcePillar_L",
                new Vector3(587.2f, 4.02f, 222f), Quaternion.identity, true, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv1_Skate_SlideWall_1",
                new Vector3(590f, 5.45f, 234f), new Vector3(4.8f, 2.8f, 1.1f), Quaternion.identity,
                new Vector3(3.2f, 0f, 0f), 0.72f, 0.0f, palette, useRedesignVisual: true);
            Chapter2SnowObstaclesTool.BuildBreakableIceWall(root, "Adv1_Skate_CrackedIce",
                new Vector3(590f, 5.30f, 246f), new Vector3(6.2f, 2.6f, 1.2f), Quaternion.identity, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv1_Skate_SlideWall_2",
                new Vector3(590f, 5.45f, 258f), new Vector3(4.8f, 2.8f, 1.1f), Quaternion.identity,
                new Vector3(3.2f, 0f, 0f), 0.72f, 0.5f, palette, useRedesignVisual: true);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_CrystalCluster_Ice", root, "Adv1_Skate_IcePillar_R",
                new Vector3(592.8f, 4.02f, 268f), Quaternion.Euler(0f, 90f, 0f), true, palette);

            // 2. Goa Es (-X 104m vault along Z = 296, X = 524..420): Twin Pendulums + Twin SlideSlabs + Lights
            Quaternion rotWest = Quaternion.Euler(0f, -90f, 0f);
            float eWallY = Chapter2GridSymmetry.SnapFloorY(542f, 296f, 4.0f);
            Chapter2SnowObstaclesTool.BuildBreakableIceWall(root, "Adv1_GoaEs_EntryWall",
                new Vector3(542f, eWallY + 1.4f, 296f), new Vector3(11.0f, 3.8f, 1.6f), rotWest, palette);

            Chapter2SnowObstaclesTool.InstantiateGlacialPendulum(root, "Adv1_GoaEs_IcePendulum_1",
                new Vector3(506f, Chapter2GridSymmetry.SnapFloorY(506f, 296f, 3.83f), 296f), rotWest, 1.9f, 0.0f, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv1_GoaEs_SlideSlab_1",
                new Vector3(486f, Chapter2GridSymmetry.SnapFloorY(486f, 296f, 3.63f) + 2.15f, 296f),
                new Vector3(5.6f, 4.4f, 1.3f), rotWest, new Vector3(4.6f, 0f, 0f), 0.65f, 0.0f, palette, useRedesignVisual: true);
            Chapter2SnowObstaclesTool.InstantiateGlacialPendulum(root, "Adv1_GoaEs_IcePendulum_2",
                new Vector3(464f, Chapter2GridSymmetry.SnapFloorY(464f, 296f, 3.42f), 296f), rotWest, 2.0f, 3.14f, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv1_GoaEs_SlideSlab_2",
                new Vector3(444f, Chapter2GridSymmetry.SnapFloorY(444f, 296f, 3.23f) + 2.15f, 296f),
                new Vector3(5.6f, 4.4f, 1.3f), rotWest, new Vector3(4.6f, 0f, 0f), 0.65f, 0.5f, palette, useRedesignVisual: true);

            for (int i = 0; i < 6; i++)
            {
                float lx = Mathf.Lerp(520f, 424f, i / 5f);
                var lGo = new GameObject($"GoaEs_AmbientGlow_{i + 1}");
                lGo.transform.SetParent(root, false);
                lGo.transform.position = new Vector3(lx, 8.8f, 296f);
                var l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = (i % 2 == 0) ? new Color(0.32f, 0.88f, 1.0f) : new Color(1.0f, 0.68f, 0.28f);
                l.range = 32f;
                l.intensity = 9.0f;
                l.shadows = LightShadows.None;
            }

            // 2B. Goa Es Falling Ceiling Icicles (9 hazards dropping from ceiling vault on player proximity)
            BuildGoaEsFallingIcicles(root, palette);

            // 3. Goa Es Exit Gap (X = 420..388, 32m Timed Fracturing OrigamiSnowTile Bridge)
            Chapter2SnowObstaclesTool.BuildFoldingOrigamiBridge(root, "Adv1_FoldingSnowBridge",
                startPos: new Vector3(419f, 3.0f, 296f), endPos: new Vector3(389f, 2.0f, 296f), tileCount: 7, palette: palette);

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_4_CavernExit", 4,
                new Vector3(376f, 2.05f, 296f), new Vector3(374f, 2.1f, 296f), new Vector3(378f, 2.1f, 296f), isSubCheckpoint: true);

            // 4. Seesaw Gorge (+Z gap Z = 352..370) + Backup Ice Geyser + Pendulum + Canyon Geyser (414..434)
            Chapter2SnowObstaclesTool.InstantiateCh1WeightSeesaw(root, "Adv1_Exit_WeightSeesaw",
                new Vector3(376f, 2.05f, 353f), Quaternion.identity, new Vector3(376f, 4.3f, 376f), palette);
            Chapter2SnowObstaclesTool.InstantiateSnowIceGeyser(root, "Adv1_Exit_AssistGeyser",
                new Vector3(371.5f, 2.05f, 350f), Quaternion.identity, 13.8f, 7.6f, new Vector3(1.4f, 1.1f, 1.4f), palette);

            Chapter2SnowObstaclesTool.InstantiateGlacialPendulum(root, "Adv1_Exit_GlacialPendulum",
                new Vector3(376f, 4.02f, 398f), Quaternion.identity, 1.95f, 0.7f, palette);

            Chapter2SnowObstaclesTool.InstantiateSnowIceGeyser(root, "Adv1_Exit_IceGeyser",
                new Vector3(376f, 4.05f, 411f), Quaternion.identity, 16.5f, 8.2f, new Vector3(1.6f, 1.2f, 1.6f), palette);
        }

        // =========================================================================
        // ZONE 2 — FROZEN RIVER RAFT, 3 PINE LOGS & DUAL SKATING + CRYO MAZE (~500m)
        // =========================================================================

        public static void RebuildZone2(Dictionary<string, Material> palette)
        {
            Transform root = Chapter2SnowObstaclesTool.ResetZoneRoot("Zone_Adventure_02_GlacialGorge");

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_6B_RiverDock", 6,
                new Vector3(-52f, 12.05f, 540f), new Vector3(-54f, 12.1f, 540f), new Vector3(-50f, 12.1f, 540f), isSubCheckpoint: true);

            // 1. Straight Action River Sled Raft (Z = 548..616, X = -52, elevated Y = 12m)
            var raftGO = Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Snow_SledRaft", root, "Adv2_CoopRiverRaft",
                new Vector3(-52f, 11.35f, 550f), Quaternion.identity, false, palette);
            if (raftGO != null)
            {
                var raftCol = raftGO.AddComponent<BoxCollider>();
                raftCol.size = new Vector3(4.6f, 0.9f, 6.0f);
                raftCol.center = new Vector3(0f, 0.35f, 0f);
                var raftRb = raftGO.AddComponent<Rigidbody>();
                raftRb.isKinematic = true;
                var raft = raftGO.AddComponent<CoopMovingRaft>();
                raft.Configure(new Vector3(0f, 0f, 62f), 7.6f, null);
            }
            Chapter2SnowObstaclesTool.InstantiateFrostArchBeam(root, "Adv2_River_FrostArch", new Vector3(-52f, 12.0f, 570f), Quaternion.identity, true, 2.8f, 13.0f, palette);
            Chapter2SnowObstaclesTool.InstantiateGlacialPendulum(root, "Adv2_River_Pendulum", new Vector3(-52f, 11.55f, 594f), Quaternion.identity, 1.8f, 0.0f, palette);

            // 2. Three Rotating Snow Pine Chasm Logs (Z = 636..718, Y = 12m)
            Chapter2SnowObstaclesTool.InstantiateFrostPineLog(root, "Adv2_FrostPineLog_1", new Vector3(-52f, 12.05f, 644f), Quaternion.identity, 40f, palette);
            Chapter2SnowObstaclesTool.InstantiateFrostPineLog(root, "Adv2_FrostPineLog_2", new Vector3(-52f, 12.10f, 676f), Quaternion.identity, -44f, palette);
            Chapter2SnowObstaclesTool.InstantiateFrostPineLog(root, "Adv2_FrostPineLog_3", new Vector3(-52f, 12.15f, 709f), Quaternion.identity, 46f, palette);

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_6C_SkatingCorner", 6,
                new Vector3(-52f, 12.05f, 730f), new Vector3(-54f, 12.1f, 728f), new Vector3(-50f, 12.1f, 732f),
                isSubCheckpoint: true, rot: Quaternion.Euler(0f, 90f, 0f));

            // 3. Steep Fast Downhill Ice Skating Chute (X = -40..+48, Y = 12.0 -> 2.5m) with NarrowWall canyon slalom
            Quaternion rotEast = Quaternion.Euler(0f, 90f, 0f);
            float chuteSignY = Chapter2GridSymmetry.SnapFloorY(-45f, 723f, 12f);
            Chapter2SnowObstaclesTool.CreateSimpleSign(root, "Adv2_DownhillSkateSign",
                new Vector3(-45f, chuteSignY + 1.95f, 723f), Quaternion.Euler(0f, 68f, 0f),
                "TURUNAN ES LICIN!\n<size=72%>Menghindar melewati celah tebing sempit saat meluncur cepat!</size>", palette);

            CreateSlipperyIceZone(root, "Adv2_SlipperyIceZone", new Vector3(4.0f, 8.25f, 730f), new Vector3(88f, 4.4f, 12.0f),
                Quaternion.Euler(0f, 0f, -6.16f), enableSlopeBoost: true, slopePushDir: Vector3.right);

            float p1Y = Chapter2GridSymmetry.SnapFloorY(-16f, 732.5f, 9.4f);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_CrystalCluster_Ice", root, "Adv2_Skate_IcePillar_1",
                new Vector3(-16f, p1Y, 732.5f), rotEast, true, palette);
            float iceWallY = Chapter2GridSymmetry.SnapFloorY(0f, 730f, 7.68f);
            Chapter2SnowObstaclesTool.BuildBreakableIceWall(root, "Adv2_Skate_CrackedIce",
                new Vector3(0f, iceWallY + 1.25f, 730f), new Vector3(4.4f, 2.6f, 1.1f), rotEast, palette);
            float p2Y = Chapter2GridSymmetry.SnapFloorY(16f, 728f, 5.95f);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_CrystalCluster_Ice", root, "Adv2_Skate_IcePillar_2",
                new Vector3(16f, p2Y, 728.0f), Quaternion.Euler(0f, 135f, 0f), true, palette);
            float sSlabY = Chapter2GridSymmetry.SnapFloorY(31f, 730f, 4.33f);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv2_Skate_SlideSlab",
                new Vector3(31f, sSlabY + 1.6f, 730f), new Vector3(4.2f, 3.2f, 1.1f), rotEast, new Vector3(3.0f, 0f, 0f), 0.7f, 0f, palette, useRedesignVisual: true);

            // Cryo Core Orb + Socket lowering East Drawbridge (X = 68..86, 18m gap)
            Chapter2SnowObstaclesTool.BuildCryoDrawbridgePuzzle(root, "Adv2_CryoBridgeGate",
                orbPos: new Vector3(53.0f, 2.60f, 725.0f),
                socketPos: new Vector3(63.0f, 2.55f, 735.0f),
                hingeWorldPos: new Vector3(68.0f, 2.50f, 730f),
                closedEuler: new Vector3(86f, 90f, 0f),
                openEuler: new Vector3(0f, 90f, 0f),
                deckSize: new Vector3(6.8f, 0.48f, 19.2f),
                signPos: new Vector3(50.5f, 4.45f, 723.0f),
                signText: "ALTAR JEMBATAN ES\n<size=72%>Olly pasang Inti Cryo ke Altar untuk menurunkan jembatan!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 75f, 0f));

            // 4. Rising Cryo Maze Climb (X = 86..156, Y = 2.5 -> 12m) - no AccordionRamp!
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv2_Climb_SlideSlab_1",
                new Vector3(100f, Chapter2GridSymmetry.SnapFloorY(100f, 730f, 4.3f) + 2.0f, 730f),
                new Vector3(5.0f, 4.0f, 1.2f), rotEast, new Vector3(4.2f, 0f, 0f), 0.65f, 0.0f, palette, useRedesignVisual: true);
            Chapter2SnowObstaclesTool.InstantiateGlacialPendulum(root, "Adv2_CryoMaze_Pendulum",
                new Vector3(120f, Chapter2GridSymmetry.SnapFloorY(120f, 730f, 7.0f), 730f), rotEast, 1.95f, 0.0f, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv2_CryoMaze_SlideSlab",
                new Vector3(142f, Chapter2GridSymmetry.SnapFloorY(142f, 730f, 10.1f) + 2.1f, 730f),
                new Vector3(5.4f, 4.2f, 1.2f), rotEast, new Vector3(4.5f, 0f, 0f), 0.68f, 0.4f, palette, useRedesignVisual: true);
        }

        // =========================================================================
        // ZONE 3 — CROSSWIND, 112M ROLLING SNOWBALL RAMP, CONDUIT & TURBIN (~502m)
        // =========================================================================

        public static void RebuildZone3(Dictionary<string, Material> palette)
        {
            Transform root = Chapter2SnowObstaclesTool.ResetZoneRoot("Zone_Adventure_03_BlizzardCliffs");

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_7_Adv3Start", 7,
                new Vector3(168f, 12.05f, 808f), new Vector3(166f, 12.1f, 806f), new Vector3(170f, 12.1f, 810f), rot: Quaternion.Euler(0f, -90f, 0f));

            // 1. Multiple Crosswinds & Guarded Sequence Drawbridge (Z = 808 & Z = 942)
            Quaternion rotWest = Quaternion.Euler(0f, -90f, 0f);
            Chapter2SnowObstaclesTool.InstantiateCh1WindZone(root, "Adv3_BlizzardWind_1",
                new Vector3(146f, Chapter2GridSymmetry.SnapFloorY(146f, 808f, 12f) + 0.05f, 808f), rotWest, Vector3.back, 8.2f, palette);
            Chapter2SnowObstaclesTool.InstantiateCh1WindZone(root, "Adv3_BlizzardWind_2",
                new Vector3(92f, Chapter2GridSymmetry.SnapFloorY(92f, 808f, 12.6f) + 0.05f, 808f), rotWest, Vector3.forward, 8.4f, palette);

            float sqY = Chapter2GridSymmetry.SnapFloorY(128f, 808f, 12f) + 0.06f;
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv3_PlateGuardSlab",
                new Vector3(126f, sqY + 1.4f, 808f), new Vector3(2.8f, 2.8f, 1.0f), rotWest, new Vector3(4.4f, 0f, 0f), 0.6f, 0f, palette, useRedesignVisual: true);
            Chapter2SnowObstaclesTool.BuildSequenceDrawbridge(root, "Adv3_SequenceDrawbridge",
                p1: new Vector3(130f, sqY, 804.2f), i1: "●",
                p2: new Vector3(130f, sqY, 808.0f), i2: "▼",
                p3: new Vector3(130f, sqY, 811.8f), i3: "■",
                hingeWorldPos: new Vector3(122f, 12.0f, 808f),
                closedEuler: new Vector3(85f, -90f, 0f),
                openEuler: new Vector3(0f, -90f, 0f),
                deckSize: new Vector3(7.6f, 0.46f, 16.5f),
                deckOffset: new Vector3(0f, -0.22f, 8.2f),
                signPos: new Vector3(134f, sqY + 1.95f, 801.8f),
                signText: "URUTAN IKON BADAI:\n<size=115%>1. ●  ->  2. ▼  ->  3. ■</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, -70f, 0f));

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_7B_PreSnowball", 7,
                new Vector3(64f, 14.05f, 808f), new Vector3(64f, 14.1f, 806f), new Vector3(64f, 14.1f, 810f), isSubCheckpoint: true, rot: rotWest);

            // 2. Exclusive Mechanic #2: Giant Rolling Snowball 112m Climbing Ramp (X = 52 -> -60, rolling +X)
            CreateSnowballSpawner(root, "Adv3_RollingSnowball_Spawner",
                new Vector3(-56f, 25.8f, 808f), Vector3.right, interval: 3.8f, speed: 10.2f, maxDist: 114f, palette);

            Chapter2SnowObstaclesTool.CreateSimpleSign(root, "Adv3_SnowballWarningSign",
                new Vector3(56f, 15.95f, 801.8f), Quaternion.Euler(0f, -110f, 0f),
                "BOLA SALJU RAKSASA!\n<size=72%>Berlindung di ceruk tebing atau hancurkan sebagai Poly (1.5x)!</size>", palette);

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_7C_ConduitStart", 7,
                new Vector3(-72f, 26.05f, 808f), new Vector3(-78f, 26.1f, 812f), new Vector3(-66f, 26.1f, 812f), isSubCheckpoint: true);

            // 3. Twin Parallel Conduit Split (West Poly X=-80, East Olly X=-64, Z=820..928)
            // West Plate (▲) opens East Gate; East Plate (■) lowers West Drawbridge across Z=878..892
            Chapter2SnowObstaclesTool.BuildSinglePlateBridge(root, "Adv3_Conduit_WestOpensEast",
                platePos: new Vector3(-80f, 26.06f, 856f), icon: "▲",
                hingeWorldPos: new Vector3(-64f, 28.1f, 874f),
                closedEuler: Vector3.zero, openEuler: new Vector3(0f, 0f, -86f),
                deckSize: new Vector3(6.8f, 4.2f, 1.0f), deckOffset: Vector3.zero,
                signPos: new Vector3(-83.5f, 27.9f, 852f),
                signText: "BUKA JALUR TIMUR\n<size=72%>Poly injak ▲ agar Olly lewat!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 18f, 0f));

            Chapter2SnowObstaclesTool.BuildSinglePlateBridge(root, "Adv3_Conduit_EastOpensWest",
                platePos: new Vector3(-64f, 26.06f, 862f), icon: "■",
                hingeWorldPos: new Vector3(-80f, 26.0f, 878f),
                closedEuler: new Vector3(86f, 0f, 0f), openEuler: Vector3.zero,
                deckSize: new Vector3(6.4f, 0.48f, 14.5f), deckOffset: new Vector3(0f, -0.22f, 7.25f),
                signPos: new Vector3(-60.5f, 27.9f, 858f),
                signText: "TURUNKAN JEMBATAN BARAT\n<size=72%>Olly injak ■ untuk jembatan Poly!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, -18f, 0f));

            // 4. Blizzard Wind Turbin Summit (P_Adv3_Turbin (-72, 26, 942) throwing +X across X=-58..-16)
            Quaternion rotEast = Quaternion.Euler(0f, 90f, 0f);
            var turbinGO = Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_BlizzardWindTurbin", root, "Adv3_DualWindBeacon",
                new Vector3(-72f, 26.0f, 942f), rotEast, false, palette);
            var btnL = Chapter2SnowObstaclesTool.CreateSlamButtonActor(root, "Adv3_DualBtn_L", new Vector3(-76f, 26.05f, 934.5f), false, palette);
            var btnR = Chapter2SnowObstaclesTool.CreateSlamButtonActor(root, "Adv3_DualBtn_R", new Vector3(-76f, 26.05f, 949.5f), false, palette);
            btnL.ConfigureBehavior(false, true, 1.15f);
            btnR.ConfigureBehavior(false, true, 1.15f);

            if (turbinGO != null)
            {
                var updraftCol = new GameObject("UpdraftTrigger").AddComponent<BoxCollider>();
                updraftCol.transform.SetParent(turbinGO.transform, false);
                updraftCol.transform.localPosition = new Vector3(0f, 5.5f, 0f);
                updraftCol.size = new Vector3(7.5f, 12f, 7.5f);
                updraftCol.isTrigger = true;

                var wpGO = new GameObject("WindParticles");
                wpGO.transform.SetParent(turbinGO.transform, false);
                wpGO.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                var updraftPs = wpGO.AddComponent<ParticleSystem>();

                var gen = turbinGO.AddComponent<DualSlamWindGenerator>();
                var windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
                if (windSpellMat != null)
                {
                    gen.UseWindSpellSheet = true;
                    gen.CustomWindSpellMaterial = windSpellMat;
                }
                var blades = Chapter2SnowObstaclesTool.FindChildByPrefix(turbinGO.transform, "Ch2_BlizzardWindTurbin_Blades");
                gen.Configure(btnL, btnR, blades, updraftCol, updraftPs, null, 15.0f, new Vector3(14.5f, 0f, 0f), 1.15f, 16.5f);
                gen.ConfigureNaturalWindThrow(new Vector3(-4f, 28.4f, 942f), 17.5f);
            }

            for (int r = 0; r < 5; r++)
            {
                float t = r / 4f;
                Chapter2SnowObstaclesTool.CreateSkyRing(root, $"Adv3_SkyBoostRing_{r + 1}",
                    new Vector3(Mathf.Lerp(-56f, -14f, t), 30.5f + Mathf.Sin(t * Mathf.PI) * 3.8f, 942f),
                    Quaternion.Euler(46f, 90f, 0f),
                    (r % 2 == 0) ? palette["Mat_Ch2_CoralCyan"] : palette["Mat_Ch2_ChevronGold"]);
            }

            // Additional ridge crosswinds along Z = 942 (pushing perpendicularly sideways along +/-Z across the walkway)
            Chapter2SnowObstaclesTool.InstantiateCh1WindZone(root, "Adv3_BlizzardWind_3",
                new Vector3(24f, Chapter2GridSymmetry.SnapFloorY(24f, 942f, 26.9f) + 0.05f, 942f), Quaternion.identity, Vector3.back, 8.6f, palette);
            Chapter2SnowObstaclesTool.InstantiateCh1WindZone(root, "Adv3_BlizzardWind_4",
                new Vector3(56f, Chapter2GridSymmetry.SnapFloorY(56f, 942f, 25.6f) + 0.05f, 942f), Quaternion.identity, Vector3.forward, 8.8f, palette);
        }

        // =========================================================================
        // ZONE 4 — FROST-MELT Y-FORK CO-OP FINALE & PORTAL TO CH.3 (~316m)
        // =========================================================================

        public static void RebuildZone4(Dictionary<string, Material> palette)
        {
            Transform root = Chapter2SnowObstaclesTool.ResetZoneRoot("Zone_Adventure_04_FrostMeltFinale");

            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_10_Delta", 10,
                new Vector3(96f, 16.05f, 1488f), new Vector3(92f, 16.1f, 1488f), new Vector3(100f, 16.1f, 1488f));

            // West Fork (Poly X = 85): Geyser + 13-Row Pattern Ice Tiles (1534..1585) + Crawl Arch + Drawbridge (1612..1630)
            float wgY = Chapter2GridSymmetry.SnapFloorY(85f, 1527f, 14.3f);
            Chapter2SnowObstaclesTool.InstantiateSnowIceGeyser(root, "Adv4_WestFork_IceGeyser",
                new Vector3(85f, wgY, 1527f), Quaternion.identity, 11.8f, 5.0f, new Vector3(1.5f, 1.1f, 1.5f), palette);
            Chapter2SnowObstaclesTool.BuildPatternTilesFromCh1(root, "Adv4_WestFork_PatternTiles",
                new Vector3(85f, 13.85f, 1534f), new Vector3(0f, -0.052f, 1f).normalized, 13, 4.2f, palette, useFloatingIceBlocks: true);
            Chapter2SnowObstaclesTool.InstantiateFrostArchBeam(root, "Adv4_WestFork_CrawlArch",
                new Vector3(85f, Chapter2GridSymmetry.SnapFloorY(85f, 1590f, 11.1f), 1590f), Quaternion.identity, false, 1.22f, 8.6f, palette);

            // East Fork (Olly X = 107): Pine Log 1 (1524..1550) + SlideSlabs + Pine Log 2 (1606..1632)
            Chapter2SnowObstaclesTool.InstantiateFrostPineLog(root, "Adv4_EastFork_Log1",
                new Vector3(107f, 13.9f, 1537f), Quaternion.identity, 42f, palette);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv4_EastFork_SlideSlab_1",
                new Vector3(107f, Chapter2GridSymmetry.SnapFloorY(107f, 1570f, 12.1f) + 2.1f, 1570f),
                new Vector3(5.0f, 4.2f, 1.2f), Quaternion.identity, new Vector3(4.2f, 0f, 0f), 0.65f, 0.0f, palette, true);
            Chapter2SnowObstaclesTool.BuildSlidingMonolith(root, "Adv4_EastFork_SlideSlab_2",
                new Vector3(107f, Chapter2GridSymmetry.SnapFloorY(107f, 1590f, 11.0f) + 2.1f, 1590f),
                new Vector3(5.0f, 4.2f, 1.2f), Quaternion.identity, new Vector3(4.2f, 0f, 0f), 0.65f, 0.5f, palette, true);
            Chapter2SnowObstaclesTool.InstantiateFrostPineLog(root, "Adv4_EastFork_Log2",
                new Vector3(107f, 9.5f, 1619f), Quaternion.identity, -44f, palette);

            // West Plate opens East Gate; East Telekinesis Altar lowers West Drawbridge
            float wpY = Chapter2GridSymmetry.SnapFloorY(85f, 1605f, 10.4f) + 0.06f;
            Chapter2SnowObstaclesTool.BuildSinglePlateBridge(root, "Adv4_WestUnlocksEastGate",
                platePos: new Vector3(85f, wpY, 1605f), icon: "▲",
                hingeWorldPos: new Vector3(107f, 11.2f, 1640f),
                closedEuler: Vector3.zero, openEuler: new Vector3(0f, 0f, -86f),
                deckSize: new Vector3(8.2f, 4.2f, 1.0f), deckOffset: Vector3.zero,
                signPos: new Vector3(81.5f, wpY + 1.9f, 1604f),
                signText: "BUKA JALUR TIMUR\n<size=72%>Injak ▲ agar rekan timur bisa lewat!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 18f, 0f));

            float eY = Chapter2GridSymmetry.SnapFloorY(107f, 1598f, 10.6f);
            Chapter2SnowObstaclesTool.BuildCryoDrawbridgePuzzle(root, "Adv4_WestGap_Dock",
                orbPos: new Vector3(110f, eY + 0.1f, 1598f),
                socketPos: new Vector3(104f, eY + 0.05f, 1601f),
                hingeWorldPos: new Vector3(85f, 10.0f, 1612f),
                closedEuler: new Vector3(86f, 0f, 0f),
                openEuler: Vector3.zero,
                deckSize: new Vector3(6.2f, 0.46f, 18.5f),
                signPos: new Vector3(101.5f, eY + 1.95f, 1598f),
                signText: "TURUNKAN JEMBATAN BARAT\n<size=72%>Olly pasang Inti Cryo ke Altar!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, -18f, 0f));

            // Merge Plaza -> Frost-Melt Slope -> Victory Portal Gate (1-player, upright, no label)
            Chapter2SnowObstaclesTool.CreateCheckpoint(root, "Checkpoint_11_PreGate", 11,
                new Vector3(96f, 8.05f, 1660f), new Vector3(93f, 8.1f, 1660f), new Vector3(99f, 8.1f, 1660f), isSubCheckpoint: true);

            float vpY = Chapter2GridSymmetry.SnapFloorY(96f, 1724f, 4.5f) + 0.06f;
            float gateFloorY = Chapter2GridSymmetry.SnapFloorY(96f, 1736f, 4.0f);
            Chapter2SnowObstaclesTool.BuildDualSlamCastleGate(root, "Adv4_VictoryPlates_Gate",
                btn1Pos: new Vector3(92.5f, vpY, 1724f),
                btn2Pos: new Vector3(99.5f, vpY, 1724f),
                gatePos: new Vector3(96f, gateFloorY, 1736f),
                gateRot: Quaternion.identity,
                gateScale: new Vector3(1.18f, 1.12f, 1.0f),
                signPos: new Vector3(87.2f, vpY + 1.95f, 1724f),
                signText: "GERBANG KASTIL AKHIR\n<size=68%>Ground Slam KIRI & KANAN bersamaan untuk membuka portal!</size>",
                palette: palette,
                signRot: Quaternion.Euler(0f, 18f, 0f));

            // PaperFragment + Portal_To_SC_Chapter3-Revisi (1 player, upright, NO label!)
            ChapterPortalGate gate = null;
            var portalPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PortalGate_Snow_Ch2.prefab");
            if (portalPref != null)
            {
                var portal = (GameObject)PrefabUtility.InstantiatePrefab(portalPref, root);
                portal.name = "Portal_To_SC_Chapter3-Revisi";
                portal.transform.position = new Vector3(96f, 4.0f, 1762f);
                portal.transform.rotation = Quaternion.identity;
                portal.transform.localScale = Vector3.one * 3.8f;

                var label = portal.transform.Find("Portal_StatusLabel");
                if (label != null) label.gameObject.SetActive(false);

                gate = portal.GetComponent<ChapterPortalGate>();
                if (gate != null)
                {
                    var soG = new SerializedObject(gate);
                    soG.FindProperty("targetSceneName").stringValue = "SC_Chapter3-Revisi";
                    soG.FindProperty("startDormant").boolValue = true;
                    soG.FindProperty("requireBothPlayers").boolValue = false;
                    soG.ApplyModifiedPropertiesWithoutUndo();
                    gate.SetDormantImmediate();
                    EditorUtility.SetDirty(gate);
                }
            }
            else
            {
                var portalGO = new GameObject("Portal_To_SC_Chapter3-Revisi");
                portalGO.transform.SetParent(root, false);
                portalGO.transform.position = new Vector3(96f, 6.0f, 1762f);
                var pCol = portalGO.AddComponent<BoxCollider>();
                pCol.isTrigger = true;
                pCol.size = new Vector3(9f, 6f, 3f);
                var trig = portalGO.AddComponent<SceneTransitionTrigger>();
                trig.TargetSceneName = "SC_Chapter3-Revisi";
            }

            var fragPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PaperFragment_Snow_Ch2.prefab");
            if (fragPref != null)
            {
                var frag = (GameObject)PrefabUtility.InstantiatePrefab(fragPref, root);
                frag.name = "PaperFragment_Ch2";
                frag.transform.position = new Vector3(96f, 4.5f, 1748f);
                var fp = frag.GetComponent<ChapterPaperFragmentPickup>();
                if (fp != null)
                {
                    fp.Configure("page_ch2", ChapterPortalBiome.Snow_Ch2, gate, lockAtStart: false, explicitInteract: true);
                    EditorUtility.SetDirty(fp);
                }
            }
        }

        // =========================================================================
        // 5 MR. KALKULATOR NPCS + NEW MECHANIC INSTANTIATORS
        // =========================================================================

        public static void InstallMrKalkulatorNpcs()
        {
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TutorialNpcSetup.PrefabPath) ?? TutorialNpcSetup.CreateOrUpdateNpcPrefab();
            if (npcPrefab == null) return;

            SpawnNpc("NPC_Tutorial_Ch2_Start", new Vector3(-5.2f, 14.0f, 5.5f), Quaternion.Euler(0f, 145f, 0f), npcPrefab,
                "MR. KALKULATOR — LEMBAH SALJU",
                new (string h, string b)[]
                {
                    ("Selamat Datang di Lembah Salju!", "Portal Chapter 1 mengantarkan kalian ke puncak lembah bersalju. Berjalanlah mengikuti koridor lurus 90° & lentera."),
                    ("Kemampuan Co-op!", "Gunakan Poly K giant (1.5x) untuk menghancurkan es retak & bola salju, serta Olly untuk memindahkan Inti Cryo."),
                });

            SpawnNpc("NPC_Tutorial_Ch2_Fase1", new Vector3(153f, 4.0f, 182.5f), Quaternion.Euler(0f, 55f, 0f), npcPrefab,
                "MR. KALKULATOR — FASE 1 (KUBUS, BALOK, TABUNG)",
                new (string h, string b)[]
                {
                    ("Stasiun Coaster Fase 1!", "Berdirilah di Lingkaran Studi untuk membaca materi Kubus, Balok, dan Tabung sebelum menaiki kereta tambang."),
                    ("Cara Bermain Coaster", "Satu pemain mengendarai kereta di jembatan kayu, sementara partner menekan tombol bangun ruang di stasiun agar palang rel terbuka!"),
                });

            SpawnNpc("NPC_Tutorial_Ch2_Fase2", new Vector3(368.5f, 2.0f, 495.5f), Quaternion.Euler(0f, -120f, 0f), npcPrefab,
                "MR. KALKULATOR — FASE 2 (BOLA, KERUCUT, LIMAS)",
                new (string h, string b)[]
                {
                    ("Stasiun Coaster Fase 2!", "Baca terlebih dahulu Lingkaran Studi kedua (Bola, Kerucut, Limas Segi Empat) sebelum menaiki kapsul rel!"),
                    ("Kerja Sama Lajur", "Tabrak hanya gerbang yang sesuai arahan simbol bangun ruang dari partner di stasiun!"),
                });

            SpawnNpc("NPC_Tutorial_Ch2_Fase3", new Vector3(86.5f, 24.0f, 932f), Quaternion.Euler(0f, 45f, 0f), npcPrefab,
                "MR. KALKULATOR — FASE 3 (REL GANDA Q&A)",
                new (string h, string b)[]
                {
                    ("Kereta Rel Ganda Berkecepatan Tinggi!", "Naiki kedua kereta bersebelahan setelah membaca materi evaluasi!"),
                    ("Tabrak Dinding Es Jawaban", "Sebutkan nama bangun ruang yang benar kepada partner agar partner dapat menerobos dinding es yang tepat!"),
                });

            SpawnNpc("NPC_Tutorial_Ch2_End", new Vector3(87.5f, 4.0f, 1748f), Quaternion.Euler(0f, 125f, 0f), npcPrefab,
                "MR. KALKULATOR — PERBATASAN NGARAI GURUN",
                new (string h, string b)[]
                {
                    ("Luar Biasa! Lembah Salju Telah Terlewati!", "Salju mulai mencair menjadi bebatuan hangat menuju Chapter 3: Ngarai Gurun Kering."),
                    ("Masuki Portal Berikutnya", "Cukup satu pemain memasuki Portal Salju untuk langsung melanjutkan petualangan ke Chapter 3!"),
                });
        }

        private static void SpawnNpc(string name, Vector3 pos, Quaternion rot, GameObject prefab, string title, (string h, string b)[] pagesData)
        {
            var old = GameObject.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);

            var npc = go.GetComponent<TutorialNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("npcTitle").stringValue = title;
            so.FindProperty("useProximityPopIn").boolValue = true;
            so.FindProperty("appearRadius").floatValue = 6.8f;
            so.FindProperty("disappearRadius").floatValue = 11.5f;
            var pages = so.FindProperty("pages");
            pages.ClearArray();
            for (int i = 0; i < pagesData.Length; i++)
            {
                pages.InsertArrayElementAtIndex(i);
                var el = pages.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("pageTitle").stringValue = pagesData[i].h;
                el.FindPropertyRelative("pageContent").stringValue = pagesData[i].b;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            npc.EnsureInteractUI();
            EditorUtility.SetDirty(npc);
        }

        private static void CreateSlipperyIceZone(Transform parent, string name, Vector3 center, Vector3 size,
            Quaternion? rotation = null, bool enableSlopeBoost = false, Vector3? slopePushDir = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            var zone = go.AddComponent<SlipperyIceZone>();
            if (enableSlopeBoost)
                zone.ConfigureSlopePush(slopePushDir ?? Vector3.right, 9.8f, 7.2f, 9.4f);
        }

        private static void CreateSnowballSpawner(Transform root, string spawnerName, Vector3 pos, Vector3 dir,
            float interval, float speed, float maxDist, Dictionary<string, Material> palette)
        {
            var spawnerGo = new GameObject(spawnerName);
            spawnerGo.transform.SetParent(root, false);
            spawnerGo.transform.position = pos;
            GameObject sbTpl = null;
            var sbAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_RollingSnowball_Giant.fbx");
            if (sbAsset != null)
            {
                sbTpl = UnityEngine.Object.Instantiate(sbAsset, spawnerGo.transform);
                sbTpl.name = "RollingSnowball_Template";
                sbTpl.transform.localPosition = Vector3.zero;
                sbTpl.transform.localRotation = Quaternion.identity;
                Chapter2SnowObstaclesTool.RemapMaterials(sbTpl, palette);
                foreach (var c in sbTpl.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(c);
                var sc = sbTpl.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 1.32f;
            }
            var spawner = spawnerGo.AddComponent<RollingSnowballSpawner>();
            spawner.Configure(sbTpl, dir, interval: interval, speed: speed, maxDist: maxDist);
        }

        private static void BuildGoaEsFallingIcicles(Transform root, Dictionary<string, Material> palette)
        {
            var zoneGo = new GameObject("Adv1_GoaEs_FallingIcicles");
            zoneGo.transform.SetParent(root, false);
            zoneGo.transform.position = new Vector3(472f, 6.8f, 296f);
            var zoneCol = zoneGo.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(106f, 10.5f, 12.6f);

            var icicleAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_CeilingIcicle_Hazard.fbx");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Standard");
            Material ringMat = new Material(unlitShader) { name = "Mat_Ch2_IcicleWarningRing" };
            ringMat.color = new Color(0.24f, 0.92f, 1.0f, 1f);
            if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", new Color(0.24f, 0.92f, 1.0f, 1f));

            float[] xCoords = { 514f, 502f, 492f, 480f, 472f, 458f, 449f, 436f, 426f };
            float[] zOffsets = { -1.45f, 1.45f, 0f, -1.40f, 1.40f, 0f, -1.45f, 1.45f, 0f };
            var list = new List<FallingIcicleHazard>();

            for (int i = 0; i < xCoords.Length; i++)
            {
                float ix = xCoords[i];
                float iz = 296f + zOffsets[i];
                float floorY = 4.0f - ((524f - ix) / 104f) * 1.0f;
                // Vault ceiling drops laterally from central peak (7.25m) to ~6.45m over side lanes so caps tuck flush inside rock
                float ceilY = floorY + (Mathf.Abs(zOffsets[i]) > 0.5f ? 6.45f : 7.25f);

                var itemGo = new GameObject($"GoaEs_CeilingIcicle_{i + 1:D2}");
                itemGo.transform.SetParent(zoneGo.transform, false);
                itemGo.transform.position = new Vector3(ix, ceilY, iz);

                GameObject vis;
                if (icicleAsset != null)
                {
                    vis = UnityEngine.Object.Instantiate(icicleAsset, itemGo.transform);
                    vis.name = "Visual";
                    vis.transform.localPosition = Vector3.zero;
                    vis.transform.localRotation = Quaternion.Euler(0f, i * 42f, 0f);
                    Chapter2SnowObstaclesTool.RemapMaterials(vis, palette);
                    foreach (var c in vis.GetComponentsInChildren<Collider>(true))
                        UnityEngine.Object.DestroyImmediate(c);
                }
                else
                {
                    vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    vis.name = "Visual";
                    vis.transform.SetParent(itemGo.transform, false);
                    vis.transform.localScale = new Vector3(0.8f, 2.2f, 0.8f);
                    UnityEngine.Object.DestroyImmediate(vis.GetComponent<Collider>());
                }

                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "FloorWarningRing";
                ring.transform.SetParent(itemGo.transform, false);
                ring.transform.localScale = new Vector3(2.8f, 0.03f, 2.8f);
                UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());
                ring.GetComponent<MeshRenderer>().sharedMaterial = ringMat;

                var hazard = itemGo.AddComponent<FallingIcicleHazard>();
                hazard.Configure(vis.transform, ring.transform, ceilY, floorY, warnSec: 0.85f);
                list.Add(hazard);
            }

            var zone = zoneGo.AddComponent<FallingIcicleCeilingZone>();
            zone.Configure(list, range: 13.5f);
        }
    }
}
#endif
