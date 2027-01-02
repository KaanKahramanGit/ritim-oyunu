using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Derin Kâhin, Araf ve Ölüm Şövalyesi'nin haritadaki yanı: çağrılan yaratıklar, girdabın çekişi, terazi (kemikler HaritaKemik.cs'de) ve TEMSİLİ görünüş. Kendi çizimleri
    /// gelene kadar eldeki karakterlerin boyanmış halini kullanırlar. Kurallar CombatSim ile SummonField'dadır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Seçilebilen karakter sayısı. Sonraki görünüş sıraları (şeytan, melek) seçilmez, dönüşünce görünür.</summary>
        private const int KlasSayi = 11, KlasKahin = 8, KlasAraf = 9, KlasOlum = 10, KlasSeytan = 11, KlasMelek = 12;

        private SummonField _cagri;

        // ------------------------------------------------------------------ kim neye benziyor
        /// <summary>Kendi çizimi olmayanın ödünç aldığı karakter.</summary>
        private static int Benzer(int klas) => klas == KlasKahin ? 4 : klas == KlasOlum ? 1 : klas >= KlasAraf ? 2 : klas;
        private static bool UzakciMi(int klas) { int k = Benzer(klas); return k >= 3 && k <= 6; }
        /// <summary>Görünüş sırası: dönüşen Araf başka boyanır.</summary>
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
            FilmOynat(Film.Tas, a.X, a.Y, a.R * .6f, .7f, MorAk); IzOynat(Iz.Catlak, a.X, a.Y, a.R * .5f, a.R, 1.6f, MorAk, a.X); Cal(_sesKirik, .8f);
        }

        private void CagriAdim()
        {
            _cagri.Step();
            foreach (SummonHit h in _cagri.Hits) if (YaratikBul(h.Target) is Yaratik m) Vur(m, (float)h.DirectionX, -(float)h.DirectionZ, .04f, h.Damage, h.Summon.Owner, DamageType.Spell);
            foreach (Summon s in _cagri.Struck)
            {
                Vector2 p = Haritada(s.X, s.Z); if (!Gorur(p.x, p.y)) continue; float r = (float)s.Ability.Summon.Reach * Olcek;
                if (s.Kind == SummonKind.Sleeper) { HalkaEkle(p.x, p.y, .4f, r * 1.1f, .4f, .9f, Hastalik); FilmOynat(Film.Tas, p.x, p.y, r * .8f, .7f, MorAk); Cal(_sesKukre, .4f); }
                else if (s.Kind != SummonKind.Swarm) { Vector2 d = Yonu(s.Facing); HalkaEkle(p.x + d.x * r * .7f, p.y + d.y * r * .7f, .3f, 1.9f, .28f, .6f, KoyuMor); Cal(_sesAgir, .6f); }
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
            IzOynat(Iz.Yay, y.x + on.x * boy * .3f, y.y + on.y * boy * .3f, boy * .7f, boy * .9f, .3f, KlasIsik[GorunusKlas(f.Id)], (float)yon * Mathf.Deg2Rad + (n % 2 == 0 ? .35f : -.35f)); Cal(_sesDarbe, .4f);
        }

        // ------------------------------------------------------------------ temsili çizim
        private static readonly Color KoyuMor = new Color(.3f, .16f, .42f), Hastalik = new Color(.55f, .8f, .34f), Kor = new Color(1, .48f, .14f), SolukAltin = new Color(1, .93f, .68f), KanGoz = new Color(.86f, .1f, .09f);

        private void YeniKlasDiz(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            float kare = (float)_dunyaSaati.Blend; Color L(Color c, float a = 1) => new Color(c.r * isik, c.g * isik, c.b * isik, a);
            foreach (Summon s in _cagri.Summons)
            {
                Vector2 p = Yer2(s, kare); if (!Gorur(p.x, p.y)) continue;
                float gecen = (_sim.Tick - s.StartTick) / 60f, kalan = (s.EndTick - _sim.Tick) / 60f, g = Mathf.Clamp01(Mathf.Min(gecen * 4, kalan * 3)); SummonSettings a = s.Ability.Summon;
                if (s.Kind == SummonKind.Swarm) { YerDaire(E, p.x, p.y, .7f, .9f, Alfa(KoyuMor, .7f * g)); continue; }
                float vur = Mathf.Clamp01(1 - (_sim.Tick - s.StrikeTick) / 18f);
                if (s.Kind != SummonKind.Sleeper)
                {
                    float r = (float)a.Reach * Olcek, boy = (s.Kind == SummonKind.Walker ? 6.4f : 5) * g;
                    YereSer(Iz.Catlak, p.x, p.y, 2.2f * g, p.x, Isikli(MorAk, isik, .8f * g)); YerDaire(E, p.x, p.y, r - .12f, r, Alfa(KoyuMor, .35f * g));
                    Kol(p.x, p.y, boy, s.Kind == SummonKind.Walker ? .75f : .55f, Yonu(s.Facing), vur, s.Owner); continue;
                }
                float R = (float)a.Sight * Olcek, o = (float)a.Reach * Olcek;
                YerDaire(E, p.x, p.y, 0, R, Alfa(KoyuMor, .28f * g)); YerDaire(E, p.x, p.y, R - .2f, R, Alfa(Hastalik, .7f * g)); YerDaire(E, p.x, p.y, o - .15f, o, Alfa(Hastalik, .8f * g));
                for (int i = 0; i < 10; i++) // içeri dönen kollar: çekiş yerden okunur
                {
                    float u = 1 - Mathf.Repeat(_t * .35f + i * .1f, 1), q = i * 2.4f + _t * 1.4f + (1 - u) * 3; YerSerit(E, p.x, p.y, R * u - .18f, R * u, q, q + .9f, Alfa(Color.Lerp(KoyuMor, Hastalik, .35f), .6f * g * u), 10);
                }
                for (int i = 0; i < 5; i++) { float q = i * 1.257f + _t * .25f; Kol(p.x + Mathf.Cos(q) * o * .55f, p.y + Mathf.Sin(q) * o * .55f, 7 * g * (.8f + i % 3 * .15f), .7f, new Vector2(Mathf.Cos(q), Mathf.Sin(q)), vur, s.Owner + i); }
                Goz(Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 4.2f * g), 1.5f * g, 1);
            }
            for (int kim = 0; kim < _sim.Fighters.Count; kim++)
            {
                Fighter f = _sim.Fighters[kim]; int klas = GorunusKlas(kim); if (klas < KlasKahin || !f.IsAlive || !Gorunur(kim)) continue;
                Vector2 p = Cizilen(kim); float yer = _v.Yukseklik(p.x, p.y), sakla = f.IsHidden ? .35f : 1; Vector3 arka = Dunya(p.x, p.y, yer) + kamera.transform.forward * .9f; float cirp = Mathf.Sin(_t * 5 + kim) * .12f;
                if (klas == KlasKahin) // can azaldıkça açılan göz; ultide tam açık
                {
                    double oran = f.Health / _sim.MaxHealth(kim); bool ulti = f.Casting != null && f.CastingSlot == HeroSettings.Ultimate; int hal = ulti ? 3 : oran > .75 ? 0 : oran > .5 ? 1 : oran > .25 ? 2 : 3;
                    Goz(Dunya(p.x, p.y, yer) + ust * 5.6f, .62f, hal / 3f, sakla);
                }
                else if (klas == KlasAraf) { E.Dortgen(arka + ust * 4.9f - sag * .55f, arka + ust * 5.05f - sag * .1f, arka + ust * 4.9f - sag * .1f, arka + ust * 4.75f - sag * .55f, L(SolukAltin, .9f * sakla)); } // kırık hale parçası
                else if (klas == KlasOlum) { foreach (int y in new[] { -1, 1 }) E.Daire(Dunya(p.x, p.y, yer) + ust * (4.35f + cirp * .3f) + sag * (y * .2f) - kamera.transform.forward * .6f, sag, ust, .1f, Alfa(RuhIsik, .9f * sakla), 8); } // miğferin göz yarığındaki ruh ateşi
                else
                {
                    bool seytan = klas == KlasSeytan; Color c = seytan ? new Color(.16f, .07f, .06f) : SolukAltin;
                    foreach (int y in new[] { -1, 1 })
                    {
                        Vector3 k = arka + ust * 3 + sag * (y * .3f); float ac = 1 + cirp;
                        if (seytan)
                        {
                            E.Dortgen(k, k + sag * (y * 2.9f * ac) + ust * 1.7f, k + sag * (y * 2.2f * ac) - ust * .3f, k - ust * .9f, L(c, .95f * sakla)); E.Dortgen(k, k + sag * (y * 2.9f * ac) + ust * 1.7f, k + sag * (y * 2.75f * ac) + ust * 1.5f, k - ust * .15f, Alfa(Kor, .8f * sakla));
                            Vector3 b = Dunya(p.x, p.y, yer) + ust * 4.3f + sag * (y * .3f); E.Dortgen(b - sag * .13f, b + sag * (y * .38f) + ust * .85f, b + sag * (y * .38f) + ust * .85f, b + sag * .13f, L(c, sakla));
                        }
                        else for (int i = 0; i < 4; i++) { float q = .25f + i * .36f; Vector3 d = sag * (y * Mathf.Cos(q)) + ust * Mathf.Sin(q), n = Vector3.Cross(kamera.transform.forward, d).normalized; E.Dortgen(k + d * .5f, k + d * 1.5f + n * .17f, k + d * (3.1f - i * .25f) * ac, k + d * 1.5f - n * .17f, Alfa(c, (.85f - i * .1f) * sakla)); } // ışıktan ince bıçaklar
                    }
                    if (!seytan) for (int i = 0; i < 9; i++) { if (i % 3 == 2) continue; float q = i * .698f + _t * .4f, q2 = q + .5f; Vector3 h = arka + ust * 4.9f; Vector3 D(float w, float r) => h + sag * (Mathf.Cos(w) * r) + ust * (Mathf.Sin(w) * r * .45f); E.Dortgen(D(q, .95f), D(q2, .95f), D(q2, .75f), D(q, .75f), Alfa(c, .95f * sakla)); } // kırık parçalardan hale
                }
            }

            // yerden kıvrılarak çıkan kol; vururken hedefe doğru iner
            void Kol(float x, float y, float boy, float en, Vector2 d, float vur, int tohum)
            {
                if (boy < .2f) return; const int n = 12; Vector3 dip = Dunya(x, y, _v.Yukseklik(x, y)), ileri = new Vector3(d.x, 0, -d.y); _ha.Clear(); _hb.Clear(); var ic = new List<Vector3>(); var ic2 = new List<Vector3>();
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n, sal = Mathf.Sin(_t * 2.6f + k * 4 + tohum) * .9f * k * (1 - vur), w = en * (1 - k * .88f); Vector3 o = dip + ust * (boy * k * (1 - vur * .55f * k)) + ileri * (boy * (.18f * k * k + vur * .75f * k * k)) + sag * sal;
                    _ha.Add(o - sag * (w + .09f)); _hb.Add(o + sag * (w + .09f)); ic.Add(o - sag * w); ic2.Add(o + sag * w * .55f);
                }
                E.Serit(_ha, _hb, L(Koyu)); E.Serit(ic, ic2, L(KoyuMor));
                for (int i = 2; i < n - 1; i += 2) E.Daire((ic[i] + ic2[i]) * .5f + sag * en * .2f, sag, ust, en * .22f * (1 - i / (float)n), L(Hastalik, .9f), 6);
            }
            void Goz(Vector3 o, float r, float acik, float a = 1)
            {
                float h = Mathf.Max(.07f, acik); E.Daire(o, sag, ust * (.62f * h), r * 1.18f, L(Koyu, a)); if (acik < .1f) return;
                E.Daire(o, sag, ust * (.62f * h), r, Alfa(KanGoz, a)); E.Daire(o, sag * .28f, ust * (.58f * h), r, L(Koyu, a), 10);
            }
        }

        /// <summary>Sürünün küçükleri: çizimleri gelene kadar en küçük yaratığın ufak hali.</summary>
        private void SuruDiz(DizAgi yuruyen, float kare)
        {
            YaratikTuru t = _v.YaratikTurleri[0];
            foreach (Summon s in _cagri.Summons)
            {
                if (s.Kind != SummonKind.Swarm) continue; Vector2 p = Yer2(s, kare), yon = Yonu(s.Facing); if (!Gorur(p.x, p.y)) continue;
                bool sol = yon.x * Mathf.Cos(_aci) + yon.y * Mathf.Sin(_aci) < 0; float e = _sim.Tick - s.StrikeTick < 10 ? (sol ? -.3f : .3f) : 0;
                yuruyen.Ekle(p.x, p.y, _v.Yukseklik(p.x, p.y), (t.dal ? 1.7f : -1.7f) * t.yuruBoy, t.yuru + (int)(Mathf.Repeat(_t * 2.6f + s.StartTick * .1f, 1) * YuruKare) % YuruKare, 10, .096f, sol, e);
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
            int sut = _secili - KlasKahin; if (_sim != null && _ekran == Ekranlar.Oyun && no >= 1 && no <= 3 && usta < 0) { int g = GorunusKlas(Ben); if (g >= KlasSeytan) sut = g - KlasKahin; }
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
