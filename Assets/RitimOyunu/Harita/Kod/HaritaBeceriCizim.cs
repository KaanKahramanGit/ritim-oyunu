using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Harita
{
    /// <summary>Resimli efektler: yere serilen izler ve ekrana dönük kareler, tek dokudan.</summary>
    public sealed class EfektAgi
    {
        private readonly List<Vector3> _p = new List<Vector3>(); private readonly List<Vector2> _u = new List<Vector2>(); private readonly List<Color> _r = new List<Color>(); private readonly List<int> _i = new List<int>();
        public readonly Mesh Ag = new Mesh { hideFlags = HideFlags.DontSave };
        public void Basla() { _p.Clear(); _u.Clear(); _r.Clear(); _i.Clear(); }
        public int Nokta(Vector3 p, Vector2 u, Color r) { _p.Add(p); _u.Add(u); _r.Add(r); return _p.Count - 1; }
        public void Ucgen(int a, int b, int c) { _i.Add(a); _i.Add(b); _i.Add(c); }
        /// <summary>sag ve ust yarım boydur; ters: resmin altı üstüne gelir.</summary>
        public void Kare(Vector3 o, Vector3 sag, Vector3 ust, Rect uv, Color r, bool ters = false)
        {
            float a = ters ? uv.yMax : uv.yMin, b = ters ? uv.yMin : uv.yMax;
            int n = Nokta(o - sag - ust, new Vector2(uv.xMin, a), r); Nokta(o + sag - ust, new Vector2(uv.xMax, a), r); Nokta(o + sag + ust, new Vector2(uv.xMax, b), r); Nokta(o - sag + ust, new Vector2(uv.xMin, b), r);
            Ucgen(n, n + 1, n + 2); Ucgen(n, n + 2, n + 3);
        }
        public void Bitir() { Ag.Clear(); Ag.SetVertices(_p); Ag.SetUVs(0, _u); Ag.SetColors(_r); Ag.SetTriangles(_i, 0, false); Ag.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); }
    }

    /// <summary>
    /// Yeteneklerin çizimleri: karakterin yetenek kareleri, efekt dokusu ve simgeler. Dokuları
    /// Tools/Harita/yetenek_paketle.ps1 hazırlar; buradaki sıra oradakiyle aynı olmalı. Oynanış kuralı içermez.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum Iz { Halka, Yay, Catlak, Buz, Ses, Asit, Bal, Aura }
        private enum Film { Patlama, Asit, Duman, Sifa, Buz, Veba, Mermi }
        private enum MermiResim { Ok, GucluOk, Ates, Bicak, Sise, Kavanoz, Bomba, Goktasi, Iksir }

        /// <summary>Bir kez oynayıp biten efekt.</summary>
        private sealed class Oynayan { public bool Yerde; public Iz Iz; public Film Film; public float X, Y, H, R0, R1, Don, T, Sure; public Color Renk; }
        private readonly List<Oynayan> _oynayan = new List<Oynayan>();

        private const int YetenekSutun = 9; private const float YetenekGenis = 1.25f, YetenekPay = 1f / YetenekSutun - .002f;

        private static Rect IzUv(Iz i) { int n = (int)i; return new Rect((n % 6 * 512 + 3) / 3072f, 1 - (n / 6 * 512 + 509) / 2048f, 506 / 3072f, 506 / 2048f); }
        private static Rect FilmUv(Film f, int kare)
        {
            int c = (int)f * 9 + kare, r = c < 16 ? 2 + c / 8 : 4 + (c - 16) / 12, q = c < 16 ? 4 + c % 8 : (c - 16) % 12;
            return new Rect((q * 256 + 2) / 3072f, 1 - (r * 256 + 254) / 2048f, 252 / 3072f, 252 / 2048f);
        }

        // ------------------------------------------------------------------ karakterin yetenek kareleri
        /// <summary>Yetenek sürerken gösterilecek kare: 0-1 hazırlık, 2-3 darbe, 4-5 toparlanma. Yetenek yoksa -1.</summary>
        private int YetenekKaresi(Fighter f)
        {
            if (f.Casting == null) return -1;
            float p = f.PhaseEnd > f.PhaseStart ? Mathf.Clamp01((_sim.Tick - f.PhaseStart) / (float)(f.PhaseEnd - f.PhaseStart)) : 0; int sure = _sim.Tick - f.PhaseStart, k;
            switch (f.Phase)
            {
                case FighterPhase.Windup: k = p < .5f ? 0 : 1; break;
                case FighterPhase.Strike: k = CokVuran(f) || f.Casting.Channel ? 2 + sure / (Donuyor(f) ? 7 : 14) % 2 : p < .55f ? 2 : 3; break;
                case FighterPhase.Recovery: k = p < .3f ? 3 : p < .75f ? 4 : 5; break;
                default: return -1;
            }
            return f.CastingSlot * 18 + k; // yön: +0 yan, +6 ön, +12 arka
        }

        private void YetenekKareDiz(int klas, int kare, float x, float y, float z, int yon, bool sol) =>
            _c.Yetenek[klas].Ekle(x, y, z, -KarakterBoy * YetenekGenis, kare + yon * 6, YetenekSutun, YetenekPay, sol);

        // ------------------------------------------------------------------ çizim araçları
        /// <summary>Resmi yere serer; arazinin yüksekliğini izler. don: saat yönünde, radyan, 0 kuzey.</summary>
        private void YereSer(Iz ne, float x, float y, float r, float don, Color renk, float yuk = .3f)
        {
            if (renk.a <= .003f || r <= .01f) return;
            const int n = 8; Rect uv = IzUv(ne); float c = Mathf.Cos(don), s = Mathf.Sin(don); int ilk = -1;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float a = i * 2f / n - 1, b = j * 2f / n - 1, dx = (a * c + b * s) * r, dy = (a * s - b * c) * r; // b: resmin yukarısı = don yönü
                    int k = _c.Resimli.Nokta(Dunya(x + dx, y + dy, _v.Yukseklik(x + dx, y + dy) + yuk), new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, i / (float)n), Mathf.Lerp(uv.yMin, uv.yMax, j / (float)n)), renk);
                    if (ilk < 0) ilk = k;
                }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int k = ilk + j * (n + 1) + i; _c.Resimli.Ucgen(k, k + 1, k + n + 2); _c.Resimli.Ucgen(k, k + n + 2, k + n + 1); }
        }

        /// <summary>Ekrana dönük kare. Yerden taşmasın diye kameraya doğru biraz öne alınır.</summary>
        private void Dik(Film f, int kare, Vector3 o, float yari, Color renk, Vector3 sag, Vector3 ust) => _c.Resimli.Kare(o - kamera.transform.forward * 1.5f, sag * yari, ust * yari, FilmUv(f, kare), renk);

        /// <summary>Mermi resmi; sağa bakan çizim uçtuğu yöne çevrilir. Ekranda sola uçarken baş aşağı durmaz.</summary>
        private void MermiCiz(MermiResim ne, Vector3 o, Vector3 yon, float yari, float isik)
        {
            Transform k = kamera.transform; Vector3 d = Vector3.ProjectOnPlane(yon, k.forward); d = d.sqrMagnitude < 1e-4f ? k.right : d.normalized;
            Vector3 u = Vector3.Cross(k.forward, d); bool ters = Vector3.Dot(u, k.up) < 0;
            _c.Resimli.Kare(o, d * yari, u * yari, FilmUv(Film.Mermi, (int)ne), new Color(isik, isik, isik), ters);
        }

        private static Color Isikli(Color c, float isik, float a) => new Color(c.r * isik, c.g * isik, c.b * isik, a);

        // ------------------------------------------------------------------ bir kez oynayanlar
        private void IzOynat(Iz ne, float x, float y, float r0, float r1, float sure, Color renk, float don = 0, float gecikme = 0) => _oynayan.Add(new Oynayan { Yerde = true, Iz = ne, X = x, Y = y, R0 = r0, R1 = r1, Sure = sure, Renk = renk, Don = don, T = -gecikme });
        private void FilmOynat(Film ne, float x, float y, float yari, float sure, Color renk, float h = -1, float gecikme = 0) => _oynayan.Add(new Oynayan { Film = ne, X = x, Y = y, R0 = yari, R1 = yari, Sure = sure, Renk = renk, H = h < 0 ? yari * (ne == Film.Patlama || ne == Film.Duman ? .55f : .82f) : h, T = -gecikme });

        private void OynayanIlerle() { for (int i = _oynayan.Count - 1; i >= 0; i--) if ((_oynayan[i].T += _dt) >= _oynayan[i].Sure) _oynayan.RemoveAt(i); }

        private void OynayanDiz(Vector3 sag, Vector3 ust, float isik)
        {
            foreach (Oynayan o in _oynayan)
            {
                if (o.T < 0) continue;
                float p = o.T / o.Sure, r = Mathf.Lerp(o.R0, o.R1, 1 - (1 - p) * (1 - p) * (1 - p));
                if (o.Yerde) YereSer(o.Iz, o.X, o.Y, r, o.Don, Isikli(o.Renk, isik, o.Renk.a * Mathf.Clamp01((1 - p) * 2)));
                else Dik(o.Film, Mathf.Min(8, (int)(p * 9)), Dunya(o.X, o.Y, _v.Yukseklik(o.X, o.Y) + o.H), r, Isikli(o.Renk, Mathf.Lerp(isik, 1, .5f), o.Renk.a), sag, ust);
            }
        }

        private static readonly Color Ak = Color.white, MorAk = new Color(.82f, .66f, 1), AltinAk = new Color(1, .86f, .5f), YesilAk = new Color(.68f, 1, .6f), KizilAk = new Color(1, .62f, .42f);
        private static readonly Color[] KlasIsik = { Ak, AltinAk, MorAk, YesilAk, new Color(.8f, .9f, 1), KizilAk, new Color(.85f, 1, .45f), new Color(1, .8f, .55f) };

        /// <summary>Yetenek çıktığı an: biçimine ve karakterine göre iz ve patlama.</summary>
        private void BeceriResmi(int kim, AbilitySettings a, int tus, float x, float y, float r, float boy, float yon)
        {
            int klas = kim == Ben ? _secili : RakipKlas; Color isik = KlasIsik[klas]; bool ulti = tus == HeroSettings.Ultimate; float don = yon * Mathf.Deg2Rad;
            switch (a.Shape)
            {
                case AbilityShape.Cone: IzOynat(Iz.Yay, x + Mathf.Sin(don) * boy * .3f, y - Mathf.Cos(don) * boy * .3f, boy * .75f, boy * .9f, .38f, isik, don); break; // hilalin merkezi resmin biraz altında
                case AbilityShape.Circle:
                    if (a.Hits > 1) break; // sürerken çizilir
                    if (klas == 4) { IzOynat(Iz.Buz, x, y, r * .3f, r, .9f, Ak); for (int i = 0; i < 6; i++) FilmOynat(Film.Buz, x + Mathf.Sin(i * 1.047f) * r * .68f, y + Mathf.Cos(i * 1.047f) * r * .68f, 1.9f, .6f, Ak, -1, .04f * i); }
                    else if (klas == 5) for (int i = 0; i < (ulti ? 3 : 2); i++) IzOynat(Iz.Ses, x, y, r * .15f, r, .6f, isik, i * .5f, i * .14f);
                    else { IzOynat(Iz.Catlak, x, y, r * .5f, r, ulti ? 1.6f : 1.1f, Ak, _t); for (int i = 0; i < 7; i++) FilmOynat(Film.Duman, x + Mathf.Sin(i * .898f) * r * .85f, y + Mathf.Cos(i * .898f) * r * .85f, 1.5f, .55f, new Color(.85f, .74f, .58f), -1, .03f * (i % 3)); }
                    break;
                case AbilityShape.Dash:
                    if (klas == 4) FilmOynat(Film.Duman, x, y, 2.6f, .5f, MorAk); // ışınlanırken durduğu yerde duman kalır
                    break;
                case AbilityShape.Self:
                    if (a.Channel) break;
                    if (a.Heals) FilmOynat(Film.Sifa, x, y, 2.9f, .8f, Ak); else if (klas == 2) FilmOynat(Film.Duman, x, y, 3.2f, .75f, Ak);
                    IzOynat(Iz.Aura, x, y, .6f, 2.8f, .7f, isik, _t); break;
            }
            if (a.Heals && a.Shape != AbilityShape.Self) FilmOynat(Film.Sifa, x, y, 2.9f, .8f, Ak, -1, .1f);
        }

        /// <summary>Atılma bitti. Ulti sıçrayışı yeri çatlatır, ışınlanma vardığı yerde duman bırakır.</summary>
        private void AtilmaBitti(int kim, int tus)
        {
            Vector2 y = Yeri(kim); int klas = kim == Ben ? _secili : RakipKlas;
            if (tus == HeroSettings.Ultimate) { IzOynat(Iz.Catlak, y.x, y.y, 1.5f, 4.6f, 1.5f, Ak, _t); FilmOynat(Film.Patlama, y.x, y.y, 2.6f, .5f, Ak); Cal(_sesDarbe, .9f); }
            else if (klas == 4) FilmOynat(Film.Duman, y.x, y.y, 2.6f, .5f, MorAk);
        }

        /// <summary>Yerdeki alanın bir vuruşu.</summary>
        private void AlanResmi(AbilitySettings a, float x, float y, float r, bool ilk)
        {
            bool tek = a.Hits == 1;
            if (a.Type == DamageType.Poison) { if (ilk) { FilmOynat(Film.Asit, x, y, r * .75f, .6f, a.Damage >= 3 ? Ak : AltinAk); if (tek) IzOynat(Iz.Asit, x, y, r * .6f, r, 1.2f, Ak, x + y); } }
            else if (a.Type == DamageType.Spell) { IzOynat(Iz.Catlak, x, y, r * .6f, r, 2, Ak, x); FilmOynat(Film.Patlama, x, y, r * .95f, .75f, Ak); }
            else if (a.Type == DamageType.Melee) { FilmOynat(Film.Patlama, x + (tek ? 0 : Mathf.Sin(_t * 9) * r * .35f), y + (tek ? 0 : Mathf.Cos(_t * 9) * r * .35f), r * (tek ? .85f : .6f), .55f, Ak); if (ilk) IzOynat(Iz.Catlak, x, y, r * .5f, r * .9f, 1.6f, Ak, y); }
        }

        /// <summary>Sürdüğü sürece dönen ya da duran izler. İnce ayrıntı (kar, yağan ok) HaritaBeceri.cs'dedir.</summary>
        private void DonusResmi(AbilitySettings a, int klas, float x, float y, float r, float isik)
        {
            float don = (float)(_sim.Tick + _dunyaSaati.Blend) * 14 * Mathf.Deg2Rad;
            if (a.Type == DamageType.Melee)
            {
                Color c = a.HealthPerSecond > 0 ? KizilAk : KlasIsik[klas]; // canla dönen kızıldır
                YereSer(Iz.Halka, x, y, r, don, Isikli(c, Mathf.Lerp(isik, 1, .4f), .95f), .55f); YereSer(Iz.Halka, x, y, r * .62f, -don * .8f + 1, Isikli(c, isik, .4f), 1.6f);
            }
            else YereSer(Iz.Buz, x, y, r, _t * .5f, Isikli(Ak, isik, .6f));
        }

        private void AlanKalici(AbilitySettings a, float x, float y, float r, float t, float g, Vector3 sag, Vector3 ust, float isik)
        {
            if (a.Type != DamageType.Poison) return;
            if (a.Damage < 3) { YereSer(Iz.Bal, x, y, r, x, Isikli(Ak, isik, .95f * g)); return; }
            YereSer(Iz.Asit, x, y, r, y, Isikli(Ak, isik, .85f * g));
            if (a.Radius < 3) return; // asit gölü yerde kalır, veba bulutu yükselir
            for (int i = 0; i < 7; i++)
            {
                float q = i * 2.4f + t * .35f, u = r * .72f * Mathf.Sqrt((i + .3f) / 7); float px = x + Mathf.Cos(q) * u, py = y + Mathf.Sin(q) * u;
                Dik(Film.Veba, (int)(t * 7 + i * 4) % 9, Dunya(px, py, _v.Yukseklik(px, py) + 1.5f), r * .42f, Isikli(Ak, isik, .8f * g), sag, ust);
            }
        }
    }
}
