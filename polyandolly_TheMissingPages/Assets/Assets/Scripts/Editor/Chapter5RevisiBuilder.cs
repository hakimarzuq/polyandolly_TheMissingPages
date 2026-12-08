using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using PolyAndOlly.UI;
using PolyAndOlly.Puzzle;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using Chapter5.Ending;
using Chapter5.SurfaceVolume;
using Chapter5.VacuumFinale;

namespace Chapter5.Editor
{
    /// <summary>
    /// Membangun seluruh scene Chapter 5 Revisi (Bukit Kincir Angin Penggilingan — 3 Fase Bangun Ruang 3D)
    /// di Assets/Scenes/SC_Chapter5-Revisi.unity:
    /// - Pulau 1 (Pos Kaki Bukit Kincir Angin): Rumah Merpati Pos (Kubus: Lp = 6 × s², V = s³) — Pak Petugas Bagas -> Jembatan Kanan ke Pulau 2
    /// - Pulau 2: Bak Penampung Sekam Angin (Prisma Segitiga Siku-Siku: Lp = 2×L_alas + K_alas×tp, V = (½×a×b)×tp) — Pak Teknisi Dedi -> Jembatan Tanjakan ke Pulau 3
    /// - Pulau 3 (Puncak Bukit): Silo Penyimpanan Kincir Utama (Tabung: Lp = 2×π×r×(r+t), V = π×r²×t) — Pak Kepala Kincir Surya + Gerbang Kayu Mekanis + Sobekan Kertas Keramat
    /// </summary>
    public static class Chapter5RevisiBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_Chapter5-Revisi.unity";
        private const string Ch4TexDir = "Assets/Assets/Textures/Chapter4";
        private const string Ch4BoardTexDir = "Assets/Assets/Textures/Chapter4/Chalkboard";
        private const string BottomStripTexPath = "Assets/Resources/UI/TearawayUI/InGameHUD/hud_action_tag_cream.png";
        private const string TexDir = "Assets/Assets/Textures/Chapter5";
        private const string BlenderTexDir = "Tools/Blender/Textures";
        private const string PigeonFbxPath = "Assets/Assets/Models/Chapter5/PigeonHouse_Cube.fbx";
        private const string PosOfficeFbxPath = "Assets/Assets/Models/Chapter5/PosOffice_Building.fbx";
        private const string TentFbxPath = "Assets/Assets/Models/Chapter5/CampingTent_Prism.fbx";
        private const string MillTowerFbxPath = "Assets/Assets/Models/Chapter5/WindmillTower_Cylinder.fbx";
        private const string VacuumFbxPath = "Assets/Assets/Models/Chapter5/CardboardVacuum_Machine.fbx";
        private const string GiantTreeFbxPath = "Assets/Assets/Models/Chapter5/GiantPapercraft_Tree.fbx";
        private const string MatDir = "Assets/Assets/Materials/Chapter5Revisi";
        private const string MeshDir = "Assets/Assets/Meshes/Chapter5Revisi";

        private struct MaterialPalette
        {
            public Material hillGrass;
            public Material hillEarthRim;
            public Material skyCloudSea;
            public Material warmWood;
            public Material darkWood;
            public Material crateWood;
            public Material stonePlinth;
            public Material stoneTower;
            public Material millRoofRed;
            public Material millSailCream;
            public Material pipeMetal;
            public Material siloBodyMetal;
            public Material glassIndicator;
            public Material translucentKalkir;
            public Material grainGold;
            public Material flourSackCream;
            public Material riceHuskTan;
            public Material gearBronze;
            public Material sacredGold;
            public Material notebookPaper;
            public Material tileLine;
            public Material pencilPoly;
            public Material pencilOlly;
            public Material chalkSlate;
            public Material chalkCheck;
            public Material chalkWrong;
            public Material goldPost;
            public Material wireGuideYellow;
            public Material wireErrorRed;
            public Material keyBackspaceBg;
            public Material keyEnterBg;
            public Material keyIconWhite;
            public Material bpCube1;
            public Material bpCube2;
            public Material bpPrism1;
            public Material bpPrism2;
            public Material bpCylinder1;
            public Material bpCylinder2;
            public Material bpCylinder3;
            public Material boardRightNote;
            public Material boardBottomStrip;
            public Material pigeonCardboard;
            public Material pigeonCardboardDark;
            public Material pigeonCardboardCrease;
            public Material pigeonCorrugatedEdge;
            public Material pigeonScreenGlass;
            public Material pigeonStrawGold;
            public Material pigeonStrawWarm;
            public Material origamiWhite;
            public Material origamiWing;
            public Material origamiNeck;
            public Material origamiBeak;
            public Material origamiEye;
            public Material officerCapBlue;
            public Material tentCanvas;
            public Material tentChevron;
            public Material tentSpiral;
            public Material tentGeo;
            public Material millRedBotanical;
            public Material millSpiralOrange;
            public Material millSpiralGreen;
            public Material millAcrylicGlass;
            public Material vacP1Label;
            public Material vacBlueSwirlPanel;
        }

