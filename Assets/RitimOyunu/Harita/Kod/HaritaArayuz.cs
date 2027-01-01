using System.Collections.Generic;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>Ekran yazıları, küçük harita, büyük harita, karakter seçme ve Tab ile açılan düğmeler. Deneme arayüzüdür.</summary>
    public sealed partial class HaritaOyun
    {
        private bool _panel;
        private Font _yazi; private Texture2D _sisDoku, _zeminRenk, _eriyen; private Color32[] _sisRenk; private float _sonMini = -1;
        private GUIStyle _st, _dg; private float _ol = 1, _gen, _yuk;
        private readonly List<Rect> _alan = new List<Rect>(), _alanEski = new List<Rect>();

        private static readonly Color Kagit = new Color32(217, 201, 163, 255), Altin = new Color32(243, 196, 138, 255), Murekkep = new Color32(29, 23, 18, 255), Turuncu = new Color32(224, 120, 58, 255);
        private static readonly string[] SimgeSira = { "baz", "cikis", "kaynak", "magara", "kamp", "boss", "cember", "harabe", "kule", "agac" };
        private const int SimgeKamp = 4; // SimgeSira'daki yeri

        private void ArayuzSil() { if (_sisDoku) Destroy(_sisDoku); if (_zeminRenk) Destroy(_zeminRenk); if (_eriyen) Destroy(_eriyen); if (_yazi) Destroy(_yazi); _st = null; }

        private bool ArayuzdeMi(Vector2 ekran)
        {
            var p = new Vector2(ekran.x / _ol, (Screen.height - ekran.y) / _ol);
            foreach (Rect r in _alanEski) if (r.Contains(p)) return true;
            return false;
        }

        private void Yazi(Rect r, string m, int boy, Color renk, TextAnchor hiza = TextAnchor.UpperLeft, bool kalin = false)
        {
            _st.fontSize = boy; _st.alignment = hiza; _st.fontStyle = kalin ? FontStyle.Bold : FontStyle.Normal;
            _st.normal.textColor = new Color(.06f, .05f, .04f, renk.a);
            for (int i = 0; i < 8; i++) GUI.Label(new Rect(r.x + Mathf.Cos(i * .785f) * 1.6f, r.y + Mathf.Sin(i * .785f) * 1.6f, r.width, r.height), m, _st);
            _st.normal.textColor = renk; GUI.Label(r, m, _st);
        }

        private void Kutu(Rect r, Color c) { Color e = GUI.color; GUI.color = c; GUI.DrawTexture(r, _zeminRenk); GUI.color = e; }
        private void Cerceve(Rect r, Color c, float k = 2)
        {
            Kutu(new Rect(r.x, r.y, r.width, k), c); Kutu(new Rect(r.x, r.yMax - k, r.width, k), c);
            Kutu(new Rect(r.x, r.y, k, r.height), c); Kutu(new Rect(r.xMax - k, r.y, k, r.height), c);
        }

        private bool Dugme(Rect r, string m, bool acik = false, int boy = 14)
        {
            _alan.Add(r); bool uz = r.Contains(Event.current.mousePosition);
            Kutu(r, Murekkep); Kutu(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), acik ? Turuncu : uz ? new Color32(236, 223, 189, 255) : Kagit);
            _dg.fontSize = boy; return GUI.Button(r, m, _dg);
        }

        private bool DugmeSira(ref float x, float y, string m, bool acik = false)
        {
            _dg.fontSize = 14; float w = _dg.CalcSize(new GUIContent(m)).x + 22;
            bool b = Dugme(new Rect(x, y, w, 36), m, acik); x += w + 8; return b;
        }

        private float SiraGen(params string[] m) { float t = -8; _dg.fontSize = 14; foreach (string s in m) t += _dg.CalcSize(new GUIContent(s)).x + 30; return t; }

        private void OnGUI()
        {
            if (_st == null || !_sisDoku || !_zeminRenk) // oynarken kod yenilenirse dokular gider
            {
                _yazi = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 16);
                _st = new GUIStyle { font = _yazi, wordWrap = false, clipping = TextClipping.Overflow };
                _dg = new GUIStyle { font = _yazi, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; _dg.normal.textColor = Murekkep;
                _zeminRenk = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave }; _zeminRenk.SetPixel(0, 0, Color.white); _zeminRenk.Apply();
                _eriyen = new Texture2D(64, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) _eriyen.SetPixel(i, 0, new Color(1, 1, 1, 1 - Yum(i / 63f))); _eriyen.Apply();
                _sisDoku = new Texture2D(SisN / 2, SisN / 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; _sisRenk = new Color32[SisN * SisN / 4];
            }
            bool oyunda = _ekran == Ekranlar.Oyun;
            _ol = oyunda ? Mathf.Max(.6f, Screen.height / 800f) * _arayuzBoy / 100f : Screen.height / 800f; _gen = Screen.width / _ol; _yuk = Screen.height / _ol;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_ol, _ol, 1));
            if (Event.current.type == EventType.Repaint) { _alanEski.Clear(); _alanEski.AddRange(_alan); }
            _alan.Clear();
            if (_ekran == Ekranlar.Yukleme) { YuklemeEkrani(); return; }
            if (_ekran == Ekranlar.Film) { FilmEkrani(); return; }
            if (_ekran == Ekranlar.Sonuc) { SonucEkrani(); return; }
            if (!oyunda) { if (_hazir) MenuEkrani(); return; }
            if (Event.current.type == EventType.Repaint && _t - _sonMini > .3f) { _sonMini = _t; SisCiz(); }
            if (_agac) { AgacEkrani(); return; }
            if (_cantaAcik) { CantaEkrani(); return; }
            if (_harita) BuyukHarita(); else { Isaretler(); if (!Online) KoyInsaat(); DovusArayuz(); TaretArayuz(); KampArayuz(); AgacArayuz(); KucukHarita(); Bilgi(); Karakterler(); if (Online) OdaArayuz(); else KoyMenu(); EsyaArayuz(); SilahPaneli(); BeceriArayuz(); }
            Panel();
        }

        // ---- üstteki yazılar ----
        private void Bilgi()
        {
            var r = new Rect(0, 10, _gen, 40);
            string ad = _v.Bolgeler[_v.Bolge(_x, _y)].ad;
            Yazi(r, ad, 30, Kagit, TextAnchor.UpperCenter, true); r.y += 40;
            string ne = Neresi(); if (ne.Length > 0) { Yazi(r, ne, 17, Altin, TextAnchor.UpperCenter); r.y += 24; }
            if (_mesaj.Length > 0) { Yazi(r, _mesaj, 17, new Color32(233, 224, 198, 255), TextAnchor.UpperCenter); r.y += 24; }
            string bas = BaskinYazi(); if (bas.Length > 0) { Yazi(r, bas, 17, new Color32(255, 138, 74, 255), TextAnchor.UpperCenter, true); r.y += 24; }
            string d = _bakan.Count > 0 ? "Yaratıklar seni gördü" : _gizli ? Benim.InCover ? "Çalıdasın, görünmüyorsun" : "Dumanın içindesin, görünmüyorsun" : Benim.InCover ? "Çalıdasın ama görünüyorsun" : _yakinMob ? "Saklanıyorsun, seni göremiyorlar" : "";
            if (d.Length > 0) Yazi(r, d, 17, _bakan.Count > 0 ? new Color32(255, 138, 74, 255) : new Color32(169, 211, 160, 255), TextAnchor.UpperCenter);
            Yazi(new Rect(12, 10, 200, 20), "Çanta", 15, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(12, 29, 300, 20), Liste(_canta), 14, Kagit);
            Yazi(new Rect(12, 50, 200, 20), "Base deposu", 15, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(12, 69, 420, 20), Online ? "odada kapalı" : DepoYazi(), 14, Kagit);
            Yazi(new Rect(12, 90, 420, 20), _mac ? "" : "Haritadan çıkardığın: " + Liste(_depo), 12, Alfa(Kagit, .8f));
        }

        private string Liste(int[] c)
        {
            string s = ""; for (int i = 0; i < _v.Turler.Length; i++) if (c[i] > 0) s += (s.Length > 0 ? ", " : "") + _v.Turler[i].ad + " " + c[i];
            return s.Length > 0 ? s : "boş";
        }

        private string Neresi()
        {
            string ne = ""; float m = 4;
            foreach (Yer p in _v.Yerler)
            {
                float d = Uz(p.x - _x, p.y - _y) - p.r; if (d >= m) continue; m = d;
                ne = p.t == "baz" ? p.no == _ben ? "Senin base’in, çıkış kapısı kuzey ucunda" : p.ad + " (başka oyuncu)"
                    : p.t == "cikis" ? p.ad + ", ortak çıkış, " + (Acik(p) ? "şu an açık" : "şu an kapalı") : p.ad + (p.zor > 0 ? ", zorluk " + p.zor + "/5" : "") + BossDurumu(p);
            }
            foreach (Kaynak p in _v.Kaynaklar)
            {
                float d = Uz(p.x - _x, p.y - _y) - p.r; if (d >= m) continue; m = d;
                ne = p.Yatak != null ? YatakAd[p.Yatak.Size] + ", " + (p.Yatak.Left > 0 ? p.Yatak.Left + " altın kaldı" : "tükenmiş") : _v.Turler[p.tur].ad + " noktası, " + (p.mik > 0 ? p.mik + " kaldı" : "tükenmiş");
            }
            foreach (KampYeri k in _savasKamp) if (Icinde(k.Yer, _x, _y, 2)) ne = "Kamp, zorluk " + k.S.Tier + "/5, " + SavasDurumu().ToLower(new System.Globalization.CultureInfo("tr-TR"));
            return ne;
        }

        // ---- dünyadaki işaretler ----
        private Vector2 Ekran(float x, float y, float z) { Vector3 p = kamera.WorldToScreenPoint(Dunya(x, y, z)); return new Vector2(p.x / _ol, (Screen.height - p.y) / _ol); }
        private void Isaretler()
        {
            foreach (Yaratik m in _v.Yaratiklar)
            {
                bool gozcu = m.C.Mood == Mood.Track || m.C.Mood == Mood.Found || m.C.Mood == Mood.Report; // kesilmezse sürüyü getirecek
                if (!m.C.IsAlive || m.C.IsShow || !gozcu && !m.C.ShowsNotice || !Gorur(m.gx, m.gy)) continue;
                Vector2 p = Ekran(m.gx, m.gy, _v.Yukseklik(m.gx, m.gy) + m.Tepe + .4f);
                Yazi(new Rect(p.x - 20, p.y - (gozcu ? 34 : 26), 40, 30), "!", gozcu ? 38 : 28, gozcu ? new Color32(255, 60, 40, 255) : new Color32(255, 122, 46, 255), TextAnchor.UpperCenter, true);
            }
            OrtakYazi();
            if (!_dizili) return;
            for (int i = 0; i < KlasSayi; i++) { Vector2 d = DizYer(i); if (!Gorur(d.x, d.y)) continue; Vector2 p = Ekran(d.x, d.y, _v.Yukseklik(d.x, d.y) - .35f); Yazi(new Rect(p.x - 80, p.y + 2, 160, 20), _v.Klaslar[i].ad, 13, Kagit, TextAnchor.UpperCenter, true); }
        }

        // ---- haritalar ----
        private void SisCiz()
        {
            const int G = SisN / 2; float cx = _x / SisK / 2, cy = _y / SisK / 2, R = _gorus * .92f / SisK / 2; R *= R; // ekrana yarı incelikte
            for (int j = 0; j < G; j++)
            {
                int o = (G - 1 - j) * G, k = j * 2 * SisN; float dy = (j - cy) * (j - cy);
                for (int i = 0; i < G; i++, k += 2) _sisRenk[o + i] = new Color32(9, 11, 14, (i - cx) * (i - cx) + dy < R ? (byte)0 : (byte)(255 - _sis[k] * 135 / 255));
            }
            _sisDoku.SetPixels32(_sisRenk); _sisDoku.Apply(false);
        }

        private void Simge(int hucre, float x, float y, float s, float alfa)
        {
            GUI.color = new Color(1, 1, 1, alfa);
            GUI.DrawTextureWithTexCoords(new Rect(x - s, y - s, s * 2, s * 2), _c.Simgeler, new Rect(hucre % 8 / 8f, 1 - (hucre / 8 + 1) / 8f, 1 / 8f, 1 / 8f));
            GUI.color = Color.white;
        }

        private void HaritaIsaret(float x, float y, float s, float q, float sinir = float.MaxValue)
        {
            bool Disarida(float a, float b) { a = x + a / N * s; b = y + b / N * s; return a < -20 || b < -20 || a > sinir || b > sinir; } // küçük haritada görünmeyen simge çizilmez
            foreach (Kaynak p in _v.Kaynaklar)
                if ((_sisYok || p.kesif) && !Disarida(p.x, p.y)) Simge(((_sisYok ? p.mik : p.gMik) == 0 ? 40 : 24) + p.tur, x + p.x / N * s, y + p.y / N * s, q * (p.Yatak == null ? .85f : .85f + p.Yatak.Size * .35f), Gorur(p.x, p.y) ? 1 : .62f);
            foreach (Yer p in _v.Yerler)
            {
                if (!_sisYok && !p.kesif && !(_mac && p.t == "cikis") || Disarida(p.x, p.y)) continue;
                int no = p.t == "baz" ? 16 + p.no : p.t == "cikis" && !(_sisYok || _mac ? Acik(p) : p.gAcik) ? 10 : System.Array.IndexOf(SimgeSira, p.t);
                Simge(no, x + p.x / N * s, y + p.y / N * s, q * (p.t == "baz" ? 1.9f : 1.5f), BossYenildi(p) ? .3f : Gorur(p.x, p.y, p.r) ? 1 : .62f);
            }
            foreach (KampYeri k in _savasKamp) // dalgalı kamp: kızıl çerçeveli kamp simgesi, biteni soluk
            {
                float X = k.S.Plan.GateX, Y = k.S.Plan.Yard.MinY; if (!_sisYok && k != _macKamp && _sis[(int)(Y / SisK) * SisN + (int)(X / SisK)] < 128 || Disarida(X, Y)) continue;
                float a = x + X / N * s, b = y + Y / N * s, w = q * 1.6f; bool bitti = k.S.Stage == CampStage.Open; Simge(SimgeKamp, a, b, w, bitti ? .4f : 1); Cerceve(new Rect(a - w, b - w, w * 2, w * 2), bitti ? new Color(.6f, .6f, .6f, .5f) : Isaret, 1.5f);
            }
            if (Zindan && !_koruyucu.IsCleared) Simge(System.Array.IndexOf(SimgeSira, "boss"), x + _zindanYer.x / N * s, y + _zindanYer.y / N * s, q * 1.9f, 1);
            if (Koyum == null) return;
            float kx = x + (float)Koyum.Grid.CentreX / N * s, ky = y + (float)Koyum.Grid.CentreY / N * s, kq = q * 1.9f;
            Simge(16 + _ben, kx, ky, kq, 1); Cerceve(new Rect(kx - kq, ky - kq, kq * 2, kq * 2), Turuncu, 1.5f); // Köyün: çerçeveli kamp simgesi
        }

        private void KucukHarita()
        {
            const float s = 172, al = 260; var r = new Rect(_gen - s - 12, 12, s, s); _alan.Add(r);
            Kutu(r, new Color32(9, 11, 14, 255)); GUI.BeginGroup(r);
            float S = s * N / al, X = s / 2 - _x / N * S, Y = s / 2 - _y / N * S; var h = new Rect(X, Y, S, S);
            GUI.DrawTexture(h, _c.KucukHarita); if (!_sisYok) GUI.DrawTexture(h, _sisDoku);
            HaritaIsaret(X, Y, S, 6, s + 20); Simge(11, s / 2, s / 2, 8, 1);
            GUI.EndGroup(); Cerceve(r, new Color32(201, 182, 134, 255));
        }

        private void BuyukHarita()
        {
            Kutu(new Rect(0, 0, _gen, _yuk), new Color(.03f, .04f, .043f, .88f));
            float s = Mathf.Min(_gen * .95f, _yuk - 80); var r = new Rect((_gen - s) / 2, 12, s, s);
            GUI.DrawTexture(r, _c.KucukHarita); if (!_sisYok) GUI.DrawTexture(r, _sisDoku);
            Cerceve(r, new Color32(201, 182, 134, 255)); HaritaIsaret(r.x, r.y, s, Mathf.Max(5, s * .0105f));
            var yz = new HashSet<string>();
            foreach (Adli b in _v.Bolgeler)
            {
                if (yz.Contains(b.ad)) continue; bool g = _sisYok;
                for (int i = 0; i < 9 && !g; i++) g = _sis[Mathf.Clamp((int)(b.y / SisK) + (i / 3 - 1) * 12, 0, SisN - 1) * SisN + Mathf.Clamp((int)(b.x / SisK) + (i % 3 - 1) * 12, 0, SisN - 1)] > 120;
                if (!g) continue; yz.Add(b.ad);
                Yazi(new Rect(r.x + b.x / N * s - 150, r.y + b.y / N * s - 12, 300, 24), b.ad, 17, new Color32(244, 233, 202, 255), TextAnchor.MiddleCenter, true);
            }
            Simge(11, r.x + _x / N * s, r.y + _y / N * s, 10, 1);
            Event e = Event.current;
            if (_mac) return;
            IsinlanmaListesi(r);
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { Isinlan((e.mousePosition.x - r.x) / s * N, (e.mousePosition.y - r.y) / s * N); e.Use(); }
        }

        // ---- karakter seçme ----
        private void Karakterler()
        {
            if (_mac) { MacPaneli(); return; }
            var r = new Rect(12, 150, 168, 329); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            Yazi(new Rect(22, 157, 150, 20), _v.Klaslar[_secili].ad, 16, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(22, 178, 150, 18), _v.Klaslar[_secili].rol, 13, Kagit);
            for (int i = 0; i < KlasSayi; i++)
            {
                var k = new Rect(20 + i % 4 * 39, 201 + i / 4 * 39, 35, 35);
                Kutu(new Rect(k.x - 2, k.y - 2, 39, 39), i == _secili ? Turuncu : Murekkep); Kutu(k, new Color32(74, 74, 54, 255));
                if (i < KlasKahin) GUI.DrawTextureWithTexCoords(k, _c.Yuzler, new Rect(i / 8f, 0, 1 / 8f, 1)); else PortreCiz(k, i, true);
                Yazi(new Rect(k.x, k.y, 34, 35), "F" + (i + 1), 11, Color.white, TextAnchor.LowerRight, true);
                if (GUI.Button(k, GUIContent.none, GUIStyle.none)) KarakterSec(i);
            }
            if (Dugme(new Rect(20, 324, 152, 32), "Hepsini yan yana diz", _dizili, 13))
            {
                _dizili = !_dizili; if (_dizili) { Yer b = _v.Bazlar[_ben]; Git(b.x - 1.6f, b.y - .2f); Mesaj("Bütün karakterler base’inde dizildi"); }
            }
            if (Dugme(new Rect(20, 362, 152, 32), "Gece kenar ışığı", _kenar, 13)) { _kenar = !_kenar; AyarYaz(); }
            if (Dugme(new Rect(20, 400, 152, 32), Agacim.Free > 0 ? "Yetenekler (P): " + Agacim.Free : "Yetenekler (P)", Agacim.Free > 0, 13)) AgacAcKapa();
            if (Dugme(new Rect(20, 438, 74, 32), "+1 seviye", false, 13)) SeviyeKomut(HeroAction.GainLevels, 1); // deneme: oyunda tecrübe toplarıyla gelir
            if (Dugme(new Rect(98, 438, 74, 32), "+5 seviye", false, 13)) SeviyeKomut(HeroAction.GainLevels, 5);
        }

        // ---- alttaki düğmeler ("i") ----
        private void Panel()
        {
            string ey = _harita || _sayacVar ? null : Eylem(out _, out _, out _); float y = _yuk - 48;
            if (_harita) { if (Dugme(new Rect(_gen / 2 - 100, y, 200, 38), "Haritayı kapat (M)")) _harita = false; return; }
            if (_mac) { MacDugmeleri(ey); return; }
            if (Dugme(new Rect(_gen - 184, 192, 172, 34), "Işınlan (M)")) _harita = true;
            if (Dugme(new Rect(12, y - 4, 44, 44), "Tab", _panel, 14)) _panel = !_panel;
            if (_panel)
            {
                string saatY = _hUz > 120 ? "Yakından bak" : "Uzaktan bak", sisY = _sisYok ? "Sisi geri getir" : "Sisi kaldır (test)", ak = saatAksin ? "Saati durdur" : "Saati akıt";
                float x = (_gen - SiraGen("Harita (M)", "Döndür Q", "Döndür E", saatY, "Başka base’den başla", sisY)) / 2;
                if (DugmeSira(ref x, y, "Harita (M)")) _harita = true;
                if (DugmeSira(ref x, y, "Döndür Q")) _hAci -= Mathf.PI / 4;
                if (DugmeSira(ref x, y, "Döndür E")) _hAci += Mathf.PI / 4;
                if (DugmeSira(ref x, y, saatY)) _hUz = _hUz > 120 ? 100 : 170;
                if (DugmeSira(ref x, y, "Başka base’den başla") && !Online) BaskaBase();
                if (DugmeSira(ref x, y, sisY, _sisYok)) SisAcKapa();
                y -= 44; x = (_gen - SiraGen(ak, "Gece ve gündüz", "Hep gündüz", "Hep gece") - 338) / 2;
                if (DugmeSira(ref x, y, ak)) saatAksin = !saatAksin;
                Yazi(new Rect(x + 6, y + 8, 100, 24), $"Saat {(int)saat % 24:00}:{(int)(saat % 1 * 60):00}", 16, Kagit);
                var sr = new Rect(x + 110, y + 12, 220, 18); _alan.Add(new Rect(sr.x, sr.y - 10, sr.width, 38)); 
                float yeni = GUI.HorizontalSlider(sr, saat, 0, 23.99f);
                if (yeni != saat) { saat = yeni; if (_isik != Isiklama.Dongu) IsikSec(Isiklama.Dongu); } // saati elle seçen onu görmek ister
                x += 346;
                if (DugmeSira(ref x, y, "Gece ve gündüz", _isik == Isiklama.Dongu)) IsikSec(Isiklama.Dongu);
                if (DugmeSira(ref x, y, "Hep gündüz", _isik == Isiklama.Gunduz)) IsikSec(Isiklama.Gunduz);
                if (DugmeSira(ref x, y, "Hep gece", _isik == Isiklama.Gece)) IsikSec(Isiklama.Gece);
                string[] ad = { "saldiri", "dash", "darbe-alma", "olme" }, yz = { "Saldır (sol tık)", "Dash (Boşluk)", "Darbe al (H)", "Öl / kalk (K)" };
                y -= 44; x = (_gen - SiraGen(yz) - 130) / 2;
                for (int i = 0; i < ad.Length; i++) if (DugmeSira(ref x, y, yz[i])) HareketYap(ad[i]);
                if (DugmeSira(ref x, y, "Koş (Shift)", _kosDugme)) _kosDugme = !_kosDugme;
                y -= 28; Yazi(new Rect(0, y, _gen, 22), "Yürü WASD, ağır saldırı sol tıkı basılı tut, atılarak saldırı Boşluk + sol tık, blok sağ tık, saldırıyı iptal hazırlıkta sağ tık, topla / ağaç kes / kullan F, yetenekler 1-4, yetenek ağacı P, karakter F1-F10, yakınlaş fare tekerleği", 14, Kagit, TextAnchor.UpperCenter);
            }
            if (ey != null && Dugme(new Rect(_gen / 2 - 125, y - (_panel ? 50 : 4), 250, 42), ey, true, ey.Length > 26 ? 15 : 18)) EylemYap();
        }
    }
}
