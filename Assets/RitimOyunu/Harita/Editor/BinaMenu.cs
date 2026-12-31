using System.Collections;
using System.Globalization;
using System.IO;
using RitimOyunu.Araclar;
using UnityEditor;
using UnityEngine;

namespace RitimOyunu.Harita.EditorTools
{
    /// <summary>Ana bina sergisini menüden açar; "bina-dene" köprü komutu sergiyi gezip görüntü alır.</summary>
    [InitializeOnLoad]
    public static class BinaMenu
    {
        private const string Bayrak = "RitimOyunu.BinaSergisi";

        static BinaMenu()
        {
            EditorApplication.playModeStateChanged += d =>
            {
                if (d != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Bayrak, false)) return;
                SessionState.EraseBool(Bayrak);
                EditorApplication.delayCall += () => { var o = Object.FindAnyObjectByType<HaritaOyun>(); if (o) o.SergiAc(); };
            };
            // AjanRapor/bina.txt: "sergi", "bekle sn", "resim ad", kalanı HaritaOyun.Dene
            AjanKoprusu.Kaydet("bina-dene", () =>
            {
                var o = Object.FindAnyObjectByType<HaritaOyun>();
                if (!o || !EditorApplication.isPlaying) { AjanKoprusu.Yaz("BİNA: sahne oynamıyor"); return; }
                Application.runInBackground = true;
                o.StartCoroutine(Calistir(o, File.ReadAllLines(Yol("bina.txt"))));
            });
        }

        [MenuItem("Ritim Oyunu/Ana binaları göster")]
        private static void Goster()
        {
            if (EditorApplication.isPlaying) { var o = Object.FindAnyObjectByType<HaritaOyun>(); if (o) o.SergiAc(); return; }
            if (!EditorApplication.ExecuteMenuItem("Ritim Oyunu/Harita sahnesini aç")) return;
            if (!Object.FindAnyObjectByType<HaritaOyun>()) return; // sahne değiştirme iptal edildi
            SessionState.SetBool(Bayrak, true); EditorApplication.isPlaying = true;
        }

        private static string Yol(string ad) => Path.GetFullPath(Path.Combine(Application.dataPath, "../AjanRapor/" + ad));

        private static IEnumerator Calistir(HaritaOyun o, string[] satirlar)
        {
            o.DenemeSuruyor = true;
            while (!o.Hazir) yield return null; // yükleme ekranı sürüyor
            foreach (string ham in satirlar)
            {
                string s = ham.Trim(); if (s.Length == 0) continue;
                if (s == "sergi") o.SergiAc();
                else if (s.StartsWith("bekle ")) yield return new WaitForSeconds(float.Parse(s.Substring(6), CultureInfo.InvariantCulture));
                else if (s == "hiz")
                {
                    float t = Time.realtimeSinceStartup; int n = Time.frameCount; var w = new System.Diagnostics.Stopwatch(); w.Start(); while (w.ElapsedMilliseconds < 3000) yield return null;
                    AjanKoprusu.Yaz($"BİNA hız: kare başına {(Time.realtimeSinceStartup - t) * 1000 / (Time.frameCount - n):0.0} ms, açılış {o.KurulumSuresi:0.0} sn");
                }
                else if (s.StartsWith("resim ")) { ScreenCapture.CaptureScreenshot(Yol(Path.GetFileName(s.Substring(6)) + ".png")); yield return null; }
                else AjanKoprusu.Yaz("BİNA " + s + " -> " + o.Dene(s));
            }
            o.DenemeSuruyor = false; EditorApplication.isPaused = false;
            AjanKoprusu.Yaz("BİNA DENEMESİ BİTTİ");
        }
    }
}
