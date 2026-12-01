#if UNITY_EDITOR
using UnityEditor;

/// <summary>
/// Any picture dropped into Assets/Resources/Tables or Assets/Resources/CardArt is imported as crisp pixel art
/// (Sprite, Point filter, no compression) automatically — nothing to set by hand.
/// </summary>
public class TableArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.Contains("/Resources/Tables/") && !path.Contains("/Resources/CardArt/")) return;
        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.filterMode = UnityEngine.FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
    }
}
#endif
