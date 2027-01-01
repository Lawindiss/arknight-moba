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
            bool summoner = assetPath.StartsWith("Assets/Resources/SkillFX/Summoner/", StringComparison.Ordinal);
            bool flow = summoner && assetPath.EndsWith("/Flow.png", StringComparison.Ordinal);
            texture.wrapMode = flow ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.mipmapEnabled = false;
            bool trio = assetPath.StartsWith("Assets/Resources/SkillFX/Trio32/", StringComparison.Ordinal);
            texture.sRGBTexture = trio || (summoner && !flow);
            // Direct RGBA sheets. The other legacy banks pack coverage
            // beside RGB and intentionally ignore their PNG alpha channel.
            bool calcium = assetPath.Equals("Assets/Resources/SkillFX/CalciumInk.png", StringComparison.Ordinal);
            bool focus = calcium || summoner || trio || assetPath.StartsWith("Assets/Resources/SkillFX/Focus15/", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Resources/SkillFX/Four17/", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Resources/SkillFX/Qiubai18/", StringComparison.Ordinal)
                      || assetPath.StartsWith("Assets/Resources/SkillFX/Native19/", StringComparison.Ordinal);
            texture.alphaSource = focus ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (focus)
            {
                // Coverage and emissive light are independent. Alpha bleed
                // correction would erase the red and cyan additive trails.
                texture.alphaIsTransparency = false;
                var pc = texture.GetPlatformTextureSettings("Standalone");
                pc.overridden = true;
                pc.name = "Standalone";
                pc.maxTextureSize = 4096;
                pc.format = calcium || flow || trio || assetPath.StartsWith("Assets/Resources/SkillFX/Native19/", StringComparison.Ordinal)
                    ? TextureImporterFormat.RGBA32 : TextureImporterFormat.BC7;
                pc.compressionQuality = 75;
                texture.SetPlatformTextureSettings(pc);
            }
            texture.textureCompression = skill ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
        }
    }
}
