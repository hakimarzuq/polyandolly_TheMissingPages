using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using PolyAndOlly.UI;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter3.NetBuild;
using Chapter4.AreaPerimeter;

namespace Chapter4.Editor
{
    public static class Chapter4RevisiBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string TexDir = "Assets/Assets/Textures/Chapter4";
        private const string MatDir = "Assets/Assets/Materials/Chapter4Revisi";
        private const string MeshDir = "Assets/Assets/Meshes/Chapter4Revisi";

        private struct MaterialPalette
        {
            public Material meadowGrass;
            public Material meadowRim;
            public Material waterLake;
            public Material warmWood;
            public Material darkWood;
            public Material stonePlinth;
            public Material notebookPaper;
            public Material tileLine;
            public Material pencilPoly;
            public Material pencilOlly;
            public Material chalkSlate;
            public Material chalkCheck;
            public Material chalkWrong;
            public Material soilDry;
            public Material soilWet;
            public Material whiteCornerTile;
            public Material cellBorder;
            public Material cellBorderZoneB;
            public Material cellBorderActive;
            public Material cellBorderDimmed;
            public Material cellError;
            public Material fenceWood;
            public Material goldPost;
            public Material cropSprout;
            public Material cropLeaf;
            public Material cropCarrot;
            public Material cropSunflower;
            public Material cropBerry;
            public Material guideOrange;
            public Material guideCyan;
            public Material guideYellow;
            public Material barrierRed;
            public Material portalGlow;
            public Material tunnelStoneA;
            public Material tunnelStoneB;
            public Material tunnelVaultDark;
            public Material tunnelFloorStone;
            public Material tunnelVoid;
            public Material tunnelVortex;
            public Material lanternWarmGlow;
        }

        [MenuItem("Tools/Chapter4/Build All Chapter 4 Revisi")]
        public static void BuildAll()
        {
            EnsureDirectory(TexDir);
            EnsureDirectory(MatDir);
            EnsureDirectory(MeshDir);

            Texture2D pencilTex = EnsurePencilCircleTexture();
            Texture2D paperTex = EnsureNotebookGridTexture();
            MaterialPalette mats = BuildMaterials(pencilTex, paperTex);

            BuildScene(mats);
        }

