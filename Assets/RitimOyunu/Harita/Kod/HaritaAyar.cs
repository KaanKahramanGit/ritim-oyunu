using System;
using System.Collections.Generic;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>Oyuncunun ayarları: ses, görüntü ve oyun içi gösterimler. Bilgisayarda saklanır, oynanış kurallarına dokunmaz.</summary>
    public sealed partial class HaritaOyun
    {
        private const string AyarOn = "RitimOyunu.Ayar.";
        private static readonly int[] KareSinirlari = { 0, 30, 60, 90, 120, 144, 165, 240 }, Yumusatma = { 1, 2, 4, 8 };

        private int _ses, _vsync, _kareSinir, _msaa, _arayuzBoy;
        private List<Vector2Int> _cozunurluk; private int _cozSec; private bool _cozTam;

        private void AyarOku()
        {
            _ses = PlayerPrefs.GetInt(AyarOn + "Ses", 80); _vsync = PlayerPrefs.GetInt(AyarOn + "Vsync", 1); _kareSinir = PlayerPrefs.GetInt(AyarOn + "KareSiniri", 0);
            _msaa = PlayerPrefs.GetInt(AyarOn + "Yumusatma", 4); _arayuzBoy = PlayerPrefs.GetInt(AyarOn + "Arayuz", 100);
            _kenar = PlayerPrefs.GetInt(AyarOn + "KenarIsigi", 1) == 1; _hasarSayi = PlayerPrefs.GetInt(AyarOn + "HasarSayisi", 1) == 1;
            _isik = (Isiklama)Mathf.Clamp(PlayerPrefs.GetInt(IsikKaydi, 0), 0, 2);
            AyarUygula();
        }

        private void AyarUygula()
        {
            AudioListener.volume = _ses / 100f; QualitySettings.vSyncCount = _vsync; Application.targetFrameRate = _kareSinir > 0 ? _kareSinir : -1;
            if (_hat) _hat.msaaSampleCount = _msaa;
        }

        private void AyarYaz()
        {
            PlayerPrefs.SetInt(AyarOn + "Ses", _ses); PlayerPrefs.SetInt(AyarOn + "Vsync", _vsync); PlayerPrefs.SetInt(AyarOn + "KareSiniri", _kareSinir);
            PlayerPrefs.SetInt(AyarOn + "Yumusatma", _msaa); PlayerPrefs.SetInt(AyarOn + "Arayuz", _arayuzBoy);
            PlayerPrefs.SetInt(AyarOn + "KenarIsigi", _kenar ? 1 : 0); PlayerPrefs.SetInt(AyarOn + "HasarSayisi", _hasarSayi ? 1 : 0); PlayerPrefs.SetInt(IsikKaydi, (int)_isik);
            PlayerPrefs.Save(); AyarUygula();
        }

        private void AyarSifirla()
        {
            _ses = 80; _vsync = 1; _kareSinir = 0; _msaa = 4; _arayuzBoy = 100; _kenar = _hasarSayi = true; _isik = Isiklama.Dongu; AyarYaz();
        }

        private void CozunurlukOku()
        {
            _cozunurluk = new List<Vector2Int>(); foreach (Resolution r in Screen.resolutions) { var c = new Vector2Int(r.width, r.height); if (!_cozunurluk.Contains(c)) _cozunurluk.Add(c); }
            var simdi = new Vector2Int(Screen.width, Screen.height); if (!_cozunurluk.Contains(simdi)) _cozunurluk.Add(simdi);
            _cozSec = _cozunurluk.IndexOf(simdi); _cozTam = Screen.fullScreen;
        }

        private static int Sirada(int[] dizi, int deger, int yon) => dizi[Mathf.Clamp(Array.IndexOf(dizi, deger) + yon, 0, dizi.Length - 1)];

        /// <summary>Yanındaki oklarla değişen ayar satırı. -1, 0 ya da 1 döndürür.</summary>
        private int AyarSatiri(ref float y, float x, float en, string ad, string deger)
        {
            Yazi(new Rect(x, y, en, 32), ad, 18, Kagit, TextAnchor.MiddleLeft); float sag = x + en; int d = 0;
            if (Dugme(new Rect(sag - 230, y, 32, 32), "‹", false, 22)) d = -1;
            Yazi(new Rect(sag - 196, y, 162, 32), deger, 17, Color.white, TextAnchor.MiddleCenter, true);
            if (Dugme(new Rect(sag - 32, y, 32, 32), "›", false, 22)) d = 1;
            y += 42; if (d != 0) Cal(_sesTik, .5f); return d;
        }

        /// <summary>Sürüklenen çubuk, 0 ile 100 arası.</summary>
        private int Surgu(Rect r, int deger)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive); Event e = Event.current; var genis = new Rect(r.x - 8, r.y - 10, r.width + 16, r.height + 20); _alan.Add(genis);
            if (e.type == EventType.MouseDown && genis.Contains(e.mousePosition)) { GUIUtility.hotControl = id; e.Use(); deger = Oran(); }
            else if (e.type == EventType.MouseDrag && GUIUtility.hotControl == id) { e.Use(); deger = Oran(); }
            else if (e.rawType == EventType.MouseUp && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); Cal(_sesTik, .8f); }
            Kutu(r, Murekkep); Kutu(new Rect(r.x + 2, r.y + 2, (r.width - 4) * deger / 100f, r.height - 4), Turuncu); Kutu(new Rect(r.x + (r.width - 8) * deger / 100f, r.y - 6, 8, r.height + 12), Kagit);
            return deger;
            int Oran() => Mathf.RoundToInt(Mathf.Clamp01((e.mousePosition.x - r.x) / r.width) * 20) * 5;
        }

        private void AyarSayfasi()
        {
            SayfaBasi("Ayarlar", "Değişiklikler hemen işler ve bu bilgisayarda saklanır.");
            float en = (_gen - 140 - 60) / 2, x = 70, y = 146; bool degisti = false; int d; string Acik(bool a) => a ? "Açık" : "Kapalı";
            void Baslik(string m, float X) { Yazi(new Rect(X, y, en, 28), m, 22, Color.white, TextAnchor.UpperLeft, true); y += 38; }

            Baslik("Görüntü", x);
            if (AyarSatiri(ref y, x, en, "Ekran", _cozTam ? "Tam ekran" : "Pencere") != 0) _cozTam = !_cozTam;
            Vector2Int c = _cozunurluk[_cozSec]; d = AyarSatiri(ref y, x, en, "Çözünürlük", c.x + " x " + c.y); _cozSec = Mathf.Clamp(_cozSec + d, 0, _cozunurluk.Count - 1); c = _cozunurluk[_cozSec];
            bool bekleyen = _cozTam != Screen.fullScreen || c.x != Screen.width || c.y != Screen.height;
            if (Application.isEditor) { Yazi(new Rect(x, y - 2, en, 22), "Unity editöründe ekran ve çözünürlük değişmez", 13, new Color(.72f, .68f, .6f)); y += 26; }
            else if (bekleyen) { if (Dugme(new Rect(x + en - 230, y, 230, 32), "Ekranı uygula", true)) { Screen.SetResolution(c.x, c.y, _cozTam ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); Cal(_sesTik, .6f); } y += 42; }
            if (AyarSatiri(ref y, x, en, "Dikey eşitleme (VSync)", Acik(_vsync > 0)) != 0) { _vsync = 1 - _vsync; degisti = true; }
            d = AyarSatiri(ref y, x, en, "Kare sınırı", _vsync > 0 ? "VSync belirler" : _kareSinir == 0 ? "Sınırsız" : _kareSinir + " kare"); if (d != 0 && _vsync == 0) { _kareSinir = Sirada(KareSinirlari, _kareSinir, d); degisti = true; }
            d = AyarSatiri(ref y, x, en, "Kenar yumuşatma", _msaa == 1 ? "Kapalı" : _msaa + "x"); if (d != 0) { _msaa = Sirada(Yumusatma, _msaa, d); degisti = true; }
            d = AyarSatiri(ref y, x, en, "Oyun içi yazı boyu", "%" + _arayuzBoy); if (d != 0) { _arayuzBoy = Mathf.Clamp(_arayuzBoy + d * 10, 80, 120); degisti = true; }

            x += en + 60; y = 146; Baslik("Ses", x);
            Yazi(new Rect(x, y, en, 32), "Ses seviyesi", 18, Kagit, TextAnchor.MiddleLeft); int s = Surgu(new Rect(x + en - 230, y + 11, 180, 10), _ses); if (s != _ses) { _ses = s; degisti = true; }
            Yazi(new Rect(x + en - 44, y, 44, 32), _ses.ToString(), 17, Color.white, TextAnchor.MiddleRight, true); y += 56;
            Baslik("Oyun", x);
            d = AyarSatiri(ref y, x, en, "Işık", _isik == Isiklama.Dongu ? "Gece ve gündüz" : _isik == Isiklama.Gunduz ? "Hep gündüz" : "Hep gece"); if (d != 0) { _isik = (Isiklama)(((int)_isik + d + 3) % 3); degisti = true; }
            if (AyarSatiri(ref y, x, en, "Gece kenar ışığı", Acik(_kenar)) != 0) { _kenar = !_kenar; degisti = true; }
            if (AyarSatiri(ref y, x, en, "Hasar sayıları", Acik(_hasarSayi)) != 0) { _hasarSayi = !_hasarSayi; degisti = true; }
            if (degisti) AyarYaz();

            y = _yuk - 146; if (MenuSatiri(ref y, "Varsayılana dön", boy: 22)) AyarSifirla();
            if (MenuSatiri(ref y, "Geri")) SayfaSec(Sayfalar.Kok);
        }
    }
}
