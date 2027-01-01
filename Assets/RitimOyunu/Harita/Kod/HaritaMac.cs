using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Tek kişilik maç: lobi, maça giriş, yol gösteren panel, ölünce ya da çıkınca sonuç ekranı ve maçlar arası sandık.
    /// Kurallar Game/Esya/Sim/Vault.cs'dedir. Deneme modunda ve odada _mac yanlıştır, oyun eskisi gibi işler.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const string SandikKaydi = AyarOn + "Sandik";
        private static bool _lobiAc; // maç bitince sahne baştan kurulur ve lobi açılır

        private bool _mac, _macCanli; private Vault _sandik; private KampYeri _macKamp;
        private float _macBas, _macSure; private int _macSeviye, _macBiten, _macGetirilen; private string _macPlan = "", _macKaynak = "";
        private List<ItemSettings> _macEsya = new List<ItemSettings>(); private int _sandikKay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void LobiSifirla() => _lobiAc = false;

        private Vault Sandik => _sandik ??= Vault.Load(_esyaAyar, PlayerPrefs.GetString(SandikKaydi, ""));
        private void SandikYaz() { PlayerPrefs.SetString(SandikKaydi, Sandik.Save()); PlayerPrefs.Save(); }

        // ------------------------------------------------------------------ maçın başı ve sonu
        private void MacaGir()
        {
            _mac = true; _sisYok = false; _gorus = 30; saatAksin = true; _silahPanel = _panel = false;
            Sandik.Depart(Esyam); SandikYaz(); _macGetirilen = Sandik.Away.Count; _sim.SetEquipment(Ben, EquipmentMask());
            foreach (Rakip r in _otekiler) { _sim.Leave(r.Id); r.Pesinde = false; } // deneme rakibi maçta yok
            _yar.ShowTrials((Family)(-1)); _v.Yaratiklar = Array.FindAll(_v.Yaratiklar, m => !m.C.IsTrial); _kamp.Clear(); // deneme alanı da yok
            float en = float.MaxValue; _macKamp = null;
            foreach (KampYeri k in _savasKamp) { float d = Uz(k.S.Plan.GateX - _x, k.S.Plan.GateY - _y); if (d < en) { en = d; _macKamp = k; } }
            Array.Clear(_sis, 0, _sis.Length); foreach (Yer p in _v.Yerler) p.kesif = p.acildi = false; foreach (Kaynak p in _v.Kaynaklar) { p.kesif = false; p.gMik = -1; } // yüklenirken her yer görülmüştü
            OyunaGir(false); _macBas = _t = Time.time; GorGuncelle();
        }

        private void MacBit(bool canli)
        {
            if (!_mac || _ekran == Ekranlar.Sonuc) return;
            SaldiriBirak(); BlokBirak(); AracBirak(); _fTus = _kosTus = _harita = _sayacVar = false; if (_cantaAcik) CantaAcKapa(); if (_agac) AgacAcKapa();
            _macCanli = canli; _macSure = _t - _macBas; _macSeviye = _kahraman.Level(Ben); _macBiten = BitenKamp(); _macKaynak = Liste(_canta); _macPlan = "";
            if (canli)
            {
                _macPlan = BlueprintAc(); _macEsya = Sandik.Extract(Esyam);
                for (int i = 0; i < _v.Turler.Length; i++) { Sandik.AddResource(_v.Turler[i].id, _canta[i]); _canta[i] = 0; }
            }
            else { _macEsya = Vault.Carried(Esyam); Sandik.Lose(); }
            SandikYaz(); _ekran = Ekranlar.Sonuc; _sayfa = Sayfalar.Kok; Cal(_sesTik, .6f);
        }

        private void LobiyeDon() { _lobiAc = true; AnaMenuyeDon(); }
        /// <summary>Maçı menüden bırakan, ölen gibi getirdiklerini kaybeder.</summary>
        private void MacBirak(Action sonra) { if (_mac && _ekran != Ekranlar.Sonuc) { Sandik.Lose(); SandikYaz(); } sonra(); }
        private int BitenKamp() { int n = 0; foreach (KampYeri k in _savasKamp) if (k.S.Stage == CampStage.Open) n++; return n; }

        // ------------------------------------------------------------------ maçtaki panel
        private static readonly string[] YonAd = { "kuzey", "kuzeydoğu", "doğu", "güneydoğu", "güney", "güneybatı", "batı", "kuzeybatı" };
        private string Nerede(float x, float y)
        {
            float a = x - _x, b = y - _y; int yon = Mathf.RoundToInt(Mathf.Repeat(Derece(a, b), 360) / 45) % 8;
            return Mathf.RoundToInt(Uz(a, b) / Olcek) + " m " + YonAd[yon];
        }

        private void Yakin<T>(IEnumerable<T> hepsi, Func<T, bool> uygun, Func<T, Vector2> yer, out string nerede)
        {
            float en = float.MaxValue; nerede = "yok";
            foreach (T t in hepsi) { if (!uygun(t)) continue; Vector2 p = yer(t); float d = Uz(p.x - _x, p.y - _y); if (d < en) { en = d; nerede = Nerede(p.x, p.y); } }
        }

        private void MacPaneli()
        {
            var r = new Rect(12, 116, 226, 266); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit); float y = r.y + 8;
            Yazi(new Rect(22, y, 200, 20), "Bu maçta", 16, Altin, TextAnchor.UpperLeft, true); y += 26;
            void Hedef(string m, bool tamam) { Yazi(new Rect(22, y, 206, 20), (tamam ? "✓  " : "•  ") + m, 14, tamam ? new Color32(169, 211, 160, 255) : Kagit); y += 21; }
            int esya = Vault.Carried(Esyam).Count;
            Hedef(_koyler.IsLost ? "Base’in yıkıldı" : "Base’ini kur", !_koyler.IsLost && Koyum != null && Koyum.Main.IsDone); Hedef("Bir kamp temizle", BitenKamp() > 0);
            Hedef("Eşya bul (" + esya + " üstünde)", esya > _macGetirilen); Hedef("Canlı çık", false);
            y += 8; Yazi(new Rect(22, y, 200, 20), "En yakın", 16, Altin, TextAnchor.UpperLeft, true); y += 25;
            void Satir(string ad, string m) { Yazi(new Rect(22, y, 70, 20), ad, 14, Altin); Yazi(new Rect(88, y, 146, 20), m, 14, Kagit); y += 21; }
            Yakin(_savasKamp, k => k.S.Stage != CampStage.Open, k => new Vector2(k.S.Plan.GateX, k.S.Plan.GateY), out string kamp); Satir("Kamp", kamp);
            Yakin(_v.Kaynaklar, k => k.Yatak != null && k.mik > 0, k => new Vector2(k.x, k.y), out string altin); Satir("Altın", altin);
            Yakin(_v.Yerler, p => p.t == "cikis" && Acik(p) || p.t == "baz" && p.no == _ben, p => new Vector2(p.x, p.t == "baz" ? p.y - 11 : p.y), out string cikis); Satir("Çıkış", cikis);
            y += 8; if (Dugme(new Rect(22, y, 206, 32), Agacim.Free > 0 ? "Yetenekler (P): " + Agacim.Free : "Yetenekler (P)", Agacim.Free > 0, 13)) AgacAcKapa();
        }

        private void MacDugmeleri(string eylem)
        {
            if (Dugme(new Rect(_gen - 184, 192, 172, 34), "Harita (M)")) _harita = true;
            if (eylem != null && Dugme(new Rect(_gen / 2 - 125, _yuk - 52, 250, 42), eylem, true, eylem.Length > 26 ? 15 : 18)) EylemYap();
        }

        // ------------------------------------------------------------------ lobi
        private const int SandikSutun = 7, SandikSatir = 6, AyrilanSutun = 4;

        private void LobiSayfasi()
        {
            SayfaBasi("Lobi", "Yanına alacaklarını seç ve maça gir. Ölürsen üstündeki her şey kaybolur, sandığındakiler kalır.");
            ItemSettings uzerinde = null; float ipucuX = 0, ipucuY = 0; const float k = 66, ara = 6;
            int Goz(Rect r, ItemSettings e)
            {
                bool uz = r.Contains(Event.current.mousePosition); Kutu(r, e == null ? new Color(.1f, .09f, .08f, .7f) : Murekkep); Cerceve(r, e == null ? Alfa(Kagit, .25f) : uz ? Turuncu : e.CanRoll ? TierColor(e) : Kagit, 2);
                if (e == null) return 0; ItemArt(Pad(r, 5), e); if (uz) { uzerinde = e; ipucuX = r.x; ipucuY = r.center.y; }
                return GUI.Button(r, GUIContent.none, GUIStyle.none) ? 1 : 0;
            }
            IReadOnlyList<ItemSettings> eldeki = Sandik.Items, al = Sandik.Packed; float x0 = 70, y0 = 176;
            Yazi(new Rect(x0, 142, 480, 26), "Sandığın  (" + eldeki.Count + ")", 20, Altin, TextAnchor.UpperLeft, true);
            int satirlar = (eldeki.Count + SandikSutun - 1) / SandikSutun, enCok = Mathf.Max(0, satirlar - SandikSatir); var alan = new Rect(x0, y0, SandikSutun * (k + ara), SandikSatir * (k + ara));
            if (Event.current.type == EventType.ScrollWheel && alan.Contains(Event.current.mousePosition)) { _sandikKay += Event.current.delta.y > 0 ? 1 : -1; Event.current.Use(); }
            _sandikKay = Mathf.Clamp(_sandikKay, 0, enCok); int tik = -1, geri = -1;
            for (int i = 0; i < SandikSutun * SandikSatir; i++)
            {
                int no = i + _sandikKay * SandikSutun;
                if (Goz(new Rect(x0 + i % SandikSutun * (k + ara), y0 + i / SandikSutun * (k + ara), k, k), no < eldeki.Count ? eldeki[no] : null) > 0) tik = no;
            }
            if (enCok > 0) Yazi(new Rect(x0 + 260, 148, 240, 20), "Tekerlekle kaydır  " + (_sandikKay + 1) + " / " + (enCok + 1), 13, Kagit, TextAnchor.UpperRight);
            if (eldeki.Count == 0 && al.Count == 0) { Kutu(new Rect(x0 + 80, y0 + 182, alan.width - 166, 62), Murekkep); Yazi(new Rect(x0, y0 + 190, alan.width, 50), "Sandığın boş. Maçtan canlı çıkınca\nbulduğun eşyalar buraya girer.", 16, Kagit, TextAnchor.MiddleCenter); }

            float x1 = x0 + alan.width + 40; Yazi(new Rect(x1, 142, 320, 26), "Yanına aldıkların  (" + al.Count + ")", 20, Altin, TextAnchor.UpperLeft, true);
            int gozler = Mathf.Max(8, (al.Count + AyrilanSutun - 1) / AyrilanSutun * AyrilanSutun); float kk = gozler > 12 ? 48 : k;
            for (int i = 0; i < gozler; i++) if (Goz(new Rect(x1 + i % AyrilanSutun * (kk + ara), y0 + i / AyrilanSutun * (kk + ara), kk, kk), i < al.Count ? al[i] : null) > 0) geri = i;
            float y = y0 + Mathf.Ceil(gozler / (float)AyrilanSutun) * (kk + ara) + 8;
            Yazi(new Rect(x1, y, 320, 20), "Tıkla: al ya da geri bırak. İksirler her maçta hazır.", 13, Kagit); y += 26;
            string kay = ""; foreach (KeyValuePair<string, int> r in Sandik.Resources) { int t = TurNo(r.Key); kay += (kay.Length > 0 ? ", " : "") + (t < 0 ? r.Key : _v.Turler[t].ad) + " " + r.Value; }
            Yazi(new Rect(x1, y, 320, 20), "Çıkardığın kaynaklar", 14, Altin, TextAnchor.UpperLeft, true); Paragraf(x1, y + 20, 320, kay.Length == 0 ? "henüz yok" : kay, 13, Kagit);

            float x2 = Mathf.Max(x1 + 340, _gen - 330); var p = new Rect(x2, y0, 96, 96); Kutu(new Rect(p.x - 3, p.y - 3, 102, 102), Turuncu); PortreCiz(p, _secili);
            Yazi(new Rect(x2 + 110, y0 + 14, 200, 26), _v.Klaslar[_secili].ad, 22, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(x2 + 110, y0 + 44, 200, 22), _v.Klaslar[_secili].rol, 15, Kagit);
            Yazi(new Rect(x2, y0 + 108, 260, 20), "Blueprint’lerin: " + Esyam.Blueprints.Count, 14, Kagit);
            float m = y0 + 150; if (MenuSatiri(ref m, "Maça gir", x2, 250)) { MacaGir(); return; }
            if (MenuSatiri(ref m, "Karakter değiştir", x2, 250, 20)) SayfaSec(Sayfalar.Karakter);
            if (MenuSatiri(ref m, "Geri", x2, 250, 20)) SayfaSec(Sayfalar.Kok);
            if (tik >= 0) { if (Sandik.Pack(tik)) { SandikYaz(); _menuNot = ""; Cal(_sesTik, .5f); } else _menuNot = "Yanına daha fazla eşya sığmıyor"; }
            if (geri >= 0) { Sandik.Unpack(geri); SandikYaz(); _menuNot = ""; Cal(_sesTik, .4f); }
            if (_menuNot.Length > 0) Yazi(new Rect(x0, y0 + alan.height + 8, 600, 24), _menuNot, 16, AgYetmez);
            if (uzerinde != null) ItemTip(uzerinde, ipucuX > 330 ? ipucuX : ipucuX + k + 330, ipucuY, false);
        }

        // ------------------------------------------------------------------ sonuç
        private void SonucEkrani()
        {
            Kutu(new Rect(0, 0, _gen, _yuk), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, .86f)); float x = _gen / 2 - 340, y = 96;
            Yazi(new Rect(0, y, _gen, 60), _macCanli ? "Canlı çıktın" : "Öldün", 52, _macCanli ? Altin : AgYetmez, TextAnchor.UpperCenter, true); y += 72;
            Yazi(new Rect(0, y, _gen, 26), $"{(int)(_macSure / 60)} dk {(int)(_macSure % 60)} sn     Seviye {_macSeviye}     Temizlenen kamp {_macBiten}", 18, Kagit, TextAnchor.UpperCenter); y += 52;
            Yazi(new Rect(x, y, 680, 26), _macCanli ? "Sandığına girenler" : "Kaybettiklerin", 20, Altin, TextAnchor.UpperLeft, true); y += 34; ItemSettings uz = null; Vector2 yer = default;
            if (_macEsya.Count == 0) Yazi(new Rect(x, y, 680, 24), _macCanli ? "Eşya çıkarmadın" : "Üstünde eşya yoktu", 16, Kagit);
            for (int i = 0; i < _macEsya.Count; i++)
            {
                var k = new Rect(x + i % 10 * 68, y + i / 10 * 68, 62, 62); Kutu(k, Murekkep); Cerceve(k, _macEsya[i].CanRoll ? TierColor(_macEsya[i]) : Kagit, 2); ItemArt(Pad(k, 5), _macEsya[i]);
                if (k.Contains(Event.current.mousePosition)) { uz = _macEsya[i]; yer = new Vector2(k.x, k.center.y); }
            }
            y += Mathf.Max(1, (_macEsya.Count + 9) / 10) * 68 + 12;
            Yazi(new Rect(x, y, 680, 22), "Kaynaklar: " + _macKaynak, 16, Kagit); y += 28;
            if (_macPlan.Length > 0) { Yazi(new Rect(x, y, 680, 22), "Yeni blueprint: " + _macPlan, 16, Altin); y += 28; }
            if (!_macCanli) Yazi(new Rect(x, y, 680, 22), "Lobideki sandığın ve blueprint’lerin duruyor.", 16, Kagit);
            if (Dugme(new Rect(_gen / 2 - 130, _yuk - 110, 260, 50), "Lobiye dön", true, 20)) { LobiyeDon(); return; }
            if (uz != null) ItemTip(uz, yer.x > 330 ? yer.x : yer.x + 400, yer.y, false);
        }

        // ------------------------------------------------------------------ deneme: "mac lobi|gir|ayir <n>|geri <n>|bitir|ol|lobiye|durum"
        private string MacDene(string[] p)
        {
            switch (p.Length > 1 ? p[1] : "")
            {
                case "lobi": if (_ekran == Ekranlar.Film) MenuyuAc(); SayfaSec(Sayfalar.Lobi); break;
                case "gir": if (_ekran == Ekranlar.Film) MenuyuAc(); if (_ekran == Ekranlar.AnaMenu) MacaGir(); break;
                case "ayir": if (Sandik.Pack(int.Parse(p[2]))) SandikYaz(); break;
                case "geri": if (Sandik.Unpack(int.Parse(p[2]))) SandikYaz(); break;
                case "iksir": UseFlask(false); break;
                case "ol": _sim.Report(new RangedHit(RangedKind.FallingTree, Ben, Ben, _x / Olcek, -_y / Olcek, 9999)); break;
                case "lobiye": LobiyeDon(); break;
            }
            return $"ekran {_ekran}/{_sayfa} maç {_mac} sis {!_sisYok} görüş {_gorus:0} sandık {Sandik.Items.Count} ayrılan {Sandik.Packed.Count} yolda {Sandik.Away.Count} üstünde {Vault.Carried(Esyam).Count} eller {Esyam.Hands[0]?.Id ?? "-"} {Esyam.Hands[1]?.Id ?? "-"} yaratık {_v.Yaratiklar.Length} biten kamp {BitenKamp()} sayaç {(_sayacVar ? _sayac : -1):0.0} canlı {_macCanli} eşya {_macEsya.Count} plan [{_macPlan}] can {Benim.Health:0} yer {_x:0} {_y:0}";
        }
    }
}
