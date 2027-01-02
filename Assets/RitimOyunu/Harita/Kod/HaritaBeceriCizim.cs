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
        private enum Iz { Halka, Yay, Catlak, Buz, Ses, Asit, Bal, Aura, Golge, Ors, Kalkan, Cekic, Kale, Siper, Duman, Nota, Cark, Krater, Yanik, Diken,
            Girdap, Yarik, KanHilal, Fisilti, Pence, IsikHalka, Kor, Terazi } // Girdap ve sonrası AtlasEfektEk dokusundadır (HaritaYeniKlas.cs)
        private enum Film { Patlama, Asit, Duman, Sifa, Buz, Veba, Mermi, Golge, Kivilcim, Tas, Meteor, Nota, IsikSutun, Ucurum, KanPatla } // IsikSutun ve sonrası AtlasEfektEk dokusunda, sekiz kare
        private enum MermiResim { Ok, GucluOk, Ates, Bicak, Sise, Kavanoz, Bomba, Goktasi, Iksir }

        /// <summary>Bir kez oynayıp biten efekt.</summary>
        private sealed class Oynayan { public bool Yerde; public Iz Iz; public Film Film; public float X, Y, H, R0, R1, Don, T, Sure; public Color Renk; }
        private readonly List<Oynayan> _oynayan = new List<Oynayan>();

        private const int YetenekSutun = 9; private const float YetenekGenis = 1.25f, YetenekPay = 1f / YetenekSutun - .002f;

        private static Rect IzUv(Iz i) { if (i >= Iz.Girdap) return EkIzUv(i); int n = (int)i, m = n < 8 ? n : n - 8, sat = n < 8 ? m / 6 : 4 + m / 6; return new Rect((m % 6 * 512 + 3) / 3072f, 1 - (sat * 512 + 509) / 4096f, 506 / 3072f, 506 / 4096f); }
        private static Rect FilmUv(Film f, int kare)
        {
            if (f >= Film.IsikSutun) return EkUv((f - Film.IsikSutun + 2) * 8 + kare);
            int c = (int)f * 9 + kare, r = c < 16 ? 2 + c / 8 : 4 + (c - 16) / 12, q = c < 16 ? 4 + c % 8 : (c - 16) % 12;
            if (f >= Film.Golge) { c -= 7 * 9; r = 12 + c / 12; q = c % 12; } // ikinci takım dokunun alt yarısında
            return new Rect((q * 256 + 2) / 3072f, 1 - (r * 256 + 254) / 4096f, 252 / 3072f, 252 / 4096f);
        }

        // ------------------------------------------------------------------ karakterin yetenek kareleri
        /// <summary>Karelerin hangi yeteneğe ait olduğu. Uyku Gazı, şişe fırlatma karelerini kullanır; dokudaki iksir içme kareleri boşta.</summary>
        private int YetenekSirasi(Fighter f) => KlasOf(f.Id) == 6 && f.CastingSlot == 1 ? 0 : f.CastingSlot;

        /// <summary>Yetenek sürerken gösterilecek kare: 0-1 hazırlık, 2-3 darbe, 4-5 toparlanma. Yetenek yoksa -1.</summary>
        private int YetenekKaresi(Fighter f)
        {
            if (f.Casting == null) return -1;
            float p = f.PhaseEnd > f.PhaseStart ? Mathf.Clamp01((_sim.Tick - f.PhaseStart) / (float)(f.PhaseEnd - f.PhaseStart)) : 0; int sure = _sim.Tick - f.PhaseStart, k;
            switch (f.Phase)
            {
                case FighterPhase.Windup: k = p < .5f ? 0 : 1; break;
                case FighterPhase.Strike when f.Casting.Pulse: k = sure < 14 ? 3 : sure < 42 ? 2 : 1; break; // vurur, doğrulur, tokmağı kaldırır
                case FighterPhase.Strike: k = CokVuran(f) || f.Casting.Channel || f.Casting.Shape == AbilityShape.Bond ? 2 + sure / (Donuyor(f) ? 7 : 14) % 2 : p < .55f ? 2 : 3; break;
                case FighterPhase.Recovery: k = p < .3f ? 3 : p < .75f ? 4 : 5; break;
                default: return -1;
            }
            return YetenekSirasi(f) * 18 + k; // yön: +0 yan, +6 ön, +12 arka
        }

        private void YetenekKareDiz(int klas, int kare, float x, float y, float z, int yon, bool sol) =>
            _c.Yetenek[klas].Ekle(x, y, z, -KarakterBoy * YetenekGenis, kare + yon * 6, YetenekSutun, YetenekPay, sol);

        // ------------------------------------------------------------------ çizim araçları
        /// <summary>Resmi yere serer; arazinin yüksekliğini izler. don: saat yönünde, radyan, 0 kuzey.</summary>
        private void YereSer(Iz ne, float x, float y, float r, float don, Color renk, float yuk = .3f)
        {
            if (renk.a <= .003f || r <= .01f) return;
            const int n = 8; EfektAgi A = ne >= Iz.Girdap ? _c.ResimliEk : _c.Resimli; Rect uv = IzUv(ne); float c = Mathf.Cos(don), s = Mathf.Sin(don); int ilk = -1;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float a = i * 2f / n - 1, b = j * 2f / n - 1, dx = (a * c + b * s) * r, dy = (a * s - b * c) * r; // b: resmin yukarısı = don yönü
                    int k = A.Nokta(Dunya(x + dx, y + dy, _v.Yukseklik(x + dx, y + dy) + yuk), new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, i / (float)n), Mathf.Lerp(uv.yMin, uv.yMax, j / (float)n)), renk);
                    if (ilk < 0) ilk = k;
                }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int k = ilk + j * (n + 1) + i; A.Ucgen(k, k + 1, k + n + 2); A.Ucgen(k, k + n + 2, k + n + 1); }
        }

        /// <summary>Ekrana dönük kare. Yerden taşmasın diye kameraya doğru biraz öne alınır.</summary>
        private void Dik(Film f, int kare, Vector3 o, float yari, Color renk, Vector3 sag, Vector3 ust) => (f >= Film.IsikSutun ? _c.ResimliEk : _c.Resimli).Kare(o - kamera.transform.forward * 1.5f, sag * yari, ust * yari, FilmUv(f, kare), renk);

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
        private void FilmOynat(Film ne, float x, float y, float yari, float sure, Color renk, float h = -1, float gecikme = 0) => _oynayan.Add(new Oynayan { Film = ne, X = x, Y = y, R0 = yari, R1 = yari, Sure = sure, Renk = renk, H = h < 0 ? yari * (ne >= Film.IsikSutun ? .86f : ne == Film.Patlama || ne == Film.Duman ? .55f : ne >= Film.Golge ? .7f : .82f) : h, T = -gecikme });

        private void OynayanIlerle() { for (int i = _oynayan.Count - 1; i >= 0; i--) if ((_oynayan[i].T += _dt) >= _oynayan[i].Sure) _oynayan.RemoveAt(i); }

        private void OynayanDiz(Vector3 sag, Vector3 ust, float isik)
        {
            foreach (Oynayan o in _oynayan)
            {
                if (o.T < 0) continue;
                float p = o.T / o.Sure, r = Mathf.Lerp(o.R0, o.R1, 1 - (1 - p) * (1 - p) * (1 - p));
                if (o.Yerde) YereSer(o.Iz, o.X, o.Y, r, o.Don, Isikli(o.Renk, isik, o.Renk.a * Mathf.Clamp01((1 - p) * 2)));
                else Dik(o.Film, o.Film >= Film.IsikSutun ? Mathf.Min(7, (int)(p * 8)) : Mathf.Min(8, (int)(p * 9)), Dunya(o.X, o.Y, _v.Yukseklik(o.X, o.Y) + o.H), r, Isikli(o.Renk, Mathf.Lerp(isik, 1, .5f), o.Renk.a), sag, ust);
            }
        }

        private static readonly Color Ak = Color.white, MorAk = new Color(.82f, .66f, 1), AltinAk = new Color(1, .86f, .5f), YesilAk = new Color(.68f, 1, .6f), KizilAk = new Color(1, .62f, .42f), UykuAk = new Color(.78f, .95f, .5f, .92f);
        private static readonly Color[] KlasIsik = { Ak, AltinAk, MorAk, YesilAk, new Color(.8f, .9f, 1), KizilAk, new Color(.85f, 1, .45f), new Color(1, .8f, .55f),
            new Color(.62f, .4f, .82f), new Color(1, .86f, .7f), new Color(.72f, .95f, .95f), new Color(1, .55f, .25f), new Color(1, .95f, .72f) }; // Kâhin, Araf, Ölüm Şövalyesi, şeytan, melek

        /// <summary>Yetenek çıktığı an. Her karakterin izi kendine özgüdür; aynı biçimdeki yetenekler bile benzemez.</summary>
        private void BeceriResmi(int kim, AbilitySettings a, int tus, float x, float y, float r, float boy, float yon)
        {
            int klas = KlasOf(kim); Color isik = KlasIsik[GorunusKlas(kim)]; bool ulti = tus == HeroSettings.Ultimate; float don = yon * Mathf.Deg2Rad, dx = Mathf.Sin(don), dy = -Mathf.Cos(don);
            void Cevre(Film f, int n, float uzak, float yari, float sure, Color c, float h = -1, float gec = .03f) { for (int i = 0; i < n; i++) { float q = i * 6.283f / n + .4f; FilmOynat(f, x + Mathf.Sin(q) * uzak, y + Mathf.Cos(q) * uzak, yari, sure, c, h, gec * (i % 3)); } }
            switch (a.Shape)
            {
                case AbilityShape.Cone when klas == 1 && a.Range < 5: // kalkanın önünden üç dalga çıkar
                    IzOynat(Iz.Kalkan, x + dx * boy * .55f, y + dy * boy * .55f, boy * .45f, boy * .68f, .45f, Ak, don); FilmOynat(Film.Kivilcim, x + dx * boy * .5f, y + dy * boy * .5f, 1.6f, .35f, AltinAk, 2.2f); break;
                case AbilityShape.Cone when klas == 1: // yer, önünde uca doğru yarılır
                    IzOynat(Iz.Diken, x + dx * boy * .5f, y + dy * boy * .5f, boy * .5f, boy * .56f, 1.5f, Ak, don);
                    for (int i = 1; i <= 4; i++) FilmOynat(Film.Tas, x + dx * boy * i * .24f, y + dy * boy * i * .24f, 1.1f + i * .42f, .7f, Ak, -1, i * .05f); break;
                case AbilityShape.Cone when klas == 7: // çekicin dumanlı yayı
                    IzOynat(Iz.Cekic, x + dx * boy * .35f, y + dy * boy * .35f, boy * .8f, boy * .9f, .5f, Ak, don); FilmOynat(Film.Kivilcim, x + dx * boy * .8f, y + dy * boy * .8f, 2, .45f, Ak, -1, .06f); break;
                case AbilityShape.Cone when klas >= KlasKahin: EkDilim(GorunusKlas(kim), tus, x, y, dx, dy, boy, don); break;
                case AbilityShape.Cone: IzOynat(Iz.Yay, x + dx * boy * .3f, y + dy * boy * .3f, boy * .75f, boy * .9f, .38f, isik, don); break; // hilalin merkezi resmin biraz altında
                case AbilityShape.Circle:
                    if (a.Hits > 1) { if (klas == 2) FilmOynat(Film.Duman, x, y, 3, .5f, MorAk); break; } // sürerken çizilir
                    if (klas == 4) { IzOynat(Iz.Buz, x, y, r * .3f, r, .9f, Ak); Cevre(Film.Buz, 6, r * .68f, 1.9f, .6f, Ak); }
                    else if (klas == 5) { for (int i = 0; i < (ulti ? 3 : 2); i++) IzOynat(Iz.Ses, x, y, r * .15f, r, .6f, isik, i * .5f, i * .14f); FilmOynat(Film.Nota, x, y, ulti ? 4.2f : 3, .6f, Ak, 2.4f); if (ulti) Cevre(Film.Nota, 5, r * .62f, 2, .6f, Ak, 2, .08f); }
                    else if (klas == 7) { IzOynat(Iz.Ors, x, y, r * .55f, r * .95f, 2, Ak); FilmOynat(Film.Kivilcim, x, y, 3.6f, .7f, Ak); Cevre(Film.Kivilcim, 6, r * .75f, 1.8f, .6f, Ak, -1, .05f); }
                    else if (klas == 1 && a.Push < 0) // kale dışarıdan kapanır: herkes içeri çekilir
                    {
                        IzOynat(Iz.Catlak, x, y, r * .4f, r * .6f, .9f, Ak, _t); IzOynat(Iz.Kale, x, y, r * 1.05f, 3.1f, .6f, Ak); IzOynat(Iz.Halka, x, y, r, 1.2f, .45f, AltinAk, _t);
                        FilmOynat(Film.Kivilcim, x, y, 2.4f, .5f, AltinAk, 2.2f); Cevre(Film.Tas, 8, r * .72f, 1.7f, .6f, AltinAk, -1, .05f);
                    }
                    else if (klas == 6) // kırılan şişeden yayılan gaz
                    {
                        FilmOynat(Film.Asit, x, y, 2.2f, .5f, Ak); IzOynat(Iz.Duman, x, y, r * .3f, r, 1.3f, UykuAk, _t);
                        Cevre(Film.Duman, 8, r * .7f, r * .36f, 1.3f, UykuAk); Cevre(Film.Duman, 4, r * .3f, r * .34f, 1.1f, UykuAk);
                    }
                    else if (klas == KlasAraf) // ışık halkası büyür; meleğinki çevresine ışık indirir
                    {
                        IzOynat(Iz.IsikHalka, x, y, r * .35f, r * 1.05f, .85f, Ak, _t); bool melek = GorunusKlas(kim) == KlasMelek; if (melek) Cevre(Film.IsikSutun, 6, r * .72f, 2.6f, .7f, Ak, -1, .05f); else FilmOynat(Film.IsikSutun, x, y, 2.4f, .6f, Ak);
                    }
                    else { IzOynat(Iz.Catlak, x, y, r * .5f, r, ulti ? 1.6f : 1.1f, Ak, _t); Cevre(Film.Duman, 7, r * .85f, 1.5f, .55f, new Color(.85f, .74f, .58f)); }
                    break;
                case AbilityShape.Dash:
                    if (klas == 4) FilmOynat(Film.Duman, x, y, 2.6f, .5f, MorAk); // ışınlanırken durduğu yerde duman kalır
                    else if (klas == 0) FilmOynat(Film.Tas, x, y, 2, .55f, new Color(.95f, .86f, .72f)); // yerden kopar
                    else if (klas == 3) { FilmOynat(Film.Duman, x, y, 1.7f, .5f, YesilAk); IzOynat(Iz.Halka, x, y, .5f, 1.8f, .4f, YesilAk); }
                    break;
                case AbilityShape.Self:
                    if (a.Channel) break;
                    if (klas == 1) { IzOynat(ulti ? Iz.Kale : Iz.Siper, x, y, ulti ? 5.2f : 3.6f, ulti ? 3.1f : 2.3f, .35f, Ak); if (ulti) Cevre(Film.Tas, 4, 3, 1.6f, .6f, AltinAk); break; } // dışarıdan kapanıp yerine oturur
                    if (a.SelfEffect.Hidden) { IzOynat(Iz.Duman, x, y, .8f, 4, .8f, Ak, _t); Cevre(Film.Duman, 5, 1.5f, 2.4f, .8f, MorAk, -1, .04f); break; }
                    if (a.Heals) FilmOynat(Film.Sifa, x, y, 2.9f, .8f, Ak);
                    if (klas == KlasAraf) { IzOynat(Iz.Terazi, x, y, 1, 4.2f, 1.2f, Ak); FilmOynat(Film.IsikSutun, x, y, 3.4f, .7f, Ak); }
                    else if (klas == 5) { IzOynat(Iz.Nota, x, y, .8f, 3, .7f, Ak, _t); FilmOynat(Film.Nota, x, y, 2.4f, .6f, Ak, 2.4f); }
                    else if (klas == 7) { IzOynat(Iz.Cark, x, y, .8f, 2.9f, .8f, Ak, _t); FilmOynat(Film.Kivilcim, x, y, 1.8f, .6f, Ak); }
                    else IzOynat(Iz.Aura, x, y, .6f, 2.8f, .7f, isik, _t);
                    break;
            }
            if (a.Heals && a.Shape != AbilityShape.Self) FilmOynat(Film.Sifa, x, y, 2.9f, .8f, Ak, -1, .1f);
        }

        /// <summary>Atılırken geride kalan: suikastçıda gölge kopya, savaşçıda toz, ötekilerde ışık.</summary>
        private void AtilmaIzi(int kim, Fighter f, Vector2 y)
        {
            int klas = KlasOf(kim), gecen = _sim.Tick - f.PhaseStart;
            if (klas == 2) { if (gecen % 3 == 0) { Vector2 e = EkranHarita(_dx, _dy); _golge.Add(new Golge { X = y.x, Y = y.y, Klas = klas, Kare = Mathf.Max(0, YetenekKaresi(f)) + _yon * 6, Sol = _yon == 0 && e.x < 0 }); } return; }
            if (klas == 0) { if (gecen % 4 == 0) FilmOynat(Film.Duman, y.x, y.y, 1.2f, .4f, new Color(.85f, .74f, .58f)); return; }
            _golge.Add(new Golge { X = y.x, Y = y.y, Renk = BeceriRenk(kim, f.CastingSlot) });
        }

        /// <summary>Atılma bitti. Ulti sıçrayışı yeri çatlatır, ışınlanma vardığı yerde duman bırakır, suikastçı gölgeden biçer.</summary>
        private void AtilmaBitti(int kim, int tus)
        {
            Vector2 y = Yeri(kim); int klas = KlasOf(kim); if (klas >= KlasKahin) { EkInis(GorunusKlas(kim), y); return; }
            if (tus == HeroSettings.Ultimate) { IzOynat(Iz.Catlak, y.x, y.y, 1.5f, 4.6f, 1.5f, Ak, _t); FilmOynat(Film.Patlama, y.x, y.y, 2.6f, .5f, Ak); FilmOynat(Film.Tas, y.x, y.y, 3.2f, .7f, Ak); Cal(_sesDarbe, .9f); }
            else if (klas == 4) FilmOynat(Film.Duman, y.x, y.y, 2.6f, .5f, MorAk);
            else if (klas == 2) FilmOynat(Film.Golge, y.x, y.y, 2.6f, .4f, Ak, 2.2f);
            else if (klas == 0) FilmOynat(Film.Kivilcim, y.x, y.y, 1.8f, .4f, Ak);
        }

        // ------------------------------------------------------------------ suikastçının ultisi
        private const int KopyaSayi = 3;
        private static int InfazNo(Fighter f, int tik, out float p) { float k = Mathf.Clamp01((tik - f.PhaseStart) / (float)Mathf.Max(1, f.PhaseEnd - f.PhaseStart)) * f.Casting.Hits; int n = Mathf.Min(f.Casting.Hits - 1, (int)k); p = k - n; return n; }

        /// <summary>Her vuruşun başında alanın içinde bir gölge kesiği.</summary>
        private void InfazVurusu(Fighter f, Vector2 y, float r)
        {
            int n = InfazNo(f, _sim.Tick, out _); if (_sim.Tick > f.PhaseStart && InfazNo(f, _sim.Tick - 1, out _) == n) return;
            for (int i = 0; i < 3; i++) { float q = n * 2.4f + i * 2.094f; FilmOynat(Film.Golge, y.x + Mathf.Sin(q) * r * .55f, y.y + Mathf.Cos(q) * r * .55f, 1.9f, .38f, Ak, 2, i * .05f); }
        }

        /// <summary>Kopyalar alanı kenardan kenara keserek geçer; her vuruşta yönleri değişir.</summary>
        private void KopyaDiz()
        {
            foreach (Golge g in _golge) if (g.Klas >= 0) { _c.KopyaSec(g.Klas); _c.Kopya.Ekle(g.X, g.Y, AyakYuk(g.X, g.Y, _v.Yukseklik(g.X, g.Y)), -KarakterBoy * YetenekGenis, g.Kare, YetenekSutun, YetenekPay, g.Sol); }
            foreach (Fighter f in _sim.Fighters)
            {
                if (!GolgeInfazi(f) || !Gorunur(f.Id)) continue;
                int klas = KlasOf(f.Id), n = InfazNo(f, _sim.Tick, out float p); float r = (float)f.Casting.Radius * Olcek * Alan(f.Id), yol = 1 - 2 * Yum(p); float mx = Cizilen(f.Id).x, my = Cizilen(f.Id).y;
                _c.KopyaSec(klas);
                for (int i = 0; i < KopyaSayi; i++)
                {
                    float q = n * 2.4f + i * 2.094f, sx = Mathf.Sin(q), sy = Mathf.Cos(q), yan = (i - 1) * .22f * r, x = mx + sx * r * .92f * yol + sy * yan, y = my + sy * r * .92f * yol - sx * yan;
                    Vector2 e = EkranHarita(-sx, -sy); int yon = Mathf.Abs(e.x) >= Mathf.Abs(e.y) * .75f ? 0 : e.y > 0 ? 2 : 1;
                    _c.Kopya.Ekle(x, y, AyakYuk(x, y, _v.Yukseklik(x, y)), -KarakterBoy * YetenekGenis, YetenekSirasi(f) * 18 + (p < .5f ? 2 : 3) + yon * 6, YetenekSutun, YetenekPay, yon == 0 && e.x < 0);
                }
            }
        }

        /// <summary>Kendine verdiği etkinin ayağının altındaki halkası.</summary>
        private Iz AuraIzi(Fighter f, ActiveEffect e)
        {
            if (e.Effect.Hidden) return Iz.Duman;
            switch (KlasOf(e.Source)) { case 1: return e.Effect.Unstoppable ? Iz.Kale : Iz.Siper; case 5: return Iz.Nota; case 7: return Iz.Cark; default: return Iz.Aura; }
        }

        /// <summary>Yerdeki alanın bir vuruşu.</summary>
        private void AlanResmi(AbilitySettings a, float x, float y, float r, bool ilk)
        {
            bool tek = a.Hits == 1; if (a.Summon.Kind != SummonKind.None) return; // çağrılan kendi çizer
            if (a.Type == DamageType.Poison) { if (ilk) { FilmOynat(Film.Asit, x, y, r * .75f, .6f, a.Damage >= 3 ? Ak : AltinAk); if (tek) IzOynat(Iz.Asit, x, y, r * .6f, r, 1.2f, Ak, x + y); } }
            else if (a.Type == DamageType.Spell) { IzOynat(Iz.Krater, x, y, r * .7f, r * 1.02f, 2.6f, Ak, x); FilmOynat(Film.Meteor, x, y, r * .95f, 1.1f, Ak); for (int i = 0; i < 5; i++) FilmOynat(Film.Tas, x + Mathf.Sin(i * 1.257f) * r * .8f, y + Mathf.Cos(i * 1.257f) * r * .8f, 1.8f, .7f, Ak, -1, .04f * i); }
            else if (a.Type == DamageType.Melee)
            {
                float kx = x + (tek ? 0 : Mathf.Sin(_t * 9) * r * .35f), ky = y + (tek ? 0 : Mathf.Cos(_t * 9) * r * .35f);
                FilmOynat(Film.Patlama, kx, ky, r * (tek ? .85f : .6f), .55f, Ak); FilmOynat(Film.Kivilcim, kx, ky, r * (tek ? 1.05f : .8f), .7f, Ak, -1, .05f); if (ilk) IzOynat(Iz.Yanik, x, y, r * .5f, r * .95f, 2, Ak, y);
            }
        }

        /// <summary>Sürdüğü sürece dönen ya da duran izler. İnce ayrıntı (kar, yağan ok) HaritaBeceri.cs'dedir.</summary>
        private void DonusResmi(AbilitySettings a, int klas, float x, float y, float r, float isik)
        {
            float don = (float)(_sim.Tick + _dunyaSaati.Blend) * 14 * Mathf.Deg2Rad;
            if (klas == 2) { YereSer(Iz.Golge, x, y, r, _t * .9f, Isikli(Ak, Mathf.Lerp(isik, 1, .5f), .95f)); return; }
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