        private static Texture2D EnsurePencilCircleTexture()
        {
            string texPath = $"{TexDir}/Tex_PencilCircle.png";
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                bool changed = false;
                if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
                if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static Texture2D EnsureNotebookGridTexture()
        {
            string texPath = $"{TexDir}/Tex_NotebookGrid.png";
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color paperCream = new Color(0.985f, 0.968f, 0.925f, 1f);
            Color lineBlue = new Color(0.72f, 0.85f, 0.94f, 1f);
            Color boldLineBlue = new Color(0.56f, 0.74f, 0.88f, 1f);

            int step = 32;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isMajor = (x % size <= 1) || (y % size <= 1);
                    bool isMinor = (x % step == 0) || (y % step == 0);
                    Color c = isMajor ? boldLineBlue : (isMinor ? lineBlue : paperCream);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static MaterialPalette BuildMaterials(Texture2D pencilTex, Texture2D paperTex)
        {
            const string vortexTexPath = "Assets/Assets/Textures/Chapter3/Tex_CastlePortalVortex.png";
            TextureImporter vti = AssetImporter.GetAtPath(vortexTexPath) as TextureImporter;
            if (vti != null)
            {
                bool changed = false;
                if (!vti.alphaIsTransparency) { vti.alphaIsTransparency = true; changed = true; }
                if (vti.wrapMode != TextureWrapMode.Clamp) { vti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) vti.SaveAndReimport();
            }
            Texture2D vortexTex = AssetDatabase.LoadAssetAtPath<Texture2D>(vortexTexPath);
            Material portalGlowMat = EnsureUnlitSolidMat("Mat_Ch4_PortalGlow", new Color(0.32f, 0.86f, 1.0f));

            MaterialPalette p = new MaterialPalette
            {
                meadowGrass = EnsureLitMat("Mat_Ch4_MeadowGrass", new Color(0.28f, 0.70f, 0.30f)),
                meadowRim = EnsureLitMat("Mat_Ch4_MeadowRim", new Color(0.45f, 0.31f, 0.19f)),
                waterLake = EnsureLitMat("Mat_Ch4_WaterLake", new Color(0.16f, 0.64f, 0.88f)),
                warmWood = EnsureLitMat("Mat_Ch4_WarmWood", new Color(0.64f, 0.42f, 0.22f)),
                darkWood = EnsureLitMat("Mat_Ch4_DarkWood", new Color(0.35f, 0.21f, 0.12f)),
                stonePlinth = EnsureLitMat("Mat_Ch4_StonePlinth", new Color(0.68f, 0.69f, 0.72f)),
                notebookPaper = EnsureLitTexturedMat("Mat_Ch4_NotebookPaper", paperTex, Color.white, new Vector2(5f, 4f)),
                tileLine = EnsureLitMat("Mat_Ch4_TileLine", new Color(0.35f, 0.50f, 0.66f)),
                pencilPoly = EnsureTransparentMat("Mat_Ch4_PencilCircle_Poly", pencilTex, new Color(0.98f, 0.20f, 0.56f, 1f), true),
                pencilOlly = EnsureTransparentMat("Mat_Ch4_PencilCircle_Olly", pencilTex, new Color(0.08f, 0.78f, 1.0f, 1f), true),
                chalkSlate = EnsureLitMat("Mat_Ch4_ChalkSlate", new Color(0.09f, 0.19f, 0.13f)),
                chalkCheck = EnsureUnlitSolidMat("Mat_Ch4_ChalkCheck", new Color(0.22f, 0.96f, 0.36f)),
                chalkWrong = EnsureUnlitSolidMat("Mat_Ch4_ChalkWrong", new Color(0.98f, 0.28f, 0.24f)),
                soilDry = EnsureLitMat("Mat_Ch4_SoilDry", new Color(0.62f, 0.44f, 0.26f)),
                soilWet = EnsureLitMat("Mat_Ch4_SoilWet", new Color(0.27f, 0.16f, 0.08f)),
                whiteCornerTile = EnsureLitMat("Mat_Ch4_WhiteCornerTile", new Color(0.92f, 0.93f, 0.94f)),
                cellBorder = EnsureLitMat("Mat_Ch4_CellBorder", new Color(0.88f, 0.76f, 0.54f)),
                cellBorderZoneB = EnsureLitMat("Mat_Ch4_CellBorder_ZoneB", new Color(0.56f, 0.80f, 0.95f)),
                cellBorderActive = EnsureUnlitSolidMat("Mat_Ch4_CellBorder_Active", new Color(1.0f, 0.86f, 0.24f)),
                cellBorderDimmed = EnsureLitMat("Mat_Ch4_CellBorder_Dimmed", new Color(0.45f, 0.48f, 0.52f)),
                cellError = EnsureUnlitSolidMat("Mat_Ch4_CellError", new Color(0.98f, 0.26f, 0.22f)),
                fenceWood = EnsureLitMat("Mat_Ch4_FenceWood", new Color(0.86f, 0.64f, 0.36f)),
                goldPost = EnsureLitMat("Mat_Ch4_GoldPost", new Color(0.96f, 0.78f, 0.24f)),
                cropSprout = EnsureLitMat("Mat_Ch4_CropSprout", new Color(0.54f, 0.64f, 0.26f)),
                cropLeaf = EnsureLitMat("Mat_Ch4_CropLeaf", new Color(0.16f, 0.74f, 0.24f)),
                cropCarrot = EnsureLitMat("Mat_Ch4_CropCarrot", new Color(0.98f, 0.48f, 0.08f)),
                cropSunflower = EnsureLitMat("Mat_Ch4_CropSunflower", new Color(0.99f, 0.84f, 0.10f)),
                cropBerry = EnsureLitMat("Mat_Ch4_CropBerry", new Color(0.94f, 0.20f, 0.28f)),
                guideOrange = EnsureUnlitSolidMat("Mat_Ch4_GuideOrange", new Color(1.0f, 0.58f, 0.10f)),
                guideCyan = EnsureUnlitSolidMat("Mat_Ch4_GuideCyan", new Color(0.16f, 0.88f, 1.0f)),
                guideYellow = EnsureUnlitSolidMat("Mat_Ch4_GuideYellow", new Color(1.0f, 0.90f, 0.16f)),
                barrierRed = EnsureTransparentMat("Mat_Ch4_BarrierRed", null, new Color(0.95f, 0.25f, 0.22f, 0.38f), false),
                portalGlow = portalGlowMat,
                tunnelStoneA = EnsureLitMat("Mat_Ch4_TunnelStoneA", new Color(0.58f, 0.52f, 0.44f)),
                tunnelStoneB = EnsureLitMat("Mat_Ch4_TunnelStoneB", new Color(0.46f, 0.41f, 0.35f)),
                tunnelVaultDark = EnsureLitMat("Mat_Ch4_TunnelVaultDark", new Color(0.24f, 0.22f, 0.27f)),
                tunnelFloorStone = EnsureLitMat("Mat_Ch4_TunnelFloorStone", new Color(0.49f, 0.47f, 0.45f)),
                tunnelVoid = EnsureLitMat("Mat_Ch4_TunnelVoid", new Color(0.03f, 0.015f, 0.09f)),
                tunnelVortex = vortexTex != null
                    ? EnsureTransparentMat("Mat_Ch4_TunnelVortex", vortexTex, Color.white, true)
                    : portalGlowMat,
                lanternWarmGlow = EnsureUnlitSolidMat("Mat_Ch4_LanternWarm", new Color(1.0f, 0.86f, 0.38f))
            };
            AssetDatabase.SaveAssets();
            return p;
        }

        private static void BuildScene(MaterialPalette mats)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetupAtmosphere();
            CleanupPreviousBuild();
            ConfigureCoreTemplateObjects(mats);

            GameObject worldRoot = new GameObject("Chapter4_World_Root");
            GameObject managersRoot = new GameObject("Chapter4_Managers");

            // Setup Danau Air Bawah & 3 Pulau Kebun Luas (Pulau 3 diperpanjang utk 10x10 & Terowongan ujung)
            CreateWaterLake(worldRoot.transform, mats.waterLake);
            CreateIslandPlatform(worldRoot.transform, "Island_Phase1", new Vector3(0f, -0.5f, 12f), new Vector3(54f, 1f, 46f), mats);
            CreateIslandPlatform(worldRoot.transform, "Island_Phase2", new Vector3(0f, -0.5f, 70f), new Vector3(54f, 1f, 46f), mats);
            CreateIslandPlatform(worldRoot.transform, "Island_Phase3", new Vector3(0f, -0.5f, 133.0f), new Vector3(56f, 1f, 56f), mats);

            // Setup Jembatan Terbuka Permanen sejak awal (tanpa barrier & tanpa mekanik muncul jembatan)
            CreatePermanentOpenBridge(worldRoot.transform, "Bridge_1to2", new Vector3(0f, -0.05f, 41f), 12f, mats);
            CreatePermanentOpenBridge(worldRoot.transform, "Bridge_2to3", new Vector3(0f, -0.05f, 99f), 12f, mats);

            // Setup Checkpoints (Phase 1, 2, 3)
            SimpleCheckpoint cp1 = SetupCheckpoint("Checkpoint_0_Start", new Vector3(0f, 0f, -4.5f), new Vector3(-1.6f, 0.2f, -4.5f), new Vector3(1.6f, 0.2f, -4.5f), 0, true);
            SimpleCheckpoint cp2 = SetupCheckpoint("Checkpoint_1_Phase2", new Vector3(0f, 0f, 52.0f), new Vector3(-1.6f, 0.2f, 52.0f), new Vector3(1.6f, 0.2f, 52.0f), 1, false);
            SimpleCheckpoint cp3 = SetupCheckpoint("Checkpoint_2_Phase3", new Vector3(0f, 0f, 110.0f), new Vector3(-1.6f, 0.2f, 110.0f), new Vector3(1.6f, 0.2f, 110.0f), 2, false);

            // Setup NPC Petani per Fase
            GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/Npc/TutorialNpc.prefab");
            TutorialNpc npc1 = SetupFarmerNpc("NPC_Petani_1", new Vector3(0f, 0f, 2.0f), npcPrefab, mats,
                "Pak Tani Budi - Fase 1",
                new[]
                {
                    "Halo Poly dan Olly! Selamat datang di Kebun Persegi Panjang 5x8!\n\nDi fase ini kita akan belajar KELILING dan LUAS lewat kerja sama tim.",
                    "BAGI TUGAS BERDUA:\nKebun di depan sangat luas (8 petak mendatar x 5 petak ke depan) agar kalian berbagi tugas menghitung!\nSatu pemain berjalan menghitung sisi PANJANG (p), dan temanmu menghitung sisi LEBAR (l).",
                    "LANGKAH 1 - KELILING (PENJUMLAHAN):\nDiskusikan ukuran p & l lalu berdiri di Lembaran Kertas 1-20!\nJumlahkan 2 sisi panjang (p + p) pada satu angka, dan 2 sisi lebar (l + l) pada angka lainnya.\nRumus: K = (p + p) + (l + l).",
                    "LANGKAH 2 - LUAS (OTOMATIS DARI p & l):\nSetelah pagar keliling terpasang, kalian tinggal mengisi nilai Panjang (p) & Lebar (l) di kertas — papan tulis akan otomatis menghitung Luas = p x l dan menyirami seluruh tanaman!"
                });

            TutorialNpc npc2 = SetupFarmerNpc("NPC_Petani_2", new Vector3(0f, 0f, 57.5f), npcPrefab, mats,
                "Pak Tani Sari - Fase 2",
                new[]
                {
                    "Hebat! Kalian kini tiba di Kebun TRAPESIUM SAMA KAKI!\n\nTrapesium memiliki sepasang sisi sejajar tidak sama panjang (Atas a & Bawah b) serta dua sisi miring sama panjang (m1 & m2).",
                    "LANGKAH 1 - KELILING TRAPESIUM (PENJUMLAHAN):\nBagi tugas! Satu pemain jumlahkan Sisi Atas + Sisi Bawah (a + b).\nTemanmu hitung kedua Sisi Miring dari 5 ruas patok tepi (m ≈ 5 m per sisi) lalu jumlahkan (m1 + m2)!\nBerdirilah di Kertas 1-20 untuk K = (a + b) + (m1 + m2).",
                    "LANGKAH 2 - LUAS TRAPESIUM (2 TAHAP CO-OP):\nSetelah pagar terpasang:\n• Tahap 1: Isi Sisi Atas (a) & Sisi Bawah (b) di Kertas agar papan tulis hitung (a + b).\n• Tahap 2: Satu pemain jawab pembagian : 2 di dalam kurung, temanmu masukkan tinggi (t), lalu mesin hitung Luasnya!"
                });

            TutorialNpc npc3 = SetupFarmerNpc("NPC_Petani_3", new Vector3(-3.2f, 0f, 114.2f), npcPrefab, mats,
                "Pak Tani Jaya - Fase 3",
                new[]
                {
                    "Luar biasa! Tantangan puncak: Kebun PERSEGI 10 m yang terbagi menjadi 2 TRAPESIUM IDENTIK (dengan 2 segitiga putih kosong di sudut)!\n\nLihat tanda garis strip (|) di sisi persegi: semua 8 segmen setengah sisi sama panjang (10 : 2 = 5 m)!",
                    "LANGKAH 1 - KELILING DAERAH ARSIR (PENJUMLAHAN):\nHitung seluruh tepi LUAR kebun berwarna cokelat saja (garis tengah TIDAK dipagar!):\n• Pemain 1: Jumlahkan 4 sisi lurus luar (5 + 5 + 5 + 5).\n• Pemain 2: Hitung 2 sisi miring dari 7 ruas patok kuning (m ≈ 7 m per sisi) lalu jumlahkan (m1 + m2)!",
                    "LANGKAH 2 - LUAS 2 TRAPESIUM (2 TAHAP CO-OP):\nRumus 2 Trapesium Identik: L = 2 x ((a + b) : 2) x t = (a + b) x t.\n• Tahap 1: Isi Sisi Pendek (a = 5) & Garis Tengah (b = 10) di Kertas agar disimpan!\n• Tahap 2: Satu pemain jawab penjumlahan di dalam kurung (a + b), temanmu masukkan Tinggi (t), lalu mesin hitung Luasnya!"
                });

            // Bangun Puzzle Lengkap Fase 1, Fase 2, Fase 3
            var phaseInstances = new List<Chapter4PhaseInstance>();

            // --- FASE 1: Persegi Panjang 5x8 (8 mendatar x 5 ke depan = 40 petak; K = 16+10 = 26 m; L = 8x5 = 40 m^2) ---
            phaseInstances.Add(BuildPhaseStage(
                managersRoot.transform, worldRoot.transform, mats,
                phaseIndex: 0,
                phaseTitle: "FASE 1 : PERSEGI PANJANG",
                npcDisplayName: "Pak Tani Budi",
                npc: npc1,
                shapeType: PhaseShapeType.Rectangle,
                baseZ: 12.0f,
                gardenPos: new Vector3(-4.0f, 0.04f, 10.5f),
                periA: 16, periB: 10, expPerim: 26,
                areaA: 8, areaB: 5, expArea: 40,
                hasSubArea: false, subAreaA: 0, subAreaB: 0,
                areaFormulaPrompt: "Luas = p x l",
                areaPraise: "Pas 40 m²! Semua wortel tumbuh subur!",
                cells: BuildRectangleCells(8, 5),
                stakes: new[]
                {
                    new StakeSpec { coordPos = new Vector2(4.0f, -0.52f), hiddenText = "Sisi Panjang (p) <->\nHitung jumlah petak!", revealedText = "Panjang (p) = 8 m\n(p + p = 16 m)", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(8.52f, 2.5f), hiddenText = "Sisi Lebar (l) ^\nHitung jumlah petak!", revealedText = "Lebar (l) = 5 m\n(l + l = 10 m)", startsRevealed = false, yaw = 0f }
                }
            ));

            // --- FASE 2: Trapesium Sama Kaki (a=4, b=8, t=5, m≈5 & 5; K = 12+10 = 22 m; L = ((4+8)/2)x5 = 30 m^2) ---
            phaseInstances.Add(BuildPhaseStage(
                managersRoot.transform, worldRoot.transform, mats,
                phaseIndex: 1,
                phaseTitle: "FASE 2 : TRAPESIUM",
                npcDisplayName: "Pak Tani Sari",
                npc: npc2,
                shapeType: PhaseShapeType.Trapezoid,
                baseZ: 68.0f,
                gardenPos: new Vector3(-4.0f, 0.04f, 65.5f),
                periA: 12, periB: 10, expPerim: 22,
                areaA: 4, areaB: 8, expArea: 30,
                hasSubArea: false, subAreaA: 0, subAreaB: 0,
                areaFormulaPrompt: "Luas = ((a + b) : 2) x t",
                areaPraise: "Pas 30 m²! Bunga matahari trapesium mekar cerah!",
                cells: null,
                stakes: new[]
                {
                    new StakeSpec { coordPos = new Vector2(4.6f, -0.58f), hiddenText = "Sisi Bawah (b) <->\nHitung petak alas!", revealedText = "Bawah (b) = 8 m\nAtas + Bawah = 4 + 8 = 12 m", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(4.0f, 5.58f), hiddenText = "Sisi Atas (a) <->\nHitung petak atas!", revealedText = "Atas (a) = 4 m\nSimpan a & b di Tahap 1!", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(0.05f, 2.75f), hiddenText = "Sisi Miring Kiri (m1) /\nHitung ruas patok tepi!", revealedText = "Miring Kiri (m1) ≈ 5 m\n(5 ruas patok, dibulatkan dr 5,4 m)", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(7.95f, 2.75f), hiddenText = "Sisi Miring Kanan (m2) \\\nHitung ruas patok tepi!", revealedText = "Miring ≈ 5 + 5 = 10 m\nUntuk Luas pakai Tinggi (t)!", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(1.75f, -0.58f), hiddenText = "Garis Tinggi (t) |\nHitung petak tegak 90°!", revealedText = "Tinggi (t) = 5 m\nPasangkan dgn (12 : 2)!", startsRevealed = false, yaw = 0f }
                },
                trapHeight: 5
            ));

            // --- FASE 3: Persegi 10 m Terbagi 2 Trapesium Identik (a=5, b=10, t=5, m≈7; K = 20+14 = 34 m; L = (5+10)x5 = 75 m^2) ---
            GameObject tunnelPortalCore = SetupTunnelToChapter5(
                worldRoot.transform,
                new Vector3(0f, 0f, 151.0f),
                mats,
                out GameObject tunnelLockBarrier,
                out TextMeshPro tunnelStatusLabel);

            phaseInstances.Add(BuildPhaseStage(
                managersRoot.transform, worldRoot.transform, mats,
                phaseIndex: 2,
                phaseTitle: "FASE 3 : 2 TRAPESIUM",
                npcDisplayName: "Pak Tani Jaya",
                npc: npc3,
                shapeType: PhaseShapeType.DualTrapezoid,
                baseZ: 126.0f,
                gardenPos: new Vector3(-2.0f, 0.04f, 118.0f),
                periA: 20, periB: 14, expPerim: 34,
                areaA: 5, areaB: 10, expArea: 75,
                hasSubArea: false, subAreaA: 0, subAreaB: 0,
                areaFormulaPrompt: "Luas = 2 x ((a + b) : 2) x t",
                areaPraise: "Panen Raya 75 m²! Semua Fase Kebun Chapter 4 Tuntas!",
                cells: null,
                stakes: new[]
                {
                    new StakeSpec { coordPos = new Vector2(5.0f, -0.72f), hiddenText = "Sisi Persegi = 10 m\nTiap tanda | = 5 m", revealedText = "4 Sisi Lurus = 20 m\n4 x 5 m = 20 m", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(-1.55f, 4.3f), hiddenText = "Garis Tengah (b)\nPemisah 2 trapesium!", revealedText = "Garis Tengah b = 10m\nSisi Pendek a = 5 m", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(8.6f, 8.2f), hiddenText = "Sisi Miring (m1 & m2)\nHitung 7 patok kuning!", revealedText = "2 Miring: 7 + 7 = 14 m\nTotal = 20+14 = 34 m", startsRevealed = false, yaw = 0f },
                    new StakeSpec { coordPos = new Vector2(2.4f, 10.65f), hiddenText = "Garis Tinggi (t) |\nHitung petak tegak!", revealedText = "Tinggi (t) = 5 m\nPasangkan dgn (5+10)!", startsRevealed = false, yaw = 0f }
                },
                trapHeight: 5
            ));

            // Daftarkan Master Phase Controller
            var controller = GetOrAddComponent<Chapter4PhaseController>(managersRoot);
            controller.ConfigureController(phaseInstances, cp1, cp2, cp3, tunnelPortalCore, tunnelLockBarrier, tunnelStatusLabel);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[Chapter4RevisiBuilder]</color> BERHASIL membangun Chapter 4 Revisi (Fase 2 Trapesium, Tanpa UI Kiri Atas Selesai Luas, Fase 3 Jelas, Tanpa Muncul Jembatan, Terowongan Chapter 5)!");
        }

        private struct StakeSpec
        {
            public Vector2 coordPos;
            public string hiddenText;
            public string revealedText;
            public bool startsRevealed;
            public float yaw;
        }

        private static Chapter4PhaseInstance BuildPhaseStage(
            Transform managersParent,
            Transform worldParent,
            MaterialPalette mats,
            int phaseIndex,
            string phaseTitle,
            string npcDisplayName,
            TutorialNpc npc,
            PhaseShapeType shapeType,
            float baseZ,
            Vector3 gardenPos,
            int periA,
            int periB,
            int expPerim,
            int areaA,
            int areaB,
            int expArea,
            bool hasSubArea,
            int subAreaA,
            int subAreaB,
            string areaFormulaPrompt,
            string areaPraise,
            List<Vector2Int> cells,
            StakeSpec[] stakes,
            int trapHeight = 5)
        {
            GameObject phaseObj = new GameObject($"Phase_{phaseIndex + 1}_Manager");
            phaseObj.transform.SetParent(managersParent, false);
            var instance = phaseObj.AddComponent<Chapter4PhaseInstance>();

            GameObject stageRoot = new GameObject($"Stage_Phase_{phaseIndex + 1}");
            stageRoot.transform.SetParent(worldParent, false);

            // 1. Lembaran Kertas 1-20 (Sisi Kiri-Tengah, 4 baris x 5 kolom)
            PaperNumberGrid paperGrid = BuildPaperGrid(stageRoot.transform, $"PaperGrid_Phase{phaseIndex + 1}", new Vector3(-13.0f, 0.03f, baseZ), mats);

            // 2. Papan Tulis (Tepat di belakang Lembaran Kertas, menghadap -Z)
            ChalkboardController chalkboard = BuildChalkboard(stageRoot.transform, $"Chalkboard_Phase{phaseIndex + 1}", new Vector3(-13.0f, 0f, baseZ + 5.15f), mats);

            // 3. Kebun 3D Beranimasi sesuai bentuk (Persegi Panjang 8x5 / Trapesium / 2 Trapesium 10m)
            float rectCellSize = (shapeType == PhaseShapeType.Rectangle) ? 2.8f : 3.2f;
            AnimatedGardenPlot gardenPlot = shapeType == PhaseShapeType.DualTrapezoid
                ? BuildDualTrapezoidGardenPlot(stageRoot.transform, $"GardenPlot_Phase{phaseIndex + 1}", gardenPos, phaseIndex, stakes, mats)
                : (shapeType == PhaseShapeType.Trapezoid
                    ? BuildTrapezoidGardenPlot(stageRoot.transform, $"GardenPlot_Phase{phaseIndex + 1}", gardenPos, phaseIndex, stakes, mats)
                    : BuildGardenPlot(stageRoot.transform, $"GardenPlot_Phase{phaseIndex + 1}", gardenPos, phaseIndex, cells, stakes, mats, rectCellSize));

            instance.ConfigurePhase(
                phaseIndex, phaseTitle, npcDisplayName, shapeType,
                periA, periB, expPerim,
                areaA, areaB, expArea,
                hasSubArea, subAreaA, subAreaB,
                areaFormulaPrompt, areaPraise,
                npc, paperGrid, chalkboard, gardenPlot,
                trapHeight
            );

            return instance;
        }

        private static PaperNumberGrid BuildPaperGrid(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            const int cols = 5;
            const int rows = 4;
            const float tileW = 1.68f;
            const float tileZ = 1.65f;
            float totalW = cols * tileW; // 8.40f
            float totalZ = rows * tileZ; // 6.60f

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Alas kayu tipis + Lembaran kertas grid 1-20 (4x5)
            GameObject boardBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardBase.name = "DeskBacking";
            boardBase.transform.SetParent(root.transform, false);
            boardBase.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            boardBase.transform.localScale = new Vector3(9.1f, 0.06f, 7.2f);
            boardBase.GetComponent<Renderer>().sharedMaterial = mats.warmWood;

            GameObject paperSheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paperSheet.name = "PaperSheetMesh";
            paperSheet.transform.SetParent(root.transform, false);
            paperSheet.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            paperSheet.transform.localScale = new Vector3(8.6f, 0.03f, 6.75f);
            paperSheet.GetComponent<Renderer>().sharedMaterial = mats.notebookPaper;

            // Garis kisi pemisah kotak 1..20 (5 kolom x 4 baris)
            for (int c = 0; c <= cols; c++)
            {
                float x = -totalW * 0.5f + c * tileW;
                GameObject vLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vLine.name = $"GridVLine_{c}";
                vLine.transform.SetParent(root.transform, false);
                vLine.transform.localPosition = new Vector3(x, 0.033f, 0f);
                vLine.transform.localScale = new Vector3(0.05f, 0.01f, totalZ + 0.05f);
                vLine.GetComponent<Renderer>().sharedMaterial = mats.tileLine;
                Object.DestroyImmediate(vLine.GetComponent<Collider>());
            }
            for (int r = 0; r <= rows; r++)
            {
                float z = -totalZ * 0.5f + r * tileZ;
                GameObject hLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hLine.name = $"GridHLine_{r}";
                hLine.transform.SetParent(root.transform, false);
                hLine.transform.localPosition = new Vector3(0f, 0.033f, z);
                hLine.transform.localScale = new Vector3(totalW + 0.05f, 0.01f, 0.05f);
                hLine.GetComponent<Renderer>().sharedMaterial = mats.tileLine;
                Object.DestroyImmediate(hLine.GetComponent<Collider>());
            }

            var tiles = new List<PaperNumberTile>(cols * rows);
            for (int num = 1; num <= cols * rows; num++)
            {
                int col = (num - 1) % cols;
                int row = (num - 1) / cols; // 0 = baris teratas (+Z, 1-5) .. 3 = baris terbawah (-Z, 16-20)
                float x = (col - (cols - 1) * 0.5f) * tileW;
                float z = ((rows - 1) * 0.5f - row) * tileZ;

                GameObject tileGo = new GameObject($"Tile_{num}");
                tileGo.transform.SetParent(root.transform, false);
                tileGo.transform.localPosition = new Vector3(x, 0.035f, z);

                // Teks angka pada kertas
                GameObject numGo = new GameObject("NumberText");
                numGo.transform.SetParent(tileGo.transform, false);
                numGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                numGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var tmp = numGo.AddComponent<TextMeshPro>();
                tmp.text = num.ToString();
                tmp.fontSize = 8.8f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0.14f, 0.22f, 0.34f);
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.sizeDelta = new Vector2(1.45f, 1.45f);

                // Overlay lingkaran pensil Poly & Olly
                Transform polyHolder = CreatePencilCircleOverlay(tileGo.transform, "PencilCircle_Poly", 0.025f, mats.pencilPoly);
                Transform ollyHolder = CreatePencilCircleOverlay(tileGo.transform, "PencilCircle_Olly", 0.036f, mats.pencilOlly);

                PaperNumberTile tile = tileGo.AddComponent<PaperNumberTile>();
                tile.Configure(num, new Vector2(0.81f, 0.80f), polyHolder, ollyHolder, tmp);
                tiles.Add(tile);
            }

            PaperNumberGrid grid = root.AddComponent<PaperNumberGrid>();
            grid.SetTiles(tiles);
            return grid;
        }

