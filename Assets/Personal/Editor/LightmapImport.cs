using UnityEditor;

/// <summary>
/// Caps the baked lightmaps (LightBaker's output) at 512 px, to keep the web download small.
/// Applied on import, so a rebake keeps the limit.
/// </summary>
public class LightmapImport : AssetPostprocessor
{
    const int MaxSize = 512;

    public override uint GetVersion() => 2;

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Personal/Scenes/") && assetPath.Contains("/Lightmap-"))
            ((TextureImporter)assetImporter).maxTextureSize = MaxSize;
    }
}
