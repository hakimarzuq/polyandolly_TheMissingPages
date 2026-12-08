using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using PolyAndOlly.EditorTools;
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
        private const string WellTexDir = "Assets/Assets/Textures/Chapter4/Well";
        private const string WellFbxPath = "Assets/Assets/Models/Chapter4/Well_Sumur_Parts.fbx";
        private const string BoardTexDir = "Assets/Assets/Textures/Chapter4/Chalkboard";
        private const string KraftBackingTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Board_KraftBacking.png";
        private const string RightNoteCardTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Board_RightNoteCard.png";
        private const string BottomStripTexPath = "Assets/Resources/UI/TearawayUI/InGameHUD/hud_action_tag_cream.png";
        private const string Persegi1TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_Persegi_K.png";
        private const string PersegiPanjang2TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_PersegiPanjang_L.png";
        private const string Sumur1TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_SelimutTabung.png";
        private const string Sumur2TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_Lingkaran_L.png";
        private const string PondTexDir = "Assets/Assets/Textures/Chapter4/Pond";
        private const string PondFbxPath = "Assets/Assets/Models/Chapter4/Pond_Kolam_Parts.fbx";
        private const string PondBlockLpTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_LuasPermukaanBalokCor.png";
        private const string PondSiku1TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_SegitigaSiku_K.png";
        private const string PondBrickTexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_BalokBataKolam.png";
        private const string PondSiku2TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_SegitigaSiku_L.png";
        private const string PondSamaKaki1TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_SegitigaKaki_K.png";
        private const string PondSamaKaki2TexPath = "Assets/Assets/Textures/Chapter4/Chalkboard/Tex_Ch4_Mat_SegitigaKaki_L.png";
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
            public Material blueprintPersegi1;
            public Material blueprintPersegiPanjang2;
            public Material blueprintSumur1;
            public Material blueprintSumur2;
            public Material blueprintPondBlockLp;
            public Material blueprintPondSiku1;
            public Material blueprintPondBrick;
            public Material blueprintPondSiku2;
            public Material blueprintPondSamaKaki1;
            public Material blueprintPondSamaKaki2;
            public Material boardRightNote;
            public Material boardBottomStrip;
            public Material keyBackspaceBg;
            public Material keyEnterBg;
            public Material keyIconWhite;
            public Material wellEarth;
            public Material wellWater;
            public Material wellStoneWarm;
            public Material wellStoneCool;
            public Material wellStoneRim;
            public Material wellMortar;
            public Material wellWoodWarm;
            public Material wellWoodDark;
            public Material wellWoodShingle;
            public Material wellRope;
            public Material wellIron;
            public Material pondMudDeep;
            public Material pondConcrete;
            public Material pondConcreteCurb;
            public Material pondDeckPlankAlt;
            public Material liquidWater;
            public Material pondMarkerYellow;
            public Material pondFishOrange;
            public Material pondFishGold;
            public Material pondFishCyan;
            public Material pondFishWhite;
            public Material pondFishEye;
            public Material pondPumpBlue;
            public Material pondPumpCyan;
            public Material pondPumpLight;
            public Material pondCardboard;
            public Material pondPumpArrow;
            public Material pondPumpHose;
        }

        [MenuItem("Tools/Chapter4/Build All Chapter 4 Revisi")]
        public static void BuildAll()
        {
            EnsureDirectory(TexDir);
            EnsureDirectory(WellTexDir);
            EnsureDirectory(PondTexDir);
            EnsureDirectory(MatDir);
            EnsureDirectory(MeshDir);

            Texture2D pencilTex = EnsurePencilCircleTexture();
            Texture2D paperTex = EnsureNotebookGridTexture();
            EnsureRepeatTexture(KraftBackingTexPath);
            ConfigureBlueprintTextureImport(RightNoteCardTexPath);
            ConfigureBlueprintTextureImport(BottomStripTexPath);
            ConfigureBlueprintTextureImport(Persegi1TexPath);
            ConfigureBlueprintTextureImport(PersegiPanjang2TexPath);
            ConfigureBlueprintTextureImport(Sumur1TexPath);
            ConfigureBlueprintTextureImport(Sumur2TexPath);
            ConfigureBlueprintTextureImport(PondBlockLpTexPath);
            ConfigureBlueprintTextureImport(PondSiku1TexPath);
            ConfigureBlueprintTextureImport(PondBrickTexPath);
            ConfigureBlueprintTextureImport(PondSiku2TexPath);
            ConfigureBlueprintTextureImport(PondSamaKaki1TexPath);
            ConfigureBlueprintTextureImport(PondSamaKaki2TexPath);
            ConfigureModelFbxImport(WellFbxPath);
            ConfigureModelFbxImport(PondFbxPath);
            MaterialPalette mats = BuildMaterials(pencilTex, paperTex);

            BuildScene(mats);
        }

        private static void ConfigureBlueprintTextureImport(string texPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti == null) return;
            bool changed = false;
            if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; changed = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
            if (!ti.sRGBTexture) { ti.sRGBTexture = true; changed = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; changed = true; }
            if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; changed = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }
            if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
            if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
            if (changed) ti.SaveAndReimport();
        }

        private static void ConfigureModelFbxImport(string fbxPath)
        {
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;
            bool changed = false;
            if (!Mathf.Approximately(mi.globalScale, 1f)) { mi.globalScale = 1f; changed = true; }
            if (!mi.useFileScale) { mi.useFileScale = true; changed = true; }
            if (mi.addCollider) { mi.addCollider = false; changed = true; }
            if (changed) mi.SaveAndReimport();
        }

        private static Texture2D EnsureRepeatTexture(string texPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti != null)
            {
                bool changed = false;
                if (!ti.sRGBTexture) { ti.sRGBTexture = true; changed = true; }
                if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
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

            Texture2D kraftBoardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(KraftBackingTexPath);
            Texture2D rightCardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RightNoteCardTexPath);
            Texture2D bottomStripTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BottomStripTexPath);
            Texture2D persegi1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Persegi1TexPath);
            Texture2D persegiPanjang2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PersegiPanjang2TexPath);
            Texture2D sumur1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Sumur1TexPath);
            Texture2D sumur2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Sumur2TexPath);
            Texture2D pondBlockLpTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondBlockLpTexPath);
            Texture2D pondSiku1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondSiku1TexPath);
            Texture2D pondBrickTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondBrickTexPath);
            Texture2D pondSiku2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondSiku2TexPath);
            Texture2D pondSamaKaki1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondSamaKaki1TexPath);
            Texture2D pondSamaKaki2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PondSamaKaki2TexPath);
            Texture2D wellStoneTex = EnsureRepeatTexture($"{WellTexDir}/Tex_Well_StoneGrain.png");
            Texture2D wellWoodTex = EnsureRepeatTexture($"{WellTexDir}/Tex_Well_WoodGrain.png");
            Texture2D wellRopeTex = EnsureRepeatTexture($"{WellTexDir}/Tex_Well_Rope.png");
            Texture2D wellWaterTex = EnsureRepeatTexture($"{WellTexDir}/Tex_Well_Water.png");
            Texture2D wellEarthTex = EnsureRepeatTexture($"{WellTexDir}/Tex_Well_Earth.png");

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
                chalkSlate = kraftBoardTex != null
                    ? EnsureLitTexturedMat("Mat_Ch4_ChalkSlate", kraftBoardTex, Color.white, new Vector2(3f, 2f))
                    : EnsureLitMat("Mat_Ch4_ChalkSlate", new Color(0.66f, 0.49f, 0.34f)),
                chalkCheck = EnsureUnlitSolidMat("Mat_Ch4_ChalkCheck", new Color(0.14f, 0.76f, 0.28f)),
                chalkWrong = EnsureUnlitSolidMat("Mat_Ch4_ChalkWrong", new Color(0.86f, 0.18f, 0.18f)),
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
                lanternWarmGlow = EnsureUnlitSolidMat("Mat_Ch4_LanternWarm", new Color(1.0f, 0.86f, 0.38f)),
                blueprintPersegi1 = EnsureTransparentMat("Mat_Ch4_Blueprint_Persegi1", persegi1Tex, Color.white, true),
                blueprintPersegiPanjang2 = EnsureTransparentMat("Mat_Ch4_Blueprint_PersegiPanjang2", persegiPanjang2Tex, Color.white, true),
                blueprintSumur1 = EnsureTransparentMat("Mat_Ch4_Blueprint_Sumur1", sumur1Tex, Color.white, true),
                blueprintSumur2 = EnsureTransparentMat("Mat_Ch4_Blueprint_Sumur2", sumur2Tex, Color.white, true),
                blueprintPondBlockLp = EnsureTransparentMat("Mat_Ch4_Blueprint_BalokCorLp", pondBlockLpTex, Color.white, true),
                blueprintPondSiku1 = EnsureTransparentMat("Mat_Ch4_Blueprint_KolamSiku1", pondSiku1Tex, Color.white, true),
                blueprintPondBrick = EnsureTransparentMat("Mat_Ch4_Blueprint_BalokBataKolam", pondBrickTex, Color.white, true),
                blueprintPondSiku2 = EnsureTransparentMat("Mat_Ch4_Blueprint_KolamSiku2", pondSiku2Tex, Color.white, true),
                blueprintPondSamaKaki1 = EnsureTransparentMat("Mat_Ch4_Blueprint_KolamSamaKaki1", pondSamaKaki1Tex, Color.white, true),
                blueprintPondSamaKaki2 = EnsureTransparentMat("Mat_Ch4_Blueprint_KolamSamaKaki2", pondSamaKaki2Tex, Color.white, true),
                boardRightNote = EnsureTransparentMat("Mat_Ch4_Board_RightNoteCard", rightCardTex, Color.white, true),
                boardBottomStrip = EnsureTransparentMat("Mat_Ch4_Board_BottomStrip", bottomStripTex, Color.white, true),
                keyBackspaceBg = EnsureUnlitSolidMat("Mat_Ch4_KeyBackspaceBg", new Color(0.86f, 0.24f, 0.22f)),
                keyEnterBg = EnsureUnlitSolidMat("Mat_Ch4_KeyEnterBg", new Color(0.14f, 0.62f, 0.28f)),
                keyIconWhite = EnsureUnlitSolidMat("Mat_Ch4_KeyIconWhite", Color.white),
                wellEarth = EnsureLitTexturedMat("Mat_Ch4_WellEarth", wellEarthTex, new Color(0.76f, 0.70f, 0.64f), new Vector2(3f, 3f)),
                wellWater = EnsureLitTexturedMat("Mat_Ch4_WellWater", wellWaterTex, new Color(0.75f, 0.98f, 1.0f), new Vector2(2f, 2f), smoothness: 0.90f),
                wellStoneWarm = EnsureLitTexturedMat("Mat_Ch4_WellStoneWarm", wellStoneTex, new Color(0.86f, 0.82f, 0.76f), Vector2.one, smoothness: 0.16f),
                wellStoneCool = EnsureLitTexturedMat("Mat_Ch4_WellStoneCool", wellStoneTex, new Color(0.70f, 0.73f, 0.77f), Vector2.one, smoothness: 0.16f),
                wellStoneRim = EnsureLitTexturedMat("Mat_Ch4_WellStoneRim", wellStoneTex, new Color(0.92f, 0.88f, 0.81f), Vector2.one, smoothness: 0.18f),
                wellMortar = EnsureLitMat("Mat_Ch4_WellMortar", new Color(0.16f, 0.15f, 0.14f)),
                wellWoodWarm = EnsureLitTexturedMat("Mat_Ch4_WellWoodWarm", wellWoodTex, new Color(0.92f, 0.82f, 0.72f), Vector2.one, smoothness: 0.26f),
                wellWoodDark = EnsureLitTexturedMat("Mat_Ch4_WellWoodDark", wellWoodTex, new Color(0.64f, 0.56f, 0.48f), Vector2.one, smoothness: 0.22f),
                wellWoodShingle = EnsureLitTexturedMat("Mat_Ch4_WellWoodShingle", wellWoodTex, new Color(0.98f, 0.88f, 0.78f), Vector2.one, smoothness: 0.24f),
                wellRope = EnsureLitTexturedMat("Mat_Ch4_WellRope", wellRopeTex, new Color(0.98f, 0.92f, 0.84f), new Vector2(3f, 1f), smoothness: 0.10f),
                wellIron = EnsureLitMat("Mat_Ch4_WellIron", new Color(0.14f, 0.14f, 0.16f)),
                pondMudDeep = EnsureLitTexturedMat("Mat_Ch4_PondMudDeep", wellEarthTex, new Color(0.56f, 0.48f, 0.41f), new Vector2(3.5f, 3.5f)),
                pondConcrete = EnsureLitTexturedMat("Mat_Ch4_PondConcrete", wellStoneTex, new Color(0.84f, 0.85f, 0.88f), new Vector2(2.4f, 2.4f), smoothness: 0.28f),
                pondConcreteCurb = EnsureLitMat("Mat_Ch4_PondConcreteCurb", new Color(0.52f, 0.54f, 0.57f)),
                pondDeckPlankAlt = EnsureLitMat("Mat_Ch4_PondDeckPlankAlt", new Color(0.54f, 0.34f, 0.17f)),
                liquidWater = EnsureLiquidWaterMat("Mat_Ch4_LiquidWater", wellWaterTex),
                pondMarkerYellow = EnsureLitMat("Mat_Ch4_PondMarkerYellow", new Color(0.98f, 0.82f, 0.18f)),
                pondFishOrange = EnsureLitMat("Mat_Ch4_PondFishOrange", new Color(0.96f, 0.42f, 0.12f)),
                pondFishGold = EnsureLitMat("Mat_Ch4_PondFishGold", new Color(0.99f, 0.78f, 0.18f)),
                pondFishCyan = EnsureLitMat("Mat_Ch4_PondFishCyan", new Color(0.16f, 0.76f, 0.88f)),
                pondFishWhite = EnsureLitMat("Mat_Ch4_PondFishWhite", new Color(0.97f, 0.97f, 0.95f)),
                pondFishEye = EnsureLitMat("Mat_Ch4_PondFishEye", new Color(0.06f, 0.07f, 0.09f)),
                pondPumpBlue = EnsureLitMat("Mat_Ch4_PondPumpBlue", new Color(0.20f, 0.48f, 0.80f)),
                pondPumpCyan = EnsureLitMat("Mat_Ch4_PondPumpCyan", new Color(0.16f, 0.70f, 0.86f)),
                pondPumpLight = EnsureLitMat("Mat_Ch4_PondPumpLight", new Color(0.58f, 0.82f, 0.98f)),
                pondCardboard = EnsureLitMat("Mat_Ch4_PondCardboard", new Color(0.64f, 0.49f, 0.33f)),
                pondPumpArrow = EnsureLitMat("Mat_Ch4_PondPumpArrow", new Color(0.95f, 0.74f, 0.60f)),
                pondPumpHose = EnsureLitMat("Mat_Ch4_PondPumpHose", new Color(0.12f, 0.42f, 0.60f))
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

            // Setup Danau Air Bawah & 3 Pulau Kebun Luas (Pulau 2 punya lubang pit air sumur di (4.5, 69.0), Pulau 3 punya cekungan kolam ikan segitiga di (11.0, 128.0))
            Vector3 phase2WellCenter = new Vector3(4.5f, 0f, 69.0f);
            Vector3 phase3PondCenter = new Vector3(11.0f, 0f, 128.0f);
            CreateWaterLake(worldRoot.transform, mats.waterLake);
            CreateIslandPlatform(worldRoot.transform, "Island_Phase1", new Vector3(0f, -0.5f, 12f), new Vector3(54f, 1f, 46f), mats);
            CreateIslandPlatformWithPit(worldRoot.transform, "Island_Phase2", new Vector3(0f, -0.5f, 70f), new Vector3(54f, 1f, 46f), phase2WellCenter, new Vector2(4.8f, 4.8f), mats);
            CreateIslandPlatformWithPit(worldRoot.transform, "Island_Phase3", new Vector3(0f, -0.5f, 133.0f), new Vector3(56f, 1f, 56f), phase3PondCenter, new Vector2(13.6f, 11.6f), mats);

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
                    "Halo Poly dan Olly! Di depan kalian ada kebun dengan ukuran acak.\n\nAyo berdiskusi dan hitung Keliling serta Luasnya!",
                    "Ayo bantu paman membuat pagar kebun, untuk itu kita perlu tahu panjang seluruh sisi kebun!\n\nK = 4 × s\nInjak angka 0-9 di kertas keypad, tekan HAPUS jika salah, lalu injak ENTER untuk memasang pagar.",
                    "Setelah membuat pagar, paman perlu menyiram seluruh tanaman. Jadi bantu paman menghitung luas permukaan tanah yang akan disiram!\n\nHitung Panjang (p) dan Lebar (l) yang baru, hitung L = p × l, ketik di keypad, lalu injak ENTER."
                });

            TutorialNpc npc2 = SetupFarmerNpc("NPC_Petani_2", new Vector3(0f, 0f, 57.5f), npcPrefab, mats,
                "Pak Tani Sari - Fase 2",
                new[]
                {
                    "Halo Poly dan Olly! Di depan sana ada lubang mata air yang masih terbuka.\n\nAyo amankan air desa dengan membangun Dinding Sumur dan Penutup Sumur!",
                    "Untuk membuat dinding sumur, paman perlu menghitung luas selimut tabung (dinding sumur) itu. Coba lihat rumus di papan tulis dan cek patok ukuran tinggi (t) serta jari-jari (r) di samping sumur!",
                    "Setelah membuat dinding sumur, paman perlu membuat penutup sumur itu. Bantu paman menghitung luas sumur itu, coba lihat pada papan tulis, mungkin informasi di sana dapat membantumu!"
                });

            TutorialNpc npc3 = SetupFarmerNpc("NPC_Petani_3", new Vector3(-5.2f, 0f, 115.5f), npcPrefab, mats,
                "Pak Tani Eko - Fase 3",
                new[]
                {
                    "Halo Poly dan Olly! Di depan sana ada kolam ikan yang pondasi dasarnya sudah siap, tetapi dinding balok cor dan lantai kayunya rusak!",
                    "Pertama, paman sudah menyiapkan contoh dan tumpukan balok cor di samping kolam. Cek ukuran p, l, t di patoknya lalu hitung luas permukaan 1 balok cor!",
                    "Setelah itu, bantu paman hitung keliling kolam ikan (a1 + b1 + c1) agar seluruh balok cor dinding kolam otomatis terpasang rapi mengelilingi kolam!",
                    "Setelah dinding balok cor terpasang, hitung luas lantai kayu di sekeliling kolam (luas segitiga luar dikurangi segitiga dalam), lalu isi air kolam memakai dua pompa air!"
                });

            // Bangun Puzzle Lengkap Fase 1, Fase 2, Fase 3
            var phaseInstances = new List<Chapter4PhaseInstance>();

            // --- FASE 1: Persegi Acak (Keliling) -> Persegi Panjang Acak Berpagar (Luas) + Keypad 1-9/0/Hapus/Enter ---
            phaseInstances.Add(BuildDynamicRandomPhaseStage(
                managersRoot.transform,
                worldRoot.transform,
                mats,
                phaseIndex: 0,
                phaseTitle: "FASE 1 : PERSEGI & PERSEGI PANJANG",
                npcDisplayName: "Pak Tani Budi",
                npc: npc1,
                keypadBasePos: new Vector3(-13.0f, 0.03f, 11.2f),
                chalkboardPos: new Vector3(-13.0f, 0f, 17.6f),
                gardenPos: new Vector3(-2.5f, 0.04f, 4.5f),
                areaPraise: "Benar! Seluruh tanaman kebun akan segera disiram!"
            ));

            // --- FASE 2: Membangun Sumur dari Lubang Air (r = 7 cm, d = 14 cm, t = 10 cm; Selimut Tabung = 440 cm² -> Dinding Sumur; Luas Penutup = 154 cm² -> Penutup Sumur) ---
            phaseInstances.Add(BuildWellPhaseStage(
                managersRoot.transform,
                worldRoot.transform,
                mats,
                phaseIndex: 1,
                phaseTitle: "FASE 2 : MEMBANGUN SUMUR",
                npcDisplayName: "Pak Tani Sari",
                npc: npc2,
                keypadBasePos: new Vector3(-13.0f, 0.03f, 67.2f),
                chalkboardPos: new Vector3(-13.0f, 0f, 73.8f),
                wellWorldPos: phase2WellCenter,
                expPerim: 440,
                expArea: 154,
                areaPraise: "Benar! Penutup sumur akan segera dipasang!"
            ));

            // --- FASE 3: Kolam Ikan Segitiga (Pondasi Awal -> Keliling Tanggul Batu -> Luas Lantai Kayu (Luar - Dalam) -> 2 Pompa Air + Ikan -> Terowongan) ---
            GameObject tunnelPortalCore = SetupTunnelToChapter5(
                worldRoot.transform,
                new Vector3(0f, 0f, 151.0f),
                mats,
                out GameObject tunnelLockBarrier,
                out TextMeshPro tunnelStatusLabel);

            phaseInstances.Add(BuildPondPhaseStage(
                managersRoot.transform,
                worldRoot.transform,
                mats,
                phaseIndex: 2,
                phaseTitle: "FASE 3 : KOLAM IKAN SEGITIGA",
                npcDisplayName: "Pak Tani Eko",
                npc: npc3,
                keypadBasePos: new Vector3(-13.5f, 0.03f, 124.0f),
                chalkboardPos: new Vector3(-13.5f, 0f, 131.0f),
                pondWorldPos: phase3PondCenter,
                areaPraise: string.Empty
            ));

            // Daftarkan Master Phase Controller
            var controller = GetOrAddComponent<Chapter4PhaseController>(managersRoot);
            controller.ConfigureController(phaseInstances, cp1, cp2, cp3, tunnelPortalCore, tunnelLockBarrier, tunnelStatusLabel);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[Chapter4RevisiBuilder]</color> BERHASIL membangun Chapter 4 Revisi (Fase 1 Acak -> Fase 2 Sumur -> Fase 3 Kolam Ikan Segitiga + Palang Gerbang Chapter 5)!");
        }

        private struct StakeSpec
        {
            public Vector2 coordPos;
            public string hiddenText;
            public string revealedText;
            public bool startsRevealed;
            public float yaw;
        }

        private static Chapter4PhaseInstance BuildDynamicRandomPhaseStage(
            Transform managersParent,
            Transform worldParent,
            MaterialPalette mats,
            int phaseIndex,
            string phaseTitle,
            string npcDisplayName,
            TutorialNpc npc,
            Vector3 keypadBasePos,
            Vector3 chalkboardPos,
            Vector3 gardenPos,
            string areaPraise)
        {
            GameObject phaseObj = new GameObject($"Phase_{phaseIndex + 1}_Manager");
            phaseObj.transform.SetParent(managersParent, false);
            var instance = phaseObj.AddComponent<Chapter4PhaseInstance>();

            GameObject stageRoot = new GameObject($"Stage_Phase_{phaseIndex + 1}");
            stageRoot.transform.SetParent(worldParent, false);

            // 1. Kertas Keypad (Angka 1-9, 0, Ikon Backspace/HAPUS, dan Ikon ENTER) seperti di Fase 2
            PaperNumberGrid paperGrid = BuildKeypadPaperGrid(stageRoot.transform, $"PaperGrid_Phase{phaseIndex + 1}", keypadBasePos, mats);

            // 2. Papan Tulis Bergaya Materi Simpel (Persegi Tahap 1 -> Persegi Panjang Tahap 2)
            ChalkboardController chalkboard = BuildBlueprintChalkboard(
                stageRoot.transform,
                $"Chalkboard_Phase{phaseIndex + 1}",
                chalkboardPos,
                mats,
                mats.blueprintPersegi1,
                mats.blueprintPersegiPanjang2);

            // 3. Kebun Dinamis Pool 8x8 (Mulai Persegi s x s -> Berubah Persegi Panjang Acak Berpagar p x l saat Luas)
            const float cellSize = 2.55f;
            var stakes = System.Array.Empty<StakeSpec>();
            AnimatedGardenPlot gardenPlot = BuildGardenPlot(
                stageRoot.transform,
                $"GardenPlot_Phase{phaseIndex + 1}",
                gardenPos,
                phaseIndex,
                BuildRectangleCells(8, 8),
                stakes,
                mats,
                cellSize
            );
            gardenPlot.ConfigureDynamicPool(true, cellSize, 5, 5);

            instance.ConfigurePhase(
                phaseIndex, phaseTitle, npcDisplayName, PhaseShapeType.RandomSquareThenRectangle,
                5, 5, 20,
                7, 4, 28,
                false, 0, 0,
                "Luas = p x l", areaPraise,
                npc, paperGrid, chalkboard, gardenPlot
            );

            return instance;
        }

        private static Chapter4PhaseInstance BuildWellPhaseStage(
            Transform managersParent,
            Transform worldParent,
            MaterialPalette mats,
            int phaseIndex,
            string phaseTitle,
            string npcDisplayName,
            TutorialNpc npc,
            Vector3 keypadBasePos,
            Vector3 chalkboardPos,
            Vector3 wellWorldPos,
            int expPerim,
            int expArea,
            string areaPraise)
        {
            GameObject phaseObj = new GameObject($"Phase_{phaseIndex + 1}_Manager");
            phaseObj.transform.SetParent(managersParent, false);
            var instance = phaseObj.AddComponent<Chapter4PhaseInstance>();

            GameObject stageRoot = new GameObject($"Stage_Phase_{phaseIndex + 1}");
            stageRoot.transform.SetParent(worldParent, false);

            // 1. Kertas Keypad (Angka 1-9, 0, Ikon Backspace, dan Ikon Enter)
            PaperNumberGrid paperGrid = BuildKeypadPaperGrid(stageRoot.transform, $"PaperGrid_Phase{phaseIndex + 1}", keypadBasePos, mats);

            // 2. Papan Tulis Blueprint (sumur_1.png -> Dinding Sumur, sumur_2.png -> Penutup Sumur)
            ChalkboardController chalkboard = BuildBlueprintChalkboard(stageRoot.transform, $"Chalkboard_Phase{phaseIndex + 1}", chalkboardPos, mats);

            // 3. Model 3D Sumur Modular dari Blender (Lubang Air -> Dinding Sumur -> Penutup & Atap Sumur)
            AnimatedWellPlot wellPlot = BuildWellPlot(stageRoot.transform, $"WellPlot_Phase{phaseIndex + 1}", wellWorldPos, mats);

            instance.ConfigurePhase(
                phaseIndex, phaseTitle, npcDisplayName, PhaseShapeType.CircleWell,
                0, 0, expPerim,
                7, 7, expArea,
                false, 0, 0,
                "Luas = pi x r^2", areaPraise,
                npc, paperGrid, chalkboard, null,
                0, wellPlot
            );

            return instance;
        }

        private static Chapter4PhaseInstance BuildPondPhaseStage(
            Transform managersParent,
            Transform worldParent,
            MaterialPalette mats,
            int phaseIndex,
            string phaseTitle,
            string npcDisplayName,
            TutorialNpc npc,
            Vector3 keypadBasePos,
            Vector3 chalkboardPos,
            Vector3 pondWorldPos,
            string areaPraise)
        {
            GameObject phaseObj = new GameObject($"Phase_{phaseIndex + 1}_Manager");
            phaseObj.transform.SetParent(managersParent, false);
            var instance = phaseObj.AddComponent<Chapter4PhaseInstance>();

            GameObject stageRoot = new GameObject($"Stage_Phase_{phaseIndex + 1}");
            stageRoot.transform.SetParent(worldParent, false);

            // 1. Kertas Keypad Raksasa (1-9, 0, Hapus, Enter)
            PaperNumberGrid paperGrid = BuildKeypadPaperGrid(stageRoot.transform, $"PaperGrid_Phase{phaseIndex + 1}", keypadBasePos, mats);

            // 2. Papan Tulis Blueprint Kolam (Stage 1: Lp Balok Cor -> Stage 2: Keliling -> Stage 3: Lantai Kayu)
            ChalkboardController chalkboard = BuildBlueprintChalkboard(
                stageRoot.transform,
                $"Chalkboard_Phase{phaseIndex + 1}",
                chalkboardPos,
                mats,
                mats.blueprintPondBlockLp,
                mats.blueprintPondSiku1,
                mats.blueprintPondSiku2);

            if (mats.blueprintPondSamaKaki1 != null)
            {
                if (mats.blueprintPondSamaKaki1.HasProperty("_QueueOffset")) mats.blueprintPondSamaKaki1.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondSamaKaki1.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondSamaKaki1);
            }
            if (mats.blueprintPondSamaKaki2 != null)
            {
                if (mats.blueprintPondSamaKaki2.HasProperty("_QueueOffset")) mats.blueprintPondSamaKaki2.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondSamaKaki2.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondSamaKaki2);
            }

            // 3. Model 3D Kolam Ikan Segitiga (Blender FBX: Pond_Siku + Pond_SamaKaki + Sluice + 5 Origami Fish + Stakes)
            AnimatedPondPlot pondPlot = BuildPondPlot(stageRoot.transform, $"PondPlot_Phase{phaseIndex + 1}", pondWorldPos, mats);

            instance.ConfigurePhase(
                phaseIndex, phaseTitle, npcDisplayName, PhaseShapeType.TrianglePond,
                12, 9, 36,
                16, 12, 42,
                false, 0, 0,
                "L = L_luar - L_dalam", areaPraise,
                npc, paperGrid, chalkboard, null
            );
            instance.ConfigurePondAssets(
                pondPlot,
                mats.blueprintPondSiku1,
                mats.blueprintPondSiku2,
                mats.blueprintPondSamaKaki1,
                mats.blueprintPondSamaKaki2,
                mats.blueprintPondBrick,
                mats.blueprintPondBlockLp);

            return instance;
        }

        [MenuItem("Tools/Chapter 4/Revisi/Patch PaperGrid Match Chapter 5 (Non-Destructive)")]
        public static void PatchChapter4PaperGridsMatchChapter5()
        {
            string scenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
            bool wasAlreadyLoaded = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == scenePath;
            UnityEngine.SceneManagement.Scene sc4 = wasAlreadyLoaded
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Texture2D pencilTex = EnsurePencilCircleTexture();
            Texture2D paperTex = EnsureNotebookGridTexture();
            MaterialPalette mats = BuildMaterials(pencilTex, paperTex);

            int patchedCount = 0;
            foreach (GameObject sceneRoot in sc4.GetRootGameObjects())
            {
                PaperNumberGrid[] grids = sceneRoot.GetComponentsInChildren<PaperNumberGrid>(true);
                for (int i = 0; i < grids.Length; i++)
                {
                    if (grids[i] == null) continue;
                    GameObject gridGo = grids[i].gameObject;
                    for (int c = gridGo.transform.childCount - 1; c >= 0; c--)
                    {
                        Object.DestroyImmediate(gridGo.transform.GetChild(c).gameObject);
                    }

                    PopulateKeypadPaperGrid(gridGo, mats);
                    EditorUtility.SetDirty(gridGo);
                    patchedCount++;
                }
            }

            EditorSceneManager.MarkSceneDirty(sc4);
            EditorSceneManager.SaveScene(sc4);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Chapter4RevisiBuilder] Non-destructive patch selesai: {patchedCount} PaperGrid di '{scenePath}' disamakan dengan Chapter 5.");
        }

        private static PaperNumberGrid BuildKeypadPaperGrid(Transform parent, string name, Vector3 pos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            return PopulateKeypadPaperGrid(root, mats);
        }

        private static PaperNumberGrid PopulateKeypadPaperGrid(GameObject root, MaterialPalette mats)
        {
            const int cols = 3;
            const int rows = 4;
            const float tileW = 2.05f;
            const float tileZ = 1.65f;
            float totalW = cols * tileW; // 6.15f
            float totalZ = rows * tileZ; // 6.60f

            GameObject paperBacking = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paperBacking.name = "PaperSheet_Backing";
            paperBacking.transform.SetParent(root.transform, false);
            paperBacking.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            paperBacking.transform.localScale = new Vector3(totalW + 0.55f, 0.04f, totalZ + 0.55f);
            paperBacking.GetComponent<Renderer>().sharedMaterial = mats.notebookPaper;

            for (int c = 0; c <= cols; c++)
            {
                float x = -totalW * 0.5f + c * tileW;
                GameObject vLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vLine.name = $"GridVLine_{c}";
                vLine.transform.SetParent(root.transform, false);
                vLine.transform.localPosition = new Vector3(x, 0.033f, 0f);
                vLine.transform.localScale = new Vector3(0.055f, 0.01f, totalZ + 0.05f);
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
                hLine.transform.localScale = new Vector3(totalW + 0.05f, 0.01f, 0.055f);
                hLine.GetComponent<Renderer>().sharedMaterial = mats.tileLine;
                Object.DestroyImmediate(hLine.GetComponent<Collider>());
            }

            // Susunan Keypad 4x3 (identik dengan Chapter 5):
            // Baris 0 (+Z): 1, 2, 3
            // Baris 1     : 4, 5, 6
            // Baris 2     : 7, 8, 9
            // Baris 3 (-Z): Backspace (-1), 0, Enter (-2)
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
                    GameObject badge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    badge.name = "KeyColorPatch";
                    badge.transform.SetParent(tileGo.transform, false);
                    badge.transform.localPosition = new Vector3(0f, -0.002f, 0f);
                    badge.transform.localScale = new Vector3(tileW * 0.84f, 0.008f, tileZ * 0.78f);
                    badge.GetComponent<Renderer>().sharedMaterial = isEnter ? mats.keyEnterBg : mats.keyBackspaceBg;
                    Object.DestroyImmediate(badge.GetComponent<Collider>());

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

            PaperNumberGrid grid = root.GetComponent<PaperNumberGrid>() ?? root.AddComponent<PaperNumberGrid>();
            grid.SetTiles(tiles);
            grid.SetKeypadMode(true);

            SerializedObject gridSo = new SerializedObject(grid);
            SerializedProperty reqGroundProp = gridSo.FindProperty("requireGrounded");
            if (reqGroundProp != null) reqGroundProp.boolValue = true;
            SerializedProperty minHProp = gridSo.FindProperty("minPlayerHeight");
            if (minHProp != null) minHProp.floatValue = -0.35f;
            SerializedProperty maxHProp = gridSo.FindProperty("maxPlayerHeight");
            if (maxHProp != null) maxHProp.floatValue = 0.45f;
            gridSo.ApplyModifiedPropertiesWithoutUndo();

            return grid;
        }

        private static ChalkboardController BuildBlueprintChalkboard(
            Transform parent,
            string name,
            Vector3 pos,
            MaterialPalette mats,
            Material bpStage1Override = null,
            Material bpStage2Override = null,
            Material bpStage3Override = null)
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
                leg.transform.localPosition = new Vector3(side * 3.55f, 3.05f, 0f);
                leg.transform.localScale = new Vector3(0.28f, 6.1f, 0.28f);
                leg.GetComponent<Renderer>().sharedMaterial = mats.darkWood;
            }

            // Bingkai luar papan tulis lebar agar memuat blueprint sumur 1:1 secara jelas
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "ChalkboardFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.localPosition = new Vector3(0f, 3.55f, 0f);
            frame.transform.localScale = new Vector3(7.90f, 5.75f, 0.22f);
            frame.GetComponent<Renderer>().sharedMaterial = mats.warmWood;

            GameObject slate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slate.name = "ChalkboardSlate";
            slate.transform.SetParent(root.transform, false);
            slate.transform.localPosition = new Vector3(0f, 3.55f, -0.09f);
            slate.transform.localScale = new Vector3(7.42f, 5.26f, 0.08f);
            slate.GetComponent<Renderer>().sharedMaterial = mats.chalkSlate;

            // Panel Blueprint 1:1 di kiri papan agar kolom kanan leluasa memuat rumus & soal dinamis
            const float bpSize = 4.25f;
            Vector3 bpCenter = new Vector3(-1.26f, 3.74f, -0.145f);

            GameObject bpQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bpQuad.name = "BlueprintQuad";
            bpQuad.transform.SetParent(root.transform, false);
            bpQuad.transform.localPosition = bpCenter;
            bpQuad.transform.localScale = new Vector3(bpSize, bpSize, 1f);
            Renderer bpRend = bpQuad.GetComponent<Renderer>();
            Material bp1 = bpStage1Override != null ? bpStage1Override : mats.blueprintSumur1;
            Material bp2 = bpStage2Override != null ? bpStage2Override : mats.blueprintSumur2;
            if (bp1 != null)
            {
                if (bp1.HasProperty("_QueueOffset")) bp1.SetFloat("_QueueOffset", -50f);
                bp1.renderQueue = 2950;
                EditorUtility.SetDirty(bp1);
            }
            if (bp2 != null)
            {
                if (bp2.HasProperty("_QueueOffset")) bp2.SetFloat("_QueueOffset", -50f);
                bp2.renderQueue = 2950;
                EditorUtility.SetDirty(bp2);
            }
            bpRend.sharedMaterial = bp1;
            bpRend.sortingOrder = 0;
            Object.DestroyImmediate(bpQuad.GetComponent<Collider>());

            // Kartu Kertas Krem Sisi Kanan & Pita Feedback Bawah (Storybook Materi Chrome)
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

            // Teks Jawaban Dinamis tepat di dalam kotak putih "JAWABAN KAMU" (U=0.728, Vtop=0.802)
            Vector3 answerLocalPos = bpCenter + new Vector3(0.228f * bpSize, -0.302f * bpSize, -0.025f);
            TextMeshPro answerTxt = CreateBoardText(root.transform, "BlueprintAnswerText", answerLocalPos, 2.8f, new Color(0.06f, 0.17f, 0.36f), new Vector2(0.84f, 0.25f));
            answerTxt.fontSizeMin = 1.5f;
            answerTxt.sortingOrder = 10;
            answerTxt.text = "...";

            // Kolom Kanan: Judul Tahap, Soal/Dimensi Dinamis, & Centang/Silang 3D di atas kertas krem kontras tinggi
            TextMeshPro headerTxt = CreateBoardText(root.transform, "HeaderText", new Vector3(2.26f, 5.20f, -0.165f), 2.10f, new Color(0.23f, 0.12f, 0.05f), new Vector2(2.22f, 0.62f));
            headerTxt.fontSizeMin = 1.05f;
            TextMeshPro formulaTxt = CreateBoardText(root.transform, "FormulaText", new Vector3(2.26f, 3.60f, -0.165f), 2.35f, new Color(0.14f, 0.10f, 0.07f), new Vector2(2.36f, 2.15f));
            formulaTxt.fontSizeMin = 1.30f;
            TextMeshPro feedbackTxt = CreateBoardText(root.transform, "FeedbackText", new Vector3(0f, 1.15f, -0.165f), 1.42f, new Color(0.22f, 0.15f, 0.10f), new Vector2(6.40f, 0.58f));
            feedbackTxt.fontSizeMin = 1.05f;

            Transform checkRoot = Create3DCheckmark(root.transform, new Vector3(2.26f, 2.15f, -0.21f), mats.chalkCheck);
            Transform wrongRoot = Create3DCrossmark(root.transform, new Vector3(2.26f, 2.15f, -0.21f), mats.chalkWrong);

            var ctrl = root.AddComponent<ChalkboardController>();
            ctrl.ConfigureReferences(headerTxt, formulaTxt, feedbackTxt, checkRoot, wrongRoot);
            if (bpStage3Override != null)
            {
                if (bpStage3Override.HasProperty("_QueueOffset")) bpStage3Override.SetFloat("_QueueOffset", -50f);
                bpStage3Override.renderQueue = 2950;
                EditorUtility.SetDirty(bpStage3Override);
            }
            ctrl.ConfigureBlueprintReferences(bpRend, bp1, bp2, answerTxt, bpStage3Override);
            return ctrl;
        }

        private static AnimatedWellPlot BuildWellPlot(Transform parent, string name, Vector3 wellWorldPos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = wellWorldPos;

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WellFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter4RevisiBuilder] FBX sumur tidak ditemukan di {WellFbxPath}!");
                return root.AddComponent<AnimatedWellPlot>();
            }

            GameObject modelPivot = new GameObject("Well_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 168f, 0f);

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "Well_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // Terapkan material URP Lit & tekstur 512x512 proyek ke seluruh mesh hasil Blender
            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Well_Grass", mats.meadowGrass },
                { "Mat_Well_EarthPit", mats.wellEarth },
                { "Mat_Well_Water", mats.wellWater },
                { "Mat_Well_StoneWarm", mats.wellStoneWarm },
                { "Mat_Well_StoneCool", mats.wellStoneCool },
                { "Mat_Well_StoneRim", mats.wellStoneRim },
                { "Mat_Well_Mortar", mats.wellMortar },
                { "Mat_Well_WoodWarm", mats.wellWoodWarm },
                { "Mat_Well_WoodDark", mats.wellWoodDark },
                { "Mat_Well_WoodShingle", mats.wellWoodShingle },
                { "Mat_Well_Rope", mats.wellRope },
                { "Mat_Well_Iron", mats.wellIron },
            };

            foreach (Renderer rend in fbxGo.GetComponentsInChildren<Renderer>(true))
            {
                Material[] shared = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                {
                    if (shared[m] == null) continue;
                    string key = shared[m].name;
                    int instIdx = key.IndexOf(" (Instance)", System.StringComparison.Ordinal);
                    if (instIdx >= 0) key = key.Substring(0, instIdx);
                    if (matMap.TryGetValue(key, out Material replacement))
                    {
                        shared[m] = replacement;
                        changed = true;
                    }
                }
                if (changed) rend.sharedMaterials = shared;
            }

            Transform whTransform = FindDeepChild(fbxGo.transform, "Well_WaterHole");
            Transform waterSurf = FindDeepChild(fbxGo.transform, "WH_WaterSurface");
            Transform wallTransform = FindDeepChild(fbxGo.transform, "Well_StoneWall");
            Transform roofTransform = FindDeepChild(fbxGo.transform, "Well_RoofCover");

            var orderedWallLayers = new List<Transform>();
            AddIfFound(orderedWallLayers, wallTransform, "SW_BaseFlagstones");
            AddIfFound(orderedWallLayers, wallTransform, "SW_MortarCore");
            AddIfFound(orderedWallLayers, wallTransform, "SW_Course_01");
            AddIfFound(orderedWallLayers, wallTransform, "SW_Course_02");
            AddIfFound(orderedWallLayers, wallTransform, "SW_Course_03");
            AddIfFound(orderedWallLayers, wallTransform, "SW_Course_04");
            AddIfFound(orderedWallLayers, wallTransform, "SW_TopCopingStones");

            var orderedRoofLayers = new List<Transform>();
            AddIfFound(orderedRoofLayers, roofTransform, "RC_WellLid");
            AddIfFound(orderedRoofLayers, roofTransform, "RC_TimberFrame");
            AddIfFound(orderedRoofLayers, roofTransform, "RC_WinchAndPulley");
            AddIfFound(orderedRoofLayers, roofTransform, "RC_ShingleRoof");
            AddIfFound(orderedRoofLayers, roofTransform, "RC_WoodenBucket");

            // Collider lantai dangkal di dalam lubang air agar pemain yang masuk ke genangan tetap aman & mudah melompat keluar
            GameObject pitFloor = new GameObject("WellPit_ShallowFloorCollider");
            pitFloor.transform.SetParent(root.transform, false);
            pitFloor.transform.localPosition = new Vector3(0f, -0.40f, 0f);
            BoxCollider pitCol = pitFloor.AddComponent<BoxCollider>();
            pitCol.size = new Vector3(4.2f, 0.25f, 4.2f);

            // Collider dinding sumur (aktif saat Well_StoneWall selesai dibangun)
            GameObject wallColRoot = new GameObject("WellStoneWall_Colliders");
            wallColRoot.transform.SetParent(root.transform, false);
            const int wallSegCols = 10;
            const float wallColR = 1.46f;
            for (int c = 0; c < wallSegCols; c++)
            {
                float ang = (Mathf.PI * 2f * c) / wallSegCols;
                GameObject seg = new GameObject($"WallCol_{c:00}");
                seg.transform.SetParent(wallColRoot.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Cos(ang) * wallColR, 0.88f, Mathf.Sin(ang) * wallColR);
                seg.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                var bc = seg.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.45f, 1.76f, 0.96f);
            }

            // Collider penutup sumur (aktif saat Well_RoofCover selesai dibangun)
            GameObject coverColRoot = new GameObject("WellCover_Colliders");
            coverColRoot.transform.SetParent(root.transform, false);
            GameObject lidCol = new GameObject("CoverLidCollider");
            lidCol.transform.SetParent(coverColRoot.transform, false);
            lidCol.transform.localPosition = new Vector3(0f, 1.76f, 0f);
            var lidBox = lidCol.AddComponent<BoxCollider>();
            lidBox.size = new Vector3(2.90f, 0.20f, 2.90f);

            // Panduan Garis Diameter (d = 14 cm) & Jari-Jari (r = 7 cm) + Cincin Keliling di sekitar lubang air
            GameObject guideRoot = new GameObject("Well_MeasurementGuides");
            guideRoot.transform.SetParent(root.transform, false);
            var guideRenderers = new List<Renderer>();

            const int ringDots = 24;
            const float guideRingR = 1.98f;
            for (int d = 0; d < ringDots; d++)
            {
                float a = (Mathf.PI * 2f * d) / ringDots;
                GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"CircumDash_{d:00}";
                dash.transform.SetParent(guideRoot.transform, false);
                dash.transform.localPosition = new Vector3(Mathf.Cos(a) * guideRingR, 0.08f, Mathf.Sin(a) * guideRingR);
                dash.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                dash.transform.localScale = new Vector3(0.08f, 0.04f, 0.30f);
                Renderer r = dash.GetComponent<Renderer>();
                r.sharedMaterial = mats.guideYellow;
                guideRenderers.Add(r);
                Object.DestroyImmediate(dash.GetComponent<Collider>());
            }

            // Garis diameter melintas tepat di permukaan air (d = 14 cm)
            GameObject diamBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamBar.name = "Guide_DiameterBar";
            diamBar.transform.SetParent(guideRoot.transform, false);
            diamBar.transform.localPosition = new Vector3(0f, 0.04f, -0.02f);
            diamBar.transform.localScale = new Vector3(2.70f, 0.03f, 0.09f);
            Renderer diamR = diamBar.GetComponent<Renderer>();
            diamR.sharedMaterial = mats.guideCyan;
            guideRenderers.Add(diamR);
            Object.DestroyImmediate(diamBar.GetComponent<Collider>());

            // Tiang ukur tinggi vertikal (t = 10 cm) di sisi +X dekat patok kanan agar tinggi dinding terlihat jelas
            BuildWellHeightGuide(guideRoot.transform, mats.guideYellow, guideRenderers);

            // Patok penanda dimensi r = 7 cm, d = 14 cm, & t = 10 cm di samping kiri & kanan lubang air
            StakeSpec[] wellStakes =
            {
                new StakeSpec
                {
                    coordPos = new Vector2(-4.25f, 0.25f),
                    hiddenText = "Lubang Air Terbuka\nBicara ke Pak Tani Sari!",
                    revealedText = "Jari-jari (r) = 7 cm\nDiameter (d) = 14 cm",
                    startsRevealed = false,
                    yaw = 12f
                },
                new StakeSpec
                {
                    coordPos = new Vector2(4.25f, 0.25f),
                    hiddenText = "Sumur Belum Jadi\nButuh Selimut & Penutup",
                    revealedText = "Tinggi (t) = 10 cm\nLuas Selimut (cm²)",
                    startsRevealed = false,
                    yaw = -12f
                }
            };
            List<AnimatedGardenPlot.DimensionStakeRef> stakeRefs = CreateDimensionStakes(root.transform, 1f, wellStakes, mats, 3.35f, 1.15f);

            AnimatedWellPlot plot = root.AddComponent<AnimatedWellPlot>();
            plot.ConfigureReferences(
                whTransform != null ? whTransform.gameObject : null,
                waterSurf,
                wallTransform != null ? wallTransform.gameObject : null,
                orderedWallLayers,
                roofTransform != null ? roofTransform.gameObject : null,
                orderedRoofLayers,
                wallColRoot,
                coverColRoot,
                guideRoot,
                guideRenderers,
                mats.guideYellow,
                mats.cellError,
                stakeRefs
            );

            return plot;
        }

        private static AnimatedPondPlot BuildPondPlot(Transform parent, string name, Vector3 pondWorldPos, MaterialPalette mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pondWorldPos;

            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PondFbxPath);
            if (fbxPrefab == null)
            {
                Debug.LogError($"[Chapter4RevisiBuilder] FBX kolam tidak ditemukan di {PondFbxPath}!");
                return root.AddComponent<AnimatedPondPlot>();
            }

            GameObject modelPivot = new GameObject("Pond_YUpPivot");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.identity;

            GameObject fbxGo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            fbxGo.name = "Pond_BlenderModel";
            fbxGo.transform.SetParent(modelPivot.transform, false);
            fbxGo.transform.localPosition = Vector3.zero;
            fbxGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            ApplyPondFbxMaterials(fbxGo, mats);

            AnimatedPondPlot.VariantRefs sikuRefs = ExtractPondVariantRefs(fbxGo.transform, "Pond_Siku");
            AnimatedPondPlot.VariantRefs samaKakiRefs = ExtractPondVariantRefs(fbxGo.transform, "Pond_SamaKaki");

            // Jaring pengaman dasar kolam jika pemain turun ke cekungan tanah
            GameObject basinFloor = new GameObject("PondPit_SafetyFloorCollider");
            basinFloor.transform.SetParent(root.transform, false);
            basinFloor.transform.localPosition = new Vector3(0f, -0.95f, 0f);
            var pitBox = basinFloor.AddComponent<BoxCollider>();
            pitBox.size = new Vector3(13.2f, 0.25f, 11.2f);

            // Patok-patok ukuran Segitiga Dalam (Pond), Balok Bata, & Segitiga Luar (Lantai Kayu)
            GameObject sikuStakesRoot = new GameObject("Stakes_Siku");
            sikuStakesRoot.transform.SetParent(root.transform, false);
            TextMeshPro[] sikuA = CreateDoubleSidedPondStake(sikuStakesRoot.transform, "Siku_StakeA", new Vector3(-2.10f, 0f, -3.95f), 0f, mats, scale: 0.72f);
            TextMeshPro[] sikuT = CreateDoubleSidedPondStake(sikuStakesRoot.transform, "Siku_StakeT", new Vector3(-4.95f, 0f, 0.20f), -42f, mats, scale: 0.72f);
            TextMeshPro[] sikuC = CreateDoubleSidedPondStake(sikuStakesRoot.transform, "Siku_StakeC", new Vector3(2.50f, 0f, -1.60f), 42f, mats, scale: 0.72f);

            GameObject sikuBrickStakesRoot = new GameObject("Stakes_Siku_Brick");
            sikuBrickStakesRoot.transform.SetParent(root.transform, false);
            TextMeshPro[] sikuBrick = CreateDoubleSidedPondStake(sikuBrickStakesRoot.transform, "Siku_BrickStake", new Vector3(6.55f, 0f, -5.85f), 18f, mats, scale: 0.84f, useWarmWoodPlate: true);

            GameObject sikuOuterStakesRoot = new GameObject("Stakes_Siku_Outer");
            sikuOuterStakesRoot.transform.SetParent(root.transform, false);
            TextMeshPro[] sikuOuterA = CreateDoubleSidedPondStake(sikuOuterStakesRoot.transform, "Siku_OuterStakeA", new Vector3(-0.40f, 0f, -5.85f), 0f, mats, scale: 0.84f, useWarmWoodPlate: true);
            TextMeshPro[] sikuOuterT = CreateDoubleSidedPondStake(sikuOuterStakesRoot.transform, "Siku_OuterStakeT", new Vector3(-6.85f, 0f, 1.05f), -42f, mats, scale: 0.84f, useWarmWoodPlate: true);
            TextMeshPro[] sikuOuterC = CreateDoubleSidedPondStake(sikuOuterStakesRoot.transform, "Siku_OuterStakeC", new Vector3(2.20f, 0f, 2.50f), 42f, mats, scale: 0.84f, useWarmWoodPlate: true);

            AnimatedPondPlot plot = root.AddComponent<AnimatedPondPlot>();
            plot.ConfigureReferences(
                sikuRefs,
                samaKakiRefs,
                sikuStakesRoot,
                null,
                sikuA,
                sikuT,
                sikuC,
                null,
                null,
                null,
                null,
                null,
                null,
                sikuOuterStakesRoot,
                sikuOuterA,
                sikuOuterT,
                sikuBrickStakesRoot,
                sikuBrick,
                sikuOuterC);
            plot.ApplyEditModePreview(true, false);
            return plot;
        }

        private static void ApplyPondFbxMaterials(GameObject fbxGo, MaterialPalette mats)
        {
            if (fbxGo == null) return;
            var matMap = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Mat_Pond_Grass", mats.meadowGrass },
                { "Mat_Pond_Earth", mats.wellEarth },
                { "Mat_Pond_MudDeep", mats.pondMudDeep },
                { "Mat_Pond_Concrete", mats.pondConcrete },
                { "Mat_Pond_ConcreteCurb", mats.pondConcreteCurb },
                { "Mat_Pond_Water", mats.liquidWater },
                { "Mat_Pond_StoneWarm", mats.wellStoneWarm },
                { "Mat_Pond_StoneCool", mats.wellStoneCool },
                { "Mat_Pond_StoneRim", mats.wellStoneRim },
                { "Mat_Pond_WoodWarm", mats.wellWoodWarm },
                { "Mat_Pond_WoodDark", mats.wellWoodDark },
                { "Mat_Pond_DeckWood", mats.warmWood },
                { "Mat_Pond_DeckTrim", mats.darkWood },
                { "Mat_Pond_DeckPlankAlt", mats.pondDeckPlankAlt },
                { "Mat_Pond_Rope", mats.wellRope },
                { "Mat_Pond_MarkerYellow", mats.pondMarkerYellow },
                { "Mat_Pond_FishOrange", mats.pondFishOrange },
                { "Mat_Pond_FishGold", mats.pondFishGold },
                { "Mat_Pond_FishCyan", mats.pondFishCyan },
                { "Mat_Pond_FishWhite", mats.pondFishWhite },
                { "Mat_Pond_FishEye", mats.pondFishEye },
                { "Mat_Pond_PumpBlue", mats.pondPumpBlue },
                { "Mat_Pond_PumpCyan", mats.pondPumpCyan },
                { "Mat_Pond_PumpLight", mats.pondPumpLight },
                { "Mat_Pond_Cardboard", mats.pondCardboard },
                { "Mat_Pond_PumpArrow", mats.pondPumpArrow },
                { "Mat_Pond_Hose", mats.pondPumpHose },
            };

            foreach (Renderer rend in fbxGo.GetComponentsInChildren<Renderer>(true))
            {
                Renderer srcRend = PrefabUtility.GetCorrespondingObjectFromSource(rend);
                Material[] sourceMats = srcRend != null ? srcRend.sharedMaterials : rend.sharedMaterials;
                Material[] current = rend.sharedMaterials;
                Material[] updated = new Material[sourceMats.Length];
                bool changed = current.Length != sourceMats.Length;
                for (int m = 0; m < sourceMats.Length; m++)
                {
                    Material srcMat = sourceMats[m];
                    Material fallback = m < current.Length ? current[m] : null;
                    Material targetMat = fallback != null ? fallback : srcMat;
                    if (srcMat != null)
                    {
                        string key = srcMat.name;
                        int instIdx = key.IndexOf(" (Instance)", System.StringComparison.Ordinal);
                        if (instIdx >= 0) key = key.Substring(0, instIdx);
                        if (matMap.TryGetValue(key, out Material replacement) && replacement != null)
                        {
                            targetMat = replacement;
                        }
                    }
                    updated[m] = targetMat;
                    if (m >= current.Length || current[m] != targetMat)
                    {
                        changed = true;
                    }
                }
                if (changed)
                {
                    rend.sharedMaterials = updated;
                    EditorUtility.SetDirty(rend);
                    if (PrefabUtility.IsPartOfPrefabInstance(rend))
                    {
                        PrefabUtility.RecordPrefabInstancePropertyModifications(rend);
                    }
                }

                if (rend.name.Contains("WaterVolume") || rend.name.Contains("WaterJet"))
                {
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;
                }
            }
        }

        private static AnimatedPondPlot.VariantRefs ExtractPondVariantRefs(Transform fbxRoot, string prefix)
        {
            Transform vRoot = FindDeepChild(fbxRoot, prefix);
            if (vRoot == null) return new AnimatedPondPlot.VariantRefs();

            // Tambahkan static MeshCollider di GroundCollar, ConcreteFloor, & WoodenDeck agar seluruh pijakan padat dipijak
            Transform collar = FindDeepChild(vRoot, $"{prefix}_GroundCollar");
            if (collar != null && collar.GetComponent<Collider>() == null)
            {
                var mf = collar.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var mc = collar.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            Transform concreteFloor = FindDeepChild(vRoot, $"{prefix}_ConcreteFloor");
            if (concreteFloor != null && concreteFloor.GetComponent<Collider>() == null)
            {
                var mfC = concreteFloor.GetComponent<MeshFilter>();
                if (mfC != null && mfC.sharedMesh != null)
                {
                    var mcC = concreteFloor.gameObject.AddComponent<MeshCollider>();
                    mcC.sharedMesh = mfC.sharedMesh;
                }
            }

            Transform woodenDeck = FindDeepChild(vRoot, $"{prefix}_WoodenDeck");
            if (woodenDeck != null && woodenDeck.GetComponent<Collider>() == null)
            {
                var mfD = woodenDeck.GetComponent<MeshFilter>();
                if (mfD != null && mfD.sharedMesh != null)
                {
                    var mcD = woodenDeck.gameObject.AddComponent<MeshCollider>();
                    mcD.sharedMesh = mfD.sharedMesh;
                }
            }

            var edges = new Transform[3];
            for (int i = 0; i < 3; i++)
                edges[i] = FindDeepChild(vRoot, $"{prefix}_EmbEdge_{i}");

            var pumpPads = new PondJumpPumpPad[2];
            for (int p = 0; p < 2; p++)
            {
                string pumpPrefix = $"{prefix}_Pump_{p + 1:00}";
                Transform pumpTransform = FindDeepChild(vRoot, pumpPrefix);
                if (pumpTransform == null) continue;

                BoxCollider barrelCol = GetOrAddComponent<BoxCollider>(pumpTransform.gameObject);
                barrelCol.center = new Vector3(0f, 0f, 0.25f);
                barrelCol.size = new Vector3(1.18f, 1.18f, 0.50f);

                Transform bellows = FindDeepChild(pumpTransform, $"{pumpPrefix}_Bellows");
                Transform topCap = FindDeepChild(pumpTransform, $"{pumpPrefix}_TopCap");
                Transform waterJet = FindDeepChild(pumpTransform, $"{pumpPrefix}_WaterJet");

                BoxCollider capCol = null;
                if (topCap != null)
                {
                    capCol = GetOrAddComponent<BoxCollider>(topCap.gameObject);
                    capCol.center = new Vector3(0f, 0f, 0.085f);
                    capCol.size = new Vector3(1.42f, 1.42f, 0.17f);
                }

                PondJumpPumpPad pad = GetOrAddComponent<PondJumpPumpPad>(pumpTransform.gameObject);
                pad.ConfigurePump(bellows, topCap, waterJet, barrelCol, capCol);
                pumpPads[p] = pad;
            }

            var fishes = new Transform[5];
            for (int f = 0; f < 5; f++)
                fishes[f] = FindDeepChild(vRoot, $"{prefix}_Fish_{f:00}");

            return new AnimatedPondPlot.VariantRefs
            {
                variantRoot = vRoot,
                dryBasinGroup = FindDeepChild(vRoot, $"{prefix}_DryBasin"),
                heightMarkersGroup = FindDeepChild(vRoot, $"{prefix}_HeightMarkers"),
                embankmentEdges = edges,
                concreteFloor = concreteFloor,
                woodenDeck = woodenDeck,
                brickSample = FindDeepChild(vRoot, $"{prefix}_BrickSample"),
                pumpGroupRoot = FindDeepChild(vRoot, $"{prefix}_PumpGroup"),
                pumpPads = pumpPads,
                waterVolume = FindDeepChild(vRoot, $"{prefix}_WaterVolume"),
                fishes = fishes,
            };
        }

        private static TextMeshPro[] CreateDoubleSidedPondStake(
            Transform parent,
            string name,
            Vector3 localPos,
            float yawDeg,
            MaterialPalette mats,
            float scale = 1f,
            bool useWarmWoodPlate = false)
        {
            GameObject stakeGo = new GameObject(name);
            stakeGo.transform.SetParent(parent, false);
            stakeGo.transform.localPosition = localPos;
            stakeGo.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            stakeGo.transform.localScale = Vector3.one * scale;

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(stakeGo.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            post.transform.localScale = new Vector3(0.14f, 1.24f, 0.14f);
            post.GetComponent<Renderer>().sharedMaterial = useWarmWoodPlate ? mats.warmWood : mats.darkWood;
            Object.DestroyImmediate(post.GetComponent<Collider>());

            const float plateWidth = 2.65f;
            const float plateHeight = 1.18f;
            GameObject signBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            signBg.name = "SignPlate";
            signBg.transform.SetParent(stakeGo.transform, false);
            signBg.transform.localPosition = new Vector3(0f, 1.18f, 0f);
            signBg.transform.localScale = new Vector3(plateWidth, plateHeight, 0.14f);
            signBg.GetComponent<Renderer>().sharedMaterial = useWarmWoodPlate ? mats.warmWood : mats.darkWood;
            Object.DestroyImmediate(signBg.GetComponent<Collider>());

            TextMeshPro front = CreateBoardText(stakeGo.transform, "StakeText_Front", new Vector3(0f, 1.18f, -0.09f), 3.6f, Color.white, new Vector2(plateWidth - 0.18f, plateHeight - 0.12f));
            TextMeshPro back = CreateBoardText(stakeGo.transform, "StakeText_Back", new Vector3(0f, 1.18f, 0.09f), 3.6f, Color.white, new Vector2(plateWidth - 0.18f, plateHeight - 0.12f));
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return new[] { front, back };
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform res = FindDeepChild(root.GetChild(i), targetName);
                if (res != null) return res;
            }
            return null;
        }

        private static void AddIfFound(List<Transform> list, Transform parent, string childName)
        {
            Transform found = FindDeepChild(parent, childName);
            if (found != null) list.Add(found);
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
            TextMeshPro headerTxt = CreateBoardText(root.transform, "HeaderText", new Vector3(0f, 4.28f, -0.14f), 2.95f, new Color(1f, 0.88f, 0.40f), new Vector2(5.85f, 0.50f));
            // Teks Rumus Utama (muat rumus + keterangan variabel + jawaban)
            TextMeshPro formulaTxt = CreateBoardText(root.transform, "FormulaText", new Vector3(-0.35f, 3.22f, -0.14f), 3.35f, Color.white, new Vector2(5.15f, 1.55f));
            formulaTxt.fontSizeMin = 1.6f;
            // Teks Feedback / Petunjuk Bawah (font diperkecil agar lega & tidak sesak)
            TextMeshPro feedbackTxt = CreateBoardText(root.transform, "FeedbackText", new Vector3(0f, 1.98f, -0.14f), 1.65f, new Color(0.84f, 0.95f, 0.88f), new Vector2(6.05f, 0.68f));
            feedbackTxt.fontSizeMin = 1.15f;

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
                string pageHead = i == 0
                    ? "Pengenalan Misi"
                    : (i == 1
                        ? (title.Contains("Fase 2") ? "Tahap 1: Luas Selimut" : (title.Contains("Fase 3") ? "Tahap 1: Balok Cor" : "Tahap 1: Keliling"))
                        : (title.Contains("Fase 3")
                            ? (i == 2 ? "Tahap 2: Keliling" : "Tahap 3 & 4: Lantai Kayu & Pompa")
                            : "Tahap 2: Luas"));
                tutPages.Add(new TutorialPage(pageHead, pages[i]));
            }
            var fPages = typeof(TutorialNpc).GetField("pages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fPages != null) fPages.SetValue(tut, tutPages);

            int missingStudySprites = 0;
            TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(tut, ref missingStudySprites);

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

            // Papan tulisan & status terowongan dihapus sesuai permintaan (hanya arsitektur terowongan & lentera)
            tunnelStatusLabel = null;

            StripAllColliders(archVisuals);

            // 2. Palang Kayu Penghalang Gerbang Terowongan (tertutup awal & terangkat otomatis saat Fase 3 Kolam Ikan tuntas)
            GameObject woodenBarrier = new GameObject("Tunnel_WoodenBarrier");
            woodenBarrier.transform.SetParent(tunnelRoot.transform, false);
            woodenBarrier.transform.localPosition = new Vector3(0f, 0f, -halfLenZ - 0.55f);

            for (int side = -1; side <= 1; side += 2)
            {
                CreateBoxWall(woodenBarrier.transform, $"BarrierPost_{(side < 0 ? "L" : "R")}", new Vector3(side * 2.82f, 1.25f, 0f), new Vector3(0.26f, 2.50f, 0.26f), mats.darkWood);
            }
            CreateBoxWall(woodenBarrier.transform, "BarrierCrossbar_Top", new Vector3(0f, 1.82f, 0f), new Vector3(5.85f, 0.34f, 0.18f), mats.warmWood);
            CreateBoxWall(woodenBarrier.transform, "BarrierCrossbar_Low", new Vector3(0f, 0.96f, 0f), new Vector3(5.85f, 0.34f, 0.18f), mats.warmWood);

            // Aksen garis kuning-oranye di palang atas agar kontras jelas sebagai gerbang tertutup
            for (int st = -2; st <= 2; st++)
            {
                GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = $"BarrierStripe_{st + 2}";
                stripe.transform.SetParent(woodenBarrier.transform, false);
                stripe.transform.localPosition = new Vector3(st * 1.08f, 1.82f, -0.10f);
                stripe.transform.localScale = new Vector3(0.32f, 0.36f, 0.04f);
                stripe.GetComponent<Renderer>().sharedMaterial = mats.guideOrange;
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
            }

            var barrierCollider = woodenBarrier.AddComponent<BoxCollider>();
            barrierCollider.center = new Vector3(0f, 1.35f, 0f);
            barrierCollider.size = new Vector3(5.65f, 2.70f, 0.45f);
            tunnelLockBarrier = woodenBarrier;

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

        private static void CreateIslandPlatformWithPit(
            Transform parent,
            string name,
            Vector3 center,
            Vector3 size,
            Vector3 pitWorldCenter,
            Vector2 pitSize,
            MaterialPalette mats)
        {
            GameObject islandRoot = new GameObject(name);
            islandRoot.transform.SetParent(parent, false);

            float minX = center.x - size.x * 0.5f;
            float maxX = center.x + size.x * 0.5f;
            float minZ = center.z - size.z * 0.5f;
            float maxZ = center.z + size.z * 0.5f;

            float pitMinX = Mathf.Clamp(pitWorldCenter.x - pitSize.x * 0.5f, minX + 1f, maxX - 1f);
            float pitMaxX = Mathf.Clamp(pitWorldCenter.x + pitSize.x * 0.5f, minX + 1f, maxX - 1f);
            float pitMinZ = Mathf.Clamp(pitWorldCenter.z - pitSize.y * 0.5f, minZ + 1f, maxZ - 1f);
            float pitMaxZ = Mathf.Clamp(pitWorldCenter.z + pitSize.y * 0.5f, minZ + 1f, maxZ - 1f);

            void SpawnStrip(string stripName, float x0, float x1, float z0, float z1)
            {
                float w = x1 - x0;
                float d = z1 - z0;
                if (w <= 0.05f || d <= 0.05f) return;

                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = stripName;
                slab.transform.SetParent(islandRoot.transform, false);
                slab.transform.position = new Vector3((x0 + x1) * 0.5f, center.y, (z0 + z1) * 0.5f);
                slab.transform.localScale = new Vector3(w, size.y, d);
                slab.GetComponent<Renderer>().sharedMaterial = mats.meadowGrass;

                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rim.name = $"{stripName}_EarthUnder";
                rim.transform.SetParent(slab.transform, false);
                rim.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                rim.transform.localScale = new Vector3(1.0f, 0.75f, 1.0f);
                rim.GetComponent<Renderer>().sharedMaterial = mats.meadowRim;
                Object.DestroyImmediate(rim.GetComponent<Collider>());
            }

            SpawnStrip("Strip_Left", minX, pitMinX, minZ, maxZ);
            SpawnStrip("Strip_Right", pitMaxX, maxX, minZ, maxZ);
            SpawnStrip("Strip_Front", pitMinX, pitMaxX, minZ, pitMinZ);
            SpawnStrip("Strip_Back", pitMinX, pitMaxX, pitMaxZ, maxZ);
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

            foreach (TMP_Text tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (tmp != null && tmp.name == "PortalLabel")
                {
                    tmp.text = string.Empty;
                    tmp.gameObject.SetActive(false);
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

        private static Material EnsureUnlitTexturedMat(string name, Texture2D tex, Color tint)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            EditorUtility.SetDirty(mat);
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

        private static Material EnsureLiquidWaterMat(string name, Texture2D rippleTex)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Chapter4/StylizedLiquidWater")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader && shader != null)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_MainTex") && rippleTex != null) mat.SetTexture("_MainTex", rippleTex);
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.14f, 0.78f, 0.94f, 1f));
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.04f, 0.44f, 0.68f, 1f));
            if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.84f, 0.98f, 1f, 1f));
            if (mat.HasProperty("_BaseAlpha")) mat.SetFloat("_BaseAlpha", 0.60f);
            if (mat.HasProperty("_WaveAmplitude")) mat.SetFloat("_WaveAmplitude", 0.032f);
            if (mat.HasProperty("_WaveFrequency")) mat.SetFloat("_WaveFrequency", 2.2f);
            if (mat.HasProperty("_WaveSpeed")) mat.SetFloat("_WaveSpeed", 2.1f);
            if (mat.HasProperty("_TexScale")) mat.SetFloat("_TexScale", 0.35f);
            mat.renderQueue = 3000;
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

        /// <summary>
        /// Membangun tiang ukur tinggi dinding sumur (t) beserta tick ujung bawah & atas secara idempoten.
        /// </summary>
        public static void BuildWellHeightGuide(
            Transform guideRoot,
            Material guideMat,
            ICollection<Renderer> outRenderers,
            float wallHeight = 1.56f)
        {
            if (guideRoot == null) return;

            string[] existingNames = { "Guide_HeightBar", "Guide_HeightTickBottom", "Guide_HeightTickTop" };
            foreach (string childName in existingNames)
            {
                Transform existing = guideRoot.Find(childName);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }

            CreateHeightBarSegment(guideRoot, "Guide_HeightBar", new Vector3(2.24f, wallHeight * 0.5f, 0f), new Vector3(0.08f, wallHeight, 0.08f), guideMat, outRenderers);
            CreateHeightBarSegment(guideRoot, "Guide_HeightTickBottom", new Vector3(2.08f, 0.03f, 0f), new Vector3(0.36f, 0.05f, 0.08f), guideMat, outRenderers);
            CreateHeightBarSegment(guideRoot, "Guide_HeightTickTop", new Vector3(2.08f, wallHeight - 0.01f, 0f), new Vector3(0.36f, 0.05f, 0.08f), guideMat, outRenderers);
        }

        private static void CreateHeightBarSegment(
            Transform parent,
            string objName,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            ICollection<Renderer> outRenderers)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer rend = go.GetComponent<Renderer>();
            if (mat != null) rend.sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (outRenderers != null && !outRenderers.Contains(rend)) outRenderers.Add(rend);
        }

        /// <summary>
        /// Memperbarui Fase 2 Sumur di SC_Chapter4-Revisi.unity secara non-destruktif
        /// tanpa membangun ulang atau menimpa Fase 1 dan Fase 3 (Wooden Deck).
        /// </summary>
        [MenuItem("Tools/Chapter4/Patch Phase 2 Well Lateral Area (Non-Destructive)")]
        public static void ApplyPhase2WellLateralAreaPatchToActiveScene()
        {
            const string ch4ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ch4ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ch4ScenePath, OpenSceneMode.Single);
            }

            ConfigureBlueprintTextureImport(Sumur1TexPath);
            Texture2D sumur1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Sumur1TexPath);
            Material sumur1Mat = EnsureTransparentMat("Mat_Ch4_Blueprint_Sumur1", sumur1Tex, Color.white, true);
            Material guideYellowMat = EnsureUnlitSolidMat("Mat_Ch4_GuideYellow", new Color(1.0f, 0.90f, 0.16f));

            // 1. Phase_2_Manager: Stage 1 target = 440 cm² (r = 7 cm, t = 10 cm)
            GameObject phase2Go = FindInSceneByName(scene, "Phase_2_Manager");
            Chapter4PhaseInstance phase2 = phase2Go != null ? phase2Go.GetComponent<Chapter4PhaseInstance>() : null;
            if (phase2 == null)
            {
                Debug.LogError("[Chapter4RevisiBuilder] Phase_2_Manager tidak ditemukan di SC_Chapter4-Revisi.unity!");
                return;
            }
            var soPhase2 = new SerializedObject(phase2);
            soPhase2.FindProperty("expectedPerimeterMeters").intValue = 440;
            soPhase2.FindProperty("areaNumA").intValue = 7;
            soPhase2.FindProperty("areaNumB").intValue = 7;
            soPhase2.FindProperty("expectedAreaUnits").intValue = 154;
            soPhase2.FindProperty("areaSolvedPraise").stringValue = "Benar! Penutup sumur akan segera dipasang!";
            soPhase2.ApplyModifiedProperties();
            EditorUtility.SetDirty(phase2);

            // 2. WellPlot_Phase2: Tiang ukur tinggi t + patok lapangan sebelah sumur
            GameObject wellGo = FindInSceneByName(scene, "WellPlot_Phase2");
            AnimatedWellPlot wellPlot = wellGo != null ? wellGo.GetComponent<AnimatedWellPlot>() : null;
            if (wellPlot == null)
            {
                Debug.LogError("[Chapter4RevisiBuilder] WellPlot_Phase2 tidak ditemukan di SC_Chapter4-Revisi.unity!");
                return;
            }
            Transform guideRoot = wellGo.transform.Find("Well_MeasurementGuides");
            if (guideRoot == null)
            {
                var grGo = new GameObject("Well_MeasurementGuides");
                grGo.transform.SetParent(wellGo.transform, false);
                guideRoot = grGo.transform;
            }
            var heightRenderers = new List<Renderer>();
            BuildWellHeightGuide(guideRoot, guideYellowMat, heightRenderers);

            var soWell = new SerializedObject(wellPlot);
            soWell.FindProperty("measurementGuideRoot").objectReferenceValue = guideRoot.gameObject;
            soWell.FindProperty("guideNormalMat").objectReferenceValue = guideYellowMat;

            SerializedProperty guideListProp = soWell.FindProperty("guideRenderers");
            var keptRenderers = new List<Renderer>();
            for (int i = 0; i < guideListProp.arraySize; i++)
            {
                if (guideListProp.GetArrayElementAtIndex(i).objectReferenceValue is Renderer existingR &&
                    existingR != null &&
                    !keptRenderers.Contains(existingR))
                {
                    keptRenderers.Add(existingR);
                }
            }
            foreach (Renderer hr in heightRenderers)
            {
                if (hr != null && !keptRenderers.Contains(hr)) keptRenderers.Add(hr);
            }
            guideListProp.ClearArray();
            for (int i = 0; i < keptRenderers.Count; i++)
            {
                guideListProp.InsertArrayElementAtIndex(i);
                guideListProp.GetArrayElementAtIndex(i).objectReferenceValue = keptRenderers[i];
            }

            SerializedProperty stakesProp = soWell.FindProperty("dimensionStakes");
            if (stakesProp != null && stakesProp.arraySize >= 2)
            {
                SerializedProperty stake2 = stakesProp.GetArrayElementAtIndex(1);
                stake2.FindPropertyRelative("hiddenText").stringValue = "Sumur Belum Jadi\nButuh Selimut & Penutup";
                stake2.FindPropertyRelative("revealedText").stringValue = "Tinggi (t) = 10 cm\nLuas Selimut (cm²)";
            }
            soWell.ApplyModifiedProperties();
            wellPlot.ApplyStageVisuals(PhaseProgressState.LockedByNpc);
            EditorUtility.SetDirty(wellPlot);

            // 3. Chalkboard_Phase2: Pastikan blueprintStage1Material terikat ke Mat_Ch4_Blueprint_Sumur1
            GameObject boardGo = FindInSceneByName(scene, "Chalkboard_Phase2");
            ChalkboardController board = boardGo != null ? boardGo.GetComponent<ChalkboardController>() : null;
            if (board != null)
            {
                var soBoard = new SerializedObject(board);
                soBoard.FindProperty("blueprintStage1Material").objectReferenceValue = sumur1Mat;
                soBoard.ApplyModifiedProperties();
                EditorUtility.SetDirty(board);
            }

            // 4. NPC_Petani_2: Perbarui dialog Stage 1 ke Luas Selimut Tabung & arahkan pemain ke patok tinggi sumur
            GameObject npc2Go = FindInSceneByName(scene, "NPC_Petani_2");
            TutorialNpc npc2 = npc2Go != null ? npc2Go.GetComponent<TutorialNpc>() : null;
            if (npc2 != null)
            {
                var soNpc = new SerializedObject(npc2);
                SerializedProperty pagesProp = soNpc.FindProperty("pages");
                if (pagesProp != null && pagesProp.arraySize >= 2)
                {
                    SerializedProperty p1 = pagesProp.GetArrayElementAtIndex(1);
                    p1.FindPropertyRelative("pageTitle").stringValue = "Tahap 1: Luas Selimut";
                    p1.FindPropertyRelative("pageContent").stringValue =
                        "Untuk membuat dinding sumur, paman perlu menghitung luas selimut tabung (dinding sumur) itu. Coba lihat rumus di papan tulis dan cek patok ukuran tinggi (t) serta jari-jari (r) di samping sumur!";
                }
                soNpc.ApplyModifiedProperties();
                int missingStudySprites = 0;
                TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(npc2, ref missingStudySprites);
                EditorUtility.SetDirty(npc2);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[Chapter4RevisiBuilder]</color> Patch non-destruktif Fase 2 Sumur (Luas Selimut Tabung = 440 cm² + Guide_HeightBar + Patok t=10 cm) BERHASIL disimpan ke SC_Chapter4-Revisi.unity!");
        }

        /// <summary>
        /// Memperbarui Fase 3 Kolam Segitiga di SC_Chapter4-Revisi.unity secara non-destruktif
        /// tanpa membangun ulang atau menimpa Fase 1 dan Fase 2 (Selimut Tabung).
        /// </summary>
        [MenuItem("Tools/Chapter4/Patch Phase 3 Brick Wall Stage (Non-Destructive)")]
        public static void ApplyPhase3BrickWallPatchToActiveScene()
        {
            const string ch4ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ch4ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ch4ScenePath, OpenSceneMode.Single);
            }

            ConfigureModelFbxImport(PondFbxPath);
            ConfigureBlueprintTextureImport(PondBlockLpTexPath);
            ConfigureBlueprintTextureImport(PondSiku1TexPath);
            ConfigureBlueprintTextureImport(PondBrickTexPath);
            ConfigureBlueprintTextureImport(PondSiku2TexPath);

            Texture2D pencilTex = EnsurePencilCircleTexture();
            Texture2D paperTex = EnsureNotebookGridTexture();
            MaterialPalette mats = BuildMaterials(pencilTex, paperTex);

            if (mats.blueprintPondBlockLp != null)
            {
                if (mats.blueprintPondBlockLp.HasProperty("_QueueOffset")) mats.blueprintPondBlockLp.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondBlockLp.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondBlockLp);
            }
            if (mats.blueprintPondSiku1 != null)
            {
                if (mats.blueprintPondSiku1.HasProperty("_QueueOffset")) mats.blueprintPondSiku1.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondSiku1.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondSiku1);
            }
            if (mats.blueprintPondBrick != null)
            {
                if (mats.blueprintPondBrick.HasProperty("_QueueOffset")) mats.blueprintPondBrick.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondBrick.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondBrick);
            }
            if (mats.blueprintPondSiku2 != null)
            {
                if (mats.blueprintPondSiku2.HasProperty("_QueueOffset")) mats.blueprintPondSiku2.SetFloat("_QueueOffset", -50f);
                mats.blueprintPondSiku2.renderQueue = 2950;
                EditorUtility.SetDirty(mats.blueprintPondSiku2);
            }

            // 1. Phase_3_Manager: Set A tetap (Stage 1 Lp Balok Cor = 4800 cm² -> Stage 2 K = 36 m auto pasang balok -> Stage 3 L_kayu = 42 m²)
            GameObject phase3Go = FindInSceneByName(scene, "Phase_3_Manager");
            Chapter4PhaseInstance phase3 = phase3Go != null ? phase3Go.GetComponent<Chapter4PhaseInstance>() : null;
            if (phase3 == null)
            {
                Debug.LogError("[Chapter4RevisiBuilder] Phase_3_Manager tidak ditemukan di SC_Chapter4-Revisi.unity!");
                return;
            }
            var soPhase3 = new SerializedObject(phase3);
            soPhase3.FindProperty("perimeterNumA").intValue = 12;
            soPhase3.FindProperty("perimeterNumB").intValue = 9;
            soPhase3.FindProperty("expectedPerimeterMeters").intValue = 36;
            soPhase3.FindProperty("areaNumA").intValue = 16;
            soPhase3.FindProperty("areaNumB").intValue = 12;
            soPhase3.FindProperty("expectedAreaUnits").intValue = 42;
            soPhase3.FindProperty("pondBlockLengthCm").intValue = 50;
            soPhase3.FindProperty("pondBlockWidthCm").intValue = 20;
            soPhase3.FindProperty("pondBlockHeightCm").intValue = 20;
            soPhase3.FindProperty("pondBlockLpBpMat").objectReferenceValue = mats.blueprintPondBlockLp;
            soPhase3.FindProperty("pondSikuBp1Mat").objectReferenceValue = mats.blueprintPondSiku1;
            soPhase3.FindProperty("pondBrickBpMat").objectReferenceValue = mats.blueprintPondBrick;
            soPhase3.FindProperty("pondSikuBp2Mat").objectReferenceValue = mats.blueprintPondSiku2;
            soPhase3.ApplyModifiedProperties();
            EditorUtility.SetDirty(phase3);

            // 2. PondPlot_Phase3: Material balok bata baru + Stakes_Siku_Brick + Pond_Siku_BrickSample
            GameObject pondGo = FindInSceneByName(scene, "PondPlot_Phase3");
            AnimatedPondPlot pondPlot = pondGo != null ? pondGo.GetComponent<AnimatedPondPlot>() : null;
            if (pondPlot == null)
            {
                Debug.LogError("[Chapter4RevisiBuilder] PondPlot_Phase3 tidak ditemukan di SC_Chapter4-Revisi.unity!");
                return;
            }
            Transform fbxTransform = pondGo.transform.Find("Pond_YUpPivot/Pond_BlenderModel");
            if (fbxTransform == null)
            {
                Debug.LogError("[Chapter4RevisiBuilder] Pond_BlenderModel tidak ditemukan di dalam PondPlot_Phase3!");
                return;
            }
            ApplyPondFbxMaterials(fbxTransform.gameObject, mats);
            AnimatedPondPlot.VariantRefs sikuRefs = ExtractPondVariantRefs(fbxTransform, "Pond_Siku");
            AnimatedPondPlot.VariantRefs samaKakiRefs = ExtractPondVariantRefs(fbxTransform, "Pond_SamaKaki");

            Transform existingBrickRoot = pondGo.transform.Find("Stakes_Siku_Brick");
            if (existingBrickRoot != null) Object.DestroyImmediate(existingBrickRoot.gameObject);
            GameObject sikuBrickStakesRoot = new GameObject("Stakes_Siku_Brick");
            sikuBrickStakesRoot.transform.SetParent(pondGo.transform, false);
            TextMeshPro[] sikuBrick = CreateDoubleSidedPondStake(
                sikuBrickStakesRoot.transform,
                "Siku_BrickStake",
                new Vector3(6.55f, 0f, -5.85f),
                18f,
                mats,
                scale: 0.84f,
                useWarmWoodPlate: true);

            GameObject sikuStakesRoot = pondGo.transform.Find("Stakes_Siku")?.gameObject;
            GameObject sikuOuterStakesRoot = pondGo.transform.Find("Stakes_Siku_Outer")?.gameObject;
            TextMeshPro[] sikuA = pondGo.transform.Find("Stakes_Siku/Siku_StakeA")?.GetComponentsInChildren<TextMeshPro>(true);
            TextMeshPro[] sikuT = pondGo.transform.Find("Stakes_Siku/Siku_StakeT")?.GetComponentsInChildren<TextMeshPro>(true);
            TextMeshPro[] sikuC = pondGo.transform.Find("Stakes_Siku/Siku_StakeC")?.GetComponentsInChildren<TextMeshPro>(true);
            TextMeshPro[] sikuOuterA = pondGo.transform.Find("Stakes_Siku_Outer/Siku_OuterStakeA")?.GetComponentsInChildren<TextMeshPro>(true);
            TextMeshPro[] sikuOuterT = pondGo.transform.Find("Stakes_Siku_Outer/Siku_OuterStakeT")?.GetComponentsInChildren<TextMeshPro>(true);
            Transform outerStakeCT = sikuOuterStakesRoot != null ? sikuOuterStakesRoot.transform.Find("Siku_OuterStakeC") : null;
            TextMeshPro[] sikuOuterC = outerStakeCT != null
                ? outerStakeCT.GetComponentsInChildren<TextMeshPro>(true)
                : (sikuOuterStakesRoot != null
                    ? CreateDoubleSidedPondStake(sikuOuterStakesRoot.transform, "Siku_OuterStakeC", new Vector3(2.20f, 0f, 2.50f), 42f, mats, scale: 0.84f, useWarmWoodPlate: true)
                    : null);

            pondPlot.ConfigureReferences(
                sikuRefs,
                samaKakiRefs,
                sikuStakesRoot,
                null,
                sikuA,
                sikuT,
                sikuC,
                null,
                null,
                null,
                null,
                null,
                null,
                sikuOuterStakesRoot,
                sikuOuterA,
                sikuOuterT,
                sikuBrickStakesRoot,
                sikuBrick,
                sikuOuterC);
            pondPlot.ApplyEditModePreview(true, false);
            EditorUtility.SetDirty(pondPlot);

            // 3. Chalkboard_Phase3: Stage 1 (Lp Balok Cor) -> Stage 2 (Keliling) -> Stage 3 (Lantai Kayu)
            GameObject board3Go = FindInSceneByName(scene, "Chalkboard_Phase3");
            ChalkboardController board3 = board3Go != null ? board3Go.GetComponent<ChalkboardController>() : null;
            if (board3 != null)
            {
                var soBoard3 = new SerializedObject(board3);
                soBoard3.FindProperty("blueprintStage1Material").objectReferenceValue = mats.blueprintPondBlockLp;
                soBoard3.FindProperty("blueprintStage2Material").objectReferenceValue = mats.blueprintPondSiku1;
                soBoard3.FindProperty("blueprintStage3Material").objectReferenceValue = mats.blueprintPondSiku2;
                soBoard3.ApplyModifiedProperties();
                EditorUtility.SetDirty(board3);
            }

            // 4. NPC_Petani_3: 4 halaman pengenalan Lp Balok Cor -> Keliling -> Lantai Kayu & Pompa (PrefabInstance override)
            GameObject npc3Go = FindInSceneByName(scene, "NPC_Petani_3");
            TutorialNpc npc3 = npc3Go != null ? npc3Go.GetComponent<TutorialNpc>() : null;
            if (npc3 != null)
            {
                var soNpc3 = new SerializedObject(npc3);
                SerializedProperty pagesProp = soNpc3.FindProperty("pages");
                if (pagesProp != null)
                {
                    var newPages = new (string title, string content)[]
                    {
                        ("Pengenalan Misi", "Halo Poly dan Olly! Di depan sana ada kolam ikan yang pondasi dasarnya sudah siap, tetapi dinding balok cor dan lantai kayunya rusak!"),
                        ("Tahap 1: Balok Cor", "Pertama, paman sudah menyiapkan contoh dan tumpukan balok cor di samping kolam. Cek ukuran p, l, t di patoknya lalu hitung luas permukaan 1 balok cor!"),
                        ("Tahap 2: Keliling", "Setelah itu, bantu paman hitung keliling kolam ikan (a1 + b1 + c1) agar seluruh balok cor dinding kolam otomatis terpasang rapi mengelilingi kolam!"),
                        ("Tahap 3 & 4: Lantai Kayu & Pompa", "Setelah dinding balok cor terpasang, hitung luas lantai kayu di sekeliling kolam (luas segitiga luar dikurangi segitiga dalam), lalu isi air kolam memakai dua pompa air!")
                    };
                    pagesProp.ClearArray();
                    for (int i = 0; i < newPages.Length; i++)
                    {
                        pagesProp.InsertArrayElementAtIndex(i);
                        SerializedProperty elem = pagesProp.GetArrayElementAtIndex(i);
                        elem.FindPropertyRelative("pageTitle").stringValue = newPages[i].title;
                        elem.FindPropertyRelative("pageContent").stringValue = newPages[i].content;
                    }
                }
                soNpc3.ApplyModifiedProperties();
                int missingStudySprites = 0;
                TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(npc3, ref missingStudySprites);
                EditorUtility.SetDirty(npc3);
                if (PrefabUtility.IsPartOfPrefabInstance(npc3))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(npc3);
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[Chapter4RevisiBuilder]</color> Patch non-destruktif Fase 3 Kolam (K=36 m -> 72 Balok Bata -> L_kayu=42 m² + 72 bata FBX) BERHASIL disimpan ke SC_Chapter4-Revisi.unity!");
        }

        private static GameObject FindInSceneByName(Scene scene, string targetName)
        {
            if (!scene.IsValid()) return null;
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (rootGo.name == targetName) return rootGo;
                foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == targetName) return t.gameObject;
                }
            }
            return null;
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
