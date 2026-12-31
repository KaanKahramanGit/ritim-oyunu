#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Yalnız geliştirme derlemesinde: "-dene klasör" ile açılan oyun, klasördeki komut.txt satırlarını sırayla çalıştırıp
    /// sonucu rapor.txt'ye yazar. Aynı bilgisayarda birkaç oyuncuyla online denemek içindir; asıl derlemeye girmez.
    /// </summary>
    public sealed class HaritaDene : MonoBehaviour
    {
        private string _klasor; private float _bekle; private string[] _satir; private int _no; private HaritaOyun _oyun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Baslat()
        {
            string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dene"); if (i < 0 || i + 1 >= a.Length) return;
            var g = new GameObject("Dene"); DontDestroyOnLoad(g); g.AddComponent<HaritaDene>()._klasor = a[i + 1]; Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) File.AppendAllText(Path.Combine(a[i + 1], "hata.txt"), m + "\n" + s + "\n"); };
        }

        private void Update()
        {
            Application.runInBackground = true; if (Time.unscaledTime < _bekle) return;
            if (!_oyun) _oyun = FindAnyObjectByType<HaritaOyun>(); if (!_oyun || !_oyun.Hazir) return;
            string yol = Path.Combine(_klasor, "komut.txt");
            if (_satir == null) { if (!File.Exists(yol)) return; try { _satir = File.ReadAllLines(yol); File.Delete(yol); } catch (IOException) { _satir = null; return; } _no = 0; }
            if (_no >= _satir.Length) { _satir = null; File.AppendAllText(Path.Combine(_klasor, "rapor.txt"), "BITTI\n"); return; }
            string s = _satir[_no++].Trim(); if (s.Length == 0) return; string sonuc;
            try
            {
                if (s.StartsWith("bekle ")) { _bekle = Time.unscaledTime + float.Parse(s.Substring(6), System.Globalization.CultureInfo.InvariantCulture); return; }
                if (s.StartsWith("resim ")) { ScreenCapture.CaptureScreenshot(Path.Combine(_klasor, s.Substring(6) + ".png")); _bekle = Time.unscaledTime + .3f; return; }
                if (s == "cik") { Application.Quit(); return; }
                sonuc = _oyun.Dene(s);
            }
            catch (Exception e) { sonuc = "HATA " + e; }
            File.AppendAllText(Path.Combine(_klasor, "rapor.txt"), s + " => " + sonuc + "\n");
        }
    }
}
#endif
