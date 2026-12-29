using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    public static class AppIconSetupTool
    {
        public const string IconPath = "Assets/Assets/Sprites/AppIcon/AppIcon_PolyAndOlly.png";

        [MenuItem("Tools/Poly & Olly/Apply Application Icon", priority = 30)]
        public static string ApplyAppIcon()
        {
            var ti = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ti = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            }
            if (ti == null)
            {
                return "ERR: AppIcon texture not found at " + IconPath;
            }

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (dirty) ti.SaveAndReimport();

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (iconTex == null)
            {
                return "ERR: Failed to load Texture2D at " + IconPath;
            }

            // Set Default Icon (Unknown) + Standalone Desktop Icons
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { iconTex }, IconKind.Any);

            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            if (sizes != null && sizes.Length > 0)
            {
                var standaloneIcons = new Texture2D[sizes.Length];
                for (int i = 0; i < sizes.Length; i++) standaloneIcons[i] = iconTex;
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);
            }
            else
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new Texture2D[] { iconTex }, IconKind.Any);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>[AppIconSetupTool]</color> Applied application icon: {IconPath} (Standalone slots: {(sizes != null ? sizes.Length : 1)})");
            return "OK: Applied " + IconPath;
        }
    }
}
