using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Base'in savunması ve ekonomisi haritada: sur ve ana binanın aldığı hasar, koruyucu boss, depo, altın kazma ve yerdeki yığınlar.
    /// Kurallar Game/Koy, Game/Esya ve Game/Yaratik'tedir. Ana binayı kurma, araçlar ve inşa menüsü HaritaKoy.cs'dedir.
    /// Görseller geçicidir: haritanın hazır çizimleri kullanılır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum BaseArac { Sur, Kapi, Yik }

        /// <summary>Yerdeki yağma: yıkılan base'in deposu, ölenin altını ya da yaratıktan düşen.</summary>
        private sealed class Yigin { public int No; public float X, Y; public Stash Icerik; public bool Sandik, Kilitli; public string Ad, Cizim = "altin"; public float Boy = 1.8f; } // Kilitli: zindanın boss'u ölünce açılır

        /// <summary>Base'in bedelleri önce depodan, yetmezse çantadan ödenir.</summary>
        private sealed class BaseKasa : IBaseStore
        {
            private readonly HaritaOyun _o; private readonly int _kim; public BaseKasa(HaritaOyun o, int kim = Ben) { _o = o; _kim = kim; }
            private int[] Cep => _kim == Ben ? _o._canta : _o._tepsi[_kim];
            private bool Var(int tur, int n) => _o.Depoda(tur) + Cep[tur] >= n;
            public bool TrySpend(int wood, int stone, int gold)
            {
                int o = _o.TurNo("odun"), t = _o.TurNo("tas"), a = _o.TurNo("altin");
                if (!Var(o, wood) || !Var(t, stone) || !Var(a, gold)) return false;
                _o.Harca(Cep, o, wood); _o.Harca(Cep, t, stone); _o.Harca(Cep, a, gold); return true;
            }
            public void ReturnWood(int wood) => _o.KaynakVer(_kim, _o.TurNo("odun"), wood);
        }

        private const int YapiIlk = -5000000; // Silahların gördüğü numara; dövüşçü, yaratık ve taretinkiyle karışmaz. 0: ana bina
        private const float SurYari = 1, AnaYari = 3, YiginUzak = 5;
        private static readonly string[] YatakAd = { "Küçük altın yatağı", "Altın yatağı", "Zengin altın yatağı" };

        private BaseSettings _baseAyar; private BaseKasa _kasa; private Stash _stash; private GuardSim _koruyucu;
        private bool Zindan => _koruyucu != null && _koruyucu.IsRuin; // yıkılan base'in yeri
        private Vector2 _zindanYer;
        private bool _baseRakip; // _baseRakip: deneme düğmesi, kendi base'in sana düşman olur
        private readonly List<Yigin> _yigin = new List<Yigin>();

        // ------------------------------------------------------------------ kaynak
        private int Depoda(int tur) => _stash == null ? 0 : _stash.CountOf(tur);
        private int Varim(int tur) => Depoda(tur) + _canta[tur];
        private void Harca(int[] cep, int tur, int n) { int d = _stash == null ? 0 : _stash.Take(tur, n); cep[tur] -= n - d; }
        private void Harca(int tur, int n) => Harca(_canta, tur, n);

        // ------------------------------------------------------------------ kurulum ve maç sonu
        private void BaseKur()
        {
            AltinKur();
            var ayar = Resources.Load<BaseTuning>("Harita/BaseAyarlari");
            if (!ayar) Debug.LogError("Harita: base ayar dosyası bulunamadı, başlangıç değerleri kullanılıyor");
            _baseAyar = ayar ? ayar.Settings : new BaseSettings(); _kasa = new BaseKasa(this); _madenler = new Mines(_baseAyar); _baseSahip = Ben; _stash = null; _koruyucu = null; _baseRakip = false; _yigin.Clear();
            foreach (Kaynak k in _v.Kaynaklar) if (k.t == "altin") { k.Yatak = new GoldDeposit(_baseAyar, Loot.GoldSize(Ganimet, Loot.Tier(Ganimet, _v.Bolge(k.x, k.y)))); k.mik = k.Yatak.Pieces(k.max); }
            foreach (Kaynak k in _v.Kaynaklar) k.Ilk = k.mik;
        }

        /// <summary>Maç bitti (haritadan çıkış, oda): base, depo ve yerdekiler kalkar, yataklar dolar, kamplar ve boss'lar baştan başlar.</summary>
        private void MacBitti()
        {
            KoyKaldir(false); _madenler.Clear(); _yigin.Clear(); _baseSahip = Ben; _baseRakip = false; _savaslar?.Restart(); _bosslar?.Restart(); _ortak?.Clear(); _bekleyen.Clear();
            foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak != null) { k.Yatak.Refill(); k.mik = k.Yatak.Pieces(k.max); }
        }

        /// <param name="yikildi">Base yıkıldı: bu maçta yenisi kurulamaz.</param>
        private void KoyKaldir(bool yikildi)
        {
            AracBirak();
            if (Koyum != null)
            {
                float X = (float)Koyum.Grid.CentreX, Y = (float)Koyum.Grid.CentreY, r = (float)_koyler.Settings.BuildRadius;
                _c.SusGizle(X - r, Y - r, X + r, Y + r, (a, b) => false); _susDegisti = false;
            }
            _stash = null;
            if (yikildi && _koruyucu != null) _koruyucu.Fall(); // boss'u zindanda bekleyecek
            else { _koruyucu?.Dismiss(); _koruyucu = null; _v.Yaratiklar = Array.FindAll(_v.Yaratiklar, m => !m.C.IsGuard); }
            _koyCiz?.Dispose(); _koyCiz = null; if (_kampAtes != null) _v.Isiklar = Array.FindAll(_v.Isiklar, q => q != _kampAtes);
            _kampAtes = null; _kampKlas = _kampSv = -1; _koyAcildi = false;
            if (yikildi) _koyler.Lose(); else _koyler.Restart();
        }

        // ------------------------------------------------------------------ tik
        /// <summary>Köyün tikinden sonra: biten ana bina koruyucusunu getirir, seviye atlayınca boss ve depo da büyür.</summary>
        private void BaseAdim()
        {
            if (!Koyum.Main.IsDone) return;
            int sv = Koyum.Main.Level; if (!Misafir) _stash.Capacity = Koyum.StashSlots;
            if (_koruyucu == null) KoruyucuKur((float)Koyum.Grid.CentreX, (float)Koyum.Grid.CentreY);
            if (_koruyucu.Level == sv) return;
            _koruyucu.SetLevel(sv); Cal(_sesKirik, .6f); FilmOynat(Film.Duman, (float)Koyum.Grid.CentreX, (float)Koyum.Grid.CentreY, 5, .8f, Ak);
            Mesaj("Base’in " + sv + ". seviye: sur, depo, tezgâh ve koruyucu güçlendi", 6);
        }

        private Family BolgeBossu(float x, float y)
        {
            int[] aile = yaratikAyari.Creatures.Guard.FamilyOfRegion; int b = _v.Bolge(x, y); return (Family)(b < aile.Length ? aile[b] : 0);
        }
        private string BossAd(Family f) => _v.YaratikTurleri[(int)f * 4 + 3].ad;

        private void KoruyucuKur(float X, float Y)
        {
            _koruyucu = new GuardSim(_yar, yaratikAyari.Creatures, BolgeBossu(X, Y), X, Y, s => _v.YaratikTurleri[(int)s].boy * _v.YaratikTurleri[(int)s].govde, BaseDusmani);
            var hepsi = new List<Yaratik>(_v.Yaratiklar);
            void Koy(Creature c)
            {
                YaratikTuru t = _v.YaratikTurleri[(int)c.Species];
                var m = new Yaratik { tur = (int)c.Species, Tur = t, b = t.boy * (c == _koruyucu.Boss ? GuardSim.BossSize : 1), hx = c.X, hy = c.Y, C = c, Yazilan = c.Taken }; m.Yerles(); hepsi.Add(m); if (Misafir) { m.SonGelen = -1; _yarNo[YarNo(c)] = m; }
            }
            Koy(_koruyucu.Boss); foreach (Creature c in _koruyucu.Helpers) Koy(c);
            _v.Yaratiklar = hepsi.ToArray();
        }

        /// <summary>Boşalan yığın kalkar. Ölenin altını HaritaAltin.cs'de düşer.</summary>
        private void YiginAdim()
        {
            _yigin.RemoveAll(y => y.Icerik.IsEmpty);
        }

        private Yigin YiginYakin()
        {
            Yigin en = null; float d = YiginUzak;
            foreach (Yigin y in _yigin) if (!y.Kilitli) { float u = Uz(y.X - _x, y.Y - _y); if (u < d) { d = u; en = y; } }
            return en;
        }

        // ------------------------------------------------------------------ altın
        /// <summary>F basılıyken de sürer.</summary>
        private void AltinKaz(Kaynak k)
        {
            if (Olu || _t - _toplaAn < _baseAyar.DigTime / (float)Gucum.Scale(SkillStat.GatherSpeed)) return;
            _toplaAn = _t; int yer = _baseAyar.GoldLimit - _canta[k.tur], n = yer <= 0 || Misafir ? 0 : k.Yatak.Dig(_baseAyar, yer);
            if (Misafir && yer > 0) { OdaKomut(RoomAction.Gather, KaynakNo(k), yer); Cal(_sesBlok, .45f); HalkaEkle(k.x, k.y, .3f, 1.8f, .25f, .4f, Altin); return; } // çıkanı oda sahibi bildirir
            if (n <= 0) { Mesaj("En çok " + _baseAyar.GoldLimit + " altın taşıyabilirsin, base’ine bırak", 2.5f); return; }
            _canta[k.tur] += n; k.mik = k.Yatak.Pieces(k.max); Cal(_sesBlok, .45f);
            for (int i = 0; i < 4; i++) _toz.Add(new Vector3(k.x + UnityEngine.Random.value * 2 - 1, k.y + UnityEngine.Random.value - .5f, -i * .02f));
            HalkaEkle(k.x, k.y, .3f, 1.8f, .25f, .4f, Altin);
            Mesaj("+" + n + " altın (" + _canta[k.tur] + "/" + _baseAyar.GoldLimit + ")" + (k.Yatak.Left > 0 ? ", yatakta " + k.Yatak.Left + " kaldı" : ". Yatak tükendi"), 2.5f);
        }

        private void KazSurdur()
        {
            if (!_fTus || SayfaAcik || YiginYakin() != null) return;
            if (MadenYakin() is Mine m) { if (_t - _toplaAn > _baseAyar.DigTime && _canta[_altinNo] < _baseAyar.GoldLimit) MadenAl(m); return; }
            if (Eylem(out Kaynak k, out _, out _) != null && k?.Yatak != null) AltinKaz(k);
        }

        // ------------------------------------------------------------------ hasar
        /// <summary>Yaratık hedef listesindeki bu sıra base'in düşmanı mı? Dövüşçü numarası da verilebilir.</summary>
        private bool BaseDusmani(int i)
        {
            if (Zindan) return true; // zindanın boss'u eski sahibini de tanımaz
            if (i >= _yarHedef.Length) { Turret t = _taret.At(i - _yarHedef.Length); return t != null && BaseDusmani(t.Owner); }
            return i == _baseSahip ? _baseRakip : i >= 0 && i < _sim.Fighters.Count && _sim.CanHarm(i, _baseSahip);
        }

        /// <summary>Kendi koruyucun: ona vuramazsın, yolunu da kesmez.</summary>
        private bool Koruyucum(Creature c) => c.IsGuard && !BaseDusmani(Ben);

        private Vector2 HucreYeri(Cell h) { GridPoint p = Koyum.Grid.ToMap(h); return new Vector2((float)p.X, (float)p.Y); }
        private Vector2 AnaYeri => new Vector2((float)Koyum.Grid.CentreX, (float)Koyum.Grid.CentreY);

        /// <summary>Silahların hedef listesine sur parçalarını ve ana binayı ekler; yalnız düşmanların silahı değer.</summary>
        private void YapiHedefleri(List<FieldCreature> liste)
        {
            if (Koyum == null) return; int sahip = _baseRakip ? -1 : _baseSahip;
            foreach (WallPiece w in Koyum.Walls.Pieces) { Vector2 p = HucreYeri(w.Cell); liste.Add(new FieldCreature(SurNo(w), p.x / Olcek, -p.y / Olcek, (SurYari + .7f) / Olcek, sahip, FieldKind.Structure)); }
            liste.Add(new FieldCreature(YapiIlk, AnaYeri.x / Olcek, -AnaYeri.y / Olcek, (AnaYari + .9f) / Olcek, sahip, FieldKind.Structure));
        }

        /// <summary>Hücresinden gelir: parçanın kimliği odadaki bilgisayarlarda aynı değildir.</summary>
        private int SurNo(WallPiece w) => YapiIlk - 1 - w.Cell.Y * Koyum.Grid.Size - w.Cell.X;
        private WallPiece SurBul(int hedef) { foreach (WallPiece w in Koyum.Walls.Pieces) if (SurNo(w) == hedef) return w; return null; }
        private bool YapiMi(int hedef) => hedef <= YapiIlk && hedef > YapiIlk - 1000000;

        private (double, double)? YapiYeri(int hedef)
        {
            if (Koyum == null) return null; WallPiece w = hedef == YapiIlk ? null : SurBul(hedef); if (w == null && hedef != YapiIlk) return null;
            Vector2 p = w == null ? AnaYeri : HucreYeri(w.Cell); return (p.x / Olcek, -p.y / Olcek);
        }

        /// <summary>Surun parçaları, sonra ana bina.</summary>
        private IEnumerable<(int No, Vector2 Yer, float Yari)> Yapilar()
        {
            if (Koyum == null) yield break;
            foreach (WallPiece w in Koyum.Walls.Pieces) yield return (SurNo(w), HucreYeri(w.Cell), SurYari);
            yield return (YapiIlk, AnaYeri, AnaYari);
        }

        /// <param name="duz">Yetenek değil, düz vuruş: Araf'ın terazisine yazılır.</param>
        private void YapiHasar(int sahip, int hedef, double hasar, bool duz = false)
        {
            if (Koyum == null || Misafir || !BaseDusmani(sahip)) return; if (duz) _sim.Dealt(sahip, hedef, hasar, null);
            if (hedef == YapiIlk) AnaHasar(hasar); else if (SurBul(hedef) is WallPiece w) SurHasar(w, hasar);
        }

        /// <summary>Alan ve savurma saldırılarının değdiği yapılar. TaretVur çağırır.</summary>
        private void YapiVur(int sahip, double hasar, Func<float, float, float, bool> degdi, Func<int, bool> ilk, bool duz)
        {
            if (Koyum == null || Misafir || !BaseDusmani(sahip)) return;
            for (int i = Koyum.Walls.Pieces.Count - 1; i >= 0; i--)
            {
                WallPiece w = Koyum.Walls.Pieces[i]; Vector2 p = HucreYeri(w.Cell);
                if (degdi(p.x, p.y, SurYari) && (ilk == null || ilk(SurNo(w)))) { if (duz) _sim.Dealt(sahip, SurNo(w), hasar, null); SurHasar(w, hasar); }
            }
            if (degdi(AnaYeri.x, AnaYeri.y, AnaYari) && (ilk == null || ilk(YapiIlk))) { if (duz) _sim.Dealt(sahip, YapiIlk, hasar, null); AnaHasar(hasar); }
        }

        /// <summary>Düşmanın oku ya da büyüsü sura ve binaya çarpınca vurur ve durur; sahibininki içinden geçer.</summary>
        private bool YapiyaCarpti(Mermi m)
        {
            if (Koyum == null || !BaseDusmani(m.Sahip) || KoyUzak(m.X, m.Y) > 30 || !Koyum.Hits(m.X, m.Y, .2)) return false;
            if (m.Beceri != null ? m.Beceri.Radius > 0 : m.Tur != MermiTur.Ok) return true; // patlayanlar kendi alanıyla vurur
            double hasar = m.Beceri != null ? _sim.AbilityDamage(m.Sahip, m.Beceri, m.Guc) : (m.Agir ? dovusAyari.Combat.HeavyArrow : dovusAyari.Combat.Arrow).Damage * Guc(m.Sahip).ProjectileDamage;
            int hedef = YapiIlk; float en = float.MaxValue;
            if (Uz(AnaYeri.x - m.X, AnaYeri.y - m.Y) > AnaYari * 1.5f)
                foreach (WallPiece w in Koyum.Walls.Pieces) { Vector2 p = HucreYeri(w.Cell); float d = Uz(p.x - m.X, p.y - m.Y); if (d < en) { en = d; hedef = SurNo(w); } }
            if (m.Beceri != null && m.Beceri.Splinters > 0) _sim.Dealt(m.Sahip, hedef, 0, m.Beceri); // kıymık saplanır
            YapiHasar(m.Sahip, hedef, hasar, m.Beceri == null); return true;
        }

        /// <summary>Kuşatan yaratıkların gördüğü yapılar. Numara 0 ana bina, ötekiler sur parçasının kimliği + 1.</summary>
        private sealed class Kusatilan : ISiegeWorks
        {
            private readonly HaritaOyun _o; public Kusatilan(HaritaOyun o) { _o = o; }
            public SiegeSpot Toward(float x, float y)
            {
                WallPiece w = _o.Koyum.Blocking(x, y, .6); Vector2 p = w == null ? _o.AnaYeri : _o.HucreYeri(w.Cell);
                return new SiegeSpot { Id = w == null ? 0 : w.Id + 1, X = p.x, Y = p.y, Radius = w == null ? AnaYari : SurYari };
            }
        }
        private Kusatilan _kusatilan;

        /// <summary>Kuşatanların bu tikteki darbeleri.</summary>
        private void KusatmaVurdu()
        {
            foreach (SiegeBlow b in _yar.SiegeBlows)
            {
                if (Koyum == null) return; // ana bina bu tikte yıkıldı
                if (b.Structure == 0) AnaHasar(b.Damage); else foreach (WallPiece w in Koyum.Walls.Pieces) if (w.Id == b.Structure - 1) { SurHasar(w, b.Damage); break; }
                CalUzak(_sesBlok, new Vector2(b.Creature.X, b.Creature.Y), .5f);
            }
        }

        private void SurHasar(WallPiece w, double hasar)
        {
            Vector2 p = HucreYeri(w.Cell); SayiEkle(p.x, p.y, _v.Yukseklik(p.x, p.y) + 3, (float)hasar, Kagit); _toz.Add(new Vector3(p.x, p.y, 0));
            if (!Koyum.Walls.Hurt(w, hasar)) return;
            FilmOynat(Film.Duman, p.x, p.y, 2, .6f, Ak); CalUzak(_sesKirik, p, .7f); _susDegisti = true;
        }

        private void AnaHasar(double hasar)
        {
            if (Koyum == null) return; Vector2 p = AnaYeri; SayiEkle(p.x, p.y, _v.Yukseklik(p.x, p.y) + 5, (float)hasar, Kagit);
            if (!Koyum.HurtMain(hasar)) return;
            Stash s = _stash; BaseCost b = Koyum.Spent; float pay = _baseAyar.RuinShare; s.Capacity = int.MaxValue; // zindanın ganimeti: depo ve base'e harcananın bir payı
            s.Add(TurNo("odun"), (int)(b.Wood * pay)); s.Add(TurNo("tas"), (int)(b.Stone * pay)); s.Add(TurNo("altin"), (int)(b.Gold * pay) + _baseAyar.RuinGold);
            _yigin.Add(new Yigin { No = ++_yiginNo, X = p.x, Y = p.y + 3, Icerik = s, Sandik = true, Kilitli = true, Ad = "Zindanın sandığını" }); _zindanYer = p;
            KoyKaldir(true); YikilisGoster(p);
        }

        // ------------------------------------------------------------------ görüntü
        /// <summary>GEÇİCİ çizimler: alt seviyelerde kazık, üsttekilerde taş duvar; kapı takım yaklaşınca açık görünür.</summary>
        private void BaseCanli(DizAgi O)
        {
            if (Koyum != null && KoyUzak(_x, _y) < 120)
            {
                int sv = Koyum.Main.Level; string ad = sv < 2 ? "kazik" : "duvar"; float boy = sv == 0 ? 2.8f : sv == 1 ? 3.5f : sv == 2 ? 2.9f : 3.7f;
                foreach (WallPiece w in Koyum.Walls.Pieces)
                {
                    Vector2 p = HucreYeri(w.Cell); float y = p.y + .7f, z = _v.Yukseklik(p.x, y);
                    if (w.IsGate) Ekle(O, BaseBizim && Uz(p.x - _x, p.y - _y) < 6 ? "kapi" : "kapiK", p.x, y, z, -4.2f, false);
                    else Ekle(O, ad, p.x, y, z, -boy, (w.Cell.X + w.Cell.Y) % 2 != 0);
                }
            }
            OrtakCanli(O); MadenCanli(O);
            if (Zindan && Uz(_zindanYer.x - _x, _zindanYer.y - _y) < 120) // GEÇİCİ çizim: çevresinde kırık surlar, girişinde totemler
                for (int i = 0; i < 10; i++)
                {
                    float q = i * Mathf.PI / 5 + .3f, x = _zindanYer.x + Mathf.Cos(q) * 13, y = _zindanYer.y + Mathf.Sin(q) * 13;
                    if (_v.ZeminUygun(x, y)) Ekle(O, i % 5 == 1 ? "totem" : "duvar", x, y, _v.Yukseklik(x, y), i % 5 == 1 ? -5 : -2.6f, i % 2 != 0);
                }
            foreach (Yigin y in _yigin)
                if (Uz(y.X - _x, y.Y - _y) < 100 && Gorur(y.X, y.Y)) Ekle(O, y.Sandik ? "sandik" : y.Cizim, y.X, y.Y, _v.Yukseklik(y.X, y.Y), y.Sandik ? -3.2f : -y.Boy, false);
        }

        /// <summary>Hasarlı yapıların can çubuğu, düşen koruyucunun dönüş süresi.</summary>
        private void BaseArayuz()
        {
            MadenArayuz();
            if (Zindan && Uz(_zindanYer.x - _x, _zindanYer.y - _y) < 70)
                foreach (Yigin y in _yigin)
                    if (y.Kilitli) { Vector2 z = Ekran(y.X, y.Y, _v.Yukseklik(y.X, y.Y) + 3.6f); Yazi(new Rect(z.x - 150, z.y - 18, 300, 20), "Kilitli: önce boss’u yen", 14, Turuncu, TextAnchor.UpperCenter, true); }
            if (Koyum == null || KoyUzak(_x, _y) > 70) return;
            foreach (WallPiece w in Koyum.Walls.Pieces)
            {
                if (w.Body.Share >= 1) continue; Vector2 y = HucreYeri(w.Cell), p = Ekran(y.x, y.y, _v.Yukseklik(y.x, y.y) + 3.2f);
                Cubuk(new Rect(p.x - 18, p.y - 6, 36, 6), (float)w.Body.Share, BaseBizim ? Yesil : Kan);
            }
            Vector2 a = AnaYeri, e = Ekran(a.x, a.y, _v.Yukseklik(a.x, a.y) + 7);
            if (Koyum.Main.Body.Share < 1)
            {
                Cubuk(new Rect(e.x - 70, e.y - 12, 140, 11), (float)Koyum.Main.Body.Share, BaseBizim ? Yesil : Kan);
                Yazi(new Rect(e.x - 110, e.y - 32, 220, 18), "Ana bina " + Mathf.CeilToInt((float)Koyum.Main.Body.Health) + " / " + Say(Koyum.Main.Body.Max), 12, Color.white, TextAnchor.UpperCenter, true);
            }
            if (_koruyucu != null && _koruyucu.SecondsToReturn > 0) Yazi(new Rect(e.x - 150, e.y + 4, 300, 20), "Koruyucu " + Mathf.CeilToInt(_koruyucu.SecondsToReturn) + " sn sonra döner", 14, Turuncu, TextAnchor.UpperCenter, true);
        }

        private static Color NadirRenk(ItemSettings e) => e.CanRoll ? TierColor(e) : Kagit;
        private static string NadirYazi(ItemSettings e) => !e.CanRoll ? "modsuz" : (e.Tier == Rarity.Unique ? "Unique, " : "") + (e.Mods.Count == 0 ? "modsuz" : e.Mods.Count + " mod");

        private string DepoYazi()
        {
            if (_stash == null) return "base yok"; var n = new int[_canta.Length]; int esya = 0;
            foreach (StashSlot s in _stash.Slots) if (s.Item != null) esya++; else n[s.Kind] += s.Count;
            return Liste(n) + (esya > 0 ? ", eşya " + esya : "") + " (" + _stash.Slots.Count + "/" + _stash.Capacity + " göz)";
        }

        /// <summary>Depo sayfası: kaynak ve eşya aynı gözlerde. Göze tıklayınca çantaya alınır.</summary>
        private void DepoEkrani(float X, float Y, float en, Vector2 fare, ref ItemSettings bak)
        {
            bool yakin = Esyam.AtBase && _stash != null;
            Yazi(new Rect(X, Y, en, 20), _stash == null ? "Depo base’inde: önce ana binanı kur" : (yakin ? "Almak için göze tıkla. " : "Kullanmak için base’inin yanına git. ") + _stash.Slots.Count + "/" + _stash.Capacity + " göz dolu", 13, yakin ? Kagit : AgYetmez); Y += 24;
            const float g = 35, ara = 4; const int sutun = 12; int goz = _stash == null ? 10 : Math.Max(_stash.Capacity, _stash.Slots.Count);
            for (int i = 0; i < goz; i++)
            {
                var k = new Rect(X + i % sutun * (g + ara), Y + i / sutun * (g + ara), g, g); StashSlot s = _stash != null && i < _stash.Slots.Count ? _stash.Slots[i] : null;
                Kutu(k, s == null ? new Color(.13f, .11f, .09f) : new Color(.25f, .21f, .16f)); Cerceve(k, s?.Item != null ? Alfa(NadirRenk(s.Item), .8f) : Alfa(Kagit, .35f), 1); if (s == null) continue;
                if (s.Item == null) { Simge(24 + s.Kind, k.center.x, k.y + 12, 10, 1); Yazi(new Rect(k.x, k.yMax - 15, g, 15), s.Count.ToString(), 12, Kagit, TextAnchor.UpperCenter, true); }
                else
                {
                    if (k.Contains(fare)) bak = s.Item;
                    ItemArt(Pad(k, 2), s.Item);
                }
                if (yakin && GUI.Button(k, GUIContent.none, GUIStyle.none)) { EsyaKomut(ItemAction.Fetch, i); Cal(_sesTik, .5f); }
            }
            Y += Mathf.CeilToInt(goz / (float)sutun) * (g + ara) + 4;
            if (yakin && Dugme(new Rect(X, Y, 230, 30), "Bütün kaynakları bırak")) EsyaKomut(ItemAction.StoreMaterials);
            if (yakin) // tek tür bırakmak: depoyu odun doldurmasın
            {
                int sira = 0;
                for (int i = 0; i < _canta.Length; i++)
                {
                    if (_canta[i] <= 0) continue;
                    if (Dugme(new Rect(X + sira % 3 * 136, Y + 38 + sira / 3 * 32, 130, 27), _v.Turler[i].ad + " " + _canta[i], false, 13)) EsyaKomut(ItemAction.StoreKind, i); sira++;
                }
            }
            if (_stash != null) Yazi(new Rect(X + 240, Y + 2, en - 240, 32), "Yalnız bu maçın deposu:\nçıkarken çantana al", 11, Kagit);
        }

        /// <summary>Tezgâh sayfası: rastgele silah, açık blueprint'ler ve aletler.</summary>
        private void TezgahEkrani(float X, float Y, float en, Vector2 fare, ref ItemSettings bak)
        {
            int sv = Koyum == null ? 0 : Koyum.Main.Level; BenchSettings b = _esyaAyar.Bench; BenchLevel bl = b.Levels[sv]; var renk = new Color(.16f, .135f, .105f);
            Yazi(new Rect(X, Y, en, 20), "Odun " + Varim(TurNo("odun")) + ", taş " + Varim(TurNo("tas")) + ", altın " + Varim(TurNo("altin")) + " (depo + çanta)", 13, Kagit); Y += 22;
            void Sag(Rect k, ItemResult s, string dugme, ItemAction ne, int no)
            {
                if (s == ItemResult.Done) { if (Dugme(new Rect(k.xMax - 86, k.y + 7, 78, 30), dugme)) EsyaKomut(ne, no); return; }
                Yazi(new Rect(k.xMax - 158, k.y, 150, k.height), s == ItemResult.NotAtBase ? "base’inin yanında" : s == ItemResult.Besieged ? "kuşatma var" : s == ItemResult.BagFull ? "çanta dolu" : "yetmiyor", 13, Alfa(Kagit, .7f), TextAnchor.MiddleRight);
            }
            ItemResult r = _esya.CanForge(Ben); var f = new Rect(X, Y, en, 60); Kutu(f, renk); Cerceve(f, Altin, 1);
            Yazi(new Rect(X + 10, Y + 4, 260, 20), "Rastgele silah yap", 16, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(X + 10, Y + 24, 280, 16), b.Wood + " odun, " + b.Stone + " taş" + (bl.Gold > 0 ? ", " + bl.Gold + " altın" : ""), 12, r == ItemResult.NoResources ? AgYetmez : Kagit);
            Yazi(new Rect(X + 10, Y + 40, 300, 16), sv + ". seviye tezgâh: " + (bl.Tier == Rarity.Normal ? "modsuz silah" : bl.Tier == Rarity.Magic ? "2 modlu silah" : "3-6 modlu silah") + (bl.UniqueChance > 0 ? ", %" + Mathf.RoundToInt(bl.UniqueChance * 100) + " unique" : ""), 12, Kagit); Sag(f, r, "Yap", ItemAction.Forge, 0); Y += 66;
            List<ItemSettings> acik = Bench.Pool(_esyaAyar, Esyam.Blueprints, false), essiz = Bench.Pool(_esyaAyar, Esyam.Blueprints, true); string ad = "";
            foreach (ItemSettings e in acik) ad += (ad.Length > 0 ? ", " : "") + e.Name; if (ad.Length > 110) ad = ad.Substring(0, 110) + "…";
            Yazi(new Rect(X, Y, en, 18), "Açık blueprint: " + acik.Count + " silah, " + essiz.Count + " unique", 13, Altin); Y += 18;
            Y += Paragraf(X, Y, en, ad, 12, Kagit) + 2; Yazi(new Rect(X, Y, en, 16), "Yenisi, o silahla haritadan çıkınca açılır", 12, Alfa(Kagit, .8f)); Y += 24;
            for (int i = 0; i < _esyaAyar.Items.Length; i++)
            {
                ItemSettings e = _esyaAyar.Items[i]; if (!e.CanBeCrafted) continue; ItemResult s = _esya.CanCraft(Ben, i); var k = new Rect(X, Y, en, 42); if (k.Contains(fare)) bak = e;
                Kutu(k, renk); Yazi(new Rect(X + 10, Y + 3, 200, 20), e.Name, 15, Kagit, TextAnchor.UpperLeft, true);
                Yazi(new Rect(X + 10, Y + 22, 220, 16), e.Wood + " odun" + (e.Stone > 0 ? ", " + e.Stone + " taş" : ""), 12, s == ItemResult.NoResources ? AgYetmez : Kagit);
                Sag(k, s, "Yap", ItemAction.Craft, i); Y += 46;
            }
        }
    }
}
