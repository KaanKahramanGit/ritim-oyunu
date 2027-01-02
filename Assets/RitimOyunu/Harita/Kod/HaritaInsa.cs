// Haritaya bağlı değil (karar, 2 Ocak 2027): bant, kule ve atölyeler kalktı; yerlerine maden binası (HaritaMaden.cs), koruyucu ve tezgâh geldi.
// Kuralları ve testleri Game/Town ile Game/Koy'da durur. Geri istenirse KOY_BANTLI tanımlanır ve HaritaKoy.cs'ye yeniden bağlanır.
#if KOY_BANTLI
using System.Collections.Generic;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Köyün kaynak, savunma ve ekipman binaları: inşa menüsü, elle kazma, baskının binaları kırması, kulelerin atışı ve
    /// atölyede güçlendirme. Kurallar TownSim, Towers ve Gear'dadır; burada haritaya bağlanırlar.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum BinaSinifi { Yok, Kaynak, Savunma, Ekipman }

        private static readonly BuildingKind[][] SinifBina =
        {
            new BuildingKind[0],
            new[] { BuildingKind.LumberCamp, BuildingKind.Quarry, BuildingKind.Store },
            new[] { BuildingKind.Wall, BuildingKind.Gate, BuildingKind.ArcherTower, BuildingKind.Catapult },
            new[] { BuildingKind.WeaponSmith, BuildingKind.Armoury }
        };

        /// <summary>Baskındaki sürünün köyde göreceği en yakın bina.</summary>
        private sealed class KoyHedef : IRaidTargets
        {
            private readonly HaritaOyun _o; public KoyHedef(HaritaOyun o) { _o = o; }
            public bool TryNearest(int village, float x, float y, out float atX, out float atY, out int building)
            {
                atX = atY = 0; building = 0; TownBuilding b = null; double X = 0, Y = 0;
                if (_o.Koyum != null) b = _o.Koyum.NearestTarget(x, y, out X, out Y);
                if (b == null) return false;
                atX = (float)X; atY = (float)Y; building = b.Id; return true;
            }
        }

        private BuildingSettings _binaAyar; private GearSettings _guclendirme; private Gear _gerec; private BinaSinifi _sinif;
        private readonly List<TowerTarget> _tehdit = new List<TowerTarget>();
        private Kaynak _kazilan; private float _darbeSes;

        private void BinaAyarOku()
        {
            var a = Resources.Load<BuildingTuning>("Harita/BinaAyarlari"); if (!a) Debug.LogError("Harita/BinaAyarlari bulunamadı, varsayılan sayılar kullanılıyor");
            _binaAyar = a ? a.Buildings : new BuildingSettings(); _guclendirme = a ? a.Gear : new GearSettings(); _gerec = new Gear(_guclendirme); _sinif = BinaSinifi.Yok; _kazilan = null;
        }

        private static string BinaAd(BuildingKind k)
        {
            switch (k)
            {
                case BuildingKind.Centre: return "Ana bina";
                case BuildingKind.Belt: return "Conveyor";
                case BuildingKind.LumberCamp: return "Oduncu kampı";
                case BuildingKind.Quarry: return "Taş ocağı";
                case BuildingKind.Store: return "Depo";
                case BuildingKind.Wall: return "Sur";
                case BuildingKind.Gate: return "Kapı";
                case BuildingKind.ArcherTower: return "Okçu kulesi";
                case BuildingKind.Catapult: return "Mancınık";
                case BuildingKind.WeaponSmith: return "Silah atölyesi";
                case BuildingKind.Armoury: return "Zırh atölyesi";
                default: return "Yatak";
            }
        }

        private static string BinaIpucu(BuildingKind k)
        {
            switch (k)
            {
                case BuildingKind.LumberCamp: return "Odunluğun üstüne kur, sonra conveyor çek";
                case BuildingKind.Quarry: return "Taş yatağına ya da altın madenine kur, sonra conveyor çek";
                case BuildingKind.Store: return "Odun ve taş sınırını artırır";
                case BuildingKind.Wall: return "Basılı tutup sürükle, sıra sıra örülür";
                case BuildingKind.Gate: return "Sen geçersin, yaratıklar geçemez";
                case BuildingKind.ArcherTower: return "Baskındaki yaratıklara hızlı ok atar";
                case BuildingKind.Catapult: return "Uzağa yavaş taş atar, çevresine de vurur";
                case BuildingKind.WeaponSmith: return "Yanında F: silahını güçlendir";
                default: return "Yanında F: zırhını güçlendir";
            }
        }

        private static string YatakAd(Resource r) => r == Resource.Gold ? "Altın madeni" : r == Resource.Wood ? "Odunluk" : "Taş yatağı";
        private string KaynakId(Resource r) => r == Resource.Gold ? "altin" : r == Resource.Wood ? "odun" : "tas";
        private static string Bedel(int altin, int odun, int tas)
        {
            string s = altin > 0 ? altin + " altın" : ""; if (odun > 0) s += (s.Length > 0 ? " " : "") + odun + " odun"; if (tas > 0) s += (s.Length > 0 ? " " : "") + tas + " taş";
            return s.Length > 0 ? s : "ücretsiz";
        }

        // ------------------------------------------------------------------ malzeme
        private int Elde(Resource r) { int n = TurNo(KaynakId(r)); return (Koyum?.Town.StockOf(r) ?? 0) + _depo[n] + _canta[n]; }

        /// <summary>Ana binada eksik olan malzemeyi üstündekinden tamamlar; toplamı yetmiyorsa dokunmaz.</summary>
        private void MalzemeTamamla(int altin, int odun, int tas)
        {
            if (Elde(Resource.Gold) < altin || Elde(Resource.Wood) < odun || Elde(Resource.Stone) < tas) return;
            void Tasi(Resource r, int gerek)
            {
                int n = TurNo(KaynakId(r)), eksik = gerek - Koyum.Town.StockOf(r); if (eksik <= 0) return;
                int d = Mathf.Min(eksik, _depo[n]); _depo[n] -= d; _canta[n] -= eksik - d; Koyum.Town.Deposit(r, eksik, true);
            }
            Tasi(Resource.Gold, altin); Tasi(Resource.Wood, odun); Tasi(Resource.Stone, tas);
        }

        /// <summary>Tıktan önce: kurulacak, onarılacak ya da yükseltilecek binanın bedeli hazır olsun.</summary>
        private void BedelHazirla(TownTool a, Cell h)
        {
            TownSim s = Koyum.Town;
            if (a == TownTool.Build) { BuildingSpec b = _binaAyar.Find(s.Chosen); MalzemeTamamla(0, b.Wood, b.Stone); }
            if (a != TownTool.Upgrade || !(s.BuildingAt(h) is TownBuilding y)) return;
            if (y.Blows < y.MaxBlows) { (int o, int t) = s.RepairCost(y); MalzemeTamamla(0, o, t); } else MalzemeTamamla(Mathf.Max(0, s.UpgradeCost(y)), 0, 0);
        }

        // ------------------------------------------------------------------ elle kazma
        private TownBuilding YatakBina(Kaynak k) => Koyum == null || k.Maden == null ? null : Koyum.Town.BuildingAt(Koyum.Grid.CellAt(k.Maden.X, k.Maden.Y)) is TownBuilding b && b.Ore == k.Maden.Ore ? b : null;
        private bool ElleKazilir(Kaynak k) => k.Maden.Ore.Left > 0 && !(YatakBina(k) is TownBuilding b && !b.IsBareDeposit);

        private string YatakYazi(Kaynak k)
        {
            OreMine m = k.Maden.Ore; string ad = YatakAd(m.Resource) + ", "; if (m.Left <= 0) return ad + "tükendi";
            TownBuilding b = YatakBina(k); string kalan = m.Left + " kaldı";
            if (b == null || b.IsBareDeposit) return ad + kalan + ". F basılı: elle kaz. Kendiliğinden çıksın dersen " + (m.Resource == Resource.Wood ? "oduncu kampı" : "taş ocağı") + " kur ve conveyor çek";
            return ad + kalan + ". " + BinaAd(b.Kind) + " seviye " + b.Level + ", " + (!Koyum.Town.IsConnected(b) ? "conveyor ana binaya ulaşmıyor" : Koyum.IsBesieged ? "kuşatma yüzünden durdu" : Koyum.Town.IsFull(m.Resource) ? "depo dolu, bekliyor" : "çalışıyor");
        }

        /// <summary>F basılı kaldıkça aynı yataktan kazar.</summary>
        private void KazAdim()
        {
            if (_kazilan == null) return;
            if (!_fTus || Olu || Online || SayfaAcik || Uz(_kazilan.x - _x, _kazilan.y - _y) > 6 || !ElleKazilir(_kazilan)) { _kazilan = null; return; }
            Kaz(_kazilan);
        }

        private void Kaz(Kaynak k)
        {
            if (_t - _toplaAn < _altinAyar.HandSeconds / (float)(Gucum.Scale(SkillStat.GatherSpeed) * Guc(Ben).GatherRate)) return;
            _toplaAn = _t; int n = k.Maden.Ore.Take(_altinAyar.HandAmount); _canta[k.tur] += n; YonVer(Derece(k.x - _x, k.y - _y));
            _toz.Add(new Vector3(k.x + Random.value * 2 - 1, k.y + 1.2f, 0)); Cal(_sesTik, .6f);
            Mesaj("+" + n + " " + _v.Turler[k.tur].ad + (k.Maden.Ore.Left > 0 ? ", yatakta " + k.Maden.Ore.Left + " kaldı" : ". Yatak tükendi"), 2);
        }

        // ------------------------------------------------------------------ atölye
        private TownBuilding Atolye()
        {
            if (Online || Olu || Koyum == null || !KoyYakin) return null;
            foreach (TownBuilding b in Koyum.Town.Buildings)
                if (b.Kind == BuildingKind.WeaponSmith || b.Kind == BuildingKind.Armoury) { GridPoint p = Koyum.MiddleOf(b); if (Uz((float)p.X - _x, (float)p.Y - _y) < 5.2f) return b; }
            return null;
        }

        private string AtolyeYazi(TownBuilding b)
        {
            string ne = b.Kind == BuildingKind.WeaponSmith ? "Silahını" : "Zırhını"; GearResult s = _gerec.Look(b, out int altin, out int odun, out int tas);
            return s == GearResult.MaxGrade ? ne.Substring(0, ne.Length - 2) + " en yüksek derecede" : s == GearResult.LevelTooLow ? "Atölyeyi yükselt, sonra güçlendir" : ne + " güçlendir: " + Bedel(altin, odun, tas) + " (F)";
        }

        private void AtolyeKullan(TownBuilding b)
        {
            if (_gerec.Look(b, out int altin, out int odun, out int tas) == GearResult.Done) MalzemeTamamla(altin, odun, tas);
            GearResult s = _gerec.Improve(Koyum.Town, b); bool silah = b.Kind == BuildingKind.WeaponSmith;
            if (s != GearResult.Done) { Mesaj(s == GearResult.NotEnough ? "Malzeme yetmiyor: " + Bedel(altin, odun, tas) : AtolyeYazi(b), 3); return; }
            GucUygula(Ben); Cal(_sesBlok, .8f); HalkaEkle(_x, _y, .4f, 2.4f, .4f, .5f, Altin);
            Mesaj(silah ? "Silah derecesi " + _gerec.Weapon + ", hasarın %" + Mathf.RoundToInt((float)(_gerec.DamageScale - 1) * 100) + " arttı" : "Zırh derecesi " + _gerec.Armour + ", aldığın hasar %" + Mathf.RoundToInt((float)(1 - _gerec.TakenScale) * 100) + " azaldı", 5);
        }

        /// <summary>Atölyelerin verdiği güç, dövüşün çarpanlarına eklenir.</summary>
        private void GerecUygula(Game.Combat.Sim.FighterStats g)
        {
            if (Online || _gerec == null) return;
            g.MeleeDamage *= _gerec.DamageScale; g.ProjectileDamage *= _gerec.DamageScale; g.SpellDamage *= _gerec.DamageScale; g.DamageTaken *= _gerec.TakenScale;
        }

        // ------------------------------------------------------------------ baskın ve kuleler
        /// <summary>Yaratıkların adımından sonra: sürünün darbeleri binalara iner.</summary>
        private void BaskinVurdu()
        {
            if (Koyum == null) return;
            foreach (RaidBlow b in _yar.RaidBlows)
            {
                if (b.Village != 0 || !Koyum.Town.Strike(b.Building, b.Blows)) continue;
                float x = b.Creature.X + b.Creature.FaceX * (b.Creature.Radius + .8f), y = b.Creature.Y + b.Creature.FaceY * (b.Creature.Radius + .8f);
                if (!Gorur(x, y)) continue;
                for (int i = 0; i < 3; i++) _toz.Add(new Vector3(x + Random.value - .5f, y + Random.value * .6f, 0));
                if (_t - _darbeSes > .15f) { _darbeSes = _t; Cal(_sesAgir, Mathf.Clamp01(1 - Uz(x - _x, y - _y) / 45) * .6f); }
            }
        }

        /// <summary>Kuleler yalnız köye gelen sürüyü ve haber taşıyacak gözcüyü hedef alır.</summary>
        private void TehditTopla()
        {
            _tehdit.Clear();
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; if (!KuleVurur(c) || KoyUzak(c.X, c.Y) > KoyAlan + 30) continue;
                if (c.Species == Species.Scout || c.Clan.RaidVillage == 0 && (c.Clan.Raid == RaidState.Marching || c.Clan.Raid == RaidState.Besieging)) _tehdit.Add(new TowerTarget(c.Id, c.X, c.Y));
            }
            Koyum.Threats = _tehdit;
        }

        private static bool KuleVurur(Creature c) => c.IsSolid && !c.IsShow && !c.IsTrial && !c.IsCamp;

        private void KuleVurdu()
        {
            foreach (TowerShot a in Koyum.Towers.Landed)
            {
                float x = (float)a.ToX, y = (float)a.ToY;
                foreach (Yaratik m in _v.Yaratiklar)
                {
                    Creature c = m.C; if (!KuleVurur(c) || (a.Radius > 0 ? Uz(c.X - x, c.Y - y) > a.Radius + c.Radius : c.Id != a.Target)) continue;
                    _yar.Hit(c, (float)a.Damage, c.X - (float)a.FromX, c.Y - (float)a.FromY, a.Radius > 0 ? .18f : .04f); m.Vuruldu = true;
                }
                if (a.Radius <= 0 || !Gorur(x, y)) continue;
                HalkaEkle(x, y, .4f, (float)a.Radius, .35f, .7f, Toprak); FilmOynat(Film.Duman, x, y, 2.6f, .5f, Ak); Cal(_sesKirik, Mathf.Clamp01(1 - Uz(x - _x, y - _y) / 50) * .7f);
            }
        }

        private void KuleEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            if (Koyum == null || Koyum.Towers.Flying.Count == 0) return;
            Color L(Color c) => new Color(c.r * isik, c.g * isik, c.b * isik, 1); double an = Koyum.Towers.Tick - 1 + _dunyaSaati.Blend;
            foreach (TowerShot a in Koyum.Towers.Flying)
            {
                Vector3 Yer(float k)
                {
                    float x = Mathf.Lerp((float)a.FromX, (float)a.ToX, k), y = Mathf.Lerp((float)a.FromY, (float)a.ToY, k), z0 = _v.Yukseklik((float)a.FromX, (float)a.FromY) + 5.5f, z1 = _v.Yukseklik((float)a.ToX, (float)a.ToY) + 1;
                    return Dunya(x, y, Mathf.Lerp(z0, z1, k) + Mathf.Sin(k * Mathf.PI) * (a.Radius > 0 ? 6 : 1));
                }
                float p = (float)a.Progress(an); Vector3 o = Yer(p); if (!Gorur(o.x, -o.z, 6)) continue;
                if (a.Radius > 0) { E.Daire(o, sag, ust, .62f, L(Koyu), 10); E.Daire(o, sag, ust, .5f, L(new Color(.52f, .5f, .46f)), 10); YerDaire(E, (float)a.ToX, (float)a.ToY, 0, (float)a.Radius * (.35f + .65f * p), Alfa(Koyu, .16f)); continue; }
                Vector3 son = Yer(Mathf.Min(1, p + .04f)), yon = son - o; if (yon.sqrMagnitude < 1e-5f) continue; yon.Normalize(); Vector3 yan = Vector3.Cross(yon, Vector3.Cross(sag, ust)).normalized, kuyruk = o - yon * 1.5f;
                E.Dortgen(kuyruk - yan * .11f, o - yan * .11f, o + yan * .11f, kuyruk + yan * .11f, L(Koyu)); E.Dortgen(kuyruk - yan * .05f, o - yan * .05f, o + yan * .05f, kuyruk + yan * .05f, L(Kagit));
                E.Daire(o, sag, ust, .16f, L(Celik), 6);
            }
        }

        // ------------------------------------------------------------------ ekran
        /// <summary>Hasarlı binaların üstünde sağlamlık çubuğu.</summary>
        private void BinaCubuk()
        {
            if (Koyum == null || KoyUzak(_x, _y) > KoyAlan + 40) return;
            foreach (TownBuilding b in Koyum.Town.Buildings)
            {
                if (b.MaxBlows == 0 || b.Blows == b.MaxBlows) continue;
                GridPoint q = Koyum.MiddleOf(b); float x = (float)q.X, y = (float)q.Y; if (!Gorur(x, y)) continue;
                float boy = b.Kind == BuildingKind.Belt ? .6f : 1.6f + b.Size * 1.3f, en = 22 + b.Size * 14; Vector2 p = Ekran(x, y, _v.Yukseklik(x, y) + boy); var r = new Rect(p.x - en / 2, p.y - 4, en, 8);
                Kutu(r, Murekkep); Kutu(new Rect(r.x + 1, r.y + 1, (en - 2) * (float)b.Health, 6), b.Health > .5f ? Altin : Turuncu);
            }
        }

        private string InsaIpucu()
        {
            TownSim s = Koyum.Town;
            if (_arac == null) return _sinif == BinaSinifi.Yok ? "Köyün: ne yapacağını seç" : "Bir bina seç";
            if (_arac == TownTool.Belt) return "Yataktan ana binaya kadar sürükle. Tık: çevir";
            if (_arac == TownTool.Build) return BinaIpucu(s.Chosen);
            if (!_fareVar || ArayuzdeMi(_fare) || !KoyHucre(_fare, out Cell h) || !(s.BuildingAt(h) is TownBuilding b) || b.Kind == BuildingKind.Centre || b.IsBareDeposit) return _arac == TownTool.Demolish ? "Binaya tıkla. Sağlamsa bedeli tam döner" : "Binaya tıkla: hasarlıysa onarır, sağlamsa yükseltir";
            string ad = BinaAd(b.Kind) + (b.Kind == BuildingKind.Belt ? "" : " seviye " + b.Level);
            if (_arac == TownTool.Demolish) return ad + ", yık";
            if (b.Blows < b.MaxBlows) { (int o, int t) = s.RepairCost(b); return ad + ", onar: " + Bedel(0, o, t); }
            int c = s.UpgradeCost(b); return ad + (c < 0 ? ", en yüksek seviye" : ", yükselt: " + c + " altın");
        }

        /// <summary>Ana bina bittikten sonraki inşa menüsü: altta işler, üstünde seçilen sınıfın binaları.</summary>
        private void InsaMenu()
        {
            TownSim s = Koyum.Town; bool acik = Koyum.Main.IsDone && !Olu; const float w = 80, ara = 6, en = 6 * w + 5 * ara + 20;
            float x0 = _gen - en - 12, y0 = _yuk - 92 - (_panel ? 172 : 0); var r = new Rect(x0, y0, en, 80); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            Yazi(new Rect(x0 + 10, y0 + 5, 260, 20), "Altın " + s.Gold + "  Odun " + s.Wood + "/" + s.Storage + "  Taş " + s.Stone + "/" + s.Storage, 13, Altin, TextAnchor.UpperLeft, true);
            Yazi(new Rect(x0 + 10, y0 + 5, en - 20, 20), Olu ? OluNeden : !Koyum.Main.IsDone ? "Ana bina kuruluyor, " + Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn" : "", 13, Kagit, TextAnchor.UpperRight);
            bool Dug(Rect k, string m, bool secili, bool etkin)
            {
                if (etkin) return Dugme(k, m, secili, 12);
                _alan.Add(k); Kutu(k, new Color(.25f, .23f, .2f, .8f)); Yazi(k, m, 12, new Color(.6f, .57f, .5f), TextAnchor.MiddleCenter); return false;
            }
            float x = x0 + 10; Rect Sonraki() { var k = new Rect(x, y0 + 30, w, 40); x += w + ara; return k; }
            void Sinif(string ad, BinaSinifi c) { if (Dug(Sonraki(), ad, _sinif == c, acik)) { BinaSinifi yeni = _sinif == c ? BinaSinifi.Yok : c; AracBirak(); _sinif = yeni; } }
            int bant = s.CostOf(BuildingKind.Belt);
            if (Dug(Sonraki(), "Conveyor\n" + bant + " altın", _arac == TownTool.Belt, acik && s.Gold >= bant)) { AracSec(TownTool.Belt); _sinif = BinaSinifi.Yok; }
            Sinif("Kaynak", BinaSinifi.Kaynak); Sinif("Savunma", BinaSinifi.Savunma); Sinif("Ekipman", BinaSinifi.Ekipman);
            if (Dug(Sonraki(), "Yükselt\nonar", _arac == TownTool.Upgrade, acik)) { AracSec(TownTool.Upgrade); _sinif = BinaSinifi.Yok; }
            if (Dug(Sonraki(), "Yık", _arac == TownTool.Demolish, acik)) { AracSec(TownTool.Demolish); _sinif = BinaSinifi.Yok; }
            if (!acik) return;

            BuildingKind[] liste = SinifBina[(int)_sinif]; string ipucu = InsaIpucu();
            if (liste.Length > 0)
            {
                const float bw = 112, bh = 46; float gen = liste.Length * (bw + ara) - ara + 20; var u = new Rect(_gen - gen - 12, y0 - bh - 26, gen, bh + 20); _alan.Add(u); Kutu(u, new Color(.08f, .067f, .055f, .88f)); Cerceve(u, Kagit);
                for (int i = 0; i < liste.Length; i++)
                {
                    BuildingSpec b = _binaAyar.Find(liste[i]); var k = new Rect(u.x + 10 + i * (bw + ara), u.y + 10, bw, bh);
                    bool yeter = Elde(Resource.Wood) >= b.Wood && Elde(Resource.Stone) >= b.Stone, secili = _arac == TownTool.Build && s.Chosen == b.Kind;
                    if (k.Contains(Event.current.mousePosition)) ipucu = BinaIpucu(b.Kind);
                    if (Dug(k, BinaAd(b.Kind) + "\n" + Bedel(0, b.Wood, b.Stone), secili, yeter)) { AracSec(TownTool.Build); s.Chosen = b.Kind; }
                }
                y0 = u.y;
            }
            var not = new Rect(x0, y0 - 26, en, 22); Yazi(not, ipucu + (_arac != null ? "  Sağ tık: bırak" : ""), 14, Kagit, TextAnchor.UpperRight);
        }

        /// <summary>Binalara ne olduğu: yazı, ses ve toz. false: olay bu binaların değil.</summary>
        private bool BinaOldu(TownEvent o)
        {
            TownBuilding b = o.Building; if (b == null) return false;
            GridPoint q = Koyum.MiddleOf(b); float x = (float)q.X, y = (float)q.Y, ses = Mathf.Clamp01(1 - Uz(x - _x, y - _y) / 50); bool gorunur = Gorur(x, y);
            void Toz(int n, float yari) { if (gorunur) for (int i = 0; i < n; i++) _toz.Add(new Vector3(x + (Random.value * 2 - 1) * yari, y + (Random.value * 2 - 1) * yari * .7f, -i * .02f)); }
            switch (o.Kind)
            {
                case TownEventKind.Placed: Toz(2 + b.Size * 2, b.Size); Cal(_sesBlok, .4f); _susDegisti = true; return true;
                case TownEventKind.Demolished: Toz(2 + b.Size * 2, b.Size); _susDegisti = true; return true;
                case TownEventKind.Upgraded: Mesaj(BinaAd(b.Kind) + " seviye " + b.Level, 3); Cal(_sesSavustur, .5f); if (gorunur) HalkaEkle(x, y, .4f, b.Size * 1.5f + 1, .4f, .5f, Altin); return true;
                case TownEventKind.Repaired: Mesaj(BinaAd(b.Kind) + " onarıldı", 2); Cal(_sesBlok, .5f); return true;
                case TownEventKind.Damaged: return true;
                case TownEventKind.Destroyed: _susDegisti = true; Toz(4 + b.Size * 3, b.Size); Cal(_sesKirik, ses); if (o.Building.Ore != null || b.Kind != BuildingKind.Belt) Mesaj((b.Ore != null ? "Yataktaki bina" : BinaAd(b.Kind)) + " yıkıldı", 4); return true;
            }
            return false;
        }
    }
}
#endif
