using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports every texture inside a RitualChamber folder as a crisp 32 PPU pixel-art sprite.
/// </summary>
public class RitualChamberImporter : AssetPostprocessor
{
    /// <summary>
    /// Applies the pixel-art sprite settings before Unity imports the texture.
    /// </summary>
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/RitualChamber/")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
    }
}
