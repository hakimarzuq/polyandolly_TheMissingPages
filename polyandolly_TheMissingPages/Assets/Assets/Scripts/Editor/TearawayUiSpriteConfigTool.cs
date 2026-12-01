using System.IO;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Configures all exported Tearaway Papercraft UI PNGs under Assets/Resources/UI/TearawayUI/
    /// as crisp Single Sprites (AlphaIsTransparency, no mipmaps, maxSize 2048, CompressedHQ),
    /// and provides a master one-click menu item to rebuild all Tearaway UI prefabs & SC_MainMenu.
    /// </summary>
    public static class TearawayUiSpriteConfigTool
    {
        private const string TearawayUiRoot = "Assets/Resources/UI/TearawayUI";

        [MenuItem("Tools/Poly & Olly/Configure Tearaway UI Sprites")]
        public static int ConfigureAllTearawayUiSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!Directory.Exists(TearawayUiRoot))
            {
                Debug.LogWarning($"[TearawayUiSpriteConfigTool] Directory not found: {TearawayUiRoot}");
                return 0;
            }

            string[] pngs = Directory.GetFiles(TearawayUiRoot, "*.png", SearchOption.AllDirectories);
            int reimportedCount = 0;

            foreach (string rawPath in pngs)
            {
                string assetPath = rawPath.Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f))
                {
                    importer.spritePixelsPerUnit = 100f;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    dirty = true;
                }
                if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
                {
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    dirty = true;
                }

                Vector4 desiredBorder = GetDesiredSpriteBorder(assetPath);
                if (desiredBorder != Vector4.zero && importer.spriteBorder != desiredBorder)
                {
                    importer.spriteBorder = desiredBorder;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    reimportedCount++;
                }
            }

            ConfigureChalkboardTextureDir("Assets/Assets/Textures/Chapter4/Chalkboard");
            ConfigureChalkboardTextureDir("Assets/Assets/Textures/Chapter5");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"<color=green>[TearawayUiSpriteConfigTool]</color> Verified {pngs.Length} PNGs under '{TearawayUiRoot}' ({reimportedCount} configured/reimported as Sprite).");
            return pngs.Length;
        }

        private static Vector4 GetDesiredSpriteBorder(string assetPath)
        {
            string file = Path.GetFileName(assetPath).ToLowerInvariant();
            if (file.StartsWith("hud_keycap_")) return new Vector4(36f, 38f, 36f, 36f);
            if (file.StartsWith("hud_action_tag_")) return new Vector4(44f, 38f, 108f, 44f);
            if (file == "dialog_prompt_pill.png") return new Vector4(44f, 40f, 108f, 46f);
            if (file.StartsWith("hud_craft_btn_")) return new Vector4(46f, 42f, 46f, 42f);
            return Vector4.zero;
        }

        private static void ConfigureChalkboardTextureDir(string dir)
        {
            if (!Directory.Exists(dir)) return;
            foreach (string rawPath in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories))
            {
                string assetPath = rawPath.Replace("\\", "/");
                string fn = Path.GetFileName(assetPath);
                if (!fn.StartsWith("Tex_Ch4_Mat_") && !fn.StartsWith("Tex_Ch5_Bp_") && !fn.StartsWith("Tex_Board_"))
                    continue;
                TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                bool isKraftRepeat = fn == "Tex_Board_KraftBacking.png";
                if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; dirty = true; }
                if (!isKraftRepeat && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                TextureWrapMode targetWrap = isKraftRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (ti.wrapMode != targetWrap) { ti.wrapMode = targetWrap; dirty = true; }
                if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; dirty = true; }
                if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.CompressedHQ) { ti.textureCompression = TextureImporterCompression.CompressedHQ; dirty = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        [MenuItem("Tools/Poly & Olly/Build All Tearaway UI Prefabs & Scenes")]
        public static void BuildAllTearawayUi()
        {
            Debug.Log("<color=cyan>[TearawayUiSpriteConfigTool]</color> Starting Full Tearaway UI Integration Build...");

            // 1. Ensure all 50 PNG assets are imported as crisp Sprites first
            ConfigureAllTearawayUiSprites();

            // 2. Build Co-op Join Prefab (with live 3D Idle Poly & Olly stage)
            JoinManagerPrefabBuilder.BuildPrefab();

            // 3. Build 3-Tab Settings Prefab (Kontrol + Read-Only Gamepad/Keyboard Guides, Suara, Grafis)
            SettingsPanelPrefabBuilder.BuildPrefab();

            // 4. Build PauseMenuCanvas Prefab (saves to both UI/ and Resources/Prefabs/)
            PauseMenuPrefabBuilder.BuildPrefab();

            // 5. Rebuild SC_MainMenu.unity UI only (preserving approved SC_MainMenu_Backdrop3D.unity!)
            MainMenuSceneBuilder.BuildUiMainMenuSceneOnly();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[TearawayUiSpriteConfigTool]</color> ALL Tearaway UI Prefabs & SC_MainMenu successfully built!");
        }
    }
}
