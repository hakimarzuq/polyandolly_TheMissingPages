#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Palet material & atmosfer golden-hour Arid Canyon & Desert Ruins (Tearaway Unfolded Style)
    /// untuk SC_Chapter3-Revisi.unity.
    /// </summary>
    public static class Chapter3CanyonAtmosphereBuilder
    {
        public const string MatDir = "Assets/TearawayCanyonKit/Materials";

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/1. Apply Sunset Atmosphere & Materials", priority = 10)]
        public static void ApplyAtmosphereMenu()
        {
            BuildCanyonMaterialPalette();
            ApplyLightingAndFog();
        }

        public static Dictionary<string, Material> BuildCanyonMaterialPalette()
        {
            EnsureFolder(MatDir);
            var dict = new Dictionary<string, Material>
            {
                ["Mat_Ch3_SandstoneLight"] = EnsureMat("Mat_Ch3_SandstoneLight", new Color(0.87f, 0.61f, 0.34f, 1f), 0.14f),
                ["Mat_Ch3_SandstoneMid"] = EnsureMat("Mat_Ch3_SandstoneMid", new Color(0.79f, 0.43f, 0.27f, 1f), 0.14f),
                ["Mat_Ch3_Terracotta"] = EnsureMat("Mat_Ch3_Terracotta", new Color(0.68f, 0.31f, 0.20f, 1f), 0.12f),
                ["Mat_Ch3_TerracottaDark"] = EnsureMat("Mat_Ch3_TerracottaDark", new Color(0.35f, 0.23f, 0.28f, 1f), 0.10f),
                ["Mat_Ch3_SandFlap"] = EnsureMat("Mat_Ch3_SandFlap", new Color(0.93f, 0.72f, 0.44f, 1f), 0.18f),
                ["Mat_Ch3_SnowMelt"] = EnsureMat("Mat_Ch3_SnowMelt", new Color(0.90f, 0.93f, 0.98f, 1f), 0.20f),
                ["Mat_Ch3_MossStone"] = EnsureMat("Mat_Ch3_MossStone", new Color(0.38f, 0.48f, 0.40f, 1f), 0.14f),
                ["Mat_Ch3_PineGreen"] = EnsureMat("Mat_Ch3_PineGreen", new Color(0.20f, 0.39f, 0.30f, 1f), 0.16f),
                ["Mat_Ch3_CactusGreen"] = EnsureMat("Mat_Ch3_CactusGreen", new Color(0.26f, 0.56f, 0.33f, 1f), 0.18f),
                ["Mat_Ch3_AcaciaOlive"] = EnsureMat("Mat_Ch3_AcaciaOlive", new Color(0.44f, 0.52f, 0.24f, 1f), 0.14f),
                ["Mat_Ch3_DesertGoldLeaf"] = EnsureMat("Mat_Ch3_DesertGoldLeaf", new Color(0.78f, 0.60f, 0.24f, 1f), 0.16f),
                ["Mat_Ch3_CedarWood"] = EnsureMat("Mat_Ch3_CedarWood", new Color(0.48f, 0.26f, 0.16f, 1f), 0.16f),
                ["Mat_Ch3_CrimsonCloth"] = EnsureMat("Mat_Ch3_CrimsonCloth", new Color(0.86f, 0.22f, 0.19f, 1f), 0.25f),
                ["Mat_Ch3_ChevronGold"] = EnsureMat("Mat_Ch3_ChevronGold", new Color(0.98f, 0.75f, 0.22f, 1f), 0.35f, emission: new Color(0.35f, 0.24f, 0.04f)),
                ["Mat_Ch3_ClothCream"] = EnsureMat("Mat_Ch3_ClothCream", new Color(0.94f, 0.89f, 0.78f, 1f), 0.18f),
                ["Mat_Ch3_OasisCyan"] = EnsureTransparentMat("Mat_Ch3_OasisCyan", new Color(0.14f, 0.71f, 0.69f, 0.84f), 0.78f),
                ["Mat_Ch3_AmberGlow"] = EnsureMat("Mat_Ch3_AmberGlow", new Color(1.00f, 0.68f, 0.18f, 1f), 0.55f, emission: new Color(1.6f, 0.95f, 0.22f)),
                ["Mat_Ch3_SaffronWind"] = EnsureMat("Mat_Ch3_SaffronWind", new Color(0.98f, 0.64f, 0.24f, 1f), 0.40f, emission: new Color(0.95f, 0.52f, 0.16f)),
                ["Mat_Ch3_MesaFar"] = EnsureMat("Mat_Ch3_MesaFar", new Color(0.58f, 0.34f, 0.38f, 1f), 0.08f),
                ["Mat_Ch3_CoinGold"] = EnsureMat("Mat_Ch3_CoinGold", new Color(1.00f, 0.84f, 0.24f, 1f), 0.65f, metallic: 0.7f, emission: new Color(0.65f, 0.48f, 0.08f)),
            };
            AssetDatabase.SaveAssets();
            return dict;
        }

        public static readonly Vector3 CinematicSunSkyDir = new Vector3(0.58f, 0.23f, 0.78f).normalized;

        public static void ApplyLightingAndFog()
        {
            // Ambient luminous golden afternoon sky + airy dusty-mauve shadow bounce (referensi pastel-gold terang!)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(1.00f, 0.86f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.86f, 0.68f, 0.60f);
            RenderSettings.ambientGroundColor = new Color(0.50f, 0.41f, 0.48f);

            // Aerial perspective fog golden cream lembut agar siluet dune faceted & tebing jauh tetap hidup!
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.95f, 0.78f, 0.58f);
            RenderSettings.fogDensity = 0.00145f;

            // Skybox golden-hour sinematik (selaras 1:1 dengan sudut matahari Directional Light!)
            var sky = EnsureDesertCanyonSkybox();
            if (sky != null)
            {
                RenderSettings.skybox = sky;
            }

            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Light dir = null;
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional && l.name == "Directional Light") { dir = l; break; }
            }
            if (dir == null)
            {
                var lgo = new GameObject("Directional Light");
                dir = lgo.AddComponent<Light>();
                dir.type = LightType.Directional;
            }
            // Sun sits at +CinematicSunSkyDir (front-right over canyon ridge); light shines toward -CinematicSunSkyDir
            dir.color = new Color(1.00f, 0.88f, 0.68f);
            dir.intensity = 2.05f;
            dir.shadows = LightShadows.Soft;
            dir.shadowStrength = 0.58f;
            dir.transform.rotation = Quaternion.LookRotation(-CinematicSunSkyDir, Vector3.up);

            // Cool lavender-slate rim fill light mengangkat sisi teduh tebing, jembatan & portal!
            var oldRim = GameObject.Find("Ch3_RimFillLight");
            if (oldRim != null) Object.DestroyImmediate(oldRim);
            var rimGo = new GameObject("Ch3_RimFillLight");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.76f, 0.72f, 0.92f);
            rim.intensity = 0.88f;
            rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(22f, 132f, 0f);

            // Global URP Post-Processing Volume khusus Chapter 3 (ACES, Bloom, SplitToning, Contrast, Vignette!)
            EnsureCinematicVolume();

            // Camera farClipPlane luas agar dinding ngarai & pegunungan jauh terbaca utuh
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1800f);
                if (sky != null) cam.clearFlags = CameraClearFlags.Skybox;
                else if (cam.clearFlags == CameraClearFlags.SolidColor)
                    cam.backgroundColor = new Color(0.84f, 0.62f, 0.46f);
            }
        }

        public static Volume EnsureCinematicVolume()
        {
            string profDir = "Assets/TearawayCanyonKit/Profiles";
            EnsureFolder(profDir);
            string profPath = $"{profDir}/Ch3_Cinematic_VolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }

            T GetOrAdd<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                {
                    comp = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                comp.active = true;
                return comp;
            }

            var tone = GetOrAdd<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = GetOrAdd<Bloom>();
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(0.68f);
            bloom.scatter.Override(0.80f);
            bloom.tint.Override(new Color(1.00f, 0.90f, 0.70f));

            var ca = GetOrAdd<ColorAdjustments>();
            ca.postExposure.Override(0.58f);
            ca.contrast.Override(6f);
            ca.saturation.Override(6f);

            var st = GetOrAdd<SplitToning>();
            st.shadows.Override(new Color(0.60f, 0.54f, 0.64f));
            st.highlights.Override(new Color(1.00f, 0.90f, 0.72f));
            st.balance.Override(20f);

            var vig = GetOrAdd<Vignette>();
            vig.intensity.Override(0.12f);
            vig.smoothness.Override(0.62f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var oldVol = GameObject.Find("Volume_Ch3_Cinematic");
            if (oldVol != null) Object.DestroyImmediate(oldVol);
            var volGo = new GameObject("Volume_Ch3_Cinematic");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.weight = 1.0f;
            vol.sharedProfile = profile;
            return vol;
        }

        public static Material EnsureDesertCanyonSkybox()
        {
            EnsureFolder(MatDir);
            string path = $"{MatDir}/Ch3_DesertCanyon_Skybox.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("PolyAndOlly/DreamyIslandSkybox");
            if (sh == null) return mat;
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            mat.SetColor("_ZenithColor", new Color(0.62f, 0.48f, 0.56f, 1f));
            mat.SetColor("_MidSkyColor", new Color(0.86f, 0.66f, 0.56f, 1f));
            mat.SetColor("_HorizonUpperColor", new Color(0.99f, 0.78f, 0.56f, 1f));
            mat.SetColor("_HorizonColor", new Color(1.00f, 0.90f, 0.66f, 1f));
            mat.SetColor("_NadirColor", new Color(0.66f, 0.48f, 0.42f, 1f));
            mat.SetColor("_SunColor", new Color(1.00f, 0.96f, 0.82f, 1f));
            mat.SetVector("_SunDirection", new Vector4(CinematicSunSkyDir.x, CinematicSunSkyDir.y, CinematicSunSkyDir.z, 0f));
            mat.SetFloat("_SunSize", 0.048f);
            mat.SetFloat("_SunHaloIntensity", 2.35f);
            mat.SetFloat("_HorizonGlowWidth", 0.42f);
            mat.SetFloat("_StarIntensity", 0.0f);
            mat.SetFloat("_StarDensity", 80f);
            mat.SetColor("_CloudTint", new Color(0.86f, 0.66f, 0.58f, 1f));
            mat.SetFloat("_CloudOpacity", 0.22f);
            mat.SetColor("_NebulaColor", new Color(0.98f, 0.76f, 0.52f, 1f));
            mat.SetFloat("_NebulaStrength", 0.14f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void RemapMaterials(GameObject root, Dictionary<string, Material> palette)
        {
            if (root == null || palette == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string clean = mats[i].name.Replace(" (Instance)", "");
                    if (palette.TryGetValue(clean, out var mapped) && mapped != null)
                    {
                        mats[i] = mapped;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static Material EnsureMat(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh); AssetDatabase.CreateAsset(mat, path);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureTransparentMat(string name, Color color, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh); AssetDatabase.CreateAsset(mat, path);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
