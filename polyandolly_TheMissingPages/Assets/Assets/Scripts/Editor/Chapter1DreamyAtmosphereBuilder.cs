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

            // 3. Configure URP Global Post-Processing Volume + Scene Cameras (ClearFlags = Skybox)
            VolumeProfile profile = EnsureDreamyVolumeProfile(preset);
            SetupGlobalVolumeInScene(profile);
            ConfigureSceneCamerasForDreamySkybox();

            // 4. Add Dreamy Starlight Fireflies, Below-Island Mist Clouds & Soft Cave Fill Lights (0% collision)
            BuildDreamyAtmosphereFX(preset);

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
                    return new Vector3(31f, 304f, 0f);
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
                else // SunsetTwilight (Gabungan Ref 1 + Ref 2 + Ref 3)
                {
                    mat.SetColor("_ZenithColor", new Color(0.10f, 0.12f, 0.32f));
                    mat.SetColor("_MidSkyColor", new Color(0.45f, 0.33f, 0.60f));
                    mat.SetColor("_HorizonUpperColor", new Color(0.92f, 0.54f, 0.66f));
                    mat.SetColor("_HorizonColor", new Color(1.0f, 0.76f, 0.54f));
                    mat.SetColor("_NadirColor", new Color(0.24f, 0.25f, 0.48f));
                    mat.SetColor("_SunColor", new Color(1.0f, 0.88f, 0.68f));
                    mat.SetColor("_CloudTint", new Color(0.78f, 0.62f, 0.86f));
                    mat.SetFloat("_StarIntensity", 1.48f);
                    mat.SetFloat("_SunHaloIntensity", 1.05f);
                    mat.SetFloat("_CloudOpacity", 0.54f);
                }

                mat.SetVector("_SunDirection", new Vector4(sunDirToSky.x, sunDirToSky.y, sunDirToSky.z, 0f));
                mat.SetFloat("_SunSize", 0.038f);
                mat.SetFloat("_HorizonGlowWidth", 0.28f);
                mat.SetFloat("_StarDensity", 85f);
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
                    l.color = new Color(1.0f, 0.85f, 0.68f);
                    l.intensity = 1.24f;
                    l.shadowStrength = 0.42f;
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
                RenderSettings.ambientSkyColor = new Color(0.56f, 0.56f, 0.88f);
                RenderSettings.ambientEquatorColor = new Color(0.88f, 0.64f, 0.74f);
                RenderSettings.ambientGroundColor = new Color(0.34f, 0.28f, 0.54f);
                RenderSettings.fogColor = new Color(0.62f, 0.48f, 0.70f);
                RenderSettings.fogDensity = 0.0021f;
            }
        }

        private static void TuneTearawayIslandMaterials(DreamyMoodPreset preset)
        {
            Color shadowTint = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.32f, 0.44f, 0.82f, 1f)
                : (preset == DreamyMoodPreset.PastelDawn ? new Color(0.56f, 0.48f, 0.80f, 1f) : new Color(0.48f, 0.42f, 0.80f, 1f));
            Color edgeColor = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.64f, 0.94f, 1.0f, 1f)
                : new Color(1.0f, 0.90f, 0.72f, 1f);

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/TearawayJungleKit/Materials" });
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) continue;

                if (m.HasProperty("_ShadowTint")) m.SetColor("_ShadowTint", shadowTint);
                if (m.HasProperty("_ShadowTintStrength")) m.SetFloat("_ShadowTintStrength", 0.42f);
                if (m.HasProperty("_EdgeColor")) m.SetColor("_EdgeColor", edgeColor);
                if (m.HasProperty("_EdgeStrength")) m.SetFloat("_EdgeStrength", 0.34f);
                if (m.HasProperty("_Translucency"))
                {
                    bool isFoliage = m.name.Contains("Leaf") || m.name.Contains("Grass");
                    m.SetFloat("_Translucency", isFoliage ? 0.50f : 0.28f);
                }
                EditorUtility.SetDirty(m);
            }
        }

        private static VolumeProfile EnsureDreamyVolumeProfile(DreamyMoodPreset preset)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemapping)) tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.86f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = preset == DreamyMoodPreset.StarryNight ? 1.18f : 1.05f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.78f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;
            bloom.tint.overrideState = true;
            bloom.tint.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.84f, 0.96f, 1.0f)
                : new Color(1.0f, 0.92f, 0.96f);

            if (!profile.TryGet<SplitToning>(out var split)) split = profile.Add<SplitToning>(true);
            split.active = true;
            split.shadows.overrideState = true;
            split.shadows.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.28f, 0.38f, 0.72f)
                : new Color(0.48f, 0.44f, 0.78f);
            split.highlights.overrideState = true;
            split.highlights.value = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.75f, 0.96f, 1.0f)
                : new Color(1.0f, 0.90f, 0.74f);
            split.balance.overrideState = true;
            split.balance.value = -4f;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = preset == DreamyMoodPreset.StarryNight ? 0.20f : 0.16f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 5f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 15f;

            if (!profile.TryGet<Vignette>(out var vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.20f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.48f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.11f, 0.09f, 0.24f);

            EditorUtility.SetDirty(profile);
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

            // 2. Soft Billowing Cloud-Sea Mist Beds below islands + Edge-Hugging Valley Mist Wisps between island gaps
            Texture2D cloudTex = EnsureSoftParticleTexture("Tex_Dreamy_CloudPuff.png", 128, starShape: false);
            Material mistMat = CreateOrUpdateMistMat(preset, cloudTex);
            Vector3[] cloudBeds =
            {
                new Vector3(-20f, -26f, 20f),
                new Vector3(20f, -28f, 145f),
                new Vector3(-10f, -22f, 280f),
                new Vector3(-10f, -15f, 420f),
                new Vector3(-10f, -2f, 550f),
            };
            for (int i = 0; i < cloudBeds.Length; i++)
            {
                CreateCloudMistCluster($"DreamyCloudMist_{i + 1}", root.transform, cloudBeds[i], new Vector3(135f, 8f, 135f), mistMat, preset, 22f, 38f, 1.0f);
            }

            Vector3[] valleyWisps =
            {
                new Vector3(-2f,  -1.5f, 48f),  // Gap Z1 -> Stage 1
                new Vector3(24f,  -1.5f, 118f), // Gap Stage 1 -> Z2
                new Vector3(-26f,  5.5f, 196f), // Gap Z2 -> Stage 2
                new Vector3(-16f, 12.0f, 256f), // Gap Stage 2 -> Z3
                new Vector3(28f,  21.0f, 336f), // Gap Z3 -> Stage 3
                new Vector3(20f,  24.5f, 405f), // Gap Stage 3 -> Z4
                new Vector3(-22f, 33.5f, 466f), // Gap Z4 -> Stage 4
                new Vector3(-34f, 39.5f, 526f), // Gap Stage 4 -> Z5
            };
            for (int i = 0; i < valleyWisps.Length; i++)
            {
                CreateCloudMistCluster($"DreamyValleyWisp_{i + 1}", root.transform, valleyWisps[i], new Vector3(28f, 4.5f, 24f), mistMat, preset, 13f, 22f, 0.52f);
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
            main.maxParticles = 95;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.20f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.58f);
            main.startColor = preset == DreamyMoodPreset.StarryNight
                ? new ParticleSystem.MinMaxGradient(new Color(0.55f, 1.0f, 0.85f, 0.95f), new Color(1.0f, 0.96f, 0.50f, 0.98f))
                : new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.90f, 0.48f, 0.95f), new Color(0.62f, 0.98f, 0.92f, 0.90f));

            var emission = ps.emission;
            emission.rateOverTime = 16f;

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
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14.0f, 22.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = preset == DreamyMoodPreset.StarryNight
                ? new ParticleSystem.MinMaxGradient(new Color(0.46f, 0.56f, 0.88f, 0.16f * alphaScale), new Color(0.64f, 0.72f, 0.96f, 0.12f * alphaScale))
                : new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.76f, 0.88f, 0.18f * alphaScale), new Color(0.98f, 0.84f, 0.78f, 0.14f * alphaScale));

            var emission = ps.emission;
            emission.rateOverTime = 1.6f;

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

        private static Material CreateOrUpdateMistMat(DreamyMoodPreset preset, Texture2D cloudTex)
        {
            string path = AtmosphereMatDir + "/Mat_Dreamy_MistCloud.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null)
            {
                m = new Material(sh);
                m.name = "Mat_Dreamy_MistCloud";
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            Color col = preset == DreamyMoodPreset.StarryNight
                ? new Color(0.55f, 0.65f, 0.92f, 0.35f)
                : (preset == DreamyMoodPreset.PastelDawn ? new Color(0.96f, 0.86f, 0.92f, 0.36f) : new Color(0.88f, 0.72f, 0.84f, 0.34f));

            if (cloudTex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", cloudTex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", cloudTex);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // Transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f); // Alpha blend
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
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
