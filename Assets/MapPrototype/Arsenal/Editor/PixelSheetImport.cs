using UnityEditor;
using UnityEngine;

sealed class PixelSheetImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/MapPrototype/Arsenal/Resources/MountainFX/") &&
            !assetPath.StartsWith("Assets/MapPrototype/Arsenal/Resources/Summit/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Point;
        t.anisoLevel = 0;
        t.mipmapEnabled = false;
        t.npotScale = TextureImporterNPOTScale.None;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.maxTextureSize = 4096;
    }
}