        private static Transform CreatePencilCircleOverlay(Transform parent, string name, float yOffset, Material mat)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = new Vector3(0f, yOffset, 0f);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CircleQuad";
            quad.transform.SetParent(holder.transform, false);
            quad.transform.localPosition = Vector3.zero;
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(1.44f, 1.44f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            holder.SetActive(false);
            return holder.transform;
        }

        private static ChalkboardController BuildChalkboard(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Tiang kaki kayu kiri & kanan
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = $"Leg_{(side < 0 ? "L" : "R")}";
                leg.transform.SetParent(root.transform, false);
                leg.transform.localPosition = new Vector3(side * 3.1f, 2.3f, 0f);
                leg.transform.localScale = new Vector3(0.28f, 4.6f, 0.28f);
                leg.GetComponent<Renderer>().sharedMaterial = mats.darkWood;
            }

            // Bingkai luar kayu papan tulis
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "ChalkboardFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            frame.transform.localScale = new Vector3(6.9f, 3.4f, 0.20f);
            frame.GetComponent<Renderer>().sharedMaterial = mats.warmWood;

            // Permukaan slate hijau tua
            GameObject slate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slate.name = "ChalkboardSlate";
            slate.transform.SetParent(root.transform, false);
            slate.transform.localPosition = new Vector3(0f, 3.1f, -0.08f);
            slate.transform.localScale = new Vector3(6.45f, 2.95f, 0.08f);
            slate.GetComponent<Renderer>().sharedMaterial = mats.chalkSlate;

            // Teks Header (margin nyaman di dalam papan)
            TextMeshPro headerTxt = CreateBoardText(root.transform, "HeaderText", new Vector3(0f, 4.20f, -0.14f), 3.1f, new Color(1f, 0.88f, 0.40f), new Vector2(5.85f, 0.56f));
            // Teks Rumus Utama
            TextMeshPro formulaTxt = CreateBoardText(root.transform, "FormulaText", new Vector3(-0.35f, 3.14f, -0.14f), 4.1f, Color.white, new Vector2(5.05f, 1.45f));
            // Teks Feedback / Petunjuk Bawah
            TextMeshPro feedbackTxt = CreateBoardText(root.transform, "FeedbackText", new Vector3(0f, 2.06f, -0.14f), 2.55f, new Color(0.84f, 0.95f, 0.88f), new Vector2(5.80f, 0.66f));

            // Ikon Centang Hijau 3D (✓) & Silang Merah 3D (✗)
            Transform checkRoot = Create3DCheckmark(root.transform, new Vector3(2.48f, 3.15f, -0.18f), mats.chalkCheck);
            Transform wrongRoot = Create3DCrossmark(root.transform, new Vector3(2.48f, 3.15f, -0.18f), mats.chalkWrong);

