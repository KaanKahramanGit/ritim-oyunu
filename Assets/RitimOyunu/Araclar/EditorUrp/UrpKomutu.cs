using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RitimOyunu.Araclar
{
    [InitializeOnLoad]
    static class UrpKomutu
    {
        const string Klasor = "Assets/RitimOyunu/Ayarlar";

        static UrpKomutu() => AjanKoprusu.Kaydet("urp-ayarla", Ayarla);

        static void Ayarla()
        {
            Directory.CreateDirectory(Klasor);
            var yol = Klasor + "/RitimUrp.asset";
            var hat = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(yol);
            if (!hat)
            {
                var cizici = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(cizici, Klasor + "/RitimUrpCizici.asset");
                hat = UniversalRenderPipelineAsset.Create(cizici);
                AssetDatabase.CreateAsset(hat, yol);
            }
            GraphicsSettings.defaultRenderPipeline = hat;
            int eski = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = hat;
            }
            QualitySettings.SetQualityLevel(eski, false);
            AssetDatabase.SaveAssets();
            AjanKoprusu.Yaz("URP ayarlandı: " + yol);
        }
    }
}
