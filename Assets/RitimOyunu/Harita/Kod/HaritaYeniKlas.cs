using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Derin Kâhin, Araf ve Ölüm Şövalyesi'nin haritadaki yanı: çağrılan yaratıklar, girdabın çekişi, terazi ve ek efekt
    /// dokuları (AtlasEfektEk, AtlasKol); kemikler HaritaKemik.cs'de. Ölüm Şövalyesi'nin görünüşü TEMSİLİDİR: Koruyucu'nun boyanmış
    /// hali. Kurallar CombatSim ile SummonField'dadır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Seçilebilen karakter sayısı. Sonraki görünüş sıraları (şeytan, melek) seçilmez, dönüşünce görünür.</summary>
        private const int KlasSayi = 11, KlasKahin = 8, KlasAraf = 9, KlasOlum = 10, KlasSeytan = 11, KlasMelek = 12;

        private SummonField _cagri;

        // ------------------------------------------------------------------ kim neye benziyor
        /// <summary>Saldırısı ve sesi hangi karakterinki gibi işler: Kâhin büyücü, Ölüm Şövalyesi koruyucu, Araf suikastçı gibi.</summary>
        private static int Benzer(int klas) => klas == KlasKahin ? 4 : klas == KlasOlum ? 1 : klas >= KlasAraf ? 2 : klas;
        private static bool UzakciMi(int klas) { int k = Benzer(klas); return k >= 3 && k <= 6; }
        /// <summary>Görünüş sırası: dönüşen Araf'ın kendi bedeni vardır.</summary>
        private int GorunusKlas(int kim)
        {
            int k = KlasOf(kim); if (k != KlasAraf) return k;
            BodyForm b = _sim.Fighters[kim].Form; return b == BodyForm.Devil ? KlasSeytan : b == BodyForm.Angel ? KlasMelek : k;
        }

        /// <summary>Portre: ilk sekizi ortak resimde, yeniler ek resimde.</summary>
        private void PortreCiz(Rect r, int klas, bool yuz = false)
        {
            bool ek = EkPortre(klas); Rect uv = ek ? PortreEkUv(klas) : PortreUv(Benzer(klas)); if (yuz) uv = new Rect(uv.x + uv.width * .22f, uv.y + uv.height * .4f, uv.width * .56f, uv.height * .56f);
            Color eski = GUI.color; GUI.color = eski * PortreBoya(klas); GUI.DrawTextureWithTexCoords(r, ek ? _c.PortreEk : _c.Portreler, uv); GUI.color = eski;
        }
        private static bool EkPortre(int klas) => klas == KlasKahin || klas == KlasAraf;
        private static Color PortreBoya(int klas) => klas == KlasOlum ? new Color(.6f, .88f, 1) : Color.white;
        private static Rect PortreEkUv(int klas) => new Rect((klas - KlasKahin) * .5f, 0, .5f, 1);

        // ------------------------------------------------------------------ çağrılanlar
        private static Vector2 Yer2(Summon s, float kare) => Vector2.Lerp(Haritada(s.PreviousX, s.PreviousZ), Haritada(s.X, s.Z), kare);

        /// <summary>Yerdeki yetenek ilk kez vurdu: kol, sürü ya da girdap doğar.</summary>
        private void Cagir(YerAlani a)
        {
            if (a.Beceri.Summon.Kind == SummonKind.None) return;
            bool tuttu = false; foreach (Yaratik m in _v.Yaratiklar) tuttu |= m.Var && m.C.MaxHealth > 0 && !CreatureSim.IsBoss(m.C) && Uz(m.x - a.X, m.y - a.Y) < a.R + m.Govde;
            _cagri.Call(a.Sahip, a.Beceri, a.Guc, a.X / Olcek, -a.Y / Olcek, tuttu && a.Beceri.Stagger > 0);
            FilmOynat(Film.Ucurum, a.X, a.Y, Mathf.Min(4.5f, a.R * .8f), .7f, Ak); IzOynat(Iz.Yarik, a.X, a.Y, a.R, a.R, 2.4f, Ak, a.X); Cal(_sesKirik, .8f);
        }

        private void CagriAdim()
        {
            _cagri.Step();
            foreach (SummonHit h in _cagri.Hits)
                if (_taret.Find(h.Target) is Turret t) { if (!Misafir) _taret.Hurt(t, h.Damage); }
                else if (YaratikBul(h.Target) is Yaratik m) Vur(m, (float)h.DirectionX, -(float)h.DirectionZ, .04f, h.Damage, h.Summon.Owner, DamageType.Spell);
            foreach (Summon s in _cagri.Struck)
            {
                Vector2 p = Haritada(s.X, s.Z); if (!Gorur(p.x, p.y)) continue; float r = (float)s.Ability.Summon.Reach * Olcek;
                if (s.Kind == SummonKind.Sleeper) { HalkaEkle(p.x, p.y, .4f, r * 1.1f, .4f, .9f, Hastalik); FilmOynat(Film.Ucurum, p.x, p.y, r * .9f, .6f, Ak); Cal(_sesKukre, .4f); }
                else if (s.Kind != SummonKind.Swarm) { Vector2 d = Yonu(s.Facing); HalkaEkle(p.x + d.x * r * .7f, p.y + d.y * r * .7f, .3f, 1.9f, .28f, .6f, KoyuMor); FilmOynat(Film.Tas, p.x + d.x * r * .7f, p.y + d.y * r * .7f, 1.5f, .45f, MorAk); Cal(_sesAgir, .6f); }
                else Cal(_sesTik, .3f);
            }
            if (Misafir) return;
            foreach (Summon s in _cagri.Summons) // girdap yaratıkları da çeker; boss yerinden oynamaz
            {
                if (s.Kind != SummonKind.Sleeper) continue; Vector2 p = Haritada(s.X, s.Z); SummonSettings a = s.Ability.Summon; AbilityEffect e = s.Ability.TargetEffect;
                foreach (Yaratik m in _v.Yaratiklar)
                {
                    if (!m.Var || m.C.MaxHealth <= 0 || m.C.IsShow || CreatureSim.IsBoss(m.C)) continue; float u = Uz(m.x - p.x, m.y - p.y); if (u > a.Sight * Olcek) continue;
                    _yar.Afflict(m.C, s.Ability.Name, 0, (float)e.MoveSpeed, (float)e.Duration); if (u > m.Govde) _yar.Drag(m.C, p.x, p.y, u - (float)a.Speed * Olcek * _dt);
                }
            }
        }

        /// <summary>Girdap yürüyüşün üstüne biner; dash ile çıkılır.</summary>
        private void GirdapCek()
        {
            (double x, double z) = _cagri.PullOn(Ben); if (x != 0 || z != 0) YolYon(new Vector2((float)x, -(float)z), Olcek);
            if (Online) return; (x, z) = _cagri.PullOn(Oteki); if (x != 0 || z != 0) RakipIt(new Vector2((float)x, -(float)z) * (Olcek * _dt));
        }

        /// <summary>Art arda vuran dilimin (Parçala) sonraki vuruşları; ilki yetenek çıkınca vurur.</summary>
        private void DilimVurusu(Fighter f)
        {
            AbilitySettings a = f.Casting; if (a.Shape != AbilityShape.Cone || a.Hits < 2) return;
            int n = InfazNo(f, _sim.Tick, out _); if (_sim.Tick <= f.PhaseStart || InfazNo(f, _sim.Tick - 1, out _) == n) return;
            CikisYeri(f.Id, out Vector2 y, out Vector2 on, out double yon, out _); float boy = (float)a.Range * Olcek * Alan(f.Id);
            Savur(f.Id, boy, Mathf.Cos((float)a.Arc * .5f * Mathf.Deg2Rad), .1f, _sim.AbilityDamage(f.Id, a, f.CastingPower), a.Type, a, f.CastingPower);
            IzOynat(Iz.Pence, y.x + on.x * boy * .3f, y.y + on.y * boy * .3f, boy * .6f, boy * .8f, .34f, Ak, (float)yon * Mathf.Deg2Rad + (n % 2 == 0 ? .35f : -.35f)); Cal(_sesDarbe, .4f);
        }

        // ------------------------------------------------------------------ çizim
        private static readonly Color KoyuMor = new Color(.3f, .16f, .42f), Hastalik = new Color(.55f, .8f, .34f), Kor = new Color(1, .48f, .14f), SolukAltin = new Color(1, .93f, .68f), KanGoz = new Color(.86f, .1f, .09f);

        /// <summary>AtlasEfektEk'in küçük kareleri (256); ilk sekizi küçük yaratığın koşusudur.</summary>
        private enum EkResim { Kos, Isir = 8, Cik = 10, KanOku = 12, IsikMizragi, Kanca, Halka }

        private static Rect EkIzUv(Iz i) { int n = i - Iz.Girdap; return new Rect((n % 4 * 512 + 3) / 2048f, 1 - (n / 4 * 512 + 509) / 2560f, 506 / 2048f, 506 / 2560f); }
        private static Rect EkUv(int kare, float pay = 2) => new Rect((kare % 8 * 256 + pay) / 2048f, 1 - (1024 + kare / 8 * 256 + 254) / 2560f, (256 - 2 * pay) / 2048f, 252 / 2560f);

        /// <summary>Uçan resim; sağa bakan çizim uçtuğu yöne çevrilir.</summary>
        private void EkMermi(EkResim ne, Vector3 o, Vector3 yon, float yari, float isik)
        {
            Transform k = kamera.transform; Vector3 d = Vector3.ProjectOnPlane(yon, k.forward); d = d.sqrMagnitude < 1e-4f ? k.right : d.normalized; Vector3 u = Vector3.Cross(k.forward, d);
            _c.ResimliEk.Kare(o, d * yari, u * yari, EkUv((int)ne), new Color(isik, isik, isik), Vector3.Dot(u, k.up) < 0);
        }

        /// <summary>Şeytanın zinciri: atanın elinden kancaya kadar halkalar.</summary>
        private void ZincirCiz(Mermi m, Vector3 uc, float isik)
        {
            Vector2 b = Cizilen(m.Sahip); Vector3 el = Dunya(b.x, b.y, _v.Yukseklik(b.x, b.y) + 2.4f), yol = uc - el; float boy = yol.magnitude; if (boy < .1f) return;
            Vector3 d = yol / boy, u = Vector3.Cross(kamera.transform.forward, d).normalized; float g = Mathf.Lerp(isik, 1, .4f); const float parca = 2.2f; Rect uv = EkUv((int)EkResim.Halka, 0);
            for (float s = Mathf.Max(0, boy - 1); s > 0; s -= parca) // kancadan geriye doğru dizilir
            {
                float q = Mathf.Min(parca, s), oran = q / parca; _c.ResimliEk.Kare(el + d * (s - q * .5f), d * (q * .5f), u * (parca * .5f), new Rect(uv.xMax - uv.width * oran, uv.y, uv.width * oran, uv.height), new Color(g, g, g));
            }
            EkMermi(EkResim.Kanca, uc, d, 1.7f, g);
        }

        /// <summary>Yeni karakterlerin önüne açılan dilimi: kan hilali, fısıltı ya da pençe izi.</summary>
        private void EkDilim(int gorunus, int tus, float x, float y, float dx, float dy, float boy, float don)
        {
            float ox = x + dx * boy * .3f, oy = y + dy * boy * .3f;
            if (gorunus != KlasKahin) { IzOynat(Iz.Pence, ox, oy, boy * .6f, boy * .8f, .4f, Ak, don); FilmOynat(Film.Kivilcim, x + dx * boy * .65f, y + dy * boy * .65f, 1.5f, .35f, KizilAk, 1.8f); }
            else if (tus == 0) { IzOynat(Iz.KanHilal, ox, oy, boy * .5f, boy * .78f, .5f, Ak, don); FilmOynat(Film.KanPatla, x + dx * boy * .6f, y + dy * boy * .6f, 2.1f, .5f, Ak, 1.8f); }
            else for (int i = 0; i < 2; i++) IzOynat(Iz.Fisilti, ox, oy, boy * .25f, boy * .8f, .8f, i == 0 ? Ak : new Color(1, 1, 1, .6f), don, i * .18f);
        }

        /// <summary>Araf atılmasını bitirdi: şeytan yeri kor gibi çatlatır, melek ışıkla iner.</summary>
        private void EkInis(int gorunus, Vector2 y)
        {
            if (gorunus == KlasSeytan) { IzOynat(Iz.Kor, y.x, y.y, 2, 4.8f, 2, Ak, _t); FilmOynat(Film.Patlama, y.x, y.y, 2.8f, .5f, Ak); FilmOynat(Film.Tas, y.x, y.y, 3.2f, .7f, Ak); Cal(_sesDarbe, .9f); }
            else if (gorunus == KlasMelek) { IzOynat(Iz.IsikHalka, y.x, y.y, 1.5f, 4.6f, .9f, Ak, _t); FilmOynat(Film.IsikSutun, y.x, y.y, 4.4f, .8f, Ak); Cal(_sesDarbe, .8f); }
            else FilmOynat(Film.Kivilcim, y.x, y.y, 2, .4f, KlasIsik[gorunus], 1.8f);
        }

        private readonly List<(float uzak, Vector3 yer, float boy, int kare, bool sol)> _kol = new List<(float, Vector3, float, int, bool)>();

        private void YeniKlasDiz(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            float kare = (float)_dunyaSaati.Blend, parlak = Mathf.Lerp(isik, 1, .3f); Color L(Color c, float a = 1) => new Color(c.r * isik, c.g * isik, c.b * isik, a);
            _kol.Clear();
            foreach (Summon s in _cagri.Summons)
            {
                Vector2 p = Yer2(s, kare); if (!Gorur(p.x, p.y)) continue;
                float gecen = (_sim.Tick - s.StartTick) / 60f, kalan = (s.EndTick - _sim.Tick) / 60f, g = Mathf.Clamp01(Mathf.Min(gecen * 4, kalan * 3)); SummonSettings a = s.Ability.Summon;
                if (s.Kind == SummonKind.Swarm) { Kucuk(s, p, gecen, kalan); continue; }
                if (s.Kind != SummonKind.Sleeper)
                {
                    float r = (float)a.Reach * Olcek; YerDaire(E, p.x, p.y, r - .12f, r, Alfa(KoyuMor, .35f * g));
                    Kol(s, p.x, p.y, s.Kind == SummonKind.Walker ? 8.2f : 6.6f, Yonu(s.Facing), s.StartTick, gecen, kalan); continue;
                }
                float R = (float)a.Sight * Olcek, o = (float)a.Reach * Olcek;
                YereSer(Iz.Girdap, p.x, p.y, R, _t * 1.3f, Isikli(Ak, parlak, .92f * g)); YereSer(Iz.Girdap, p.x, p.y, o * 1.1f, _t * 2.4f, Isikli(Ak, parlak, .7f * g), .45f); // içi dışından hızlı döner
                YerDaire(E, p.x, p.y, R - .2f, R, Alfa(Hastalik, .7f * g)); YerDaire(E, p.x, p.y, o - .15f, o, Alfa(Hastalik, .8f * g));
                for (int i = 0; i < 5; i++) { float q = i * 1.257f + .3f; Kol(s, p.x + Mathf.Cos(q) * o * .7f, p.y + Mathf.Sin(q) * o * .7f, 7.4f * (.8f + i % 3 * .15f), new Vector2(Mathf.Cos(q), Mathf.Sin(q)), i * 13, gecen - i * .07f, kalan - i * .05f); }
                Goz(Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 4.2f * g), 1.5f * g, 1);
            }
            _kol.Sort((a, b) => b.uzak.CompareTo(a.uzak)); // öndeki kol arkadakini örter
            foreach (var k in _kol)
            {
                var uv = new Rect((k.kare % 6 * 256 + 2) / 1536f, 1 - (k.kare / 6 * 512 + 510) / 1024f, 252 / 1536f, 508 / 1024f);
                _c.Kollar.Kare(k.yer + ust * (k.boy * .46f) - kamera.transform.forward * .6f, sag * (k.boy * (k.sol ? -.25f : .25f)), ust * (k.boy * .5f), uv, new Color(parlak, parlak, parlak));
            }
            for (int kim = 0; kim < _sim.Fighters.Count; kim++) // Ölüm Şövalyesi'nin göz yarığındaki ruh ateşi; Kâhin'in canı azaldıkça açılan göz; ultide tam açık
            {
                Fighter f = _sim.Fighters[kim]; int klas = KlasOf(kim); if (klas != KlasKahin && klas != KlasOlum || !f.IsAlive || !Gorunur(kim)) continue;
                Vector2 p = Cizilen(kim);
                if (klas == KlasOlum)
                {
                    Vector3 goz = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y)) + ust * (4.35f + Mathf.Sin(_t * 5 + kim) * .036f) - kamera.transform.forward * .6f;
                    foreach (int y in new[] { -1, 1 }) E.Daire(goz + sag * (y * .2f), sag, ust, .1f, Alfa(RuhIsik, f.IsHidden ? .3f : .9f), 8);
                    continue;
                }
                double oran = f.Health / _sim.MaxHealth(kim); bool ulti = f.Casting != null && f.CastingSlot == HeroSettings.Ultimate; int hal = ulti ? 3 : oran > .75 ? 0 : oran > .5 ? 1 : oran > .25 ? 2 : 3;
                Goz(Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y)) + ust * 5.6f, .62f, hal / 3f, f.IsHidden ? .35f : 1);
            }

            // yerden çıkan kol: 0-2 yükselir, 3-5 salınır, 7-9 vurur, 9-11 çekilir
            void Kol(Summon s, float x, float y, float boy, Vector2 d, int tohum, float gecen, float kalan)
            {
                if (gecen < 0 || kalan < 0) return; int vur = _sim.Tick - s.StrikeTick, k;
                if (gecen < .36f) k = (int)(gecen / .12f); else if (kalan < .3f) k = 11 - (int)(kalan / .1f); else if (vur >= 0 && vur < 22) k = vur < 3 ? 7 : vur < 14 ? 8 : 9;
                else { int q = (int)Mathf.Repeat(_t * 4.5f + tohum * .37f, 4); k = q == 3 ? 4 : 3 + q; }
                Vector3 yer = Dunya(x, y, _v.Yukseklik(x, y)); _kol.Add((Vector3.Dot(yer, kamera.transform.forward), yer, boy, k, EkranHarita(d.x, d.y).x < 0));
            }
            // sürünün küçüğü: yerden çıkar, koşar, ısırır, geri batar
            void Kucuk(Summon s, Vector2 p, float gecen, float kalan)
            {
                int vur = _sim.Tick - s.StrikeTick, k = gecen < .14f ? 11 : gecen < .28f || kalan < .15f ? 10 : kalan < .3f ? 11 : vur >= 0 && vur < 12 ? vur < 7 ? 9 : 8 : (int)Mathf.Repeat(_t * 13 + s.StartTick * .7f + p.x, 8);
                Vector2 d = Yonu(s.Facing); const float yari = 1.15f; YerDaire(E, p.x, p.y, 0, .8f, new Color(0, 0, 0, .3f * Mathf.Clamp01(Mathf.Min(gecen, kalan) * 4)));
                _c.ResimliEk.Kare(Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y)) + ust * (yari * .78f) - kamera.transform.forward * .5f, sag * (EkranHarita(d.x, d.y).x < 0 ? -yari : yari), ust * yari, EkUv(k), new Color(parlak, parlak, parlak));
            }
            void Goz(Vector3 o, float r, float acik, float a = 1)
            {
                float h = Mathf.Max(.07f, acik); E.Daire(o, sag, ust * (.62f * h), r * 1.18f, L(Koyu, a)); if (acik < .1f) return;
                E.Daire(o, sag, ust * (.62f * h), r, Alfa(KanGoz, a)); E.Daire(o, sag * .28f, ust * (.58f * h), r, L(Koyu, a), 10);
            }
        }


        // ------------------------------------------------------------------ ekran
        private AbilitySettings Tusta(int i) => _sim.Ability(Ben, i).Ability;
        private string BedelYazi(int i)
        {
            double c = _sim.HealthCost(Ben, i); AbilitySettings a = Tusta(i); if (a.ManaCost <= 0 && a.ManaPerSecond > 0) return Say(a.ManaPerSecond) + "/sn";
            return c > 0 && a.ManaCost > 0 ? Say(a.ManaCost) + "+" + Say(System.Math.Ceiling(c)) : c > 0 ? Say(System.Math.Ceiling(c)) : Say(a.ManaCost);
        }

        /// <summary>Simge: ilk sekiz karakter ortak resimde, yeniler ve dönüşmüş bedenler ek resimde.</summary>
        private bool EkSimge(Rect k, int no, int usta)
        {
            if (_secili < KlasKahin) return false;
            int sat = usta >= 0 ? 5 + usta : no; if (_secili == KlasOlum) { KemikSimge(k, sat); return true; }
            int sut = _secili - KlasKahin; if (_sim != null && _ekran == Ekranlar.Oyun && no >= 1 && no <= 3 && usta < 0) { int g = GorunusKlas(Ben); if (g >= KlasSeytan) sut = g - KlasSeytan + 2; }
            GUI.DrawTextureWithTexCoords(k, _c.SimgeEk, new Rect((sut + .02f) / 4f, 1 - (sat + .98f) / 8f, .96f / 4f, .96f / 8f)); return true;
        }

        /// <summary>Can çubuğunun üstünde terazi ve kalkan. Dönen: kapladığı yükseklik.</summary>
        private float TeraziCiz(float x, float y, float en, Fighter f)
        {
            if (f.Shield > 0) { Kutu(new Rect(x + 2, y + 2, (en - 4) * Mathf.Clamp01((float)(f.Shield / _sim.MaxHealth(Ben))), 4), SolukAltin); Yazi(new Rect(x, y - 1, en - 6, 17), "+" + Say(System.Math.Ceiling(f.Shield)), 12, SolukAltin, TextAnchor.MiddleRight, true); }
            if (f.Trait.Kind != TraitKind.Scales) return 0;
            var r = new Rect(x, y - 20, en, 14); _alan.Add(r); Kutu(r, Murekkep); float orta = r.center.x, yari = en / 2 - 2;
            if (f.Form != BodyForm.Human)
            {
                float oran = Mathf.Clamp01((f.FormEnd - _sim.Tick) / (float)Mathf.Max(1, CombatSim.ToTicks(_kahraman.Ability(Ben, HeroSettings.Ultimate).FormTime))); bool seytan = f.Form == BodyForm.Devil;
                Kutu(new Rect(r.x + 2, r.y + 2, (en - 4) * oran, 10), seytan ? Kor : SolukAltin); Yazi(r, seytan ? "ŞEYTAN" : "MELEK", 11, Koyu, TextAnchor.MiddleCenter, true); return 22;
            }
            if (f.IsBroken) { Kutu(new Rect(r.x + 2, r.y + 2, en - 4, 10), new Color(.34f, .33f, .32f)); Yazi(r, "terazi kırık", 11, Kagit, TextAnchor.MiddleCenter); return 22; }
            float b = (float)(f.Balance / CombatSim.BalanceEnd); bool uc = Mathf.Abs(b) >= 1, yan = uc && Mathf.Repeat(_t, .5f) < .25f;
            Kutu(b < 0 ? new Rect(orta + yari * b, r.y + 2, -yari * b, 10) : new Rect(orta, r.y + 2, yari * b, 10), yan ? Color.white : b < 0 ? Kor : SolukAltin); Kutu(new Rect(orta - 1, r.y, 2, 14), Kagit);
            Yazi(new Rect(r.x + 4, r.y, 80, 14), "şeytan", 10, Kagit, TextAnchor.MiddleLeft); Yazi(new Rect(r.xMax - 84, r.y, 80, 14), "melek", 10, Kagit, TextAnchor.MiddleRight); return 22;
        }

        /// <summary>İpucunda yalnız bu karakterlerde olan satırlar.</summary>
        private void YeniIpucu(List<(string, int, Color)> s, AbilitySettings a, double guc)
        {
            KemikIpucu(s, a, guc);
            SummonSettings c = a.Summon;
            if (c.Kind != SummonKind.None) s.Add(((c.Kind == SummonKind.Sleeper ? "Girdabın ortası: " : c.Count > 1 ? c.Count + " küçük yaratık: " : "Kol: ") + Say(c.Damage * guc * _sim.Fervour(Ben) * Benim.Stats.SpellDamage) + " hasar, " + Say(c.Interval) + " sn'de bir, " + Say(c.Time) + " sn", 14, Color.white));
            if (a.HealPerTarget > 0) s.Add(("Değdiği her hedef için +" + Say(a.HealPerTarget) + " can", 13, Yesil));
            if (a.Shield > 0) s.Add(("Kalkan " + Say(a.Shield * guc) + ", " + Say(a.ShieldTime) + " sn", 13, SolukAltin));
            if (a.CharmTime > 0) s.Add(("Yaratıklar " + Say(a.CharmTime) + " sn birbirine saldırır; boss etkilenmez", 13, Hastalik));
            if (a.Balance != 0) s.Add(("Teraziyi " + Say(System.Math.Abs(a.Balance)) + " puan " + (a.Balance < 0 ? "şeytana" : "meleğe") + " kaydırır", 13, a.Balance < 0 ? Kor : SolukAltin));
            if (a.BalanceOnward > 0) s.Add(("Teraziyi " + Say(a.BalanceOnward) + " puan ağır basan yana kaydırır", 13, Kagit));
        }
    }
}
