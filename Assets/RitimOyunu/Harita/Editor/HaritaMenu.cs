using System.Collections;
using System.Globalization;
using System.IO;
using RitimOyunu.Araclar;
using RitimOyunu.Game.Combat.Client;
using RitimOyunu.Game.Yaratik.Client;
using RitimOyunu.Game.Skill.Client;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RitimOyunu.Harita.EditorTools
{
    /// <summary>Harita sahnesini koddan kurar ve ajan köprüsüne harita komutlarını ekler.</summary>
    [InitializeOnLoad]
    public static class HaritaMenu
    {
        private const string SahneYolu = "Assets/RitimOyunu/Harita/Harita.unity";

        static HaritaMenu()
        {
            // Unity arka plandayken oyun durur; deneme sürerken kareleri editör tek tek ilerletir.
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                var oyun = Object.FindAnyObjectByType<HaritaOyun>();
                if (!oyun || !oyun.DenemeSuruyor) return;
                if (InternalEditorUtility.isApplicationActive) { if (EditorApplication.isPaused) EditorApplication.isPaused = false; }
                else EditorApplication.Step();
            };
            AjanKoprusu.Kaydet("sahne-harita", () =>
            {
                if (EditorApplication.isPlaying) { AjanKoprusu.Yaz("HARİTA: önce oyunu durdurun"); return; }
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) { AjanKoprusu.Yaz("HARİTA: açık sahnede kaydedilmemiş değişiklik var, dokunulmadı"); return; }
                Ac();
            });
            // AjanRapor/harita.txt içindeki satırlar yalnız HaritaOyun.Dene'nin tanıdığı sözcüklerdir.
            AjanKoprusu.Kaydet("harita-dene", () =>
            {
                string yol = Path.GetFullPath(Path.Combine(Application.dataPath, "../AjanRapor/harita.txt"));
                var oyun = Object.FindAnyObjectByType<HaritaOyun>();
                if (!oyun || !EditorApplication.isPlaying) { AjanKoprusu.Yaz("HARİTA: sahne oynamıyor"); return; }
oyun.StartCoroutine(Calistir(oyun, File.ReadAllLines(yol)));
            });
        }

        /// <summary>"bekle 0.4" bekler, "resim ad" ekran görüntüsü alır, kalan satırları oyuna iletir.</summary>
        private static IEnumerator Calistir(HaritaOyun oyun, string[] satirlar)
        {
            oyun.DenemeSuruyor = true;
            while (!oyun.Hazir) yield return null; // yükleme ekranı sürüyor
            foreach (string ham in satirlar)
            {
                string s = ham.Trim(); if (s.Length == 0) continue;
                if (s.StartsWith("bekle ")) { yield return new WaitForSeconds(float.Parse(s.Substring(6), CultureInfo.InvariantCulture)); continue; }
                if (s.StartsWith("resim ")) { ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(Application.dataPath, "../AjanRapor/" + Path.GetFileName(s.Substring(6)) + ".png"))); yield return null; continue; }
                AjanKoprusu.Yaz("HARİTA " + s + " -> " + oyun.Dene(s));
            }
            oyun.DenemeSuruyor = false; EditorApplication.isPaused = false;
            AjanKoprusu.Yaz("HARİTA DENEMESİ BİTTİ");
        }

        [MenuItem("Ritim Oyunu/Harita sahnesini aç")]
        private static void Menu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Ac(); }

        private static void Ac()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SahneYolu)) { EditorSceneManager.OpenScene(SahneYolu); return; }
            Scene sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var kamera = new GameObject("Main Camera") { tag = "MainCamera" };
            kamera.AddComponent<AudioListener>();
            var c = kamera.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            new GameObject("Harita").AddComponent<HaritaOyun>().SetReferences(c, AssetDatabase.LoadAssetAtPath<CombatTuning>("Assets/RitimOyunu/Ayarlar/DovusAyarlari.asset"),
                AssetDatabase.LoadAssetAtPath<CreatureTuning>("Assets/RitimOyunu/Ayarlar/YaratikAyarlari.asset"),
                AssetDatabase.LoadAssetAtPath<SkillTuning>("Assets/RitimOyunu/Ayarlar/YetenekAyarlari.asset"),
                AssetDatabase.LoadAssetAtPath<HeroTuning>("Assets/RitimOyunu/Ayarlar/KarakterYetenekleri.asset"));
            EditorSceneManager.SaveScene(sahne, SahneYolu);
        }
    }

    /// <summary>Harita çizimleri 4096 piksel (silahı ayrı çizilen karakterinki 8192) ve önceden çarpılmış saydamlıkla gelir; içe aktarma ayarları elle yapılmasın.</summary>
    public sealed class HaritaDokuAyari : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("RitimOyunu/Harita/Resources/")) return;
            var t = (TextureImporter)assetImporter; bool atlas = Path.GetFileName(assetPath).StartsWith("Atlas");
            t.textureType = TextureImporterType.Default; t.maxTextureSize = 8192; t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = atlas ? FilterMode.Trilinear : FilterMode.Bilinear; t.mipmapEnabled = atlas;
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
            t.textureCompression = atlas ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (name == "Equipment" || name == "Arsenal" || name == "Inventory")
            {
                t.mipmapEnabled = true;
                t.filterMode = FilterMode.Trilinear;
                t.alphaIsTransparency = name != "Inventory";
                t.maxTextureSize = 2048;
            }
        }
    }
}
