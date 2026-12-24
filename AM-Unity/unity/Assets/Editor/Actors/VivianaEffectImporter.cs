using System;
using UnityEditor;
using UnityEngine;

namespace AshLan.Editor
{
    public sealed class VivianaEffectImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool skill = assetPath.StartsWith("Assets/Resources/SkillFX/", StringComparison.Ordinal);
            if (!skill && !assetPath.StartsWith("Assets/Resources/VivianaFX/", StringComparison.Ordinal)) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.mipmapEnabled = false;
            texture.sRGBTexture = false;
            texture.alphaSource = TextureImporterAlphaSource.None;
            texture.textureCompression = skill ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
        }
    }
}
