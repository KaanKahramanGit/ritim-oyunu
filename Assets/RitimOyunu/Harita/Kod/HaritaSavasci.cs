using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>Karakterlerin animasyonları ve 360 derece yönü.</summary>
    public sealed partial class HaritaOyun
    {
        private string _ad = "bekleme";
        private float _an, _yol, _faz;       // _an: hareket içinde geçen süre (ms)
        private int _yon = 1;                            // 0 yan, 1 ön, 2 arka
        private float _dx, _dy = 1, _ex, _ey = -1;       // yön: haritada ve ekranda
        private bool _sol, _kosTus, _kosDugme;
        private Vector2 _fare; private bool _fareVar;

        private string Atak => _v.KlasAni[_secili].saldiri;
        private Hareket H(string ad) => _v.Ani[_secili][ad];
        private float Oran { get { Hareket A = H(_ad); return Mathf.Clamp(_an / (A.n * A.ms), 0, .999f); } }
        private bool Serbest => _ad == "bekleme" || _ad == "yurume" || _ad == "kosma" || _ad == "egilme"; // eğilme: çalıda gizli dururken

        private void HareketYap(string ad)
        {
            if (SayfaAcik) return;
            if (ad == "saldiri") { SaldiriBas(); return; }
            if (ad == "dash") { DodgeBas(0, 0); return; }
            if (DovusMesgul) return;
            if (_ad == "olme") { if (_an > 1000) { _ad = "bekleme"; _an = 0; } return; }
            _ad = ad; _an = 0;
        }

        /// <summary>Çizim en yakın görünüşü seçer; vuruş ve hareket tam açıyı kullanır.</summary>
        private void Bak(float sx, float sy)
        {
            float q = Uz(sx, sy); if (q < .001f) return;
            sx /= q; sy /= q; float c = Mathf.Cos(_aci), s = Mathf.Sin(_aci);
            _ex = sx; _ey = sy; _dx = c * sx + s * sy; _dy = s * sx - c * sy;
            _yon = Mathf.Abs(sx) >= Mathf.Abs(sy) * .75f ? 0 : sy > 0 ? 2 : 1;
            if (Mathf.Abs(sx) > .1f) _sol = sx < 0;
        }

        /// <summary>Farenin karaktere göre ekrandaki yönü. Yüzü çevirmez; hamlenin yönünü seçer.</summary>
        private bool FareYonu(out float a, out float b)
        {
            a = b = 0; if (!_fareVar) return false;
            Vector3 p = kamera.WorldToScreenPoint(Dunya(_x, _y, _h + 1));
            a = _fare.x - p.x; b = (_fare.y - p.y) / .745f;
            _nisan = Uz(a, b) / (Screen.height * .5f) * Mathf.Tan(YariAci) * _uz;
            return Uz(a, b) > 18;
        }

        private float Yol(float hiz) => YolYon(new Vector2(_dx, _dy), hiz);

        private void AniHareket(float sx, float sy, float l)
        {
            bool yur = l > .15f && !SayfaAcik;
            if (DovusHareketi(sx, sy, yur)) return;
            if (KesiyorMu) { _adim = 0; return; } // ağaç keserken yerinde durur, animasyonu KesAdim verir
            bool kos = (_kosTus || _kosDugme) && (!yur || Kosabilir()); if (_kare != null && yur && (_kosTus || _kosDugme)) _kare.Ran = true;
            if (yur && Serbest && !YuzKilitli) Bak(sx, sy);
            Hareket A = H(_ad); float top = A.n * A.ms, f = _an / top;
            _adim = 0; _an += _dt * 1000;
            if (Serbest)
            {
                if (yur)
                {
                    string ad = kos ? "kosma" : "yurume";
                    if (_ad != ad) { _ad = ad; _an = 0; }
                    _yol += YolYon(YanindanGec(_yan, _x, _y, YuzKilitli ? EkranHarita(sx, sy).normalized : new Vector2(_dx, _dy), Govde), (kos ? KosHizi(_secili) : YuruHizi(_secili)) * (float)_sim.MoveScale(Ben) * Mathf.Min(1, l)); // kareyi yürünen mesafe seçer: ayak kaymaz
                    _faz = Mathf.Repeat(_yol / (ad == "kosma" ? 10.5f : 5.8f), 1);
                    _adim = _faz * 6.2832f + .001f;
                }
                else
                {
                    string ad = Benim.IsHidden ? "egilme" : "bekleme";
                    if (_ad != ad) { _ad = ad; _an = 0; _yol = 0; }
                    if (ad == "egilme" && _an >= 6 * H(ad).ms) _an = 3 * H(ad).ms; // çömelmiş bekler
                }
            }
            else if (_ad == "darbe-alma" && f > .1f && f < .35f) Yol(-5);
            if (!Serbest && _ad != "olme" && _an >= top) { _ad = "bekleme"; _an = 0; }
        }

        private int KareNo()
        {
            Hareket A = H(_ad); int k;
            if (_ad == "yurume" || _ad == "kosma") k = Mathf.Min(A.n - 1, (int)(_faz * A.n));
            else if (_ad == "bekleme") k = (int)(_an / A.ms) % A.n;
            else k = Mathf.Min(A.n - 1, (int)(_an / A.ms));
            return Tutus(_secili, Benim, _ad).Yon(_yon)[k];
        }

        /// <summary>Yandan çizimler çapraz giderken o yöne doğru eğilir.</summary>
        private float Egim()
        {
            float K = _ad == "dash" ? .42f : _ad == Atak && _secili != 5 ? .24f : _ad == "kosma" ? .12f : 0;
            if (_yon != 0 || K == 0) return 0;
            float F = _an / H(_ad).ms, G = _ad == "kosma" ? 1 : Mathf.Clamp01(Mathf.Min(F - 1, 6.6f - F));
            return Mathf.Atan2(_ey, Mathf.Abs(_ex)) * K * G * (_sol ? -1 : 1);
        }

        private readonly List<Vector3> _a = new List<Vector3>(), _b = new List<Vector3>();
        private void Serit(int n, System.Func<float, Vector3> x, System.Func<float, Vector3> y, Color r)
        {
            _a.Clear(); _b.Clear();
            for (int i = 0; i <= n; i++) { _a.Add(x(i / (float)n)); _b.Add(y(i / (float)n)); }
            _c.Iz.Serit(_a, _b, r);
        }

        private void IzDiz()
        {
            _c.Iz.Basla();
            if (!_harita)
            {
                // izi çizilen: önce sen, sonra ötekiler
                float ox = _x, oy = _y, oh = _h, odx = _dx, ody = _dy, oan = _an / H(_ad).ms, agirlik = Benim.IsHeavy ? 1.6f : 1; // ağır saldırının izi kalındır
                Vector3 P(float f, float R, float h)
                {
                    float c = Mathf.Cos(f), s = Mathf.Sin(f), x = ox + (odx * c - ody * s) * R, y = oy + (ody * c + odx * s) * R;
                    return Dunya(x, y, h < 0 ? _v.Yukseklik(x, y) + .08f : oh + h);
                }
                var koyu = new Color(.09f, .07f, .055f, .75f);
                float e = _yon == 2 ? 3.9f : 0, w = e > 0 ? .075f : .17f;
                for (int tur = _ad == "olme" ? 2 : 0; tur < 2; tur++)
                {
                    float g = tur == 0 ? .09f : 0; Color r = tur == 0 ? koyu : new Color(.914f, .851f, .682f, .8f);
                    Vector3 uc = P(0, 2.95f + e + g * 1.6f, -1), ic = P(0, 2.38f + e - g, -1);
                    foreach (int y in new[] { -1, 1 })
                    {
                        Vector3 yan = P(y * (w + g / (2.15f + e)), 2.15f + e - g, -1);
                        Serit(1, q => q < .5f ? uc : yan, q => ic, r);
                    }
                }
                // yakın dövüş izi: Savaşçı ve Koruyucu tek, Suikastçı iki çapraz, Usta ağır
                void Kavis(float gec, float R, float kal, int y, float yari, float hh)
                {
                    float p = (oan - gec) / 2.6f; if (p <= 0 || p >= 1) return;
                    float E = 1 - Mathf.Pow(1 - Mathf.Min(1, p * 2.2f), 2), bas = yari - 2 * yari * E, son = Mathf.Min(yari, bas + 2 * yari * (1 - Mathf.Max(0, p - .5f) * .9f)), alfa = Mathf.Min(1, (1 - p) * 2) * .8f;
                    float Aci(float k) => y * (son + (bas - son) * k);
                    float En(float k) => kal * agirlik * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(k, 1.35f))), .8f);
                    Serit(20, k => P(Aci(k), R + .06f, hh), k => P(Aci(k), R - .06f - En(k), hh), new Color(.09f, .07f, .055f, alfa));
                    Serit(20, k => P(Aci(k), R, hh), k => P(Aci(k), R - En(k), hh), new Color(.851f, .627f, .4f, alfa));
                    Serit(20, k => P(Aci(k), R, hh), k => P(Aci(k), R - En(k) * .55f, hh), new Color(1, .945f, .812f, alfa));
                }
                void Vurus(int kim, int klas)
                {
                    klas = Benzer(klas);
                    // silahın izinin ucu, silahın gerçek menzilidir
                    if (_sim.Fighters[kim].Weapon != null) { if (_izMenzil[kim] > 0) Kavis(klas == 3 ? 2.4f : 3.4f, _izMenzil[kim], 1.2f, 1, _izYari[kim], 1.3f); return; }
                    if (klas == 0) Kavis(3.4f, 4.6f, 1.35f, 1, 1.4f, 1.3f);
                    if (klas == 1) Kavis(3.3f, 4.1f, 1.5f, 1, 1.0f, 1.1f);
                    if (klas == 2) { Kavis(3.0f, 3.5f, .7f, 1, 1.2f, 1.7f); Kavis(3.7f, 3.8f, .7f, -1, 1.2f, 1.0f); }
                    if (klas == 7) Kavis(3.3f, 4.2f, 1.7f, 1, .8f, 1.0f);
                }
                // blok animasyonu gelene kadar kalkanın koruduğu yay; arkaya dönerken soluk, çünkü henüz korumaz
                void Kalkan(Fighter f)
                {
                    if (!f.IsBlocking) return;
                    Vector2 d = Yonu(f.ActionDirection); odx = d.x; ody = d.y;
                    float alfa = f.IsTurningBack ? .25f : .7f, yari = (float)dovusAyari.Combat.BlockArc * Mathf.Deg2Rad / 2;
                    Serit(14, k => P((k * 2 - 1) * yari, 2.2f, 2.7f), k => P((k * 2 - 1) * yari, 2.2f, .7f), new Color(.09f, .07f, .055f, alfa * .6f));
                    Serit(14, k => P((k * 2 - 1) * yari * .96f, 2.2f, 2.55f), k => P((k * 2 - 1) * yari * .96f, 2.2f, .85f), new Color(.85f, .76f, .58f, alfa * .6f));
                }
                if (_ad == Atak && Benim.Phase != FighterPhase.Windup && Benim.Casting == null) Vurus(Ben, _secili); // iz, darbe çıkmadan görünmez; yeteneklerin izi HaritaBeceri.cs dosyasında
                Kalkan(Benim);
                foreach (Rakip r in _otekiler)
                {
                    if (!Gorunur(r.Id)) continue;
                    Fighter f = _sim.Fighters[r.Id]; ox = r.GX; oy = r.GY; oh = _v.Yukseklik(ox, oy); odx = r.Dx; ody = r.Dy;
                    DovusKare(f, r.Klas, false, out string ad, out float an); oan = an / _v.Ani[r.Klas][ad].ms; agirlik = f.IsHeavy ? 1.6f : 1;
                    if (ad == _v.KlasAni[r.Klas].saldiri && f.Phase != FighterPhase.Windup && f.Casting == null) Vurus(r.Id, r.Klas);
                    Kalkan(f);
                }
            }
            _c.Iz.Bitir();
        }
    }
}
