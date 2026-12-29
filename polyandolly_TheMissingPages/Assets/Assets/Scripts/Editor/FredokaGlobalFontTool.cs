using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace PolyAndOlly.EditorTools
{
    public static class FredokaGlobalFontTool
    {
        private const string FredokaDir = "Assets/Assets/Fonts/Fredoka";
        private const string TmpFontsDir = "Assets/TextMesh Pro/Resources/Fonts & Materials";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string LiberationSdfPath = TmpFontsDir + "/LiberationSans SDF.asset";
        private const string RobotoBoldSdfPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";

        public const string FredokaRegularSdfPath = TmpFontsDir + "/Fredoka SDF.asset";
        public const string FredokaSemiBoldSdfPath = TmpFontsDir + "/Fredoka-SemiBold SDF.asset";
        public const string FredokaBoldSdfPath = TmpFontsDir + "/Fredoka-Bold SDF.asset";

        private const string PrewarmChars =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
            " !\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~" +
            "²³×÷½¼¾°•–—±=<>";

        [MenuItem("Tools/Poly & Olly/Apply Fredoka In-Game Font (All UI & Scenes)", priority = 29)]
        public static string ApplyAll()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            TMP_FontAsset liberationSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationSdfPath);
            TMP_FontAsset robotoBoldSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoBoldSdfPath);

            TMP_FontAsset fredokaReg = CreateOrUpdateSdf(FredokaDir + "/Fredoka-Regular.ttf", FredokaRegularSdfPath, "Fredoka SDF", liberationSdf);
            TMP_FontAsset fredokaSemi = CreateOrUpdateSdf(FredokaDir + "/Fredoka-SemiBold.ttf", FredokaSemiBoldSdfPath, "Fredoka-SemiBold SDF", liberationSdf);
            TMP_FontAsset fredokaBold = CreateOrUpdateSdf(FredokaDir + "/Fredoka-Bold.ttf", FredokaBoldSdfPath, "Fredoka-Bold SDF", liberationSdf);

            if (fredokaReg == null || fredokaBold == null)
            {
                return "ERR: Failed to create Fredoka SDF assets. Verify TTF files exist in Assets/Assets/Fonts/Fredoka.";
            }

            // Link SemiBold [6] and Bold [7] weights so FontStyles.Bold uses true Fredoka-Bold SDF
            WireFontWeights(fredokaReg, fredokaSemi, fredokaBold);
            if (fredokaSemi != null) WireFontWeights(fredokaSemi, fredokaSemi, fredokaBold);

            // Update TMP Settings default font & fallback
            UpdateTmpSettings(fredokaReg, liberationSdf);

            // Sweep all prefabs and scenes under Assets/
            int prefabTextCount = UpdateAllPrefabs(fredokaReg, fredokaBold, liberationSdf, robotoBoldSdf);
            int sceneTextCount = UpdateAllScenes(fredokaReg, fredokaBold, liberationSdf, robotoBoldSdf);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string msg = $"OK: Fredoka SDF applied! Updated {prefabTextCount} prefab TMPs and {sceneTextCount} scene TMPs.";
            Debug.Log($"<color=green>[FredokaGlobalFontTool]</color> {msg}");
            return msg;
        }

        private static TMP_FontAsset CreateOrUpdateSdf(string ttfPath, string assetPath, string assetName, TMP_FontAsset fallback)
        {
            Font srcFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (srcFont == null)
            {
                Debug.LogError($"[FredokaGlobalFontTool] Missing TTF font at {ttfPath}");
                return null;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            TMP_FontAsset sdf = TMP_FontAsset.CreateFontAsset(
                srcFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (sdf == null) return null;

            sdf.name = assetName;
            if (sdf.atlasTexture != null) sdf.atlasTexture.name = assetName + " Atlas";
            if (sdf.material != null) sdf.material.name = assetName + " Material";

            if (fallback != null)
            {
                sdf.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            }

            AssetDatabase.CreateAsset(sdf, assetPath);
            if (sdf.atlasTexture != null && !AssetDatabase.IsSubAsset(sdf.atlasTexture))
            {
                AssetDatabase.AddObjectToAsset(sdf.atlasTexture, sdf);
            }
            if (sdf.material != null && !AssetDatabase.IsSubAsset(sdf.material))
            {
                AssetDatabase.AddObjectToAsset(sdf.material, sdf);
            }

            sdf.TryAddCharacters(PrewarmChars, out _);
            EditorUtility.SetDirty(sdf);
            return sdf;
        }

        private static void WireFontWeights(TMP_FontAsset target, TMP_FontAsset semiBold, TMP_FontAsset bold)
        {
            if (target == null || bold == null) return;
            var so = new SerializedObject(target);
            var tableProp = so.FindProperty("m_FontWeightTable");
            if (tableProp != null && tableProp.isArray)
            {
                if (tableProp.arraySize < 10) tableProp.arraySize = 10;
                if (semiBold != null)
                {
                    var elem6 = tableProp.GetArrayElementAtIndex(6);
                    elem6.FindPropertyRelative("regularTypeface").objectReferenceValue = semiBold;
                    elem6.FindPropertyRelative("italicTypeface").objectReferenceValue = semiBold;
                }
                var elem7 = tableProp.GetArrayElementAtIndex(7);
                elem7.FindPropertyRelative("regularTypeface").objectReferenceValue = bold;
                elem7.FindPropertyRelative("italicTypeface").objectReferenceValue = bold;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(target);
        }

        private static void UpdateTmpSettings(TMP_FontAsset defaultFont, TMP_FontAsset fallbackFont)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings == null) return;

            var so = new SerializedObject(settings);
            var defProp = so.FindProperty("m_defaultFontAsset");
            if (defProp != null) defProp.objectReferenceValue = defaultFont;

            var fbProp = so.FindProperty("m_fallbackFontAssets");
            if (fbProp != null && fallbackFont != null)
            {
                fbProp.ClearArray();
                fbProp.InsertArrayElementAtIndex(0);
                fbProp.GetArrayElementAtIndex(0).objectReferenceValue = fallbackFont;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static bool ShouldReplaceFont(TMP_FontAsset current, TMP_FontAsset liberationSdf, TMP_FontAsset robotoBoldSdf, out bool useBold)
        {
            useBold = false;
            if (current == null) return true;
            if (current == liberationSdf || current.name.StartsWith("LiberationSans", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (current == robotoBoldSdf || current.name.StartsWith("Roboto-Bold", StringComparison.OrdinalIgnoreCase))
            {
                useBold = true;
                return true;
            }
            return false;
        }

        private static int ApplyFontToHierarchy(GameObject root, TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset liberationSdf, TMP_FontAsset robotoBoldSdf)
        {
            int count = 0;
            foreach (var tmp in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (tmp == null) continue;
                if (!ShouldReplaceFont(tmp.font, liberationSdf, robotoBoldSdf, out bool useBold)) continue;

                TMP_FontAsset target = useBold ? bold : regular;
                tmp.font = target;
                if (target.material != null &&
                    (tmp.fontSharedMaterial == null ||
                     tmp.fontSharedMaterial.name.StartsWith("LiberationSans", StringComparison.OrdinalIgnoreCase) ||
                     tmp.fontSharedMaterial.name.StartsWith("Roboto-Bold", StringComparison.OrdinalIgnoreCase)))
                {
                    tmp.fontSharedMaterial = target.material;
                }
                EditorUtility.SetDirty(tmp);
                if (PrefabUtility.IsPartOfPrefabInstance(tmp))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tmp);
                }
                count++;
            }
            return count;
        }

        private static int UpdateAllPrefabs(TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset liberationSdf, TMP_FontAsset robotoBoldSdf)
        {
            int total = 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || path.StartsWith("Assets/TextMesh Pro/Examples", StringComparison.OrdinalIgnoreCase))
                    continue;

                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    int changed = ApplyFontToHierarchy(root, regular, bold, liberationSdf, robotoBoldSdf);
                    if (changed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        total += changed;
                    }
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return total;
        }

        private static int UpdateAllScenes(TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset liberationSdf, TMP_FontAsset robotoBoldSdf)
        {
            int total = 0;
            string origPath = SceneManager.GetActiveScene().path;
            string[] sceneFiles = Directory.GetFiles("Assets/Scenes", "*.unity", SearchOption.TopDirectoryOnly);
            Array.Sort(sceneFiles, StringComparer.OrdinalIgnoreCase);

            foreach (string rawPath in sceneFiles)
            {
                string scenePath = rawPath.Replace('\\', '/');
                Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int sceneChanged = 0;
                foreach (var root in sc.GetRootGameObjects())
                {
                    sceneChanged += ApplyFontToHierarchy(root, regular, bold, liberationSdf, robotoBoldSdf);
                }
                if (sceneChanged > 0)
                {
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc);
                    total += sceneChanged;
                }
            }

            if (!string.IsNullOrEmpty(origPath) && File.Exists(origPath))
            {
                EditorSceneManager.OpenScene(origPath, OpenSceneMode.Single);
            }
            return total;
        }
    }
}
