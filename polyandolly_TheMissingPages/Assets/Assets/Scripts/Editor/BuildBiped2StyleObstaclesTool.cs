using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.Events;
using TMPro;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengganti rintangan rumit Zona 1-5 Chapter 1 dengan rintangan simpel, ritmis, & visual ala Biped 2
    /// (https://youtu.be/NPk9ykAOS4w), sambil mempertahankan Intro_JungleCaves, Stage_Puzzle_01..04,
    /// Jungkat-Jungkit (Zona 2), Barel Berputar bersih tanpa palu (Zona 4), dan Rintangan Angin + Kipas (Zona 4).
    /// </summary>
    public static class BuildBiped2StyleObstaclesTool
    {
        private const string MatDir = "Assets/Materials/Chapter1/Expansion";

        [MenuItem("Tools/Poly & Olly/Rebuild Chapter 1 Biped2 Obstacles")]
        public static void RebuildMenu()
        {
            RebuildAllZones(true);
        }

        public static void RebuildAllZones(bool showDialog = false)
        {
            EnsureMaterialsFolder();
            var mats = LoadMats();

            RebuildZone1(mats);
            RebuildZone2(mats);
            RebuildZone3(mats);
            UpgradeZone4PreservingCore(mats);
            RebuildZone5(mats);

            if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[BuildBiped2StyleObstaclesTool] Successfully rebuilt Zones 1-3 & 5 to Biped 2 style and upgraded Zone 4 cleanly.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Chapter 1 Biped 2 Obstacles Rebuilt",
                    "Zona 1-5 telah diperbarui dengan rintangan simpel ala Biped 2 (Intro Gua, Glass Bridge, Jungkat-Jungkit, Barel Berputar bersih, & Rintangan Angin dipertahankan).",
                    "OK");
            }
        }

        // =====================================================================
        // ZONA 1: Awakening Woods (Z = 0 -> 66, X = -25 -> 35, Y = 0)
        // Mempertahankan Intro_JungleCaves & Checkpoint_Adv1_Reunion
        // =====================================================================
        private static void RebuildZone1(MatSet mats)
        {
            GameObject z1 = GameObject.Find("Zone_Adventure_01_AwakeningWoods");
            if (z1 == null) return;
            z1.transform.position = Vector3.zero;

            // Pertahankan Intro_JungleCaves, Checkpoint_Adv1_Reunion, IntroBanner, & Tearaway_Zone_01_AwakeningWoods
            ClearChildrenExcept(z1.transform, new HashSet<string>
            {
                "Intro_JungleCaves",
                "Checkpoint_Adv1_Reunion",
                "IntroBanner",
                "Tearaway_Zone_01_AwakeningWoods"
            });

            GameObject root = new GameObject("Biped2_Zone1_Flow");
            root.transform.SetParent(z1.transform, false);

            // 1A. Koin pemandu di atas pulau Blender Z1_Isl_1A_ReunionMeadow (X[-33..-17], Z[-0.5..31.0], Y=0)
            SpawnCoinTrail(root.transform, "Z1_Coins_1A", new Vector3(-25f, 0.75f, 11f), new Vector3(-25f, 0.75f, 24f), 5, mats);

            // 1B. Co-op Twin Symbol Plates (▼ + ■) -> Menurunkan Drawbridge Batu Berengsel Z1_Bridge_1B (Z = 31..43)
            GameObject platePuzzleGo = new GameObject("Z1_CoopSymbolPlates");
            platePuzzleGo.transform.SetParent(root.transform, false);

            CreateSignBoard("Z1_SymbolClueSign", platePuzzleGo.transform,
                new Vector3(-29.8f, 2.0f, 24.5f), Quaternion.Euler(0f, 30f, 0f),
                "CO-OP SIMBOL:  <color=#00E5FF>▼ POLY</color>  +  <color=#FFD54F>■ OLLY</color>\n<size=72%>Injak kedua plat bersama untuk menurunkan jembatan batu!</size>",
                mats.CyanGlow, mats, width: 7.0f);

            var slotPoly = CreateFloorPlate("Z1_Plate_Poly", platePuzzleGo.transform, new Vector3(-28.2f, 0.05f, 27.8f), "▼", mats.CyanGlow, mats);
            var slotOlly = CreateFloorPlate("Z1_Plate_Olly", platePuzzleGo.transform, new Vector3(-21.8f, 0.05f, 27.8f), "■", mats.GoldGlow, mats);

            // Engsel di bibir Z1_Isl_1B (Z=43.0, Y=0). Idle: +86 deg (tegak KE ATAS di antara menara Z1_DrawbridgeTower_W/E!). Solved: 0 deg (datar Z=31..43).
            GameObject bridgePivot = new GameObject("Z1_Bridge_1B_Pivot");
            bridgePivot.transform.SetParent(platePuzzleGo.transform, false);
            bridgePivot.transform.position = new Vector3(-25.0f, 0.0f, 43.0f);
            bridgePivot.transform.localRotation = Quaternion.Euler(86.0f, 0f, 0f);

            GameObject bridge1B = CreateBox("Z1_Bridge_1B", bridgePivot.transform,
                new Vector3(0f, -0.22f, -6.0f), new Vector3(8.4f, 0.44f, 12.0f), Quaternion.identity, mats.StoneGate);
            CreateBox("Z1_BridgeRailL", bridge1B.transform, new Vector3(-0.48f, 0.72f, 0f), new Vector3(0.05f, 0.90f, 0.98f), Quaternion.identity, mats.CaveDarkRock);
            CreateBox("Z1_BridgeRailR", bridge1B.transform, new Vector3( 0.48f, 0.72f, 0f), new Vector3(0.05f, 0.90f, 0.98f), Quaternion.identity, mats.CaveDarkRock);

            TextMeshPro status1B = platePuzzleGo.transform.Find("Z1_SymbolClueSign/Text").GetComponent<TextMeshPro>();
            var puzzle1B = platePuzzleGo.AddComponent<SimpleSymbolPlatePuzzle>();
            puzzle1B.Configure(true, bridgePivot.transform, new Vector3(-25.0f, 0.0f, 43.0f), Vector3.zero, status1B,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { slotPoly, slotOlly }, radius: 1.55f, enableColOnSolve: true);

            // 1C. Sanctuary 1B berpagar tebing batu 5.4m (X[-29.5..+14.5], Z[44.25..54.75]) -> Jembatan Gantung -> 1C -> Stage_Puzzle_01
            CreateCheckpoint("Checkpoint_Adv1_Mid", root.transform, new Vector3(-21.0f, 0f, 49.5f), 7.0f, 0);

            // Mini Orb Socket (gerbang tinggi 5.0m menutup penuh celah ngarai batu Z[44.2..54.8] -> tidak bisa dilompati!)
            CreateOrbSocketPuzzle(root.transform, "Z1_OrbPuzzle",
                orbStartPos: new Vector3(-15.5f, 0.75f, 51.0f),
                socketPos: new Vector3(-9.0f, 0.12f, 49.5f),
                gateStartPos: new Vector3(-2.5f, 2.5f, 49.5f),
                gateOpenPos: new Vector3(-2.5f, -3.5f, 49.5f),
                gateSize: new Vector3(1.3f, 5.0f, 10.6f),
                signPos: new Vector3(-13.0f, 2.2f, 53.8f),
                signText: "BOLA ENERGI\n<size=72%>Dorong / Telekinesis bola ke Lingkaran Emas!</size>",
                mats: mats);

            // Dual Sliding Monoliths (tinggi 4.8m, 100% di atas tanah Z1_Isl_1B X=3.5 & X=9.5, jauh sebelum bibir jembatan X=14.5)
            CreateSlidingBarrier(root.transform, "Z1_SlideWall_1", new Vector3(3.5f, 2.4f, 49.5f), new Vector3(1.5f, 4.8f, 6.2f), new Vector3(0f, 0f, 5.2f), 0.48f, 0.0f, mats.StoneGate, mats.GoldGlow);
            CreateSlidingBarrier(root.transform, "Z1_SlideWall_2", new Vector3(9.5f, 2.4f, 49.5f), new Vector3(1.5f, 4.8f, 6.2f), new Vector3(0f, 0f, 5.2f), 0.48f, 0.5f, mats.StoneGate, mats.CyanGlow);

            SpawnCoinTrail(root.transform, "Z1_Coins_1C", new Vector3(15.5f, 0.75f, 49.5f), new Vector3(24.5f, 0.75f, 49.5f), 5, mats);
            SpawnCoinTrail(root.transform, "Z1_Coins_1D", new Vector3(27.5f, 0.75f, 52.5f), new Vector3(35.0f, 0.75f, 63.0f), 4, mats);
        }

        // =====================================================================
        // ZONA 2: Pendulum Gorge (35, 0, 123.5) -> Checkpoint_1 (-45, 10, 199.7)
        // Dipertahankan: Obstacle_WeightSeesaw (Jungkat-Jungkit Co-op)!
        // =====================================================================
        private static void RebuildZone2(MatSet mats)
        {
            GameObject z2 = GameObject.Find("Zone_Adventure_02_PendulumGorge");
            if (z2 == null) return;
            z2.transform.position = Vector3.zero;
            ClearChildrenExcept(z2.transform, new HashSet<string> { "Tearaway_Zone_02_PendulumGorge" });

            GameObject root = new GameObject("Biped2_Zone2_Flow");
            root.transform.SetParent(z2.transform, false);

            // Arrival Deck dari Stage_Puzzle_01 (maxZ = 123.45) di atas Z2_Isl_2A_ArrivalEast
            CreateCheckpoint("Checkpoint_Adv2_Start", root.transform, new Vector3(35.0f, 0f, 126.5f), 6.0f, 1);
            CreateSignBoard("Z2_Banner", root.transform, new Vector3(35.0f, 2.1f, 141.0f), Quaternion.identity,
                "ZONA 2 — LEMBAH BATU & JUNGKAT-JUNGKIT\n<size=72%>Ikuti ubin berpola (=), lewati bandul ayun, lalu meluncur bersama!</size>",
                mats.GoldGlow, mats, width: 7.5f);

            // 2A. Pattern Stepping Tiles Bridge merentasi jurang 17.8m (X = 22.0 -> 4.2, Z = 138)
            BuildPatternTileBridge(root.transform, "Z2_PatternTiles",
                startPos: new Vector3(19.6f, -0.25f, 138.0f), stepDir: Vector3.left, rows: 4, spacing: 4.4f, mats: mats);

            // Jembatan Sempit Pendulum (2B: lebar 5.2m, X[-31.0..+4.2], Z=138) -> 3 bandul diputar 90° menyapu tegak lurus Utara <-> Selatan!
            CreatePendulum(root.transform, "Z2_Pendulum_1", new Vector3(-2.5f, 0f, 138.0f), 1.65f, 0.0f, mats);
            CreatePendulum(root.transform, "Z2_Pendulum_2", new Vector3(-13.5f, 0f, 138.0f), 1.65f, 2.09f, mats);
            CreatePendulum(root.transform, "Z2_Pendulum_3", new Vector3(-24.5f, 0f, 138.0f), 1.65f, 4.18f, mats);
            // Koin di celah aman antar bandul
            SpawnCoinTrail(root.transform, "Z2_Coins_Safe1", new Vector3(2.0f, 0.75f, 138f), new Vector3(-8.0f, 0.75f, 138f), 2, mats);
            SpawnCoinTrail(root.transform, "Z2_Coins_Safe2", new Vector3(-19.0f, 0.75f, 138f), new Vector3(-29.0f, 0.75f, 138f), 2, mats);

            // 2B. JUNGKAT-JUNGKIT CO-OP (sisi Barat X = -47.5, Z = 155.5) jauh terpisah dari jalur Drawbridge Timur (X = -40.2)!
            CreateCheckpoint("Checkpoint_Adv2_Seesaw", root.transform, new Vector3(-45.5f, 0f, 146.5f), 7.5f, 1);
            BuildWeightSeesaw(root.transform, new Vector3(-47.5f, 0f, 155.5f), mats);

            // Tebing Atas (2D: Y = 6.0, Z[168.0..181.5]) + Plat Tekan Kuning untuk menurunkan Drawbridge Batu (X = -40.2)
            CreateCheckpoint("Checkpoint_Adv2_UpperCliff", root.transform, new Vector3(-45.0f, 6.0f, 177.0f), 7.5f, 1);

            GameObject upperUnlockGo = new GameObject("Z2_UpperRampPlatePuzzle");
            upperUnlockGo.transform.SetParent(root.transform, false);
            var upperSlot = CreateFloorPlate("Z2_Plate_DropRamp", upperUnlockGo.transform, new Vector3(-40.2f, 6.05f, 171.5f), "■", mats.GoldGlow, mats);

            // Drawbridge Z2 berengsel di (X=-40.2, Y=6.0, Z=168.0): Idle = +85° (tegak KE ATAS di atas 2D!). Solved = -33.69° (turun mulus ke Z=159.0, Y=0 di bibir 2C!).
            GameObject rampPivot = new GameObject("Z2_PolyWideRamp_Pivot");
            rampPivot.transform.SetParent(upperUnlockGo.transform, false);
            rampPivot.transform.position = new Vector3(-40.2f, 6.0f, 168.0f);
            rampPivot.transform.localRotation = Quaternion.Euler(85.0f, 0f, 0f);
            GameObject rampDeck = CreateBox("Z2_PolyWideRamp_Mesh", rampPivot.transform, new Vector3(0f, -0.22f, -5.41f), new Vector3(4.2f, 0.44f, 10.82f), Quaternion.identity, mats.StoneGate);
            CreateBox("Z2_RampCurbL", rampDeck.transform, new Vector3(-0.46f, 0.65f, 0f), new Vector3(0.06f, 0.6f, 0.98f), Quaternion.identity, mats.CaveDarkRock);
            CreateBox("Z2_RampCurbR", rampDeck.transform, new Vector3( 0.46f, 0.65f, 0f), new Vector3(0.06f, 0.6f, 0.98f), Quaternion.identity, mats.CaveDarkRock);

            var rampPuzzle = upperUnlockGo.AddComponent<SimpleSymbolPlatePuzzle>();
            rampPuzzle.Configure(true, rampPivot.transform, new Vector3(-40.2f, 6.0f, 168.0f), new Vector3(-33.69f, 0f, 0f),
                null, new List<SimpleSymbolPlatePuzzle.PlateSlot> { upperSlot }, radius: 1.75f, enableColOnSolve: true);

            // 2C. Bantalan Pantul Kuning (Y=6 -> Y=10) menuju Z2_Isl_2E (Z=186.5..194.15) -> Stage_Puzzle_02
            CreateBounceCushion(root.transform, "Z2_BouncePillow_End", new Vector3(-45.0f, 6.1f, 179.3f), Quaternion.identity,
                bounceVel: 11.4f, forwardBoost: 5.8f, mats: mats, scale: new Vector3(4.4f, 0.9f, 4.4f));

            // Perbarui KillZone Zone 2 di bawah perut pulau Blender (depth ~8.8m)
            ResizeKillZone("KillZone_Z2_Low_Y0", new Vector3(-10f, -9.5f, 155f), new Vector3(125f, 3f, 80f));
            ResizeKillZone("KillZone_Z2Mid_P2_Y10", new Vector3(-45f, 0.5f, 222f), new Vector3(60f, 3f, 70f));
        }

        // =====================================================================
        // ZONA 3: Steppe Cliffs (-45, 10, 253.1) -> Checkpoint_2 (50, 25, 339.3)
        // 3 Bounce Cushions -> 3-Symbol Sequence Drawbridge -> Slide Strip + Orb Canyon
        // =====================================================================
        private static void RebuildZone3(MatSet mats)
        {
            GameObject z3 = GameObject.Find("Zone_Adventure_03_SteppeCliffs");
            if (z3 == null) return;
            z3.transform.position = Vector3.zero;
            ClearChildrenExcept(z3.transform, new HashSet<string> { "Tearaway_Zone_03_SteppeCliffs" });

            GameObject root = new GameObject("Biped2_Zone3_Flow");
            root.transform.SetParent(z3.transform, false);

            // Arrival Deck 3A (Y = 10)
            CreateCheckpoint("Checkpoint_Adv3_Start", root.transform, new Vector3(-45.0f, 10.0f, 256.0f), 6.0f, 2);
            CreateSignBoard("Z3_Banner", root.transform, new Vector3(-47.5f, 12.1f, 263.8f), Quaternion.Euler(0f, 35f, 0f),
                "ZONA 3 — BANTAL EMPUK & URUTAN IKON\n<size=72%>Lompat di bantalan kuning, lalu injak ubin sesuai papan!</size>",
                mats.GoldGlow, mats, width: 7.2f);

            // 3A. 3 Bounce Pillows di atas pulau melangkah terpisah (3B, 3C, 3D: Y=10 -> 13.4 -> 16.8 -> 20.0)
            CreateBounceCushion(root.transform, "Z3_BouncePillow_1", new Vector3(-31.5f, 10.1f, 261.0f), Quaternion.Euler(0f, 90f, 0f), 11.4f, 5.6f, mats, new Vector3(4.2f, 0.9f, 4.2f));
            CreateBounceCushion(root.transform, "Z3_BouncePillow_2", new Vector3(-19.8f, 13.5f, 261.0f), Quaternion.Euler(0f, 90f, 0f), 11.4f, 5.6f, mats, new Vector3(4.2f, 0.9f, 4.2f));
            CreateBounceCushion(root.transform, "Z3_BouncePillow_3", new Vector3(-8.4f,  16.9f, 261.5f), Quaternion.identity,           11.4f, 5.6f, mats, new Vector3(4.2f, 0.9f, 4.2f));

            // 3B. Plateau Tengah 3E (X[-11.5..+16.5], Y=20) + Puzzle 3-Symbol Sequence (● -> ▼ -> ■) -> Drawbridge Batu ke 3F
            CreateCheckpoint("Checkpoint_Adv3_Mid", root.transform, new Vector3(-6.5f, 20.0f, 276.5f), 6.0f, 2);

            GameObject seqPuzzleGo = new GameObject("Z3_SymbolSequencePuzzle");
            seqPuzzleGo.transform.SetParent(root.transform, false);
            CreateSignBoard("Z3_SeqClueWall", seqPuzzleGo.transform, new Vector3(3.5f, 22.4f, 286.2f), Quaternion.identity,
                "IKUTI URUTAN IKON:\n<size=140%><color=#00E5FF>1. ●</color>  ->  <color=#FFD54F>2. ▼</color>  ->  <color=#7CFF6B>3. ■</color></size>",
                mats.GoldGlow, mats, width: 8.2f);

            var seq1 = CreateFloorPlate("Z3_HexPad_1", seqPuzzleGo.transform, new Vector3(-1.0f, 20.05f, 276.5f), "●", mats.CyanGlow, mats);
            var seq2 = CreateFloorPlate("Z3_HexPad_2", seqPuzzleGo.transform, new Vector3( 3.5f, 20.05f, 280.5f), "▼", mats.GoldGlow, mats);
            var seq3 = CreateFloorPlate("Z3_HexPad_3", seqPuzzleGo.transform, new Vector3( 8.0f, 20.05f, 276.5f), "■", mats.GoldGlow, mats);

            // Engsel di bibir Barat 3F (X=24.5, Y=25, Z=279). Idle: (0,0,-85) -> tegak KE ATAS di antara menara Z3_SeqGate_S/N! Solved: (0,0,+31.4) -> mendarat presisi di 3E (X=16.3, Y=20)!
            GameObject seqPivot = new GameObject("Z3_SequenceBridge_Pivot");
            seqPivot.transform.SetParent(seqPuzzleGo.transform, false);
            seqPivot.transform.position = new Vector3(24.5f, 25.0f, 279.0f);
            seqPivot.transform.localRotation = Quaternion.Euler(0f, 0f, -85.0f);

            GameObject stoneStairDeck = CreateBox("Z3_SequenceRamp_Deck", seqPivot.transform,
                new Vector3(-4.80f, -0.22f, 0f), new Vector3(9.60f, 0.44f, 5.4f), Quaternion.identity, mats.StoneGate);
            TextMeshPro seqLbl = seqPuzzleGo.transform.Find("Z3_SeqClueWall/Text").GetComponent<TextMeshPro>();
            var seqPuzzle = seqPuzzleGo.AddComponent<SimpleSymbolPlatePuzzle>();
            seqPuzzle.Configure(false, seqPivot.transform, new Vector3(24.5f, 25.0f, 279.0f), new Vector3(0f, 0f, 31.4f), seqLbl,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { seq1, seq2, seq3 }, radius: 1.55f, enableColOnSolve: true);

            // 3C. High Cliff 3F (Y=25): Slide Strip -> Jembatan -> 3G Walled Orb Gorge -> Stage_Puzzle_03 (50, 25, 334.3)
            CreateCheckpoint("Checkpoint_Adv3_HighCliff", root.transform, new Vector3(27.5f, 25.0f, 279.0f), 6.0f, 2);

            CreateBox("Z3_SlideStrip", root.transform, new Vector3(37.5f, 25.02f, 293.0f), new Vector3(4.5f, 0.08f, 18.0f), Quaternion.Euler(0f, 42f, 0f), mats.CyanGlow);
            SpawnCoinTrail(root.transform, "Z3_Coins_Slide", new Vector3(29.0f, 25.75f, 283.0f), new Vector3(49.5f, 25.75f, 307.0f), 6, mats);

            // Orb Gate tinggi 5.0m menutup penuh celah dinding batu Z3_OrbWall_West/East (X=42.8..56.2) -> wajib pecahkan orb!
            CreateOrbSocketPuzzle(root.transform, "Z3_OrbSocket_Final",
                orbStartPos: new Vector3(46.0f, 25.75f, 315.5f),
                socketPos: new Vector3(52.5f, 25.12f, 320.5f),
                gateStartPos: new Vector3(49.5f, 27.5f, 328.5f),
                gateOpenPos: new Vector3(49.5f, 21.5f, 328.5f),
                gateSize: new Vector3(13.4f, 5.0f, 1.2f),
                signPos: new Vector3(46.0f, 27.1f, 319.5f),
                signText: "BOLA KUNCI PHASE 3\n<size=72%>Masukkan bola ke soket emas untuk membuka gerbang!</size>",
                mats: mats);

            ResizeKillZone("KillZone_Z3_Low_Y10", new Vector3(-22f, 1.5f, 265f), new Vector3(70f, 3f, 55f));
            ResizeKillZone("KillZone_Z3High_P3_Y25", new Vector3(49f, 14.5f, 340f), new Vector3(62f, 3f, 110f));
        }

        // =====================================================================
        // ZONA 4: Wind Canyon (50, 25, 392.8) -> Checkpoint_3 (-50, 40, 469.0)
        // DIPERTAHANKAN: GiantRotatingLog_1..4 (Barel Berputar) + WindZone_Canyon + DualSlamWindGenerator
        // Dihapus: LogHammer_1..4 agar Barel Berputar simpel & bersih ala Biped 2!
        // =====================================================================
        private static void UpgradeZone4PreservingCore(MatSet mats)
        {
            GameObject z4 = GameObject.Find("Zone_Adventure_04_WindCanyon");
            if (z4 == null) return;

            // Hapus 4 palu LogHammer_1..4 + bingkai HammerGantry yang bertumpuk di atas Barel Berputar
            for (int i = 1; i <= 4; i++)
            {
                Transform hammer = z4.transform.Find($"LogHammer_{i}");
                if (hammer != null) Object.DestroyImmediate(hammer.gameObject);
            }

            var toRemoveGantries = new List<GameObject>();
            foreach (var tr in z4.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name.Contains("HammerGantry"))
                {
                    toRemoveGantries.Add(tr.gameObject);
                }
            }
            for (int i = 0; i < toRemoveGantries.Count; i++)
            {
                if (toRemoveGantries[i] != null) Object.DestroyImmediate(toRemoveGantries[i]);
            }

            // Pindahkan Checkpoint_Adv4_Start keluar dari Platform_3_Landing (maxZ=392.75) ke Z4_Isl_4A (Z=396.0)
            Transform cpStart = z4.transform.Find("Checkpoint_Adv4_Start");
            if (cpStart != null) cpStart.position = new Vector3(48.0f, 25.0f, 396.0f);

            Transform cpWind = z4.transform.Find("Checkpoint_Adv4_WindCanyon");
            if (cpWind != null) cpWind.position = new Vector3(-17.5f, 25.0f, 409.0f);

            // Ratakan WindZone_Canyon_1 & 2 tepat horizontal di Y=25.0 mengikuti Z4_Bridge_WindCanyon1/2!
            LevelWindZoneOnBridge(z4.transform.Find("WindZone_Canyon_1"),
                worldPos: new Vector3(-34.85f, 25.0f, 414.95f),
                worldEuler: new Vector3(0f, 270f, 0f),
                colliderSize: new Vector3(5.0f, 4.0f, 22.0f),
                floorSize: new Vector3(4.2f, 0.04f, 20.0f),
                signLocalPos: new Vector3(0f, 2.3f, -8.5f),
                mats: mats);

            LevelWindZoneOnBridge(z4.transform.Find("WindZone_Canyon_2"),
                worldPos: new Vector3(-50.0f, 25.0f, 431.48f),
                worldEuler: Vector3.zero,
                colliderSize: new Vector3(5.0f, 4.0f, 24.0f),
                floorSize: new Vector3(4.2f, 0.04f, 22.0f),
                signLocalPos: new Vector3(0f, 2.3f, -9.5f),
                mats: mats);

            // Hapus dekorasi upgrade lama jika rebuild dijalankan berulang (idempotent)
            Transform oldDeco = z4.transform.Find("Biped2_Zone4_Polish");
            if (oldDeco != null) Object.DestroyImmediate(oldDeco.gameObject);

            GameObject polish = new GameObject("Biped2_Zone4_Polish");
            polish.transform.SetParent(z4.transform, false);
            polish.transform.localPosition = Vector3.zero;

            // Tambahkan koin pemandu di atas setiap Barel Berputar!
            for (int i = 1; i <= 4; i++)
            {
                Transform log = z4.transform.Find($"GiantRotatingLog_{i}");
                if (log == null) continue;

                Vector3 lp = log.position;
                SpawnCoinTrail(polish.transform, $"Z4_BarrelCoins_{i}",
                    new Vector3(lp.x + 2.2f, lp.y + 2.4f, lp.z),
                    new Vector3(lp.x - 2.2f, lp.y + 2.4f, lp.z), 3, mats);
            }

            // Perbarui label Zona 4 agar instruksinya ringkas & ramah
            Transform banner = z4.transform.Find("Zona4Banner");
            if (banner != null)
            {
                var tmp = banner.GetComponentInChildren<TextMeshPro>();
                if (tmp != null) tmp.text = "<b>ZONA 4 — BAREL BERPUTAR & NGARAI ANGIN</b>\n<size=70%>Jaga keseimbangan di barel berputar lalu naiki angin kipas bersama!</size>";
            }

            // Tambahkan 3 Sky Boost Rings ala Biped 2 (19:20) di kolom Updraft kipas (-50, 32..39, 457..462)
            Transform fan = z4.transform.Find("UpdraftColumnTrigger");
            Vector3 fanBase = (fan != null) ? fan.position : new Vector3(-50f, 36.25f, 456.95f);
            for (int r = 0; r < 3; r++)
            {
                CreateSkyRing(polish.transform, $"Z4_SkyBoostRing_{r + 1}",
                    new Vector3(fanBase.x, 31.5f + r * 3.6f, fanBase.z + r * 1.4f),
                    Quaternion.Euler(55f, 0f, 0f),
                    (r % 2 == 0) ? mats.CyanGlow : mats.GoldGlow);
            }
        }

        private static void LevelWindZoneOnBridge(Transform wz, Vector3 worldPos, Vector3 worldEuler, Vector3 colliderSize, Vector3 floorSize, Vector3 signLocalPos, MatSet mats)
        {
            if (wz == null) return;
            wz.position = worldPos;
            wz.rotation = Quaternion.Euler(worldEuler);
            wz.localScale = Vector3.one;

            BoxCollider bc = wz.GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.center = new Vector3(0f, 1.5f, 0f);
                bc.size = colliderSize;
            }

            Transform floor = wz.Find("WindFloorIndicator");
            if (floor != null)
            {
                floor.localPosition = new Vector3(0f, 0.05f, 0f);
                floor.localRotation = Quaternion.identity;
                floor.localScale = floorSize;
            }

            Transform statusTxt = wz.Find("WindStatusText");
            if (statusTxt != null)
            {
                statusTxt.localPosition = signLocalPos;
                statusTxt.localRotation = Quaternion.identity;
                Transform oldBack = statusTxt.Find("WindStatusBacking");
                if (oldBack != null) Object.DestroyImmediate(oldBack.gameObject);
                GameObject back = CreateBox("WindStatusBacking", statusTxt, new Vector3(0f, 0f, 0.14f), new Vector3(5.4f, 1.45f, 0.16f), Quaternion.identity, mats.CaveDarkRock);
                Object.DestroyImmediate(back.GetComponent<Collider>());
                var tmp = statusTxt.GetComponent<TextMeshPro>();
                if (tmp != null)
                {
                    tmp.fontSize = 3.2f;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.rectTransform.sizeDelta = new Vector2(5.1f, 1.35f);
                }
            }
        }

        // =====================================================================
        // ZONA 5: Finale Ceria ala Biped 2 (-50, 40, 522.4) -> Stage_EndGoal (0, 45, 583.0)
        // Jembatan Tanjakan Mulus -> Sliding Gates 4.5m -> Bounce Pillow -> Twin Victory Plates
        // =====================================================================
        private static void RebuildZone5(MatSet mats)
        {
            GameObject z5 = GameObject.Find("Zone_Adventure_05_OrigamiClimax");
            if (z5 == null) return;
            z5.transform.position = Vector3.zero;
            ClearChildrenExcept(z5.transform, new HashSet<string> { "Tearaway_Zone_05_OrigamiClimax" });

            GameObject root = new GameObject("Biped2_Zone5_Finale");
            root.transform.SetParent(z5.transform, false);

            // Arrival West 5A (X[-57.0..-43.5], Z[523.15..534.0], Y=40) -> Z5_Bridge_AscentRamp -> Main Finale Deck 5C (Y=45)
            CreateCheckpoint("Checkpoint_Adv5_Start", root.transform, new Vector3(-50.0f, 40.0f, 526.0f), 6.0f, 4);
            CreateCheckpoint("Checkpoint_Adv5_ForkHub", root.transform, new Vector3(0f, 45.0f, 533.0f), 6.5f, 4);

            CreateSignBoard("Zona5Banner", root.transform, new Vector3(0f, 47.2f, 535.5f), Quaternion.identity,
                "<b>ZONA 5 — JALAN MENUJU GARIS FINISH!</b>\n<size=72%>Lewati gerbang geser, lompati bantal kuning, & injak Plat Kemenangan!</size>",
                mats.GoldGlow, mats, width: 8.4f);

            // Beat 1: 3 Sliding Monolith Gates tinggi 4.5m di dalam lorong batu Z5_CorridorWall_W/E (X[-6.2..+6.2])
            CreateSlidingBarrier(root.transform, "Z5_SlideGate_1", new Vector3(0f, 47.25f, 541.0f), new Vector3(6.6f, 4.5f, 1.3f), new Vector3(5.6f, 0f, 0f), 0.50f, 0.0f, mats.StoneGate, mats.CyanGlow);
            CreateSlidingBarrier(root.transform, "Z5_SlideGate_2", new Vector3(0f, 47.25f, 547.0f), new Vector3(6.6f, 4.5f, 1.3f), new Vector3(5.6f, 0f, 0f), 0.50f, 0.5f, mats.StoneGate, mats.GoldGlow);
            CreateSlidingBarrier(root.transform, "Z5_SlideGate_3", new Vector3(0f, 47.25f, 553.0f), new Vector3(6.6f, 4.5f, 1.3f), new Vector3(5.6f, 0f, 0f), 0.50f, 0.25f, mats.StoneGate, mats.CyanGlow);
            SpawnCoinTrail(root.transform, "Z5_Coins_Walk", new Vector3(0f, 45.75f, 538f), new Vector3(0f, 45.75f, 556f), 5, mats);

            // Beat 2: Yellow Bounce Pillow melintasi jurang terbuka 3.5m menuju Panggung Puncak 5D (Z=563.5..574.0, Y=47)
            CreateBounceCushion(root.transform, "Z5_VictoryBounce", new Vector3(0f, 45.1f, 558.0f), Quaternion.identity,
                bounceVel: 10.8f, forwardBoost: 5.5f, mats: mats, scale: new Vector3(4.6f, 0.9f, 4.6f));

            // Beat 3: Victory Plaza 5F (Y=45) + Twin Co-op Plates (● Poly + ■ Olly) membuka Gerbang Akhir (Z = 582.3)
            GameObject winPuzzleGo = new GameObject("Z5_TwinVictoryPlates");
            winPuzzleGo.transform.SetParent(root.transform, false);
            var winPoly = CreateFloorPlate("Z5_VictoryPlate_Poly", winPuzzleGo.transform, new Vector3(-3.2f, 45.05f, 579.8f), "●", mats.CyanGlow, mats);
            var winOlly = CreateFloorPlate("Z5_VictoryPlate_Olly", winPuzzleGo.transform, new Vector3( 3.2f, 45.05f, 579.8f), "■", mats.GoldGlow, mats);

            GameObject finalArchDoor = CreateBox("Z5_FinalArchDoor", winPuzzleGo.transform,
                new Vector3(0f, 47.25f, 582.3f), new Vector3(11.6f, 4.5f, 1.0f), Quaternion.identity, mats.GoldGlow);
            TextMeshPro winLbl = CreateSignBoard("Z5_VictorySign", winPuzzleGo.transform, new Vector3(0f, 50.6f, 582.0f), Quaternion.identity,
                "GERBANG AKHIR (2/2)\n<size=72%>Berdiri di atas ● & ■ bersama untuk merayakan kemenangan!</size>",
                mats.GoldGlow, mats, width: 8.2f);

            var winPuzzle = winPuzzleGo.AddComponent<SimpleSymbolPlatePuzzle>();
            winPuzzle.Configure(true, finalArchDoor.transform, new Vector3(0f, 42.0f, 582.3f), Vector3.zero, winLbl,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { winPoly, winOlly }, radius: 1.7f, enableColOnSolve: false);

            ResizeKillZone("KillZone_Z4P4_Z5_Y40", new Vector3(-25f, 30f, 545f), new Vector3(110f, 3f, 130f));
        }

        // =====================================================================
        // HELPERS PEMBANGUN RINTANGAN
        // =====================================================================

        private static SimpleSymbolPlatePuzzle.PlateSlot CreateFloorPlate(string name, Transform parent, Vector3 pos, string icon, Material glowMat, MatSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject baseRim = CreateBox("PlateRim", root.transform, Vector3.zero, new Vector3(2.4f, 0.14f, 2.4f), Quaternion.identity, mats.StoneGate);
            Object.DestroyImmediate(baseRim.GetComponent<Collider>());

            GameObject cap = CreateBox("PlateCap", root.transform, new Vector3(0f, 0.10f, 0f), new Vector3(1.9f, 0.14f, 1.9f), Quaternion.identity, glowMat);
            Object.DestroyImmediate(cap.GetComponent<Collider>());

            GameObject lblGo = new GameObject("Icon");
            lblGo.transform.SetParent(cap.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            lblGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TextMeshPro tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = icon;
            tmp.fontSize = 9.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(2f, 2f);

            return new SimpleSymbolPlatePuzzle.PlateSlot
            {
                plateRoot = root.transform,
                plateGlowRenderer = cap.GetComponent<Renderer>(),
                visualCap = cap.transform,
                symbolLabel = icon
            };
        }

        private static void CreateOrbSocketPuzzle(Transform parent, string name, Vector3 orbStartPos, Vector3 socketPos,
            Vector3 gateStartPos, Vector3 gateOpenPos, Vector3 gateSize, Vector3 signPos, string signText, MatSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            GameObject gateGo = CreateBox("OrbGate", root.transform, gateStartPos, gateSize, Quaternion.identity, mats.StoneGate);
            AnimatedBridgeOrLadder gateAnim = gateGo.AddComponent<AnimatedBridgeOrLadder>();
            gateAnim.Configure(gateGo.transform, gateOpenPos, Vector3.zero, delayCollider: false);

            GameObject socketGo = new GameObject("OrbSocket");
            socketGo.transform.SetParent(root.transform, false);
            socketGo.transform.position = socketPos;
            CreateCylinder("SocketOuter", socketGo.transform, Vector3.zero, new Vector3(2.6f, 0.15f, 2.6f), mats.StoneGate);
            GameObject ring = CreateCylinder("SocketGlow", socketGo.transform, new Vector3(0f, 0.08f, 0f), new Vector3(2.0f, 0.08f, 2.0f), mats.GoldGlow);
            Object.DestroyImmediate(ring.GetComponent<Collider>());

            GameObject orbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbGo.name = name + "_EnergyOrb";
            orbGo.tag = "Telekinesable";
            orbGo.transform.SetParent(root.transform, false);
            orbGo.transform.position = orbStartPos;
            orbGo.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);
            orbGo.GetComponent<Renderer>().sharedMaterial = mats.GoldGlow;

            Rigidbody rb = orbGo.AddComponent<Rigidbody>();
            rb.mass = 0.85f;
            rb.linearDamping = 1.4f;
            rb.angularDamping = 1.2f;

            TelekinesisAnchorItem anchor = orbGo.AddComponent<TelekinesisAnchorItem>();
            anchor.Configure(socketGo.transform, radius: 2.3f, returnHome: true, lockKinematic: true, proximitySnap: true);
            UnityEventTools.AddPersistentListener(anchor.OnSnappedEvent, new UnityAction(gateAnim.Activate));

            CreateSignBoard("OrbHintSign", root.transform, signPos, Quaternion.identity, signText, mats.GoldGlow, mats, width: 6.4f);
        }

        private static void BuildPatternTileBridge(Transform parent, string name, Vector3 startPos, Vector3 stepDir, int rows, float spacing, MatSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var tiles = new List<TimingPatternTilesObstacle.PatternTile>();

            for (int i = 0; i < rows; i++)
            {
                Vector3 rowCenter = startPos + stepDir * (i * spacing);
                // 2 lane berdampingan per baris; satu atau keduanya aktif bergantian jelas dengan bar kuning "="
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    bool isGroupA = ((i + (lane > 0 ? 1 : 0)) % 2 == 0);
                    Vector3 offsetSide = Vector3.Cross(Vector3.up, stepDir).normalized * (lane * 1.9f);
                    GameObject tile = CreateBox($"Tile_{i}_{(lane < 0 ? "L" : "R")}", root.transform,
                        rowCenter + offsetSide, new Vector3(3.1f, 0.5f, 3.2f), Quaternion.identity, mats.CaveDarkRock);
                    GameObject bar1 = CreateBox("YellowBar", tile.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.72f, 0.14f, 0.44f), Quaternion.identity, mats.GoldGlow);
                    Object.DestroyImmediate(bar1.GetComponent<Collider>());

                    tiles.Add(new TimingPatternTilesObstacle.PatternTile
                    {
                        tileRoot = tile.transform,
                        barIndicatorRenderer = bar1.GetComponent<Renderer>(),
                        solidCollider = tile.GetComponent<Collider>(),
                        isGroupA = isGroupA
                    });
                }
            }

            var comp = root.AddComponent<TimingPatternTilesObstacle>();
            comp.Configure(tiles, halfCycle: 2.6f);
        }

        private static void CreatePendulum(Transform parent, string name, Vector3 basePos, float speed, float phase, MatSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            // Putar 90 deg agar tiang ada di tepi Utara/Selatan jembatan dan bola mengayun TEGAK LURUS melintang seluruh lebar jembatan!
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            CreateBox("FramePost_L", root.transform, new Vector3(-2.9f, 3.2f, 0f), new Vector3(0.48f, 6.4f, 0.48f), Quaternion.identity, mats.DarkWood);
            CreateBox("FramePost_R", root.transform, new Vector3( 2.9f, 3.2f, 0f), new Vector3(0.48f, 6.4f, 0.48f), Quaternion.identity, mats.DarkWood);
            CreateBox("TopBeam", root.transform, new Vector3(0f, 6.4f, 0f), new Vector3(6.4f, 0.55f, 0.58f), Quaternion.identity, mats.DarkWood);

            GameObject pivot = new GameObject("PivotArm");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 6.2f, 0f);

            GameObject rod = CreateCylinder("PendulumRod", pivot.transform, new Vector3(0f, -2.2f, 0f), new Vector3(0.22f, 2.2f, 0.22f), mats.SteelTrim);
            Object.DestroyImmediate(rod.GetComponent<Collider>());

            GameObject bob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bob.name = "PendulumBob";
            bob.transform.SetParent(pivot.transform, false);
            bob.transform.localPosition = new Vector3(0f, -4.55f, 0f);
            bob.transform.localScale = new Vector3(2.0f, 2.0f, 2.0f);
            bob.GetComponent<Renderer>().sharedMaterial = mats.DangerRed;
            bob.GetComponent<SphereCollider>().isTrigger = true;

            var sw = root.AddComponent<SwingingPendulumObstacle>();
            sw.PivotArm = pivot.transform;
            sw.SwingSpeed = speed;
            sw.PhaseOffset = phase;
            sw.MaxAngle = 48f;

            var relay = bob.AddComponent<PendulumBobRelay>();
            var soRelay = new SerializedObject(relay);
            soRelay.FindProperty("owner").objectReferenceValue = sw;
            soRelay.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWeightSeesaw(Transform parent, Vector3 pos, MatSet mats)
        {
            GameObject root = new GameObject("Obstacle_WeightSeesaw");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Tumpuan poros jungkat-jungkit
            CreateBox("Fulcrum_L", root.transform, new Vector3(-2.6f, 0.7f, 0f), new Vector3(0.55f, 1.4f, 0.9f), Quaternion.identity, mats.StoneGate);
            CreateBox("Fulcrum_R", root.transform, new Vector3(2.6f, 0.7f, 0f), new Vector3(0.55f, 1.4f, 0.9f), Quaternion.identity, mats.StoneGate);
            CreateCylinder("FulcrumAxle", root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.45f, 2.8f, 0.45f), mats.SteelTrim).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            GameObject plank = new GameObject("SeesawPlank");
            plank.transform.SetParent(root.transform, false);
            plank.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            CreateBox("PlankDeck", plank.transform, Vector3.zero, new Vector3(4.5f, 0.36f, 9.6f), Quaternion.identity, mats.TimberWood);

            // Launch pad (ujung depan Z+ di dekat tebing atas) & Slam pad (ujung belakang Z-)
            Transform launchPt = new GameObject("LaunchZone").transform;
            launchPt.SetParent(plank.transform, false);
            launchPt.localPosition = new Vector3(0f, 0.25f, 3.6f);
            CreateCylinder("LaunchRing", launchPt, Vector3.zero, new Vector3(2.6f, 0.08f, 2.6f), mats.GoldGlow);

            Transform slamPt = new GameObject("SlamZone").transform;
            slamPt.SetParent(plank.transform, false);
            slamPt.localPosition = new Vector3(0f, 0.25f, -3.6f);
            CreateCylinder("SlamRing", slamPt, Vector3.zero, new Vector3(2.6f, 0.08f, 2.6f), mats.CyanGlow);

            Transform landingTarget = new GameObject("SeesawLanding").transform;
            landingTarget.SetParent(parent, false);
            landingTarget.position = pos + new Vector3(0f, 6.4f, 15.0f);

            TextMeshPro signLbl = CreateSignBoard("SeesawGuide", root.transform, new Vector3(-5.0f, 2.2f, -2.5f), Quaternion.Euler(0f, 65f, 0f),
                "<b>JUNGKAT-JUNGKIT CO-OP</b>\n<size=72%>1) Olly di Lingkaran Emas\n2) Poly Grow (1.5x) + SLAM Lingkaran Biru!</size>",
                mats.GoldGlow, mats, width: 6.4f);

            var seesaw = root.AddComponent<WeightSeesawObstacle>();
            seesaw.Configure(plank.transform, launchPt, slamPt, landingTarget, signLbl);
        }

        private static void CreateBounceCushion(Transform parent, string name, Vector3 pos, Quaternion rot,
            float bounceVel, float forwardBoost, MatSet mats, Vector3 scale)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            GameObject cap = CreateBox("BounceCap", root.transform, Vector3.zero, scale, Quaternion.identity, mats.GoldGlow);
            GameObject ring = CreateCylinder("WhiteTargetRing", cap.transform, new Vector3(0f, 0.54f, 0f), new Vector3(0.55f, 0.06f, 0.55f), mats.WhiteClean);
            Object.DestroyImmediate(ring.GetComponent<Collider>());

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.55f, 0f);
            trigger.size = new Vector3(scale.x * 0.92f, 1.0f, scale.z * 0.92f);

            root.AddComponent<AudioSource>();
            var pad = root.AddComponent<BouncyPadObstacle>();
            pad.SetVisual(cap.transform);
            pad.NormalBounceVelocity = bounceVel;
            pad.SlamSuperBounceVelocity = bounceVel + 3.5f;
            pad.ForwardBoost = forwardBoost;
        }

        private static void CreateSlidingBarrier(Transform parent, string name, Vector3 pos, Vector3 size, Vector3 slideOffset, float speed, float phase, Material mainMat, Material trimMat)
        {
            GameObject go = CreateBox(name, parent, pos, size, Quaternion.identity, mainMat);
            GameObject trim = CreateBox("Trim", go.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.95f, 0.08f, 0.95f), Quaternion.identity, trimMat);
            Object.DestroyImmediate(trim.GetComponent<Collider>());

            var sb = go.AddComponent<SlidingLaneBarrier>();
            sb.Configure(slideOffset, speed, phase);
        }

        private static void CreateSkyRing(Transform parent, string name, Vector3 pos, Quaternion rot, Material glowMat)
        {
            GameObject ringRoot = new GameObject(name);
            ringRoot.transform.SetParent(parent, false);
            ringRoot.transform.position = pos;
            ringRoot.transform.rotation = rot;

            for (int s = 0; s < 12; s++)
            {
                float a = (s / 12f) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f, 0f);
                GameObject seg = CreateBox($"Seg_{s}", ringRoot.transform, p, new Vector3(0.55f, 1.75f, 0.55f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), glowMat);
                Object.DestroyImmediate(seg.GetComponent<Collider>());
            }
        }

        private static void SpawnCoinTrail(Transform parent, string name, Vector3 fromPos, Vector3 toPos, int count, MatSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float t = (count == 1) ? 0.5f : i / (float)(count - 1);
                Vector3 p = Vector3.Lerp(fromPos, toPos, t);
                GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.name = $"Coin_{i}";
                coin.transform.SetParent(root.transform, false);
                coin.transform.position = p;
                coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                coin.transform.localScale = new Vector3(0.65f, 0.10f, 0.65f);
                coin.GetComponent<Renderer>().sharedMaterial = mats.GoldGlow;
                CapsuleCollider cc = coin.GetComponent<CapsuleCollider>();
                if (cc != null) Object.DestroyImmediate(cc);
                SphereCollider sc = coin.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.8f;
                coin.AddComponent<SimpleCollectibleBreadcrumb>();
            }
        }

        private static TextMeshPro CreateSignBoard(string name, Transform parent, Vector3 pos, Quaternion rot, string text, Material accent, MatSet mats, float width = 6.2f)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            GameObject board = CreateBox("Board", root.transform, Vector3.zero, new Vector3(width, 2.2f, 0.22f), Quaternion.identity, mats.CaveDarkRock);
            GameObject trim = CreateBox("Trim", root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(width + 0.1f, 0.15f, 0.26f), Quaternion.identity, accent);
            Object.DestroyImmediate(board.GetComponent<Collider>());
            Object.DestroyImmediate(trim.GetComponent<Collider>());

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(root.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0f, -0.14f);
            TextMeshPro tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(width - 0.4f, 2.0f);
            return tmp;
        }

        private static void CreateRampBetween(string name, Transform parent, Vector3 start, Vector3 end, float width, Material mat)
        {
            Vector3 mid = (start + end) * 0.5f + Vector3.down * 0.45f;
            Vector3 diff = end - start;
            float len = diff.magnitude + 0.9f;
            Quaternion rot = Quaternion.LookRotation(diff.normalized, Vector3.up);
            CreateBox(name, parent, mid, new Vector3(width, 0.9f, len), rot, mat);
        }

        private static void CreateCheckpoint(string name, Transform parent, Vector3 pos, float width, int cpIndex)
        {
            GameObject cp = new GameObject(name);
            cp.transform.SetParent(parent, false);
            cp.transform.position = pos;

            GameObject s1 = new GameObject("SpawnP1");
            s1.transform.SetParent(cp.transform, false);
            s1.transform.localPosition = new Vector3(-1.8f, 0.35f, 0f);

            GameObject s2 = new GameObject("SpawnP2");
            s2.transform.SetParent(cp.transform, false);
            s2.transform.localPosition = new Vector3(1.8f, 0.35f, 0f);

            BoxCollider bc = cp.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(width, 4f, 5f);

            SimpleCheckpoint scp = cp.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(scp);
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = s1.transform;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = s2.transform;
            so.FindProperty("checkpointIndex").intValue = cpIndex;
            so.FindProperty("isInitialCheckpoint").boolValue = false;
            so.FindProperty("isAdventureSubCheckpoint").boolValue = true;
            so.FindProperty("requireBothPlayers").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ResizeKillZone(string kzName, Vector3 pos, Vector3 worldSize)
        {
            GameObject kz = GameObject.Find(kzName);
            if (kz == null) return;
            kz.transform.position = pos;
            BoxCollider bc = kz.GetComponent<BoxCollider>();
            if (bc != null)
            {
                kz.transform.localScale = Vector3.one;
                bc.center = Vector3.zero;
                bc.size = worldSize;
            }
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 size, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            CapsuleCollider cc = go.GetComponent<CapsuleCollider>();
            if (cc != null) Object.DestroyImmediate(cc);
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.convex = true;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void ClearAllChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void ClearChildrenExcept(Transform parent, HashSet<string> keepNames)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (!keepNames.Contains(c.name))
                {
                    Object.DestroyImmediate(c.gameObject);
                }
            }
        }

        private class MatSet
        {
            public Material GrassTop, DirtTrail, DarkWood, TimberWood, StoneGate, CyanGlow, GoldGlow, DangerRed, CaveDarkRock, WhiteClean, SteelTrim;
        }

        private static void EnsureMaterialsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Chapter1")) AssetDatabase.CreateFolder("Assets/Materials", "Chapter1");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials/Chapter1", "Expansion");
        }

        private static MatSet LoadMats()
        {
            return new MatSet
            {
                GrassTop = LoadOrCreateMat("Mat_Origami_GrassTop", new Color(0.24f, 0.62f, 0.28f), false),
                DirtTrail = LoadOrCreateMat("Mat_Origami_DirtTrail", new Color(0.55f, 0.42f, 0.28f), false),
                DarkWood = LoadOrCreateMat("Mat_Origami_DarkWood", new Color(0.24f, 0.16f, 0.11f), false),
                TimberWood = LoadOrCreateMat("Mat_Origami_TimberWood", new Color(0.46f, 0.30f, 0.18f), false),
                StoneGate = LoadOrCreateMat("Mat_Origami_StoneGate", new Color(0.44f, 0.46f, 0.48f), false),
                CyanGlow = LoadOrCreateMat("Mat_Origami_CyanGlow", new Color(0.12f, 0.85f, 0.95f), true),
                GoldGlow = LoadOrCreateMat("Mat_Origami_GoldGlow", new Color(1.0f, 0.78f, 0.18f), true),
                DangerRed = LoadOrCreateMat("Mat_Origami_DangerRed", new Color(0.95f, 0.22f, 0.18f), true),
                CaveDarkRock = LoadOrCreateMat("Mat_Cave_DarkRock", new Color(0.22f, 0.23f, 0.26f), false),
                WhiteClean = LoadOrCreateMat("Mat_Biped2_WhiteRing", new Color(0.96f, 0.97f, 0.98f), true),
                SteelTrim = LoadOrCreateMat("Mat_Origami_SteelTrim", new Color(0.38f, 0.42f, 0.46f), false)
            };
        }

        private static Material LoadOrCreateMat(string name, Color col, bool emissive)
        {
            string path = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;

            Shader sh = null;
            if (!emissive) sh = Shader.Find("PolyAndOlly/Cardboard_Triplanar");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");

            m = new Material(sh);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 1.3f);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
