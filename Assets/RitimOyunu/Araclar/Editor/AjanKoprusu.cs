using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace RitimOyunu.Araclar
{
    /// <summary>
    /// Proje kökündeki AjanRapor/komut.txt dosyasını okur, yalnız aşağıda kayıtlı komutları çalıştırır
    /// ve sonucu AjanRapor/rapor.txt dosyasına ekler. Dosyadan kod çalıştırmaz, ağa bağlanmaz.
    /// </summary>
    [InitializeOnLoad]
    public static class AjanKoprusu
    {
        static readonly string Klasor = Path.GetFullPath(Path.Combine(Application.dataPath, "../AjanRapor"));
        static string KomutYolu => Path.Combine(Klasor, "komut.txt");
        static readonly object Kilit = new object();
        static readonly Dictionary<string, Action> Komutlar = new Dictionary<string, Action>();
        static double sonraki;
        static Request paketIstegi;
        static string paketAdi;

        static AjanKoprusu()
        {
            Directory.CreateDirectory(Klasor);
            Kaydet("durum", Durum);
            Kaydet("yenile", () => AssetDatabase.Refresh());
            Kaydet("paket-urp", () => PaketEkle("com.unity.render-pipelines.universal"));
            Kaydet("paket-girdi", () => PaketEkle("com.unity.inputsystem"));
            Kaydet("paket-test", () => PaketEkle("com.unity.test-framework"));
            Kaydet("sahne-saat", () => Menu("Ritim Oyunu/Vuruş saati sahnesini oluştur"));
            Kaydet("sahne-hareket", () => Menu("Ritim Oyunu/Hareket sahnesini oluştur"));
            Kaydet("sahne-kasaba", () => Menu("Ritim Oyunu/Kasaba sahnesini oluştur"));
            Kaydet("oynat", () => EditorApplication.isPlaying = true);
            Kaydet("dur", () => EditorApplication.isPlaying = false);
            Kaydet("girdi-yeni", GirdiSistemiYeni);
            Kaydet("yeniden-ac", () => EditorApplication.OpenProject(Path.GetFullPath(Path.Combine(Application.dataPath, ".."))));
            Kaydet("arka-planda-calis", () => Application.runInBackground = true);
            Kaydet("goruntu", () => ScreenCapture.CaptureScreenshot(Path.Combine(Klasor, "goruntu.png")));

            Application.logMessageReceivedThreaded += (mesaj, iz, tur) =>
            {
                if (tur != LogType.Log && tur != LogType.Warning) Yaz(tur + ": " + mesaj + "\n" + iz);
            };
            CompilationPipeline.assemblyCompilationFinished += (yol, mesajlar) =>
            {
                foreach (var m in mesajlar)
                    if (m.type == CompilerMessageType.Error || m.file.Replace('\\', '/').Contains("Assets/RitimOyunu"))
                        Yaz("DERLEME " + m.type + ": " + m.message);
            };
            EditorApplication.update += Guncelle;
            Yaz("KÖPRÜ HAZIR " + Application.unityVersion);
        }

        public static void Kaydet(string ad, Action is_) => Komutlar[ad] = is_;

        public static void Yaz(string satir)
        {
            lock (Kilit)
            {
                try { File.AppendAllText(Path.Combine(Klasor, "rapor.txt"), DateTime.Now.ToString("HH:mm:ss ") + satir + "\n", Encoding.UTF8); }
                catch (IOException) { }
            }
        }

        static void Guncelle()
        {
            if (paketIstegi != null)
            {
                if (!paketIstegi.IsCompleted) return;
                Yaz("PAKET " + paketAdi + ": " + (paketIstegi.Status == StatusCode.Success ? "tamam" : "HATA " + paketIstegi.Error?.message));
                paketIstegi = null;
            }
            if (EditorApplication.timeSinceStartup < sonraki) return;
            sonraki = EditorApplication.timeSinceStartup + 0.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(KomutYolu)) return;

            string metin;
            try { metin = File.ReadAllText(KomutYolu).Trim(); File.Delete(KomutYolu); }
            catch (IOException) { return; }
            if (metin.Length == 0) return;

            Yaz("KOMUT " + metin);
            if (!Komutlar.TryGetValue(metin, out var is_)) { Yaz("BİLİNMEYEN KOMUT"); return; }
            try { is_(); Yaz("BİTTİ " + metin); }
            catch (Exception e) { Yaz("HATA " + e); }
        }

        static void PaketEkle(string ad) { paketAdi = ad; paketIstegi = UnityEditor.PackageManager.Client.Add(ad); }

        /// <summary>Tuş olaylarının gerçek zamanını alabilmek için yeni Input System'i etkinleştirir; yeniden açmak gerekir.</summary>
        static void GirdiSistemiYeni()
        {
            var ayar = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var alan = ayar.FindProperty("activeInputHandler");
            Yaz("activeInputHandler " + alan.intValue + " -> 1");
            alan.intValue = 1;
            ayar.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static void Menu(string yol)
        {
            if (!EditorApplication.ExecuteMenuItem(yol)) Yaz("MENÜ BULUNAMADI " + yol);
        }

        static void Durum()
        {
            var hat = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            Yaz("Unity " + Application.unityVersion + " | görüntü hattı: " + (hat ? hat.name : "yerleşik") +
                " | oynuyor: " + EditorApplication.isPlaying + " | derleme hatası: " + EditorUtility.scriptCompilationFailed +
                " | sahne: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path +
                " | komutlar: " + string.Join(", ", Komutlar.Keys));
        }
    }
}