            var ctrl = root.AddComponent<ChalkboardController>();
            ctrl.ConfigureReferences(headerTxt, formulaTxt, feedbackTxt, checkRoot, wrongRoot);
            return ctrl;
        }

        private static TextMeshPro CreateBoardText(Transform parent, string name, Vector3 localPos, float fontSize, Color color, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(1.4f, fontSize * 0.42f);
            tmp.fontSizeMax = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = sizeDelta;
            return tmp;
        }

        private static Transform Create3DCheckmark(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject root = new GameObject("ChalkCheckmark_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject shortArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shortArm.name = "CheckShort";
            shortArm.transform.SetParent(root.transform, false);
            shortArm.transform.localPosition = new Vector3(-0.18f, -0.10f, 0f);
            shortArm.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            shortArm.transform.localScale = new Vector3(0.45f, 0.13f, 0.08f);
            shortArm.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(shortArm.GetComponent<Collider>());

            GameObject longArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            longArm.name = "CheckLong";
            longArm.transform.SetParent(root.transform, false);
            longArm.transform.localPosition = new Vector3(0.18f, 0.12f, 0f);
            longArm.transform.localRotation = Quaternion.Euler(0f, 0f, 52f);
            longArm.transform.localScale = new Vector3(0.88f, 0.13f, 0.08f);
            longArm.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(longArm.GetComponent<Collider>());

            root.SetActive(false);
            return root.transform;
        }

        private static Transform Create3DCrossmark(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject root = new GameObject("ChalkWrongmark_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            for (int i = -1; i <= 1; i += 2)
            {
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"CrossBar_{(i < 0 ? "A" : "B")}";
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = Vector3.zero;
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                bar.transform.localScale = new Vector3(0.82f, 0.13f, 0.08f);
                bar.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(bar.GetComponent<Collider>());
            }

            root.SetActive(false);
            return root.transform;
        }

        private static AnimatedGardenPlot BuildGardenPlot(
            Transform parent,
            string name,
            Vector3 originWorldPos,
            int phaseIndex,
            List<Vector2Int> coords,
            StakeSpec[] stakeSpecs,
            MaterialPalette mats,
            float cellSize = 3.2f)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = originWorldPos;

            var cellRefs = new List<AnimatedGardenPlot.GardenCellRef>(coords.Count);
            var cellSet = new HashSet<Vector2Int>(coords);

            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;

            float ratio = cellSize / 3.2f;
            float spread = 0.62f * ratio;

            // 1. Petak Tanah Raksasa & Kluster Bibit + Tanaman Panen (2x2 per petak)
            for (int i = 0; i < coords.Count; i++)
            {
                Vector2Int gc = coords[i];
                if (gc.x < minX) minX = gc.x;
                if (gc.x > maxX) maxX = gc.x;
                if (gc.y < minY) minY = gc.y;
                if (gc.y > maxY) maxY = gc.y;

                int zoneIdx = (phaseIndex == 2 && gc.y >= 2) ? 1 : 0;
                Vector3 center = new Vector3((gc.x + 0.5f) * cellSize, 0f, (gc.y + 0.5f) * cellSize);

                GameObject cellGo = new GameObject($"Cell_{gc.x}_{gc.y}");
                cellGo.transform.SetParent(root.transform, false);
                cellGo.transform.localPosition = center;

                GameObject border = GameObject.CreatePrimitive(PrimitiveType.Cube);
                border.name = "BorderBase";
                border.transform.SetParent(cellGo.transform, false);
                border.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                border.transform.localScale = new Vector3(cellSize, 0.06f, cellSize);
                Renderer borderRend = border.GetComponent<Renderer>();
                borderRend.sharedMaterial = (zoneIdx == 1) ? mats.cellBorderZoneB : mats.cellBorder;

                GameObject soil = GameObject.CreatePrimitive(PrimitiveType.Cube);
                soil.name = "SoilTop";
                soil.transform.SetParent(cellGo.transform, false);
                soil.transform.localPosition = new Vector3(0f, 0.055f, 0f);
                soil.transform.localScale = new Vector3(cellSize * 0.85f, 0.06f, cellSize * 0.85f);
                Renderer soilRend = soil.GetComponent<Renderer>();
                soilRend.sharedMaterial = mats.soilDry;

                // Bibit kering 2x2 per petak luas
                Transform drySprout = CreateDrySproutVisual(cellGo.transform, mats.cropSprout, spread, spread, 1.65f * ratio);
                // Tanaman panen mekar 2x2 (variasi per fase)
                Transform grownCrop = CreateGrownCropVisual(cellGo.transform, phaseIndex, mats, spread, spread, 1.55f * ratio);

                cellRefs.Add(new AnimatedGardenPlot.GardenCellRef
                {
                    gridCoord = gc,
                    zoneIndex = zoneIdx,
                    areaWeight = 1f,
                    soilRenderer = soilRend,
                    borderRenderer = borderRend,
                    drySprout = drySprout,
                    grownCrop = grownCrop
                });
            }

            // 2. Hitung & Urutkan Ruas Pagar Keliling searah jarum jam
            List<Transform> orderedFences = new List<Transform>();
            List<Transform> cornerPosts = new List<Transform>();
            BuildOrderedPerimeterFences(root.transform, cellSet, cellSize, mats, orderedFences, cornerPosts);

            // 3. Patok Penanda Sisi Besar (Tanpa Spoiler Angka di Awal & Tanpa Floating Text)
            List<AnimatedGardenPlot.DimensionStakeRef> stakeRefs = CreateDimensionStakes(root.transform, cellSize, stakeSpecs, mats);

            var plot = root.AddComponent<AnimatedGardenPlot>();
            plot.ConfigureReferences(mats.soilDry, mats.soilWet, mats.cellBorder, mats.cellBorderZoneB, mats.cellError, cellRefs, orderedFences, cornerPosts, stakeRefs, null);
            return plot;
        }

        private static List<AnimatedGardenPlot.DimensionStakeRef> CreateDimensionStakes(
            Transform parent,
            float cellSize,
            StakeSpec[] stakeSpecs,
            MaterialPalette mats,
            float plateWidth = 3.25f,
            float plateHeight = 1.15f)
        {
            var stakeRefs = new List<AnimatedGardenPlot.DimensionStakeRef>();
            if (stakeSpecs == null) return stakeRefs;

            for (int i = 0; i < stakeSpecs.Length; i++)
            {
                StakeSpec s = stakeSpecs[i];
                GameObject stakeGo = new GameObject($"DimensionStake_{i}");
                stakeGo.transform.SetParent(parent, false);
                stakeGo.transform.localPosition = new Vector3(s.coordPos.x * cellSize, 0f, s.coordPos.y * cellSize);
                stakeGo.transform.localRotation = Quaternion.Euler(0f, s.yaw, 0f);

                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Post";
                post.transform.SetParent(stakeGo.transform, false);
                post.transform.localPosition = new Vector3(0f, 0.96f, 0f);
                post.transform.localScale = new Vector3(0.14f, 1.92f, 0.14f);
                post.GetComponent<Renderer>().sharedMaterial = mats.darkWood;
                Object.DestroyImmediate(post.GetComponent<Collider>());

                GameObject signBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                signBg.name = "SignPlate";
                signBg.transform.SetParent(stakeGo.transform, false);
                signBg.transform.localPosition = new Vector3(0f, 1.75f, 0f);
                signBg.transform.localScale = new Vector3(plateWidth, plateHeight, 0.14f);
                signBg.GetComponent<Renderer>().sharedMaterial = mats.darkWood;
                Object.DestroyImmediate(signBg.GetComponent<Collider>());

                TextMeshPro txt = CreateBoardText(stakeGo.transform, "StakeText", new Vector3(0f, 1.75f, -0.09f), 3.6f, Color.white, new Vector2(plateWidth - 0.18f, plateHeight - 0.12f));
                stakeRefs.Add(new AnimatedGardenPlot.DimensionStakeRef
                {
                    labelText = txt,
                    hiddenText = s.hiddenText,
                    revealedText = s.revealedText,
                    startsRevealed = s.startsRevealed
                });
            }

            return stakeRefs;
        }

        private struct DirectedEdge
        {
            public Vector2Int start;
            public Vector2Int end;
            public float yawDeg;
        }

        private static void BuildOrderedPerimeterFences(
            Transform parent,
            HashSet<Vector2Int> cellSet,
            float cellSize,
            MaterialPalette mats,
            List<Transform> outFences,
            List<Transform> outPosts)
        {
            var edges = new List<DirectedEdge>();
            foreach (Vector2Int c in cellSet)
            {
                if (!cellSet.Contains(new Vector2Int(c.x, c.y + 1)))
                    edges.Add(new DirectedEdge { start = new Vector2Int(c.x, c.y + 1), end = new Vector2Int(c.x + 1, c.y + 1), yawDeg = 0f });
                if (!cellSet.Contains(new Vector2Int(c.x + 1, c.y)))
                    edges.Add(new DirectedEdge { start = new Vector2Int(c.x + 1, c.y + 1), end = new Vector2Int(c.x + 1, c.y), yawDeg = 90f });
                if (!cellSet.Contains(new Vector2Int(c.x, c.y - 1)))
                    edges.Add(new DirectedEdge { start = new Vector2Int(c.x + 1, c.y), end = new Vector2Int(c.x, c.y), yawDeg = 180f });
                if (!cellSet.Contains(new Vector2Int(c.x - 1, c.y)))
                    edges.Add(new DirectedEdge { start = new Vector2Int(c.x, c.y), end = new Vector2Int(c.x, c.y + 1), yawDeg = -90f });
            }

            if (edges.Count == 0) return;

            var byStart = new Dictionary<Vector2Int, DirectedEdge>(edges.Count);
            DirectedEdge first = edges[0];
            for (int i = 0; i < edges.Count; i++)
            {
                byStart[edges[i].start] = edges[i];
                if (edges[i].start.y < first.start.y || (edges[i].start.y == first.start.y && edges[i].start.x < first.start.x))
                {
                    first = edges[i];
                }
            }

            var ordered = new List<DirectedEdge>(edges.Count);
            DirectedEdge curr = first;
            for (int step = 0; step < edges.Count; step++)
            {
                ordered.Add(curr);
                if (!byStart.TryGetValue(curr.end, out DirectedEdge next)) break;
                curr = next;
            }

            GameObject fencesHolder = new GameObject("PerimeterFences_Ordered");
            fencesHolder.transform.SetParent(parent, false);
            GameObject postsHolder = new GameObject("CornerPosts");
            postsHolder.transform.SetParent(parent, false);

            var addedCornerVerts = new HashSet<Vector2Int>();
            for (int i = 0; i < ordered.Count; i++)
            {
                DirectedEdge e = ordered[i];
                DirectedEdge prev = ordered[(i - 1 + ordered.Count) % ordered.Count];

                Vector3 midLocal = new Vector3((e.start.x + e.end.x) * 0.5f * cellSize, 0.08f, (e.start.y + e.end.y) * 0.5f * cellSize);
                Transform fenceSeg = CreateSingleAestheticFence(fencesHolder.transform, $"Fence_{i + 1:00}", midLocal, e.yawDeg, cellSize, mats.fenceWood);
                outFences.Add(fenceSeg);

                bool isCorner = !Mathf.Approximately(prev.yawDeg, e.yawDeg);
                if (isCorner && addedCornerVerts.Add(e.start))
                {
                    Vector3 cornerPos = new Vector3(e.start.x * cellSize, 0.08f, e.start.y * cellSize);
                    outPosts.Add(CreateGoldenCornerPost(postsHolder.transform, $"CornerPost_{addedCornerVerts.Count}", cornerPos, mats.goldPost));
                }
            }
        }

        private static Transform CreateGoldenCornerPost(Transform parent, string name, Vector3 cornerPos, Material goldMat)
        {
            GameObject postRoot = new GameObject(name);
            postRoot.transform.SetParent(parent, false);
            postRoot.transform.localPosition = cornerPos;

            GameObject postShaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            postShaft.name = "PostShaft";
            postShaft.transform.SetParent(postRoot.transform, false);
            postShaft.transform.localPosition = new Vector3(0f, 0.60f, 0f);
            postShaft.transform.localScale = new Vector3(0.24f, 0.60f, 0.24f);
            postShaft.GetComponent<Renderer>().sharedMaterial = goldMat;

            GameObject postCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            postCap.name = "PostCap";
            postCap.transform.SetParent(postRoot.transform, false);
            postCap.transform.localPosition = new Vector3(0f, 1.22f, 0f);
            postCap.transform.localScale = Vector3.one * 0.32f;
            postCap.GetComponent<Renderer>().sharedMaterial = goldMat;
            Object.DestroyImmediate(postCap.GetComponent<Collider>());

            return postRoot.transform;
        }

        private static Transform CreateSingleAestheticFence(Transform parent, string name, Vector3 localPos, float yawDeg, float cellSize, Material woodMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Dua palang horizontal lebar
            for (int r = 0; r < 2; r++)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"Rail_{r}";
                rail.transform.SetParent(root.transform, false);
                rail.transform.localPosition = new Vector3(0f, r == 0 ? 0.30f : 0.72f, 0f);
                rail.transform.localScale = new Vector3(cellSize * 0.99f, 0.12f, 0.10f);
                rail.GetComponent<Renderer>().sharedMaterial = woodMat;
            }

            // Enam bilah pagar vertikal estetik menyesuaikan lebar segmen pagar
            float[] xOffsets =
            {
                -cellSize * 0.40f,
                -cellSize * 0.24f,
                -cellSize * 0.08f,
                cellSize * 0.08f,
                cellSize * 0.24f,
                cellSize * 0.40f
            };
            for (int p = 0; p < xOffsets.Length; p++)
            {
                GameObject picket = GameObject.CreatePrimitive(PrimitiveType.Cube);
                picket.name = $"Picket_{p}";
                picket.transform.SetParent(root.transform, false);
                picket.transform.localPosition = new Vector3(xOffsets[p], 0.52f, 0.02f);
                picket.transform.localScale = new Vector3(0.22f, 1.02f, 0.09f);
                picket.GetComponent<Renderer>().sharedMaterial = woodMat;
            }

            return root.transform;
        }

        private static Transform CreateDrySproutVisual(Transform parent, Material mat, float spreadX = 0.62f, float spreadZ = 0.62f, float scale = 1.65f, bool singleCentered = false)
        {
            GameObject sproutRoot = new GameObject("DrySprout");
            sproutRoot.transform.SetParent(parent, false);
            sproutRoot.transform.localPosition = new Vector3(0f, 0.09f, 0f);

            Vector2[] offsets = singleCentered
                ? new[] { Vector2.zero }
                : new[]
                {
                    new Vector2(-spreadX, -spreadZ),
                    new Vector2(spreadX, -spreadZ),
                    new Vector2(-spreadX, spreadZ),
                    new Vector2(spreadX, spreadZ)
                };

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject sub = new GameObject($"Sprout_{i}");
                sub.transform.SetParent(sproutRoot.transform, false);
                sub.transform.localPosition = new Vector3(offsets[i].x, 0f, offsets[i].y);
                sub.transform.localScale = Vector3.one * scale;

                GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stem.name = "Stem";
                stem.transform.SetParent(sub.transform, false);
                stem.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                stem.transform.localScale = new Vector3(0.06f, 0.08f, 0.06f);
                stem.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(stem.GetComponent<Collider>());

                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leaf.name = $"Leaf_{(side < 0 ? "L" : "R")}";
                    leaf.transform.SetParent(sub.transform, false);
                    leaf.transform.localPosition = new Vector3(side * 0.07f, 0.14f, 0f);
                    leaf.transform.localRotation = Quaternion.Euler(0f, 0f, side * -28f);
                    leaf.transform.localScale = new Vector3(0.12f, 0.03f, 0.07f);
                    leaf.GetComponent<Renderer>().sharedMaterial = mat;
                    Object.DestroyImmediate(leaf.GetComponent<Collider>());
                }
            }

            return sproutRoot.transform;
        }

        private static Transform CreateGrownCropVisual(Transform parent, int phaseIndex, MaterialPalette mats, float spreadX = 0.62f, float spreadZ = 0.62f, float scale = 1.55f, bool singleCentered = false)
        {
            GameObject root = new GameObject("GrownCrop");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 0.09f, 0f);

            Vector2[] offsets = singleCentered
                ? new[] { Vector2.zero }
                : new[]
                {
                    new Vector2(-spreadX, -spreadZ),
                    new Vector2(spreadX, -spreadZ),
                    new Vector2(-spreadX, spreadZ),
                    new Vector2(spreadX, spreadZ)
                };

            Material headMat = phaseIndex == 0 ? mats.cropCarrot : (phaseIndex == 1 ? mats.cropSunflower : mats.cropBerry);
            PrimitiveType headType = phaseIndex == 0 ? PrimitiveType.Capsule : PrimitiveType.Sphere;

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject sub = new GameObject($"Crop_{i}");
                sub.transform.SetParent(root.transform, false);
                sub.transform.localPosition = new Vector3(offsets[i].x, 0f, offsets[i].y);
                sub.transform.localScale = Vector3.one * scale;

                GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stem.name = "Stem";
                stem.transform.SetParent(sub.transform, false);
                stem.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                stem.transform.localScale = new Vector3(0.14f, 0.24f, 0.14f);
                stem.GetComponent<Renderer>().sharedMaterial = mats.cropLeaf;
                Object.DestroyImmediate(stem.GetComponent<Collider>());

                GameObject fruit = GameObject.CreatePrimitive(headType);
                fruit.name = "HarvestHead";
                fruit.transform.SetParent(sub.transform, false);
                fruit.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                fruit.transform.localScale = phaseIndex == 1 ? new Vector3(0.42f, 0.14f, 0.42f) : new Vector3(0.32f, 0.34f, 0.32f);
                fruit.GetComponent<Renderer>().sharedMaterial = headMat;
                Object.DestroyImmediate(fruit.GetComponent<Collider>());
            }

            root.SetActive(false);
            return root.transform;
        }

        private static List<Vector2Int> BuildRectangleCells(int widthX, int heightZ)
        {
            var list = new List<Vector2Int>(widthX * heightZ);
            for (int y = 0; y < heightZ; y++)
            {
                for (int x = 0; x < widthX; x++)
                {
                    list.Add(new Vector2Int(x, y));
                }
            }
            return list;
        }

        private static TutorialNpc SetupFarmerNpc(string name, Vector3 pos, GameObject prefab, MaterialPalette mats, string title, string[] pages)
        {
            GameObject npc = GameObject.Find(name);
            if (npc == null && prefab != null)
            {
                npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                npc.name = name;
            }
            else if (npc == null)
            {
                npc = new GameObject(name);
            }

            npc.transform.position = pos;
            npc.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Pasang Topi Petani (Caping) di atas kepala NPC
            Transform headCube = npc.transform.Find("Head_Cube") ?? npc.transform;
            Transform oldHat = headCube.Find("Farmer_StrawHat");
            if (oldHat != null) Object.DestroyImmediate(oldHat.gameObject);

            GameObject hat = new GameObject("Farmer_StrawHat");
            hat.transform.SetParent(headCube, false);
            hat.transform.localPosition = new Vector3(0f, 0.36f, 0f);

            GameObject brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            brim.name = "HatBrim";
            brim.transform.SetParent(hat.transform, false);
            brim.transform.localPosition = Vector3.zero;
            brim.transform.localScale = new Vector3(1.15f, 0.04f, 1.15f);
            brim.GetComponent<Renderer>().sharedMaterial = mats.goldPost;
            Object.DestroyImmediate(brim.GetComponent<Collider>());

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            crown.name = "HatCrown";
            crown.transform.SetParent(hat.transform, false);
            crown.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            crown.transform.localScale = new Vector3(0.55f, 0.15f, 0.55f);
            crown.GetComponent<Renderer>().sharedMaterial = mats.fenceWood;
            Object.DestroyImmediate(crown.GetComponent<Collider>());

            var tut = GetOrAddComponent<TutorialNpc>(npc);
            var fTitle = typeof(TutorialNpc).GetField("npcTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fTitle != null) fTitle.SetValue(tut, title);

            var tutPages = new List<TutorialPage>();
            for (int i = 0; i < pages.Length; i++)
            {
                string pageHead = i == 0 ? "Ikhtisar Ladang" : (i == 1 ? "Misi Kerjasama" : "Cara Bermain");
                tutPages.Add(new TutorialPage(pageHead, pages[i]));
            }
            var fPages = typeof(TutorialNpc).GetField("pages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fPages != null) fPages.SetValue(tut, tutPages);

            return tut;
        }

        private static SimpleCheckpoint SetupCheckpoint(string name, Vector3 pos, Vector3 sp1, Vector3 sp2, int index, bool isInitial)
        {
            GameObject cpGo = GameObject.Find(name);
            if (cpGo == null) cpGo = new GameObject(name);
            cpGo.transform.position = pos;

            var col = GetOrAddComponent<BoxCollider>(cpGo);
            col.isTrigger = true;
            col.size = new Vector3(7f, 3f, 6f);

            var cp = GetOrAddComponent<SimpleCheckpoint>(cpGo);

            Transform p1 = cpGo.transform.Find("SpawnPoint_P1");
            if (p1 == null) { p1 = new GameObject("SpawnPoint_P1").transform; p1.SetParent(cpGo.transform, false); }
            p1.position = sp1;

            Transform p2 = cpGo.transform.Find("SpawnPoint_P2");
            if (p2 == null) { p2 = new GameObject("SpawnPoint_P2").transform; p2.SetParent(cpGo.transform, false); }
            p2.position = sp2;

            SerializedObject cpSo = new SerializedObject(cp);
            cpSo.FindProperty("checkpointIndex").intValue = index;
            cpSo.FindProperty("isInitialCheckpoint").boolValue = isInitial;
            cpSo.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
            cpSo.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
            cpSo.ApplyModifiedProperties();

            return cp;
        }

        private static AnimatedGardenPlot BuildTrapezoidGardenPlot(
            Transform parent,
            string name,
            Vector3 originWorldPos,
            int phaseIndex,
            StakeSpec[] stakeSpecs,
            MaterialPalette mats)
        {
            const float cellSize = 2.8f;
            const int cols = 8;
            const int rows = 5;
            const float bottomB = cols;
            const float topA = 4f;
            const float heightT = rows;
            const float slantSlope = (bottomB - topA) * 0.5f / heightT; // 0.4f per meter height

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = originWorldPos;

            // 1. Kisi Kotak 1x1 m Seragam (8 kolom x 5 baris = 30 m^2 eksak) dipotong garis miring trapesium
            var cellRefs = new List<AnimatedGardenPlot.GardenCellRef>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    List<Vector2> clippedPoly = ClipRectToHalfPlanes(
                        c, r,
                        p => p.x - slantSlope * p.y,
                        p => (bottomB - p.x) - slantSlope * p.y);
                    CreateClippedPolygonGardenCell(root.transform, "TrapCell", "Ch4_Trap", c, r, clippedPoly, cellSize, phaseIndex, mats, cellRefs);
                }
            }

            // 2. Garis kisi 1m x 1m seragam (horizontal 1..4, vertikal 1..7) + garis luar cyan trapesium
            GameObject gridOverlay = new GameObject("Trapezoid_1m_GridLines");
            gridOverlay.transform.SetParent(root.transform, false);
            for (int y = 1; y < rows; y++)
            {
                float xL = slantSlope * y;
                float xR = bottomB - slantSlope * y;
                CreateEdgeBar(gridOverlay.transform, $"GridH_{y}", new Vector2(xL, y), new Vector2(xR, y), 0.095f, 0.07f, 0.018f, cellSize, mats.tileLine);
            }
            for (int x = 1; x < cols; x++)
            {
                float yTop = x < 2 ? x / slantSlope : (x <= 6 ? heightT : (bottomB - x) / slantSlope);
                CreateEdgeBar(gridOverlay.transform, $"GridV_{x}", new Vector2(x, 0f), new Vector2(x, yTop), 0.095f, 0.07f, 0.018f, cellSize, mats.tileLine);
            }

            Vector2[] trapCorners =
            {
                new Vector2(0f, 0f),
                new Vector2(2f, heightT),
                new Vector2(2f + topA, heightT),
                new Vector2(bottomB, 0f)
            };

            GameObject outlineRoot = new GameObject("Trapezoid_OuterOutline");
            outlineRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < 4; i++)
            {
                CreateEdgeBar(outlineRoot.transform, $"OutlineEdge_{i}", trapCorners[i], trapCorners[(i + 1) % 4], 0.108f, 0.14f, 0.024f, cellSize, mats.guideCyan);
            }

            // 3. Penanda Garis Tinggi Tegak Lurus Kuning (x = 2, y = 0..5) + Sudut Siku-Siku 90 deg
            GameObject heightGuide = CreateHeightGuideMarker(root.transform, "Trapezoid_HeightGuide_T", new Vector2(2.0f, 0f), heightT, cellSize, mats.guideYellow);

            // 4. Pagar Keliling Trapesium Terurut (22 Segmen: 5 Miring Kiri + 4 Atas + 5 Miring Kanan + 8 Bawah)
            var orderedFences = new List<Transform>(22);
            var cornerPosts = new List<Transform>(4);
            BuildPolygonPerimeterFences(
                root.transform,
                trapCorners,
                new[] { 5, 4, 5, 8 },
                new[] { true, false, true, false },
                cellSize,
                mats,
                orderedFences,
                cornerPosts);

            // 5. Patok Dimensi (Tanpa Floating Text)
            List<AnimatedGardenPlot.DimensionStakeRef> stakeRefs = CreateDimensionStakes(root.transform, cellSize, stakeSpecs, mats, 3.35f, 1.15f);

            var plot = root.AddComponent<AnimatedGardenPlot>();
            plot.ConfigureReferences(mats.soilDry, mats.soilWet, mats.cellBorder, mats.cellBorderZoneB, mats.cellError, cellRefs, orderedFences, cornerPosts, stakeRefs, null);
            plot.ConfigureClarityGuides(mats.cellBorderActive, mats.cellBorderDimmed, null, null, null, heightGuide);
            return plot;
        }

        private static AnimatedGardenPlot BuildDualTrapezoidGardenPlot(
            Transform parent,
            string name,
            Vector3 originWorldPos,
            int phaseIndex,
            StakeSpec[] stakeSpecs,
            MaterialPalette mats)
        {
            const float cellSize = 2.15f;
            const int size = 10;
            const int half = 5;

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = originWorldPos;

            // 1. Petak Tanaman Arsir (2 Trapesium Identik: Atas a=5, b=10, t=5; Bawah a=5, b=10, t=5 -> 80 sel = 75 m^2)
            //    + 2 Segitiga Putih Kosong di Pojok Kanan-Atas & Kiri-Bawah agar bentuk Persegi 10 m persis gambar soal
            var cellRefs = new List<AnimatedGardenPlot.GardenCellRef>(80);
            GameObject whiteCornersRoot = new GameObject("DualTrapezoid_WhiteCorners");
            whiteCornersRoot.transform.SetParent(root.transform, false);

            for (int r = 0; r < size; r++)
            {
                bool isTopHalf = r >= half;
                for (int c = 0; c < size; c++)
                {
                    List<Vector2> shadedPoly = ClipRectToHalfPlanes(
                        c, r,
                        isTopHalf ? (System.Func<Vector2, float>)(p => 15f - (p.x + p.y)) : (p => (p.x + p.y) - 5f));
                    CreateClippedPolygonGardenCell(root.transform, "DualTrapCell", "Ch4_DualTrap", c, r, shadedPoly, cellSize, phaseIndex, mats, cellRefs);

                    List<Vector2> whitePoly = ClipRectToHalfPlanes(
                        c, r,
                        isTopHalf ? (System.Func<Vector2, float>)(p => (p.x + p.y) - 15f) : (p => 5f - (p.x + p.y)));
                    if (whitePoly.Count >= 3)
                    {
                        ComputePolygonAreaAndCentroid(whitePoly, out float whiteArea, out Vector2 whiteCenter);
                        if (whiteArea >= 0.015f)
                        {
                            Vector2[] localWhite = new Vector2[whitePoly.Count];
                            for (int i = 0; i < whitePoly.Count; i++) localWhite[i] = (whitePoly[i] - whiteCenter) * cellSize;

                            Mesh whiteMesh = CreatePolygonPrismMesh($"Mesh_Ch4_WhiteCorner_{c}_{r}", ScalePolygon(localWhite, 0.985f), 0.045f);
                            GameObject tile = new GameObject($"WhiteCorner_{c}_{r}");
                            tile.transform.SetParent(whiteCornersRoot.transform, false);
                            tile.transform.localPosition = new Vector3(whiteCenter.x * cellSize, 0.022f, whiteCenter.y * cellSize);
                            tile.AddComponent<MeshFilter>().sharedMesh = whiteMesh;
                            tile.AddComponent<MeshRenderer>().sharedMaterial = mats.whiteCornerTile;
                        }
                    }
                }
            }

            // 2. Kisi Kotak 1x1 m Penuh (10x10), Bingkai Luar Persegi, Garis Tengah Pemisah 2 Trapesium, & 8 Tanda Strip (|)
            GameObject gridOverlay = new GameObject("DualTrapezoid_1m_GridLines");
            gridOverlay.transform.SetParent(root.transform, false);
            for (int y = 1; y < size; y++)
            {
                CreateEdgeBar(gridOverlay.transform, $"GridH_{y}", new Vector2(0f, y), new Vector2(size, y), 0.088f, 0.055f, 0.016f, cellSize, mats.tileLine);
            }
            for (int x = 1; x < size; x++)
            {
                CreateEdgeBar(gridOverlay.transform, $"GridV_{x}", new Vector2(x, 0f), new Vector2(x, size), 0.088f, 0.055f, 0.016f, cellSize, mats.tileLine);
            }

            // Bingkai Persegi Luar 10x10
            CreateEdgeBar(gridOverlay.transform, "SquareFrame_Bottom", new Vector2(0f, 0f), new Vector2(size, 0f), 0.096f, 0.10f, 0.022f, cellSize, mats.darkWood);
            CreateEdgeBar(gridOverlay.transform, "SquareFrame_Top", new Vector2(0f, size), new Vector2(size, size), 0.096f, 0.10f, 0.022f, cellSize, mats.darkWood);
            CreateEdgeBar(gridOverlay.transform, "SquareFrame_Left", new Vector2(0f, 0f), new Vector2(0f, size), 0.096f, 0.10f, 0.022f, cellSize, mats.darkWood);
            CreateEdgeBar(gridOverlay.transform, "SquareFrame_Right", new Vector2(size, 0f), new Vector2(size, size), 0.096f, 0.10f, 0.022f, cellSize, mats.darkWood);

            // Garis Pembatas Horizontal Tengah (b = 10 m)
            CreateEdgeBar(gridOverlay.transform, "CenterHorizontalDivider", new Vector2(0f, half), new Vector2(size, half), 0.112f, 0.15f, 0.026f, cellSize, mats.darkWood);

            // 8 Tanda Strip Sama Panjang (|) tepat di tengah tiap segmen 5 m seperti gambar soal
            float[] halfMids = { 2.5f, 7.5f };
            for (int i = 0; i < halfMids.Length; i++)
            {
                float m = halfMids[i];
                CreateEdgeBar(gridOverlay.transform, $"Tick_Bottom_{i}", new Vector2(m, -0.24f), new Vector2(m, 0.24f), 0.118f, 0.11f, 0.030f, cellSize, mats.darkWood);
                CreateEdgeBar(gridOverlay.transform, $"Tick_Top_{i}", new Vector2(m, size - 0.24f), new Vector2(m, size + 0.24f), 0.118f, 0.11f, 0.030f, cellSize, mats.darkWood);
                CreateEdgeBar(gridOverlay.transform, $"Tick_Left_{i}", new Vector2(-0.24f, m), new Vector2(0.24f, m), 0.118f, 0.11f, 0.030f, cellSize, mats.darkWood);
                CreateEdgeBar(gridOverlay.transform, $"Tick_Right_{i}", new Vector2(size - 0.24f, m), new Vector2(size + 0.24f, m), 0.118f, 0.11f, 0.030f, cellSize, mats.darkWood);
            }

            // Garis Tepi Cyan Bentuk Arsir Gabungan (6 Sisi Luar)
            Vector2[] dualCorners =
            {
                new Vector2(5f, 0f),
                new Vector2(0f, 5f),
                new Vector2(0f, 10f),
                new Vector2(5f, 10f),
                new Vector2(10f, 5f),
                new Vector2(10f, 0f)
            };
            GameObject outlineRoot = new GameObject("DualTrapezoid_OuterOutline");
            outlineRoot.transform.SetParent(root.transform, false);
            for (int i = 0; i < dualCorners.Length; i++)
            {
                CreateEdgeBar(outlineRoot.transform, $"OutlineEdge_{i}", dualCorners[i], dualCorners[(i + 1) % dualCorners.Length], 0.108f, 0.13f, 0.024f, cellSize, mats.guideCyan);
            }

            // 3. Garis Tinggi Tegak Lurus Kuning (t = 5) di Trapesium Atas + Panduan Oranye 4 Sisi Lurus Step Keliling
            GameObject heightGuide = CreateHeightGuideMarker(root.transform, "DualTrapezoid_HeightGuide_T", new Vector2(2.0f, 5.0f), half, cellSize, mats.guideYellow);

            GameObject perimGuides = new GameObject("DualTrap_PerimeterGuides");
            perimGuides.transform.SetParent(root.transform, false);
            CreateEdgeGuideRail(perimGuides.transform, "Guide_Lurus_Atas", new Vector3(2.5f * cellSize, 0.125f, 10.36f * cellSize), new Vector3(5.0f * cellSize, 0.08f, 0.18f), mats.guideOrange, 5, cellSize, true);
            CreateEdgeGuideRail(perimGuides.transform, "Guide_Lurus_KiriAtas", new Vector3(-0.36f * cellSize, 0.125f, 7.5f * cellSize), new Vector3(0.18f, 0.08f, 5.0f * cellSize), mats.guideOrange, 5, cellSize, false);
            CreateEdgeGuideRail(perimGuides.transform, "Guide_Lurus_Bawah", new Vector3(7.5f * cellSize, 0.125f, -0.36f * cellSize), new Vector3(5.0f * cellSize, 0.08f, 0.18f), mats.guideOrange, 5, cellSize, true);
            CreateEdgeGuideRail(perimGuides.transform, "Guide_Lurus_KananBawah", new Vector3(10.36f * cellSize, 0.125f, 2.5f * cellSize), new Vector3(0.18f, 0.08f, 5.0f * cellSize), mats.guideOrange, 5, cellSize, false);

            // 4. Pagar Keliling Terurut (34 Segmen: 7 Miring + 5 Lurus + 5 Lurus + 7 Miring + 5 Lurus + 5 Lurus)
            var orderedFences = new List<Transform>(34);
            var cornerPosts = new List<Transform>(6);
            BuildPolygonPerimeterFences(
                root.transform,
                dualCorners,
                new[] { 7, 5, 5, 7, 5, 5 },
                new[] { true, false, false, true, false, false },
                cellSize,
                mats,
                orderedFences,
                cornerPosts);

            // 5. Patok Dimensi (Tanpa Floating Text)
            List<AnimatedGardenPlot.DimensionStakeRef> stakeRefs = CreateDimensionStakes(root.transform, cellSize, stakeSpecs, mats, 3.70f, 1.25f);

            var plot = root.AddComponent<AnimatedGardenPlot>();
            plot.ConfigureReferences(mats.soilDry, mats.soilWet, mats.cellBorder, mats.cellBorderZoneB, mats.cellError, cellRefs, orderedFences, cornerPosts, stakeRefs, null);
            plot.ConfigureClarityGuides(mats.cellBorderActive, mats.cellBorderDimmed, perimGuides, null, null, heightGuide);
            return plot;
        }

        private static void CreateClippedPolygonGardenCell(
            Transform parent,
            string cellPrefix,
            string meshPrefix,
            int col,
            int row,
            List<Vector2> clippedPoly,
            float cellSize,
            int phaseIndex,
            MaterialPalette mats,
            List<AnimatedGardenPlot.GardenCellRef> outCells)
        {
            if (clippedPoly == null || clippedPoly.Count < 3) return;

            ComputePolygonAreaAndCentroid(clippedPoly, out float polyArea, out Vector2 centroid2D);
            if (polyArea < 0.015f) return;

            Vector2[] localPoly = new Vector2[clippedPoly.Count];
            for (int i = 0; i < clippedPoly.Count; i++)
            {
                localPoly[i] = (clippedPoly[i] - centroid2D) * cellSize;
            }

            GameObject cellGo = new GameObject($"{cellPrefix}_{col}_{row}");
            cellGo.transform.SetParent(parent, false);
            cellGo.transform.localPosition = new Vector3(centroid2D.x * cellSize, 0f, centroid2D.y * cellSize);

            Mesh borderMesh = CreatePolygonPrismMesh($"Mesh_{meshPrefix}Border_{col}_{row}", ScalePolygon(localPoly, 0.985f), 0.06f);
            GameObject border = new GameObject("BorderBase");
            border.transform.SetParent(cellGo.transform, false);
            border.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            border.AddComponent<MeshFilter>().sharedMesh = borderMesh;
            Renderer borderRend = border.AddComponent<MeshRenderer>();
            borderRend.sharedMaterial = mats.cellBorder;

            float soilInset = polyArea >= 0.85f ? 0.88f : 0.84f;
            Mesh soilMesh = CreatePolygonPrismMesh($"Mesh_{meshPrefix}Soil_{col}_{row}", ScalePolygon(localPoly, soilInset), 0.06f);
            GameObject soil = new GameObject("SoilTop");
            soil.transform.SetParent(cellGo.transform, false);
            soil.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            soil.AddComponent<MeshFilter>().sharedMesh = soilMesh;
            Renderer soilRend = soil.AddComponent<MeshRenderer>();
            soilRend.sharedMaterial = mats.soilDry;

            bool singleCrop = polyArea < 0.85f;
            float ratio = cellSize / 3.2f;
            float spread = 0.56f * ratio;
            float cropScale = singleCrop
                ? Mathf.Clamp(Mathf.Sqrt(polyArea) * 1.45f, 0.45f, 1.30f) * ratio
                : 1.50f * ratio;
            float dryScale = singleCrop ? cropScale + 0.08f : 1.60f * ratio;

            Transform drySprout = CreateDrySproutVisual(cellGo.transform, mats.cropSprout, spread, spread, dryScale, singleCrop);
            Transform grownCrop = CreateGrownCropVisual(cellGo.transform, phaseIndex, mats, spread, spread, cropScale, singleCrop);

            outCells.Add(new AnimatedGardenPlot.GardenCellRef
            {
                gridCoord = new Vector2Int(col, row),
                zoneIndex = 0,
                areaWeight = polyArea,
                soilRenderer = soilRend,
                borderRenderer = borderRend,
                drySprout = drySprout,
                grownCrop = grownCrop
            });
        }

        private static GameObject CreateHeightGuideMarker(
            Transform parent,
            string name,
            Vector2 baseCoord,
            float heightUnits,
            float cellSize,
            Material yellowMat)
        {
            GameObject heightGuide = new GameObject(name);
            heightGuide.transform.SetParent(parent, false);
            int dashCount = 9;
            float dashStep = (heightUnits * cellSize) / dashCount;
            for (int d = 0; d < dashCount; d++)
            {
                GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"HeightDash_{d}";
                dash.transform.SetParent(heightGuide.transform, false);
                dash.transform.localPosition = new Vector3(baseCoord.x * cellSize, 0.122f, baseCoord.y * cellSize + (d + 0.5f) * dashStep);
                dash.transform.localScale = new Vector3(0.18f, 0.04f, dashStep * 0.58f);
                dash.GetComponent<Renderer>().sharedMaterial = yellowMat;
                Object.DestroyImmediate(dash.GetComponent<Collider>());
            }

            GameObject sqA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sqA.name = "RightAngle_H";
            sqA.transform.SetParent(heightGuide.transform, false);
            sqA.transform.localPosition = new Vector3((baseCoord.x + 0.26f) * cellSize, 0.122f, (baseCoord.y + 0.25f) * cellSize);
            sqA.transform.localScale = new Vector3(0.50f * cellSize, 0.04f, 0.12f);
            sqA.GetComponent<Renderer>().sharedMaterial = yellowMat;
            Object.DestroyImmediate(sqA.GetComponent<Collider>());

            GameObject sqB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sqB.name = "RightAngle_V";
            sqB.transform.SetParent(heightGuide.transform, false);
            sqB.transform.localPosition = new Vector3((baseCoord.x + 0.50f) * cellSize, 0.122f, (baseCoord.y + 0.13f) * cellSize);
            sqB.transform.localScale = new Vector3(0.12f, 0.04f, 0.25f * cellSize);
            sqB.GetComponent<Renderer>().sharedMaterial = yellowMat;
            Object.DestroyImmediate(sqB.GetComponent<Collider>());

            return heightGuide;
        }

        private static void BuildPolygonPerimeterFences(
            Transform parent,
            Vector2[] corners,
            int[] edgeSegCounts,
            bool[] slantedSides,
            float cellSize,
            MaterialPalette mats,
            List<Transform> outFences,
            List<Transform> outPosts)
        {
            GameObject fencesHolder = new GameObject("PerimeterFences_Ordered");
            fencesHolder.transform.SetParent(parent, false);
            GameObject postsHolder = new GameObject("CornerPosts");
            postsHolder.transform.SetParent(parent, false);
            GameObject slantTicksHolder = new GameObject("SlantMeterTicks_1m");
            slantTicksHolder.transform.SetParent(parent, false);

            for (int side = 0; side < corners.Length; side++)
            {
                Vector2 a = corners[side];
                Vector2 b = corners[(side + 1) % corners.Length];
                outPosts.Add(CreateGoldenCornerPost(postsHolder.transform, $"CornerPost_{side + 1}", new Vector3(a.x * cellSize, 0.08f, a.y * cellSize), mats.goldPost));

                Vector2 dir2D = b - a;
                float segYaw = Mathf.Atan2(-dir2D.y, dir2D.x) * Mathf.Rad2Deg;
                int count = edgeSegCounts[side];
                float segWorldLen = (dir2D.magnitude / count) * cellSize;
                bool isSlant = slantedSides != null && side < slantedSides.Length && slantedSides[side];

                for (int s = 0; s < count; s++)
                {
                    float fracMid = (s + 0.5f) / count;
                    Vector2 mid2D = Vector2.Lerp(a, b, fracMid);
                    Vector3 midLocal = new Vector3(mid2D.x * cellSize, 0.08f, mid2D.y * cellSize);
                    Transform seg = CreateSingleAestheticFence(fencesHolder.transform, $"Fence_{outFences.Count + 1:00}", midLocal, segYaw, segWorldLen, mats.fenceWood);
                    outFences.Add(seg);

                    if (isSlant && s > 0)
                    {
                        Vector2 tick2D = Vector2.Lerp(a, b, (float)s / count);
                        GameObject tick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        tick.name = $"SlantTick_{side}_{s}";
                        tick.transform.SetParent(slantTicksHolder.transform, false);
                        tick.transform.localPosition = new Vector3(tick2D.x * cellSize, 0.16f, tick2D.y * cellSize);
                        tick.transform.localScale = new Vector3(0.24f, 0.16f, 0.24f);
                        tick.GetComponent<Renderer>().sharedMaterial = mats.guideYellow;
                        Object.DestroyImmediate(tick.GetComponent<Collider>());
                    }
                }
            }
        }

        private static List<Vector2> ClipRectToHalfPlanes(int col, int row, params System.Func<Vector2, float>[] halfPlanes)
        {
            var poly = new List<Vector2>
            {
                new Vector2(col, row),
                new Vector2(col, row + 1f),
                new Vector2(col + 1f, row + 1f),
                new Vector2(col + 1f, row)
            };

            for (int i = 0; i < halfPlanes.Length; i++)
            {
                poly = ClipPolygonAgainstHalfPlane(poly, halfPlanes[i]);
                if (poly.Count < 3) return poly;
            }

            // Bersihkan titik duplikat akibat potongan tepat di pojok
            var cleaned = new List<Vector2>(poly.Count);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 pt = poly[i];
                if (cleaned.Count == 0 || Vector2.Distance(cleaned[cleaned.Count - 1], pt) > 0.002f)
                {
                    cleaned.Add(pt);
                }
            }
            if (cleaned.Count > 1 && Vector2.Distance(cleaned[0], cleaned[cleaned.Count - 1]) <= 0.002f)
            {
                cleaned.RemoveAt(cleaned.Count - 1);
            }
            return cleaned;
        }

        private static List<Vector2> ClipPolygonAgainstHalfPlane(List<Vector2> input, System.Func<Vector2, float> signedDist)
        {
            var output = new List<Vector2>(input.Count + 1);
            int count = input.Count;
            if (count == 0) return output;

            Vector2 prev = input[count - 1];
            float dPrev = signedDist(prev);
            bool inPrev = dPrev >= -1e-5f;

            for (int i = 0; i < count; i++)
            {
                Vector2 cur = input[i];
                float dCur = signedDist(cur);
                bool inCur = dCur >= -1e-5f;

                if (inCur != inPrev && Mathf.Abs(dPrev - dCur) > 1e-6f)
                {
                    float t = dPrev / (dPrev - dCur);
                    output.Add(Vector2.Lerp(prev, cur, t));
                }
                if (inCur)
                {
                    output.Add(cur);
                }

                prev = cur;
                dPrev = dCur;
                inPrev = inCur;
            }
            return output;
        }

        private static void ComputePolygonAreaAndCentroid(List<Vector2> verts, out float area, out Vector2 centroid)
        {
            int n = verts.Count;
            float twiceSigned = 0f;
            float cx = 0f;
            float cy = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector2 a = verts[i];
                Vector2 b = verts[(i + 1) % n];
                float cross = a.x * b.y - b.x * a.y;
                twiceSigned += cross;
                cx += (a.x + b.x) * cross;
                cy += (a.y + b.y) * cross;
            }

            if (twiceSigned > 0f)
            {
                verts.Reverse();
                twiceSigned = -twiceSigned;
                cx = -cx;
                cy = -cy;
            }

            area = Mathf.Abs(twiceSigned) * 0.5f;
            if (Mathf.Abs(twiceSigned) > 1e-6f)
            {
                centroid = new Vector2(cx / (3f * twiceSigned), cy / (3f * twiceSigned));
            }
            else
            {
                Vector2 sum = Vector2.zero;
                for (int i = 0; i < n; i++) sum += verts[i];
                centroid = n > 0 ? sum / n : Vector2.zero;
            }
        }

        private static void CreateEdgeBar(Transform parent, string name, Vector2 aUnits, Vector2 bUnits, float yPos, float thickness, float height, float cellSize, Material mat)
        {
            Vector2 dir = bUnits - aUnits;
            float len = dir.magnitude * cellSize;
            if (len < 0.01f) return;

            Vector2 mid = (aUnits + bUnits) * 0.5f;
            float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;

            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = new Vector3(mid.x * cellSize, yPos, mid.y * cellSize);
            bar.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            bar.transform.localScale = new Vector3(len, height, thickness);
            bar.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(bar.GetComponent<Collider>());
        }

        private static Vector2[] ScalePolygon(Vector2[] poly, float factor)
        {
            var scaled = new Vector2[poly.Length];
            for (int i = 0; i < poly.Length; i++) scaled[i] = poly[i] * factor;
            return scaled;
        }

        private static Mesh CreatePolygonPrismMesh(string meshName, Vector2[] cornersCWFromCentroid, float height)
        {
            int n = cornersCWFromCentroid.Length;
            int vertCount = n * 2 + n * 4;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            var tris = new List<int>((n - 2) * 6 + n * 6);

            // Top face (+Y): fan searah jarum jam pada bidang top-down (X, Z) menghasilkan normal +Y ke atas
            float halfH = height * 0.5f;
            for (int i = 0; i < n; i++)
            {
                verts[i] = new Vector3(cornersCWFromCentroid[i].x, halfH, cornersCWFromCentroid[i].y);
                uvs[i] = new Vector2(cornersCWFromCentroid[i].x * 0.3f + 0.5f, cornersCWFromCentroid[i].y * 0.3f + 0.5f);
            }
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(0);
                tris.Add(i);
                tris.Add(i + 1);
            }

            // Bottom face (-Y)
            for (int i = 0; i < n; i++)
            {
                verts[n + i] = new Vector3(cornersCWFromCentroid[i].x, -halfH, cornersCWFromCentroid[i].y);
                uvs[n + i] = uvs[i];
            }
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(n);
                tris.Add(n + i + 1);
                tris.Add(n + i);
            }

            // Side walls (vertex terpisah agar normal sisi tegas)
            int wallStart = n * 2;
            for (int side = 0; side < n; side++)
            {
                int next = (side + 1) % n;
                int vBase = wallStart + side * 4;
                verts[vBase + 0] = new Vector3(cornersCWFromCentroid[side].x, halfH, cornersCWFromCentroid[side].y);
                verts[vBase + 1] = new Vector3(cornersCWFromCentroid[next].x, halfH, cornersCWFromCentroid[next].y);
                verts[vBase + 2] = new Vector3(cornersCWFromCentroid[next].x, -halfH, cornersCWFromCentroid[next].y);
                verts[vBase + 3] = new Vector3(cornersCWFromCentroid[side].x, -halfH, cornersCWFromCentroid[side].y);

                uvs[vBase + 0] = new Vector2(0f, 1f);
                uvs[vBase + 1] = new Vector2(1f, 1f);
                uvs[vBase + 2] = new Vector2(1f, 0f);
                uvs[vBase + 3] = new Vector2(0f, 0f);

                tris.Add(vBase + 0); tris.Add(vBase + 3); tris.Add(vBase + 1);
                tris.Add(vBase + 1); tris.Add(vBase + 3); tris.Add(vBase + 2);
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(mesh, meshName);
        }

        private static void CreateEdgeGuideRail(Transform parent, string name, Vector3 centerLocal, Vector3 barScale, Material mat, int unitCount, float cellSize, bool horizontal)
        {
            GameObject railRoot = new GameObject(name);
            railRoot.transform.SetParent(parent, false);
            railRoot.transform.localPosition = centerLocal;

            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "ColorBar";
            bar.transform.SetParent(railRoot.transform, false);
            bar.transform.localPosition = Vector3.zero;
            bar.transform.localScale = barScale;
            bar.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(bar.GetComponent<Collider>());

            for (int k = 0; k <= unitCount; k++)
            {
                float offset = (k - unitCount * 0.5f) * cellSize;
                GameObject pip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pip.name = $"Tick_{k}";
                pip.transform.SetParent(railRoot.transform, false);
                pip.transform.localPosition = horizontal ? new Vector3(offset, 0.06f, 0f) : new Vector3(0f, 0.06f, offset);
                pip.transform.localScale = new Vector3(0.14f, 0.14f, 0.14f);
                pip.GetComponent<Renderer>().sharedMaterial = mat;
                Object.DestroyImmediate(pip.GetComponent<Collider>());
            }
        }

        private static GameObject SetupTunnelToChapter5(
            Transform parent,
            Vector3 pos,
            MaterialPalette mats,
            out GameObject tunnelLockBarrier,
            out TextMeshPro tunnelStatusLabel)
        {
            GameObject tunnelRoot = new GameObject("Tunnel_To_SC_Chapter5-Revisi");
            tunnelRoot.transform.SetParent(parent, false);
            tunnelRoot.transform.position = pos;
            tunnelRoot.transform.rotation = Quaternion.identity;

            const float innerHalfW = 2.65f;
            const float springH = 2.05f;
            const float halfLenZ = 4.35f;

            // 1. Struktur Fisik Terowongan 3D (selalu tampak di ujung Pulau 3)
            GameObject structure = new GameObject("Tunnel_Structure");
            structure.transform.SetParent(tunnelRoot.transform, false);

            CreateBoxWall(structure.transform, "Tunnel_Floor", new Vector3(0f, 0.02f, -0.8f), new Vector3(6.6f, 0.08f, 11.2f), mats.tunnelFloorStone);
            CreateBoxWall(structure.transform, "SideWall_L", new Vector3(-innerHalfW - 0.36f, springH * 0.5f, 0f), new Vector3(0.72f, springH, halfLenZ * 2f), mats.tunnelStoneB);
            CreateBoxWall(structure.transform, "SideWall_R", new Vector3(innerHalfW + 0.36f, springH * 0.5f, 0f), new Vector3(0.72f, springH, halfLenZ * 2f), mats.tunnelStoneB);

            GameObject archVisuals = new GameObject("Tunnel_ArchVault_Visuals");
            archVisuals.transform.SetParent(structure.transform, false);

            Mesh vaultShellMesh = CreateTunnelVaultMesh("Mesh_Ch4_TunnelVaultShell", innerHalfW, innerHalfW + 0.52f, springH, halfLenZ);
            GameObject vaultShell = new GameObject("Tunnel_VaultRoof");
            vaultShell.transform.SetParent(archVisuals.transform, false);
            vaultShell.AddComponent<MeshFilter>().sharedMesh = vaultShellMesh;
            vaultShell.AddComponent<MeshRenderer>().sharedMaterial = mats.tunnelVaultDark;

            // 7 Rusuk lengkung batu sepanjang terowongan
            int ribCount = 7;
            int archBlocks = 9;
            float archMidR = innerHalfW + 0.28f;
            float blockArc = (Mathf.PI * archMidR) / archBlocks;
            for (int r = 0; r < ribCount; r++)
            {
                float zRib = Mathf.Lerp(-halfLenZ + 0.15f, halfLenZ - 0.15f, (float)r / (ribCount - 1));
                for (int b = 0; b < archBlocks; b++)
                {
                    float frac = (b + 0.5f) / archBlocks;
                    float ang = frac * Mathf.PI;
                    bool isKey = b == archBlocks / 2;
                    float rad = isKey ? archMidR + 0.06f : archMidR;

                    GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stone.name = $"ArchRib_{r}_{b}";
                    stone.transform.SetParent(archVisuals.transform, false);
                    stone.transform.localPosition = new Vector3(Mathf.Cos(ang) * rad, springH + Mathf.Sin(ang) * rad, zRib);
                    stone.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 90f);
                    stone.transform.localScale = new Vector3(blockArc * (isKey ? 1.06f : 0.96f), isKey ? 0.58f : 0.48f, r == 0 ? 0.62f : 0.44f);
                    stone.GetComponent<Renderer>().sharedMaterial = ((r + b) % 2 == 0) ? mats.tunnelStoneA : mats.tunnelStoneB;
                }
            }

            // Pilar Depan + Lentera Hangat di Kiri-Kanan Mulut Terowongan
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBoxWall(archVisuals.transform, $"FrontPilaster_{(side < 0 ? "L" : "R")}", new Vector3(side * (innerHalfW + 0.52f), 1.35f, -halfLenZ - 0.15f), new Vector3(0.85f, 2.7f, 0.85f), mats.tunnelStoneA);

                GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lantern.name = $"TunnelLantern_{(side < 0 ? "L" : "R")}";
                lantern.transform.SetParent(archVisuals.transform, false);
                lantern.transform.localPosition = new Vector3(side * (innerHalfW + 0.52f), 2.95f, -halfLenZ - 0.25f);
                lantern.transform.localScale = new Vector3(0.55f, 0.65f, 0.55f);
                lantern.GetComponent<Renderer>().sharedMaterial = mats.lanternWarmGlow;
            }

            CreateBoxWall(archVisuals.transform, "TunnelTitleFrame", new Vector3(0f, 5.55f, -halfLenZ - 0.20f), new Vector3(6.8f, 1.15f, 0.22f), mats.darkWood);
            TextMeshPro titleLabel = CreateBoardText(archVisuals.transform, "TunnelTitleLabel", new Vector3(0f, 5.55f, -halfLenZ - 0.34f), 4.4f, new Color(1f, 0.94f, 0.45f), new Vector2(6.4f, 0.95f));
            titleLabel.text = "TEROWONGAN KE CHAPTER 5";

            CreateBoxWall(archVisuals.transform, "TunnelStatusBacking", new Vector3(0f, 4.45f, -halfLenZ - 0.24f), new Vector3(6.4f, 0.88f, 0.16f), mats.darkWood);
            tunnelStatusLabel = CreateBoardText(archVisuals.transform, "TunnelStatusLabel", new Vector3(0f, 4.45f, -halfLenZ - 0.35f), 2.8f, Color.white, new Vector2(6.1f, 0.80f));
            tunnelStatusLabel.text = "<color=#7CFF7C>TEROWONGAN TERBUKA!\nMasuk ke dalam untuk menuju Chapter 5 Revisi!</color>";

            StripAllColliders(archVisuals);

            tunnelLockBarrier = null;

            // 2. Inti Portal Dimensi di Dalam Terowongan (selalu aktif sejak awal tanpa perlu menyelesaikan puzzle)
            GameObject portalCore = new GameObject("Tunnel_PortalCore");
            portalCore.transform.SetParent(tunnelRoot.transform, false);
            portalCore.transform.localPosition = Vector3.zero;

            var col = portalCore.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.8f, 1.4f);
            col.size = new Vector3(innerHalfW * 1.92f, 3.8f, 5.4f);

            Mesh voidArchMesh = CreateTunnelArchVoidMesh("Mesh_Ch4_TunnelArchVoid", innerHalfW, springH);
            GameObject voidBack = new GameObject("Portal_VoidBackdrop");
            voidBack.transform.SetParent(portalCore.transform, false);
            voidBack.transform.localPosition = new Vector3(0f, 0f, halfLenZ - 0.25f);
            voidBack.AddComponent<MeshFilter>().sharedMesh = voidArchMesh;
            voidBack.AddComponent<MeshRenderer>().sharedMaterial = mats.tunnelVoid;

            GameObject vortexBase = new GameObject("Portal_ArchVortex");
            vortexBase.transform.SetParent(portalCore.transform, false);
            vortexBase.transform.localPosition = new Vector3(0f, 0f, halfLenZ - 0.42f);
            vortexBase.AddComponent<MeshFilter>().sharedMesh = voidArchMesh;
            vortexBase.AddComponent<MeshRenderer>().sharedMaterial = mats.tunnelVortex;

            GameObject vortexDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vortexDisc.name = "Portal_Vortex_Disc";
            vortexDisc.transform.SetParent(portalCore.transform, false);
            vortexDisc.transform.localPosition = new Vector3(0f, 2.15f, halfLenZ - 0.60f);
            vortexDisc.transform.localScale = new Vector3(4.6f, 4.6f, 1f);
            vortexDisc.GetComponent<Renderer>().sharedMaterial = mats.tunnelVortex;
            vortexDisc.AddComponent<CastlePortalVortexSpinner>();

            GameObject floorGlow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGlow.name = "Portal_FloorGlow";
            floorGlow.transform.SetParent(portalCore.transform, false);
            floorGlow.transform.localPosition = new Vector3(0f, 0.06f, 1.4f);
            floorGlow.transform.localScale = new Vector3(innerHalfW * 1.85f, 0.03f, 4.4f);
            floorGlow.GetComponent<Renderer>().sharedMaterial = mats.portalGlow;

            StripAllColliders(voidBack);
            StripAllColliders(vortexBase);
            StripAllColliders(vortexDisc);
            StripAllColliders(floorGlow);

            var trigger = portalCore.AddComponent<SceneTransitionTrigger>();
            SerializedObject tSo = new SerializedObject(trigger);
            SerializedProperty spScene = tSo.FindProperty("targetSceneName");
            if (spScene != null) spScene.stringValue = "SC_Chapter5-Revisi";
            SerializedProperty spBoth = tSo.FindProperty("requireBothPlayers");
            if (spBoth != null) spBoth.boolValue = false;
            SerializedProperty spTag = tSo.FindProperty("playerTag");
            if (spTag != null) spTag.stringValue = "Player";
            tSo.ApplyModifiedProperties();

            portalCore.SetActive(true);
            return portalCore;
        }

        private static Mesh CreateTunnelVaultMesh(string meshName, float rIn, float rOut, float springH, float halfLenZ)
        {
            const int segs = 24;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= segs; r++)
            {
                float frac = (float)r / segs;
                float ang = frac * Mathf.PI;
                float cos = Mathf.Cos(ang);
                float sin = Mathf.Sin(ang);

                verts.Add(new Vector3(cos * rIn, springH + sin * rIn, -halfLenZ));
                verts.Add(new Vector3(cos * rIn, springH + sin * rIn, halfLenZ));
                verts.Add(new Vector3(cos * rOut, springH + sin * rOut, -halfLenZ));
                verts.Add(new Vector3(cos * rOut, springH + sin * rOut, halfLenZ));

                uvs.Add(new Vector2(frac, 0f));
                uvs.Add(new Vector2(frac, 1f));
                uvs.Add(new Vector2(frac, 0f));
                uvs.Add(new Vector2(frac, 1f));
            }

            for (int r = 0; r < segs; r++)
            {
                int c0 = r * 4;
                int c1 = (r + 1) * 4;

                // Outer ceiling roof
                tris.Add(c0 + 2); tris.Add(c1 + 2); tris.Add(c0 + 3);
                tris.Add(c0 + 3); tris.Add(c1 + 2); tris.Add(c1 + 3);

                // Inner ceiling shell
                tris.Add(c0 + 0); tris.Add(c0 + 1); tris.Add(c1 + 0);
                tris.Add(c0 + 1); tris.Add(c1 + 1); tris.Add(c1 + 0);
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(mesh, meshName);
        }

        private static Mesh CreateTunnelArchVoidMesh(string meshName, float innerHalfW, float springH)
        {
            const int arcSegs = 20;
            var verts = new List<Vector3>(arcSegs + 4) { new Vector3(0f, springH * 0.5f, 0f) };
            var uvs = new List<Vector2>(arcSegs + 4) { new Vector2(0.5f, 0.35f) };
            var tris = new List<int>();

            float totalH = springH + innerHalfW;
            void AddPoint(Vector3 p)
            {
                verts.Add(p);
                uvs.Add(new Vector2(p.x / (innerHalfW * 2f) + 0.5f, p.y / totalH));
            }

            AddPoint(new Vector3(-innerHalfW, 0f, 0f));
            AddPoint(new Vector3(innerHalfW, 0f, 0f));
            for (int i = 0; i <= arcSegs; i++)
            {
                float ang = ((float)i / arcSegs) * Mathf.PI;
                AddPoint(new Vector3(Mathf.Cos(ang) * innerHalfW, springH + Mathf.Sin(ang) * innerHalfW, 0f));
            }

            for (int i = 1; i < verts.Count - 1; i++)
            {
                tris.Add(0);
                tris.Add(i + 1);
                tris.Add(i);
            }

            // Tutup segmen fan sisi kiri (dari ujung lengkung kiri ke sudut kiri-bawah) agar void terowongan penuh rapat
            tris.Add(0);
            tris.Add(1);
            tris.Add(verts.Count - 1);

            Mesh mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return SaveMeshAsset(mesh, meshName);
        }

        private static Mesh SaveMeshAsset(Mesh mesh, string meshName)
        {
            string assetPath = $"{MeshDir}/{meshName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                existing.Clear();
                existing.SetVertices(mesh.vertices);
                existing.SetNormals(mesh.normals);
                existing.SetUVs(0, mesh.uv);
                existing.SetTriangles(mesh.triangles, 0);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void StripAllColliders(GameObject root)
        {
            if (root == null) return;
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) Object.DestroyImmediate(cols[i]);
            }
        }

        private static void CreateIslandPlatform(Transform parent, string name, Vector3 center, Vector3 size, MaterialPalette mats)
        {
            GameObject island = GameObject.CreatePrimitive(PrimitiveType.Cube);
            island.name = name;
            island.transform.SetParent(parent, false);
            island.transform.position = center;
            island.transform.localScale = size;
            island.GetComponent<Renderer>().sharedMaterial = mats.meadowGrass;

            // Tepi tanah cokelat bawah pulau
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = $"{name}_EarthUnder";
            rim.transform.SetParent(island.transform, false);
            rim.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            rim.transform.localScale = new Vector3(1.01f, 0.75f, 1.01f);
            rim.GetComponent<Renderer>().sharedMaterial = mats.meadowRim;
            Object.DestroyImmediate(rim.GetComponent<Collider>());
        }

        private static void CreatePermanentOpenBridge(Transform parent, string name, Vector3 pos, float lengthZ, MaterialPalette mats)
        {
            GameObject bridge = new GameObject(name);
            bridge.transform.SetParent(parent, false);
            bridge.transform.position = pos;

            int planks = 6;
            float spacing = lengthZ / planks;
            for (int i = 0; i < planks; i++)
            {
                float z = -lengthZ * 0.5f + (i + 0.5f) * spacing;
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"Plank_{i}";
                plank.transform.SetParent(bridge.transform, false);
                plank.transform.localPosition = new Vector3(0f, 0f, z);
                plank.transform.localScale = new Vector3(5.6f, 0.24f, spacing * 0.90f);
                plank.GetComponent<Renderer>().sharedMaterial = mats.warmWood;
            }

            // Pegangan kayu samping agar jembatan terbuka terlihat rapi
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"Handrail_{(side < 0 ? "L" : "R")}";
                rail.transform.SetParent(bridge.transform, false);
                rail.transform.localPosition = new Vector3(side * 2.70f, 0.55f, 0f);
                rail.transform.localScale = new Vector3(0.16f, 0.14f, lengthZ);
                rail.GetComponent<Renderer>().sharedMaterial = mats.darkWood;

                for (int p = -1; p <= 1; p++)
                {
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = $"Post_{(side < 0 ? "L" : "R")}_{p + 1}";
                    post.transform.SetParent(bridge.transform, false);
                    post.transform.localPosition = new Vector3(side * 2.70f, 0.30f, p * (lengthZ * 0.38f));
                    post.transform.localScale = new Vector3(0.20f, 0.65f, 0.20f);
                    post.GetComponent<Renderer>().sharedMaterial = mats.darkWood;
                }
            }
        }

        private static void CreateWaterLake(Transform parent, Material waterMat)
        {
            GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lake.name = "WaterLake_Visual";
            lake.transform.SetParent(parent, false);
            lake.transform.position = new Vector3(0f, -2.2f, 70f);
            lake.transform.localScale = new Vector3(80f, 1f, 80f);
            lake.GetComponent<Renderer>().sharedMaterial = waterMat;
            Object.DestroyImmediate(lake.GetComponent<Collider>());
        }

        private static void CreateBoxWall(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void SetupAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.56f, 0.62f, 0.68f);
            RenderSettings.fog = false;

            GameObject lightGo = GameObject.Find("Directional Light");
            if (lightGo == null)
            {
                lightGo = new GameObject("Directional Light");
                lightGo.AddComponent<Light>();
            }
            Light l = lightGo.GetComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1.0f, 0.96f, 0.88f);
            l.intensity = 1.25f;
            l.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        }

        private static void CleanupPreviousBuild()
        {
            string[] generatedNames =
            {
                "Chapter4_World_Root", "Chapter4_Managers",
                "Checkpoint_1_Phase2", "Checkpoint_2_Phase3",
                "NPC_Petani_1", "NPC_Petani_2", "NPC_Petani_3",
                "Portal_To_SC_Chapter5-Revisi", "Tunnel_To_SC_Chapter5-Revisi"
            };
            foreach (string n in generatedNames)
            {
                GameObject existing = GameObject.Find(n);
                if (existing != null) Object.DestroyImmediate(existing);
            }
        }

        private static void ConfigureCoreTemplateObjects(MaterialPalette mats)
        {
            GameObject poly = GameObject.Find("Poly");
            if (poly != null) poly.transform.position = new Vector3(-1.6f, 0.25f, -4.5f);

            GameObject olly = GameObject.Find("Olly");
            if (olly != null) olly.transform.position = new Vector3(1.6f, 0.25f, -4.5f);

            GameObject arenaFloor = GameObject.Find("Environment_Root/Arena_Floor");
            if (arenaFloor != null) arenaFloor.SetActive(false);

            GameObject killZone = GameObject.Find("Environment_Root/SafetyKillZone");
            if (killZone != null)
            {
                killZone.transform.position = new Vector3(0f, -5.5f, 70f);
                var bc = killZone.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.isTrigger = true;
                    bc.size = new Vector3(220f, 4f, 280f);
                }
            }
        }

        private static Material EnsureLitMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureLitTexturedMat(string name, Texture2D tex, Color tint, Vector2 tiling)
        {
            Material mat = EnsureLitMat(name, tint);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
                mat.mainTexture = tex;
                mat.mainTextureScale = tiling;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Material EnsureUnlitSolidMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureTransparentMat(string name, Texture2D tex, Color tint, bool unlit)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = unlit
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"))
                : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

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
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void EnsureDirectory(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string curr = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = curr + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(curr, parts[i]);
                curr = next;
            }
        }
    }
}
