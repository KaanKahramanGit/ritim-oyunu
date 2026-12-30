using UnityEditor;
using UnityEngine;

namespace RitimOyunu.Game.Koy.EditorTools
{
    /// <summary>Köy çizimleri klasöre atılınca içe aktarma ayarları kendiliğinden yapılır.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("RitimOyunu/Game/Koy/Unity/Resources/Koy/Cizim/")) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.alphaSource = TextureImporterAlphaSource.FromInput;
            texture.alphaIsTransparency = true; // Saydam kenarda beyaz çizgi çıkmasın
            texture.npotScale = TextureImporterNPOTScale.None;
            texture.maxTextureSize = 2048;
            texture.mipmapEnabled = true;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
