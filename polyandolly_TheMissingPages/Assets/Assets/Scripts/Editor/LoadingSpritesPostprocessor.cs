using UnityEditor;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Ensures PNG assets under Resources/UI/TearawayUI/Loading are imported as 2D UI Sprites.
    /// </summary>
    public class LoadingSpritesPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Resources/UI/TearawayUI/Loading/"))
                return;

            var ti = assetImporter as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
        }
    }
}
