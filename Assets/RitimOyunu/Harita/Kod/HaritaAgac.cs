using System.Collections.Generic;
using RitimOyunu.Game.Agac.Client;
using RitimOyunu.Game.Agac.Sim;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Online.Sim;
using UnityEngine;
using Tree = RitimOyunu.Game.Agac.Sim.Tree; // UnityEngine.Tree değil

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Ağaç kesmeyi haritaya bağlar: F tuşunu kesmeye çevirir, vuruşu, devrilmeyi, talaşı ve kütüğü gösterir, kesilen
    /// ağacın engelini kaldırır, odununu çantaya koyar. Kural burada yazılmaz, hepsi Game/Agac'tadır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Ağaç atlasındaki hücrenin türü.</summary>
        private static readonly TreeKind[] AgacTuru =
        {
            TreeKind.Pine, TreeKind.Pine, TreeKind.Pine, TreeKind.SnowyPine, TreeKind.Oak, TreeKind.Oak, TreeKind.Oak, TreeKind.Birch,
            TreeKind.Birch, TreeKind.Red, TreeKind.Elder, TreeKind.Elder, TreeKind.Dead, TreeKind.Dead, TreeKind.Oak, TreeKind.Red
        };
        private static readonly string[] AgacAdi = { "Kuru ağaç", "Huş", "Çam", "Karlı çam", "Kızıl ağaç", "Meşe", "Ulu ağaç" };
        private static readonly Color[] YaprakRenk =
        {
            new Color(.36f, .29f, .23f), new Color(.62f, .55f, .24f), new Color(.24f, .33f, .22f), new Color(.78f, .84f, .86f),
            new Color(.66f, .29f, .14f), new Color(.40f, .42f, .20f), new Color(.25f, .34f, .25f)
        };
        private static readonly Color Talas = new Color(.76f, .58f, .36f);
        private const float YatmaSure = 1, SilinmeSure = 2.5f, KutukSure = 20, YakinAgac = 110;

        private sealed class AgacHal { public Tree A; public float Vurus = -9, Yer = -1; }
        private struct Parcacik { public float X, Y, H, Vx, Vy, Vh, T, Sure, Boy, Aci, Donme; public Color Renk; }

        private ForestSim _orman; private ForestSettings _agacAyar;
        private int[] _agacEngel, _agacEngelIlk;                                       // ağacın engeli, yoksa -1
        private (int ag, int bas, int son)[] _agacDip; private readonly List<Mesh> _dipAg = new List<Mesh>(); // ağacın toprak yaması
        private Tree _kesilen; private bool _fTus, _kesDugme, _kesAni; private ChopState _kesHal;
        private readonly List<AgacHal> _oynayanAgac = new List<AgacHal>();  // sallanan, devrilen ya da yerde yatan ağaçlar
        private readonly List<(Tree a, float t)> _kutuk = new List<(Tree, float)>();
        private readonly List<Parcacik> _parcacik = new List<Parcacik>();
        private AudioClip _sesBalta, _sesCatirti, _sesDevrilme;

        // ------------------------------------------------------------------ kurulum
        private void AgacKur()
        {
            var ayar = Resources.Load<ForestTuning>("Harita/AgacAyarlari");
            if (!ayar) Debug.LogError("Harita: ağaç ayar dosyası bulunamadı, başlangıç değerleri kullanılıyor");
            _agacAyar = ayar ? ayar.Forest : new ForestSettings(); _orman = new ForestSim(_agacAyar);
            float[] d = _v.Agaclar; int n = d.Length / 6; _agacEngel = new int[n]; _agacEngelIlk = new int[n]; _kesilenler.Clear();
            for (int i = 0; i < n; i++)
            {
                float x = d[i * 6], y = d[i * 6 + 1]; int e = -1;
                foreach (int k in _v.Engeller(x, y)) { Vector4 q = _v.Engel(k); if (Mathf.Abs(q.x - x) < .02f && Mathf.Abs(q.y + .1f - y) < .02f) { e = k; break; } }
                _agacEngel[i] = _agacEngelIlk[i] = e; Tree a = _orman.Add(x, y, e < 0 ? .4f : _v.Engel(e).z, Mathf.Abs(d[i * 6 + 3]), AgacTuru[(int)d[i * 6 + 4]]);
                if (Icinde(YaratikSergi, x, y, 3) || _kampYeri.width > 0 && Icinde(_kampYeri, x, y, 3) || KampAlani(x, y, 3)) _orman.Remove(a); // çizimini AlaniBosalt kaldırdı
            }
            _kesilen = null; _kesDugme = _fTus = _kesAni = false; _kesHal = ChopState.None; _oynayanAgac.Clear(); _kutuk.Clear(); _parcacik.Clear();
            _sesBalta = SesUret("Balta", .14f, 26, .9f, 210, 330, 520); _sesCatirti = SesUret("Catirti", .5f, 7, 1, 320, 470); _sesDevrilme = SesUret("Devrilme", .8f, 5, 1, 48, 71, 96);
        }

        private void AgacSil() { foreach (AudioClip s in new[] { _sesBalta, _sesCatirti, _sesDevrilme }) if (s) Destroy(s); _dipAg.Clear(); _agacDip = null; }

        // ------------------------------------------------------------------ tuş
        private Tree YakinAgacim() { Vector2 b = KoyBen; return Olu ? null : _orman.Nearest(b.x, b.y, _dx, _dy); }
        private static string AgacYazi(Tree a) => (a.Size == TreeSize.Young ? "Genç " + AgacAdi[(int)a.Kind].ToLowerInvariant() : a.Size == TreeSize.Big ? "Büyük " + AgacAdi[(int)a.Kind].ToLowerInvariant() : AgacAdi[(int)a.Kind]) + ", " + a.Wood + " odun";

        /// <param name="dugme">Ekrandaki düğmeden başlarsa tuş tutmak gerekmez; yürüyünce ya da saldırınca kesilir.</param>
        private void KesBasla(Tree a, bool dugme) { if (a == null || DovusMesgul) return; _kesilen = a; _kesDugme = dugme; }

        private void KesBirak()
        {
            if (_kesilen == null) return;
            _kesilen = null; _kesDugme = false; _kesHal = ChopState.None; _orman.Stop(Ben);
            if (_kesAni) { _kesAni = false; if (!DovusMesgul) { _ad = "bekleme"; _an = 0; } }
        }

        // ------------------------------------------------------------------ tik
        private bool KesiyorMu => _kesilen != null;

        /// <summary>Yürüyüşten önce: karakter keserken yerinde durur, yüzü ağaçtadır.</summary>
        private void KesAdim()
        {
            if (_kesilen == null) return;
            if (!_fTus && !_kesDugme || _tikL > .15f || SayfaAcik || Olu || !_sim.CanWork(Ben)) { KesBirak(); return; }
            Tree a = _kesilen;
            _kesHal = _orman.Chop(Ben, a, _x, _y, Benim.Stamina, out double bedel);
            if (_kesHal == ChopState.None) { KesBirak(); return; }
            if (_kesHal == ChopState.Swinging && Misafir) OdaKomut(RoomAction.Work, Mathf.RoundToInt((float)bedel * 100)); // staminayı oda sahibi de harcar
            if (_kesHal == ChopState.Swinging) _sim.Work(Ben, bedel); // vuruşların arasında da stamina dolmaz; soluklanırken dolar
            YonVer(Derece(a.X - _x, a.Y - _y));
            if (_kesHal == ChopState.Resting) { if (_kesAni) { _ad = "bekleme"; _an = 0; } _kesAni = false; _an += _dt * 1000; return; }
            // Her karakter kendi saldırısıyla keser; darbe karesi baltanın değdiği ana denk gelir. Kesme çizimi gelince yalnız burası değişir.
            _ad = Atak; _kesAni = true; Hareket A = H(_ad); float p = _orman.SwingProgress(Ben), v = _agacAyar.HitAt; int vur = _secili == 3 ? 3 : 4;
            _an = Mathf.Min(A.n - .01f, p < v ? p / v * vur : vur + (p - v) / (1 - v) * (A.n - vur)) * A.ms;
        }

        private void AgacAdim()
        {
            _orman.Step();
            foreach (ForestEvent o in _orman.Events) AgacOldu(o);
            _orman.ClearEvents();
        }

        private void AgacOldu(ForestEvent o)
        {
            Tree a = o.Tree; float d = Uz(a.X - _x, a.Y - _y), ses = Mathf.Clamp01(1.05f - d / 60), uzak = Mathf.Clamp01(1.1f - d / 140); bool gorunur = Gorur(a.X, a.Y);
            AgacHal h = _oynayanAgac.Find(q => q.A == a);
            if (h == null) { _oynayanAgac.Add(h = new AgacHal { A = a }); _c.AgacGizle(a.Id, true); }
            switch (o.Kind)
            {
                case ForestEventKind.Blow:
                    h.Vurus = _t; Cal(_sesBalta, ses * .7f); if (!gorunur) break;
                    float gx = _x - a.X, gy = _y - a.Y, g = Mathf.Max(.001f, Uz(gx, gy)); gx /= g; gy /= g;
                    for (int i = 0; i < 5; i++) Parca(a.X + gx * a.Radius, a.Y + gy * a.Radius, 1.4f, gx * 3, gy * 3, 3, 3.2f, .55f, .15f, Talas);
                    if (a.Kind != TreeKind.Dead) for (int i = 0; i < 3 + (int)a.Size * 2; i++) Yaprak(a, .55f + Random.value * .5f, 0);
                    if (o.Worker == Ben && Uzakci) HalkaEkle(a.X + gx * a.Radius, a.Y + gy * a.Radius, .2f, 1.3f, .22f, .35f, _secili == 4 ? Turkuaz : _secili == 5 ? Davul : _secili == 6 ? Zehir : Toprak);
                    break;
                case ForestEventKind.Felled:
                    Cal(_sesCatirti, uzak); AgacEngeliKalkti(a); float yon = Derece(a.FallX, a.FallY) % 360; _kesilenler.Add((a.Id, yon));
                    if (Misafir && o.Worker == Ben) OdaKomut(RoomAction.FellTree, a.Id, Mathf.RoundToInt(yon)); break;
                case ForestEventKind.Landed:
                    h.Yer = _t; Cal(_sesDevrilme, uzak); _kutuk.Add((a, _t)); AgacEzdi(a);
                    if (o.Worker == Ben) { int odun = System.Array.FindIndex(_v.Turler, t => t.id == "odun"); _canta[odun] += a.Wood; Mesaj("+" + a.Wood + " Odun", 3); }
                    if (!gorunur) break;
                    float L = _orman.FallenLength(a);
                    for (float k = .15f; k <= 1; k += .12f) _toz.Add(new Vector3(a.X + a.FallX * L * k + Random.value - .5f, a.Y + a.FallY * L * k + Random.value - .5f, -k * .06f));
                    Cal(_sesKirik, ses * .7f); // gövde ikiye ayrılır: kırıktan kıymık saçılır
                    for (int i = 0; i < 9 + (int)a.Size * 4; i++) Parca(a.X + a.FallX * a.Height * DizAgi.KirikYeri * .87f, a.Y + a.FallY * a.Height * DizAgi.KirikYeri * .87f, 1.2f, 0, 0, 4, 3.4f, .7f, .2f, Talas);
                    if (a.Kind != TreeKind.Dead) for (int i = 0; i < 8 + (int)a.Size * 7; i++) Yaprak(a, .5f + Random.value * .5f, 1);
                    break;
            }
        }

        /// <summary>Gövdenin yeri artık yürünür, görünür ve inşa edilir. Değerler eklenirkenkinin aynısıdır.</summary>
        private void AgacEngeliKalkti(Tree a)
        {
            int e = _agacEngel[a.Id]; if (e < 0) return;
            Vector4 q = _v.Engel(e); _v.EngelSil(e); _agacEngel[a.Id] = -1; _koyler.RemoveObstacle(q.x, q.y, q.z);
        }

        /// <summary>Yere çarptığı an altındakilere vurur. Kesen altında kalmaz: ağaç ondan uzağa devrilir.</summary>
        private void AgacEzdi(Tree a)
        {
            if (Misafir) return; // ezileni oda sahibi bildirir
            float hasar = _orman.Damage(a); int kim = a.Feller;
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                Vector2 k = Yeri(i); if (i == kim || !_sim.CanBeHit(i) || !_orman.Crushes(a, k.x, k.y, Govde)) continue;
                // İtilme gövdeden yana doğrudur
                float yan = (k.x - a.X) * -a.FallY + (k.y - a.Y) * a.FallX < 0 ? 1 : -1;
                _sim.Report(new RangedHit(RangedKind.FallingTree, kim, i, (k.x - a.FallY * yan) / Olcek, -(k.y + a.FallX * yan) / Olcek, hasar));
            }
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && _orman.Crushes(a, m.x, m.y, m.Govde)) Vur(m, a.FallX, a.FallY, .35f, hasar, Mathf.Max(Ben, kim));
        }

        // ------------------------------------------------------------------ görüntü
        private void Parca(float x, float y, float h, float vx, float vy, float vh, float dagil, float sure, float boy, Color renk)
        {
            if (_parcacik.Count > 400) return;
            float R() => Random.value * 2 - 1;
            _parcacik.Add(new Parcacik { X = x, Y = y, H = _v.Yukseklik(x, y) + h, Vx = vx + R() * dagil, Vy = vy + R() * dagil, Vh = vh + R() * dagil * .5f, Sure = sure * (.8f + Random.value * .5f), Boy = boy * (.7f + Random.value * .6f), Aci = Random.value * 6, Donme = R() * 9, Renk = Color.Lerp(renk, Koyu, Random.value * .3f) });
        }

        /// <param name="yatik">1 ise yaprak yerde yatan ağacın tepesinden kalkar.</param>
        private void Yaprak(Tree a, float boydan, float yatik)
        {
            float g = a.Height * .22f * (Random.value * 2 - 1), L = _orman.FallenLength(a) * boydan * yatik;
            Parca(a.X + a.FallX * L + g * (yatik > 0 ? a.FallY : 1), a.Y + a.FallY * L - (yatik > 0 ? g * a.FallX : 0), yatik > 0 ? .8f : a.Height * .8f * boydan, 0, 0, yatik * 2.5f, 1.6f, 1.1f, .2f, YaprakRenk[(int)a.Kind]);
        }

        private void AgacDiz()
        {
            DizAgi O = _c.AgacCanli, D = _c.AgacDevrik; O.Temizle(); D.Temizle(); float simdi = _orman.Tick - 1 + (float)_dunyaSaati.Blend; float[] d = _v.Agaclar; Vector2 sag = new Vector2(Mathf.Cos(_aci), Mathf.Sin(_aci)), ileri = new Vector2(Mathf.Sin(_aci), -Mathf.Cos(_aci));
            for (int i = _oynayanAgac.Count - 1; i >= 0; i--)
            {
                AgacHal h = _oynayanAgac[i]; Tree a = h.A; int k = a.Id * 6;
                if (a.State == TreeState.Standing && _t - h.Vurus > 1) { _oynayanAgac.RemoveAt(i); _c.AgacGizle(a.Id, false); continue; } // yerine döner
                float yatis = 0, kirik = 0, ayrik = 0, gorunur = 1;
                if (a.State == TreeState.Falling)
                {
                    float p = Mathf.Clamp01((simdi - a.FallStart) / Mathf.Max(1, a.FallEnd - a.FallStart));
                    yatis = Mathf.Pow(p, 2.3f); kirik = Yum((p - .45f) / .35f); // yarı yolda gövde kırılır, üst parça önden düşer
                }
                if (a.State == TreeState.Down)
                {
                    float s = _t - h.Yer; yatis = 1 - .035f * Mathf.Max(0, Mathf.Sin(s * 16)) * Mathf.Exp(-s * 9); kirik = 1; ayrik = 1 - Mathf.Exp(-s * 11);
                    gorunur = 1 - Yum((s - YatmaSure) / SilinmeSure); if (gorunur <= 0) { _oynayanAgac.RemoveAt(i); continue; } // çizimi bir daha gelmez
                }
                if (Mathf.Abs(a.X - _x) > YakinAgac || Mathf.Abs(a.Y - _y) > YakinAgac) continue;
                float sars = a.State == TreeState.Standing ? Mathf.Sin((_t - h.Vurus) * 38) * Mathf.Exp(-(_t - h.Vurus) * 7) * (a.Size == TreeSize.Big ? .018f : .035f) : 0;
                float boy = Mathf.Abs(d[k + 3]);
                (a.State == TreeState.Standing ? O : D).EkleDevrik(a.X, a.Y, d[k + 2], boy, (int)d[k + 4], 4, .2402f, d[k + 5] > .5f, new Vector2(a.FallX, a.FallY), yatis * Mathf.PI / 2, sars, kirik, ayrik, gorunur, sag, ileri, _v.Yukseklik);
            }
            O.Yaz(); D.Yaz();
            for (int i = _kutuk.Count - 1; i >= 0; i--)
            {
                (Tree a, float t) = _kutuk[i]; float s = _t - t; bool bina = Koyum != null && KoyUzak(a.X, a.Y) < 30 && Koyum.Hits(a.X, a.Y, .3);
                if (s > KutukSure || bina) { _kutuk.RemoveAt(i); DipSil(a.Id); continue; }
                if (Mathf.Abs(a.X - _x) > YakinAgac || Mathf.Abs(a.Y - _y) > YakinAgac || !Gorur(a.X, a.Y)) continue;
                Ekle(_c.Canli, "kutuk", a.X, a.Y, _v.Yukseklik(a.X, a.Y), -Mathf.Clamp(a.Radius * 4.2f, 1.2f, 9) * Mathf.Clamp01((KutukSure - s) * 1.5f), a.Id % 2 > 0);
            }
        }

        /// <summary>Kütük gidince altındaki toprak yaması ve gölgesi de gider.</summary>
        private void DipSil(int agac)
        {
            if (_agacDip == null || _agacDip[agac].son <= _agacDip[agac].bas) return;
            (int ag, int bas, int son) = _agacDip[agac]; if (ag >= _dipAg.Count || !_dipAg[ag]) return;
            Vector3[] p = _dipAg[ag].vertices; for (int i = bas + 1; i < son; i++) p[i] = p[bas];
            Bounds b = _dipAg[ag].bounds; _dipAg[ag].vertices = p; _dipAg[ag].bounds = b; _agacDip[agac] = default;
        }

        private void AgacEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            for (int i = _parcacik.Count - 1; i >= 0; i--)
            {
                Parcacik p = _parcacik[i]; p.T += _dt; if (p.T > p.Sure) { _parcacik.RemoveAt(i); continue; }
                float zemin = _v.Yukseklik(p.X, p.Y) + .1f;
                p.Vh -= 9 * _dt; p.H += p.Vh * _dt; p.X += p.Vx * _dt; p.Y += p.Vy * _dt; p.Aci += p.Donme * _dt; if (p.H < zemin) { p.H = zemin; p.Vh = p.Vx = p.Vy = p.Donme = 0; }
                _parcacik[i] = p; if (!Gorur(p.X, p.Y)) continue;
                Vector3 o = Dunya(p.X, p.Y, p.H), u = (sag * Mathf.Cos(p.Aci) + ust * Mathf.Sin(p.Aci)) * p.Boy, w = (ust * Mathf.Cos(p.Aci) - sag * Mathf.Sin(p.Aci)) * p.Boy * .5f;
                float al = Mathf.Clamp01((p.Sure - p.T) * 5); E.Dortgen(o - u * 1.3f, o + w * 1.6f, o + u * 1.3f, o - w * 1.6f, Alfa(Koyu, al)); E.Dortgen(o - u, o + w, o + u, o - w, new Color(p.Renk.r * isik, p.Renk.g * isik, p.Renk.b * isik, al));
            }
        }

        /// <summary>Kesilen ağacın üstünde ne kadarının kaldığı.</summary>
        private void AgacArayuz()
        {
            if (_kesilen == null) return;
            Tree a = _kesilen; Vector2 p = Ekran(a.X, a.Y, _v.Yukseklik(a.X, a.Y) + Mathf.Min(a.Height * 1.1f, 9));
            Cubuk(new Rect(p.x - 45, p.y - 8, 90, 10), 1 - a.BlowsDone / (float)a.Blows, Talas);
            if (_kesHal == ChopState.Resting) Yazi(new Rect(p.x - 80, p.y - 32, 160, 22), "Soluklanıyor", 15, Kagit, TextAnchor.UpperCenter);
        }

        // ------------------------------------------------------------------ editör denemesi: "agac <komut>"
        private string AgacDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
            switch (p[1])
            {
                case "bul": // agac bul <tür> <boy> [açı]: en yakın böyle ağacın yanına gider
                    Tree en = null; float m = float.MaxValue;
                    foreach (Tree a in _orman.Trees) if (a.State == TreeState.Standing && (int)a.Kind == (int)S(2) && (int)a.Size == (int)S(3)) { float q = Uz(a.X - _x, a.Y - _y); if (q < m) { m = q; en = a; } }
                    if (en == null) return "böyle ağaç yok";
                    float aci = p.Length > 4 ? S(4) * Mathf.Deg2Rad : Mathf.PI, u = en.Radius + 1.5f; _x = en.X + Mathf.Cos(aci) * u; _y = en.Y + Mathf.Sin(aci) * u; _h = _v.Yukseklik(_x, _y); YonVer(Derece(en.X - _x, en.Y - _y)); GorGuncelle(); break;
                case "kes": KesBasla(YakinAgacim(), true); break;
                case "birak": KesBirak(); break;
            }
            Tree b = _kesilen ?? YakinAgacim(); int dik = 0; foreach (Tree a in _orman.Trees) if (a.State == TreeState.Standing) dik++;
            string s = b == null ? "ağaç yok" : $"{AgacYazi(b)} boy {b.Height:0.0} vuruş {b.BlowsDone}/{b.Blows}";
            return $"{s}, hâl {_kesHal}, dik {dik}, oynayan {_oynayanAgac.Count}, kütük {_kutuk.Count}, çanta {Liste(_canta)}, stamina {Benim.Stamina:0}, konum {_x:0.0} {_y:0.0}, geçer {_v.Gecer(_x, _y)}";
        }
    }
}
