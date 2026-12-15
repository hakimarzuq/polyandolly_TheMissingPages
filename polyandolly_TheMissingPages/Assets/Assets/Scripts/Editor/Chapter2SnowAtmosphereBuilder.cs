#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengaplikasikan palet material Tearaway Unfolded Salju (PolyAndOlly/Tearaway_JunglePaper +
    /// T_Cardboard_Albedo & T_Cardboard_Normal), air sungai es (Chapter4/StylizedLiquidWater),
    /// Skybox DreamyIslandSkybox Twilight Periwinkle Mist, URP Global Volume (ACES + Bloom + SplitToning),
    /// SSAO, serta efek partikel hujan salju & kelopak kertas ungu (URP_VFX_PaperConfetti).
    /// </summary>
    public static class Chapter2SnowAtmosphereBuilder
    {
        public const string MatDir = "Assets/Materials/Chapter2/SnowValley";
        private const string CardboardAlbedoPath = "Assets/Textures/Cardboard/T_Cardboard_Albedo.png";
        private const string CardboardNormalPath = "Assets/Textures/Cardboard/T_Cardboard_Normal.png";
        private const string TearawayShaderName = "PolyAndOlly/Tearaway_JunglePaper";
        private const string FrostIceShaderName = "PolyAndOlly/Tearaway_FrostIce";
        private const string WaterShaderName = "Chapter4/StylizedLiquidWater";
        private const string SkyboxShaderName = "PolyAndOlly/DreamyIslandSkybox";
        private const string PaperConfettiShaderName = "PolyAndOlly/VFX/PaperConfetti";

        public static Dictionary<string, Material> BuildSnowMaterialPalette()
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

            Shader paperShader = Shader.Find(TearawayShaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader frostIceShader = Shader.Find(FrostIceShaderName) ?? Shader.Find(WaterShaderName) ?? litShader;

            Texture2D albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CardboardAlbedoPath);
            Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CardboardNormalPath);

            Color indigoShadow = new Color(0.27f, 0.23f, 0.41f, 1f);
            Color frostRim = new Color(0.86f, 0.90f, 1.0f, 1f);
            Color warmRim = new Color(1.0f, 0.80f, 0.56f, 1f);

            Material MakePaperMat(string name, Color col, float smoothness = 0.16f, float translucency = 0.36f, float edgeStrength = 0.40f, Color? edgeCol = null, float tiling = 0.60f)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = (m == null);
                if (isNew) m = new Material(paperShader) { name = name };
                else if (m.shader != paperShader) m.shader = paperShader;

                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_BaseMap") && albedoTex != null) m.SetTexture("_BaseMap", albedoTex);
                if (m.HasProperty("_BumpMap") && normalTex != null)
                {
                    m.SetTexture("_BumpMap", normalTex);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (m.HasProperty("_EnableNormalMap")) m.SetFloat("_EnableNormalMap", normalTex != null ? 1f : 0f);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 1.15f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                if (m.HasProperty("_Tiling")) m.SetFloat("_Tiling", tiling);
                if (m.HasProperty("_BlendSharpness")) m.SetFloat("_BlendSharpness", 4.0f);
                if (m.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", indigoShadow);
                if (m.HasProperty("_ShadowTintStrength")) m.SetFloat("_ShadowTintStrength", 0.44f);
                if (m.HasProperty("_Translucency")) m.SetFloat("_Translucency", translucency);
                if (m.HasProperty("_EdgeColor")) m.SetColor("_EdgeColor", edgeCol ?? frostRim);
                if (m.HasProperty("_EdgeStrength")) m.SetFloat("_EdgeStrength", edgeStrength);

                if (isNew) AssetDatabase.CreateAsset(m, path);
                else EditorUtility.SetDirty(m);
                return m;
            }

            Material MakeLitMat(string name, Color col, float smoothness = 0.28f, Color? emission = null, float alpha = 1.0f)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = (m == null);
                if (isNew) m = new Material(litShader) { name = name };
                else if (m.shader != litShader) m.shader = litShader;

                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);

                if (alpha < 0.99f)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else
                {
                    m.SetFloat("_Surface", 0f);
                    m.SetInt("_ZWrite", 1);
                    m.renderQueue = -1;
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }

                if (emission.HasValue && m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                }

                if (isNew) AssetDatabase.CreateAsset(m, path);
                else EditorUtility.SetDirty(m);
                return m;
            }

            Material MakeWaterMat(string name)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = (m == null);
                if (isNew) m = new Material(frostIceShader) { name = name };
                else if (m.shader != frostIceShader) m.shader = frostIceShader;

                if (m.HasProperty("_IceLightColor")) m.SetColor("_IceLightColor", new Color(0.76f, 0.94f, 0.99f, 1f));
                if (m.HasProperty("_IceMidColor")) m.SetColor("_IceMidColor", new Color(0.44f, 0.82f, 0.94f, 1f));
                if (m.HasProperty("_IceDeepColor")) m.SetColor("_IceDeepColor", new Color(0.22f, 0.62f, 0.82f, 1f));
                if (m.HasProperty("_ShoreFrostColor")) m.SetColor("_ShoreFrostColor", new Color(0.93f, 0.96f, 1.00f, 1f));
                if (m.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", indigoShadow);
                if (m.HasProperty("_ShadowTintStrength")) m.SetFloat("_ShadowTintStrength", 0.34f);
                if (m.HasProperty("_CrystalScale")) m.SetFloat("_CrystalScale", 0.24f);
                if (m.HasProperty("_CrackStrength")) m.SetFloat("_CrackStrength", 0.26f);
                if (m.HasProperty("_ShoreNoiseScale")) m.SetFloat("_ShoreNoiseScale", 0.18f);
                if (m.HasProperty("_FacetContrast")) m.SetFloat("_FacetContrast", 0.85f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.82f);
                if (m.HasProperty("_SpecularPower")) m.SetFloat("_SpecularPower", 64f);
                if (m.HasProperty("_SpecularStrength")) m.SetFloat("_SpecularStrength", 0.72f);
                if (m.HasProperty("_FresnelColor")) m.SetColor("_FresnelColor", new Color(0.88f, 0.97f, 1.0f, 1f));
                if (m.HasProperty("_FresnelPower")) m.SetFloat("_FresnelPower", 3.2f);

                if (isNew) AssetDatabase.CreateAsset(m, path);
                else EditorUtility.SetDirty(m);
                return m;
            }

            return new Dictionary<string, Material>
            {
                // Tearaway Cardboard & Paper Surfaces (muted plum-slate & soft winter snow matching reference)
                ["Mat_Ch2_SnowWhite"] = MakePaperMat("Mat_Ch2_SnowWhite", new Color(0.90f, 0.91f, 0.96f), 0.14f, 0.44f, 0.36f, frostRim, 0.55f),
                ["Mat_Ch2_SnowSoft"] = MakePaperMat("Mat_Ch2_SnowSoft", new Color(0.81f, 0.84f, 0.93f), 0.16f, 0.36f, 0.32f, frostRim, 0.60f),
                ["Mat_Ch2_IceCyan"] = MakePaperMat("Mat_Ch2_IceCyan", new Color(0.56f, 0.86f, 0.94f), 0.58f, 0.46f, 0.44f, frostRim, 0.70f),

                ["Mat_Ch2_OliveMoss"] = MakePaperMat("Mat_Ch2_OliveMoss", new Color(0.45f, 0.46f, 0.27f), 0.14f, 0.34f, 0.38f, warmRim, 0.85f),
                ["Mat_Ch2_ReedTan"] = MakePaperMat("Mat_Ch2_ReedTan", new Color(0.66f, 0.63f, 0.48f), 0.12f, 0.40f, 0.44f, warmRim, 0.90f),

                ["Mat_Ch2_LavenderMist"] = MakePaperMat("Mat_Ch2_LavenderMist", new Color(0.50f, 0.47f, 0.66f), 0.14f, 0.22f, 0.30f, frostRim, 0.60f),
                ["Mat_Ch2_IndigoCliff"] = MakePaperMat("Mat_Ch2_IndigoCliff", new Color(0.35f, 0.30f, 0.48f), 0.15f, 0.16f, 0.30f, frostRim, 0.58f),
                ["Mat_Ch2_DeepIndigo"] = MakePaperMat("Mat_Ch2_DeepIndigo", new Color(0.24f, 0.20f, 0.36f), 0.14f, 0.12f, 0.25f, frostRim, 0.52f),
                ["Mat_Ch2_SilhouetteBark"] = MakePaperMat("Mat_Ch2_SilhouetteBark", new Color(0.16f, 0.12f, 0.24f), 0.10f, 0.08f, 0.22f, frostRim, 0.80f),
                ["Mat_Ch2_BirchBark"] = MakePaperMat("Mat_Ch2_BirchBark", new Color(0.84f, 0.85f, 0.92f), 0.15f, 0.30f, 0.34f, frostRim, 0.75f),

                ["Mat_Ch2_PineNeedle"] = MakePaperMat("Mat_Ch2_PineNeedle", new Color(0.31f, 0.26f, 0.44f), 0.14f, 0.24f, 0.32f, frostRim, 0.75f),
                ["Mat_Ch2_WinterWood"] = MakePaperMat("Mat_Ch2_WinterWood", new Color(0.38f, 0.21f, 0.15f), 0.16f, 0.18f, 0.34f, warmRim, 0.80f),
                ["Mat_Ch2_DarkBranch"] = MakePaperMat("Mat_Ch2_DarkBranch", new Color(0.22f, 0.13f, 0.12f), 0.14f, 0.12f, 0.28f, warmRim, 0.85f),
                ["Mat_Ch2_Rope"] = MakePaperMat("Mat_Ch2_Rope", new Color(0.82f, 0.70f, 0.50f), 0.12f, 0.28f, 0.34f, warmRim, 1.00f),
                ["Mat_Ch2_CrimsonCloth"] = MakePaperMat("Mat_Ch2_CrimsonCloth", new Color(0.76f, 0.20f, 0.24f), 0.20f, 0.36f, 0.40f, warmRim, 0.75f),
                ["Mat_Ch2_ChevronGold"] = MakePaperMat("Mat_Ch2_ChevronGold", new Color(0.95f, 0.75f, 0.22f), 0.28f, 0.40f, 0.46f, warmRim, 0.80f),
                ["Mat_Ch2_PlumBanner"] = MakePaperMat("Mat_Ch2_PlumBanner", new Color(0.45f, 0.25f, 0.54f), 0.18f, 0.30f, 0.36f, frostRim, 0.75f),

                ["Mat_Ch2_FrostSand"] = MakePaperMat("Mat_Ch2_FrostSand", new Color(0.66f, 0.68f, 0.80f), 0.15f, 0.22f, 0.32f, frostRim, 1.25f),
                ["Mat_Ch2_DryRock"] = MakePaperMat("Mat_Ch2_DryRock", new Color(0.68f, 0.43f, 0.26f), 0.15f, 0.18f, 0.36f, warmRim, 1.25f),
                ["Mat_Ch2_CanyonRock"] = MakePaperMat("Mat_Ch2_CanyonRock", new Color(0.55f, 0.27f, 0.18f), 0.16f, 0.16f, 0.34f, warmRim, 1.25f),

                ["Mat_Ch2_ScrollCloud"] = MakePaperMat("Mat_Ch2_ScrollCloud", new Color(0.97f, 0.98f, 1.00f), 0.14f, 0.62f, 0.45f, frostRim, 0.85f),
                ["Mat_Ch2_CloudCore"] = MakePaperMat("Mat_Ch2_CloudCore", new Color(0.48f, 0.46f, 0.68f), 0.14f, 0.28f, 0.32f, frostRim, 1.10f),

                // Stylized Water & Emissive Beacons
                ["Mat_Ch2_FrostWater"] = MakeWaterMat("Mat_Ch2_FrostWater"),
                ["Mat_Ch2_WaterFoam"] = MakePaperMat("Mat_Ch2_WaterFoam", new Color(0.95f, 0.99f, 1.00f), 0.30f, 0.65f, 0.40f, frostRim, 1.50f),
                ["Mat_Ch2_LanternAmber"] = MakeLitMat("Mat_Ch2_LanternAmber", new Color(1.0f, 0.72f, 0.20f), 0.45f, new Color(1.0f, 0.62f, 0.14f) * 2.4f),
                ["Mat_Ch2_CoralCyan"] = MakeLitMat("Mat_Ch2_CoralCyan", new Color(0.16f, 0.90f, 0.98f), 0.55f, new Color(0.14f, 0.88f, 0.98f) * 1.45f),
                ["Mat_Ch2_VioletGlow"] = MakeLitMat("Mat_Ch2_VioletGlow", new Color(0.78f, 0.44f, 1.0f), 0.50f, new Color(0.74f, 0.38f, 1.0f) * 1.65f),
                ["Mat_Ch2_VioletWind"] = MakeLitMat("Mat_Ch2_VioletWind", new Color(0.74f, 0.48f, 0.98f, 0.64f), 0.35f, new Color(0.68f, 0.42f, 0.96f) * 0.95f, 0.64f),
                ["Mat_Ch2_TrackRef"] = MakeLitMat("Mat_Ch2_TrackRef", new Color(0.22f, 0.82f, 0.98f, 0.56f), 0.48f, new Color(0.14f, 0.70f, 0.95f) * 0.55f, 0.56f),

                // Solid-Color URP/Lit Materials for Blender-Redesigned Props (Kit_SnowPine_Tree & Kit_WovenLantern)
                ["Mat_Ch2_Solid_PineTrunk"] = MakeLitMat("Mat_Ch2_Solid_PineTrunk", new Color(0.56f, 0.41f, 0.30f), 0.16f),
                ["Mat_Ch2_Solid_PineTeal"] = MakeLitMat("Mat_Ch2_Solid_PineTeal", new Color(0.41f, 0.63f, 0.61f), 0.22f),
                ["Mat_Ch2_Solid_SnowWhite"] = MakeLitMat("Mat_Ch2_Solid_SnowWhite", new Color(0.93f, 0.95f, 0.97f), 0.26f),
                ["Mat_Ch2_Solid_StoneGrey"] = MakeLitMat("Mat_Ch2_Solid_StoneGrey", new Color(0.62f, 0.58f, 0.61f), 0.14f),
                ["Mat_Ch2_Solid_OliveGrass"] = MakeLitMat("Mat_Ch2_Solid_OliveGrass", new Color(0.69f, 0.71f, 0.54f), 0.18f),
                ["Mat_Ch2_Solid_LanternWood"] = MakeLitMat("Mat_Ch2_Solid_LanternWood", new Color(0.62f, 0.45f, 0.33f), 0.18f),
                ["Mat_Ch2_Solid_LanternAmber"] = MakeLitMat("Mat_Ch2_Solid_LanternAmber", new Color(0.98f, 0.77f, 0.26f), 0.45f, new Color(0.95f, 0.64f, 0.14f) * 0.65f),
                ["Mat_Ch2_Solid_RopeCream"] = MakeLitMat("Mat_Ch2_Solid_RopeCream", new Color(0.82f, 0.73f, 0.60f), 0.16f),
                ["Mat_Ch2_Solid_StonePlum"] = MakeLitMat("Mat_Ch2_Solid_StonePlum", new Color(0.66f, 0.61f, 0.65f), 0.14f),

                // Solid-Color URP/Lit Materials for Wooden Trestle Coasters (Ch2_Coaster_Fase1..3B)
                ["Mat_Ch2_Solid_CoasterDeckLight"] = MakeLitMat("Mat_Ch2_Solid_CoasterDeckLight", new Color(0.85f, 0.66f, 0.29f), 0.16f),
                ["Mat_Ch2_Solid_CoasterDeckDark"] = MakeLitMat("Mat_Ch2_Solid_CoasterDeckDark", new Color(0.73f, 0.54f, 0.22f), 0.16f),
                ["Mat_Ch2_Solid_CoasterTimber"] = MakeLitMat("Mat_Ch2_Solid_CoasterTimber", new Color(0.56f, 0.39f, 0.25f), 0.15f),
                ["Mat_Ch2_Solid_CoasterTimberDark"] = MakeLitMat("Mat_Ch2_Solid_CoasterTimberDark", new Color(0.40f, 0.27f, 0.17f), 0.14f),
                ["Mat_Ch2_Solid_RailBlue"] = MakeLitMat("Mat_Ch2_Solid_RailBlue", new Color(0.24f, 0.50f, 0.80f), 0.32f),
                ["Mat_Ch2_Solid_RailGreen"] = MakeLitMat("Mat_Ch2_Solid_RailGreen", new Color(0.32f, 0.70f, 0.36f), 0.32f),
                ["Mat_Ch2_Solid_RailRed"] = MakeLitMat("Mat_Ch2_Solid_RailRed", new Color(0.85f, 0.29f, 0.24f), 0.32f),
                ["Mat_Ch2_Solid_IceFacetMid"] = MakeLitMat("Mat_Ch2_Solid_IceFacetMid", new Color(0.35f, 0.72f, 0.85f), 0.28f),
                ["Mat_Ch2_Solid_IceFacetLight"] = MakeLitMat("Mat_Ch2_Solid_IceFacetLight", new Color(0.64f, 0.89f, 0.96f), 0.22f),
                ["Mat_Ch2_Solid_CartIron"] = MakeLitMat("Mat_Ch2_Solid_CartIron", new Color(0.27f, 0.28f, 0.33f), 0.42f),
                ["Mat_Ch2_Solid_CartIronLight"] = MakeLitMat("Mat_Ch2_Solid_CartIronLight", new Color(0.40f, 0.41f, 0.46f), 0.38f),
            };
        }

        public static void SetupSnowAtmosphereAndVFX(Transform vfxParent)
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

            // 1. Directional Sun Light (crisp twilight lavender-white casting soft deep indigo shadows)
            var sunOld = GameObject.Find("Directional Light");
            if (sunOld != null) UnityEngine.Object.DestroyImmediate(sunOld);

            var lightGO = new GameObject("Directional Light");
            Vector3 sunEuler = new Vector3(44f, -38f, 0f);
            lightGO.transform.rotation = Quaternion.Euler(sunEuler);
            var sun = lightGO.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.95f, 0.93f, 1.0f);
            sun.intensity = 1.48f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.80f;

            // 2. Twilight Periwinkle Dreamy Skybox + Exponential Distance Fog (matches Reference #4 & #5!)
            Shader skyShader = Shader.Find(SkyboxShaderName);
            if (skyShader != null)
            {
                string skyPath = $"{MatDir}/Ch2_Snow_Skybox.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                bool isNew = (skyMat == null);
                if (isNew) skyMat = new Material(skyShader) { name = "Ch2_Snow_Skybox" };
                else if (skyMat.shader != skyShader) skyMat.shader = skyShader;

                Vector3 sunDir = -lightGO.transform.forward.normalized;
                skyMat.SetColor("_ZenithColor", new Color(0.22f, 0.20f, 0.42f, 1f));
                skyMat.SetColor("_MidSkyColor", new Color(0.45f, 0.42f, 0.68f, 1f));
                skyMat.SetColor("_HorizonUpperColor", new Color(0.68f, 0.66f, 0.86f, 1f));
                skyMat.SetColor("_HorizonColor", new Color(0.82f, 0.80f, 0.92f, 1f));
                skyMat.SetColor("_NadirColor", new Color(0.24f, 0.21f, 0.42f, 1f));
                skyMat.SetColor("_SunColor", new Color(1.0f, 0.94f, 0.86f, 1f));
                skyMat.SetVector("_SunDirection", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                skyMat.SetFloat("_SunSize", 0.036f);
                skyMat.SetFloat("_SunHaloIntensity", 0.85f);
                skyMat.SetFloat("_HorizonGlowWidth", 0.42f);
                skyMat.SetFloat("_StarIntensity", 0.45f);
                skyMat.SetFloat("_StarDensity", 88f);
                skyMat.SetColor("_CloudTint", new Color(0.66f, 0.64f, 0.84f, 1f));
                skyMat.SetFloat("_CloudOpacity", 0.52f);
                skyMat.SetColor("_NebulaColor", new Color(0.55f, 0.58f, 0.94f, 1f));
                skyMat.SetFloat("_NebulaStrength", 0.34f);

                if (isNew) AssetDatabase.CreateAsset(skyMat, skyPath);
                else EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.56f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.74f, 0.88f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.44f);
            RenderSettings.ambientIntensity = 1.08f;

            // Crucial Tearaway Winter Depth Haze: fades background mountains softly into lavender mist!
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.67f, 0.65f, 0.80f);
            RenderSettings.fogDensity = 0.0040f;
            DynamicGI.UpdateEnvironment();

            // 3. Global URP Volume (ACES + Soft Bloom + Lavender/Amber SplitToning) + SSAO + 4096 Shadows
            var profile = EnsureSnowVolumeProfile();
            SetupGlobalVolume(profile);
            ConfigureSSAOAndShadows();

            // 4. ReflectionProbe for soft icy glint
            var probeOld = GameObject.Find("Ch2_Snow_ReflectionProbe");
            if (probeOld != null) UnityEngine.Object.DestroyImmediate(probeOld);
            var probeGO = new GameObject("Ch2_Snow_ReflectionProbe");
            probeGO.transform.position = new Vector3(45f, 18f, 1100f);
            var probe = probeGO.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(600f, 180f, 2700f);
            probe.intensity = 0.55f;

            // 5. Paper Snowfall & Lavender Petal Particles across Adventure Clearings
            SpawnPaperSnowParticles(vfxParent);
        }

        private static VolumeProfile EnsureSnowVolumeProfile()
        {
            string path = $"{MatDir}/Ch2_Snow_VolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            T GetOrAdd<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp)) comp = profile.Add<T>(true);
                return comp;
            }

            var tone = GetOrAdd<Tonemapping>();
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            var bloom = GetOrAdd<Bloom>();
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.92f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.42f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(0.88f, 0.86f, 1.0f);

            var split = GetOrAdd<SplitToning>();
            split.active = true;
            split.shadows.overrideState = true;
            split.shadows.value = new Color(0.28f, 0.25f, 0.45f);
            split.highlights.overrideState = true;
            split.highlights.value = new Color(0.95f, 0.92f, 1.0f);
            split.balance.overrideState = true;
            split.balance.value = -10f;

            var colorAdj = GetOrAdd<ColorAdjustments>();
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.14f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 10f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 10f;

            var vignette = GetOrAdd<Vignette>();
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.12f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.55f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.10f, 0.08f, 0.24f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SetupGlobalVolume(VolumeProfile profile)
        {
            var volGo = GameObject.Find("Ch2_Snow_GlobalVolume");
            if (volGo == null) volGo = new GameObject("Ch2_Snow_GlobalVolume");
            var vol = Chapter2SnowObstaclesTool.GetOrAdd<Volume>(volGo);
            vol.isGlobal = true;
            vol.weight = 1.0f;
            vol.priority = 12f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(volGo);
        }

        private static void ConfigureSSAOAndShadows()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                var urpSO = new SerializedObject(urp);
                var shadowRes = urpSO.FindProperty("m_MainLightShadowmapResolution");
                if (shadowRes != null) shadowRes.intValue = 4096;
                var softShadows = urpSO.FindProperty("m_SoftShadowsSupported");
                if (softShadows != null) softShadows.boolValue = true;
                urpSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);
            }

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (renderer != null)
            {
                foreach (var rf in renderer.rendererFeatures)
                {
                    if (rf == null || !rf.GetType().Name.Contains("AmbientOcclusion")) continue;
                    rf.SetActive(true);
                    var rfSO = new SerializedObject(rf);
                    SetPropFloat(rfSO, "m_Settings.Intensity", 0.90f);
                    SetPropFloat(rfSO, "m_Settings.Radius", 0.65f);
                    SetPropFloat(rfSO, "m_Settings.DirectLightingStrength", 0.16f);
                    SetPropFloat(rfSO, "m_Settings.Falloff", 120f);
                    rfSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rf);
                }
                EditorUtility.SetDirty(renderer);
            }
        }

        private static void SetPropFloat(SerializedObject so, string path, float val)
        {
            var p = so.FindProperty(path);
            if (p != null) p.floatValue = val;
        }

        private static void SpawnPaperSnowParticles(Transform vfxParent)
        {
            if (vfxParent == null) return;
            Shader confettiShader = Shader.Find(PaperConfettiShaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
            string snowMatPath = $"{MatDir}/Mat_VFX_PaperSnowflake.mat";
            var snowMat = AssetDatabase.LoadAssetAtPath<Material>(snowMatPath);
            if (snowMat == null)
            {
                snowMat = new Material(confettiShader) { name = "Mat_VFX_PaperSnowflake" };
                if (snowMat.HasProperty("_BaseColor")) snowMat.SetColor("_BaseColor", new Color(0.95f, 0.95f, 1.0f, 1f));
                if (snowMat.HasProperty("_Cutoff")) snowMat.SetFloat("_Cutoff", 0.1f);
                if (snowMat.HasProperty("_ShadowFloor")) snowMat.SetFloat("_ShadowFloor", 0.72f);
                if (snowMat.HasProperty("_EmissionColor")) snowMat.SetColor("_EmissionColor", new Color(0.28f, 0.24f, 0.42f));
                AssetDatabase.CreateAsset(snowMat, snowMatPath);
            }

            Vector3[] zoneCenters =
            {
                new Vector3(0f, 14f, -68f),
                new Vector3(6f, 16f, 95f),
                new Vector3(36f, 16f, 740f),
                new Vector3(68f, 18f, 1385f),
            };

            for (int i = 0; i < zoneCenters.Length; i++)
            {
                var go = new GameObject($"PaperSnowfall_Cluster_{i + 1}");
                go.transform.SetParent(vfxParent, false);
                go.transform.position = zoneCenters[i];

                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.prewarm = true;
                main.maxParticles = 180;
                main.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 10.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.52f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.96f, 0.97f, 1.0f, 1f),
                    new Color(0.72f, 0.62f, 0.96f, 1f));

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(95f, 8f, 150f);

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                vel.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.3f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);
                rot.y = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

                var emission = ps.emission;
                emission.rateOverTime = 24f;

                var psr = go.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.renderMode = ParticleSystemRenderMode.Mesh;
                    psr.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                    psr.sharedMaterial = snowMat;
                    psr.shadowCastingMode = ShadowCastingMode.Off;
                    psr.receiveShadows = false;
                }
            }
        }
    }
}
#endif
