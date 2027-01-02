using System;
using System.Collections.Generic;
using System.Globalization;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Skill.Client;
using RitimOyunu.Game.Skill.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Seviye, pasif ve 1-4 tuşlarındaki yetenekler: tuşu komuta çevirir, mermiyi ve yerdeki alanı haritada yürütür,
    /// efektleri ve alttaki yetenek çubuğunu çizer. Kurallar HeroSim ile CombatSim'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        [SerializeField] private HeroTuning karakterAyari;

        private sealed class YerAlani { public AbilitySettings Beceri; public double Guc; public int Sahip, Vurus; public float X, Y, X0, Y0, R, T; public Color Renk; }
        private sealed class Golge { public float X, Y, T; public Color Renk; public int Klas = -1, Kare; public bool Sol; }

        private const float GolgeSure = .35f;
        private HeroSim _kahraman; private SkillTotals _gucum;
        private readonly List<YerAlani> _yerAlani = new List<YerAlani>();
        private readonly List<Golge> _golge = new List<Golge>(); private readonly List<int> _atilan = new List<int>(); // atılanın tuşu, atılmıyorsa -1
        private readonly List<(int bas, int vurus, HashSet<int> kimler)> _taranan = new List<(int, int, HashSet<int>)>(); // dövüşçünün süren hamlesinde değdiği yaratıklar
        private int _sonSeviye = 1, _redTus = -1; private float _redAn; private bool _ustaAcik;

        /// <summary>Ağacın ve seviye pasifinin toplamı.</summary>
        private SkillTotals Gucum => _gucum;
        private HeroSettings Kahramanlar => karakterAyari.Heroes;

        // ------------------------------------------------------------------ kurallarla bağ
        private void BeceriKur()
        {
            if (!karakterAyari) { Debug.LogError("Harita: karakter yetenekleri ayar dosyası bağlı değil, başlangıç değerleri kullanılıyor"); karakterAyari = ScriptableObject.CreateInstance<HeroTuning>(); }
            _kahraman = new HeroSim(Kahramanlar); _kahraman.AddPlayer(_secili); foreach (Rakip r in _otekiler) _kahraman.AddPlayer(r.Klas); GucUygula(Ben);
        }

        private void SeviyeKomut(HeroAction ne, int deger = 0)
        {
            if (Misafir && ne == HeroAction.GainLevels) { KareYaz(InputKind.Hero, (int)ne, deger); return; } // seviyeyi oda sahibi tutar, duruma yazılıp gelir
            if (_kahraman != null && _kahraman.Submit(new HeroCommand(_kahraman.Tick, Ben, ne, deger))) KareYaz(InputKind.Hero, (int)ne, deger);
        }
        private void YeniKosu() => SeviyeKomut(HeroAction.NewRun);

        private readonly GearLoadout[] _loadouts = new GearLoadout[OnlineRules.MaxPlayers];
        private readonly int[] _gearHands = new int[OnlineRules.MaxPlayers];
        private readonly WeaponSettings[] _gearWeapons = new WeaponSettings[OnlineRules.MaxPlayers];
        private GearLoadout _localLoadout;
        private int _gearRevision;

        private void SyncGear(int id, IReadOnlyList<int> codes)
        {
            var fighter = _sim.Fighters[id];
            if (_loadouts[id] == null || !_loadouts[id].Matches(codes))
                _loadouts[id] = id == Ben && _localLoadout.Matches(codes) ? _localLoadout : new GearLoadout(_esyaAyar, codes);
            else if (_gearHands[id] == fighter.Hand && _gearWeapons[id] == fighter.Weapon) return;
            ApplyStats(id, _yetenek.Build(id).Totals.With(_kahraman.Passive(id), yetenekAyari.Skills));
        }

        private void ApplyStats(int id, SkillTotals skills)
        {
            var fighter = _sim.Fighters[id];
            var stats = skills.ForFighter();
            stats.ExtraHealth += _kahraman.LevelHealth(id); stats.ExtraMana += _kahraman.LevelMana(id);
            _gearHands[id] = fighter.Hand;
            _gearWeapons[id] = fighter.Weapon;
            _loadouts[id]?.Apply(stats, fighter.Hand, fighter.Weapon);
            _sim.SetStats(id, stats);
        }

        /// <summary>Ağaç, seviye ya da karakter değişince güçlendirmeleri ve tuşları dövüşe geçirir.</summary>
        private void GucUygula(int kim)
        {
            if (kim != Ben && !Online) return; // deneme rakibi hep aynı güçtedir
            SkillTotals t = _yetenek.Build(kim).Totals.With(_kahraman.Passive(kim), yetenekAyari.Skills);
            ApplyStats(kim, t);
            _sim.SetHeroLevel(kim, _kahraman.Level(kim));
            _sim.SetAbilities(kim, _kahraman.Slots(kim, t), _kahraman.Kit(kim).Trait);
            if (kim != Ben) return;
            _gucum = t; int sv = _kahraman.Level(Ben);
            if (sv > _sonSeviye)
            {
                string yeni = "";
                for (int i = 0; i < HeroSettings.AbilityCount; i++)
                    if (Kahramanlar.UnlockLevels[i] > _sonSeviye && Kahramanlar.UnlockLevels[i] <= sv) yeni += (yeni.Length > 0 ? ", " : "") + _kahraman.Ability(Ben, i).Name + " (" + (i + 1) + ")";
                Mesaj("Seviye " + sv + ", +" + Say((sv - _sonSeviye) * Kahramanlar.HealthPerLevel) + " can, +" + Say((sv - _sonSeviye) * Kahramanlar.ManaPerLevel) + " mana" + (yeni.Length > 0 ? ": " + yeni + " açıldı" : _kahraman.UltimatePoints(Ben) > 0 ? ": ulti puanın var" : ""));
                IzOynat(Iz.Aura, _x, _y, .6f, 4, .9f, AltinAk); FilmOynat(Film.Kivilcim, _x, _y, 3, .7f, AltinAk, 2.4f); Cal(_sesSavustur, .7f);
            }
            _sonSeviye = sv;
        }

        private void BeceriBas(int tus)
        {
            if (SayfaAcik || Havada) return;
            bool acik = Benim.IsChannelling && Benim.CastingSlot == tus;
            if (!acik && !_sim.IsReady(Ben, tus)) { _redTus = tus; _redAn = _t; return; }
            double yon = Nisan(tus); if (!acik && Tusta(tus).Bond.Kind != BondKind.None && _kemik.Aimed(Ben, Tusta(tus).Range, yon, _nisan / Olcek) == CombatSim.NoTarget) { _redTus = tus; _redAn = _t; return; } // bağlanacak kimse yok: bedeli boşa gitmesin
            Komut(Ben, CombatAction.Ability, yon, tus);
        }

        private int KlasOf(int kim) => kim == Ben ? _secili : _otekiler[kim - 1].Klas;
        /// <summary>Savaşçının kasırgası: gövde de döner. Öteki karakterlerin çok vuran yetenekleri dönmez.</summary>
        private bool Donuyor(Fighter f) => CokVuran(f) && KlasOf(f.Id) == 0;
        /// <summary>Suikastçının ultisi: kendisi silikleşir, gölge kopyaları alanı biçer.</summary>
        private bool GolgeInfazi(Fighter f) => CokVuran(f) && KlasOf(f.Id) == 2;
        private static bool CokVuran(Fighter f) => f.Phase == FighterPhase.Strike && f.Casting != null && f.Casting.Shape == AbilityShape.Circle && f.Casting.Hits > 1;

        // ------------------------------------------------------------------ renkler
        private static readonly Color Ates = new Color(1, .5f, .16f), Buz = new Color(.55f, .84f, 1), Mor = new Color(.68f, .46f, .98f), Celik = new Color(.86f, .88f, .92f), Yesil = new Color(.5f, .86f, .42f), Mavi = new Color(.25f, .47f, .93f);
        private static Color[][] _beceriRenk;
        /// <summary>İlk kullanımda kurulur: öteki dosyalardaki renkler o zaman kesin hazırdır.</summary>
        private static Color[][] BeceriRenkleri => _beceriRenk ??= new[]
        {
            new[] { Celik, Ates, Celik, Ates }, new[] { Altin, Altin, Toprak, Altin }, new[] { Mor, Yesil, new Color(.62f, .62f, .68f), Mor }, new[] { Celik, Yesil, Turkuaz, Yesil },
            new[] { Ates, Buz, Mor, Ates }, new[] { Davul, Yesil, Altin, Davul }, new[] { Zehir, Zehir, new Color(.8f, .6f, .2f), Zehir }, new[] { Toprak, Celik, Ates, Ates },
            new[] { Mor, Mor, Hastalik, Hastalik }, new[] { Kor, SolukAltin, Celik, SolukAltin }, new[] { Kemik, RuhIsik, RuhIsik, Kemik }, new[] { Kor, Kor, Kor, Kor }, new[] { SolukAltin, SolukAltin, SolukAltin, SolukAltin } // Kâhin, Araf, Ölüm Şövalyesi, şeytan, melek
        };

        private Color BeceriRenk(int kim, int tus) => BeceriRenkleri[GorunusKlas(kim)][Mathf.Clamp(tus, 0, 3)];

        // ------------------------------------------------------------------ olaylar
        private void BeceriBasladi(int kim) => Cal(_sesAgir, _sim.Fighters[kim].CastingSlot == HeroSettings.Ultimate ? .8f : .35f);

        /// <summary>Hazırlık bitti: yakın olanları CombatSim vurur, mermi ve yerdeki alan burada doğar.</summary>
        private void BeceriCikti(int kim)
        {
            Fighter f = _sim.Fighters[kim]; AbilitySettings a = f.Casting; if (a == null) return;
            if (a.Pulse) { DavulVurusu(f); return; } // süren davulun ilk vuruşu; sonrakiler DavulAdim'da
            CikisYeri(kim, out Vector2 y, out Vector2 on, out double yon, out double uzak); Color renk = BeceriRenk(kim, f.CastingSlot);
            float r = (float)a.Radius * Olcek * Alan(kim), boy = (float)a.Range * Olcek * Alan(kim);
            Cal(a.Heals ? _sesSavustur : _sesDarbe, f.CastingSlot == HeroSettings.Ultimate ? 1 : .5f);
            switch (a.Shape)
            {
                case AbilityShape.Cone:
                    Savur(kim, boy, Mathf.Cos((float)a.Arc * .5f * Mathf.Deg2Rad), .3f, _sim.AbilityDamage(kim, a, f.CastingPower), a.Type, a, f.CastingPower);
                    if (a.Element == DamageElement.Fire) _silahAlani.Ignite((y.x + on.x * boy * .5f) / Olcek, -(y.y + on.y * boy * .5f) / Olcek, boy * .5f / Olcek);
                    break;
                case AbilityShape.Circle:
                    if (a.Hits > 1) break; // sürerken çizilir
                    if (a.Push < 0) HalkaEkle(y.x, y.y, r * 1.02f, 1, .45f, .4f, renk); else HalkaEkle(y.x, y.y, .5f, r * 1.02f, .4f, .4f, renk);
                    BeceriPatlat(a, f.CastingPower, kim, y.x, y.y, r, .3f);
                    break;
                case AbilityShape.Projectile:
                    for (int i = 0; i < a.Count; i++)
                    {
                        Vector2 d = Yonu(yon + (a.Count > 1 ? a.Arc * (i / (a.Count - 1.0) - .5) : 0)); float h = _v.Yukseklik(y.x, y.y) + 2.7f;
                        _mermi.Add(new Mermi
                        {
                            Tur = a.Type == DamageType.Projectile ? MermiTur.Ok : a.Type == DamageType.Melee ? MermiTur.Bicak : MermiTur.Buyu, Sahip = kim, Beceri = a, Guc = f.CastingPower, Renk = renk, Vurulan = new HashSet<int>(),
                            X = y.x + d.x * 1.4f, Y = y.y + d.y * 1.4f, H = h, H0 = h, Dx = d.x, Dy = d.y, Hiz = (float)a.Speed * Olcek, Menzil = (float)a.Range * Olcek
                        });
                    }
                    break;
                case AbilityShape.Ground when a.Turret == TurretUse.Place: break; // tareti TurretField kurar
                case AbilityShape.Ground:
                    Vector2 k = y + on * YereUzaklik(f, uzak);
                    _yerAlani.Add(new YerAlani { Beceri = a, Guc = f.CastingPower, Sahip = kim, X = k.x, Y = k.y, X0 = y.x, Y0 = y.y, R = r, Renk = renk });
                    break;
            }
            BeceriResmi(kim, a, f.CastingSlot, y.x, y.y, r, boy, (float)yon); if (a.AllyRadius > 0) DostaIsik(f, a);
        }

        private static float YereUzaklik(Fighter f, double uzak) => Mathf.Min((float)uzak, (float)f.Casting.Range) * Olcek;

        /// <summary>Yeteneğin çıktığı yer: kendisi ya da yere diktiği asa.</summary>
        private void CikisYeri(int kim, out Vector2 yer, out Vector2 on, out double yon, out double uzak)
        {
            _sim.CastPoint(kim, out double x, out double z, out yon, out uzak); on = Yonu(yon); Fighter f = _sim.Fighters[kim];
            yer = f.IsPlanted && (x != f.X || z != f.Z) ? Haritada(x, z) : Yeri(kim);
        }

        private void BeceriVur(AbilitySettings a, double guc, int sahip, int kim, float x, float y) => _sim.Report(new RangedHit(a, guc, sahip, kim, x / Olcek, -y / Olcek));

        private void BeceriAlanVur(AbilitySettings a, double guc, int sahip, float x, float y, float r)
        {
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                Vector2 k = Yeri(i);
                if (_sim.CanHarm(sahip, i) && _sim.CanBeHit(i) && Uz(k.x - x, k.y - y) < r) BeceriVur(a, guc, sahip, i, x, y);
            }
        }

        /// <summary>Mermi birine değdi. Doğruysa mermi biter.</summary>
        private bool BeceriDegdi(Mermi m, int kim)
        {
            m.Vurulan.Add(kim);
            if (m.Beceri.Radius > 0) return true; // patlayınca vurur
            BeceriVur(m.Beceri, m.Guc, m.Sahip, kim, m.X - m.Dx * 3, m.Y - m.Dy * 3);
            return !m.Beceri.Pierce;
        }

        /// <summary>Yaratığa değen yetenek mermisi. Delip geçen aynı yaratığa bir kez vurur; ~Id dövüşçü numaralarıyla karışmaz.</summary>
        private bool BeceriYaratigaDegdi(Mermi m, Yaratik y)
        {
            m.Vurulan.Add(~y.C.Id);
            if (m.Beceri.Radius > 0) return true; // patlayınca vurur
            if (m.Beceri.Damage > 0) Vur(y, m.Dx, m.Dy, .2f, _sim.AbilityDamage(m.Sahip, m.Beceri, m.Guc), m.Sahip, m.Beceri.Type, m.Beceri, m.Guc);
            return !m.Beceri.Pierce;
        }

        /// <summary>Alandaki yaratıklara vurur. Hasarsız yetenek (iyileştirme, güçlendirme) onları ürkütmez.</summary>
        private void BeceriPatlat(AbilitySettings a, double guc, int sahip, float x, float y, float r, float sure) { if (a.Element == DamageElement.Fire) _silahAlani.Ignite(x / Olcek, -y / Olcek, r / Olcek); if (a.Damage > 0 || a.Shield > 0 && a.Push > 0) Patlat(x, y, r, sure, _sim.AbilityDamage(sahip, a, guc), sahip, a.Type, a, guc); }

        /// <summary>Atılırken ve dönerken değilen yaratıklar: her vuruşta her yaratığa bir kez, dövüşçülerdeki kuralın aynısı.</summary>
        private void BeceriYaratikTara(Fighter f, float x, float y, float r)
        {
            AbilitySettings a = f.Casting; if (r <= 0 || a.Damage <= 0 && a.Splinters <= 0) return;
            int n = Mathf.Max(1, a.Hits), boy = Mathf.Max(1, f.PhaseEnd - f.PhaseStart), no = Mathf.Clamp((_sim.Tick - f.PhaseStart) * n / boy, 0, n - 1);
            while (_taranan.Count <= f.Id) _taranan.Add((0, 0, new HashSet<int>()));
            (int bas, int vurus, HashSet<int> kimler) = _taranan[f.Id];
            if (bas != f.PhaseStart || vurus != no) { kimler.Clear(); _taranan[f.Id] = (f.PhaseStart, no, kimler); }
            foreach (Yaratik m in _v.Yaratiklar)
            {
                float dx = m.x - x, dy = m.y - y;
                if (!m.Var || Uz(dx, dy) >= r + m.Govde || !kimler.Add(m.C.Id)) continue;
                if (a.Damage <= 0) { if (m.C.IsAlive && m.C.MaxHealth > 0 && !m.C.IsShow) _sim.Dealt(f.Id, ~m.C.Id, 0, a); } // yalnız kıymık saplar
                else Vur(m, dx, dy, .2f, _sim.AbilityDamage(f.Id, a, f.CastingPower), f.Id, a.Type, a, f.CastingPower);
            }
            if (a.Damage > 0) { KutuKir(f.Id, (X, Y, R) => Uz(X - x, Y - y) < r + R); TaretVur(f.Id, _sim.AbilityDamage(f.Id, a, f.CastingPower), (X, Y, R) => Uz(X - x, Y - y) < r + R, kimler.Add); }
            else // yalnız kıymık saplar
            {
                foreach (Turret t in _taret.Turrets)
                { Vector2 p = Haritada(t.X, t.Z); if (_sim.CanHarm(f.Id, t.Owner) && Uz(p.x - x, p.y - y) < r + TaretGovde && kimler.Add(t.TargetId)) _sim.Dealt(f.Id, t.TargetId, 0, a); }
                if (BaseDusmani(f.Id)) foreach (var b in Yapilar()) if (Uz(b.Yer.x - x, b.Yer.y - y) < r + b.Yari && kimler.Add(b.No)) _sim.Dealt(f.Id, b.No, 0, a);
            }
        }

        private void BeceriPatladi(Mermi m)
        {
            float r = (float)m.Beceri.Radius * Olcek * Alan(m.Sahip);
            BeceriPatlat(m.Beceri, m.Guc, m.Sahip, m.X, m.Y, r, .3f); BeceriAlanVur(m.Beceri, m.Guc, m.Sahip, m.X - m.Dx * .5f, m.Y - m.Dy * .5f, r);
            FilmOynat(Film.Patlama, m.X, m.Y, r * 1.1f, .6f, Ak); IzOynat(m.Beceri.Element == DamageElement.Fire ? Iz.Yanik : Iz.Catlak, m.X, m.Y, r * .4f, r * .85f, 1.8f, Ak, m.X); Cal(_sesDarbe, .5f);
        }

        /// <summary>Her tikte: atılanın izi, dönenin savurması ve yerdeki alanların vuruşları.</summary>
        private void BeceriIlerle()
        {
            for (int kim = 0; kim < _sim.Fighters.Count; kim++)
            {
                Fighter f = _sim.Fighters[kim]; bool atilir = f.Phase == FighterPhase.Strike && f.Casting != null && f.Casting.Dash != 0;
                while (_atilan.Count <= kim) _atilan.Add(-1);
                if (!atilir && _atilan[kim] >= 0 && f.IsAlive) AtilmaBitti(kim, _atilan[kim]);
                _atilan[kim] = atilir ? f.CastingSlot : -1;
                if (f.Phase != FighterPhase.Strike || f.Casting == null) continue;
                Vector2 y; if (f.Casting.Dash != 0) y = Yeri(kim); else CikisYeri(kim, out y, out _, out _, out _); float r = (float)f.Casting.Radius * Olcek * Alan(kim);
                if (f.Casting.Dash != 0) AtilmaIzi(kim, f, y);
                if (GolgeInfazi(f)) InfazVurusu(f, y, r);
                DilimVurusu(f);
                if (f.Casting.Dash != 0 || CokVuran(f)) BeceriYaratikTara(f, y.x, y.y, r);
            }
            for (int i = _golge.Count - 1; i >= 0; i--) if ((_golge[i].T += _dt) >= GolgeSure) _golge.RemoveAt(i);
            OynayanIlerle();
            for (int i = _yerAlani.Count - 1; i >= 0; i--)
            {
                YerAlani a = _yerAlani[i]; a.T += _dt;
                if (a.T >= a.Beceri.Delay + a.Vurus * a.Beceri.Interval)
                {
                    a.Vurus++; BeceriPatlat(a.Beceri, a.Guc, a.Sahip, a.X, a.Y, a.R, .15f); BeceriAlanVur(a.Beceri, a.Guc, a.Sahip, a.X, a.Y, a.R);
                    if (a.Vurus == 1) Cagir(a);
                    bool tek = a.Beceri.Hits == 1 || a.Beceri.Type == DamageType.Melee; AlanResmi(a.Beceri, a.X, a.Y, a.R, a.Vurus == 1);
                    if (tek) { HalkaEkle(a.X, a.Y, .4f, a.R, .4f, .5f, a.Renk); Cal(_sesDarbe, .9f); }
                }
                if (a.Vurus >= a.Beceri.Hits && a.T >= a.Beceri.Delay + (a.Beceri.Hits - 1) * a.Beceri.Interval + .3) _yerAlani.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ dünyadaki efektler
        private void YerSerit(IzAgi E, float x, float y, float ic, float dis, float bas, float son, Color c, int n = 40)
        {
            _ha.Clear(); _hb.Clear();
            for (int i = 0; i <= n; i++)
            {
                float q = Mathf.Lerp(bas, son, i / (float)n), dx = Mathf.Sin(q), dy = -Mathf.Cos(q);
                _ha.Add(Dunya(x + dx * dis, y + dy * dis, _v.Yukseklik(x + dx * dis, y + dy * dis) + .25f)); _hb.Add(Dunya(x + dx * ic, y + dy * ic, _v.Yukseklik(x + dx * ic, y + dy * ic) + .25f));
            }
            E.Serit(_ha, _hb, c);
        }

        private void YerDaire(IzAgi E, float x, float y, float ic, float dis, Color c) => YerSerit(E, x, y, ic, dis, 0, Mathf.PI * 2, c, 48);

        /// <summary>Alanın sınırı ve dolan içi: nereye, ne zaman vuracağı yerden okunur.</summary>
        private void Uyari(IzAgi E, float x, float y, float r, float dolu, Color c)
        {
            YerDaire(E, x, y, 0, r * dolu, Alfa(c, .16f)); YerDaire(E, x, y, r - .28f, r + .06f, Alfa(Koyu, .5f)); YerDaire(E, x, y, r - .2f, r, Alfa(c, .75f));
        }

        private void BeceriDiz(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            for (int kim = 0; kim < _sim.Fighters.Count; kim++)
            {
                Fighter f = _sim.Fighters[kim]; if (!f.IsAlive || !Gorunur(kim)) continue;
                float x = Cizilen(kim).x, y = Cizilen(kim).y; AbilitySettings a = f.Casting;
                EtkiDiz(E, f, x, y);
                if (a == null) continue;
                Color c = BeceriRenk(kim, f.CastingSlot); float r = (float)a.Radius * Olcek * Alan(kim), p = Mathf.Clamp01((_sim.Tick - f.PhaseStart) / (float)Mathf.Max(1, f.PhaseEnd - f.PhaseStart)), yon = (float)f.ActionDirection * Mathf.Deg2Rad;
                CikisYeri(kim, out Vector2 cikis, out Vector2 on, out double aci, out double uzak); yon = (float)aci * Mathf.Deg2Rad; if (f.IsPlanted) { x = cikis.x; y = cikis.y; }
                if (f.Phase == FighterPhase.Windup)
                {
                    float yari = (float)a.Arc * .5f * Mathf.Deg2Rad, boy = (float)a.Range * Olcek;
                    switch (a.Shape)
                    {
                        case AbilityShape.Ground: Vector2 k = new Vector2(x, y) + on * YereUzaklik(f, uzak); Uyari(E, k.x, k.y, r, p, c); break;
                        case AbilityShape.Circle: Uyari(E, x, y, r, p, c); break;
                        case AbilityShape.Bond: YerDaire(E, x, y, boy - .15f, boy, Alfa(c, .4f)); HedefGoster(E, f, a, c, p); break;
                        case AbilityShape.Cone: boy *= Alan(kim); YerSerit(E, x, y, .8f, .8f + (boy - .8f) * p, yon - yari, yon + yari, Alfa(c, .2f)); YerSerit(E, x, y, boy - .2f, boy, yon - yari, yon + yari, Alfa(c, .7f)); break;
                        case AbilityShape.Projectile: case AbilityShape.Dash:
                            float u = a.Shape == AbilityShape.Dash ? (float)a.Dash * Olcek : boy;
                            for (int i = 0; i < 10; i++) { float q = (i + .5f) / 10 * u; if (i / 10f <= p) YerDaire(E, x + on.x * q, y + on.y * q, 0, .22f, Alfa(c, .55f)); }
                            break;
                    }
                }
                else if (CokVuran(f)) DonusDiz(E, a, KlasOf(kim), x, y, r, c, sag, ust, isik);
            }

            foreach (Golge g in _golge) { if (g.Klas >= 0) continue; float k = 1 - g.T / GolgeSure; Vector3 o = Dunya(g.X, g.Y, _v.Yukseklik(g.X, g.Y) + 1.9f); E.Daire(o, sag, ust, 1.1f * k + .1f, Alfa(g.Renk, .06f * k)); E.Daire(o - ust * .9f, sag, ust, .8f * k, Alfa(g.Renk, .14f * k)); }
            OynayanDiz(sag, ust, isik);
            foreach (YerAlani a in _yerAlani) AlanDiz(E, a, sag, ust, isik);
            YeniKlasDiz(E, sag, ust, isik); KemikDiz(E, sag, ust, isik);
        }

        /// <summary>Üstünde süren etkiler ayağının altında halka olarak görünür.</summary>
        private void EtkiDiz(IzAgi E, Fighter f, float x, float y)
        {
            float r = 1.25f;
            foreach (ActiveEffect e in f.Effects)
            {
                AbilityEffect a = e.Effect; bool kendi = e.Source == f.Id || !CombatSim.IsHarmful(a); // dostun verdiği güç kendininki gibi görünür
                Color c = !kendi ? a.DamagePerSecond > 0 ? Zehir : Buz : a.HealPerSecond > 0 ? Yesil : a.DamageTaken < 1 ? Altin : a.Damage > 1 ? Ates : Turkuaz;
                float sonu = Mathf.Clamp01((e.EndTick - _sim.Tick) / 30f), don = _t * (kendi ? 2.2f : -1.2f);
                if (kendi)
                {
                    Iz iz = AuraIzi(f, e); float buyuk = iz == Iz.Kale ? 1.9f : iz == Iz.Duman ? 1.5f : 1.1f;
                    if (iz == Iz.Aura) YereSer(iz, x, y, r + .75f, don * .4f, Alfa(Color.Lerp(c, Color.white, .3f), .8f * sonu));
                    else YereSer(iz, x, y, r + buyuk, iz == Iz.Kale || iz == Iz.Siper ? 0 : don * .25f, Alfa(Ak, .92f * sonu));
                    r += .5f; continue;
                }
                for (int i = 0; i < 3; i++) YerSerit(E, x, y, r, r + .2f, don + i * 2.094f, don + i * 2.094f + 1.4f, Alfa(c, .75f * sonu), 8);
                r += .32f;
            }
        }

        private void DonusDiz(IzAgi E, AbilitySettings a, int klas, float x, float y, float r, Color c, Vector3 sag, Vector3 ust, float isik)
        {
            DonusResmi(a, klas, x, y, r, isik);
            if (a.Element != DamageElement.Cold) return;
            for (int i = 0; i < 34; i++) // kar: çevrede dönen taneler
            {
                float q = i * 2.4f + _t * (2.4f - i % 5 * .25f), u = r * Mathf.Sqrt((i + .5f) / 34), px = x + Mathf.Cos(q) * u, py = y + Mathf.Sin(q) * u;
                E.Daire(Dunya(px, py, _v.Yukseklik(px, py) + .5f + Mathf.PingPong(_t * 1.5f + i * .37f, 2.4f)), sag, ust, .1f + i % 3 * .05f, Alfa(Color.Lerp(c, Color.white, .6f), .8f), 6);
            }
        }

        private void AlanDiz(IzAgi E, YerAlani a, Vector3 sag, Vector3 ust, float isik)
        {
            float bekle = (float)a.Beceri.Delay, p = Mathf.Clamp01(a.T / bekle), zemin = _v.Yukseklik(a.X, a.Y);
            if (p < 1)
            {
                Uyari(E, a.X, a.Y, a.R, p, a.Renk);
                if (a.Beceri.Type == DamageType.Projectile) return;
                if (a.Beceri.Summon.Kind != SummonKind.None) { YereSer(Iz.Yarik, a.X, a.Y, a.R * p, a.X, Isikli(Ak, Mathf.Lerp(isik, 1, .35f), .9f * p)); return; } // yer yarılıyor
                if (a.Beceri.Type == DamageType.Spell)
                {
                    Vector3 iz = (ust * .9f + sag * .32f).normalized; // gökten eğik düşen kaya
                    MermiCiz(MermiResim.Goktasi, Dunya(a.X, a.Y, zemin + 1.5f) + iz * ((1 - p) * 28), -iz, 3.4f, 1);
                    return;
                }
                Vector3 s = Dunya(Mathf.Lerp(a.X0, a.X, p), Mathf.Lerp(a.Y0, a.Y, p), Mathf.Lerp(_v.Yukseklik(a.X0, a.Y0) + 2.6f, zemin + .3f, p) + Mathf.Sin(p * Mathf.PI) * 4.5f);
                float tur = a.T * 11; // havada döner
                MermiCiz(a.Beceri.Type == DamageType.Melee ? MermiResim.Bomba : a.Beceri.Damage < 3 ? MermiResim.Kavanoz : MermiResim.Sise, s, sag * Mathf.Cos(tur) - ust * Mathf.Sin(tur), .95f, isik);
                return;
            }
            if (a.Beceri.Hits <= 1) return;
            float sonu = Mathf.Clamp01((bekle + (a.Beceri.Hits - 1) * (float)a.Beceri.Interval + .3f - a.T) * 3), g = Mathf.Min(1, (a.T - bekle) * 5) * sonu;
            if (a.Beceri.Type != DamageType.Melee) YerDaire(E, a.X, a.Y, a.R - .2f, a.R, Alfa(a.Renk, .6f * g));
            AlanKalici(a.Beceri, a.X, a.Y, a.R, a.T, g, sag, ust, isik);
            if (a.Beceri.Type != DamageType.Projectile) return;
            YerDaire(E, a.X, a.Y, 0, a.R, Alfa(a.Renk, .12f * g));
            for (int i = 0; i < 26; i++) // yağan oklar
            {
                float z = a.T * 2.6f + i * .383f, tur = Mathf.Floor(z), k = z - tur, h = Mathf.Repeat(Mathf.Sin(i * 12.99f + tur * 78.23f) * 4375.5f, 1), q = Mathf.Repeat(h * 91.7f, 1) * 6.283f, u = a.R * Mathf.Sqrt(h) * .95f, x = a.X + Mathf.Cos(q) * u, y = a.Y + Mathf.Sin(q) * u;
                if (k < .85f) MermiCiz(MermiResim.Ok, Dunya(x, y, _v.Yukseklik(x, y) + Mathf.Max(0, 1 - k * 1.8f) * 13 + 1), -(ust * .95f + sag * .25f), 1.1f, isik);
            }
        }

        private void BeceriMermi(Mermi m, Vector3 o, Vector3 d, float isik)
        {
            if (m.Beceri.Push < 0) { ZincirCiz(m, o, isik); return; }
            if (m.Tur == MermiTur.Bicak) { float a = m.Yol * .9f; MermiCiz(MermiResim.Bicak, o, d * Mathf.Cos(a) + Vector3.Cross(d, kamera.transform.forward) * Mathf.Sin(a), 1, isik); } // dönerek uçar
            else if (m.Tur == MermiTur.Ok) MermiCiz(m.Beceri.Pierce ? MermiResim.GucluOk : MermiResim.Ok, o, d, m.Beceri.Pierce ? 2 : 1.4f, isik);
            else if (m.Beceri.Splinters > 0) MermiCiz(MermiResim.Bicak, o, d, .85f, 1.2f); // kemik kıymığı
            else if (m.Beceri.Mark == AbilityMark.Seal) EkMermi(EkResim.IsikMizragi, o, d, 2.7f, 1.15f);
            else MermiCiz(MermiResim.Ates, o - d * .5f, d, 2.1f, 1);
        }

        // ------------------------------------------------------------------ yetenek çubuğu
        private static void Dolu(Rect r, Color ustu, Color alti)
        {
            GL.Color(ustu); Nokta3(new Vector2(r.x, r.y)); Nokta3(new Vector2(r.xMax, r.y)); GL.Color(alti); Nokta3(new Vector2(r.xMax, r.yMax));
            GL.Color(ustu); Nokta3(new Vector2(r.x, r.y)); GL.Color(alti); Nokta3(new Vector2(r.xMax, r.yMax)); Nokta3(new Vector2(r.x, r.yMax));
        }

        /// <summary>Karenin üstünde, tepeden saat yönünde azalan karartma. oran: kalan bekleme.</summary>
        private static void Karart(Rect r, float oran, Color c)
        {
            if (oran <= 0) return;
            Vector2 o = r.center; float y = r.width / 2; GL.Color(c); const int n = 40; int k = Mathf.CeilToInt(n * oran);
            Vector2 Kenar(float t) { float a = t * Mathf.PI * 2, x = -Mathf.Sin(a), z = -Mathf.Cos(a), m = y / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); return o + new Vector2(x, z) * m; }
            for (int i = 0; i < k; i++) { Nokta3(o); Nokta3(Kenar(i / (float)n)); Nokta3(Kenar(Mathf.Min(oran, (i + 1) / (float)n))); }
        }

        private static string Say(double v) => v.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

        private void BeceriArayuz()
        {
            if (_kahraman == null) return;
            const float kare = 50, ara = 6, pasif = 38; Event e = Event.current; Fighter f = Benim;
            float en = pasif + ara + 4 * kare + 3 * ara, x = _gen / 2 - en / 2, alt = _yuk - (_panel ? 238 : 60);
            if (x + en > _gen - 480) alt -= 40; // dar ekranda inşa menüsünün üstünde dursun
            float y = alt - kare; int sv = _kahraman.Level(Ben), puan = _kahraman.UltimatePoints(Ben), usta = _kahraman.Kit(Ben).MasterySlot;
            var kareler = new Rect[5]; kareler[4] = new Rect(x, alt - pasif, pasif, pasif);
            for (int i = 0; i < 4; i++) kareler[i] = new Rect(x + pasif + ara + i * (kare + ara), y, kare, kare);

            // can, mana, stamina
            float by = y - 54;
            _alan.Add(new Rect(x - 6, by - 4, en + 12, alt - by + 10)); Kutu(new Rect(x - 6, by - 4, en + 12, alt - by + 10), new Color(.05f, .045f, .04f, .55f));
            Cubuk(new Rect(x, by, en, 16), (float)(f.Health / _sim.MaxHealth(Ben)), Kan); Cubuk(new Rect(x, by + 18, en, 14), (float)(f.Mana / _sim.MaxMana(Ben)), Mavi); Cubuk(new Rect(x, by + 34, en, 9), (float)(f.Stamina / _sim.MaxStamina(Ben)), Altin);
            int gerek = _kahraman.XpToNext(Ben); Cubuk(new Rect(x, by + 44, en, 8), gerek > 0 ? _kahraman.Xp(Ben) / (float)gerek : 1, XpRenk); // tecrübe
            string dol = f.IsResting ? "  +" : ""; // savaş dışında dolarken
            Yazi(new Rect(x, by - 1, en, 17), (f.IsAlive ? Math.Max(1, Math.Round(f.Health)) : 0) + " / " + Say(Math.Round(_sim.MaxHealth(Ben))) + (f.Health < _sim.MaxHealth(Ben) ? dol : ""), 12, Color.white, TextAnchor.MiddleCenter, true);
            Yazi(new Rect(x, by + 17, en, 15), Math.Floor(f.Mana + 1e-6) + " / " + Say(Math.Round(_sim.MaxMana(Ben))) + (dovusAyari.Combat.FreeMana ? "  (deneme: gitmez)" : f.Mana < _sim.MaxMana(Ben) ? dol : ""), 11, Color.white, TextAnchor.MiddleCenter, true);

            DrawFlaskBar(x - 108, y);
            if (e.type == EventType.Repaint) BeceriKareleri(kareler, f, usta);
            for (int i = 0; i < 4; i++)
            {
                Rect k = kareler[i]; bool acik = _kahraman.IsOpen(Ben, i); double kalan = _sim.CooldownLeft(Ben, i);
                if (!acik) Yazi(k, "Svy " + Kahramanlar.UnlockLevels[i], 13, new Color(.78f, .73f, .62f), TextAnchor.MiddleCenter, true);
                else if (kalan > 0) Yazi(k, kalan >= 1 ? Math.Ceiling(kalan).ToString("0") : kalan.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ','), 20, Color.white, TextAnchor.MiddleCenter, true);
                Yazi(new Rect(k.x + 4, k.y + 1, 20, 16), (i + 1).ToString(), 13, acik ? Altin : Kagit, TextAnchor.UpperLeft, true);
                if (acik) Yazi(new Rect(k.x, k.yMax - 16, k.width - 4, 15), BedelYazi(i), 11, !_sim.CanPay(Ben, i) ? AgYetmez : _sim.HealthCost(Ben, i) > 0 ? new Color(1, .5f, .44f) : new Color(.62f, .78f, 1), TextAnchor.LowerRight, true);
                if (i == usta && _kahraman.Mastery(Ben) >= 0 && e.type == EventType.MouseDown && k.Contains(e.mousePosition)) { _ustaAcik = !_ustaAcik; e.Use(); }
            }
            Yazi(new Rect(kareler[4].x - 6, kareler[4].y - 14, pasif + 12, 14), "Svy " + sv, 12, Altin, TextAnchor.MiddleCenter, true);

            float ust = by - 8 - TeraziCiz(x, by, en, f);
            if (puan > 0) { if (Dugme(new Rect(x + en - 118, ust - 28, 118, 26), "Ulti +1  (" + puan + ")", true, 13)) SeviyeKomut(HeroAction.RankUltimate); ust -= 32; }
            int ipucu = -1; bool sec = _kahraman.CanChooseMastery(Ben) && (_kahraman.Mastery(Ben) < 0 || _ustaAcik); AbilitySettings secenek = null;
            if (sec)
            {
                for (int i = 0; i < 2; i++)
                {
                    AbilitySettings a = _kahraman.Kit(Ben).Masteries[i]; var r = new Rect(_gen / 2 - 190 + i * 192, ust - 30, 188, 28); SimgeKoy(new Rect(r.x, r.y - 2, 32, 32), 0, i, Color.white);
                    if (Dugme(new Rect(r.x + 36, r.y, r.width - 36, r.height), a.Name, _kahraman.Mastery(Ben) == i, 13)) { SeviyeKomut(HeroAction.ChooseMastery, i); _ustaAcik = false; }
                    if (r.Contains(e.mousePosition)) secenek = a;
                }
                Yazi(new Rect(_gen / 2 - 200, ust - 50, 400, 18), _kahraman.Kit(Ben).Abilities[usta].Name + " ustalaştı (" + (usta + 1) + "), birini seç", 14, Altin, TextAnchor.MiddleCenter, true); ust -= 54;
            }
            float ex = x; int zehir = _sim.PoisonStacks(Ben), zehirSon = 0; foreach (ActiveEffect a in f.Effects) if (a.Effect.DamagePerSecond > 0) zehirSon = Math.Max(zehirSon, a.EndTick);
            foreach (ActiveEffect a in f.Effects) // süren etkiler; biriken zehirler tek yazıda toplanır
            {
                if (a.Effect.DamagePerSecond > 0 && zehirSon == 0) continue;
                string m = (a.Effect.DamagePerSecond > 0 ? ZehirYazisi(zehir) : a.Name + (a.Name == CombatSim.SplinterName ? " x" + a.Count : "")) + " " + Math.Ceiling(((a.Effect.DamagePerSecond > 0 ? zehirSon : a.EndTick) - _sim.Tick) / (double)CombatSim.TicksPerSecond); if (a.Effect.DamagePerSecond > 0) zehirSon = 0; _st.fontSize = 12; _st.fontStyle = FontStyle.Normal; float w = _st.CalcSize(new GUIContent(m)).x + 12;
                Kutu(new Rect(ex, ust - 20, w, 18), !CombatSim.IsHarmful(a.Effect) && a.Name != CombatSim.SplinterName ? new Color(.16f, .3f, .14f, .85f) : new Color(.4f, .12f, .1f, .85f)); Yazi(new Rect(ex, ust - 20, w, 18), m, 12, Color.white, TextAnchor.MiddleCenter); ex += w + 4;
            }
            for (int i = 0; i < 5; i++) if (kareler[i].Contains(e.mousePosition)) ipucu = i;
            if (e.type != EventType.Repaint) return;
            if (secenek != null) BeceriIpucu(secenek, usta, by - 8); else if (ipucu == 4) PasifIpucu(by - 8); else if (ipucu >= 0) BeceriIpucu(Tusta(ipucu), ipucu, by - 8);
        }

        /// <summary>Karakterin simgesi. no: 0 pasif, 1-4 tuşlar; usta: seçilen ustalık, yoksa -1.</summary>
        private void SimgeKoy(Rect k, int no, int usta, Color c)
        {
            int sat = usta >= 0 ? 5 + usta : no; Color eski = GUI.color; GUI.color = c; if (EkSimge(k, no, usta)) { GUI.color = eski; return; }
            GUI.DrawTextureWithTexCoords(k, _c.BeceriSimge, new Rect((_secili + .02f) / 8f, 1 - (sat + .98f) / 8f, .96f / 8f, .96f / 8f)); GUI.color = eski;
        }

        private void BeceriKareleri(Rect[] kareler, Fighter f, int usta)
        {
            CizimAc();
            for (int i = 0; i < 5; i++)
            {
                Rect a = kareler[i], r = new Rect(a.x * _ol, a.y * _ol, a.width * _ol, a.height * _ol); bool pasif = i == 4, ulti = i == HeroSettings.Ultimate;
                bool acik = pasif || _kahraman.IsOpen(Ben, i), suruyor = !pasif && f.Casting != null && f.CastingSlot == i, mana = pasif || _sim.CanPay(Ben, i), red = i == _redTus && _t - _redAn < .3f;
                Color c = pasif ? Altin : BeceriRenkleri[GorunusKlas(Ben)][i], cerceve = red ? AgYetmez : suruyor ? Color.white : !acik ? new Color(.32f, .29f, .25f) : ulti ? AgAltin : Kagit;
                float k = (ulti || suruyor ? 3 : 2) * _ol; Rect Ic(float m) => new Rect(r.x + m, r.y + m, r.width - 2 * m, r.height - 2 * m);
                if (suruyor) Dolu(Ic(-3 * _ol), Alfa(c, .7f), Alfa(c, .7f));
                Dolu(r, cerceve, cerceve); r = Ic(k);
                float s = !acik ? .18f : mana ? .55f : .28f; Dolu(r, new Color(c.r * s, c.g * s, c.b * s), new Color(c.r * s * .3f, c.g * s * .3f, c.b * s * .3f));
            }
            GL.End(); GL.PopMatrix();
            for (int i = 0; i < 5; i++)
            {
                bool pasif = i == 4, acik = pasif || _kahraman.IsOpen(Ben, i), mana = pasif || _sim.CanPay(Ben, i); float k = i == HeroSettings.Ultimate ? 3 : 2; Rect a = kareler[i];
                SimgeKoy(new Rect(a.x + k, a.y + k, a.width - 2 * k, a.height - 2 * k), pasif ? 0 : i + 1, i == usta ? _kahraman.Mastery(Ben) : -1, !acik ? new Color(.3f, .3f, .32f) : mana ? Color.white : new Color(.45f, .5f, .75f));
            }
            CizimAc();
            for (int i = 0; i < 4; i++)
            {
                Rect a = kareler[i], r = new Rect(a.x * _ol, a.y * _ol, a.width * _ol, a.height * _ol); bool ulti = i == HeroSettings.Ultimate, acik = _kahraman.IsOpen(Ben, i); float m = (ulti ? 3 : 2) * _ol; r = new Rect(r.x + m, r.y + m, r.width - 2 * m, r.height - 2 * m);
                Karart(r, (float)_sim.CooldownFraction(Ben, i), new Color(.02f, .02f, .03f, .72f));
                if (!acik) Dolu(r, new Color(0, 0, 0, .35f), new Color(0, 0, 0, .35f));
                if (ulti) for (int n = 0; n < _kahraman.MaxUltimateRank; n++) // ulti derecesi
                    { var o = new Vector2(r.center.x + (n - (_kahraman.MaxUltimateRank - 1) / 2f) * 8 * _ol, r.y - 7 * _ol); GL.Color(Murekkep); Halka2(o, 0, 3.6f * _ol, 12); GL.Color(n < _kahraman.UltimateRank(Ben) ? AgAltin : new Color(.35f, .32f, .28f)); Halka2(o, 0, 2.6f * _ol, 12); }
                if (i == usta && _kahraman.Mastery(Ben) >= 0) { GL.Color(AgAltin); var o = new Vector2(r.xMax - 7 * _ol, r.y + 7 * _ol); Halka2(o, 0, 4.5f * _ol, 4); }
            }
            GL.End(); GL.PopMatrix();
        }

        // ------------------------------------------------------------------ ipucu
        private void BeceriIpucu(AbilitySettings a, int tus, float alt)
        {
            var s = new List<(string, int, Color)> { (a.Name, 18, AgAltin), (a.Description, 14, Kagit) }; var mavi = new Color(.62f, .78f, 1); var soluk = new Color(.72f, .68f, .6f);
            AbilitySlot k = _sim.Ability(Ben, tus); FighterStats st = Benim.Stats; bool simdiki = k.Ability == a;
            double hasar = simdiki ? _sim.AbilityDamage(Ben, tus) : a.Damage * k.Power * (a.Type == DamageType.Projectile ? st.ProjectileDamage : a.Type == DamageType.Spell ? st.SpellDamage : a.Type == DamageType.Poison ? st.PoisonDamage : st.MeleeDamage);
            string bedel = a.ManaCost > 0 ? "Mana " + Say(a.ManaCost) : ""; if (a.HealthCost > 0) bedel += (bedel.Length > 0 ? " + " : "") + "Can " + Say(a.HealthCost); if (a.HealthShare > 0) bedel += "O anki canının %" + Say(a.HealthShare * 100) + "'u";
            if (a.Pulse) bedel += " (her vuruşta)";
            s.Add((bedel + (bedel.Length > 0 ? "     " : "") + "Bekleme " + Say(a.Cooldown / k.Recharge) + " sn" + (a.Channel ? " (bitince başlar)" : ""), 13, mavi));
            if (a.Pulse) s.Add(("Saniyede bir vurur. Aynı tuş durdurur; başka yetenek ya da dash de keser", 13, AgYetmez));
            else if (a.Channel) s.Add(("Aynı tuşla durur. Saniyede " + (a.HealthPerSecond > 0 ? Say(a.HealthPerSecond) + " can" : Say(a.ManaPerSecond) + " mana") + " yer", 13, AgYetmez));
            if (a.Damage > 0) s.Add(("Hasar " + Say(hasar) + (a.Hits > 1 ? " x " + a.Hits + (a.Channel ? " (her " + Say(a.Strike) + " sn)" : "") : a.Count > 1 ? " x " + a.Count + " mermi" : ""), 14, Color.white));
            YeniIpucu(s, a, k.Power);
            if (a.Heals) s.Add(("Can +" + Say((a.Heal + a.SelfEffect.HealPerSecond * (a.Channel ? 1 : a.SelfEffect.Duration)) * k.Power * st.HealPower) + (a.Pulse ? " (her vuruşta)" : a.Channel ? " / sn" : ""), 14, Yesil));
            if (a.AllyRadius > 0) s.Add((Say(a.AllyRadius * st.AreaSize) + " metre içindeki dostlara da işler", 13, Yesil));
            if (a.Turret != TurretUse.None) TaretIpucu(a.Turret, k.Power, s);
            string Etki(AbilityEffect e, double guc)
            {
                string m = ""; void Yuzde(string ad, double v) { if (v != 1) m += (m.Length > 0 ? ", " : "") + (v > 1 ? "+%" : "-%") + Say(Math.Abs(v - 1) * 100 * guc) + " " + ad; }
                Yuzde("hasar", e.Damage); Yuzde("saldırı hızı", e.AttackRate); Yuzde("hareket hızı", e.MoveSpeed); Yuzde("alınan hasar", e.DamageTaken); Yuzde("stamina dolması", e.StaminaRegen);
                if (e.Unstoppable) m += (m.Length > 0 ? ", " : "") + "sendelemez"; return m;
            }
            if (a.Element != DamageElement.None) s.Add(("Element: " + (a.Element == DamageElement.Fire ? "ateş" : a.Element == DamageElement.Cold ? "buz" : "yıldırım"), 13, a.Element == DamageElement.Fire ? Ates : a.Element == DamageElement.Cold ? Buz : Altin));
            if (a.SelfEffect.Hidden) s.Add((Say(a.SelfEffect.Duration) + " sn görünmezsin; vurunca ya da yetenek kullanınca biter", 13, Mor));
            if (a.Safe) s.Add(("Sürerken sana vurulamaz", 13, Altin));
            if (a.Frees) s.Add(("Kıymık, yavaşlatma, korku, sendeleme, zehir ve hasar kaybını siler; sendelerken de basılır", 13, Yesil));
            else if (a.Cleanses) s.Add(("Üstündeki zehri ve yavaşlatmayı siler", 13, Yesil));
            string b = Etki(a.SelfEffect, st.BuffPower), h = Etki(a.TargetEffect, 1);
            if (a.SelfEffect.Duration > 0 && b.Length > 0) s.Add(("Sana, " + Say(a.SelfEffect.Duration) + " sn: " + b, 13, Yesil));
            if (a.TargetEffect.Duration > 0 && h.Length > 0) s.Add(("Değdiğine, " + Say(a.TargetEffect.Duration) + " sn: " + h, 13, Kagit));
            if (a.TargetEffect.DamagePerSecond > 0) s.Add(("Değdiğine " + Say(a.TargetEffect.Duration) + " sn boyunca saniyede " + Say(a.TargetEffect.DamagePerSecond * (a.Damage > 0 ? hasar / a.Damage : 1)) + " hasar", 13, Zehir));
            if (a.TargetEffect.DamagePerSecond > 0 || a.Type == DamageType.Poison && a.Hits > 1)
                s.Add(("Süren zehir oyunculara " + Say(dovusAyari.Combat.PoisonBeat) + " sn'de bir, %" + Say(dovusAyari.Combat.PoisonOnPlayers * 100) + " işler", 13, Zehir));
            if (a.TargetEffect.DamagePerSecond > 0) s.Add(("Her zehir kaynağı ayrı birikir: ikisi x2, üçü x3 zehir", 13, Zehir));
            if (!_kahraman.IsOpen(Ben, tus)) s.Add((Kahramanlar.UnlockLevels[tus] + ". seviyede açılır", 13, AgYetmez));
            else if (tus == HeroSettings.Ultimate) s.Add(("Derece " + _kahraman.UltimateRank(Ben) + " / " + _kahraman.MaxUltimateRank + ". Açıldıktan sonra her " + (Kahramanlar.LevelsPerUltimatePoint > 1 ? Kahramanlar.LevelsPerUltimatePoint + " " : "") + "seviyede bir puan", 13, soluk));
            else if (tus == _kahraman.Kit(Ben).MasterySlot) s.Add((!_kahraman.CanChooseMastery(Ben) ? Kahramanlar.MasteryLevel + ". seviyede ustalaşır, iki yoldan birini seçersin" : _kahraman.Mastery(Ben) < 0 ? "Ustalaştı: aşağıdan birini seç" : "Seçimi değiştirmek için tıkla", 13, soluk));
            IpucuKutu(s, alt);
        }

        private void PasifIpucu(float alt)
        {
            HeroKit k = _kahraman.Kit(Ben); var s = new List<(string, int, Color)> { (k.PassiveName, 18, AgAltin), (k.PassivePerLevel.Length > 0 ? "Pasif, her seviyede güçlenir" : "Pasif", 13, new Color(.72f, .68f, .6f)) }; if (k.PassiveDescription.Length > 0) s.Add((k.PassiveDescription, 14, Kagit)); SkillAmount[] t = _kahraman.Passive(Ben);
            for (int i = 0; i < t.Length; i++) s.Add((Miktar(t[i].Stat, t[i].Value) + "  " + OzellikAd[(int)t[i].Stat] + "   (seviye başına " + Miktar(t[i].Stat, k.PassivePerLevel[i].Value) + ")", 14, Kagit));
            s.Add((_kahraman.XpToNext(Ben) > 0 ? "Tecrübe " + _kahraman.Xp(Ben) + " / " + _kahraman.XpToNext(Ben) + "   (yaratıkların bıraktığı sarı toplardan)" : "En yüksek seviyedesin", 14, XpRenk));
            s.Add(("+" + Say(_kahraman.LevelHealth(Ben)) + " can   (her seviyede +" + Say(Kahramanlar.HealthPerLevel) + ")", 14, Kagit));
            s.Add(("+" + Say(_kahraman.LevelMana(Ben)) + " mana   (her seviyede +" + Say(Kahramanlar.ManaPerLevel) + ")", 14, Kagit));
            IpucuKutu(s, alt);
        }

        private void IpucuKutu(List<(string, int, Color)> satir, float alt)
        {
            float w = 0, h = 14; foreach (var s in satir) { _st.fontSize = s.Item2; _st.fontStyle = s.Item2 > 16 ? FontStyle.Bold : FontStyle.Normal; w = Mathf.Max(w, _st.CalcSize(new GUIContent(s.Item1)).x); h += s.Item2 + 6; }
            var r = new Rect(Mathf.Clamp(_gen / 2 - w / 2 - 12, 6, _gen - w - 30), alt - h - 62, w + 24, h); Kutu(r, new Color(.07f, .06f, .05f, .96f)); Cerceve(r, Kagit, 1.5f);
            float y = r.y + 7; foreach (var s in satir) { Yazi(new Rect(r.x + 12, y, w, s.Item2 + 4), s.Item1, s.Item2, s.Item3, TextAnchor.UpperLeft, s.Item2 > 16); y += s.Item2 + 6; }
        }

        // ------------------------------------------------------------------ editör denemesi: "beceri <komut>"
        private string BeceriDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
            switch (p.Length > 1 ? p[1] : "")
            {
                case "seviye": SeviyeKomut(HeroAction.GainLevels, (int)S(2)); break;
                case "ulti": SeviyeKomut(HeroAction.RankUltimate); break;
                case "usta": SeviyeKomut(HeroAction.ChooseMastery, (int)S(2)); break;
                case "kosu": YeniKosu(); break;
                case "bas": BeceriBas((int)S(2) - 1); break;
                case "terazi": _sim.SetBalance(Ben, S(2)); break; // -100 şeytan, 100 melek; sonra "beceri bas 4"
                case "uzak": _nisan = S(2) * Olcek; break; // nişanın uzaklığı, metre
            }
            var s = new List<string>(); for (int i = 0; i < HeroSettings.AbilityCount; i++) s.Add($"{Tusta(i).Name} {(_kahraman.IsOpen(Ben, i) ? "açık" : "kapalı")} güç {_sim.Ability(Ben, i).Power:0.00} bekleme {_sim.CooldownLeft(Ben, i):0.0}");
            return $"{_v.Klaslar[_secili].ad} svy {_kahraman.Level(Ben)} ulti {_kahraman.UltimateRank(Ben)}+{_kahraman.UltimatePoints(Ben)} usta {_kahraman.Mastery(Ben)} beden {Benim.Form} terazi {Benim.Balance:0} kalkan {Benim.Shield:0.0} çağrı {_cagri.Summons.Count} can {Benim.Health:0.0} mana {Benim.Mana:0.0}/{_sim.MaxMana(Ben):0} rakip {Rakibim.Health:0.0} evre {Benim.Phase} açık {Benim.IsChannelling}: {string.Join("; ", s)}";
        }
    }
}
