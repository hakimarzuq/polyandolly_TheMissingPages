#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.EditorTools
{
    public enum DreamyMoodPreset
    {
        SunsetTwilight, // Gabungan Ref 1 + Ref 2 + Ref 3 (Disarankan)
        StarryNight,    // Nuansa malam magis biru-indigo & kunang-kunang ala Ref 1
        PastelDawn      // Nuansa pagi pastel emas & lavender lembut ala Ref 2
    }

    /// <summary>
    /// Mengubah suasana visual, lighting, shadow, skybox, fog, dan post-processing
    /// di SC_Chapter1-Revisi.unity menjadi Dreamy Floating Island tanpa mengubah layout gameplay.
    /// </summary>
    public static class Chapter1DreamyAtmosphereBuilder
    {
        public const string SceneChapter1Path = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string SkyboxShaderName = "PolyAndOlly/DreamyIslandSkybox";
        private const string AtmosphereMatDir = "Assets/Materials/Chapter1/Atmosphere";
        private const string SkyboxMatPath = AtmosphereMatDir + "/Sky_DreamyIsland.mat";
        private const string VolumeProfilePath = "Assets/Settings/Chapter1_Dreamy_PostProcessProfile.asset";
        private const string FxRootName = "DreamyAtmosphere_FX";

        [MenuItem("Tools/Poly & Olly/Chapter 1 Atmosphere/Apply Dreamy Sunset Twilight (Recommended)", priority = 30)]
        public static void ApplySunsetTwilightMenu() => ApplyDreamyAtmosphere(DreamyMoodPreset.SunsetTwilight);

        [MenuItem("Tools/Poly & Olly/Chapter 1 Atmosphere/Apply Dreamy Starry Night (Ref 1 Mood)", priority = 31)]
        public static void ApplyStarryNightMenu() => ApplyDreamyAtmosphere(DreamyMoodPreset.StarryNight);

        [MenuItem("Tools/Poly & Olly/Chapter 1 Atmosphere/Apply Dreamy Pastel Dawn (Ref 2 Mood)", priority = 32)]
        public static void ApplyPastelDawnMenu() => ApplyDreamyAtmosphere(DreamyMoodPreset.PastelDawn);

        public static void ApplyDreamyAtmosphere(DreamyMoodPreset preset = DreamyMoodPreset.SunsetTwilight)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SceneChapter1Path && File.Exists(SceneChapter1Path))
            {
                scene = EditorSceneManager.OpenScene(SceneChapter1Path, OpenSceneMode.Single);
            }

            EnsureFolder(AtmosphereMatDir);
            EnsureFolder("Assets/Settings");

            // 1. Build & Configure Skybox Material + Directional Light + Ambient + Fog
            Vector3 sunEuler = GetSunEulerForPreset(preset);
            Vector3 sunLightDir = -(Quaternion.Euler(sunEuler) * Vector3.forward).normalized;

            Material skyMat = EnsureDreamySkyboxMaterial(preset, sunLightDir);
            Light dirLight = ConfigureDirectionalLight(preset, sunEuler);
            ConfigureEnvironmentAndFog(preset, skyMat, dirLight);

            // 2. Tune Tearaway Paper Shader tinting on island/flora materials (preserve StoneGlass readability)
            TuneTearawayIslandMaterials(preset);

            // 3. Configure URP Global Post-Processing Volume, SSAO, 4096 Shadows, Reflection Probe & Scene Cameras
            VolumeProfile profile = EnsureDreamyVolumeProfile(preset);
            SetupGlobalVolumeInScene(profile);
            ConfigureRealisticSSAOAndShadows();
            SetupTwilightReflectionProbe();
            ConfigureSceneCamerasForDreamySkybox();

            // 4. Add Dreamy Starlight Fireflies, Cloud-Sea Mist & Soft Cave Fill Lights (0% collision)
            BuildDreamyAtmosphereFX(preset);

            // 5. Add Multi-Depth Backdrop Islands, Waterfalls, Balloons & Fairy-Light Vines (0% collision)
            BuildMagicalDepthScenery(preset);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"<color=#F4B9FF><b>[Chapter1DreamyAtmosphereBuilder]</b></color> Suasana Dreamy Island ({preset}) berhasil diterapkan & disimpan ke {scene.name}!");
        }

        private static Vector3 GetSunEulerForPreset(DreamyMoodPreset preset)
        {
            switch (preset)
            {
                case DreamyMoodPreset.StarryNight:
                    return new Vector3(34f, 308f, 0f);
                case DreamyMoodPreset.PastelDawn:
                    return new Vector3(32f, 315f, 0f);
                case DreamyMoodPreset.SunsetTwilight:
                default:
                    // Forward-right low golden sun (+Z/+X sky) so sunset glow & backlit clouds frame the adventure horizon
                    return new Vector3(21f, 206f, 0f);
            }
        }

        private static Material EnsureDreamySkyboxMaterial(DreamyMoodPreset preset, Vector3 sunDirToSky)
        {
            Shader sh = Shader.Find(SkyboxShaderName);
            if (sh == null)
            {
                AssetDatabase.ImportAsset("Assets/Shaders/Cardboard/DreamyIslandSkybox.shader", ImportAssetOptions.ForceUpdate);
                sh = Shader.Find(SkyboxShaderName);
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            if (mat == null)
            {
                mat = new Material(sh != null ? sh : Shader.Find("Skybox/Procedural"));
                mat.name = "Sky_DreamyIsland";
                AssetDatabase.CreateAsset(mat, SkyboxMatPath);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
            }

            if (sh != null)
            {
                if (preset == DreamyMoodPreset.StarryNight)
                {
                    mat.SetColor("_ZenithColor", new Color(0.05f, 0.08f, 0.24f));
                    mat.SetColor("_MidSkyColor", new Color(0.11f, 0.20f, 0.45f));
                    mat.SetColor("_HorizonUpperColor", new Color(0.20f, 0.36f, 0.62f));
                    mat.SetColor("_HorizonColor", new Color(0.32f, 0.56f, 0.78f));
                    mat.SetColor("_NadirColor", new Color(0.08f, 0.14f, 0.34f));
                    mat.SetColor("_SunColor", new Color(0.75f, 0.92f, 1.0f));
                    mat.SetColor("_CloudTint", new Color(0.28f, 0.45f, 0.72f));
                    mat.SetFloat("_StarIntensity", 2.1f);
                    mat.SetFloat("_SunHaloIntensity", 0.55f);
                    mat.SetFloat("_CloudOpacity", 0.32f);
                }
                else if (preset == DreamyMoodPreset.PastelDawn)
                {
                    mat.SetColor("_ZenithColor", new Color(0.36f, 0.52f, 0.80f));
                    mat.SetColor("_MidSkyColor", new Color(0.68f, 0.66f, 0.84f));
                    mat.SetColor("_HorizonUpperColor", new Color(0.98f, 0.78f, 0.74f));
                    mat.SetColor("_HorizonColor", new Color(1.0f, 0.88f, 0.66f));
                    mat.SetColor("_NadirColor", new Color(0.56f, 0.62f, 0.78f));
                    mat.SetColor("_SunColor", new Color(1.0f, 0.94f, 0.78f));
                    mat.SetColor("_CloudTint", new Color(0.95f, 0.84f, 0.86f));
                    mat.SetFloat("_StarIntensity", 0.75f);
                    mat.SetFloat("_SunHaloIntensity", 1.05f);
                    mat.SetFloat("_CloudOpacity", 0.38f);
                }
                else // SunsetTwilight (Magical Golden-Twilight Depth)
                {
                    mat.SetColor("_ZenithColor", new Color(0.11f, 0.10f, 0.34f));
                    mat.SetColor("_MidSkyColor", new Color(0.50f, 0.28f, 0.56f));
                    mat.SetColor("_HorizonUpperColor", new Color(0.98f, 0.50f, 0.58f));
                    mat.SetColor("_HorizonColor", new Color(1.00f, 0.75f, 0.46f));
                    mat.SetColor("_NadirColor", new Color(0.32f, 0.26f, 0.50f));
                    mat.SetColor("_SunColor", new Color(1.00f, 0.88f, 0.62f));
                    mat.SetColor("_CloudTint", new Color(0.84f, 0.60f, 0.86f));
                    mat.SetFloat("_StarIntensity", 1.78f);
                    mat.SetFloat("_SunHaloIntensity", 1.48f);
                    mat.SetFloat("_CloudOpacity", 0.76f);
                    if (mat.HasProperty("_NebulaColor")) mat.SetColor("_NebulaColor", new Color(0.30f, 0.76f, 0.98f, 1.0f));
                    if (mat.HasProperty("_NebulaStrength")) mat.SetFloat("_NebulaStrength", 0.58f);
                }

                mat.SetVector("_SunDirection", new Vector4(sunDirToSky.x, sunDirToSky.y, sunDirToSky.z, 0f));
                mat.SetFloat("_SunSize", 0.042f);
                mat.SetFloat("_HorizonGlowWidth", 0.34f);
                mat.SetFloat("_StarDensity", 96f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Light ConfigureDirectionalLight(DreamyMoodPreset preset, Vector3 sunEuler)
        {
            GameObject dlGo = GameObject.Find("Directional Light");
            if (dlGo == null)
            {
                dlGo = new GameObject("Directional Light");
            }
            dlGo.transform.rotation = Quaternion.Euler(sunEuler);

            Light l = dlGo.GetComponent<Light>();
            if (l == null) l = dlGo.AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = LightShadows.Soft;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;

            switch (preset)
            {
                case DreamyMoodPreset.StarryNight:
                    l.color = new Color(0.78f, 0.88f, 1.0f);
                    l.intensity = 1.06f;
                    l.shadowStrength = 0.38f;
                    break;
                case DreamyMoodPreset.PastelDawn:
                    l.color = new Color(1.0f, 0.90f, 0.74f);
                    l.intensity = 1.22f;
                    l.shadowStrength = 0.40f;
                    break;
                case DreamyMoodPreset.SunsetTwilight:
                default:
                    l.color = new Color(1.0f, 0.82f, 0.60f);
                    l.intensity = 1.42f;
                    l.shadowStrength = 0.54f;
                    break;
            }

            EditorUtility.SetDirty(dlGo);
            return l;
        }

        private static void ConfigureEnvironmentAndFog(DreamyMoodPreset preset, Material skyMat, Light sunLight)
        {
            RenderSettings.skybox = skyMat;
            RenderSettings.sun = sunLight;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1.12f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (preset == DreamyMoodPreset.StarryNight)
            {
                RenderSettings.ambientSkyColor = new Color(0.38f, 0.54f, 0.86f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.62f, 0.78f);
                RenderSettings.ambientGroundColor = new Color(0.22f, 0.26f, 0.48f);
                RenderSettings.fogColor = new Color(0.26f, 0.38f, 0.62f);
                RenderSettings.fogDensity = 0.0024f;
            }
            else if (preset == DreamyMoodPreset.PastelDawn)
            {
                RenderSettings.ambientSkyColor = new Color(0.68f, 0.75f, 0.96f);
                RenderSettings.ambientEquatorColor = new Color(0.90f, 0.76f, 0.80f);
                RenderSettings.ambientGroundColor = new Color(0.46f, 0.42f, 0.60f);
                RenderSettings.fogColor = new Color(0.84f, 0.74f, 0.82f);
                RenderSettings.fogDensity = 0.0020f;
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.50f, 0.48f, 0.86f);
                RenderSettings.ambientEquatorColor = new Color(0.92f, 0.62f, 0.72f);
                RenderSettings.ambientGroundColor = new Color(0.32f, 0.25f, 0.54f);
                RenderSettings.fogColor = new Color(0.62f, 0.43f, 0.68f);
                RenderSettings.fogDensity = 0.0029f;
            }
        }

        private static void TuneTearawayIslandMaterials(DreamyMoodPreset preset)
        {
            Color shadowTint = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.32f, 0.44f, 0.82f, 1f)
                : (preset == DreamyMoodPreset.PastelDawn ? new Color(0.56f, 0.48f, 0.80f, 1f) : new Color(0.36f, 0.30f, 0.74f, 1f));
            Color edgeColor = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.64f, 0.94f, 1.0f, 1f)
                : new Color(1.0f, 0.86f, 0.60f, 1f);

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/TearawayJungleKit/Materials" });
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;

                if (m.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", shadowTint);
                if (m.HasProperty("_ShadowTintStrength")) m.SetFloat("_ShadowTintStrength", 0.46f);
                if (m.HasProperty("_EdgeColor")) m.SetColor("_EdgeColor", edgeColor);
                if (m.HasProperty("_EdgeStrength")) m.SetFloat("_EdgeStrength", 0.42f);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.85f);
                if (m.HasProperty("_Smoothness"))
                {
                    bool isFoliage = m.name.Contains("Leaf") || m.name.Contains("Grass");
                    m.SetFloat("_Smoothness", isFoliage ? 0.22f : 0.16f);
                }
                if (m.HasProperty("_Translucency"))
                {
                    bool isFoliage = m.name.Contains("Leaf") || m.name.Contains("Grass");
                    m.SetFloat("_Translucency", isFoliage ? 0.56f : 0.28f);
                }
                EditorUtility.SetDirty(m);
            }
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing) && existing != null) return existing;
            var comp = profile.Add<T>(true);
            if (!AssetDatabase.IsSubAsset(comp))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            return comp;
        }

        private static VolumeProfile EnsureDreamyVolumeProfile(DreamyMoodPreset preset)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            // Purge any orphaned null entries from prior saves without AddObjectToAsset
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                if (profile.components[i] == null) profile.components.RemoveAt(i);
            }

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.02f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = preset == DreamyMoodPreset.StarryNight ? 0.78f : 0.72f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;
            bloom.tint.overrideState = true;
            bloom.tint.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.84f, 0.96f, 1.0f)
                : new Color(1.0f, 0.90f, 0.84f);

            var split = GetOrAddVolumeComponent<SplitToning>(profile);
            split.active = true;
            split.shadows.overrideState = true;
            split.shadows.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.24f, 0.34f, 0.68f)
                : new Color(0.28f, 0.30f, 0.64f);
            split.highlights.overrideState = true;
            split.highlights.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.75f, 0.96f, 1.0f)
                : new Color(1.0f, 0.82f, 0.56f);
            split.balance.overrideState = true;
            split.balance.value = -8f;

            var colorAdj = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = preset == DreamyMoodPreset.StarryNight ? 0.22f : 0.20f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 18f;

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.14f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.55f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.06f, 0.05f, 0.16f);

            if (profile.TryGet<DepthOfField>(out var dof))
            {
                dof.active = false;
                dof.mode.overrideState = false;
            }

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SetupGlobalVolumeInScene(VolumeProfile profile)
        {
            GameObject volGo = GameObject.Find("Global_Dreamy_Volume");
            if (volGo == null) volGo = new GameObject("Global_Dreamy_Volume");

            Volume vol = volGo.GetComponent<Volume>();
            if (vol == null) vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.weight = 1.0f;
            vol.priority = 10f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(volGo);
        }

        private static void ConfigureRealisticSSAOAndShadows()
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
                    SetPropFloat(rfSO, "m_Settings.Intensity", 0.92f);
                    SetPropFloat(rfSO, "m_Settings.Radius", 0.62f);
                    SetPropFloat(rfSO, "m_Settings.DirectLightingStrength", 0.18f);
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

        private static void SetupTwilightReflectionProbe()
        {
            GameObject probeGo = GameObject.Find("TwilightSky_ReflectionProbe");
            if (probeGo == null) probeGo = new GameObject("TwilightSky_ReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 35f, 250f);

            ReflectionProbe rp = probeGo.GetComponent<ReflectionProbe>();
            if (rp == null) rp = probeGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.cullingMask = 0; // Skybox cubemap reflection only (zero runtime draw cost)
            rp.size = new Vector3(2000f, 1200f, 2000f);
            rp.resolution = 128;
            rp.intensity = 0.85f;
            rp.RenderProbe();
            EditorUtility.SetDirty(probeGo);
        }

        private static void ConfigureSceneCamerasForDreamySkybox()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam == null) continue;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;
                cam.allowMSAA = true;
                if (cam.farClipPlane < 1200f) cam.farClipPlane = 1200f;

                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                uac.antialiasingQuality = AntialiasingQuality.High;
                EditorUtility.SetDirty(cam.gameObject);
            }
        }

        private static void BuildDreamyAtmosphereFX(DreamyMoodPreset preset)
        {
            GameObject oldFx = GameObject.Find(FxRootName);
            if (oldFx != null) Object.DestroyImmediate(oldFx);

            GameObject root = new GameObject(FxRootName);

            // 1. Eye-Level Starlight & Firefly Motes drifting across Adventure & Cave zones (0 collisions)
            Texture2D starTex = EnsureSoftParticleTexture("Tex_Dreamy_StarGlow.png", 64, starShape: true);
            Material sparkMat = CreateOrUpdateGlowParticleMat(preset, starTex);
            Vector3[] moteClusters =
            {
                new Vector3(-22f, 2.4f, -38f), // Cave Interior
                new Vector3(-21f, 2.2f, 16f),  // Z1 Reunion Meadow (Poly/Olly Start View!)
                new Vector3(14f,  3.2f, 52f),  // Z1 Cliff Ascent & Shrine
                new Vector3(12f,  3.2f, 152f), // Z2 Pendulum Gorge
                new Vector3(-12f, 13.5f, 290f),// Z3 Steppe Cliffs
                new Vector3(8f,   27.5f, 422f),// Z4 Wind Canyon
                new Vector3(-24f, 42.5f, 554f) // Z5 Origami Climax
            };

            for (int i = 0; i < moteClusters.Length; i++)
            {
                CreateFireflyCluster($"DreamyFireflies_{i + 1}", root.transform, moteClusters[i], new Vector3(32f, 4.8f, 34f), sparkMat, preset);
            }

            // 2. Lit Volumetric Cumulus Cloud-Sea Mist Beds below islands + Valley Mist Wisps between gaps
            EnsureCumulusCloudTextures(out Texture2D cumulusMask, out Texture2D cumulusNormal);
            Material mistMat = CreateOrUpdateMistMat(preset, cumulusMask, cumulusNormal);
            Vector3[] cloudBeds =
            {
                new Vector3(-35f, -31f,  25f),
                new Vector3( 35f, -32f,  75f),
                new Vector3(-40f, -30f, 150f),
                new Vector3( 40f, -28f, 220f),
                new Vector3(-25f, -23f, 295f),
                new Vector3( 30f, -19f, 360f),
                new Vector3(-25f, -15f, 435f),
                new Vector3( 20f, -11f, 515f),
                new Vector3(-10f,  -5f, 595f),
                new Vector3(  0f,   3f, 680f),
            };
            for (int i = 0; i < cloudBeds.Length; i++)
            {
                CreateCloudMistCluster($"DreamyCloudMist_{i + 1}", root.transform, cloudBeds[i], new Vector3(175f, 10f, 165f), mistMat, preset, 32f, 56f, 0.95f);
            }

            Vector3[] valleyWisps =
            {
                new Vector3(-2f,  -4.5f, 48f),  // Gap Z1 -> Stage 1
                new Vector3(24f,  -4.5f, 118f), // Gap Stage 1 -> Z2
                new Vector3(13f,  -5.5f, 138f), // Beneath Z2 Stepping Stones
                new Vector3(-26f,  2.5f, 196f), // Gap Z2 -> Stage 2
                new Vector3(-16f,  9.0f, 256f), // Gap Stage 2 -> Z3
                new Vector3(28f,  18.0f, 336f), // Gap Z3 -> Stage 3
                new Vector3(20f,  21.5f, 405f), // Gap Stage 3 -> Z4
                new Vector3(-42f, 18.5f, 424f), // Beneath Z4 WindCanyon Sky-Bridges
                new Vector3(-22f, 30.5f, 466f), // Gap Z4 -> Stage 4
                new Vector3(-34f, 36.5f, 526f), // Gap Stage 4 -> Z5
            };
            for (int i = 0; i < valleyWisps.Length; i++)
            {
                CreateCloudMistCluster($"DreamyValleyWisp_{i + 1}", root.transform, valleyWisps[i], new Vector3(42f, 5.0f, 36f), mistMat, preset, 16f, 28f, 0.55f);
            }

            // 3. Soft Golden Sunbeam Shafts + Floating Spirit Crystal Lanterns beside spaced trees (0 colliders)
            List<Vector3> heroTreeAnchors = CollectSpacedHeroTreePositions(22f, 12);
            BuildFloatingSpiritLanterns(root.transform, heroTreeAnchors, preset);
            BuildSoftSunbeams(root.transform, heroTreeAnchors, GetSunEulerForPreset(preset), preset);

            // 4. Soft warm & luminous point fills inside Intro_JungleCaves so twilight ambient doesn't dim the cave
            GameObject cave = GameObject.Find("Intro_JungleCaves");
            if (cave != null)
            {
                Vector3[] caveLights =
                {
                    new Vector3(-42f, 4.5f, -72f),
                    new Vector3(-40f, 4.5f, -42f),
                    new Vector3(-34f, 4.5f, -16f),
                    new Vector3(-8f,  4.5f, -72f),
                    new Vector3(-12f, 4.5f, -44f),
                    new Vector3(-16f, 4.5f, -16f),
                };
                for (int i = 0; i < caveLights.Length; i++)
                {
                    GameObject lGo = new GameObject($"CaveDreamyFillLight_{i + 1}");
                    lGo.transform.SetParent(root.transform, false);
                    lGo.transform.position = caveLights[i];
                    Light pl = lGo.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.range = 24f;
                    pl.intensity = 4.2f;
                    pl.shadows = LightShadows.None;
                    pl.color = (i % 2 == 0) ? new Color(1.0f, 0.85f, 0.62f) : new Color(0.55f, 0.92f, 1.0f);
                }
            }

            EditorUtility.SetDirty(root);
        }

        private static void CreateFireflyCluster(string name, Transform parent, Vector3 pos, Vector3 boxSize, Material mat, DreamyMoodPreset preset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 7.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.20f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.30f, 0.68f);
            main.startColor = preset == DreamyMoodPreset.StarryNight
                ? new ParticleSystem.MinMaxGradient(new Color(0.55f, 1.0f, 0.85f, 0.95f), new Color(1.0f, 0.96f, 0.50f, 0.98f))
                : new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.90f, 0.48f, 0.95f), new Color(0.62f, 0.98f, 0.92f, 0.90f));

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.30f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.95f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve pulseCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.28f, 1.0f),
                new Keyframe(0.58f, 0.68f),
                new Keyframe(0.82f, 0.96f),
                new Keyframe(1f, 0.15f)
            );
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, pulseCurve);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
            {
                psr.sharedMaterial = mat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
            ps.Simulate(5.0f, true, true);
        }

        private static void CreateCloudMistCluster(
            string name, Transform parent, Vector3 pos, Vector3 boxSize, Material mat,
            DreamyMoodPreset preset, float sizeMin = 22f, float sizeMax = 38f, float alphaScale = 1.0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 60;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14.0f, 22.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.98f, 0.98f, 0.48f * alphaScale),
                new Color(0.95f, 0.92f, 0.98f, 0.36f * alphaScale));

            var emission = ps.emission;
            emission.rateOverTime = 4.2f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.30f;
            noise.frequency = 0.08f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0.85f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mat != null)
            {
                psr.sharedMaterial = mat;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
            ps.Simulate(10.0f, true, true);
        }

        private static Texture2D EnsureSoftParticleTexture(string fileName, int size, bool starShape)
        {
            string assetPath = AtmosphereMatDir + "/" + fileName;
            string diskPath = Path.GetFullPath(assetPath);
            if (!File.Exists(diskPath))
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                float half = (size - 1) * 0.5f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x - half) / half;
                        float ny = (y - half) / half;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float edgeFade = 1f - Mathf.SmoothStep(0.32f, 0.92f, r);
                        float alpha;

                        if (starShape)
                        {
                            float core = Mathf.Exp(-r * r * 6.5f);
                            float cross = Mathf.Max(
                                Mathf.Exp(-Mathf.Abs(ny) * 14f) * Mathf.Exp(-Mathf.Abs(nx) * 3.5f),
                                Mathf.Exp(-Mathf.Abs(nx) * 14f) * Mathf.Exp(-Mathf.Abs(ny) * 3.5f)
                            ) * 0.65f;
                            alpha = Mathf.Clamp01((core + cross) * edgeFade);
                        }
                        else
                        {
                            // Fluffy overlapping multi-lobe cloud puff with strict zero-alpha border
                            float b1 = Mathf.Exp(-((nx - 0.16f) * (nx - 0.16f) + (ny + 0.08f) * (ny + 0.08f)) * 4.2f);
                            float b2 = Mathf.Exp(-((nx + 0.20f) * (nx + 0.20f) + (ny - 0.06f) * (ny - 0.06f)) * 4.5f);
                            float b3 = Mathf.Exp(-((nx) * (nx) + (ny - 0.16f) * (ny - 0.16f)) * 4.0f);
                            float cloudBody = Mathf.Clamp01((b1 * 0.65f + b2 * 0.60f + b3 * 0.55f));
                            alpha = Mathf.Clamp01(cloudBody * (1f - Mathf.SmoothStep(0.45f, 0.90f, r)));
                        }

                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(diskPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material CreateOrUpdateGlowParticleMat(DreamyMoodPreset preset, Texture2D glowTex)
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_Firefly.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_Firefly";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            Color c = preset == DreamyMoodPreset.StarryNight
                ? new Color(2.4f, 3.3f, 2.2f, 0.98f)
                : new Color(3.6f, 2.65f, 1.15f, 0.98f);
            if (glowTex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", glowTex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", glowTex);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f); // Additive
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureCumulusCloudTextures(out Texture2D maskTex, out Texture2D normalTex)
        {
            const int size = 256;
            string maskAssetPath = AtmosphereMatDir + "/Tex_Cumulus_Lobes.png";
            string normAssetPath = AtmosphereMatDir + "/Tex_Cumulus_Normal.png";
            string maskDiskPath = Path.GetFullPath(maskAssetPath);
            string normDiskPath = Path.GetFullPath(normAssetPath);

            if (!File.Exists(maskDiskPath) || !File.Exists(normDiskPath))
            {
                float[,] hMap = new float[size, size];
                // 7 stacked cauliflower cumulus lobes forming sculpted cloud puff
                Vector3[] lobes =
                {
                    new Vector3(0.00f,  0.14f, 0.42f),
                    new Vector3(-0.28f, 0.04f, 0.34f),
                    new Vector3( 0.28f, 0.06f, 0.35f),
                    new Vector3(-0.16f,-0.16f, 0.32f),
                    new Vector3( 0.18f,-0.15f, 0.32f),
                    new Vector3(-0.42f,-0.10f, 0.24f),
                    new Vector3( 0.42f,-0.08f, 0.24f),
                };

                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x - half) / half;
                        float ny = (y - half) / half;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float outerClip = 1f - Mathf.SmoothStep(0.55f, 0.94f, r);

                        float hMax = 0f;
                        for (int l = 0; l < lobes.Length; l++)
                        {
                            float dx = nx - lobes[l].x;
                            float dy = ny - lobes[l].y;
                            float rad = lobes[l].z;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy) / rad;
                            float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - dist * dist));
                            if (dome > hMax) hMax = Mathf.Lerp(hMax, dome, 0.82f);
                            else hMax = Mathf.Max(hMax, dome * 0.55f + hMax * 0.45f);
                        }
                        // Crisp Perlin detail ripple inside lobes for volumetric cloud fluff
                        float detail = Mathf.PerlinNoise(x * 0.055f + 4.1f, y * 0.055f + 9.7f) * 0.20f
                                     + Mathf.PerlinNoise(x * 0.12f + 1.3f, y * 0.12f + 7.2f) * 0.10f;
                        hMap[x, y] = Mathf.Clamp01((hMax + detail * hMax) * outerClip);
                    }
                }

                Texture2D mTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Texture2D nTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] mPix = new Color[size * size];
                Color[] nPix = new Color[size * size];

                for (int y = 0; y < size; y++)
                {
                    int ym = Mathf.Max(0, y - 1);
                    int yp = Mathf.Min(size - 1, y + 1);
                    for (int x = 0; x < size; x++)
                    {
                        int xm = Mathf.Max(0, x - 1);
                        int xp = Mathf.Min(size - 1, x + 1);
                        float a = Mathf.SmoothStep(0.04f, 0.36f, hMap[x, y]);
                        mPix[y * size + x] = new Color(1f, 1f, 1f, a);

                        float dhx = (hMap[xp, y] - hMap[xm, y]) * 3.2f;
                        float dhy = (hMap[x, yp] - hMap[x, ym]) * 3.2f;
                        Vector3 n = new Vector3(-dhx, -dhy, 1f).normalized;
                        nPix[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
                }

                mTex.SetPixels(mPix);
                mTex.Apply();
                nTex.SetPixels(nPix);
                nTex.Apply();

                File.WriteAllBytes(maskDiskPath, mTex.EncodeToPNG());
                File.WriteAllBytes(normDiskPath, nTex.EncodeToPNG());
                Object.DestroyImmediate(mTex);
                Object.DestroyImmediate(nTex);

                AssetDatabase.ImportAsset(maskAssetPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(normAssetPath, ImportAssetOptions.ForceUpdate);

                var mImp = AssetImporter.GetAtPath(maskAssetPath) as TextureImporter;
                if (mImp != null)
                {
                    mImp.textureType = TextureImporterType.Default;
                    mImp.alphaIsTransparency = true;
                    mImp.wrapMode = TextureWrapMode.Clamp;
                    mImp.SaveAndReimport();
                }
                var nImp = AssetImporter.GetAtPath(normAssetPath) as TextureImporter;
                if (nImp != null)
                {
                    nImp.textureType = TextureImporterType.NormalMap;
                    nImp.wrapMode = TextureWrapMode.Clamp;
                    nImp.SaveAndReimport();
                }
            }

            maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskAssetPath);
            normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normAssetPath);
        }

        private static Material CreateOrUpdateMistMat(DreamyMoodPreset preset, Texture2D maskTex, Texture2D normalTex)
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_MistCloud.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("PolyAndOlly/LitCloudPuff");
            if (sh == null)
            {
                AssetDatabase.ImportAsset("Assets/Shaders/Cardboard/LitCloudPuff.shader", ImportAssetOptions.ForceUpdate);
                sh = Shader.Find("PolyAndOlly/LitCloudPuff") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_MistCloud";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;

            if (maskTex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", maskTex);
            if (normalTex != null && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", normalTex);

            if (preset == DreamyMoodPreset.StarryNight)
            {
                if (m.HasProperty("_SunCloudColor")) m.SetColor("_SunCloudColor", new Color(0.66f, 0.78f, 1.0f, 1f));
                if (m.HasProperty("_ShadowCloudColor")) m.SetColor("_ShadowCloudColor", new Color(0.18f, 0.24f, 0.48f, 1f));
                if (m.HasProperty("_RimScatterColor")) m.SetColor("_RimScatterColor", new Color(0.75f, 0.92f, 1.0f, 1f));
            }
            else
            {
                if (m.HasProperty("_SunCloudColor")) m.SetColor("_SunCloudColor", new Color(1.0f, 0.84f, 0.68f, 1f));
                if (m.HasProperty("_ShadowCloudColor")) m.SetColor("_ShadowCloudColor", new Color(0.46f, 0.34f, 0.58f, 1f));
                if (m.HasProperty("_RimScatterColor")) m.SetColor("_RimScatterColor", new Color(1.0f, 0.92f, 0.76f, 1f));
            }
            if (m.HasProperty("_Opacity")) m.SetFloat("_Opacity", 0.68f);
            if (m.HasProperty("_BumpStrength")) m.SetFloat("_BumpStrength", 1.35f);
            if (m.HasProperty("_ForwardScatter")) m.SetFloat("_ForwardScatter", 0.78f);

            m.renderQueue = 2980;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static List<Vector3> CollectSpacedHeroTreePositions(float minSpacing, int maxCount)
        {
            var chosen = new List<Vector3>();
            string[] zones =
            {
                "Zone_Adventure_01_AwakeningWoods",
                "Zone_Adventure_02_PendulumGorge",
                "Zone_Adventure_03_SteppeCliffs",
                "Zone_Adventure_04_WindCanyon",
                "Zone_Adventure_05_OrigamiClimax"
            };

            var candidates = new List<Vector3>();
            foreach (string zName in zones)
            {
                GameObject z = GameObject.Find(zName);
                if (z == null) continue;
                foreach (Transform t in z.GetComponentsInChildren<Transform>())
                {
                    string n = t.name;
                    if (!(n.Contains("Tree") || n.Contains("Palm") || n.Contains("Pine") || n.Contains("Canopy")))
                        continue;
                    if (t.position.z < -8f || t.position.y < -4f) continue;

                    // Ensure we pick outer transform trunks, not sub-leaves high in air
                    var mr = t.GetComponentInChildren<MeshRenderer>();
                    if (mr == null) continue;
                    Vector3 basePos = new Vector3(t.position.x, mr.bounds.min.y, t.position.z);
                    candidates.Add(basePos);
                }
            }

            // Guarantee hero trees near Poly's meadow first, then space across the chapter
            candidates.Sort((a, b) => a.z.CompareTo(b.z));
            float minSq = minSpacing * minSpacing;
            foreach (Vector3 c in candidates)
            {
                bool farEnough = true;
                for (int i = 0; i < chosen.Count; i++)
                {
                    if ((chosen[i] - c).sqrMagnitude < minSq)
                    {
                        farEnough = false;
                        break;
                    }
                }
                if (farEnough)
                {
                    chosen.Add(c);
                    if (chosen.Count >= maxCount) break;
                }
            }
            return chosen;
        }

        private static void BuildFloatingSpiritLanterns(Transform parent, List<Vector3> treeAnchors, DreamyMoodPreset preset)
        {
            Material coreMat = CreateOrUpdateLanternCoreMat(preset);
            Material capMat = CreateOrUpdateLanternCapMat();

            var anchors = new List<Vector3>();
            // Curated scenic anchors flanking Poly's winding meadow road without intersecting roadbed
            var dressing = GameObject.Find("Adventure_Dressing_Generated");
            var roadColliders = new List<Collider>();
            var solidProps = new List<Bounds>();
            if (dressing != null)
            {
                Transform roadsT = dressing.transform.Find("Adventure_Roads");
                if (roadsT != null) roadColliders.AddRange(roadsT.GetComponentsInChildren<Collider>(true));
                foreach (string sub in new[] { "Adventure_Trees", "Adventure_Rocks" })
                {
                    Transform st = dressing.transform.Find(sub);
                    if (st == null) continue;
                    foreach (Renderer rr in st.GetComponentsInChildren<Renderer>(true)) solidProps.Add(rr.bounds);
                }
            }

            bool IsClearOfRoadsAndProps(Vector3 candidate)
            {
                Vector3 testHigh = new Vector3(candidate.x, candidate.y + 3f, candidate.z);
                foreach (var rc in roadColliders)
                {
                    if (rc != null && rc.Raycast(new Ray(testHigh, Vector3.down), out _, 6f)) return false;
                }
                foreach (var pb in solidProps)
                {
                    Vector2 d = new Vector2(candidate.x - pb.center.x, candidate.z - pb.center.z);
                    float r = Mathf.Max(pb.extents.x, pb.extents.z) + 0.65f;
                    if (Mathf.Abs(candidate.y - pb.center.y) < 4f && d.sqrMagnitude < r * r) return false;
                }
                return true;
            }

            Vector3[] curatedMeadow = { new Vector3(-27.8f, 0.0f, 10.5f), new Vector3(-19.2f, 0.0f, 19.5f) };
            foreach (var cm in curatedMeadow)
            {
                if (IsClearOfRoadsAndProps(cm)) anchors.Add(cm);
            }

            for (int i = 0; i < treeAnchors.Count; i++)
            {
                Vector3 t = treeAnchors[i];
                float side = (i % 2 == 0) ? 1.85f : -1.85f;
                Vector3 candidate = new Vector3(t.x + side, t.y, t.z + 1.0f);
                if (!IsClearOfRoadsAndProps(candidate))
                    candidate = new Vector3(t.x - side, t.y, t.z - 1.0f);
                if (!IsClearOfRoadsAndProps(candidate)) continue;

                bool tooClose = false;
                foreach (var a in anchors)
                {
                    if ((a - candidate).sqrMagnitude < 196f) { tooClose = true; break; }
                }
                if (!tooClose) anchors.Add(candidate);
                if (anchors.Count >= 14) break;
            }

            Color lightCol = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.55f, 0.96f, 0.86f)
                : new Color(1.0f, 0.80f, 0.46f);

            for (int i = 0; i < anchors.Count; i++)
            {
                Vector3 pos = anchors[i] + new Vector3(0f, 1.45f, 0f);
                GameObject root = new GameObject($"DreamySpiritLantern_{i + 1}");
                root.transform.SetParent(parent, false);
                root.transform.position = pos;

                // Glowing origami crystal core (0 collider)
                GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
                core.name = "LanternCore";
                var col1 = core.GetComponent<Collider>();
                if (col1 != null) Object.DestroyImmediate(col1);
                core.transform.SetParent(root.transform, false);
                core.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                core.transform.localScale = new Vector3(0.24f, 0.34f, 0.24f);
                var mr1 = core.GetComponent<MeshRenderer>();
                if (mr1 != null)
                {
                    mr1.sharedMaterial = coreMat;
                    mr1.shadowCastingMode = ShadowCastingMode.Off;
                    mr1.receiveShadows = false;
                }

                // Tiny dark stone cap frame
                GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "LanternCap";
                var col2 = cap.GetComponent<Collider>();
                if (col2 != null) Object.DestroyImmediate(col2);
                cap.transform.SetParent(root.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.26f, 0f);
                cap.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                cap.transform.localScale = new Vector3(0.32f, 0.08f, 0.32f);
                var mr2 = cap.GetComponent<MeshRenderer>();
                if (mr2 != null)
                {
                    mr2.sharedMaterial = capMat;
                    mr2.shadowCastingMode = ShadowCastingMode.Off;
                    mr2.receiveShadows = false;
                }

                Light pl = root.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.range = 11.5f;
                pl.intensity = 3.4f;
                pl.shadows = LightShadows.None;
                pl.color = lightCol;
            }
        }

        private static Material CreateOrUpdateLanternCoreMat(DreamyMoodPreset preset)
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_LanternCore.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_LanternCore";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            Color col = preset == DreamyMoodPreset.StarryNight
                ? new Color(1.2f, 2.5f, 2.2f, 1f)
                : new Color(2.6f, 1.85f, 0.85f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateLanternCapMat()
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_LanternCap.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_LanternCap";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            Color col = new Color(0.24f, 0.22f, 0.34f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildSoftSunbeams(Transform parent, List<Vector3> treeAnchors, Vector3 sunEuler, DreamyMoodPreset preset)
        {
            Texture2D beamTex = EnsureSunbeamTexture();
            Material beamMat = CreateOrUpdateSunbeamMat(preset, beamTex);
            Vector3 sunDir = -(Quaternion.Euler(sunEuler) * Vector3.forward).normalized;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, -sunDir);

            var raySpots = new List<Vector3>
            {
                new Vector3(-19.5f, 10f, 22f),
                new Vector3(14f, 10f, 54f),
            };
            for (int i = 0; i < treeAnchors.Count && raySpots.Count < 6; i += 2)
            {
                raySpots.Add(treeAnchors[i] + new Vector3(0f, 10f, 0f));
            }

            for (int i = 0; i < raySpots.Count; i++)
            {
                GameObject rayRoot = new GameObject($"DreamySunbeam_{i + 1}");
                rayRoot.transform.SetParent(parent, false);
                rayRoot.transform.position = raySpots[i];
                rayRoot.transform.rotation = tilt;

                // Crossed soft-faded quads (invisible edges via gradient UV texture, 0 colliders)
                for (int q = 0; q < 2; q++)
                {
                    GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = $"RayPlane_{q + 1}";
                    var col = quad.GetComponent<Collider>();
                    if (col != null) Object.DestroyImmediate(col);
                    quad.transform.SetParent(rayRoot.transform, false);
                    quad.transform.localRotation = Quaternion.Euler(0f, q * 75f, 0f);
                    quad.transform.localScale = new Vector3(7.5f, 24f, 1f);
                    var mr = quad.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.sharedMaterial = beamMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = false;
                    }
                }
            }
        }

        private static Texture2D EnsureSunbeamTexture()
        {
            string assetPath = AtmosphereMatDir + "/Tex_Dreamy_Sunbeam.png";
            string diskPath = Path.GetFullPath(assetPath);
            if (!File.Exists(diskPath))
            {
                int w = 64, h = 128;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float vFade = Mathf.Sin(v * Mathf.PI); // 0 at bottom & top
                    vFade = Mathf.Pow(vFade, 1.35f);
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x / (float)(w - 1)) * 2f - 1f;
                        float hFade = 1f - Mathf.SmoothStep(0.10f, 0.96f, Mathf.Abs(u));
                        float alpha = Mathf.Clamp01(vFade * hFade * hFade);
                        pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(diskPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material CreateOrUpdateSunbeamMat(DreamyMoodPreset preset, Texture2D beamTex)
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_Sunbeam.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_Sunbeam";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            Color col = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.45f, 0.85f, 1.0f, 0.045f)
                : new Color(1.0f, 0.86f, 0.62f, 0.065f);
            if (beamTex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", beamTex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", beamTex);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f); // Additive
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // Both sides visible
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3010;
            EditorUtility.SetDirty(m);
            return m;
        }

        // =====================================================================
        // 5. MAGICAL DEPTH SCENERY (BALLOONS, WATERFALLS, SILHOUETTE BRIDGES, FAIRY VINES)
        // =====================================================================
        private const string MagicalDepthRootName = "MagicalDepth_Scenery";

        private static void BuildMagicalDepthScenery(DreamyMoodPreset preset)
        {
            GameObject old = GameObject.Find(MagicalDepthRootName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(MagicalDepthRootName);

            Material bulbMat = CreateOrUpdateSolidGlowMat("Mat_Magical_FairyBulb",
                preset == DreamyMoodPreset.StarryNight ? new Color(1.4f, 2.8f, 2.5f, 1f) : new Color(3.4f, 2.35f, 0.80f, 1f));
            Material warmWinMat = CreateOrUpdateSolidGlowMat("Mat_Magical_WarmWindow",
                new Color(3.6f, 2.4f, 0.72f, 1f));
            Material vineMat = CreateOrUpdateSimpleLitMat("Mat_Magical_VineGreen", new Color(0.16f, 0.42f, 0.18f, 1f), 0.18f);
            Material basketMat = CreateOrUpdateSimpleLitMat("Mat_Magical_CardboardBasket", new Color(0.48f, 0.31f, 0.18f, 1f), 0.15f);
            Material[] balloonPalette =
            {
                CreateOrUpdateSimpleLitMat("Mat_Magical_BalloonCoral", new Color(0.88f, 0.34f, 0.40f, 1f), 0.12f),
                CreateOrUpdateSimpleLitMat("Mat_Magical_BalloonGold",  new Color(0.92f, 0.68f, 0.24f, 1f), 0.12f),
                CreateOrUpdateSimpleLitMat("Mat_Magical_BalloonTeal",  new Color(0.24f, 0.66f, 0.68f, 1f), 0.12f),
                CreateOrUpdateSimpleLitMat("Mat_Magical_BalloonPlum",  new Color(0.56f, 0.34f, 0.68f, 1f), 0.12f),
            };
            Material cloudBankMat = CreateOrUpdateSimpleLitMat("Mat_Magical_HorizonCloud",
                preset == DreamyMoodPreset.StarryNight ? new Color(0.36f, 0.44f, 0.70f, 1f) : new Color(0.95f, 0.74f, 0.80f, 1f), 0.08f);

            // A. Multi-Depth Distant Silhouette Floating Islands + Twin Bridges + Warm Glowing Lights
            var skylineSpans = new (string prefabPath, Vector3 pos, float rotY, float scale, bool addWindowLights)[]
            {
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_03_TwinLightBridges.prefab",    new Vector3(-115f,  26f, 225f),  22f, 1.45f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_03_TwinLightBridges.prefab",    new Vector3( 125f,  34f, 285f), -28f, 1.50f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_03_TwinLightBridges.prefab",    new Vector3( -95f,  58f, 445f),  12f, 1.65f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_04_TempleAcropolis.prefab",      new Vector3(-118f,  18f, 175f),  24f, 1.35f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_06_CascadeWaterfallSteps.prefab",new Vector3( 116f,  12f, 185f), -32f, 1.45f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_05_CitadelSpires.prefab",        new Vector3(-165f,  46f, 305f),  15f, 1.65f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_07_LuminousSkyNexus.prefab",     new Vector3( 175f,  52f, 355f), -18f, 1.60f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_09_JungleOutpostTrail.prefab",   new Vector3( 108f,  44f, 465f), -40f, 1.40f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_04_TempleAcropolis.prefab",      new Vector3( 195f,  72f, 525f), -45f, 1.85f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_05_CitadelSpires.prefab",        new Vector3(-185f,  78f, 545f),  28f, 1.90f, true),
                ("Assets/TearawayJungleKit/Prefabs/07_Combined_Islands/ComboIsland_10_GrandSkySanctuary.prefab",    new Vector3(  18f,  84f, 685f),   8f, 2.10f, true),
                ("Assets/TearawayJungleKit/Prefabs/01_Islands/J_Island_Hero_L.prefab",                              new Vector3( -92f,  -4f, 115f),  12f, 1.50f, false),
                ("Assets/TearawayJungleKit/Prefabs/01_Islands/J_Island_Tiered_M.prefab",                            new Vector3(  96f,  -2f, 128f), -25f, 1.55f, false),
                ("Assets/TearawayJungleKit/Prefabs/01_Islands/J_Island_Spire_Tall.prefab",                          new Vector3( 142f,  36f, 265f),  60f, 1.90f, false),
                ("Assets/TearawayJungleKit/Prefabs/01_Islands/J_Island_Spire_Tall.prefab",                          new Vector3(-148f,  42f, 425f), -40f, 2.10f, false),
            };

            GameObject backdropGroup = new GameObject("Distant_Silhouette_Islands");
            backdropGroup.transform.SetParent(root.transform, false);
            for (int i = 0; i < skylineSpans.Length; i++)
            {
                var def = skylineSpans[i];
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(def.prefabPath);
                if (pf == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pf, backdropGroup.transform);
                inst.name = $"SkyDepth_Island_{i + 1}";
                inst.transform.position = def.pos;
                inst.transform.rotation = Quaternion.Euler(0f, def.rotY, 0f);
                inst.transform.localScale = Vector3.one * def.scale;
                StripAllColliders(inst);

                if (def.addWindowLights)
                {
                    AddDistantGlowingBeacons(inst.transform, def.pos, warmWinMat);
                }
            }

            // B. Cascading Waterfalls anchored cleanly to rocky island lips spilling down into the Cloud Sea
            GameObject wfWidePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/Prefabs/05_Water_And_Bridges/J_Water_Waterfall_Wide.prefab");
            GameObject wfTallPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/Prefabs/05_Water_And_Bridges/J_Water_Waterfall_Tall.prefab");
            GameObject shelfPf  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/Prefabs/01_Islands/J_Island_Hero_L.prefab");
            var waterfalls = new (bool wide, Vector3 wfPos, float rotY, Vector3 wfScale, Vector3 anchorCliffOffset)[]
            {
                (true,  new Vector3(  48f, -18f,  66f),  180f, new Vector3(4.0f,  9.5f, 4.0f), new Vector3( 4.0f, 17.8f,  2.5f)),
                (false, new Vector3( -64f, -19f, 148f),   90f, new Vector3(3.6f, 11.0f, 3.6f), new Vector3(-3.5f, 18.2f,  0.0f)),
                (true,  new Vector3(  68f,  -4f, 315f),  -90f, new Vector3(4.5f, 12.5f, 4.5f), new Vector3( 3.8f, 19.5f,  0.0f)),
                (false, new Vector3( -78f,   6f, 434f),   90f, new Vector3(4.2f, 12.5f, 4.2f), new Vector3(-4.0f, 20.0f,  0.0f)),
                (true,  new Vector3(-114f,   4f, 178f),   30f, new Vector3(5.8f, 14.0f, 5.8f), Vector3.zero),
                (true,  new Vector3( 116f,  -2f, 190f),  -40f, new Vector3(6.2f, 15.0f, 6.2f), Vector3.zero),
            };
            GameObject wfGroup = new GameObject("Magical_Waterfalls");
            wfGroup.transform.SetParent(root.transform, false);
            for (int i = 0; i < waterfalls.Length; i++)
            {
                var wf = waterfalls[i];
                GameObject pf = wf.wide ? wfWidePf : wfTallPf;
                if (pf == null) continue;
                GameObject wInst = (GameObject)PrefabUtility.InstantiatePrefab(pf, wfGroup.transform);
                wInst.name = $"Magical_Waterfall_{i + 1}";
                wInst.transform.position = wf.wfPos;
                wInst.transform.rotation = Quaternion.Euler(0f, wf.rotY, 0f);
                wInst.transform.localScale = wf.wfScale;
                StripAllColliders(wInst);

                if (wf.anchorCliffOffset != Vector3.zero && shelfPf != null)
                {
                    GameObject shelf = (GameObject)PrefabUtility.InstantiatePrefab(shelfPf, wfGroup.transform);
                    shelf.name = $"Waterfall_CliffIsland_{i + 1}";
                    shelf.transform.position = wf.wfPos + wf.anchorCliffOffset;
                    shelf.transform.rotation = Quaternion.Euler(0f, wf.rotY + 25f, 0f);
                    shelf.transform.localScale = Vector3.one * 0.95f;
                    StripAllColliders(shelf);
                }

                // Luminous billowing splash cloud mist at each waterfall base
                EnsureCumulusCloudTextures(out Texture2D splashMask, out Texture2D splashNorm);
                Material splashMat = CreateOrUpdateMistMat(preset, splashMask, splashNorm);
                CreateCloudMistCluster($"WaterfallSplash_{i + 1}", wfGroup.transform,
                    wf.wfPos + new Vector3(0f, -12f, 0f), new Vector3(14f, 6f, 14f),
                    splashMat, preset, 14f, 24f, 1.05f);
            }

            // C. Horizon Stylized Origami Cloud Banks (Tinted Sunset Pastel for Parallax Depth)
            GameObject cloudModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_OrigamiCloud.fbx");
            if (cloudModel != null)
            {
                var clouds = new (Vector3 pos, float rotY, Vector3 scale)[]
                {
                    (new Vector3(-145f, 12f, 130f),  25f, new Vector3(14f,  8f, 12f)),
                    (new Vector3( 155f, 16f, 160f), -35f, new Vector3(16f,  9f, 13f)),
                    (new Vector3(-190f, 34f, 290f),  15f, new Vector3(20f, 11f, 15f)),
                    (new Vector3( 205f, 38f, 330f), -20f, new Vector3(22f, 12f, 16f)),
                    (new Vector3( -70f, 68f, 495f),  40f, new Vector3(18f, 10f, 14f)),
                    (new Vector3( 115f, 74f, 540f), -15f, new Vector3(24f, 13f, 18f)),
                    (new Vector3(   0f, 64f, 710f),   5f, new Vector3(28f, 14f, 20f)),
                };
                GameObject cGroup = new GameObject("Horizon_Cloud_Banks");
                cGroup.transform.SetParent(root.transform, false);
                for (int i = 0; i < clouds.Length; i++)
                {
                    GameObject cInst = (GameObject)PrefabUtility.InstantiatePrefab(cloudModel, cGroup.transform);
                    cInst.name = $"HorizonCloudBank_{i + 1}";
                    cInst.transform.position = clouds[i].pos;
                    cInst.transform.rotation = Quaternion.Euler(0f, clouds[i].rotY, 0f);
                    cInst.transform.localScale = clouds[i].scale;
                    StripAllColliders(cInst);
                    foreach (var mr in cInst.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.sharedMaterial = cloudBankMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
            }

            // D. 6 Drifting Paper-Craft Hot Air Balloons in the Sunset Horizon
            GameObject balloonGroup = new GameObject("Paper_HotAirBalloons");
            balloonGroup.transform.SetParent(root.transform, false);
            var balloonDefs = new (Vector3 pos, float scale, int palIdx, float phase)[]
            {
                (new Vector3(-78f,  42f, 165f), 2.4f, 0, 0.2f),
                (new Vector3( 88f,  48f, 215f), 2.8f, 1, 1.7f),
                (new Vector3(-115f, 64f, 345f), 3.4f, 2, 3.1f),
                (new Vector3( 125f, 70f, 415f), 3.2f, 3, 4.4f),
                (new Vector3( -58f, 82f, 525f), 3.8f, 0, 2.5f),
                (new Vector3(  95f, 90f, 610f), 4.2f, 1, 5.2f),
            };
            for (int i = 0; i < balloonDefs.Length; i++)
            {
                var bd = balloonDefs[i];
                CreatePaperHotAirBalloon($"PaperHotAirBalloon_{i + 1}", balloonGroup.transform,
                    bd.pos, bd.scale, balloonPalette[bd.palIdx % balloonPalette.Length], basketMat, bulbMat, bd.phase);
            }

            // E. Foreground Fairy-Light Vines on ReunionGate_Section & Puzzle Stage Gates (0 Colliders)
            GameObject fairyGroup = new GameObject("FairyLight_Vines");
            fairyGroup.transform.SetParent(root.transform, false);

            GameObject rg = GameObject.Find("ReunionGate_Section");
            if (rg != null)
            {
                // Cave-side face & Meadow-side face of ArchBeam_Top framing Crystal_Poly & Crystal_Olly cleanly above sightline
                BuildFairyLightGarland("Reunion_Garland_Front", fairyGroup.transform,
                    new Vector3(-35.2f, 5.65f, -4.85f), new Vector3(-14.8f, 5.65f, -4.85f), 14, 0.36f, vineMat, bulbMat);
                BuildFairyLightGarland("Reunion_Garland_Back", fairyGroup.transform,
                    new Vector3(-35.2f, 5.65f, -2.15f), new Vector3(-14.8f, 5.65f, -2.15f), 14, 0.36f, vineMat, bulbMat);
            }

            // Add glowing fairy-light garlands across main PhaseGates / Stage Thresholds
            int gateIdx = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (go == null) continue;
                if (go.name == "PhaseGate" || go.name.StartsWith("PhaseGate_"))
                {
                    Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length == 0) continue;
                    Bounds b = rends[0].bounds;
                    for (int k = 1; k < rends.Length; k++) b.Encapsulate(rends[k].bounds);
                    Vector3 leftEnd  = new Vector3(b.min.x + 0.4f, b.max.y - 0.35f, b.center.z - 0.7f);
                    Vector3 rightEnd = new Vector3(b.max.x - 0.4f, b.max.y - 0.35f, b.center.z - 0.7f);
                    BuildFairyLightGarland($"Garland_{go.transform.root.name}_{++gateIdx}",
                        fairyGroup.transform, leftEnd, rightEnd, 10, 0.48f, vineMat, bulbMat);
                }
            }

            EditorUtility.SetDirty(root);
        }

        private static void StripAllColliders(GameObject go)
        {
            if (go == null) return;
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
            {
                if (col != null) Object.DestroyImmediate(col);
            }
        }

        private static void AddDistantGlowingBeacons(Transform parent, Vector3 anchor, Material glowMat)
        {
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f + anchor.x * 0.1f;
                Vector3 localPos = new Vector3(Mathf.Cos(ang) * 2.4f, 1.4f + (i % 2) * 0.8f, Mathf.Sin(ang) * 2.4f);
                GameObject win = GameObject.CreatePrimitive(PrimitiveType.Cube);
                win.name = $"GlowingWindowBeacon_{i + 1}";
                StripAllColliders(win);
                win.transform.SetParent(parent, false);
                win.transform.localPosition = localPos;
                win.transform.localScale = new Vector3(0.36f, 0.48f, 0.36f);
                var mr = win.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = glowMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }
        }

        private static void CreatePaperHotAirBalloon(
            string name, Transform parent, Vector3 pos, float scale,
            Material envelopeMat, Material basketMat, Material burnerMat, float phase)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;

            // Main low-poly paper balloon dome
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "Envelope_Dome";
            StripAllColliders(dome);
            dome.transform.SetParent(root.transform, false);
            dome.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            dome.transform.localScale = new Vector3(2.2f, 2.5f, 2.2f);
            var mrD = dome.GetComponent<MeshRenderer>();
            if (mrD != null) { mrD.sharedMaterial = envelopeMat; mrD.shadowCastingMode = ShadowCastingMode.Off; }

            // Lower collar cone
            GameObject skirt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            skirt.name = "Envelope_Skirt";
            StripAllColliders(skirt);
            skirt.transform.SetParent(root.transform, false);
            skirt.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            skirt.transform.localScale = new Vector3(0.95f, 0.35f, 0.95f);
            var mrS = skirt.GetComponent<MeshRenderer>();
            if (mrS != null) { mrS.sharedMaterial = envelopeMat; mrS.shadowCastingMode = ShadowCastingMode.Off; }

            // Warm glowing burner core between basket & envelope (catches HDR Bloom!)
            GameObject burner = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            burner.name = "Burner_Glow";
            StripAllColliders(burner);
            burner.transform.SetParent(root.transform, false);
            burner.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            burner.transform.localScale = Vector3.one * 0.34f;
            var mrBu = burner.GetComponent<MeshRenderer>();
            if (mrBu != null) { mrBu.sharedMaterial = burnerMat; mrBu.shadowCastingMode = ShadowCastingMode.Off; mrBu.receiveShadows = false; }

            // Cardboard Basket
            GameObject basket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basket.name = "Cardboard_Basket";
            StripAllColliders(basket);
            basket.transform.SetParent(root.transform, false);
            basket.transform.localPosition = new Vector3(0f, -0.82f, 0f);
            basket.transform.localScale = new Vector3(0.62f, 0.48f, 0.62f);
            var mrBa = basket.GetComponent<MeshRenderer>();
            if (mrBa != null) { mrBa.sharedMaterial = basketMat; mrBa.shadowCastingMode = ShadowCastingMode.Off; }

            var drift = root.AddComponent<Chapter1.AdventureObstacles.FloatingAtmosphereDrift>();
            drift.Configure(1.25f, 0.38f, 3.2f, 0.30f, phase);
        }

        private static void BuildFairyLightGarland(
            string name, Transform parent, Vector3 startPos, Vector3 endPos,
            int bulbCount, float sagDepth, Material vineMat, Material bulbMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = (startPos + endPos) * 0.5f;

            Vector3 prevPt = startPos;
            for (int i = 0; i <= bulbCount; i++)
            {
                float t = i / (float)bulbCount;
                float catenarySag = Mathf.Sin(t * Mathf.PI) * sagDepth;
                Vector3 pt = Vector3.Lerp(startPos, endPos, t) - new Vector3(0f, catenarySag, 0f);

                if (i > 0)
                {
                    Vector3 segMid = (prevPt + pt) * 0.5f;
                    float segLen = Vector3.Distance(prevPt, pt);
                    GameObject cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    cord.name = $"VineCord_{i}";
                    StripAllColliders(cord);
                    cord.transform.SetParent(root.transform, false);
                    cord.transform.position = segMid;
                    cord.transform.up = (pt - prevPt).normalized;
                    cord.transform.localScale = new Vector3(0.055f, segLen * 0.52f, 0.055f);
                    var mrC = cord.GetComponent<MeshRenderer>();
                    if (mrC != null) { mrC.sharedMaterial = vineMat; mrC.shadowCastingMode = ShadowCastingMode.Off; }
                }

                if (i > 0 && i < bulbCount)
                {
                    GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.name = $"FairyBulb_{i}";
                    StripAllColliders(bulb);
                    bulb.transform.SetParent(root.transform, false);
                    bulb.transform.position = pt - new Vector3(0f, 0.08f, 0f);
                    bulb.transform.localScale = Vector3.one * ((i % 2 == 0) ? 0.16f : 0.12f);
                    var mrB = bulb.GetComponent<MeshRenderer>();
                    if (mrB != null) { mrB.sharedMaterial = bulbMat; mrB.shadowCastingMode = ShadowCastingMode.Off; mrB.receiveShadows = false; }
                }
                prevPt = pt;
            }
        }

        private static Material CreateOrUpdateSolidGlowMat(string matName, Color hdrColor)
        {
            string path = $"{AtmosphereMatDir}/{matName}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = matName;
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdrColor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", hdrColor);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateOrUpdateSimpleLitMat(string matName, Color baseCol, float smoothness)
        {
            string path = $"{AtmosphereMatDir}/{matName}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = matName;
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
