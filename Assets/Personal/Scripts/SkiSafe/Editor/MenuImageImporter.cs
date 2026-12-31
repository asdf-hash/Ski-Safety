using UnityEditor;

namespace SkiSafe.EditorTools
{
    /// <summary>Import settings for the main menu art in Resources/SkiSafe/Menu: full-size sprite, no mipmaps, clamp, compressed.</summary>
    public class MenuImageImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Personal/Resources/SkiSafe/Menu/";

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
            // only sizes that are a multiple of 4 compress: the 3840 × 2160 map picture comes in as 2048 × 1152
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
