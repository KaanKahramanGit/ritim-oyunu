using System.Collections.Generic;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>Karakterlerin animasyonları ve 360 derece yönü.</summary>
    public sealed partial class HaritaOyun
    {
        private string _ad = "bekleme", _sira;
        private float _an, _yol, _faz, _siraSure;       // _an: hareket içinde geçen süre (ms)
        private int _yon = 1;                            // 0 yan, 1 ön, 2 arka
        private float _dx, _dy = 1, _ex, _ey = -1;       // yön: haritada ve ekranda
        private bool _sol, _vurdu, _egilBas, _kosTus, _kosDugme;
        private Vector2 _fare; private bool _fareVar; private float _fareYol;

        private string Atak => _v.KlasAni[_secili].saldiri;
        private Hareket H(string ad) => _v.Ani[_secili][ad];
        private float Oran { get { Hareket A = H(_ad); return Mathf.Clamp(_an / (A.n * A.ms), 0, .999f); } }
        private bool Serbest => _ad == "bekleme" || _ad == "yurume" || _ad == "kosma";

        private void HareketYap(string ad)
        {
            if (_harita) return;
            if (ad == "saldiri") ad = Atak;
            if (_ad == "olme") { if (_an > 1000) { _ad = "bekleme"; _an = 0; } return; }
            if (!Serbest && ad != "olme" && ad != "darbe-alma") { _sira = ad; _siraSure = 350; return; }
            _ad = ad; _an = 0; _vurdu = false;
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

        private void FareyeBak()
        {
            if (!_fareVar) return;
            Vector3 p = kamera.WorldToScreenPoint(Dunya(_x, _y, _h + 1));
            float a = _fare.x - p.x, b = (_fare.y - p.y) / .745f;
            _nisan = Uz(a, b) / (Screen.height * .5f) * Mathf.Tan(YariAci) * _uz;
            if (Uz(a, b) > 18) Bak(a, b);
        }

        private float Yol(float hiz)
        {
            float ox = _x, oy = _y; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(hiz) * _dt / .4f));
            for (int i = 0; i < n; i++) Yuru(_dx * hiz * _dt / n, _dy * hiz * _dt / n);
            return Uz(_x - ox, _y - oy);
        }

        private void AniHareket(float sx, float sy, float l)
        {
            bool kos = _kosTus || _kosDugme, yur = l > .15f && !_harita;
            if (yur) { _fareYol = 0; _nisan = 9; if (Serbest || _ad == "ziplama") Bak(sx, sy); }
            else if (Serbest && _fareYol > 25 && !DenemeSuruyor) FareyeBak();
            Hareket A = H(_ad); float top = A.n * A.ms, f = _an / top;
            _adim = 0; _an += _dt * 1000;
            if (_sira != null && (_siraSure -= _dt * 1000) < 0) _sira = null;
            if (Serbest)
            {
                if (yur)
                {
                    string ad = kos || _sisYok ? "kosma" : "yurume";
                    if (_ad != ad) { _ad = ad; _an = 0; }
                    _yol += Yol((_sisYok ? 45 : kos ? 15.5f * Mathf.Sqrt(110f / H("yurume").ms) : 8 * 110f / H("yurume").ms) * Mathf.Min(1, l)); // kareyi yürünen mesafe seçer: ayak kaymaz
                    _faz = Mathf.Repeat(_yol / (ad == "kosma" ? _sisYok ? 22 : 10.5f : 5.8f), 1);
                    _adim = _faz * 6.2832f + .001f;
                }
                else if (_ad != "bekleme") { _ad = "bekleme"; _an = 0; _yol = 0; }
            }
            else switch (_ad)
            {
                case "ziplama": if (yur) Yol(kos ? 13 : 7); break;
                case "takla": if (f > .12f && f < .86f) Yol(16); break;
                case "dash": if (f > .2f && f < .72f) Yol(32); break;
                case "darbe-alma": if (f > .1f && f < .35f) Yol(-5); break;
                case "kilic-vurusu":
                case "oto-atak":
                    float k = _an / A.ms, atil = Atilma[_secili];
                    if (k > 3.2f && k < 4.6f && atil > 0) Yol(atil); else if (yur && (k < 3.2f || atil == 0)) Yol(atil == 0 ? 4 : kos ? 9 : 5);
                    if (!_vurdu && k > (_secili == 3 ? 3 : 4)) { _vurdu = true; Vurus(); }
                    break;
            }
            if (_ad == "egilme" && _egilBas && _an >= 6 * A.ms) _an = 3 * A.ms;
            if (!Serbest && _ad != "olme" && _an >= top)
            {
                _ad = "bekleme"; _an = 0;
                if (_sira == null) return;
                string h = _sira; _sira = null;
                if (yur) Bak(sx, sy); else if (h == Atak) { _fareYol = 0; FareyeBak(); }
                HareketYap(h);
            }
        }

        private int KareNo()
        {
            Hareket A = H(_ad); int k;
            if (_ad == "yurume" || _ad == "kosma") k = Mathf.Min(A.n - 1, (int)(_faz * A.n));
            else if (_ad == "bekleme") k = (int)(_an / A.ms) % A.n;
            else k = Mathf.Min(A.n - 1, (int)(_an / A.ms));
            return A.Yon(_yon)[k];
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
            if (_ad != "olme" && !_harita)
            {
                Vector3 P(float f, float R, float h)
                {
                    float c = Mathf.Cos(f), s = Mathf.Sin(f), x = _x + (_dx * c - _dy * s) * R, y = _y + (_dy * c + _dx * s) * R;
                    return Dunya(x, y, h < 0 ? _v.Yukseklik(x, y) + .08f : _h + h);
                }
                var koyu = new Color(.09f, .07f, .055f, .75f);
                float e = _yon == 2 ? 3.9f : 0, w = e > 0 ? .075f : .17f;
                for (int tur = 0; tur < 2; tur++)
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
                    float p = (_an / H(_ad).ms - gec) / 2.6f; if (p <= 0 || p >= 1) return;
                    float E = 1 - Mathf.Pow(1 - Mathf.Min(1, p * 2.2f), 2), bas = yari - 2 * yari * E, son = Mathf.Min(yari, bas + 2 * yari * (1 - Mathf.Max(0, p - .5f) * .9f)), alfa = Mathf.Min(1, (1 - p) * 2) * .8f;
                    float Aci(float k) => y * (son + (bas - son) * k);
                    float En(float k) => kal * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(k, 1.35f))), .8f);
                    Serit(20, k => P(Aci(k), R + .06f, hh), k => P(Aci(k), R - .06f - En(k), hh), new Color(.09f, .07f, .055f, alfa));
                    Serit(20, k => P(Aci(k), R, hh), k => P(Aci(k), R - En(k), hh), new Color(.851f, .627f, .4f, alfa));
                    Serit(20, k => P(Aci(k), R, hh), k => P(Aci(k), R - En(k) * .55f, hh), new Color(1, .945f, .812f, alfa));
                }
                if (_ad == Atak)
                {
                    if (_secili == 0) Kavis(3.4f, 4.6f, 1.35f, 1, 1.4f, 1.3f);
                    if (_secili == 1) Kavis(3.3f, 4.1f, 1.5f, 1, 1.0f, 1.1f);
                    if (_secili == 2) { Kavis(3.0f, 3.5f, .7f, 1, 1.2f, 1.7f); Kavis(3.7f, 3.8f, .7f, -1, 1.2f, 1.0f); }
                    if (_secili == 7) Kavis(3.3f, 4.2f, 1.7f, 1, .8f, 1.0f);
                }
            }
            _c.Iz.Bitir();
        }
    }
}