        [MenuItem("Tools/Chapter5/Build All Chapter 5 Revisi")]
        public static void BuildAll()
        {
            EnsureDirectory(TexDir);
            EnsureDirectory(MatDir);
            EnsureDirectory(MeshDir);

            Texture2D pencilTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ch4TexDir}/Tex_PencilCircle.png");
            Texture2D paperTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ch4TexDir}/Tex_NotebookGrid.png");
            Texture2D kraftBoardTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ch4BoardTexDir}/Tex_Board_KraftBacking.png");
            Texture2D rightNoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Ch4BoardTexDir}/Tex_Board_RightNoteCard.png");
            Texture2D bottomStripTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BottomStripTexPath);

            Texture2D bpCube1Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Cube_1.png", Chapter5SolidType.Cube, 0);
            Texture2D bpCube2Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Cube_2.png", Chapter5SolidType.Cube, 1);
            Texture2D bpPrism1Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Prism_1.png", Chapter5SolidType.TriangularPrism, 0);
            Texture2D bpPrism2Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Prism_2.png", Chapter5SolidType.TriangularPrism, 1);
            Texture2D bpCyl1Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Cylinder_1.png", Chapter5SolidType.CylinderSilo, 0);
            Texture2D bpCyl2Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Cylinder_2.png", Chapter5SolidType.CylinderSilo, 1);
            Texture2D bpCyl3Tex = EnsureBlueprintTexture($"{TexDir}/Tex_Ch5_Bp_Cylinder_3.png", Chapter5SolidType.CylinderSilo, 2);

            Texture2D kraftTex = SyncBlenderTextureToAssets("Tex_Ch5_Cardboard_Kraft.png", repeatWrap: true, alphaTransparent: false);
            Texture2D fluteTex = SyncBlenderTextureToAssets("Tex_Ch5_Cardboard_CorrugatedEdge.png", repeatWrap: true, alphaTransparent: false);
            Texture2D screenGlassTex = SyncBlenderTextureToAssets("Tex_Ch5_FrontScreenGlass.png", repeatWrap: true, alphaTransparent: true);
            Texture2D strawTex = SyncBlenderTextureToAssets("Tex_Ch5_StrawGold.png", repeatWrap: true, alphaTransparent: false);
            Texture2D tentCanvasTex = SyncBlenderTextureToAssets("Tex_Ch5_Tent_Canvas.png", repeatWrap: true, alphaTransparent: false);
            Texture2D tentChevronTex = SyncBlenderTextureToAssets("Tex_Ch5_Tent_Chevron.png", repeatWrap: true, alphaTransparent: false);
            Texture2D tentSpiralTex = SyncBlenderTextureToAssets("Tex_Ch5_Tent_PatchSpiral.png", repeatWrap: false, alphaTransparent: false);
            Texture2D tentGeoTex = SyncBlenderTextureToAssets("Tex_Ch5_Tent_PatchGeo.png", repeatWrap: false, alphaTransparent: false);
            Texture2D millRedBotTex = SyncBlenderTextureToAssets("Tex_Ch5_Mill_RedBotanical.png", repeatWrap: true, alphaTransparent: false);
            Texture2D millSpiralOTex = SyncBlenderTextureToAssets("Tex_Ch5_Mill_SpiralOrange.png", repeatWrap: false, alphaTransparent: false);
            Texture2D millSpiralGTex = SyncBlenderTextureToAssets("Tex_Ch5_Mill_SpiralGreen.png", repeatWrap: false, alphaTransparent: false);
            Texture2D vacP1LabelTex = SyncBlenderTextureToAssets("Tex_Ch5_Vac_P1Label.png", repeatWrap: false, alphaTransparent: false);
            Texture2D vacBlueSwirlTex = SyncBlenderTextureToAssets("Tex_Ch5_Vac_BlueSwirlPanel.png", repeatWrap: false, alphaTransparent: false);
            ConfigureModelFbxImport(PigeonFbxPath);
            ConfigureModelFbxImport(PosOfficeFbxPath);
            ConfigureModelFbxImport(TentFbxPath);
            ConfigureModelFbxImport(MillTowerFbxPath);
            ConfigureModelFbxImport(VacuumFbxPath, keepGenericRig: true);
            ConfigureModelFbxImport(GiantTreeFbxPath);

            MaterialPalette mats = BuildMaterials(
                pencilTex,
                paperTex,
                kraftBoardTex,
                rightNoteTex,
                bottomStripTex,
                bpCube1Tex, bpCube2Tex,
                bpPrism1Tex, bpPrism2Tex,
                bpCyl1Tex, bpCyl2Tex, bpCyl3Tex,
                kraftTex, fluteTex, screenGlassTex, strawTex,
                tentCanvasTex, tentChevronTex, tentSpiralTex, tentGeoTex,
                millRedBotTex, millSpiralOTex, millSpiralGTex,
                vacP1LabelTex, vacBlueSwirlTex);

            BuildScene(mats);
        }

        private static MaterialPalette BuildMaterials(
            Texture2D pencilTex,
            Texture2D paperTex,
            Texture2D kraftBoardTex,
            Texture2D rightNoteTex,
            Texture2D bottomStripTex,
            Texture2D bpCube1Tex, Texture2D bpCube2Tex,
            Texture2D bpPrism1Tex, Texture2D bpPrism2Tex,
            Texture2D bpCyl1Tex, Texture2D bpCyl2Tex, Texture2D bpCyl3Tex,
            Texture2D kraftTex, Texture2D fluteTex, Texture2D screenGlassTex, Texture2D strawTex,
            Texture2D tentCanvasTex, Texture2D tentChevronTex, Texture2D tentSpiralTex, Texture2D tentGeoTex,
            Texture2D millRedBotTex, Texture2D millSpiralOTex, Texture2D millSpiralGTex,
            Texture2D vacP1LabelTex, Texture2D vacBlueSwirlTex)
        {
            MaterialPalette p = new MaterialPalette
            {
                hillGrass = EnsureLitMat("Mat_Ch5_HillGrass", new Color(0.32f, 0.68f, 0.28f)),
                hillEarthRim = EnsureLitMat("Mat_Ch5_HillEarthRim", new Color(0.48f, 0.34f, 0.21f)),
                skyCloudSea = EnsureLitMat("Mat_Ch5_SkyCloudSea", new Color(0.20f, 0.62f, 0.86f)),
                warmWood = EnsureLitMat("Mat_Ch5_WarmWood", new Color(0.66f, 0.44f, 0.24f)),
                darkWood = EnsureLitMat("Mat_Ch5_DarkWood", new Color(0.36f, 0.22f, 0.12f)),
                crateWood = EnsureLitMat("Mat_Ch5_CrateWood", new Color(0.78f, 0.56f, 0.30f)),
                stonePlinth = EnsureLitMat("Mat_Ch5_StonePlinth", new Color(0.68f, 0.70f, 0.73f)),
                stoneTower = EnsureLitMat("Mat_Ch5_StoneTower", new Color(0.84f, 0.81f, 0.74f)),
                millRoofRed = EnsureLitMat("Mat_Ch5_MillRoofRed", new Color(0.76f, 0.24f, 0.18f)),
                millSailCream = EnsureLitMat("Mat_Ch5_MillSailCream", new Color(0.96f, 0.93f, 0.84f)),
                pipeMetal = EnsureLitMat("Mat_Ch5_PipeMetal", new Color(0.46f, 0.52f, 0.58f)),
                siloBodyMetal = EnsureLitMat("Mat_Ch5_SiloBodyMetal", new Color(0.78f, 0.80f, 0.84f)),
                glassIndicator = EnsureTransparentMat("Mat_Ch5_GlassIndicator", null, new Color(0.72f, 0.92f, 1.0f, 0.34f), false),
                translucentKalkir = EnsureTransparentMat("Mat_Ch5_TranslucentKalkir", null, new Color(0.96f, 0.95f, 0.88f, 0.38f), false),
                grainGold = EnsureLitMat("Mat_Ch5_GrainGold", new Color(0.95f, 0.76f, 0.20f)),
                flourSackCream = EnsureLitMat("Mat_Ch5_FlourSackCream", new Color(0.94f, 0.90f, 0.78f)),
                riceHuskTan = EnsureLitMat("Mat_Ch5_RiceHuskTan", new Color(0.82f, 0.64f, 0.32f)),
                gearBronze = EnsureLitMat("Mat_Ch5_GearBronze", new Color(0.74f, 0.54f, 0.22f)),
                sacredGold = EnsureUnlitSolidMat("Mat_Ch5_SacredGold", new Color(1.0f, 0.88f, 0.28f)),
                notebookPaper = EnsureLitTexturedMat("Mat_Ch5_NotebookPaper", paperTex, Color.white, new Vector2(5f, 4f)),
                tileLine = EnsureLitMat("Mat_Ch5_TileLine", new Color(0.35f, 0.50f, 0.66f)),
                pencilPoly = EnsureTransparentMat("Mat_Ch5_PencilCircle_Poly", pencilTex, new Color(0.98f, 0.20f, 0.56f, 1f), true),
                pencilOlly = EnsureTransparentMat("Mat_Ch5_PencilCircle_Olly", pencilTex, new Color(0.08f, 0.78f, 1.0f, 1f), true),
                chalkSlate = kraftBoardTex != null
                    ? EnsureLitTexturedMat("Mat_Ch5_ChalkSlate", kraftBoardTex, Color.white, new Vector2(3f, 2f))
                    : EnsureLitMat("Mat_Ch5_ChalkSlate", new Color(0.66f, 0.49f, 0.34f)),
                chalkCheck = EnsureUnlitSolidMat("Mat_Ch5_ChalkCheck", new Color(0.14f, 0.76f, 0.28f)),
                chalkWrong = EnsureUnlitSolidMat("Mat_Ch5_ChalkWrong", new Color(0.86f, 0.18f, 0.18f)),
                goldPost = EnsureLitMat("Mat_Ch5_GoldPost", new Color(0.96f, 0.78f, 0.24f)),
                wireGuideYellow = EnsureUnlitSolidMat("Mat_Ch5_WireGuideYellow", new Color(1.0f, 0.88f, 0.22f)),
                wireErrorRed = EnsureUnlitSolidMat("Mat_Ch5_WireErrorRed", new Color(0.98f, 0.24f, 0.20f)),
                keyBackspaceBg = EnsureUnlitSolidMat("Mat_Ch5_KeyBackspaceBg", new Color(0.86f, 0.24f, 0.22f)),
                keyEnterBg = EnsureUnlitSolidMat("Mat_Ch5_KeyEnterBg", new Color(0.14f, 0.62f, 0.28f)),
                keyIconWhite = EnsureUnlitSolidMat("Mat_Ch5_KeyIconWhite", Color.white),
                bpCube1 = EnsureTransparentMat("Mat_Ch5_Bp_Cube1", bpCube1Tex, Color.white, true),
                bpCube2 = EnsureTransparentMat("Mat_Ch5_Bp_Cube2", bpCube2Tex, Color.white, true),
                bpPrism1 = EnsureTransparentMat("Mat_Ch5_Bp_Prism1", bpPrism1Tex, Color.white, true),
                bpPrism2 = EnsureTransparentMat("Mat_Ch5_Bp_Prism2", bpPrism2Tex, Color.white, true),
                bpCylinder1 = EnsureTransparentMat("Mat_Ch5_Bp_Cylinder1", bpCyl1Tex, Color.white, true),
                bpCylinder2 = EnsureTransparentMat("Mat_Ch5_Bp_Cylinder2", bpCyl2Tex, Color.white, true),
                bpCylinder3 = EnsureTransparentMat("Mat_Ch5_Bp_Cylinder3", bpCyl3Tex, Color.white, true),
                boardRightNote = EnsureTransparentMat("Mat_Ch5_Board_RightNoteCard", rightNoteTex, Color.white, true),
                boardBottomStrip = EnsureTransparentMat("Mat_Ch5_Board_BottomStrip", bottomStripTex, Color.white, true),
                pigeonCardboard = EnsureLitTexturedMat("Mat_Ch5_Pigeon_Cardboard", kraftTex, new Color(0.98f, 0.96f, 0.92f), new Vector2(1.5f, 1.5f), 0.14f),
                pigeonCardboardDark = EnsureLitTexturedMat("Mat_Ch5_Pigeon_CardboardDark", kraftTex, new Color(0.76f, 0.69f, 0.60f), new Vector2(1.5f, 1.5f), 0.12f),
                pigeonCardboardCrease = EnsureLitMat("Mat_Ch5_Pigeon_CardboardCrease", new Color(0.38f, 0.25f, 0.12f)),
                pigeonCorrugatedEdge = EnsureLitTexturedMat("Mat_Ch5_Pigeon_CorrugatedEdge", fluteTex, Color.white, new Vector2(3.5f, 1.0f), 0.10f),
                pigeonScreenGlass = EnsureTransparentMat("Mat_Ch5_Pigeon_FrontScreenGlass", screenGlassTex, new Color(0.92f, 0.97f, 1.0f, 1.0f), false),
                pigeonStrawGold = EnsureLitTexturedMat("Mat_Ch5_Pigeon_StrawGold", strawTex, Color.white, new Vector2(2.0f, 2.0f), 0.18f),
                pigeonStrawWarm = EnsureLitTexturedMat("Mat_Ch5_Pigeon_StrawWarm", strawTex, new Color(0.86f, 0.80f, 0.72f), new Vector2(2.0f, 2.0f), 0.15f),
                origamiWhite = EnsureLitMat("Mat_Ch5_Origami_PigeonWhite", new Color(0.91f, 0.92f, 0.94f)),
                origamiWing = EnsureLitMat("Mat_Ch5_Origami_PigeonWingGrey", new Color(0.56f, 0.60f, 0.68f)),
                origamiNeck = EnsureLitMat("Mat_Ch5_Origami_PigeonNeck", new Color(0.68f, 0.65f, 0.78f)),
                origamiBeak = EnsureLitMat("Mat_Ch5_Origami_PigeonBeak", new Color(0.94f, 0.52f, 0.16f)),
                origamiEye = EnsureLitMat("Mat_Ch5_Origami_PigeonEye", new Color(0.06f, 0.06f, 0.08f)),
                officerCapBlue = EnsureLitMat("Mat_Ch5_OfficerCapBlue", new Color(0.24f, 0.34f, 0.50f)),
                tentCanvas = EnsureLitTexturedMat("Mat_Ch5_Tent_CanvasKraft", tentCanvasTex, Color.white, Vector2.one, 0.08f),
                tentChevron = EnsureLitTexturedMat("Mat_Ch5_Tent_Chevron", tentChevronTex, Color.white, Vector2.one, 0.10f),
                tentSpiral = EnsureLitTexturedMat("Mat_Ch5_Tent_PatchSpiral", tentSpiralTex, Color.white, Vector2.one, 0.10f),
                tentGeo = EnsureLitTexturedMat("Mat_Ch5_Tent_PatchGeo", tentGeoTex, Color.white, Vector2.one, 0.10f),
                millRedBotanical = EnsureLitTexturedMat("Mat_Ch5_Mill_RedBotanical", millRedBotTex, Color.white, Vector2.one, 0.10f),
                millSpiralOrange = EnsureLitTexturedMat("Mat_Ch5_Mill_SpiralOrange", millSpiralOTex, Color.white, Vector2.one, 0.10f),
                millSpiralGreen = EnsureLitTexturedMat("Mat_Ch5_Mill_SpiralGreen", millSpiralGTex, Color.white, Vector2.one, 0.10f),
                millAcrylicGlass = EnsureTransparentMat("Mat_Ch5_Mill_AcrylicGlass", null, new Color(0.76f, 0.90f, 0.96f, 0.20f), false),
                vacP1Label = EnsureLitTexturedMat("Mat_Ch5_Vac_P1Label", vacP1LabelTex, Color.white, Vector2.one, 0.08f),
                vacBlueSwirlPanel = EnsureLitTexturedMat("Mat_Ch5_Vac_BlueSwirlPanel", vacBlueSwirlTex, Color.white, Vector2.one, 0.10f),
            };

            AssetDatabase.SaveAssets();
            return p;
        }

        private static void BuildScene(MaterialPalette mats)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetupAtmosphere();
            CleanupPreviousBuild();
            ConfigureCoreTemplateObjects();

            GameObject worldRoot = new GameObject("Chapter5_World_Root");
            GameObject managersRoot = new GameObject("Chapter5_Managers");

            // Lautan/Danau bawah lembah Bukit Kincir Angin (mencakup 3 pulau berjejer horizontal +X)
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "Valley_WaterPlane";
            water.transform.SetParent(worldRoot.transform, false);
            water.transform.position = new Vector3(67f, -3.2f, 24f);
            water.transform.localScale = new Vector3(380f, 0.5f, 260f);
            water.GetComponent<Renderer>().sharedMaterial = mats.skyCloudSea;
            Object.DestroyImmediate(water.GetComponent<Collider>());

            // Latar Bukit Kincir Angin di kejauhan (memberi suasana kaki bukit kincir di belakang 3 pulau berjejer)
            BuildFoothillWindmillBackground(worldRoot.transform, mats);

            // 3 Pulau Chapter 5 Revisi berjejer lurus ke kanan (+X, z = 14):
            // - Pulau 1 (Pos Kaki Bukit): Rumah Merpati Kubus di (0, 0, 14)
            // - Pulau 2 (Lereng Berangin): Tenda Kemah Prisma di (64, 0, 14)
            // - Pulau 3 (Puncak Bukit): Menara Kincir Tabung + Gerbang Mekanis + Sobekan Kertas Keramat di (131, p3Y, 14)
            const float p3Y = 2.4f;
            CreateIslandPlatform(worldRoot.transform, "Island_1_Kubus", new Vector3(0f, -0.5f, 14f), new Vector3(50f, 1f, 44f), mats);
            BuildFoothillIslandFences(worldRoot.transform, new Vector3(0f, 0f, 14f), 24.4f, 21.4f, mats);
            BuildIsland1PosOffice(worldRoot.transform, new Vector3(-1.5f, 0f, 26.5f));
            CreateIslandPlatform(worldRoot.transform, "Island_2_Prisma", new Vector3(64f, -0.5f, 14f), new Vector3(50f, 1f, 44f), mats);
            // Pulau 3 diperluas ke utara (+Z hingga z=54, tepi barat tetap x=103 rapat dengan Bridge_2to3_Ascending!)
            CreateIslandPlatform(worldRoot.transform, "Island_3_TabungSilo", new Vector3(132f, p3Y - 0.5f, 20f), new Vector3(58f, 1f, 68f), mats);

            // Jembatan Kayu Permanen Terbuka di SISI KANAN Pulau 1 (+X) -> Pulau 2 (x = 25 -> 39)
            Chapter5FoldingBridge bridge1To2 = BuildFoldingDrawbridge(
                worldRoot.transform,
                "Bridge_1to2_Folding",
                new Vector3(25.0f, 0f, 14.0f),
                lengthZ: 14.0f,
                openPitchDeg: 0f,
                mats: mats,
                yawDeg: 90f,
                alwaysOpen: true);

            // Jembatan Menanjak Permanen Terbuka di SISI KANAN Pulau 2 (+X, x = 89, y = 0) -> Pulau 3 (x = 103, y = 2.4)
            float rampLen = Mathf.Sqrt(14.0f * 14.0f + p3Y * p3Y);
            float rampPitch = -Mathf.Atan2(p3Y, 14.0f) * Mathf.Rad2Deg;
            Chapter5FoldingBridge bridge2To3 = BuildFoldingDrawbridge(
                worldRoot.transform,
                "Bridge_2to3_Ascending",
                new Vector3(89.0f, 0f, 14.0f),
                lengthZ: rampLen,
                openPitchDeg: rampPitch,
                mats: mats,
                yawDeg: 90f,
                alwaysOpen: true);

            // 3 Checkpoints
            SimpleCheckpoint cp1 = SetupCheckpoint("Checkpoint_0_Start", new Vector3(0f, 0f, -2.5f), new Vector3(-1.6f, 0.25f, -2.5f), new Vector3(1.6f, 0.25f, -2.5f), 0, true);
            SimpleCheckpoint cp2 = SetupCheckpoint("Checkpoint_1_Phase2", new Vector3(44.0f, 0f, 14.0f), new Vector3(43.5f, 0.25f, 12.2f), new Vector3(43.5f, 0.25f, 15.8f), 1, false);
            SimpleCheckpoint cp3 = SetupCheckpoint("Checkpoint_2_Phase3", new Vector3(108.0f, p3Y, 14.0f), new Vector3(108.0f, p3Y + 0.25f, 12.2f), new Vector3(108.0f, p3Y + 0.25f, 15.8f), 2, false);

            // 3 NPC Penjaga Pulau (bersih untuk pemain)
            GameObject npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/Npc/TutorialNpc.prefab");

            TutorialNpc npc1 = SetupIslandNpc(
                "NPC_Bagas_1",
                new Vector3(-5.0f, 0f, 16.5f),
                npcPrefab,
                mats,
                "Pak Petugas Bagas",
                new[]
                {
                    "Selamat datang di Pos Kaki Bukit Kincir Angin, Poly dan Olly! Sebelum mendaki ke puncak mengejar Sobekan Kertas Keramat, kita perlu mengirim kabar ke warga desa memakai merpati pos.",
                    "Rumah Merpati Kubus di samping belum dirakit! Cek patok panjang rusuk (s) di balik platform kayu, lalu hitung luas permukaan seluruh sisi kubus:\n\nLp = 6 × s²\nKetik jawabannya di kertas keypad lalu injak ENTER.",
                    "Setelah dinding rumah merpati terlipat tegak dan kaca depannya terpasang, hitung volume ruang di dalamnya agar kita bisa menyiapkan sarang jerami dan menerbangkan merpati pos:\n\nV = s³"
                },
                isOfficer: true);

            TutorialNpc npc2 = SetupIslandNpc(
                "NPC_Dedi_2",
                new Vector3(58.0f, 0f, 17.5f),
                npcPrefab,
                mats,
                "Pak Penjelajah Dedi",
                new[]
                {
                    "Selamat datang di Lereng Berangin, Poly dan Olly! Angin di atas sini kencang sekali, kita harus mendirikan Tenda Kemah Penjelajah berbentuk Prisma Segitiga sebelum naik ke puncak!",
                    "Pertama, cek patok alas segitiga (a), tiang tinggi segitiga (ta), dan patok panjang tenda (tp) di sekeliling tapak. Hitung volume ruang tenda untuk merakit kerangka kayu dan menata semua perbekalan:\n\nV = (½ × a × ta) × tp",
                    "Setelah kerangka berdiri, lihat juga pita ukur sisi miring atap (s). Hitung total luas kain terpal yang membungkus tenda agar tenda aman dari angin kencang:\n\nLp = (2 × L alas) + (K alas × tp)"
                },
                isOfficer: false);

            TutorialNpc npc3 = SetupIslandNpc(
                "NPC_Surya_3",
                new Vector3(124.8f, p3Y, 9.5f),
                npcPrefab,
                mats,
                "Pak Kepala Kincir Surya",
                GetPhase3NpcDialoguePages(),
                isOfficer: false);

            // Bangun 3 Pulau Fase Chapter 5 Revisi
            var phases = new List<Chapter5PhaseInstance>();

            // --- FASE 1 (PULAU 1): RUMAH MERPATI POS KUBUS (MODEL BLENDER PAPERCRAFT + KACA SEMI-TRANSPARAN + MERPATI ORIGAMI) ---
            ChalkboardController board1 = BuildBlueprintChalkboard(
                worldRoot.transform,
                "Chalkboard_Phase1",
                new Vector3(-10.5f, 0f, 17.8f),
                mats,
                mats.bpCube1,
                mats.bpCube2);
            PaperNumberGrid grid1 = BuildKeypadPaperGrid(worldRoot.transform, "PaperGrid_Phase1", new Vector3(-10.5f, 0.03f, 10.6f), mats);
            Chapter5SolidPlot plot1 = BuildPigeonHouseCubePlot(worldRoot.transform, "Plot_Phase1_Cube", new Vector3(7.5f, 0f, 13.8f), mats);
            phases.Add(CreatePhaseInstance(
                managersRoot.transform, 0, "Rumah Merpati Pos", "Pak Petugas Bagas",
                Chapter5SolidType.Cube, npc1, grid1, board1, plot1, bridge1To2));

            // --- FASE 2 (PULAU 2): TENDA KEMAH PENJELAJAH PRISMA SEGITIGA (VOLUME DULU -> LUAS PERMUKAAN) ---
            ChalkboardController board2 = BuildBlueprintChalkboard(
                worldRoot.transform,
                "Chalkboard_Phase2",
                new Vector3(51.5f, 0f, 18.8f),
                mats,
                mats.bpPrism1,
                mats.bpPrism2);
            PaperNumberGrid grid2 = BuildKeypadPaperGrid(worldRoot.transform, "PaperGrid_Phase2", new Vector3(51.5f, 0.03f, 12.0f), mats);
            Chapter5SolidPlot plot2 = BuildCampingTentPrismPlot(worldRoot.transform, "Plot_Phase2_Prism", new Vector3(71.5f, 0f, 14.5f), mats);
            phases.Add(CreatePhaseInstance(
                managersRoot.transform, 1, "Tenda Kemah Penjelajah", "Pak Penjelajah Dedi",
                Chapter5SolidType.TriangularPrism, npc2, grid2, board2, plot2, bridge2To3));

            // --- FASE 3 (PULAU 3 KLIMAKS): MENARA KINCIR TABUNG + BALING PERSEGI PANJANG + KABEL DAYA + MESIN VACUUM CO-OP + POHON RAKSASA ---
            ChalkboardController board3 = BuildBlueprintChalkboard(
                worldRoot.transform,
                "Chalkboard_Phase3",
                new Vector3(118.5f, p3Y, 10.8f),
                mats,
                mats.bpCylinder1,
                mats.bpCylinder2);
            ConfigureBlueprintMaterialQueue(mats.bpCylinder3);
            board3.SetBlueprintStage3Material(mats.bpCylinder3);
            PaperNumberGrid grid3 = BuildKeypadPaperGrid(worldRoot.transform, "PaperGrid_Phase3", new Vector3(118.5f, p3Y + 0.03f, 4.0f), mats);
            Vector3 windmillWorldPos = new Vector3(138.5f, p3Y, 7.5f);
            Chapter5SolidPlot plot3 = BuildWindmillTowerCylinderPlot(worldRoot.transform, "Plot_Phase3_CylinderSilo", windmillWorldPos, mats);

            BuildVacuumAndGiantTreeFinale(
                worldRoot.transform,
                windmillWorldPos,
                p3Y,
                mats,
                out Chapter5VacuumPowerCable vacuumCable,
                out Chapter5VacuumController vacuumCtrl,
                out TheMissingPagesItem sacredPageItem,
                out VictoryEndingManager endingMgr);

            phases.Add(CreatePhaseInstance(
                managersRoot.transform, 2, "Menara Kincir Utama", "Pak Kepala Kincir Surya",
                Chapter5SolidType.CylinderSilo, npc3, grid3, board3, plot3, null));

            var controller = GetOrAddComponent<Chapter5PhaseController>(managersRoot);
            controller.ConfigureController(
                phases,
                cp1, cp2, cp3,
                bridge1To2, bridge2To3,
                null,
                sacredPageItem,
                endingMgr,
                vacuumCable,
                vacuumCtrl);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green>[Chapter5RevisiBuilder]</color> BERHASIL membangun Chapter 5 Revisi (3 Fase Berjejer + Klimaks Co-op Mesin Vacuum Kardus & Pohon Raksasa Kertas Ajaib)!");
        }

        private static Chapter5PhaseInstance CreatePhaseInstance(
            Transform parent,
            int index,
            string title,
            string npcName,
            Chapter5SolidType solidType,
            TutorialNpc npc,
            PaperNumberGrid grid,
            ChalkboardController board,
            Chapter5SolidPlot plot,
            Chapter5FoldingBridge exitBridge)
        {
            GameObject go = new GameObject($"Phase_{index + 1}_Manager");
            go.transform.SetParent(parent, false);
            var inst = go.AddComponent<Chapter5PhaseInstance>();
            inst.ConfigurePhase(index, title, npcName, solidType, npc, grid, board, plot, exitBridge);
            board.SetBlueprintHiddenLockedDisplay(title, $"Bicara dengan {npcName} terlebih dulu!");
            return inst;
        }

        // =====================================================================
        // PLOT FASE 1: RUMAH MERPATI POS KUBUS (BLENDER PAPERCRAFT FBX)
        // =====================================================================
        private static Chapter5SolidPlot BuildPigeonHouseCubePlot(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PigeonFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Rumah Merpati tidak ditemukan di {PigeonFbxPath}!");
                return root.AddComponent<Chapter5SolidPlot>();
            }

            GameObject modelPivot = new GameObject("PigeonHouse_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 196f, 0f);
            modelPivot.transform.localScale = Vector3.one * 1.18f;

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "PigeonHouse_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Pigeon_Cardboard", mats.pigeonCardboard },
                { "Mat_Pigeon_CardboardDark", mats.pigeonCardboardDark },
                { "Mat_Pigeon_CardboardCrease", mats.pigeonCardboardCrease },
                { "Mat_Pigeon_CorrugatedEdge", mats.pigeonCorrugatedEdge },
                { "Mat_Pigeon_FrontScreenGlass", mats.pigeonScreenGlass },
                { "Mat_Pigeon_StrawGold", mats.pigeonStrawGold },
                { "Mat_Pigeon_StrawWarm", mats.pigeonStrawWarm },
                { "Mat_Origami_PigeonWhite", mats.origamiWhite },
                { "Mat_Origami_PigeonWingGrey", mats.origamiWing },
                { "Mat_Origami_PigeonNeck", mats.origamiNeck },
                { "Mat_Origami_PigeonBeak", mats.origamiBeak },
                { "Mat_Origami_PigeonEye", mats.origamiEye },
                { "Mat_Pigeon_WireGuideYellow", mats.wireGuideYellow },
            };
            MapBlenderMaterials(fbxGo.transform, matMap);

            // Collider tapak platform kardus selalu aktif agar pemain bisa memutari platform
            GameObject deckColGo = new GameObject("PigeonPlatform_Collider");
            deckColGo.transform.SetParent(root.transform, false);
            deckColGo.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            deckColGo.AddComponent<BoxCollider>().size = new Vector3(4.9f, 0.22f, 4.9f);

            // Collider dinding kubus aktif begitu Rumah Merpati terbentuk
            GameObject shellColGo = new GameObject("PigeonCubeShell_Collider");
            shellColGo.transform.SetParent(modelPivot.transform, false);
            shellColGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            BoxCollider shellCol = shellColGo.AddComponent<BoxCollider>();
            shellCol.size = new Vector3(3.24f, 3.24f, 3.24f);

            Transform wireT = FindDeepChild(fbxGo.transform, "Wireframe_DashedOutline");
            var wireRenderers = new List<Renderer>();
            if (wireT != null) wireRenderers.AddRange(wireT.GetComponentsInChildren<Renderer>(true));

            Transform bottomPanel = FindDeepChild(fbxGo.transform, "Pivot_Wall_Bottom");
            var wallPanels = new List<FoldingPanelSpec>
            {
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Wall_Back"),  unfoldedLocalEuler = new Vector3(90f, 0f, 0f) },
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Wall_Left"),  unfoldedLocalEuler = new Vector3(0f, -90f, 0f) },
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Wall_Right"), unfoldedLocalEuler = new Vector3(0f, 90f, 0f) },
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Wall_Front"), unfoldedLocalEuler = new Vector3(-90f, 0f, 0f) },
            };
            var topFlaps = new List<FoldingPanelSpec>
            {
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Top_Flap_Left"),  unfoldedLocalEuler = new Vector3(0f, -118f, 0f) },
                new FoldingPanelSpec { pivot = FindDeepChild(fbxGo.transform, "Pivot_Top_Flap_Right"), unfoldedLocalEuler = new Vector3(0f, 118f, 0f) },
            };

            Transform interiorCubby = FindDeepChild(fbxGo.transform, "Interior_CubbyGrid_3x3");
            var nests = CollectNamedChildren(fbxGo.transform, "StrawNest_");
            var nestPigeons = CollectNamedChildren(fbxGo.transform, "Pigeon_Nest_");
            var roofPigeons = CollectNamedChildren(fbxGo.transform, "Pigeon_Roof_");
            var flyPigeons = CollectNamedChildren(fbxGo.transform, "Pigeon_Flying_");

            // 1 Patok Ukuran Rusuk s = ... m di pojok luar belakang-kanan platform (tidak terlihat langsung dari kertas keypad)
            List<TextMeshPro> stakeS = CreateFieldStake(
                root.transform,
                "Stake_Rusuk_S",
                new Vector3(2.65f, 0f, 3.65f),
                yawDeg: 162f,
                mats: mats,
                doubleSided: false);

            var plot = root.AddComponent<Chapter5SolidPlot>();
            plot.ConfigurePigeonCubePapercraft(
                wireT != null ? wireT.gameObject : null,
                bottomPanel,
                wallPanels,
                topFlaps,
                shellCol,
                interiorCubby != null ? interiorCubby.gameObject : null,
                nests,
                nestPigeons,
                roofPigeons,
                flyPigeons,
                wireRenderers,
                mats.wireGuideYellow,
                mats.wireErrorRed);
            plot.ConfigureStakeSlots(stakeS);
            plot.ResetToInitialWireframeState();
            plot.ApplyCubeStakeLabels(4);
            return plot;
        }

        // =====================================================================
        // PLOT FASE 2: TENDA KEMAH PENJELAJAH PRISMA SEGITIGA (BLENDER PAPERCRAFT FBX)
        // =====================================================================
        private static Chapter5SolidPlot BuildCampingTentPrismPlot(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Tapak area tanah datar tempat mendirikan tenda
            CreateBox(root.transform, "Tent_GroundPad", new Vector3(0f, 0.04f, 0f), new Vector3(5.9f, 0.08f, 6.4f), mats.hillEarthRim, true);

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TentFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Tenda Kemah tidak ditemukan di {TentFbxPath}!");
                return root.AddComponent<Chapter5SolidPlot>();
            }

            GameObject modelPivot = new GameObject("CampingTent_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 218f, 0f);
            modelPivot.transform.localScale = Vector3.one * 1.15f;

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "CampingTent_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Tent_Cardboard", mats.pigeonCardboard },
                { "Mat_Tent_CardboardDark", mats.pigeonCardboardDark },
                { "Mat_Tent_CorrugatedEdge", mats.pigeonCorrugatedEdge },
                { "Mat_Tent_CanvasKraft", mats.tentCanvas },
                { "Mat_Tent_InteriorShadow", EnsureMatteSolidMat("Mat_Ch5_Tent_InteriorShadow", "#1E1915") },
                { "Mat_Tent_Chevron", mats.tentChevron },
                { "Mat_Tent_SleepingMatGreen", EnsureMatteSolidMat("Mat_Ch5_Tent_GreenMat", "#2E6A4C") },
                { "Mat_Tent_SleepingMatOrange", EnsureMatteSolidMat("Mat_Ch5_Tent_OrangeMat", "#E07834") },
                { "Mat_Tent_LanternYellow", EnsureLitMat("Mat_Ch5_Tent_LanternYellow", new Color(0.96f, 0.78f, 0.18f)) },
                { "Mat_Tent_LanternTrim", EnsureMatteSolidMat("Mat_Ch5_Tent_LanternTrim", "#A87620") },
                { "Mat_Tent_ChestBrown", EnsureMatteSolidMat("Mat_Ch5_Tent_ChestBrown", "#8B5C3A") },
                { "Mat_Tent_ChestDark", EnsureMatteSolidMat("Mat_Ch5_Tent_ChestDark", "#5D3B23") },
                { "Mat_Tent_MapPaperTan", EnsureMatteSolidMat("Mat_Ch5_Tent_MapTan", "#AE8C5E") },
                { "Mat_Tent_FlagRed", EnsureMatteSolidMat("Mat_Ch5_Tent_FlagRed", "#C83B33") },
                { "Mat_Tent_PatchRed", EnsureMatteSolidMat("Mat_Ch5_Tent_PatchRed", "#CE4038") },
                { "Mat_Tent_PatchBlue", EnsureMatteSolidMat("Mat_Ch5_Tent_PatchBlue", "#2E75B6") },
                { "Mat_Tent_PatchSpiral", mats.tentSpiral },
                { "Mat_Tent_PatchGeo", mats.tentGeo },
                { "Mat_Tent_WireGuideYellow", mats.wireGuideYellow },
            };
            MapBlenderMaterials(fbxGo.transform, matMap);

            // Collider bodi tenda aktif setelah Tahap 1 (kerangka + isi) selesai dibangun
            GameObject bodyColGo = new GameObject("CampingTent_BodyCollider");
            bodyColGo.transform.SetParent(modelPivot.transform, false);
            bodyColGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            BoxCollider bodyCol = bodyColGo.AddComponent<BoxCollider>();
            bodyCol.size = new Vector3(3.65f, 2.75f, 4.45f);

            Transform wireT = FindDeepChild(fbxGo.transform, "Wireframe_DashedOutline");
            var wireRenderers = new List<Renderer>();
            if (wireT != null) wireRenderers.AddRange(wireT.GetComponentsInChildren<Renderer>(true));

            Transform floorDeck = FindDeepChild(fbxGo.transform, "Tent_FloorDeck");
            Transform skeletonRoot = FindDeepChild(fbxGo.transform, "Tent_FrameSkeleton_Root");
            var framePieces = new List<Transform>();
            if (skeletonRoot != null)
            {
                for (int i = 0; i < skeletonRoot.childCount; i++)
                {
                    Transform ch = skeletonRoot.GetChild(i);
                    if (ch != floorDeck) framePieces.Add(ch);
                }
            }

            Transform suppliesRoot = FindDeepChild(fbxGo.transform, "Tent_Interior_Supplies");
            var suppliesList = new List<Transform>();
            if (suppliesRoot != null)
            {
                for (int i = 0; i < suppliesRoot.childCount; i++)
                {
                    suppliesList.Add(suppliesRoot.GetChild(i));
                }
            }

            Transform canvasMeshRoot = FindDeepChild(fbxGo.transform, "Tent_Canvas_MeshRoot");
            var pegsList = CollectNamedChildren(fbxGo.transform, "Tent_CornerPeg_");
            var flagsList = new List<Transform>();
            Transform flagF = FindDeepChild(fbxGo.transform, "Tent_Flag_Front");
            Transform flagB = FindDeepChild(fbxGo.transform, "Tent_Flag_Back");
            if (flagF != null) flagsList.Add(flagF);
            if (flagB != null) flagsList.Add(flagB);

            // 4 Penanda Ukuran Lapangan Co-op:
            // Depan: Alas segitiga (a), Tiang tinggi segitiga vertikal (t△), Pita ukur rusuk miring atap (s)
            // Samping/Belakang: Panjang tenda / tinggi prisma (tp)
            List<TextMeshPro> stakeA = CreateFieldStake(root.transform, "Stake_Alas_A", new Vector3(-2.35f, 0f, -3.55f), 28f, mats, false);
            List<TextMeshPro> stakeT = CreateFieldStake(root.transform, "Stake_TinggiSegitiga_T", new Vector3(-3.85f, 0.55f, -1.55f), 42f, mats, false);
            List<TextMeshPro> stakeS = CreateFieldStake(root.transform, "Stake_SisiMiring_S", new Vector3(0.85f, 0.72f, -3.35f), -18f, mats, false);
            List<TextMeshPro> stakeTp = CreateFieldStake(root.transform, "Stake_PanjangTenda_Tp", new Vector3(3.45f, 0f, 3.15f), 148f, mats, false);

            var plot = root.AddComponent<Chapter5SolidPlot>();
            plot.ConfigureTentPrismPapercraft(
                wireT != null ? wireT.gameObject : null,
                floorDeck,
                framePieces,
                suppliesList,
                canvasMeshRoot,
                pegsList,
                flagsList,
                bodyCol,
                wireRenderers,
                mats.wireGuideYellow,
                mats.wireErrorRed);
            plot.ConfigureStakeSlots(stakeA, stakeT, stakeS, stakeTp);
            plot.ResetToInitialWireframeState();
            plot.ApplyPrismStakeLabels(6, 4, 5, 5);
            return plot;
        }

        // =====================================================================
        // PLOT FASE 3: MENARA KINCIR ANGIN UTAMA TABUNG (BLENDER PAPERCRAFT FBX)
        // =====================================================================
        private static Chapter5SolidPlot BuildWindmillTowerCylinderPlot(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MillTowerFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Menara Kincir Utama tidak ditemukan di {MillTowerFbxPath}!");
                return root.AddComponent<Chapter5SolidPlot>();
            }

            GameObject modelPivot = new GameObject("WindmillTower_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 188f, 0f);
            modelPivot.transform.localScale = Vector3.one * 1.28f;

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "WindmillTower_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = fbxPrefab.transform.localRotation;

            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Mill_Cardboard", mats.pigeonCardboard },
                { "Mat_Mill_CardboardDark", mats.pigeonCardboardDark },
                { "Mat_Mill_CorrugatedEdge", mats.pigeonCorrugatedEdge },
                { "Mat_Mill_WoodScaffold", mats.warmWood },
                { "Mat_Mill_AcrylicGlass", mats.millAcrylicGlass },
                { "Mat_Mill_ChainMetal", EnsureMatteSolidMat("Mat_Ch5_Mill_ChainMetal", "#4D3B2C") },
                { "Mat_Mill_Chevron", mats.tentChevron },
                { "Mat_Mill_RedBotanical", mats.millRedBotanical },
                { "Mat_Mill_SpiralOrange", mats.millSpiralOrange },
                { "Mat_Mill_SpiralGreen", mats.millSpiralGreen },
                { "Mat_Mill_LeafOlive", EnsureMatteSolidMat("Mat_Ch5_Mill_LeafOlive", "#557A3E") },
                { "Mat_Mill_LeafSage", EnsureMatteSolidMat("Mat_Ch5_Mill_LeafSage", "#7AA154") },
                { "Mat_Mill_LeafYellow", EnsureMatteSolidMat("Mat_Ch5_Mill_LeafYellow", "#DEB03D") },
                { "Mat_Mill_LeafOrange", EnsureMatteSolidMat("Mat_Ch5_Mill_LeafOrange", "#C86432") },
                { "Mat_Mill_StarYellow", EnsureMatteSolidMat("Mat_Ch5_Mill_StarYellow", "#EAC138") },
                { "Mat_Mill_StarBlue", EnsureMatteSolidMat("Mat_Ch5_Mill_StarBlue", "#2E72B2") },
                { "Mat_Mill_PatchRed", EnsureMatteSolidMat("Mat_Ch5_Mill_PatchRed", "#C83F36") },
                { "Mat_Mill_PatchBlue", EnsureMatteSolidMat("Mat_Ch5_Mill_PatchBlue", "#2C6EB0") },
                { "Mat_Mill_PatchYellow", EnsureMatteSolidMat("Mat_Ch5_Mill_PatchYellow", "#E6BD3B") },
                { "Mat_Mill_WireGuideYellow", mats.wireGuideYellow },
            };
            MapBlenderMaterials(fbxGo.transform, matMap);

            // Collider fondasi + perancah kayu selalu aktif agar pemain bisa membaca lantai & naik perancah
            GameObject foundCol = new GameObject("WindmillFoundation_Collider");
            foundCol.transform.SetParent(modelPivot.transform, false);
            foundCol.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            foundCol.AddComponent<BoxCollider>().size = new Vector3(4.10f, 0.14f, 4.10f);

            GameObject scafPadCol = new GameObject("WindmillScaffolding_Collider");
            scafPadCol.transform.SetParent(root.transform, false);
            scafPadCol.transform.localPosition = new Vector3(3.45f, 2.65f, 0.75f);
            scafPadCol.AddComponent<BoxCollider>().size = new Vector3(1.85f, 5.30f, 1.95f);

            GameObject scafCratesCol = new GameObject("WindmillScaffoldingCrates_Collider");
            scafCratesCol.transform.SetParent(root.transform, false);
            scafCratesCol.transform.localPosition = new Vector3(5.15f, 0.60f, 0.55f);
            scafCratesCol.AddComponent<BoxCollider>().size = new Vector3(2.10f, 1.20f, 2.10f);

            // Collider badan menara aktif setelah Tahap 1 (Luas Permukaan) membangun menara
            GameObject bodyColGo = new GameObject("WindmillTowerBody_Collider");
            bodyColGo.transform.SetParent(modelPivot.transform, false);
            bodyColGo.transform.localPosition = new Vector3(0f, 2.65f, 0f);
            BoxCollider bodyCol = bodyColGo.AddComponent<BoxCollider>();
            bodyCol.size = new Vector3(3.35f, 5.15f, 3.35f);

            Transform wireT = FindDeepChild(fbxGo.transform, "Wireframe_DashedOutline");
            var wireRenderers = new List<Renderer>();
            if (wireT != null) wireRenderers.AddRange(wireT.GetComponentsInChildren<Renderer>(true));

            Transform radiusMarkerT = FindDeepChild(fbxGo.transform, "Foundation_RadiusLine");

            var shellPieces = new List<Transform>();
            string[] stage1Order =
            {
                "Tower_Shell_LowerBase",
                "Tower_FrontDoor",
                "Tower_InteriorFloorDisc",
                "Tower_Shell_MidShaft",
                "Tower_Window_BotSill",
                "Tower_Window_TopHeader",
                "Tower_Window_LeftStile",
                "Tower_Window_Mullion",
                "Tower_Window_RightStile",
                "Tower_Shell_AcrylicWindow",
                "Tower_Shell_UpperCrown",
                "Tower_RoofDeck_Slab",
            };
            foreach (string sName in stage1Order)
            {
                Transform t = FindDeepChild(fbxGo.transform, sName);
                if (t != null) shellPieces.Add(t);
            }
            Transform cupolaT = FindDeepChild(fbxGo.transform, "Tower_RoofCupola_Stage1");

            var gearFrameParts = new List<Transform>();
            string[] frameNames =
            {
                "Gears_BasePedestal_Lower",
                "Gears_BasePedestal_Upper",
                "Gears_MainCenterAxle",
                "Gears_CageBracket_Bot",
                "Gears_CageBracket_Top",
                "Gear_Mount_FrontL",
                "Gear_Mount_FrontR",
            };
            foreach (string fn in frameNames)
            {
                Transform t = FindDeepChild(fbxGo.transform, fn);
                if (t != null) gearFrameParts.Add(t);
            }
            gearFrameParts.AddRange(CollectNamedChildren(fbxGo.transform, "Gears_CagePost_"));

            var spinningGears = new List<Transform>();
            string[] gearOrder =
            {
                "Gear_Horiz_01_Bottom",
                "Gear_Vert_02_SmallFrontL",
                "Gear_Vert_03_SmallFrontR",
                "Gear_Horiz_02_MidLow",
                "Gear_Vert_01_BigBack",
                "Gear_Horiz_03_MidHigh",
                "Gear_Horiz_04_Upper",
                "Gear_Horiz_05_Top",
            };
            foreach (string gn in gearOrder)
            {
                Transform t = FindDeepChild(fbxGo.transform, gn);
                if (t != null) spinningGears.Add(t);
            }

            Transform stage2ActT = FindDeepChild(fbxGo.transform, "Tower_Stage2_ActivatedRoot");
            Transform rotorHubT = FindDeepChild(fbxGo.transform, "Tower_WindmillRotor_Hub");
            var rotorBlades = CollectRotorBlades(rotorHubT);
            var pulleyWheels = CollectNamedChildren(fbxGo.transform, "Pulley_Wheel");

            // Penanda Co-op:
            // 1) Jari-jari r tercetak di depan lantai fondasi
            // 2) Tiang pita ukur tinggi t berdiri vertikal di atas/sisi perancah kanan!
            List<TextMeshPro> stakeR = CreateFieldStake(root.transform, "Stake_JariJari_R", new Vector3(0.4f, 0f, -3.55f), 0f, mats, true);

            GameObject heightMeasurePole = CreateBox(root.transform, "Scaffolding_HeightTapePole", new Vector3(4.35f, 2.75f, 0.55f), new Vector3(0.14f, 5.5f, 0.14f), mats.wireGuideYellow, false);
            List<TextMeshPro> stakeT = CreateFieldStake(root.transform, "Stake_TinggiMenara_T", new Vector3(4.35f, 4.35f, 0.35f), -20f, mats, true);

            var plot = root.AddComponent<Chapter5SolidPlot>();
            plot.ConfigureWindmillCylinderPapercraft(
                wireT != null ? wireT.gameObject : null,
                radiusMarkerT != null ? radiusMarkerT.gameObject : null,
                shellPieces,
                cupolaT != null ? cupolaT.gameObject : null,
                bodyCol,
                gearFrameParts,
                spinningGears,
                stage2ActT != null ? stage2ActT.gameObject : null,
                rotorHubT,
                pulleyWheels,
                wireRenderers,
                mats.wireGuideYellow,
                mats.wireErrorRed,
                rotorBlades);
            plot.ConfigureStakeSlots(stakeR, stakeT);
            plot.ResetToInitialWireframeState();
            plot.ApplyCylinderStakeLabels(7, 3);
            return plot;
        }

        // =====================================================================
        // KLIMAKS PULAU 3: KABEL DAYA + MESIN VACUUM KARDUS CO-OP + POHON RAKSASA
        // =====================================================================
        private static void BuildVacuumAndGiantTreeFinale(
            Transform parent,
            Vector3 windmillWorldPos,
            float islandTopY,
            MaterialPalette mats,
            out Chapter5VacuumPowerCable powerCable,
            out Chapter5VacuumController vacuumCtrl,
            out TheMissingPagesItem sacredPageItem,
            out VictoryEndingManager endingMgr)
        {
            GameObject finaleRoot = new GameObject("Finale_Vacuum_And_GiantTree");
            finaleRoot.transform.SetParent(parent, false);
            finaleRoot.transform.position = Vector3.zero;

            Vector3 vacuumPos = new Vector3(136.0f, islandTopY, 27.5f);
            Vector3 treePos = new Vector3(121.0f, islandTopY, 43.0f);
            Vector3 vacToTreeFlat = new Vector3(treePos.x - vacuumPos.x, 0f, treePos.z - vacuumPos.z).normalized;

            // -----------------------------------------------------------------
            // 1. MESIN VACUUM KARDUS CO-OP (CardboardVacuum_Machine.fbx + 16-Bone Armature)
            // -----------------------------------------------------------------
            GameObject vacRoot = new GameObject("Finale_CardboardVacuum");
            vacRoot.transform.SetParent(finaleRoot.transform, false);
            vacRoot.transform.position = vacuumPos;
            vacRoot.transform.rotation = Quaternion.LookRotation(vacToTreeFlat, Vector3.up);

            GameObject vacFbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VacuumFbxPath);
            GameObject vacFbxGo = null;
            if (vacFbxPrefab != null)
            {
                vacFbxGo = (GameObject)PrefabUtility.InstantiatePrefab(vacFbxPrefab);
                PrefabUtility.UnpackPrefabInstance(vacFbxGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                vacFbxGo.name = "CardboardVacuum_BlenderModel";
                vacFbxGo.transform.SetParent(vacRoot.transform, false);
                vacFbxGo.transform.localPosition = Vector3.zero;
                vacFbxGo.transform.localRotation = vacFbxPrefab.transform.localRotation;
                vacFbxGo.transform.localScale = Vector3.one * 1.35f;

                // Disable any auto-added Animator so Chapter5VacuumController freely drives HoseBone_00..15!
                Animator vacAnim = vacFbxGo.GetComponent<Animator>();
                if (vacAnim != null) vacAnim.enabled = false;

                var vacMatMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
                {
                    { "Mat_Vac_Cardboard", mats.pigeonCardboard },
                    { "Mat_Vac_CardboardDark", mats.pigeonCardboardDark },
                    { "Mat_Vac_CorrugatedEdge", mats.pigeonCorrugatedEdge },
                    { "Mat_Vac_CreaseDark", EnsureMatteSolidMat("Mat_Ch5_Vac_CreaseDark", "#876542") },
                    { "Mat_Vac_InteriorDark", EnsureMatteSolidMat("Mat_Ch5_Vac_InteriorDark", "#1F1812") },
                    { "Mat_Vac_Chevron", mats.tentChevron },
                    { "Mat_Vac_BlueSwirlPanel", mats.vacBlueSwirlPanel },
                    { "Mat_Vac_SpiralOrange", mats.millSpiralOrange },
                    { "Mat_Vac_SpiralGreen", mats.millSpiralGreen },
                    { "Mat_Vac_P1Label", mats.vacP1Label },
                    { "Mat_Vac_PatchRed", EnsureMatteSolidMat("Mat_Ch5_Vac_PatchRed", "#C93B33") },
                    { "Mat_Vac_PatchBlue", EnsureMatteSolidMat("Mat_Ch5_Vac_PatchBlue", "#2E74B5") },
                    { "Mat_Vac_PatchYellow", EnsureMatteSolidMat("Mat_Ch5_Vac_PatchYellow", "#EBC137") },
                    { "Mat_Vac_ArrowOrange", EnsureMatteSolidMat("Mat_Ch5_Vac_ArrowOrange", "#E2782A") },
                    { "Mat_Vac_NozzleBlueTape", EnsureMatteSolidMat("Mat_Ch5_Vac_NozzleBlueTape", "#3484C6") },
                    { "Mat_Vac_PaperWhite", EnsureMatteSolidMat("Mat_Ch5_Vac_PaperWhite", "#F4F1EA") },
                    { "Mat_Vac_EyePupil", EnsureMatteSolidMat("Mat_Ch5_Vac_EyePupil", "#1C1A19") },
                    { "Mat_Vac_LeafDark", EnsureMatteSolidMat("Mat_Ch5_Vac_LeafDark", "#3E6E38") },
                    { "Mat_Vac_LeafMid", EnsureMatteSolidMat("Mat_Ch5_Vac_LeafMid", "#5F9447") },
                    { "Mat_Vac_LeafLight", EnsureMatteSolidMat("Mat_Ch5_Vac_LeafLight", "#87B659") },
                    { "Mat_Vac_ButtonBrown", EnsureMatteSolidMat("Mat_Ch5_Vac_ButtonBrown", "#A67E4D") },
                    { "Mat_Vac_ButtonBlue", EnsureMatteSolidMat("Mat_Ch5_Vac_ButtonBlue", "#6898BA") },
                    { "Mat_Vac_PowerPlugCopper", EnsureMatteSolidMat("Mat_Ch5_Vac_PowerPlugCopper", "#B86E34") },
                    { "Mat_Vac_SlamCapRed", EnsureMatteSolidMat("Mat_Ch5_Vac_SlamCapRed", "#D63B2F") },
                    { "Mat_Vac_SlamHousing", EnsureMatteSolidMat("Mat_Ch5_Vac_SlamHousing", "#4A3A2B") },
                };
                MapBlenderMaterials(vacFbxGo.transform, vacMatMap);
            }
            else
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Vacuum tidak ditemukan di {VacuumFbxPath}!");
            }

            // Collider bodi utama Vacuum agar pemain tidak menembus kotak kardus
            GameObject vacBodyCol = new GameObject("Vacuum_MainBox_Collider");
            vacBodyCol.transform.SetParent(vacRoot.transform, false);
            vacBodyCol.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            vacBodyCol.AddComponent<BoxCollider>().size = new Vector3(3.95f, 2.10f, 2.70f);

            // Temukan sub-transform penting dari hirarki Vacuum FBX
            Transform vacBodyVisual = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "Vacuum_Body_Root") : null;
            Transform p1SliderKnob = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "Vacuum_P1_SliderKnob") : null;
            Transform p2RideSeat = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "P2_RideSeat") : null;
            Transform nozzleOrigin = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "Nozzle_SuctionOrigin") : null;
            Transform snoutEject = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "FrontSnout_EjectPoint") : null;
            Transform cablePlugPoint = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "PowerCable_AttachPoint") : null;
            SkinnedMeshRenderer hoseSmr = vacFbxGo != null ? vacFbxGo.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (hoseSmr != null) hoseSmr.updateWhenOffscreen = true;

            List<Transform> hoseBones = vacFbxGo != null ? CollectNamedChildren(vacFbxGo.transform, "HoseBone_") : new List<Transform>();
            List<Transform> sideGears = vacFbxGo != null ? CollectNamedChildren(vacFbxGo.transform, "VacGear_") : new List<Transform>();

            // Stand anchor untuk Player 1 tepat di depan tombol geser P1
            GameObject p1StandAnchorGo = new GameObject("P1_Slider_StandAnchor");
            p1StandAnchorGo.transform.SetParent(p1SliderKnob != null ? p1SliderKnob : vacRoot.transform, false);
            if (p1SliderKnob != null)
            {
                Vector3 localFwd = p1SliderKnob.InverseTransformDirection(vacRoot.transform.forward);
                p1StandAnchorGo.transform.localPosition = localFwd * 1.15f;
            }
            else
            {
                p1StandAnchorGo.transform.localPosition = new Vector3(0f, 0.05f, 2.2f);
            }

            // -----------------------------------------------------------------
            // 2. TOMBOL DAYA ON/OFF DASH KEBAWAH (Y-Up SlamButton Host + Switch!)
            // -----------------------------------------------------------------
            Transform fbxSlamRoot = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "Vacuum_PowerSlamButton_Root") : null;
            Transform fbxSlamCap = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "SlamButton_Cap") : null;
            Transform fbxSlamDisc = vacFbxGo != null ? FindDeepChild(vacFbxGo.transform, "SlamButton_CapDisc") : null;
            Renderer slamCapRend = fbxSlamDisc != null ? fbxSlamDisc.GetComponent<Renderer>() : null;

            GameObject slamHost = new GameObject("Vacuum_PowerSlamButton_Host");
            slamHost.transform.SetParent(vacRoot.transform, false);
            slamHost.transform.position = fbxSlamRoot != null ? fbxSlamRoot.position : vacRoot.transform.TransformPoint(new Vector3(2.85f, 0f, 0.45f));
            slamHost.transform.rotation = vacRoot.transform.rotation;

            // Y-up moving pivot so SlamButton's Vector3.down sinks cleanly straight downward in World -Y!
            GameObject slamCapMovePivot = new GameObject("SlamCap_YUpMovePivot");
            slamCapMovePivot.transform.SetParent(slamHost.transform, false);
            slamCapMovePivot.transform.localPosition = Vector3.zero;
            if (fbxSlamCap != null)
            {
                fbxSlamCap.SetParent(slamCapMovePivot.transform, true);
            }

            BoxCollider slamCol = slamHost.AddComponent<BoxCollider>();
            slamCol.center = new Vector3(0f, 0.35f, 0f);
            slamCol.size = new Vector3(2.15f, 0.72f, 2.15f);

            GameObject slamLightGo = new GameObject("SlamButton_StatusLight");
            slamLightGo.transform.SetParent(slamHost.transform, false);
            slamLightGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Light slamLight = slamLightGo.AddComponent<Light>();
            slamLight.type = LightType.Point;
            slamLight.color = new Color(1f, 0.28f, 0.20f);
            slamLight.intensity = 2.0f;
            slamLight.range = 6.5f;

            Material slamRedMat = EnsureMatteSolidMat("Mat_Ch5_Vac_SlamCapRed", "#D63B2F");
            Material slamGreenMat = EnsureUnlitSolidMat("Mat_Ch5_Vac_SlamCapGreenOn", new Color(0.22f, 0.92f, 0.38f));
            Material slamGoldMat = EnsureUnlitSolidMat("Mat_Ch5_Vac_SlamCapGoldPulse", new Color(1.0f, 0.86f, 0.22f));

            SlamButton slamBtn = slamHost.AddComponent<SlamButton>();
            var slamFlags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(SlamButton).GetField("buttonVisual", slamFlags)?.SetValue(slamBtn, slamCapMovePivot.transform);
            typeof(SlamButton).GetField("pressDepth", slamFlags)?.SetValue(slamBtn, 0.18f);
            typeof(SlamButton).GetField("oneTimeUse", slamFlags)?.SetValue(slamBtn, false);
            typeof(SlamButton).GetField("autoReset", slamFlags)?.SetValue(slamBtn, true);
            typeof(SlamButton).GetField("resetDelay", slamFlags)?.SetValue(slamBtn, 0.65f);
            typeof(SlamButton).GetField("allowStepActivation", slamFlags)?.SetValue(slamBtn, false);
            typeof(SlamButton).GetField("buttonRenderer", slamFlags)?.SetValue(slamBtn, slamCapRend);

            Chapter5VacuumSlamSwitch slamSwitch = slamHost.AddComponent<Chapter5VacuumSlamSwitch>();

            // Cahaya pendar dalam moncong depan saat Kertas Ajaib tersedot masuk
            GameObject snoutGlowGo = new GameObject("FrontSnout_CaptureGlow");
            snoutGlowGo.transform.SetParent(snoutEject != null ? snoutEject : vacRoot.transform, false);
            snoutGlowGo.transform.localPosition = Vector3.zero;
            Light snoutGlowLight = snoutGlowGo.AddComponent<Light>();
            snoutGlowLight.type = LightType.Point;
            snoutGlowLight.color = new Color(1.0f, 0.88f, 0.28f);
            snoutGlowLight.intensity = 3.0f;
            snoutGlowLight.range = 7.0f;
            snoutGlowLight.enabled = false;

            // Kerucut angin hisap transparan & cincin bidik target di tajuk pohon
            GameObject windConeRoot = new GameObject("Vacuum_SuctionWindCone");
            windConeRoot.transform.SetParent(vacRoot.transform, false);
            Material windConeMat = EnsureTransparentMat("Mat_Ch5_Vac_SuctionCone", null, new Color(0.62f, 0.94f, 1.0f, 0.22f), false);
            for (int rIdx = 0; rIdx < 4; rIdx++)
            {
                float distZ = 2.2f + rIdx * 3.1f;
                float ringRad = 0.65f + rIdx * 0.62f;
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = $"SuctionRing_{rIdx}";
                ring.transform.SetParent(windConeRoot.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0f, distZ);
                ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ring.transform.localScale = new Vector3(ringRad * 2f, 0.08f, ringRad * 2f);
                ring.GetComponent<Renderer>().sharedMaterial = windConeMat;
                Object.DestroyImmediate(ring.GetComponent<Collider>());
            }
            windConeRoot.SetActive(false);

            GameObject reticleRoot = new GameObject("Vacuum_AimReticleRing");
            reticleRoot.transform.SetParent(vacRoot.transform, false);
            Material reticleMat = EnsureUnlitSolidMat("Mat_Ch5_Vac_AimReticle", new Color(1.0f, 0.92f, 0.30f));
            for (int s = 0; s < 12; s++)
            {
                float ang = (s / 12f) * Mathf.PI * 2f;
                GameObject seg = CreateBox(
                    reticleRoot.transform,
                    $"ReticleTick_{s:00}",
                    new Vector3(Mathf.Cos(ang) * 1.45f, Mathf.Sin(ang) * 1.45f, 0f),
                    new Vector3(0.42f, 0.12f, 0.12f),
                    reticleMat,
                    false);
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }
            reticleRoot.SetActive(false);

            // -----------------------------------------------------------------
            // 3. KABEL DAYA: MENARA KINCIR UTAMA -> SOKET KABEL VACUUM
            // -----------------------------------------------------------------
            GameObject cableRoot = new GameObject("Windmill_To_Vacuum_PowerCable");
            cableRoot.transform.SetParent(finaleRoot.transform, false);

            Vector3 cableStart = windmillWorldPos + new Vector3(-0.6f, 0.28f, 3.6f);
            Vector3 cableEnd = cablePlugPoint != null
                ? cablePlugPoint.position
                : vacRoot.transform.TransformPoint(new Vector3(-1.95f, 0.36f, -0.95f));
            Vector3 ctrlA = Vector3.Lerp(cableStart, cableEnd, 0.35f) + new Vector3(-2.6f, 0f, 0.5f);
            Vector3 ctrlB = Vector3.Lerp(cableStart, cableEnd, 0.72f) + new Vector3(-2.4f, 0f, -0.8f);
            ctrlA.y = islandTopY + 0.14f;
            ctrlB.y = islandTopY + 0.14f;

            Material cableOffMat = EnsureMatteSolidMat("Mat_Ch5_PowerCable_Off", "#333840");
            Material cableOnMat = EnsureUnlitSolidMat("Mat_Ch5_PowerCable_Energized", new Color(1.0f, 0.84f, 0.22f));
            Material pulseOrbMat = EnsureUnlitSolidMat("Mat_Ch5_PowerPulse_Orb", new Color(1.0f, 0.96f, 0.52f));

            const int cableSteps = 20;
            var cableWaypoints = new List<Vector3>(cableSteps + 1);
            for (int i = 0; i <= cableSteps; i++)
            {
                float t = i / (float)cableSteps;
                float u = 1f - t;
                Vector3 pt = (u * u * u) * cableStart
                           + (3f * u * u * t) * ctrlA
                           + (3f * u * t * t) * ctrlB
                           + (t * t * t) * cableEnd;
                pt.y = Mathf.Lerp(islandTopY + 0.12f, cableEnd.y, Mathf.Pow(t, 4f));
                if (i == 0) pt.y = cableStart.y;
                cableWaypoints.Add(pt);
            }

            var cableSegRenderers = new List<Renderer>(cableSteps);
            for (int i = 0; i < cableSteps; i++)
            {
                Vector3 p0 = cableWaypoints[i];
                Vector3 p1 = cableWaypoints[i + 1];
                Vector3 segDelta = p1 - p0;
                float segLen = segDelta.magnitude;
                GameObject segGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                segGo.name = $"PowerCable_Seg_{i:00}";
                segGo.transform.SetParent(cableRoot.transform, false);
                segGo.transform.position = (p0 + p1) * 0.5f;
                segGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, segDelta.normalized);
                segGo.transform.localScale = new Vector3(0.24f, segLen * 0.54f, 0.24f);
                Renderer r = segGo.GetComponent<Renderer>();
                r.sharedMaterial = cableOffMat;
                Object.DestroyImmediate(segGo.GetComponent<Collider>());
                cableSegRenderers.Add(r);
            }

            var pulseNodes = new List<Transform>(4);
            for (int pIdx = 0; pIdx < 4; pIdx++)
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = $"PowerPulse_Orb_{pIdx}";
                orb.transform.SetParent(cableRoot.transform, false);
                orb.transform.position = cableStart;
                orb.transform.localScale = Vector3.one * 0.26f;
                orb.GetComponent<Renderer>().sharedMaterial = pulseOrbMat;
                Object.DestroyImmediate(orb.GetComponent<Collider>());
                orb.SetActive(false);
                pulseNodes.Add(orb.transform);
            }

            GameObject plugGlowGo = new GameObject("VacuumPlug_EnergizedLight");
            plugGlowGo.transform.SetParent(cableRoot.transform, false);
            plugGlowGo.transform.position = cableEnd + Vector3.up * 0.35f;
            Light plugGlow = plugGlowGo.AddComponent<Light>();
            plugGlow.type = LightType.Point;
            plugGlow.color = new Color(1.0f, 0.85f, 0.28f);
            plugGlow.intensity = 2.4f;
            plugGlow.range = 5.5f;
            plugGlow.enabled = false;

            powerCable = cableRoot.AddComponent<Chapter5VacuumPowerCable>();
            powerCable.ConfigureCable(cableSegRenderers, pulseNodes, cableWaypoints, cableOffMat, cableOnMat, plugGlow);

            // -----------------------------------------------------------------
            // 4. POHON RAKSASA ULTRA-RIMBUN SOLID COLOR (GiantPapercraft_Tree.fbx)
            // -----------------------------------------------------------------
            GameObject treeRoot = new GameObject("Finale_GiantPapercraftTree");
            treeRoot.transform.SetParent(finaleRoot.transform, false);
            treeRoot.transform.position = treePos;
            // Facing directly back toward the Cardboard Vacuum & Pulau 3 approach so glowing Kertas Ajaib is visible from afar!
            treeRoot.transform.rotation = Quaternion.LookRotation(-vacToTreeFlat, Vector3.up);

            GameObject treeFbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GiantTreeFbxPath);
            GameObject treeFbxGo = null;
            if (treeFbxPrefab != null)
            {
                treeFbxGo = (GameObject)PrefabUtility.InstantiatePrefab(treeFbxPrefab);
                PrefabUtility.UnpackPrefabInstance(treeFbxGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                treeFbxGo.name = "GiantPapercraftTree_BlenderModel";
                treeFbxGo.transform.SetParent(treeRoot.transform, false);
                treeFbxGo.transform.localPosition = Vector3.zero;
                treeFbxGo.transform.localRotation = treeFbxPrefab.transform.localRotation;
                treeFbxGo.transform.localScale = Vector3.one * 1.10f;

                var treeMatMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
                {
                    { "Mat_Tree_Bark", EnsureMatteSolidMat("Mat_Ch5_Tree_Bark", "#BC9266") },
                    { "Mat_Tree_BarkLight", EnsureMatteSolidMat("Mat_Ch5_Tree_BarkLight", "#CFA77C") },
                    { "Mat_Tree_BarkDark", EnsureMatteSolidMat("Mat_Ch5_Tree_BarkDark", "#976F46") },
                    { "Mat_Tree_CutEdge", EnsureMatteSolidMat("Mat_Ch5_Tree_CutEdge", "#7D5734") },
                    { "Mat_Tree_CanopyInnerDark", EnsureMatteSolidMat("Mat_Ch5_Tree_CanopyInnerDark", "#132E15") },
                    { "Mat_Tree_LeafDarkUnder", EnsureMatteSolidMat("Mat_Ch5_Tree_LeafDarkUnder", "#1B421E") },
                    { "Mat_Tree_LeafForest", EnsureMatteSolidMat("Mat_Ch5_Tree_LeafForest", "#2D662F") },
                    { "Mat_Tree_LeafMidGreen", EnsureMatteSolidMat("Mat_Ch5_Tree_LeafMidGreen", "#478B38") },
                    { "Mat_Tree_LeafBright", EnsureMatteSolidMat("Mat_Ch5_Tree_LeafBright", "#6EB345") },
                    { "Mat_Tree_LeafOlive", EnsureMatteSolidMat("Mat_Ch5_Tree_LeafOlive", "#8DA648") },
                    { "Mat_Tree_PetalPink", EnsureMatteSolidMat("Mat_Ch5_Tree_PetalPink", "#F49AC1") },
                    { "Mat_Tree_PetalOrange", EnsureMatteSolidMat("Mat_Ch5_Tree_PetalOrange", "#F2A166") },
                    { "Mat_Tree_PetalMagenta", EnsureMatteSolidMat("Mat_Ch5_Tree_PetalMagenta", "#E03C82") },
                    { "Mat_Tree_PreviewMagicPaper", EnsureUnlitSolidMat("Mat_Ch5_Tree_MagicPaperGold", new Color(1.0f, 0.91f, 0.34f)) },
                    { "Mat_Tree_PreviewPaperTrim", EnsureUnlitSolidMat("Mat_Ch5_Tree_MagicPaperTrim", new Color(0.96f, 0.65f, 0.14f)) },
                    { "Mat_Tree_PreviewPaperRune", EnsureUnlitSolidMat("Mat_Ch5_Tree_MagicPaperRune", new Color(0.78f, 0.43f, 0.08f)) },
                };
                MapBlenderMaterials(treeFbxGo.transform, treeMatMap);
            }
            else
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Pohon Raksasa tidak ditemukan di {GiantTreeFbxPath}!");
            }

            // Collider batang & akar Pohon Raksasa agar pemain tidak menembus batang pohon
            GameObject trunkColGo = new GameObject("GiantTree_TrunkCollider");
            trunkColGo.transform.SetParent(treeRoot.transform, false);
            trunkColGo.transform.localPosition = new Vector3(0f, 3.0f, 0f);
            CapsuleCollider trunkCap = trunkColGo.AddComponent<CapsuleCollider>();
            trunkCap.radius = 2.0f;
            trunkCap.height = 6.2f;

            // Pasang Chapter5TreeLeafCluster pada ke-12 cluster daun sisik (LeafCluster_01..12)
            var leafClusters = new List<Chapter5TreeLeafCluster>();
            if (treeFbxGo != null)
            {
                List<Transform> clusterTransforms = CollectNamedChildren(treeFbxGo.transform, "LeafCluster_");
                foreach (Transform ct in clusterTransforms)
                {
                    bool isShield = ct.name.Contains("Shield");
                    var cl = ct.gameObject.AddComponent<Chapter5TreeLeafCluster>();
                    cl.ConfigureCluster(isShield, isShield ? 0.68f : 0.78f);
                    leafClusters.Add(cl);
                }
            }

            // Kumpulkan 4 template kelopak/daun lepas (Pink, Orange, Magenta, Green)
            var looseTemplates = new List<GameObject>();
            if (treeFbxGo != null)
            {
                foreach (string tName in new[] { "Tree_LoosePetal_Pink", "Tree_LoosePetal_Orange", "Tree_LoosePetal_Magenta", "Tree_LooseLeaf_Green" })
                {
                    Transform tt = FindDeepChild(treeFbxGo.transform, tName);
                    if (tt != null)
                    {
                        looseTemplates.Add(tt.gameObject);
                        tt.gameObject.SetActive(false);
                    }
                }
            }

            // -----------------------------------------------------------------
            // 5. KERTAS AJAIB (THE MISSING PAGES) TERSANGKUT DI POHON RAKSASA
            // -----------------------------------------------------------------
            Transform paperSnagSocket = treeFbxGo != null ? FindDeepChild(treeFbxGo.transform, "Tree_PaperSnagSocket") : null;
            Transform previewPaperMesh = treeFbxGo != null ? FindDeepChild(treeFbxGo.transform, "Preview_SnaggedPaper") : null;

            GameObject sacredGo = new GameObject("Sobekan_Kertas_Keramat");
            sacredGo.transform.SetParent(finaleRoot.transform, false);
            sacredGo.transform.position = paperSnagSocket != null
                ? paperSnagSocket.position
                : treeRoot.transform.TransformPoint(new Vector3(0f, 7.0f, 5.2f));
            sacredGo.transform.rotation = treeRoot.transform.rotation;

            SphereCollider trigCol = sacredGo.AddComponent<SphereCollider>();
            trigCol.isTrigger = true;
            trigCol.radius = 2.2f;

            GameObject pageMeshHolder = new GameObject("SacredPage_Visual");
            pageMeshHolder.transform.SetParent(sacredGo.transform, false);
            pageMeshHolder.transform.localPosition = Vector3.zero;
            pageMeshHolder.transform.localRotation = Quaternion.identity;

            if (previewPaperMesh != null)
            {
                // Reparent the exact large glowing Blender Magic Paper mesh cleanly into TheMissingPagesItem!
                previewPaperMesh.SetParent(pageMeshHolder.transform, true);
            }
            else
            {
                CreateBox(pageMeshHolder.transform, "GoldenSheet_Fallback", Vector3.zero, new Vector3(1.25f, 1.55f, 0.08f), mats.sacredGold, false);
            }

            GameObject paperLightGo = new GameObject("SacredGlowLight");
            paperLightGo.transform.SetParent(sacredGo.transform, false);
            paperLightGo.transform.localPosition = new Vector3(0f, 0.25f, 0.85f);
            Light paperGlowLight = paperLightGo.AddComponent<Light>();
            paperGlowLight.type = LightType.Point;
            paperGlowLight.color = new Color(1.0f, 0.90f, 0.34f);
            paperGlowLight.intensity = 4.4f;
            paperGlowLight.range = 16.0f;

            ParticleSystem paperSparkles = CreateGoldenSparkleParticles(sacredGo.transform, "MagicPaper_Sparkles", new Color(1f, 0.92f, 0.35f), 0.75f);

            sacredPageItem = sacredGo.AddComponent<TheMissingPagesItem>();
            sacredPageItem.ConfigureVisualReferences(pageMeshHolder.transform, paperGlowLight, paperSparkles);
            sacredPageItem.ConfigureExplicitInteractMode(true, 4.6f, "Ambil Kertas Ajaib");

            // -----------------------------------------------------------------
            // 6. PANGGUNG CUTSCENE TAMAT: BUKU RAKSASA "THE MISSING PAGES"
            // -----------------------------------------------------------------
            GameObject endingStage = new GameObject("Finale_EndingCutscene_Stage");
            endingStage.transform.SetParent(finaleRoot.transform, false);
            endingStage.transform.position = new Vector3(128.5f, islandTopY + 3.4f, 35.0f);
            endingStage.transform.rotation = Quaternion.LookRotation(-vacToTreeFlat, Vector3.up);

            GameObject storybook = new GameObject("GiantStorybook_TheMissingPages");
            storybook.transform.SetParent(endingStage.transform, false);
            storybook.transform.localPosition = Vector3.zero;
            storybook.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            storybook.transform.localScale = Vector3.one * 2.25f;

            CreateBox(storybook.transform, "BookCover_Left", new Vector3(-0.48f, 0f, 0f), new Vector3(0.92f, 0.10f, 1.24f), mats.millRoofRed, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            CreateBox(storybook.transform, "BookCover_Right", new Vector3(0.48f, 0f, 0f), new Vector3(0.92f, 0.10f, 1.24f), mats.millRoofRed, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            CreateBox(storybook.transform, "BookSpine", Vector3.zero, new Vector3(0.18f, 0.12f, 1.26f), mats.goldPost, false);
            CreateBox(storybook.transform, "BookPage_Left", new Vector3(-0.44f, 0.08f, 0f), new Vector3(0.82f, 0.07f, 1.12f), mats.millSailCream, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            GameObject mergedRightPage = CreateBox(storybook.transform, "MergedFinalPage_Right", new Vector3(0.44f, 0.08f, 0f), new Vector3(0.82f, 0.07f, 1.12f), mats.sacredGold, false);
            mergedRightPage.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            storybook.SetActive(false);

            GameObject victorySpotGo = new GameObject("Victory_Spotlight");
            victorySpotGo.transform.SetParent(endingStage.transform, false);
            victorySpotGo.transform.localPosition = new Vector3(0f, 4.5f, 1.8f);
            victorySpotGo.transform.localRotation = Quaternion.Euler(65f, 180f, 0f);
            Light victorySpot = victorySpotGo.AddComponent<Light>();
            victorySpot.type = LightType.Point;
            victorySpot.color = new Color(1.0f, 0.93f, 0.56f);
            victorySpot.intensity = 6.5f;
            victorySpot.range = 18f;
            victorySpot.enabled = false;

            ParticleSystem victoryFireworks = CreateGoldenSparkleParticles(endingStage.transform, "Victory_Fireworks", new Color(1.0f, 0.78f, 0.36f), 2.4f, loop: false);

            GameObject cutsceneCamAnchor = new GameObject("EndingCutscene_CamAnchor");
            cutsceneCamAnchor.transform.SetParent(endingStage.transform, false);
            cutsceneCamAnchor.transform.localPosition = new Vector3(0f, 1.1f, 6.4f);

            endingMgr = finaleRoot.AddComponent<VictoryEndingManager>();
            endingMgr.ConfigureReferences(storybook, mergedRightPage.transform, victorySpot, victoryFireworks);
            endingMgr.ConfigureCinematicCutscene(cutsceneCamAnchor.transform, storybook.transform, enableCutscene: true, duration: 3.0f);

            // -----------------------------------------------------------------
            // 7. PASANG CONTROLLER VACUUM & HUBUNGKAN SELURUH KOMPONEN
            // -----------------------------------------------------------------
            Transform canopyTarget = new GameObject("GiantTree_CanopyAimCenter").transform;
            canopyTarget.SetParent(treeRoot.transform, false);
            canopyTarget.localPosition = new Vector3(0f, 6.8f, 0f);

            vacuumCtrl = vacRoot.AddComponent<Chapter5VacuumController>();
            vacuumCtrl.ConfigureVacuum(
                vacBodyVisual,
                p1SliderKnob,
                p1StandAnchorGo.transform,
                p2RideSeat,
                nozzleOrigin,
                snoutEject,
                hoseSmr,
                hoseBones,
                sideGears,
                slamSwitch,
                canopyTarget,
                leafClusters,
                looseTemplates,
                sacredPageItem,
                windConeRoot.transform,
                reticleRoot.transform,
                snoutGlowLight);

            slamSwitch.ConfigureSwitch(vacuumCtrl, slamCapRend, slamLight, slamRedMat, slamGreenMat, slamGoldMat);
        }

        private static ParticleSystem CreateGoldenSparkleParticles(Transform parent, string name, Color color, float radius, bool loop = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = loop;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = color;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = loop ? 16f : 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Texture2D starTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/VFX/Tex_VFX_SparkleStar4.png");
                psr.sharedMaterial = starTex != null
                    ? EnsureTransparentMat("Mat_Ch5_SparkleParticle", starTex, color, false)
                    : (AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_SparkleStar.mat") ?? EnsureUnlitSolidMat("Mat_Ch5_SparkleParticle", color));
            }
            if (!loop) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static Transform CreateGearWheel(Transform parent, string name, Vector3 localPos, float radius, Material mat)
        {
            GameObject gear = new GameObject(name);
            gear.transform.SetParent(parent, false);
            gear.transform.localPosition = localPos;

            GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "GearDisc";
            hub.transform.SetParent(gear.transform, false);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(radius * 2f, 0.10f, radius * 2f);
            hub.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(hub.GetComponent<Collider>());

            for (int i = 0; i < 8; i++)
            {
                GameObject tooth = CreateBox(gear.transform, $"Tooth_{i}", Vector3.zero, new Vector3(0.22f, radius * 2.35f, 0.18f), mat, false);
                tooth.transform.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f);
            }
            return gear.transform;
        }

        // =====================================================================
        // JEMBATAN KAYU LIPAT (FOLDING DRAWBRIDGE)
        // =====================================================================
        private static Chapter5FoldingBridge BuildFoldingDrawbridge(
            Transform parent,
            string name,
            Vector3 hingeWorldPos,
            float lengthZ,
            float openPitchDeg,
            MaterialPalette mats,
            float yawDeg = 0f,
            bool alwaysOpen = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = hingeWorldPos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Tiang engsel jembatan di tepi pulau asal
            CreateBox(root.transform, "HingePost_L", new Vector3(-3.3f, 1.1f, 0f), new Vector3(0.45f, 2.2f, 0.45f), mats.darkWood, true);
            CreateBox(root.transform, "HingePost_R", new Vector3(3.3f, 1.1f, 0f), new Vector3(0.45f, 2.2f, 0.45f), mats.darkWood, true);

            // Blocker collider saat jembatan masih terangkat
            GameObject blockerGo = new GameObject("BridgeClosed_Blocker");
            blockerGo.transform.SetParent(root.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 1.5f, 0.4f);
            BoxCollider blockerCol = blockerGo.AddComponent<BoxCollider>();
            blockerCol.size = new Vector3(7.2f, 3.2f, 0.8f);

            // Pivot engsel daun jembatan
            GameObject pivot = new GameObject("Bridge_HingePivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = Vector3.zero;

            // Lantai papan jembatan sepanjang +Z dari engsel
            CreateBox(pivot.transform, "Bridge_Deck", new Vector3(0f, -0.08f, lengthZ * 0.5f), new Vector3(6.2f, 0.24f, lengthZ + 0.4f), mats.warmWood, true);
            CreateBox(pivot.transform, "Bridge_RailL", new Vector3(-2.95f, 0.55f, lengthZ * 0.5f), new Vector3(0.22f, 0.9f, lengthZ), mats.darkWood, true);
            CreateBox(pivot.transform, "Bridge_RailR", new Vector3(2.95f, 0.55f, lengthZ * 0.5f), new Vector3(0.22f, 0.9f, lengthZ), mats.darkWood, true);

            var bridge = root.AddComponent<Chapter5FoldingBridge>();
            bridge.ConfigureFoldingBridge(pivot.transform, blockerCol, closedPitch: -75f, openPitch: openPitchDeg, alwaysOpen: alwaysOpen);
            if (alwaysOpen)
                bridge.SetOpenImmediate();
            else
                bridge.ResetToClosedImmediate();
            return bridge;
        }

        // =====================================================================
        // KINCIR ANGIN PAPERCRAFT (PULAU 2 & PULAU 4)
        // =====================================================================
        private static Transform BuildWindmillStructure(
            Transform parent,
            string name,
            Vector3 localPos,
            float towerHeight,
            float towerRadius,
            float bladeLength,
            MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "Windmill_Tower";
            tower.transform.SetParent(root.transform, false);
            tower.transform.localPosition = new Vector3(0f, towerHeight * 0.5f, 0f);
            tower.transform.localScale = new Vector3(towerRadius * 2f, towerHeight * 0.5f, towerRadius * 2f);
            tower.GetComponent<Renderer>().sharedMaterial = mats.stoneTower;

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Windmill_RoofDome";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, towerHeight, 0f);
            cap.transform.localScale = new Vector3(towerRadius * 2.15f, towerRadius * 1.45f, towerRadius * 2.15f);
            cap.GetComponent<Renderer>().sharedMaterial = mats.millRoofRed;
            Object.DestroyImmediate(cap.GetComponent<Collider>());

            GameObject rotor = new GameObject("Windmill_Rotor");
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = new Vector3(0f, towerHeight * 0.82f, -towerRadius - 0.18f);

            CreateBox(rotor.transform, "Rotor_Hub", Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f), mats.darkWood, false);
            for (int i = 0; i < 4; i++)
            {
                GameObject arm = new GameObject($"BladeArm_{i}");
                arm.transform.SetParent(rotor.transform, false);
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);

                CreateBox(arm.transform, "Spar", new Vector3(0f, bladeLength * 0.5f, 0f), new Vector3(0.16f, bladeLength, 0.12f), mats.darkWood, false);
                CreateBox(arm.transform, "SailCloth", new Vector3(0.28f, bladeLength * 0.58f, -0.04f), new Vector3(0.62f, bladeLength * 0.78f, 0.04f), mats.millSailCream, false);
            }

            return rotor.transform;
        }

        // =====================================================================
        // WIREFRAME GARIS PUTUS-PUTUS & MESH PRISMA SEGITIGA
        // =====================================================================
        private static void BuildBoxDashedWireframe(Transform parent, Vector3 size, Material mat, List<Renderer> outRenderers)
        {
            float hx = size.x * 0.5f;
            float hy = size.y;
            float hz = size.z * 0.5f;
            const float y0 = 0.14f;

            Vector3 b0 = new Vector3(-hx, y0, -hz);
            Vector3 b1 = new Vector3(hx, y0, -hz);
            Vector3 b2 = new Vector3(hx, y0, hz);
            Vector3 b3 = new Vector3(-hx, y0, hz);

            Vector3 t0 = b0 + Vector3.up * hy;
            Vector3 t1 = b1 + Vector3.up * hy;
            Vector3 t2 = b2 + Vector3.up * hy;
            Vector3 t3 = b3 + Vector3.up * hy;

            CreateDashedLine(parent, "Edge_B0", b0, b1, mat, outRenderers);
            CreateDashedLine(parent, "Edge_B1", b1, b2, mat, outRenderers);
            CreateDashedLine(parent, "Edge_B2", b2, b3, mat, outRenderers);
            CreateDashedLine(parent, "Edge_B3", b3, b0, mat, outRenderers);

            CreateDashedLine(parent, "Edge_T0", t0, t1, mat, outRenderers);
            CreateDashedLine(parent, "Edge_T1", t1, t2, mat, outRenderers);
            CreateDashedLine(parent, "Edge_T2", t2, t3, mat, outRenderers);
            CreateDashedLine(parent, "Edge_T3", t3, t0, mat, outRenderers);

            CreateDashedLine(parent, "Edge_V0", b0, t0, mat, outRenderers);
            CreateDashedLine(parent, "Edge_V1", b1, t1, mat, outRenderers);
            CreateDashedLine(parent, "Edge_V2", b2, t2, mat, outRenderers);
            CreateDashedLine(parent, "Edge_V3", b3, t3, mat, outRenderers);
        }

        private static void BuildPrismDashedWireframe(Transform parent, Vector3 v0, Vector3 vA, Vector3 vB, float h, Material mat, List<Renderer> outRenderers)
        {
            Vector3 b0 = v0 + Vector3.up * 0.14f;
            Vector3 bA = vA + Vector3.up * 0.14f;
            Vector3 bB = vB + Vector3.up * 0.14f;

            Vector3 t0 = b0 + Vector3.up * h;
            Vector3 tA = bA + Vector3.up * h;
            Vector3 tB = bB + Vector3.up * h;

            CreateDashedLine(parent, "Tri_B_A", b0, bA, mat, outRenderers);
            CreateDashedLine(parent, "Tri_B_B", b0, bB, mat, outRenderers);
            CreateDashedLine(parent, "Tri_B_C", bA, bB, mat, outRenderers);

            CreateDashedLine(parent, "Tri_T_A", t0, tA, mat, outRenderers);
            CreateDashedLine(parent, "Tri_T_B", t0, tB, mat, outRenderers);
            CreateDashedLine(parent, "Tri_T_C", tA, tB, mat, outRenderers);

            CreateDashedLine(parent, "Tri_V_0", b0, t0, mat, outRenderers);
            CreateDashedLine(parent, "Tri_V_A", bA, tA, mat, outRenderers);
            CreateDashedLine(parent, "Tri_V_B", bB, tB, mat, outRenderers);
        }

        private static void BuildCylinderDashedWireframe(Transform parent, float radius, float h, Material mat, List<Renderer> outRenderers)
        {
            const int segs = 16;
            const float y0 = 0.14f;
            for (int i = 0; i < segs; i++)
            {
                if (i % 2 != 0) continue;
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, y0, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, y0, Mathf.Sin(a1) * radius);
                CreateDashedLine(parent, $"CylBot_{i}", p0, p1, mat, outRenderers, 1);
                CreateDashedLine(parent, $"CylTop_{i}", p0 + Vector3.up * h, p1 + Vector3.up * h, mat, outRenderers, 1);
            }

            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(ang) * radius, y0, Mathf.Sin(ang) * radius);
                CreateDashedLine(parent, $"CylVert_{i}", p, p + Vector3.up * h, mat, outRenderers);
            }
        }

        private static void CreateDashedLine(Transform parent, string prefix, Vector3 start, Vector3 end, Material mat, List<Renderer> outRenderers, int dashCount = 5)
        {
            Vector3 delta = end - start;
            float len = delta.magnitude;
            if (len < 0.05f) return;
            Vector3 dir = delta / len;
            Quaternion rot = Quaternion.LookRotation(dir);

            int count = Mathf.Max(1, dashCount);
            float step = len / count;
            float dashLen = count == 1 ? len : step * 0.58f;

            for (int i = 0; i < count; i++)
            {
                Vector3 center = start + dir * ((i + 0.5f) * step);
                GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"{prefix}_{i}";
                dash.transform.SetParent(parent, false);
                dash.transform.localPosition = center;
                dash.transform.localRotation = rot;
                dash.transform.localScale = new Vector3(0.08f, 0.08f, dashLen);
                Renderer r = dash.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                outRenderers?.Add(r);
                Object.DestroyImmediate(dash.GetComponent<Collider>());
            }
        }

        private static GameObject CreateVerticalWallBetween(Transform parent, string name, Vector3 p0, Vector3 p1, float height, float thickness, Material mat)
        {
            Vector3 mid = (p0 + p1) * 0.5f + Vector3.up * (height * 0.5f + 0.12f);
            float len = Vector3.Distance(p0, p1);
            Quaternion rot = Quaternion.LookRotation((p1 - p0).normalized, Vector3.up);

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = mid;
            wall.transform.localRotation = rot;
            wall.transform.localScale = new Vector3(thickness, height, len);
            wall.GetComponent<Renderer>().sharedMaterial = mat;
            return wall;
        }

        private static Mesh BuildTrianglePrismMesh(string meshName, Vector3 v0, Vector3 v1, Vector3 v2, float height)
        {
            string assetPath = $"{MeshDir}/{meshName}.asset";
            Mesh m = new Mesh { name = meshName };

            Vector3 b0 = new Vector3(v0.x, 0f, v0.z);
            Vector3 b1 = new Vector3(v1.x, 0f, v1.z);
            Vector3 b2 = new Vector3(v2.x, 0f, v2.z);

            // Pastikan urutan searah jarum jam bila dilihat dari atas (+Y)
            Vector3 cross = Vector3.Cross(b1 - b0, b2 - b0);
            if (cross.y < 0f)
            {
                Vector3 tmp = b1;
                b1 = b2;
                b2 = tmp;
            }

            Vector3 t0 = b0 + Vector3.up * height;
            Vector3 t1 = b1 + Vector3.up * height;
            Vector3 t2 = b2 + Vector3.up * height;

            m.vertices = new[]
            {
                t0, t1, t2, // Atas
                b0, b2, b1, // Bawah
                b0, b1, t1, t0, // Sisi 0-1
                b1, b2, t2, t1, // Sisi 1-2
                b2, b0, t0, t2  // Sisi 2-0
            };

            m.triangles = new[]
            {
                0, 1, 2,
                3, 4, 5,
                6, 7, 8, 6, 8, 9,
                10, 11, 12, 10, 12, 13,
                14, 15, 16, 14, 16, 17
            };

            m.RecalculateNormals();
            m.RecalculateBounds();

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(m, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(m, assetPath);
            return m;
        }

        private static GameObject CreateMeshObject(Transform parent, string name, Vector3 localPos, Mesh mesh, Material mat, bool withCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (withCollider && mesh != null)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            return go;
        }

        // =====================================================================
        // PATOK UKURAN LAPANGAN CO-OP
        // =====================================================================
        private static List<TextMeshPro> CreateFieldStake(
            Transform parent,
            string name,
            Vector3 localPos,
            float yawDeg,
            MaterialPalette mats,
            bool doubleSided)
        {
            GameObject stakeGo = new GameObject(name);
            stakeGo.transform.SetParent(parent, false);
            stakeGo.transform.localPosition = localPos;
            stakeGo.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            CreateBox(stakeGo.transform, "StakePost", new Vector3(0f, 0.72f, 0f), new Vector3(0.16f, 1.44f, 0.16f), mats.warmWood, false);
            CreateBox(stakeGo.transform, "StakePlate", new Vector3(0f, 1.38f, 0f), new Vector3(2.35f, 0.96f, 0.14f), mats.darkWood, false);

            var list = new List<TextMeshPro>();
            TextMeshPro front = CreateBoardText(stakeGo.transform, "StakeText_Front", new Vector3(0f, 1.38f, -0.09f), 2.75f, Color.white, new Vector2(2.15f, 0.84f));
            front.fontSizeMin = 1.4f;
            list.Add(front);

            if (doubleSided)
            {
                TextMeshPro back = CreateBoardText(stakeGo.transform, "StakeText_Back", new Vector3(0f, 1.38f, 0.09f), 2.75f, Color.white, new Vector2(2.15f, 0.84f));
                back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                back.fontSizeMin = 1.4f;
                list.Add(back);
            }

            return list;
        }

        // =====================================================================
        // PAPAN TULIS BLUEPRINT & KERTAS KEYPAD LANTAI
        // =====================================================================
        private static ChalkboardController BuildBlueprintChalkboard(
            Transform parent,
            string name,
            Vector3 pos,
            MaterialPalette mats,
            Material bpStage1,
            Material bpStage2)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox(root.transform, $"Leg_{(side < 0 ? "L" : "R")}", new Vector3(side * 3.55f, 3.05f, 0f), new Vector3(0.28f, 6.1f, 0.28f), mats.darkWood, true);
            }

            CreateBox(root.transform, "ChalkboardFrame", new Vector3(0f, 3.55f, 0f), new Vector3(7.90f, 5.75f, 0.22f), mats.warmWood, true);
            CreateBox(root.transform, "ChalkboardSlate", new Vector3(0f, 3.55f, -0.09f), new Vector3(7.42f, 5.26f, 0.08f), mats.chalkSlate, false);

            const float bpSize = 4.25f;
            Vector3 bpCenter = new Vector3(-1.26f, 3.74f, -0.145f);

            GameObject bpQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bpQuad.name = "BlueprintQuad";
            bpQuad.transform.SetParent(root.transform, false);
            bpQuad.transform.localPosition = bpCenter;
            bpQuad.transform.localScale = new Vector3(bpSize, bpSize, 1f);
            Renderer bpRend = bpQuad.GetComponent<Renderer>();
            ConfigureBlueprintMaterialQueue(bpStage1);
            ConfigureBlueprintMaterialQueue(bpStage2);
            bpRend.sharedMaterial = bpStage1;
            Object.DestroyImmediate(bpQuad.GetComponent<Collider>());

            if (mats.boardRightNote != null)
            {
                if (mats.boardRightNote.HasProperty("_QueueOffset")) mats.boardRightNote.SetFloat("_QueueOffset", -50f);
                mats.boardRightNote.renderQueue = 2950;
                EditorUtility.SetDirty(mats.boardRightNote);
                GameObject noteCard = GameObject.CreatePrimitive(PrimitiveType.Quad);
                noteCard.name = "RightNoteCard";
                noteCard.transform.SetParent(root.transform, false);
                noteCard.transform.localPosition = new Vector3(2.26f, 3.74f, -0.145f);
                noteCard.transform.localScale = new Vector3(2.68f, bpSize, 1f);
                noteCard.GetComponent<Renderer>().sharedMaterial = mats.boardRightNote;
                Object.DestroyImmediate(noteCard.GetComponent<Collider>());
            }

            if (mats.boardBottomStrip != null)
            {
                if (mats.boardBottomStrip.HasProperty("_QueueOffset")) mats.boardBottomStrip.SetFloat("_QueueOffset", -50f);
                mats.boardBottomStrip.renderQueue = 2950;
                EditorUtility.SetDirty(mats.boardBottomStrip);
                GameObject stripCard = GameObject.CreatePrimitive(PrimitiveType.Quad);
                stripCard.name = "BottomHintStrip";
                stripCard.transform.SetParent(root.transform, false);
                stripCard.transform.localPosition = new Vector3(0f, 1.15f, -0.145f);
                stripCard.transform.localScale = new Vector3(7.14f, 0.72f, 1f);
                stripCard.GetComponent<Renderer>().sharedMaterial = mats.boardBottomStrip;
                Object.DestroyImmediate(stripCard.GetComponent<Collider>());
            }

            TextMeshPro headerTxt = CreateBoardText(root.transform, "HeaderText", new Vector3(2.26f, 5.20f, -0.165f), 2.10f, new Color(0.23f, 0.12f, 0.05f), new Vector2(2.22f, 0.62f));
            headerTxt.fontSizeMin = 1.05f;
            TextMeshPro formulaTxt = CreateBoardText(root.transform, "FormulaText", new Vector3(2.26f, 3.60f, -0.165f), 2.25f, new Color(0.14f, 0.10f, 0.07f), new Vector2(2.36f, 2.15f));
            formulaTxt.fontSizeMin = 1.20f;
            TextMeshPro feedbackTxt = CreateBoardText(root.transform, "FeedbackText", new Vector3(0f, 1.15f, -0.165f), 1.42f, new Color(0.22f, 0.15f, 0.10f), new Vector2(6.40f, 0.58f));
            feedbackTxt.fontSizeMin = 1.05f;

            Transform checkRoot = Create3DCheckmark(root.transform, new Vector3(2.26f, 2.15f, -0.21f), mats.chalkCheck);
            Transform wrongRoot = Create3DCrossmark(root.transform, new Vector3(2.26f, 2.15f, -0.21f), mats.chalkWrong);

            var ctrl = root.AddComponent<ChalkboardController>();
            ctrl.ConfigureReferences(headerTxt, formulaTxt, feedbackTxt, checkRoot, wrongRoot);
            ctrl.ConfigureBlueprintReferences(bpRend, bpStage1, bpStage2, null);
            return ctrl;
        }

        private static PaperNumberGrid BuildKeypadPaperGrid(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            const int cols = 3;
            const int rows = 4;
            const float tileW = 2.05f;
            const float tileZ = 1.65f;
            float totalW = cols * tileW;
            float totalZ = rows * tileZ;

            CreateBox(root.transform, "PaperSheet_Backing", new Vector3(0f, 0.01f, 0f), new Vector3(totalW + 0.55f, 0.04f, totalZ + 0.55f), mats.notebookPaper, true);

            for (int c = 0; c <= cols; c++)
            {
                float x = -totalW * 0.5f + c * tileW;
                CreateBox(root.transform, $"GridVLine_{c}", new Vector3(x, 0.033f, 0f), new Vector3(0.055f, 0.01f, totalZ + 0.05f), mats.tileLine, false);
            }
            for (int r = 0; r <= rows; r++)
            {
                float z = -totalZ * 0.5f + r * tileZ;
                CreateBox(root.transform, $"GridHLine_{r}", new Vector3(0f, 0.033f, z), new Vector3(totalW + 0.05f, 0.01f, 0.055f), mats.tileLine, false);
            }

            int[] layout =
            {
                1, 2, 3,
                4, 5, 6,
                7, 8, 9,
                PaperNumberTile.BackspaceKeyCode, 0, PaperNumberTile.EnterKeyCode
            };

            var tiles = new List<PaperNumberTile>(layout.Length);
            for (int idx = 0; idx < layout.Length; idx++)
            {
                int keyCode = layout[idx];
                int col = idx % cols;
                int row = idx / cols;
                float x = (col - (cols - 1) * 0.5f) * tileW;
                float z = ((rows - 1) * 0.5f - row) * tileZ;

                string tileName = keyCode == PaperNumberTile.BackspaceKeyCode
                    ? "Tile_Backspace"
                    : (keyCode == PaperNumberTile.EnterKeyCode ? "Tile_Enter" : $"Tile_{keyCode}");

                GameObject tileGo = new GameObject(tileName);
                tileGo.transform.SetParent(root.transform, false);
                tileGo.transform.localPosition = new Vector3(x, 0.035f, z);

                TextMeshPro tmp;
                if (keyCode >= 0)
                {
                    GameObject numGo = new GameObject("NumberText");
                    numGo.transform.SetParent(tileGo.transform, false);
                    numGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                    numGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    tmp = numGo.AddComponent<TextMeshPro>();
                    tmp.text = keyCode.ToString();
                    tmp.fontSize = 9.5f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = new Color(0.14f, 0.22f, 0.34f);
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.rectTransform.sizeDelta = new Vector2(1.65f, 1.45f);
                }
                else
                {
                    bool isEnter = keyCode == PaperNumberTile.EnterKeyCode;
                    CreateBox(tileGo.transform, "KeyColorPatch", new Vector3(0f, -0.002f, 0f), new Vector3(tileW * 0.84f, 0.008f, tileZ * 0.78f), isEnter ? mats.keyEnterBg : mats.keyBackspaceBg, false);

                    GameObject labelGo = new GameObject("ActionText");
                    labelGo.transform.SetParent(tileGo.transform, false);
                    labelGo.transform.localPosition = new Vector3(0f, 0.013f, 0f);
                    labelGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    tmp = labelGo.AddComponent<TextMeshPro>();
                    tmp.text = isEnter ? "ENTER" : "HAPUS";
                    tmp.fontSize = 3.8f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = Color.white;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.rectTransform.sizeDelta = new Vector2(1.80f, 0.80f);
                }

                Transform polyHolder = CreatePencilCircleOverlay(tileGo.transform, "PencilCircle_Poly", 0.025f, mats.pencilPoly);
                Transform ollyHolder = CreatePencilCircleOverlay(tileGo.transform, "PencilCircle_Olly", 0.036f, mats.pencilOlly);

                PaperNumberTile tile = tileGo.AddComponent<PaperNumberTile>();
                string overrideTxt = keyCode == PaperNumberTile.BackspaceKeyCode ? "HAPUS" : (keyCode == PaperNumberTile.EnterKeyCode ? "ENTER" : null);
                tile.Configure(keyCode, new Vector2(tileW * 0.48f, tileZ * 0.48f), polyHolder, ollyHolder, tmp, overrideTxt);
                tiles.Add(tile);
            }

            PaperNumberGrid grid = root.AddComponent<PaperNumberGrid>();
            grid.SetTiles(tiles);
            grid.SetKeypadMode(true);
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
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(1.55f, 1.35f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            holder.SetActive(false);
            return holder.transform;
        }

        // =====================================================================
        // GENERATOR TEKSTUR BLUEPRINT PAPERCRAFT (4 FASE x 2 TAHAP)
        // =====================================================================
        private static Texture2D EnsureBlueprintTexture(string texPath, Chapter5SolidType type, int stageIdx)
        {
            Texture2D existingHiRes = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (existingHiRes != null && existingHiRes.width >= 1024)
            {
                TextureImporter existingTi = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (existingTi != null)
                {
                    bool dirty = false;
                    if (existingTi.textureType != TextureImporterType.Default) { existingTi.textureType = TextureImporterType.Default; dirty = true; }
                    if (!existingTi.alphaIsTransparency) { existingTi.alphaIsTransparency = true; dirty = true; }
                    if (!existingTi.sRGBTexture) { existingTi.sRGBTexture = true; dirty = true; }
                    if (existingTi.wrapMode != TextureWrapMode.Clamp) { existingTi.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                    if (!existingTi.mipmapEnabled) { existingTi.mipmapEnabled = true; dirty = true; }
                    if (existingTi.filterMode != FilterMode.Trilinear) { existingTi.filterMode = FilterMode.Trilinear; dirty = true; }
                    if (existingTi.anisoLevel < 8) { existingTi.anisoLevel = 8; dirty = true; }
                    if (existingTi.textureCompression != TextureImporterCompression.CompressedHQ) { existingTi.textureCompression = TextureImporterCompression.CompressedHQ; dirty = true; }
                    if (existingTi.maxTextureSize < 2048) { existingTi.maxTextureSize = 2048; dirty = true; }
                    if (dirty) existingTi.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            Color bgCream = new Color(0.95f, 0.93f, 0.86f, 1f);
            Color gridBlue = new Color(0.84f, 0.88f, 0.92f, 1f);
            Color inkNavy = new Color(0.08f, 0.20f, 0.38f, 1f);
            Color fillTint = stageIdx == 0
                ? new Color(0.76f, 0.88f, 0.96f, 1f)
                : new Color(0.96f, 0.84f, 0.44f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 10 || x >= size - 10 || y < 10 || y >= size - 10;
                    bool grid = (x % 32 == 0) || (y % 32 == 0);
                    tex.SetPixel(x, y, border ? inkNavy : (grid ? gridBlue : bgCream));
                }
            }

            // Gambar diagram jaring-jaring (Tahap 0: Lp) atau bangun ruang 3D terisi (Tahap 1: V)
            switch (type)
            {
                case Chapter5SolidType.Cube:
                    if (stageIdx == 0)
                    {
                        // Jaring-jaring kubus (6 persegi salib) di kiri + diagram kubus 3D di kanan atas
                        int s = 56;
                        int cx = 135;
                        int cy = 265;
                        DrawFilledRect(tex, cx, cy, s, s, fillTint, inkNavy);
                        DrawFilledRect(tex, cx - s, cy, s, s, fillTint, inkNavy);
                        DrawFilledRect(tex, cx + s, cy, s, s, fillTint, inkNavy);
                        DrawFilledRect(tex, cx + 2 * s, cy, s, s, fillTint, inkNavy);
                        DrawFilledRect(tex, cx, cy + s, s, s, fillTint, inkNavy);
                        DrawFilledRect(tex, cx, cy - s, s, s, fillTint, inkNavy);

                        // Mini kubus 3D isometrik di kanan-atas blueprint
                        DrawFilledRect(tex, 335, 300, 86, 86, fillTint, inkNavy);
                        DrawFilledRect(tex, 365, 330, 86, 86, new Color(0.84f, 0.92f, 0.98f, 1f), inkNavy);
                        DrawThickLine(tex, 335, 300, 365, 330, inkNavy, 2);
                        DrawThickLine(tex, 421, 300, 451, 330, inkNavy, 2);
                        DrawThickLine(tex, 335, 386, 365, 416, inkNavy, 2);
                        DrawThickLine(tex, 421, 386, 451, 416, inkNavy, 2);
                    }
                    else
                    {
                        DrawFilledRect(tex, 155, 195, 150, 150, fillTint, inkNavy);
                        DrawFilledRect(tex, 200, 240, 150, 150, new Color(0.98f, 0.90f, 0.56f, 1f), inkNavy);
                        DrawThickLine(tex, 155, 195, 200, 240, inkNavy, 3);
                        DrawThickLine(tex, 305, 195, 350, 240, inkNavy, 3);
                        DrawThickLine(tex, 155, 345, 200, 390, inkNavy, 3);
                        DrawThickLine(tex, 305, 345, 350, 390, inkNavy, 3);
                    }
                    break;

                case Chapter5SolidType.Cuboid:
                    if (stageIdx == 0)
                    {
                        DrawFilledRect(tex, 155, 245, 140, 84, fillTint, inkNavy);
                        DrawFilledRect(tex, 95, 245, 60, 84, fillTint, inkNavy);
                        DrawFilledRect(tex, 295, 245, 60, 84, fillTint, inkNavy);
                        DrawFilledRect(tex, 155, 329, 140, 60, fillTint, inkNavy);
                        DrawFilledRect(tex, 155, 185, 140, 60, fillTint, inkNavy);
                    }
                    else
                    {
                        DrawFilledRect(tex, 125, 205, 195, 120, fillTint, inkNavy);
                        DrawFilledRect(tex, 175, 250, 195, 120, new Color(0.98f, 0.90f, 0.56f, 1f), inkNavy);
                        DrawThickLine(tex, 125, 205, 175, 250, inkNavy, 3);
                        DrawThickLine(tex, 320, 205, 370, 250, inkNavy, 3);
                        DrawThickLine(tex, 125, 325, 175, 370, inkNavy, 3);
                        DrawThickLine(tex, 320, 325, 370, 370, inkNavy, 3);
                    }
                    break;

                case Chapter5SolidType.TriangularPrism:
                    if (stageIdx == 0)
                    {
                        // Tahap 1 (Volume): Diagram Prisma Segitiga Sama Kaki 3D (Tenda Kemah)
                        Color volGold = new Color(0.98f, 0.88f, 0.50f, 1f);
                        // Segitiga belakang
                        DrawThickLine(tex, 185, 225, 365, 225, inkNavy, 3);
                        DrawThickLine(tex, 185, 225, 275, 375, inkNavy, 3);
                        DrawThickLine(tex, 365, 225, 275, 375, inkNavy, 3);
                        // Segitiga depan
                        DrawThickLine(tex, 115, 175, 295, 175, inkNavy, 4);
                        DrawThickLine(tex, 115, 175, 205, 325, inkNavy, 4);
                        DrawThickLine(tex, 295, 175, 205, 325, inkNavy, 4);
                        // Rusuk penghubung kedalaman (tp) & garis tinggi segitiga (t△)
                        DrawThickLine(tex, 115, 175, 185, 225, inkNavy, 3);
                        DrawThickLine(tex, 295, 175, 365, 225, inkNavy, 3);
                        DrawThickLine(tex, 205, 325, 275, 375, inkNavy, 4);
                        // Garis tinggi vertikal t△ putus-putus
                        for (int y = 185; y < 318; y += 18) DrawThickLine(tex, 205, y, 205, y + 9, new Color(0.76f, 0.22f, 0.16f, 1f), 2);
                        DrawFilledRect(tex, 205, 175, 16, 16, volGold, inkNavy);
                    }
                    else
                    {
                        // Tahap 2 (Luas Permukaan): Jaring-Jaring Prisma Segitiga Sama Kaki (3 persegi panjang + 2 segitiga)
                        int rw = 104, rh = 110;
                        int cx = 204, cy = 225;
                        DrawFilledRect(tex, cx, cy, rw, rh, fillTint, inkNavy);         // Alas tengah (a x tp)
                        DrawFilledRect(tex, cx - rw, cy, rw, rh, fillTint, inkNavy);    // Sisi atap kiri (s x tp)
                        DrawFilledRect(tex, cx + rw, cy, rw, rh, fillTint, inkNavy);    // Sisi atap kanan (s x tp)
                        // Segitiga atas & bawah
                        DrawThickLine(tex, cx, cy + rh, cx + rw / 2, cy + rh + 72, inkNavy, 3);
                        DrawThickLine(tex, cx + rw, cy + rh, cx + rw / 2, cy + rh + 72, inkNavy, 3);
                        DrawThickLine(tex, cx, cy, cx + rw / 2, cy - 72, inkNavy, 3);
                        DrawThickLine(tex, cx + rw, cy, cx + rw / 2, cy - 72, inkNavy, 3);
                    }
                    break;

                case Chapter5SolidType.CylinderSilo:
                default:
                    if (stageIdx == 0)
                    {
                        // Tahap 1 (Luas Permukaan): Jaring-jaring Tabung (2 lingkaran tutup/alas + selimut persegi panjang) + diagram 3D mini
                        DrawFilledRect(tex, 80, 225, 220, 108, fillTint, inkNavy);
                        DrawFilledCircle(tex, 190, 382, 42, fillTint, inkNavy);
                        DrawFilledCircle(tex, 190, 174, 42, fillTint, inkNavy);
                        // Mini tabung 3D di kanan atas
                        DrawFilledRect(tex, 336, 290, 96, 112, fillTint, inkNavy);
                        DrawFilledCircle(tex, 384, 402, 48, new Color(0.84f, 0.92f, 0.98f, 1f), inkNavy);
                    }
                    else if (stageIdx == 1)
                    {
                        // Tahap 2 (Volume): Tabung 3D terisi penuh roda gigi emas
                        Color cylGold = new Color(0.98f, 0.88f, 0.52f, 1f);
                        DrawFilledRect(tex, 176, 190, 160, 175, fillTint, inkNavy);
                        DrawFilledCircle(tex, 256, 190, 80, fillTint, inkNavy);
                        DrawFilledCircle(tex, 256, 365, 80, cylGold, inkNavy);
                    }
                    else
                    {
                        // Tahap 3 (Luas 1 Bilah Baling-Baling Persegi Panjang)
                        DrawFilledRect(tex, 130, 215, 260, 125, new Color(0.95f, 0.82f, 0.56f, 1f), inkNavy);
                        DrawFilledCircle(tex, 95, 278, 28, new Color(0.84f, 0.68f, 0.44f, 1f), inkNavy);
                    }
                    break;
            }

            // Kotak putus-putus Jawaban di kanan-bawah tempat BlueprintAnswerText berada
            DrawFilledRect(tex, 285, 72, 175, 68, Color.white, inkNavy);

            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static void DrawFilledRect(Texture2D tex, int x0, int y0, int w, int h, Color fill, Color outline)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = x0; x < x0 + w; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    bool edge = (x - x0 < 3) || (x0 + w - 1 - x < 3) || (y - y0 < 3) || (y0 + h - 1 - y < 3);
                    tex.SetPixel(x, y, edge ? outline : fill);
                }
            }
        }

        private static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color fill, Color outline)
        {
            int r2 = r * r;
            int inner2 = (r - 3) * (r - 3);
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d2 <= r2)
                    {
                        tex.SetPixel(x, y, d2 >= inner2 ? outline : fill);
                    }
                }
            }
        }

        private static void DrawThickLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col, int radius)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        int x = px + dx;
                        int y = py + dy;
                        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                            tex.SetPixel(x, y, col);
                    }
                }
            }
        }

        // =====================================================================
        // NPC, PULAU, CHECKPOINT, & HELPER SCENE
        // =====================================================================
        private static TutorialNpc SetupIslandNpc(string name, Vector3 pos, GameObject prefab, MaterialPalette mats, string npcCleanTitle, string[] pages, bool isOfficer = false)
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

            Transform headCube = npc.transform.Find("Head_Cube") ?? npc.transform;
            Transform oldHat = headCube.Find("Mill_WorkerHat");
            if (oldHat != null) Object.DestroyImmediate(oldHat.gameObject);

            GameObject hat = new GameObject("Mill_WorkerHat");
            hat.transform.SetParent(headCube, false);
            hat.transform.localPosition = new Vector3(0f, 0.36f, 0f);

            if (isOfficer)
            {
                CreateBox(hat.transform, "OfficerCrown", new Vector3(0f, 0.14f, 0f), new Vector3(0.86f, 0.28f, 0.86f), mats.officerCapBlue, false);
                CreateBox(hat.transform, "OfficerVisor", new Vector3(0f, 0.02f, 0.48f), new Vector3(0.76f, 0.08f, 0.36f), mats.darkWood, false);
                CreateBox(hat.transform, "OfficerBadge", new Vector3(0f, 0.16f, 0.44f), new Vector3(0.22f, 0.22f, 0.06f), mats.goldPost, false);
            }
            else
            {
                GameObject brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                brim.name = "HatBrim";
                brim.transform.SetParent(hat.transform, false);
                brim.transform.localScale = new Vector3(1.10f, 0.04f, 1.10f);
                brim.GetComponent<Renderer>().sharedMaterial = mats.goldPost;
                Object.DestroyImmediate(brim.GetComponent<Collider>());
            }

            var tut = GetOrAddComponent<TutorialNpc>(npc);
            var fTitle = typeof(TutorialNpc).GetField("npcTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fTitle != null) fTitle.SetValue(tut, npcCleanTitle);

            var tutPages = new List<TutorialPage>();
            for (int i = 0; i < pages.Length; i++)
            {
                // Subjudul dikosongkan agar dialog NPC tampil bersih untuk pemain tanpa label 'Tahap 1/2'
                tutPages.Add(new TutorialPage(string.Empty, pages[i]));
            }
            var fPages = typeof(TutorialNpc).GetField("pages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fPages != null) fPages.SetValue(tut, tutPages);

            int missing = 0;
            PolyAndOlly.EditorTools.TearawayMateriUnityIntegrator.ApplyChapter5NpcMaterial(tut, ref missing);
            EditorUtility.SetDirty(tut);
            return tut;
        }

        private static void CreateIslandPlatform(Transform parent, string name, Vector3 centerPos, Vector3 scale, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = centerPos;

            CreateBox(root.transform, "GrassTop", Vector3.zero, scale, mats.hillGrass, true);
            CreateBox(root.transform, "EarthRim", new Vector3(0f, -1.25f, 0f), new Vector3(scale.x - 1.2f, 1.6f, scale.z - 1.2f), mats.hillEarthRim, false);
        }

        private static SimpleCheckpoint SetupCheckpoint(string name, Vector3 pos, Vector3 sp1, Vector3 sp2, int index, bool isInitial)
        {
            GameObject cpGo = GameObject.Find(name);
            if (cpGo == null) cpGo = new GameObject(name);
            cpGo.transform.position = pos;

            var col = GetOrAddComponent<BoxCollider>(cpGo);
            col.isTrigger = true;
            col.size = new Vector3(8f, 3f, 6f);

            var cp = GetOrAddComponent<SimpleCheckpoint>(cpGo);

            Transform p1 = cpGo.transform.Find("SpawnPoint_P1");
            if (p1 == null) { p1 = new GameObject("SpawnPoint_P1").transform; p1.SetParent(cpGo.transform, false); }
            p1.position = sp1;

            Transform p2 = cpGo.transform.Find("SpawnPoint_P2");
            if (p2 == null) { p2 = new GameObject("SpawnPoint_P2").transform; p2.SetParent(cpGo.transform, false); }
            p2.position = sp2;

            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(SimpleCheckpoint).GetField("spawnPointPlayer1", flags)?.SetValue(cp, p1);
            typeof(SimpleCheckpoint).GetField("spawnPointPlayer2", flags)?.SetValue(cp, p2);
            typeof(SimpleCheckpoint).GetField("checkpointIndex", flags)?.SetValue(cp, index);
            typeof(SimpleCheckpoint).GetField("isInitialCheckpoint", flags)?.SetValue(cp, isInitial);
            typeof(SimpleCheckpoint).GetField("requireBothPlayers", flags)?.SetValue(cp, false);
            return cp;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localScale = localScale;
            if (mat != null) box.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        private static TextMeshPro CreateBoardText(Transform parent, string name, Vector3 localPos, float fontSize, Color color, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 1.25f;
            tmp.fontSizeMax = fontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = sizeDelta;
            return tmp;
        }

        private static Transform Create3DCheckmark(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject root = new GameObject("ChalkCheckmark_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject shortBar = CreateBox(root.transform, "ShortArm", new Vector3(-0.22f, -0.08f, 0f), new Vector3(0.14f, 0.48f, 0.08f), mat, false);
            shortBar.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);

            GameObject longBar = CreateBox(root.transform, "LongArm", new Vector3(0.16f, 0.08f, 0f), new Vector3(0.14f, 0.92f, 0.08f), mat, false);
            longBar.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);

            root.SetActive(false);
            return root.transform;
        }

        private static Transform Create3DCrossmark(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject root = new GameObject("ChalkCrossmark_3D");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject barA = CreateBox(root.transform, "CrossA", Vector3.zero, new Vector3(0.14f, 0.88f, 0.08f), mat, false);
            barA.transform.localRotation = Quaternion.Euler(0f, 0f, 42f);

            GameObject barB = CreateBox(root.transform, "CrossB", Vector3.zero, new Vector3(0.14f, 0.88f, 0.08f), mat, false);
            barB.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);

            root.SetActive(false);
            return root.transform;
        }

        private static void SetupAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.64f, 0.70f);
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
                "Chapter5_World_Root", "Chapter5_Managers",
                "Checkpoint_1_Phase2", "Checkpoint_2_Phase3", "Checkpoint_3_Phase4",
                "NPC_Bagas_1", "NPC_Rina_2", "NPC_Dedi_2", "NPC_Dedi_3", "NPC_Surya_3", "NPC_Surya_4",
                "Portal_To_SC_MainMenu"
            };
            foreach (string n in generatedNames)
            {
                GameObject existing = GameObject.Find(n);
                if (existing != null) Object.DestroyImmediate(existing);
            }
        }

        private static void ConfigureCoreTemplateObjects()
        {
            GameObject poly = GameObject.Find("Poly");
            if (poly != null) poly.transform.position = new Vector3(-1.6f, 0.25f, -2.5f);

            GameObject olly = GameObject.Find("Olly");
            if (olly != null) olly.transform.position = new Vector3(1.6f, 0.25f, -2.5f);

            GameObject arenaFloor = GameObject.Find("Environment_Root/Arena_Floor");
            if (arenaFloor != null) arenaFloor.SetActive(false);

            GameObject killZone = GameObject.Find("Environment_Root/SafetyKillZone");
            if (killZone != null)
            {
                killZone.transform.position = new Vector3(67f, -5.5f, 24f);
                var bc = killZone.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.isTrigger = true;
                    bc.size = new Vector3(340f, 4f, 240f);
                }
            }
        }

        private static Texture2D SyncBlenderTextureToAssets(string filename, bool repeatWrap, bool alphaTransparent)
        {
            string src = Path.Combine(BlenderTexDir, filename);
            string dst = $"{TexDir}/{filename}";
            if (File.Exists(src))
            {
                File.Copy(src, dst, overwrite: true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            }
            TextureImporter ti = AssetImporter.GetAtPath(dst) as TextureImporter;
            if (ti != null)
            {
                bool changed = false;
                if (ti.alphaIsTransparency != alphaTransparent) { ti.alphaIsTransparency = alphaTransparent; changed = true; }
                if (!ti.sRGBTexture) { ti.sRGBTexture = true; changed = true; }
                TextureWrapMode targetWrap = repeatWrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (ti.wrapMode != targetWrap) { ti.wrapMode = targetWrap; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
        }

        private static void ConfigureModelFbxImport(string fbxPath, bool keepGenericRig = false)
        {
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;
            bool changed = false;
            if (!Mathf.Approximately(mi.globalScale, 1f)) { mi.globalScale = 1f; changed = true; }
            if (!mi.useFileScale) { mi.useFileScale = true; changed = true; }
            if (mi.addCollider) { mi.addCollider = false; changed = true; }
            if (keepGenericRig && mi.animationType != ModelImporterAnimationType.Generic)
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }
            if (changed) mi.SaveAndReimport();
        }

        private static void MapBlenderMaterials(Transform root, Dictionary<string, Material> matMap)
        {
            foreach (Renderer rend in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] shared = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                {
                    if (shared[m] == null) continue;
                    string key = shared[m].name;
                    int instIdx = key.IndexOf(" (Instance)", System.StringComparison.Ordinal);
                    if (instIdx >= 0) key = key.Substring(0, instIdx);
                    if (matMap.TryGetValue(key, out Material replacement) && replacement != null)
                    {
                        shared[m] = replacement;
                        changed = true;
                    }
                }
                if (changed) rend.sharedMaterials = shared;
            }
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform hit = FindDeepChild(parent.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }

        private static List<Transform> CollectNamedChildren(Transform root, string prefix)
        {
            var matches = new List<Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    matches.Add(t);
            }
            matches.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return matches;
        }

        private static void BuildFoothillWindmillBackground(Transform parent, MaterialPalette mats)
        {
            GameObject bgRoot = new GameObject("Background_WindmillHills");
            bgRoot.transform.SetParent(parent, false);

            var hillSpecs = new (Vector3 pos, float hillRadius, float hillH, float millH, float millR, float bladeLen)[]
            {
                (new Vector3(-24f, -1.5f, 52f), 14f, 6.2f, 7.2f, 1.5f, 3.4f),
                (new Vector3(-4f,  -1.5f, 64f), 16f, 8.0f, 8.2f, 1.6f, 3.8f),
                (new Vector3(22f,  -1.5f, 54f), 13f, 5.4f, 6.6f, 1.4f, 3.2f),
                (new Vector3(64f,  -1.5f, 60f), 15f, 7.2f, 7.6f, 1.5f, 3.6f),
                (new Vector3(104f, -1.5f, 74f), 13f, 6.0f, 6.8f, 1.4f, 3.2f),
                (new Vector3(138f, -1.5f, 80f), 16f, 8.2f, 8.4f, 1.6f, 3.8f),
            };

            for (int i = 0; i < hillSpecs.Length; i++)
            {
                var h = hillSpecs[i];
                GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mound.name = $"HillMound_{i + 1}";
                mound.transform.SetParent(bgRoot.transform, false);
                mound.transform.position = h.pos;
                mound.transform.localScale = new Vector3(h.hillRadius * 2f, h.hillH, h.hillRadius * 1.6f);
                mound.GetComponent<Renderer>().sharedMaterial = mats.hillGrass;
                Object.DestroyImmediate(mound.GetComponent<Collider>());

                BuildWindmillStructure(
                    bgRoot.transform,
                    $"DistantWindmill_{i + 1}",
                    new Vector3(h.pos.x, h.pos.y + h.hillH * 0.45f, h.pos.z),
                    h.millH,
                    h.millR,
                    h.bladeLen,
                    mats);
            }
        }

        private static void BuildFoothillIslandFences(Transform parent, Vector3 center, float halfX, float halfZ, MaterialPalette mats)
        {
            GameObject fenceRoot = new GameObject("Island1_PerimeterFences");
            fenceRoot.transform.SetParent(parent, false);
            fenceRoot.transform.position = center;

            // Pagar kayu rendah di tepi belakang (+Z) dan pojok kanan depan/belakang (membiarkan akses jembatan kanan Z = -4..+4 terbuka!)
            CreateBox(fenceRoot.transform, "Fence_North", new Vector3(0f, 0.45f, halfZ), new Vector3(halfX * 1.8f, 0.85f, 0.25f), mats.warmWood, false);
            CreateBox(fenceRoot.transform, "Fence_EastNorth", new Vector3(halfX, 0.45f, 13.5f), new Vector3(0.25f, 0.85f, 14.0f), mats.warmWood, false);
            CreateBox(fenceRoot.transform, "Fence_EastSouth", new Vector3(halfX, 0.45f, -13.5f), new Vector3(0.25f, 0.85f, 14.0f), mats.warmWood, false);
            CreateBox(fenceRoot.transform, "Fence_West", new Vector3(-halfX, 0.45f, 0f), new Vector3(0.25f, 0.85f, halfZ * 1.75f), mats.warmWood, false);
        }

        private static void BuildIsland1PosOffice(Transform parent, Vector3 pos)
        {
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PosOfficeFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter5RevisiBuilder] Model FBX Kantor Pos tidak ditemukan di {PosOfficeFbxPath}!");
                return;
            }

            GameObject root = new GameObject("Island1_PosOffice_Building");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject modelPivot = new GameObject("PosOffice_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            modelPivot.transform.localScale = Vector3.one * 1.15f;

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "PosOffice_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Pos_Kraft", EnsureMatteSolidMat("Mat_Ch5_Pos_Kraft", "#B5895A") },
                { "Mat_Pos_KraftLight", EnsureMatteSolidMat("Mat_Ch5_Pos_KraftLight", "#C69A6B") },
                { "Mat_Pos_KraftDark", EnsureMatteSolidMat("Mat_Ch5_Pos_KraftDark", "#8A603A") },
                { "Mat_Pos_Red", EnsureMatteSolidMat("Mat_Ch5_Pos_Red", "#C8423B") },
                { "Mat_Pos_Salmon", EnsureMatteSolidMat("Mat_Ch5_Pos_Salmon", "#DD665B") },
                { "Mat_Pos_Crimson", EnsureMatteSolidMat("Mat_Ch5_Pos_Crimson", "#9C2F2A") },
                { "Mat_Pos_Blue", EnsureMatteSolidMat("Mat_Ch5_Pos_Blue", "#2E6FB2") },
                { "Mat_Pos_BlueDark", EnsureMatteSolidMat("Mat_Ch5_Pos_BlueDark", "#1D4E83") },
                { "Mat_Pos_BlueLight", EnsureMatteSolidMat("Mat_Ch5_Pos_BlueLight", "#72B2E8") },
                { "Mat_Pos_Navy", EnsureMatteSolidMat("Mat_Ch5_Pos_Navy", "#122338") },
                { "Mat_Pos_Yellow", EnsureMatteSolidMat("Mat_Ch5_Pos_Yellow", "#E8BD35") },
                { "Mat_Pos_Tan", EnsureMatteSolidMat("Mat_Ch5_Pos_Tan", "#D9B356") },
                { "Mat_Pos_GreenSign", EnsureMatteSolidMat("Mat_Ch5_Pos_GreenSign", "#84A352") },
                { "Mat_Pos_MintTile", EnsureMatteSolidMat("Mat_Ch5_Pos_MintTile", "#C3D8C0") },
                { "Mat_Pos_OliveTile", EnsureMatteSolidMat("Mat_Ch5_Pos_OliveTile", "#C6B442") },
                { "Mat_Pos_White", EnsureMatteSolidMat("Mat_Ch5_Pos_White", "#F2EFE9") },
            };
            MapBlenderMaterials(fbxGo.transform, matMap);

            // Collider tapak dasar + badan bangunan & kios samping agar pemain dapat berkeliling tanpa menembus dinding
            GameObject baseCol = new GameObject("PosOffice_BaseCollider");
            baseCol.transform.SetParent(modelPivot.transform, false);
            baseCol.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            baseCol.AddComponent<BoxCollider>().size = new Vector3(6.80f, 0.22f, 5.10f);

            GameObject bodyCol = new GameObject("PosOffice_BodyCollider");
            bodyCol.transform.SetParent(modelPivot.transform, false);
            bodyCol.transform.localPosition = new Vector3(0f, 2.45f, 0.10f);
            bodyCol.AddComponent<BoxCollider>().size = new Vector3(6.15f, 4.45f, 4.25f);
        }

        private static Material EnsureMatteSolidMat(string name, string hexColor)
        {
            if (!ColorUtility.TryParseHtmlString(hexColor, out Color col))
                col = Color.white;
            Material mat = EnsureLitMat(name, col);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            mat.mainTexture = null;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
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

        private static Material EnsureLitTexturedMat(string name, Texture2D tex, Color tint, Vector2 tiling, float smoothness = 0.25f)
        {
            Material mat = EnsureLitMat(name, tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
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
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureTransparentMat(string name, Texture2D tex, Color tint, bool isCutout)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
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
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", isCutout ? 1f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static void EnsureDirectory(string assetDir)
        {
            if (!Directory.Exists(assetDir))
            {
                Directory.CreateDirectory(assetDir);
                AssetDatabase.Refresh();
            }
        }

        private static string[] GetPhase3NpcDialoguePages()
        {
            return new[]
            {
                "Kalian sudah tiba di puncak Bukit Kincir Utama! Lihat ke belakang sana — Kertas Ajaib terakhir tersangkut tinggi di puncak Pohon Raksasa!",
                "Tahap 1 — Bangun Menara: cek jari-jari (r) di lantai fondasi dan tinggi menara (t) pada perancah, lalu hitung luas permukaan tabung (π = 22/7):\n\nLp = 2 × π × r × (r + t)",
                "Tahap 2 — Rakit Roda Gigi & Rumah Rotor: hitung volume tabung (V = π × r² × t) untuk mengisi menara dan menyiapkan poros hub baling-baling di puncak menara!",
                "Tahap 3 — Pasang 4 Baling-Baling: lihat ukuran Panjang (p) & Lebar (l) 1 bilah persegi panjang di papan tulis, lalu hitung luasnya (L = p × l)! Setelah 4 bilah terpasang dan kincir berputar, daya mengalir ke Mesin Vacuum (Dash Kebawah tombol merah ON/OFF, P1 slider & P2 selang)!"
            };
        }

        private static void ConfigureBlueprintMaterialQueue(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_QueueOffset")) mat.SetFloat("_QueueOffset", -50f);
            mat.renderQueue = 2950;
            EditorUtility.SetDirty(mat);
        }

        private static List<Transform> CollectRotorBlades(Transform rotorHub)
        {
            var blades = new List<Transform>();
            if (rotorHub == null) return blades;
            foreach (Transform t in rotorHub.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.parent == rotorHub && t.name.StartsWith("Rotor_Blade_", System.StringComparison.OrdinalIgnoreCase))
                {
                    blades.Add(t);
                }
            }
            blades.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return blades;
        }

        [MenuItem("Tools/Chapter5/Patch - Tambah Tahap 3 Baling Kincir (Non-Destruktif)", priority = 15)]
        public static void ApplyPhase3BladeStagePatchToActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            ConfigureModelFbxImport(MillTowerFbxPath);
            GameObject existingPlot3Go = GameObject.Find("Plot_Phase3_CylinderSilo");
            if (existingPlot3Go == null || FindDeepChild(existingPlot3Go.transform, "Rotor_BladeBatten_0_0") == null)
            {
                AssetDatabase.ImportAsset(MillTowerFbxPath, ImportAssetOptions.ForceUpdate);
            }

            EnsureDirectory(TexDir);
            EnsureDirectory(MatDir);

            string bpCyl3Path = $"{TexDir}/Tex_Ch5_Bp_Cylinder_3.png";
            if (File.Exists(bpCyl3Path)) AssetDatabase.ImportAsset(bpCyl3Path, ImportAssetOptions.ForceUpdate);
            Texture2D bpCyl3Tex = EnsureBlueprintTexture(bpCyl3Path, Chapter5SolidType.CylinderSilo, 2);
            Material bpCyl3Mat = EnsureTransparentMat("Mat_Ch5_Bp_Cylinder3", bpCyl3Tex, Color.white, true);
            ConfigureBlueprintMaterialQueue(bpCyl3Mat);

            Texture2D kraftTex = SyncBlenderTextureToAssets("Tex_Ch5_Cardboard_Kraft.png", repeatWrap: true, alphaTransparent: false);
            Texture2D fluteTex = SyncBlenderTextureToAssets("Tex_Ch5_Cardboard_CorrugatedEdge.png", repeatWrap: true, alphaTransparent: false);
            Material matCardboard = EnsureLitTexturedMat("Mat_Ch5_Pigeon_Cardboard", kraftTex, new Color(0.98f, 0.96f, 0.92f), new Vector2(1.5f, 1.5f), 0.14f);
            Material matCardboardDark = EnsureLitTexturedMat("Mat_Ch5_Pigeon_CardboardDark", kraftTex, new Color(0.76f, 0.69f, 0.60f), new Vector2(1.5f, 1.5f), 0.12f);
            Material matFlute = EnsureLitTexturedMat("Mat_Ch5_Pigeon_CorrugatedEdge", fluteTex, Color.white, new Vector2(3.5f, 1.0f), 0.10f);

            GameObject board3Go = GameObject.Find("Chalkboard_Phase3");
            if (board3Go != null)
            {
                var board3 = board3Go.GetComponent<ChalkboardController>();
                if (board3 != null)
                {
                    board3.SetBlueprintStage3Material(bpCyl3Mat);
                    EditorUtility.SetDirty(board3);
                }
            }

            GameObject plot3Go = GameObject.Find("Plot_Phase3_CylinderSilo");
            if (plot3Go != null)
            {
                var bladeMatMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
                {
                    { "Mat_Mill_Cardboard", matCardboard },
                    { "Mat_Mill_CardboardDark", matCardboardDark },
                    { "Mat_Mill_CorrugatedEdge", matFlute },
                };

                Transform rotorHub = FindDeepChild(plot3Go.transform, "Tower_WindmillRotor_Hub");
                if (rotorHub != null)
                {
                    MapBlenderMaterials(rotorHub, bladeMatMap);
                }

                var blades = CollectRotorBlades(rotorHub);
                var plot3 = plot3Go.GetComponent<Chapter5SolidPlot>();
                if (plot3 != null)
                {
                    var soPlot = new SerializedObject(plot3);
                    soPlot.Update();
                    SerializedProperty bladesProp = soPlot.FindProperty("millRotorBlades");
                    if (bladesProp != null)
                    {
                        bladesProp.ClearArray();
                        for (int i = 0; i < blades.Count; i++)
                        {
                            bladesProp.InsertArrayElementAtIndex(i);
                            bladesProp.GetArrayElementAtIndex(i).objectReferenceValue = blades[i];
                        }
                    }
                    soPlot.ApplyModifiedPropertiesWithoutUndo();
                    plot3.ResetToInitialWireframeState();
                    EditorUtility.SetDirty(plot3);
                }
            }

            GameObject p3Go = GameObject.Find("Phase_3_Manager");
            if (p3Go != null)
            {
                var p3 = p3Go.GetComponent<Chapter5PhaseInstance>();
                if (p3 != null)
                {
                    p3.ApplyPresetByIndex(0);
                    var soP3 = new SerializedObject(p3);
                    soP3.Update();
                    SerializedProperty praiseProp = soP3.FindProperty("customVolumePraise");
                    if (praiseProp != null && praiseProp.stringValue == "Benar! Mesin roda gigi terakit, baling-baling berputar kencang, dan daya mengalir lewat kabel ke Mesin Vacuum!")
                    {
                        praiseProp.stringValue = "Benar! Mesin roda gigi & rumah rotor terakit! Sekarang hitung luas 1 baling-baling untuk memasang ke-4 bilahnya!";
                    }
                    soP3.ApplyModifiedPropertiesWithoutUndo();
                    p3.PopulateDefaultEditableTextsIfEmpty();
                    EditorUtility.SetDirty(p3);
                }
            }

            GameObject npc3Go = GameObject.Find("NPC_Surya_3");
            if (npc3Go != null)
            {
                var tut = npc3Go.GetComponent<TutorialNpc>();
                if (tut != null)
                {
                    string[] dlg = GetPhase3NpcDialoguePages();
                    var soNpc = new SerializedObject(tut);
                    soNpc.Update();
                    SerializedProperty pagesProp = soNpc.FindProperty("pages");
                    if (pagesProp != null)
                    {
                        pagesProp.ClearArray();
                        for (int i = 0; i < dlg.Length; i++)
                        {
                            pagesProp.InsertArrayElementAtIndex(i);
                            SerializedProperty elem = pagesProp.GetArrayElementAtIndex(i);
                            SerializedProperty titleProp = elem.FindPropertyRelative("pageTitle");
                            SerializedProperty contentProp = elem.FindPropertyRelative("pageContent");
                            if (titleProp != null) titleProp.stringValue = string.Empty;
                            if (contentProp != null) contentProp.stringValue = dlg[i];
                        }
                    }
                    soNpc.ApplyModifiedPropertiesWithoutUndo();
                    int missingSpread = 0;
                    PolyAndOlly.EditorTools.TearawayMateriUnityIntegrator.ApplyChapter5NpcMaterial(tut, ref missingSpread);
                    EditorUtility.SetDirty(tut);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=green>[Chapter5RevisiBuilder]</color> Patch non-destruktif Tahap 3 Baling-Baling Kincir selesai diterapkan ke SC_Chapter5-Revisi.unity!");
        }
    }
}
