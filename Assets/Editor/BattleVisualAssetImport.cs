using UnityEditor;
using UnityEngine;

public sealed class BattleVisualAssetImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Battle/") && !assetPath.StartsWith("Assets/Resources/Cinematic/") && !assetPath.StartsWith("Assets/Resources/Combat/") && !assetPath.StartsWith("Assets/Resources/Presentation/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = assetPath.EndsWith("SpecialMechanics_v1.png") || assetPath.EndsWith("_Ultimate_v1.png") || assetPath.Contains("Marco_Fury") || assetPath.Contains("RoyalBlaster") ? FilterMode.Point : FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
    }
}
