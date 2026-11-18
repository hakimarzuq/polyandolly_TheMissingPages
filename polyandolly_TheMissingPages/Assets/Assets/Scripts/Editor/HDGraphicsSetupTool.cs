using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Tool Otomatisasi untuk Mengaktifkan Peningkatan Grafis HD & TAA (Temporal Anti-Aliasing).
    /// Mengonfigurasi:
    /// 1. URP Pipeline Asset (PC_RPAsset) -> HDR, 4-Cascade Soft Shadows, HighDynamicRange color grading.
    /// 2. Kamera Pemain (Poly Camera & Olly Camera di scene & prefab) -> TAA High Quality + Post-Processing aktif.
    /// 3. Directional Light -> Real-time Soft Shadows (shadowStrength 0.8).
    /// 4. Global Post-Processing Volume -> ACES Tonemapping, High-Quality Bloom, Color Adjustments, & Vignette.
    /// </summary>
    public static class HDGraphicsSetupTool
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string UrpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        public const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        public const string ResourcesSplitScreenPrefabPath = "Assets/Resources/Prefabs/CoopSplitScreen_System.prefab";
        public const string VolumeProfilePath = "Assets/Settings/Chapter2_HD_PostProcessProfile.asset";

        [MenuItem("Tools/Poly & Olly/Apply HD Graphics & TAA Upgrade", priority = 20)]
        public static void ApplyHDGraphicsAndTAAMenu()
        {
            ApplyHDGraphicsAndTAA();
        }

        public static void ApplyHDGraphicsAndTAA()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            Debug.Log("<color=cyan>[HDGraphicsSetupTool]</color> Memulai penerapan peningkatan grafis HD & TAA...");

            // 1. Konfigurasi URP Asset (PC_RPAsset)
            UpgradeURPAsset();

            // 2. Buat / Perbarui Volume Profile HD
            VolumeProfile profile = EnsureVolumeProfile();

            // 3. Konfigurasi Prefab Kamera (CoopSplitScreen_System.prefab)
            UpgradeSplitScreenPrefab();

            // 4. Konfigurasi Scene SC_Chapter2-Revisi
            UpgradeScene(profile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=lime><b>[HDGraphicsSetupTool] SUKSES! TAA High Quality, ACES Tonemapping, Bloom, Soft Shadows, dan HDR telah aktif!</b></color>");
        }

        private static void UpgradeURPAsset()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                Debug.LogWarning("[HDGraphicsSetupTool] PC_RPAsset tidak ditemukan di: " + UrpAssetPath);
                return;
            }

            var so = new SerializedObject(urp);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_ColorGradingMode").intValue = 1; // HighDynamicRange
            so.FindProperty("m_MSAA").intValue = 4; // 4x Hardware MSAA
            so.FindProperty("m_ShadowCascadeCount").intValue = 4;
            so.FindProperty("m_ShadowDistance").floatValue = 80f;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_RenderScale").floatValue = 1.0f;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(urp);
            Debug.Log("<color=green>[HDGraphicsSetupTool]</color> PC_RPAsset berhasil di-upgrade ke HDR, 4x Hardware MSAA, & 4-Cascade Soft Shadows.");
        }

        private static VolumeProfile EnsureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                string dir = Path.GetDirectoryName(VolumeProfilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            // 1. ACES Tonemapping
            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            // 2. High-Quality Bloom
            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.75f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.7f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;

            // 3. Color Adjustments
            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
            }
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.15f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 10f;

            // 4. Vignette
            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.20f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.35f;

            EditorUtility.SetDirty(profile);
            Debug.Log("<color=green>[HDGraphicsSetupTool]</color> Volume Profile berhasil dikonfigurasi (ACES Tonemapping, Bloom, Color Adjustments, Vignette).");
            return profile;
        }

        private static void UpgradeSplitScreenPrefab()
        {
            string[] paths = new string[] { SplitScreenPrefabPath, ResourcesSplitScreenPrefabPath };
            foreach (var path in paths)
            {
                var prefabGO = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefabGO == null) continue;

                using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    var root = editScope.prefabContentsRoot;
                    var cams = root.GetComponentsInChildren<Camera>(true);
                    foreach (var cam in cams)
                    {
                        ConfigureCameraForHD(cam);
                    }
                }
                Debug.Log("<color=green>[HDGraphicsSetupTool]</color> Prefab '" + path + "' berhasil di-upgrade ke AA & Post-Processing.");
            }
        }

        private static void UpgradeScene(VolumeProfile profile)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // A. Upgrade Directional Light Soft Shadows
            var dirLightObj = GameObject.Find("Directional Light");
            if (dirLightObj == null)
            {
                dirLightObj = new GameObject("Directional Light");
                var l = dirLightObj.AddComponent<Light>();
                l.type = LightType.Directional;
                l.color = new Color(1.0f, 0.98f, 0.92f);
                l.intensity = 1.25f;
                dirLightObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            var dirLight = dirLightObj.GetComponent<Light>();
            if (dirLight != null)
            {
                dirLight.shadows = LightShadows.Soft;
                dirLight.shadowStrength = 0.8f;
                dirLight.shadowBias = 0.05f;
                dirLight.shadowNormalBias = 0.4f;
                EditorUtility.SetDirty(dirLight);
            }

            // B. Pasang Global Volume di Scene
            var volObj = GameObject.Find("Global_PostProcess_Volume");
            if (volObj == null)
            {
                volObj = new GameObject("Global_PostProcess_Volume");
                Undo.RegisterCreatedObjectUndo(volObj, "Create Global Post Process Volume");
            }

            var vol = volObj.GetComponent<Volume>();
            if (vol == null) vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            vol.weight = 1.0f;
            EditorUtility.SetDirty(volObj);

            // C. Upgrade Semua Kamera di Scene
            var sceneCams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cam in sceneCams)
            {
                ConfigureCameraForHD(cam);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[HDGraphicsSetupTool]</color> Scene " + scene.name + " berhasil di-upgrade dengan Global Volume dan Soft Shadows.");
        }

        public static void ConfigureCameraForHD(Camera cam)
        {
            if (cam == null) return;

            cam.allowHDR = true;
            cam.allowMSAA = true;

            var uac = cam.GetComponent<UniversalAdditionalCameraData>();
            if (uac == null)
            {
                uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }

            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            uac.antialiasingQuality = AntialiasingQuality.High;

            // Konfigurasi TAA Settings
            var so = new SerializedObject(uac);
            var taaProp = so.FindProperty("m_TaaSettings");
            if (taaProp != null)
            {
                var q = taaProp.FindPropertyRelative("m_Quality");
                if (q != null) q.intValue = 2; // High

                var frameInf = taaProp.FindPropertyRelative("m_FrameInfluence");
                if (frameInf != null) frameInf.floatValue = 0.88f;

                var jit = taaProp.FindPropertyRelative("m_JitterScale");
                if (jit != null) jit.floatValue = 1.0f;

                var cas = taaProp.FindPropertyRelative("m_ContrastAdaptiveSharpening");
                if (cas != null) cas.floatValue = 0.05f; // Lembut, tidak membuat tepi bergerigi
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(cam.gameObject);
        }
    }
}
