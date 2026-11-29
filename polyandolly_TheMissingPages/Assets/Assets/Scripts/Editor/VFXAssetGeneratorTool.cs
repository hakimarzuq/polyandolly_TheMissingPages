using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;
using Chapter1.AdventureObstacles;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builds the full Tactile Papercraft VFX Pipeline in Unity 6:
    /// 1. Configures import settings on procedural textures (Assets/Textures/VFX/)
    /// 2. Loads the 8 approved Blender 4.5 3D VFX meshes from Assets/Models/VFX/VFX_Papercraft_Meshes.fbx
    /// 3. Creates custom URP 17.6 materials (Assets/Materials/VFX/)
    /// 4. Generates 31 multi-layered Shuriken ParticleSystem prefabs in Assets/Resources/VFX/Prefabs/
    /// 5. Populates Assets/Resources/VFX/VFXLibrary.asset
    /// 6. Configures new hybrid VFX WAVs & creates/wires 6 SoundEventSO assets into AudioLibrary.asset
    /// </summary>
    public static class VFXAssetGeneratorTool
    {
        private const string TexturesDir = "Assets/Textures/VFX";
        private const string FbxPath = "Assets/Models/VFX/VFX_Papercraft_Meshes.fbx";
        private const string MaterialsDir = "Assets/Materials/VFX";
        private const string PrefabsDir = "Assets/Resources/VFX/Prefabs";
        private const string LibraryPath = "Assets/Resources/VFX/VFXLibrary.asset";

        [MenuItem("Tools/Poly & Olly/VFX/Build Papercraft VFX Library & Prefabs")]
        public static void BuildAllVFXAssets()
        {
            AssetDatabase.Refresh();
            EnsureFolders();

            ConfigureTextures();
            var meshes = LoadBlenderMeshes();
            var mats = BuildMaterials();
            var library = BuildPrefabsAndLibrary(meshes, mats);
            WireNewVfxAudioEvents();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[VFXAssetGeneratorTool] Built {library.entries.Count} papercraft VFX prefabs + 6 new SoundEventSO assets!");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Materials/VFX",
                "Assets/Resources/VFX",
                "Assets/Resources/VFX/Prefabs",
                "Assets/Audio/Events/VFX"
            };
            foreach (var d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    string leaf = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        private static void ConfigureTextures()
        {
            if (!Directory.Exists(TexturesDir)) return;
            foreach (string file in Directory.GetFiles(TexturesDir, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;
                bool isNoise = assetPath.EndsWith("TileableNoise.png", StringComparison.OrdinalIgnoreCase);
                TextureWrapMode targetWrap = isNoise ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool needsUpdate = imp.textureType != TextureImporterType.Default ||
                                   imp.alphaSource != TextureImporterAlphaSource.FromInput ||
                                   imp.alphaIsTransparency != !isNoise ||
                                   imp.sRGBTexture != !isNoise ||
                                   !imp.mipmapEnabled ||
                                   imp.wrapMode != targetWrap ||
                                   imp.filterMode != FilterMode.Bilinear;
                if (!needsUpdate) continue;

                imp.textureType = TextureImporterType.Default;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = !isNoise;
                imp.sRGBTexture = !isNoise;
                imp.mipmapEnabled = true;
                imp.wrapMode = targetWrap;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }
        }

        private static Dictionary<string, Mesh> LoadBlenderMeshes()
        {
            var dict = new Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);
            var assets = AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            if (assets != null)
            {
                foreach (var obj in assets)
                {
                    if (obj is Mesh m)
                    {
                        dict[m.name] = m;
                    }
                }
            }
            return dict;
        }

        private class MaterialBundle
        {
            public Material paperMeshMat;
            public Material paperTriangleMat;
            public Material paperStripMat;
            public Material sparkleStarMat;
            public Material cartoonPuffMat;
            public Material shockRingMat;
            public Material speedStreakMat;
            public Material waterRippleMat;
            public Material dropShadowMat;
            public Material telekinesisBeamMat;
            public Material windRibbonMat;
        }

        private static MaterialBundle BuildMaterials()
        {
            var bundle = new MaterialBundle();
            Shader paperShader = Shader.Find("PolyAndOlly/VFX/PaperConfetti") ?? Shader.Find("Universal Render Pipeline/Lit");
            Shader ringShader = Shader.Find("PolyAndOlly/VFX/StylizedShockRing") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader beamShader = Shader.Find("PolyAndOlly/VFX/TelekinesisBeam") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader shadowShader = Shader.Find("PolyAndOlly/VFX/DropShadowRing") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");

            Texture2D texTri = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_PaperTriangle.png");
            Texture2D texStrip = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_PaperStrip.png");
            Texture2D texStar = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_SparkleStar4.png");
            Texture2D texPuff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_CartoonPuff.png");
            Texture2D texRing = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_ShockRing.png");
            Texture2D texStreak = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_SpeedStreak.png");
            Texture2D texWindRibbon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_WindRibbon.png");
            Texture2D texWater = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_WaterRipple.png");
            Texture2D texShadow = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_DropShadowRing.png");
            Texture2D texNoise = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_TileableNoise.png");

            bundle.paperMeshMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_PaperMesh.mat", paperShader, m =>
            {
                m.SetTexture("_BaseMap", Texture2D.whiteTexture);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Cutoff", 0.1f);
                m.SetFloat("_ShadowFloor", 0.62f);
                m.SetFloat("_BackfaceShade", 0.88f);
                m.enableInstancing = true;
            });

            bundle.paperTriangleMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_PaperTriangle.mat", paperShader, m =>
            {
                m.SetTexture("_BaseMap", texTri);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Cutoff", 0.25f);
                m.SetFloat("_ShadowFloor", 0.65f);
                m.enableInstancing = true;
            });

            bundle.paperStripMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_PaperStrip.mat", paperShader, m =>
            {
                m.SetTexture("_BaseMap", texStrip);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Cutoff", 0.25f);
                m.enableInstancing = true;
            });

            bundle.cartoonPuffMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_CartoonPuff.mat", paperShader, m =>
            {
                m.SetTexture("_BaseMap", texPuff);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Cutoff", 0.30f);
                m.SetFloat("_ShadowFloor", 0.72f);
                m.enableInstancing = true;
            });

            bundle.sparkleStarMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_SparkleStar.mat", ringShader, m =>
            {
                m.SetTexture("_BaseMap", texStar);
                m.SetTexture("_NoiseMap", texNoise);
                m.SetColor("_BaseColor", Color.white);
                m.SetColor("_EmissionColor", new Color(1.45f, 1.45f, 1.35f, 1f));
                m.SetFloat("_WobbleAmp", 0.0f);
                m.SetFloat("_AdditiveBoost", 0.45f);
            });

            bundle.shockRingMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_ShockRing.mat", ringShader, m =>
            {
                m.SetTexture("_BaseMap", texRing);
                m.SetTexture("_NoiseMap", texNoise);
                m.SetColor("_BaseColor", Color.white);
                m.SetColor("_EmissionColor", new Color(1.35f, 1.35f, 1.35f, 1f));
                m.SetFloat("_WobbleAmp", 0.022f);
                m.SetFloat("_ScrollSpeed", 2.4f);
                m.SetFloat("_AdditiveBoost", 0.35f);
            });

            bundle.speedStreakMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_SpeedStreak.mat", ringShader, m =>
            {
                m.SetTexture("_BaseMap", texStreak);
                m.SetTexture("_NoiseMap", texNoise);
                m.SetColor("_BaseColor", Color.white);
                m.SetColor("_EmissionColor", new Color(1.4f, 1.4f, 1.4f, 1f));
                m.SetFloat("_WobbleAmp", 0.0f);
                m.SetFloat("_AdditiveBoost", 0.45f);
            });

            bundle.windRibbonMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_WindRibbon.mat", ringShader, m =>
            {
                m.SetTexture("_BaseMap", texWindRibbon != null ? texWindRibbon : texStreak);
                m.SetTexture("_NoiseMap", texNoise);
                m.SetTextureScale("_NoiseMap", new Vector2(1.5f, 1.0f));
                m.SetColor("_BaseColor", new Color(0.84f, 0.99f, 1.0f, 0.92f));
                m.SetColor("_EmissionColor", new Color(1.15f, 1.38f, 1.45f, 1f));
                m.SetFloat("_WobbleAmp", 0.010f);
                m.SetFloat("_ScrollSpeed", 2.4f);
                m.SetFloat("_AdditiveBoost", 0.35f);
            });

            bundle.waterRippleMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_WaterRipple.mat", ringShader, m =>
            {
                m.SetTexture("_BaseMap", texWater);
                m.SetTexture("_NoiseMap", texNoise);
                m.SetColor("_BaseColor", Color.white);
                m.SetColor("_EmissionColor", new Color(1.1f, 1.25f, 1.35f, 1f));
                m.SetFloat("_WobbleAmp", 0.018f);
                m.SetFloat("_ScrollSpeed", 1.5f);
                m.SetFloat("_AdditiveBoost", 0.25f);
            });

            bundle.dropShadowMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_DropShadowRing.mat", shadowShader, m =>
            {
                m.SetTexture("_BaseMap", texShadow);
                m.SetColor("_ShadowColor", new Color(0.04f, 0.06f, 0.12f, 0.45f));
                m.SetColor("_RingColor", new Color(0.22f, 0.92f, 1.0f, 0.90f));
                m.SetFloat("_GlobalAlpha", 0.90f);
            });

            bundle.telekinesisBeamMat = CreateOrUpdateMat($"{MaterialsDir}/Mat_VFX_TelekinesisBeam.mat", beamShader, m =>
            {
                m.SetTexture("_NoiseMap", texNoise);
                m.SetTextureScale("_NoiseMap", new Vector2(2.5f, 1f));
                m.SetColor("_CoreColor", new Color(0.55f, 2.3f, 2.5f, 1f));
                m.SetColor("_EdgeColor", new Color(0.18f, 0.95f, 1.85f, 1f));
                m.SetFloat("_ScrollSpeed", 3.2f);
                m.SetFloat("_PulseFreq", 6.5f);
                m.SetFloat("_WaveAmp", 0.035f);
                m.SetFloat("_CoreWidth", 3.2f);
            });

            return bundle;
        }

        private static Material CreateOrUpdateMat(string path, Shader shader, Action<Material> setup)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            setup?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VFXLibrarySO BuildPrefabsAndLibrary(Dictionary<string, Mesh> meshes, MaterialBundle mats)
        {
            VFXLibrarySO lib = AssetDatabase.LoadAssetAtPath<VFXLibrarySO>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<VFXLibrarySO>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            lib.dropShadowMaterial = mats.dropShadowMat;
            lib.telekinesisBeamMaterial = mats.telekinesisBeamMat;
            lib.paperDebrisMaterial = mats.paperMeshMat;
            lib.windRibbonMaterial = mats.windRibbonMat;
            lib.sparkleStarMaterial = mats.sparkleStarMat;
            meshes.TryGetValue("VFX_Mesh_OrigamiTriangle", out lib.origamiTriangleMesh);
            meshes.TryGetValue("VFX_Mesh_PaperStrip", out lib.paperStripMesh);
            meshes.TryGetValue("VFX_Mesh_CrumpledPaper", out lib.crumpledPaperMesh);
            meshes.TryGetValue("VFX_Mesh_SparkleStar4", out lib.sparkleStar4Mesh);

            meshes.TryGetValue("VFX_Mesh_CartoonPuff", out Mesh puffMesh);
            meshes.TryGetValue("VFX_Mesh_ShockRingJagged", out Mesh shockMesh);
            meshes.TryGetValue("VFX_Mesh_ImpactSpikeCrown", out Mesh slamCrownMesh);
            meshes.TryGetValue("VFX_Mesh_WaterSplashCrown", out Mesh waterCrownMesh);

            // Tearaway Palette Colors
            Color cKraft = new Color(0.92f, 0.78f, 0.58f, 1f);
            Color cGrass = new Color(0.45f, 0.88f, 0.42f, 1f);
            Color cWood = new Color(0.84f, 0.62f, 0.36f, 1f);
            Color cStone = new Color(0.82f, 0.85f, 0.90f, 1f);
            Color cMetal = new Color(0.55f, 0.88f, 1.00f, 1f);
            Color cWater = new Color(0.32f, 0.82f, 1.00f, 1f);
            Color cGold = new Color(1.00f, 0.84f, 0.22f, 1f);
            Color cCoral = new Color(1.00f, 0.38f, 0.44f, 1f);
            Color cTeal = new Color(0.18f, 0.90f, 0.82f, 1f);
            Color cCream = new Color(1.00f, 0.97f, 0.90f, 1f);

            // 1. Footsteps (6 surfaces)
            RegisterPrefab(lib, VFXId.FootstepCardboard, "VFX_Footstep_Cardboard", root =>
            {
                AddBurstPuffLayer(root, "Puffs", mats.paperMeshMat, puffMesh, cKraft, 3, 0.22f, 0.36f, 0.26f, 1.4f, 0.25f);
            });
            RegisterPrefab(lib, VFXId.FootstepGrass, "VFX_Footstep_Grass", root =>
            {
                AddBurstPuffLayer(root, "LeafBits", mats.paperMeshMat, lib.origamiTriangleMesh, cGrass, 5, 0.16f, 0.28f, 0.35f, 2.2f, 0.8f);
                AddBurstPuffLayer(root, "SoftDust", mats.paperMeshMat, puffMesh, cCream, 2, 0.18f, 0.28f, 0.25f, 1.2f, 0.2f);
            });
            RegisterPrefab(lib, VFXId.FootstepWood, "VFX_Footstep_Wood", root =>
            {
                AddBurstPuffLayer(root, "WoodDust", mats.paperMeshMat, puffMesh, cWood, 3, 0.20f, 0.34f, 0.26f, 1.5f, 0.25f);
            });
            RegisterPrefab(lib, VFXId.FootstepStone, "VFX_Footstep_Stone", root =>
            {
                AddBurstPuffLayer(root, "StonePuff", mats.paperMeshMat, puffMesh, cStone, 4, 0.20f, 0.32f, 0.28f, 1.8f, 0.35f);
            });
            RegisterPrefab(lib, VFXId.FootstepMetal, "VFX_Footstep_Metal", root =>
            {
                AddSparkleBurstLayer(root, "MicroSparks", mats.sparkleStarMat, new Color(0.75f, 0.95f, 1.0f), 4, 0.18f, 0.28f, 0.22f, 2.4f);
            });
            RegisterPrefab(lib, VFXId.FootstepWater, "VFX_Footstep_Water", root =>
            {
                AddRingLayer(root, "WaterRing", mats.waterRippleMat, cWater, 0.35f, 1.15f, 0.38f);
                AddBurstPuffLayer(root, "Droplets", mats.paperMeshMat, lib.origamiTriangleMesh, cWater, 5, 0.14f, 0.22f, 0.32f, 2.4f, 1.2f);
            });

            // 2. Skid, Jump, DoubleJump, Landings
            RegisterPrefab(lib, VFXId.SkidPuff, "VFX_Player_SkidPuff", root =>
            {
                AddBurstPuffLayer(root, "SkidClouds", mats.paperMeshMat, puffMesh, cCream, 6, 0.26f, 0.42f, 0.38f, 2.6f, 0.15f);
                AddBurstPuffLayer(root, "PaperScraps", mats.paperMeshMat, lib.origamiTriangleMesh, cKraft, 5, 0.18f, 0.26f, 0.42f, 2.8f, 0.6f);
            });

            RegisterPrefab(lib, VFXId.JumpPuff, "VFX_Player_JumpPuff", root =>
            {
                AddBurstPuffLayer(root, "JumpClouds", mats.paperMeshMat, puffMesh, cCream, 6, 0.26f, 0.42f, 0.35f, 2.4f, 0.1f);
                AddRingLayer(root, "TakeoffRing", mats.shockRingMat, cCream, 0.4f, 1.35f, 0.28f);
            });

            RegisterPrefab(lib, VFXId.DoubleJumpRing, "VFX_Player_DoubleJumpRing", root =>
            {
                AddRingLayer(root, "AirRing", mats.shockRingMat, cTeal, 0.45f, 1.85f, 0.32f);
                AddMeshSpinLayer(root, "StarRing", mats.paperMeshMat, lib.sparkleStar4Mesh, cGold, 8, 0.20f, 0.34f, 0.42f, 3.2f, 0.4f);
            });

            RegisterPrefab(lib, VFXId.LandSoft, "VFX_Player_LandSoft", root =>
            {
                AddBurstPuffLayer(root, "LandClouds", mats.paperMeshMat, puffMesh, cCream, 6, 0.24f, 0.38f, 0.34f, 2.3f, 0.2f);
            });

            RegisterPrefab(lib, VFXId.LandHeavy, "VFX_Player_LandHeavy", root =>
            {
                AddRingLayer(root, "LandRing", mats.shockRingMat, cCream, 0.5f, 2.25f, 0.36f);
                AddBurstPuffLayer(root, "HeavyClouds", mats.paperMeshMat, puffMesh, cKraft, 10, 0.32f, 0.52f, 0.46f, 3.6f, 0.3f);
                AddConfettiLayer(root, "PaperChips", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cKraft, cGold, cCream }, 8, 0.20f, 0.32f, 0.55f, 4.2f);
            });

            // 3. Ground Slam (Hang, Descent Trail, Impact)
            RegisterPrefab(lib, VFXId.SlamHangFlash, "VFX_Slam_HangFlash", root =>
            {
                AddSparkleBurstLayer(root, "AnticipationStar", mats.sparkleStarMat, cGold, 3, 0.7f, 1.25f, 0.22f, 0.4f);
                AddRingLayer(root, "HangContractRing", mats.shockRingMat, cCoral, 1.6f, 0.25f, 0.20f);
            });

            RegisterPrefab(lib, VFXId.SlamDescentTrail, "VFX_Slam_DescentTrail", root =>
            {
                AddLoopingStreakLayer(root, "SpeedLines", mats.speedStreakMat, new Color(1.0f, 0.92f, 0.55f), 26f, 0.35f, 0.75f);
                AddLoopingConfettiLayer(root, "SlamRibbon", mats.paperMeshMat, lib.paperStripMesh, new[] { cCoral, cGold, cTeal }, 22f, 0.26f);
            });

            RegisterPrefab(lib, VFXId.SlamImpact, "VFX_Slam_Impact", root =>
            {
                AddRingLayer(root, "PrimaryShockRing", mats.shockRingMat, new Color(1f, 0.65f, 0.22f), 0.7f, 4.4f, 0.38f);
                AddRingLayer(root, "InnerShockRing", mats.shockRingMat, cGold, 0.45f, 3.0f, 0.28f);
                AddMeshCrownLayer(root, "SpikeCrown", mats.paperMeshMat, slamCrownMesh, new Color(1f, 0.58f, 0.2f), 0.75f, 1.45f, 0.28f);
                AddBurstPuffLayer(root, "ImpactDust", mats.paperMeshMat, puffMesh, cCream, 12, 0.34f, 0.56f, 0.48f, 4.8f, 0.25f);
                AddConfettiLayer(root, "ImpactOrigami", mats.paperMeshMat, lib.crumpledPaperMesh, new[] { cKraft, cCoral, cGold }, 16, 0.24f, 0.40f, 0.75f, 6.2f);
                AddSparkleBurstLayer(root, "ImpactStars", mats.sparkleStarMat, cGold, 10, 0.32f, 0.56f, 0.42f, 5.4f);
            });

            // 4. Poly Size Shift
            RegisterPrefab(lib, VFXId.SizeGrow, "VFX_Poly_SizeGrow", root =>
            {
                AddRingLayer(root, "GrowSonicRing", mats.shockRingMat, cTeal, 0.4f, 3.2f, 0.40f);
                AddConfettiLayer(root, "GrowOrigami", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cTeal, Color.cyan, cCream }, 16, 0.26f, 0.44f, 0.65f, 4.8f);
                AddSparkleBurstLayer(root, "GrowStars", mats.sparkleStarMat, cTeal, 8, 0.35f, 0.65f, 0.45f, 3.8f);
            });

            RegisterPrefab(lib, VFXId.SizeShrink, "VFX_Poly_SizeShrink", root =>
            {
                AddRingLayer(root, "ShrinkRing", mats.shockRingMat, cCoral, 2.2f, 0.35f, 0.32f);
                AddConfettiLayer(root, "ShrinkOrigami", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cCoral, cGold, cCream }, 12, 0.16f, 0.28f, 0.50f, 3.4f);
            });

            // 5. Olly Telekinesis
            RegisterPrefab(lib, VFXId.TkGrab, "VFX_Olly_TkGrab", root =>
            {
                AddRingLayer(root, "GrabRing", mats.shockRingMat, cTeal, 0.35f, 1.9f, 0.30f);
                AddSparkleBurstLayer(root, "GrabStars", mats.sparkleStarMat, cTeal, 8, 0.24f, 0.45f, 0.38f, 3.0f);
            });

            RegisterPrefab(lib, VFXId.TkRelease, "VFX_Olly_TkRelease", root =>
            {
                AddRingLayer(root, "ReleaseRing", mats.shockRingMat, cGold, 1.3f, 0.4f, 0.24f);
                AddSparkleBurstLayer(root, "ReleaseStars", mats.sparkleStarMat, cCream, 5, 0.18f, 0.30f, 0.30f, 2.0f);
            });

            RegisterPrefab(lib, VFXId.TkHoldOrbit, "VFX_Olly_TkHoldOrbit", root =>
            {
                AddLoopingOrbitLayer(root, "OrbitRunes", mats.sparkleStarMat, cTeal, 9f, 0.22f, 0.85f);
            });

            RegisterPrefab(lib, VFXId.TkTargetRing, "VFX_Olly_TkTargetRing", root =>
            {
                AddLoopingOrbitLayer(root, "TargetHalo", mats.sparkleStarMat, cGold, 5f, 0.20f, 0.72f);
            });

            // 6. World, Collectibles, Breakables, Sockets, Checkpoints, Water, Boss & Victory
            RegisterPrefab(lib, VFXId.CoinCollect, "VFX_World_CoinCollect", root =>
            {
                AddSparkleBurstLayer(root, "CoinStars", mats.sparkleStarMat, cGold, 8, 0.26f, 0.48f, 0.42f, 3.4f);
                AddConfettiLayer(root, "CoinConfetti", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cGold, cCream, cCoral }, 7, 0.14f, 0.24f, 0.50f, 3.6f);
                AddRingLayer(root, "CoinRing", mats.shockRingMat, cGold, 0.35f, 1.45f, 0.26f);
            });

            RegisterPrefab(lib, VFXId.OrigamiShatter, "VFX_World_OrigamiShatter", root =>
            {
                AddRingLayer(root, "ShatterRing", mats.shockRingMat, cCream, 0.5f, 3.2f, 0.34f);
                AddConfettiLayer(root, "OrigamiShards", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cCoral, cGold, cTeal, cKraft }, 18, 0.34f, 0.56f, 0.95f, 6.4f);
                AddConfettiLayer(root, "CrumpledChunks", mats.paperMeshMat, lib.crumpledPaperMesh, new[] { cKraft, cCoral, cCream }, 8, 0.28f, 0.45f, 0.90f, 5.5f);
            });

            RegisterPrefab(lib, VFXId.BouncyLaunch, "VFX_World_BouncyLaunch", root =>
            {
                AddRingLayer(root, "BounceRing", mats.shockRingMat, cTeal, 0.6f, 2.8f, 0.36f);
                AddSparkleBurstLayer(root, "BounceStars", mats.sparkleStarMat, cTeal, 8, 0.26f, 0.46f, 0.45f, 4.2f);
            });

            RegisterPrefab(lib, VFXId.BouncySuperLaunch, "VFX_World_BouncySuperLaunch", root =>
            {
                AddRingLayer(root, "SuperBounceRing", mats.shockRingMat, cGold, 0.7f, 4.2f, 0.42f);
                AddMeshCrownLayer(root, "SuperCrown", mats.paperMeshMat, slamCrownMesh, cGold, 1.1f, 2.2f, 0.32f);
                AddConfettiLayer(root, "SuperConfetti", mats.paperMeshMat, lib.paperStripMesh, new[] { cGold, cCoral, cTeal }, 14, 0.28f, 0.45f, 0.75f, 5.6f);
            });

            RegisterPrefab(lib, VFXId.ButtonPressWave, "VFX_World_ButtonPressWave", root =>
            {
                AddRingLayer(root, "ButtonWave", mats.shockRingMat, cTeal, 0.5f, 2.2f, 0.32f);
                AddSparkleBurstLayer(root, "ButtonSparks", mats.sparkleStarMat, cCream, 6, 0.20f, 0.34f, 0.35f, 2.8f);
            });

            RegisterPrefab(lib, VFXId.SocketSnap, "VFX_World_SocketSnap", root =>
            {
                AddRingLayer(root, "SnapRing", mats.shockRingMat, cTeal, 0.45f, 2.6f, 0.36f);
                AddMeshSpinLayer(root, "SnapStars", mats.paperMeshMat, lib.sparkleStar4Mesh, cGold, 10, 0.22f, 0.38f, 0.55f, 3.8f, 0.3f);
                AddConfettiLayer(root, "SnapConfetti", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cTeal, cGold, cCream }, 10, 0.18f, 0.30f, 0.60f, 4.0f);
            });

            RegisterPrefab(lib, VFXId.CheckpointConfetti, "VFX_World_CheckpointConfetti", root =>
            {
                AddRingLayer(root, "CheckpointRing", mats.shockRingMat, cGold, 0.6f, 3.2f, 0.45f);
                AddConfettiLayer(root, "FountainTriangles", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cCoral, cTeal, cGold, cCream }, 22, 0.24f, 0.42f, 1.35f, 6.2f);
                AddConfettiLayer(root, "FountainRibbons", mats.paperMeshMat, lib.paperStripMesh, new[] { cCoral, cTeal, cGold }, 14, 0.26f, 0.42f, 1.45f, 5.4f);
            });

            RegisterPrefab(lib, VFXId.WaterSplash, "VFX_World_WaterSplash", root =>
            {
                AddRingLayer(root, "SplashRipple", mats.waterRippleMat, cWater, 0.6f, 3.4f, 0.55f);
                AddMeshCrownLayer(root, "SplashCrown", mats.paperMeshMat, waterCrownMesh, cWater, 0.9f, 2.1f, 0.36f);
                AddConfettiLayer(root, "SplashDrops", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cWater, cCream }, 12, 0.18f, 0.32f, 0.65f, 5.2f);
            });

            RegisterPrefab(lib, VFXId.GlassShatter, "VFX_World_GlassShatter", root =>
            {
                AddRingLayer(root, "GlassRing", mats.shockRingMat, new Color(0.72f, 0.95f, 1f), 0.5f, 2.8f, 0.32f);
                AddConfettiLayer(root, "GlassShards", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { new Color(0.75f, 0.96f, 1f), cCream, cTeal }, 18, 0.24f, 0.44f, 0.95f, 5.8f);
            });

            RegisterPrefab(lib, VFXId.BossExplosion, "VFX_Boss_Explosion", root =>
            {
                AddRingLayer(root, "BossBlastRing", mats.shockRingMat, new Color(1f, 0.52f, 0.18f), 0.9f, 6.5f, 0.48f);
                AddMeshCrownLayer(root, "BossCrown", mats.paperMeshMat, slamCrownMesh, cCoral, 1.8f, 4.2f, 0.38f);
                AddBurstPuffLayer(root, "BossSmoke", mats.paperMeshMat, puffMesh, cCream, 16, 0.6f, 1.1f, 0.75f, 6.8f, 0.15f);
                AddConfettiLayer(root, "BossDebris", mats.paperMeshMat, lib.crumpledPaperMesh, new[] { cCoral, cGold, cKraft }, 24, 0.35f, 0.65f, 1.15f, 8.2f);
                AddSparkleBurstLayer(root, "BossStars", mats.sparkleStarMat, cGold, 16, 0.45f, 0.85f, 0.60f, 7.2f);
            });

            RegisterPrefab(lib, VFXId.VictoryFireworks, "VFX_World_VictoryFireworks", root =>
            {
                AddRingLayer(root, "FireworkRing", mats.shockRingMat, cGold, 0.6f, 4.8f, 0.55f);
                AddConfettiLayer(root, "VictoryTriangles", mats.paperMeshMat, lib.origamiTriangleMesh, new[] { cCoral, cTeal, cGold, cCream }, 34, 0.28f, 0.52f, 1.85f, 7.6f);
                AddConfettiLayer(root, "VictoryRibbons", mats.paperMeshMat, lib.paperStripMesh, new[] { cCoral, cTeal, cGold }, 22, 0.30f, 0.52f, 1.95f, 6.8f);
                AddSparkleBurstLayer(root, "VictoryStars", mats.sparkleStarMat, cGold, 18, 0.35f, 0.65f, 0.85f, 6.2f);
            });

            EditorUtility.SetDirty(lib);
            return lib;
        }

        private static void RegisterPrefab(VFXLibrarySO lib, VFXId id, string prefabName, Action<GameObject> buildLayers)
        {
            string path = $"{PrefabsDir}/{prefabName}.prefab";
            var root = new GameObject(prefabName);
            buildLayers?.Invoke(root);
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            lib.SetEntry(id, savedPrefab);
        }

        private static ParticleSystem CreateChildPS(GameObject parent, string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            return ps;
        }

        private static void AddBurstPuffLayer(GameObject parent, string name, Material mat, Mesh mesh, Color col, int count, float minSize, float maxSize, float life, float speed, float grav)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = col;
            main.gravityModifier = grav;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.16f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.18f, 1.0f),
                new Keyframe(1f, 0.0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mesh != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = mesh;
            }
            r.sharedMaterial = mat;
        }

        private static void AddRingLayer(GameObject parent, string name, Material mat, Color col, float startSize, float endSize, float life)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.duration = life;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = col;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var shape = ps.shape;
            shape.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, startSize),
                new Keyframe(0.35f, Mathf.Lerp(startSize, endSize, 0.72f)),
                new Keyframe(1f, endSize)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colLife.color = grad;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.sharedMaterial = mat;
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void AddMeshCrownLayer(GameObject parent, string name, Material mat, Mesh mesh, Color col, float startSize, float endSize, float life)
        {
            if (mesh == null) return;
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.duration = life;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = col;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = ps.shape;
            shape.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, startSize * 0.4f),
                new Keyframe(0.22f, endSize),
                new Keyframe(1f, endSize * 0.05f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.alignment = ParticleSystemRenderSpace.Local;
            r.sharedMaterial = mat;
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        private static void AddConfettiLayer(GameObject parent, string name, Material mat, Mesh mesh, Color[] palette, int count, float minSize, float maxSize, float life, float speed)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.gravityModifier = 1.15f;

            var grad = new Gradient();
            var colorKeys = new GradientColorKey[Mathf.Min(8, palette.Length)];
            for (int i = 0; i < colorKeys.Length; i++)
            {
                float t = colorKeys.Length == 1 ? 0f : i / (float)(colorKeys.Length - 1);
                colorKeys[i] = new GradientColorKey(palette[i], t);
            }
            grad.SetKeys(colorKeys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            var sc = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
            main.startColor = sc;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 52f;
            shape.radius = 0.22f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
            rot.y = new ParticleSystem.MinMaxCurve(-8f, 8f);
            rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.12f, 1f),
                new Keyframe(0.8f, 0.9f),
                new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mesh != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = mesh;
            }
            r.sharedMaterial = mat;
        }

        private static void AddSparkleBurstLayer(GameObject parent, string name, Material mat, Color col, int count, float minSize, float maxSize, float life, float speed)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            main.startColor = col;

            var em = ps.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.24f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.1f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = mat;
        }

        private static void AddMeshSpinLayer(GameObject parent, string name, Material mat, Mesh mesh, Color col, int count, float minSize, float maxSize, float life, float speed, float grav)
        {
            AddConfettiLayer(parent, name, mat, mesh, new[] { col }, count, minSize, maxSize, life, speed);
            var ps = parent.transform.Find(name).GetComponent<ParticleSystem>();
            var main = ps.main;
            main.gravityModifier = grav;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(90f, 0f, 0f);
        }

        private static void AddLoopingStreakLayer(GameObject parent, string name, Material mat, Color col, float rate, float size, float life)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.loop = true;
            main.duration = 1.0f;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = size;
            main.startColor = col;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 3.2f;
            r.sharedMaterial = mat;
        }

        private static void AddLoopingConfettiLayer(GameObject parent, string name, Material mat, Mesh mesh, Color[] palette, float rate, float size)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.loop = true;
            main.duration = 1.0f;
            main.startLifetime = 0.35f;
            main.startSpeed = 2.5f;
            main.startSize = size;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = palette[0];

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mesh != null)
            {
                r.renderMode = ParticleSystemRenderMode.Mesh;
                r.mesh = mesh;
            }
            r.sharedMaterial = mat;
        }

        private static void AddLoopingOrbitLayer(GameObject parent, string name, Material mat, Color col, float rate, float size, float radius)
        {
            var ps = CreateChildPS(parent, name);
            var main = ps.main;
            main.loop = true;
            main.duration = 1.0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = 0.75f;
            main.startSpeed = 0.1f;
            main.startSize = size;
            main.startColor = col;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = radius;
            shape.donutRadius = 0.08f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = 3.6f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.3f, 1f),
                new Keyframe(1f, 0f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = mat;
        }

        // -------------------------------------------------------------------
        // Audio Juice Wiring (6 new SoundEventSO assets -> AudioLibrary.asset)
        // -------------------------------------------------------------------

        private static void WireNewVfxAudioEvents()
        {
            const string audioLibPath = "Assets/Resources/Audio/AudioLibrary.asset";
            const string sfxDir = "Assets/Audio/SFX/VFX";
            const string eventsDir = "Assets/Audio/Events/VFX";

            if (Directory.Exists(sfxDir))
            {
                foreach (string wav in Directory.GetFiles(sfxDir, "*.wav"))
                {
                    string p = wav.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(p) as AudioImporter;
                    if (imp == null) continue;
                    var s = imp.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.PCM;
                    imp.defaultSampleSettings = s;
                    imp.forceToMono = false;
                    imp.loadInBackground = false;
                    imp.SaveAndReimport();
                }
            }

            AudioLibrarySO audioLib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(audioLibPath);
            if (audioLib == null)
            {
                Debug.LogWarning("[VFXAssetGeneratorTool] AudioLibrary.asset not found at " + audioLibPath);
                return;
            }

            SoundEventSO CreateOrUpdateEvent(string fileName, string prefix, AudioMixerGroup grp, float vol, float spatial, float cooldown)
            {
                string assetPath = $"{eventsDir}/{fileName}.asset";
                var evt = AssetDatabase.LoadAssetAtPath<SoundEventSO>(assetPath);
                if (evt == null)
                {
                    evt = ScriptableObject.CreateInstance<SoundEventSO>();
                    AssetDatabase.CreateAsset(evt, assetPath);
                }

                var clips = new List<AudioClip>();
                if (Directory.Exists(sfxDir))
                {
                    var files = Directory.GetFiles(sfxDir, $"{prefix}*.wav");
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    foreach (var f in files)
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'));
                        if (clip != null) clips.Add(clip);
                    }
                }
                evt.Configure(clips.ToArray(), grp, vol, 0.96f, 1.04f, spatial, cooldown, false, 3f, 28f);
                EditorUtility.SetDirty(evt);
                return evt;
            }

            audioLib.playerSkidPaper = CreateOrUpdateEvent("SE_Player_SkidPaper", "SFX_Player_Skid_Paper_", audioLib.sfxPlayerGroup, 0.78f, 0.75f, 0.15f);
            audioLib.playerAirWhooshBounce = CreateOrUpdateEvent("SE_Player_AirWhooshBounce", "SFX_Player_AirWhoosh_Bounce_", audioLib.sfxPlayerGroup, 0.85f, 0.70f, 0.12f);
            audioLib.vfxConfettiPopper = CreateOrUpdateEvent("SE_VFX_ConfettiPopper", "SFX_VFX_Confetti_Popper_", audioLib.sfxWorldGroup, 0.90f, 0.45f, 0.12f);
            audioLib.vfxSlamSubImpact = CreateOrUpdateEvent("SE_VFX_SlamSubImpact", "SFX_VFX_Slam_SubImpact_", audioLib.sfxPlayerGroup, 0.95f, 0.55f, 0.08f);
            audioLib.vfxTkTargetLock = CreateOrUpdateEvent("SE_VFX_TkTargetLock", "SFX_VFX_Tk_TargetLock_", audioLib.sfxPlayerGroup, 0.62f, 0.45f, 0.12f);
            audioLib.vfxComboChime = CreateOrUpdateEvent("SE_VFX_ComboChime", "SFX_VFX_Combo_Chime_", audioLib.sfxWorldGroup, 0.88f, 0.35f, 0.04f);

            EditorUtility.SetDirty(audioLib);
        }

        [MenuItem("Tools/Poly & Olly/VFX/Fix Default Square Particles")]
        public static string FixAllDefaultSquareParticlesInProject()
        {
            AssetDatabase.Refresh();
            EnsureFolders();
            ConfigureTextures();
            var meshes = LoadBlenderMeshes();
            var mats = BuildMaterials();

            VFXLibrarySO lib = AssetDatabase.LoadAssetAtPath<VFXLibrarySO>(LibraryPath);
            if (lib != null)
            {
                lib.paperDebrisMaterial = mats.paperMeshMat;
                lib.windRibbonMaterial = mats.windRibbonMat;
                lib.sparkleStarMaterial = mats.sparkleStarMat;
                if (meshes.TryGetValue("VFX_Mesh_OrigamiTriangle", out Mesh triMesh)) lib.origamiTriangleMesh = triMesh;
                if (meshes.TryGetValue("VFX_Mesh_PaperStrip", out Mesh stripMesh)) lib.paperStripMesh = stripMesh;
                EditorUtility.SetDirty(lib);
            }

            meshes.TryGetValue("VFX_Mesh_OrigamiTriangle", out Mesh leafMesh);
            meshes.TryGetValue("VFX_Mesh_PaperStrip", out Mesh swirlStripMesh);

            Shader ringShader = Shader.Find("PolyAndOlly/VFX/StylizedShockRing") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Texture2D texStar = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_SparkleStar4.png");
            Texture2D texPuff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_CartoonPuff.png");
            Texture2D texNoise = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/Tex_VFX_TileableNoise.png");

            int patchedMaterials = 0;
            if (ringShader != null)
            {
                if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets/Materials/Chapter5Revisi/Mat_Ch5_SparkleParticle.mat") != null)
                {
                    CreateOrUpdateMat("Assets/Assets/Materials/Chapter5Revisi/Mat_Ch5_SparkleParticle.mat", ringShader, m =>
                    {
                        m.SetTexture("_BaseMap", texStar);
                        m.SetTexture("_NoiseMap", texNoise);
                        m.SetColor("_BaseColor", new Color(1.0f, 0.90f, 0.42f, 1.0f));
                        m.SetColor("_EmissionColor", new Color(1.45f, 1.32f, 0.72f, 1.0f));
                        m.SetFloat("_WobbleAmp", 0.0f);
                        m.SetFloat("_AdditiveBoost", 0.45f);
                    });
                    patchedMaterials++;
                }

                if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter4/Mat_CH4_Particle_White.mat") != null)
                {
                    CreateOrUpdateMat("Assets/Materials/Chapter4/Mat_CH4_Particle_White.mat", ringShader, m =>
                    {
                        m.SetTexture("_BaseMap", texPuff);
                        m.SetTexture("_NoiseMap", texNoise);
                        m.SetColor("_BaseColor", Color.white);
                        m.SetColor("_EmissionColor", new Color(1.1f, 1.1f, 1.1f, 1.0f));
                        m.SetFloat("_WobbleAmp", 0.0f);
                        m.SetFloat("_AdditiveBoost", 0.15f);
                    });
                    patchedMaterials++;
                }
            }

            int patchedPrefabs = 0;
            const string windPrefabPath = "Assets/Assets/Prefabs/Obstacles/Obstacle_WindZone.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(windPrefabPath) != null)
            {
                GameObject windRoot = PrefabUtility.LoadPrefabContents(windPrefabPath);
                foreach (var wz in windRoot.GetComponentsInChildren<PeriodicWindZoneObstacle>(true))
                {
                    wz.RefreshStylizedWindVisuals(mats.windRibbonMat, mats.paperMeshMat, leafMesh);
                    patchedPrefabs++;
                }
                PrefabUtility.SaveAsPrefabAsset(windRoot, windPrefabPath);
                PrefabUtility.UnloadPrefabContents(windRoot);
            }

            const string capsulePrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(capsulePrefabPath) != null)
            {
                GameObject capsuleRoot = PrefabUtility.LoadPrefabContents(capsulePrefabPath);
                foreach (var r in capsuleRoot.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (StylizedWindVfxHelper.IsMissingOrDefaultParticleMaterial(r))
                    {
                        StylizedWindVfxHelper.ConfigureSparkleParticles(r.GetComponent<ParticleSystem>(), mats.sparkleStarMat);
                        patchedPrefabs++;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(capsuleRoot, capsulePrefabPath);
                PrefabUtility.UnloadPrefabContents(capsuleRoot);
            }

            AssetDatabase.SaveAssets();

            string previousScenePath = SceneManager.GetActiveScene().path;
            int patchedSceneSystems = 0;
            string[] targetScenes =
            {
                "Assets/Scenes/SC_Chapter1-Revisi.unity",
                "Assets/Scenes/SC_Chapter5-Revisi.unity"
            };

            foreach (string scenePath in targetScenes)
            {
                if (!File.Exists(scenePath)) continue;
                Scene scene = SceneManager.GetActiveScene().path == scenePath
                    ? SceneManager.GetActiveScene()
                    : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool dirty = false;

                foreach (var wz in UnityEngine.Object.FindObjectsByType<PeriodicWindZoneObstacle>(FindObjectsInactive.Include))
                {
                    wz.RefreshStylizedWindVisuals(mats.windRibbonMat, mats.paperMeshMat, leafMesh);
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
                    patchedSceneSystems++;
                    dirty = true;
                }

                foreach (var gen in UnityEngine.Object.FindObjectsByType<DualSlamWindGenerator>(FindObjectsInactive.Include))
                {
                    gen.RefreshStylizedUpdraftVisuals(mats.windRibbonMat, mats.paperMeshMat, swirlStripMesh != null ? swirlStripMesh : leafMesh);
                    EditorUtility.SetDirty(gen);
                    patchedSceneSystems++;
                    dirty = true;
                }

                foreach (var psr in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
                {
                    if (StylizedWindVfxHelper.IsMissingOrDefaultParticleMaterial(psr))
                    {
                        StylizedWindVfxHelper.ConfigureSparkleParticles(psr.GetComponent<ParticleSystem>(), mats.sparkleStarMat);
                        EditorUtility.SetDirty(psr);
                        patchedSceneSystems++;
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }

            if (!string.IsNullOrEmpty(previousScenePath) && SceneManager.GetActiveScene().path != previousScenePath && File.Exists(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            string summary = $"[VFXAssetGeneratorTool] Square particle fix complete: materials={patchedMaterials}, prefabs={patchedPrefabs}, sceneSystems={patchedSceneSystems}";
            Debug.Log(summary);
            return summary;
        }
    }
}
