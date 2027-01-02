using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Sekiz boss yeri ve yerdeki ortak ganimet. Dövüşün kuralları BossWorld.cs'de, ganimeti kimin aldığı SharedDrops.cs'dedir.
    /// Boss'ların yeri ve türü haritadan gelir; çizimleri üç ailenin boss'larıdır, kendilerininki gelene kadar geçicidir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const int BossArenaIlk = 100; // PvP alanı numarası; kamplarınkiyle karışmaz

        private BossWorld _bosslar; private readonly List<Yaratik> _bossVeri = new List<Yaratik>(); // haritadaki boss'lar, YaratikKur ayırır
        private readonly List<Yer> _bossYer = new List<Yer>();
        private SharedDrops _ortak; private readonly List<ItemSettings> _bekleyen = new List<ItemSettings>(); // kazandığım ama çantama sığmayan

        // ------------------------------------------------------------------ kurulum
        private static string BossAd(Yer p) => p.ad.Split('’')[0]; // "Boynuzlu Kral’ın halkası": Boynuzlu Kral

        /// <summary>Kamplardan sonra: tecrübe toplarını onlarla paylaşır.</summary>
        private void BossKur()
        {
            _bossYer.Clear(); _bekleyen.Clear(); _ortak = new SharedDrops(GanimetZari);
            var yerler = new List<BossSite>();
            foreach (Yaratik m in _bossVeri)
            {
                Yer p = Array.Find(_v.Yerler, q => q.t == "boss" && Uz(q.x - m.hx, q.y - m.hy) < q.r); p.zor = Loot.Tier(Ganimet, _v.Bolge(p.x, p.y));
                _bossYer.Add(p); yerler.Add(new BossSite(p.x, p.y, p.r, (Species)m.tur, p.zor, m.Govde));
            }
            _bosslar = new BossWorld(_yar, yaratikAyari.Creatures, _yarDunya, yerler, _savaslar.Orbs);
            for (int i = 0; i < yerler.Count; i++) { _bossVeri[i].C = _bosslar.Bosses[i].Boss; _bossVeri[i].Ad = BossAd(_bossYer[i]); _bossVeri[i].Yerles(); }
            var hepsi = new List<Yaratik>(_v.Yaratiklar); hepsi.AddRange(_bossVeri); _v.Yaratiklar = hepsi.ToArray();
        }

        // ------------------------------------------------------------------ olaylar
        /// <summary>Oda sahibinde: yenilen boss'un ganimeti düşer, olan misafirlere bildirilir.</summary>
        private void BossAdim()
        {
            _bosslar.Step(_yarHedef);
            foreach (BossEvent o in _bosslar.Events)
            {
                int ne = 0; if (o.Kind == BossEventKind.Beaten && (ne = BossGanimeti(_bosslar.Bosses[o.Number])) > 0) _ortak.Add(ne, o.X, o.Y);
                if (Online) _notlar.Add(_sim.Tick, NoteKind.Boss, (int)o.Kind, o.Number, ne, o.X, o.Y);
                BossOldu(o, ne);
            }
            _bosslar.ClearEvents();
        }

        /// <summary>GEÇİCİ: her yaratığın kendi eşya havuzu olacak (karar, 2 Ocak 2027). O gelene kadar sandık tablosundan tek silah, en az 3. zorluk.</summary>
        private int BossGanimeti(BossArena a) => SilahCek(Mathf.Max(3, a.Site.Tier));

        private void BossOldu(BossEvent o, int ne)
        {
            string ad = BossAd(_bossYer[o.Number]); float d = Uz(o.X - _x, o.Y - _y), ses = Mathf.Clamp01(1.05f - d / 60); bool yakin = d < 60;
            switch (o.Kind)
            {
                case BossEventKind.Woke: Cal(_sesKukre, ses); HalkaEkle(o.X, o.Y, 2, _bosslar.Bosses[o.Number].Radius, .6f, 1, Isaret); if (yakin) Mesaj(ad + " uyandı! Kızıl alanlardan çık ya da dash at. Halkada oyuncular da birbirine vurabilir", 7); break;
                case BossEventKind.Slept: if (yakin) Mesaj(ad + " iyileşti ve yeniden uyudu", 4); break;
                case BossEventKind.Beaten:
                    ItemSettings e = NumaradanSilah(ne); Cal(_sesKirik, ses); IzOynat(Iz.Aura, o.X, o.Y, 1, 8, 1.4f, AltinAk); if (e != null) DususGoster(o.X, o.Y, e);
                    Mesaj(ad + " yenildi!" + (yakin && e != null ? " Yere düştü: " + e.Name + " (" + NadirYazi(e) + "), ilk alan alır" : ""), 7); break; // herkes duyar
            }
        }

        // ------------------------------------------------------------------ silahın numarası: ağdan tek sayı gider, 0 boş
        private static Rarity Kademe(LootGrade g) => g.IsUnique ? Rarity.Unique : g.Mods == 0 ? Rarity.Normal : g.Mods <= 2 ? Rarity.Magic : Rarity.Rare;
        private int SilahCek(int zorluk, double sans = 1)
        {
            return _esyaAyar.Encode(Bench.Pick(_esyaAyar, Kademe(Loot.Grade(Ganimet, zorluk, GanimetZari, sans)), GanimetZari));
        }

        private ItemSettings NumaradanSilah(int no) => _esyaAyar.Decode(no);

        // ------------------------------------------------------------------ yerdeki ortak ganimet
        private bool OrtakYakin(out SharedDrop d) { d = default; return !Olu && _ortak != null && _ortak.TryNearest(_x, _y, out d) && (MalzemeNo(d.What) >= 0 || NumaradanSilah(d.What) != null); }
        /// <summary>Eksi numara malzemedir: -1 ilk tür.</summary>
        private int MalzemeNo(int ne) => ne < 0 && -1 - ne < _v.Turler.Length ? -1 - ne : -1;
        private string OrtakAd(int ne) => MalzemeNo(ne) is int t && t >= 0 ? _v.Turler[t].ad : NumaradanSilah(ne)?.Name;

        private bool OrtakAl()
        {
            if (!OrtakYakin(out SharedDrop d)) return false;
            if (MalzemeNo(d.What) < 0 && (_bekleyen.Count > 0 || !Esyam.HasRoomFor(NumaradanSilah(d.What)))) Mesaj("Çantada uygun boşluk yok", 3); else OdaKomut(RoomAction.TakeDrop, d.Id);
            return true;
        }

        /// <summary>Oda sahibinde, her tikte: kimin aldığı belli olur.</summary>
        private void OrtakAdim()
        {
            if (!Misafir) _ortak.Step((kim, d) => { if (Online) _notlar.Add(_sim.Tick, NoteKind.Loot, 0, kim, d.What, d.X, d.Y); OrtakAlindi(kim, d.What, d.X, d.Y); });
            while (_bekleyen.Count > 0 && _esya.Give(Ben, _bekleyen[0])) _bekleyen.RemoveAt(0);
        }

        private void OrtakAlindi(int kim, int ne, float x, float y)
        {
            if (MalzemeNo(ne) is int t && t >= 0) { if (kim == Ben) { _canta[t]++; Mesaj("+1 " + _v.Turler[t].ad, 3); Cal(_sesTik, .8f); } return; }
            ItemSettings e = NumaradanSilah(ne); if (e == null) return;
            if (kim == Ben) { _bekleyen.Add(e); Mesaj(e.Name + " çantanda (" + NadirYazi(e) + ")", 4); Cal(_sesTik, .8f); }
            else if (Gorur(x, y)) Mesaj(OyuncuAdi(kim) + " aldı: " + e.Name, 4);
        }

        private void DususGoster(float x, float y, ItemSettings e) { for (int i = 0; i < 3; i++) HalkaEkle(x, y, .4f, 2.5f + i, .5f, .6f, NadirRenk(e), i * .12f); }

        private void OrtakCanli(DizAgi O)
        {
            if (_ortak == null) return;
            foreach (SharedDrop d in _ortak.All) if (Gorur(d.X, d.Y)) { int t = MalzemeNo(d.What); Ekle(O, t < 0 ? "sandik" : Array.Find(AileMalzeme, m => m.Id == _v.Turler[t].id).Cizim ?? "sandik", d.X, d.Y, _v.Yukseklik(d.X, d.Y), t < 0 ? -2.2f : -1.4f, false); }
        }

        /// <summary>Nadirliğinin renginde ışık; uyanık boss'un alanı da yerde çizgiyle görünür.</summary>
        private void BossEfekt(IzAgi E, Vector3 sag)
        {
            if (_ortak == null || _bosslar == null) return;
            foreach (SharedDrop d in _ortak.All)
            {
                ItemSettings e = NumaradanSilah(d.What); if (e == null || !Gorur(d.X, d.Y)) continue; Color r = NadirRenk(e); float n = .15f * Mathf.Sin(_t * 4 + d.Id);
                YerDaire(E, d.X, d.Y, 0, 2.2f, Alfa(r, .2f)); YerDaire(E, d.X, d.Y, 2 + n, 2.3f + n, Alfa(r, .8f));
                Vector3 dip = Dunya(d.X, d.Y, _v.Yukseklik(d.X, d.Y)); E.Dortgen(dip - sag * .5f, dip + sag * .5f, dip + sag * .15f + Vector3.up * 14, dip - sag * .15f + Vector3.up * 14, Alfa(r, .18f));
            }
            foreach (BossArena a in _bosslar.Bosses)
                if (!a.IsBeaten && Uz(a.Site.X - _x, a.Site.Y - _y) < 75) YerDaire(E, a.Site.X, a.Site.Y, a.Radius - .25f, a.Radius, Alfa(Isaret, a.IsAwake ? .7f : .25f));
        }

        private void OrtakYazi()
        {
            if (_ortak == null) return;
            foreach (SharedDrop d in _ortak.All)
            {
                ItemSettings e = NumaradanSilah(d.What); if (e == null || !Gorur(d.X, d.Y)) continue;
                Vector2 p = Ekran(d.X, d.Y, _v.Yukseklik(d.X, d.Y) + 2.6f); Yazi(new Rect(p.x - 110, p.y - 20, 220, 20), e.Name, 14, NadirRenk(e), TextAnchor.UpperCenter, true);
            }
        }

        private string BossDurumu(Yer p)
        {
            int i = _bossYer.IndexOf(p); if (i < 0 || _bosslar == null) return ""; BossArena a = _bosslar.Bosses[i];
            return a.IsBeaten ? ", bu maçta yenildi" : a.IsAwake ? ", uyanık" : ", uyuyor";
        }
        private bool BossYenildi(Yer p) { int i = _bossYer.IndexOf(p); return i >= 0 && _bosslar != null && _bosslar.Bosses[i].IsBeaten; }

        // ------------------------------------------------------------------ deneme
        private string BossDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
            int n = p.Length > 2 ? (int)S(2) : Mathf.Max(0, _bosslar.Inside(_x, _y)); BossArena a = _bosslar.Bosses[n];
            switch (p.Length > 1 ? p[1] : "")
            {
                case "git": _x = a.Site.X + (p.Length > 3 ? S(3) : 0); _y = a.Site.Y + (p.Length > 4 ? S(4) : a.Radius + 5); _h = _v.Yukseklik(_x, _y); GorGuncelle(); break; // sıra, doğu, güney
                case "vur": _yar.Hit(a.Boss, S(3), 0, 1, 0); break;
                case "al": OrtakAl(); break;
                case "dusur": _ortak.Add(SilahCek(5), _x + 2, _y); break;
            }
            string yer = string.Join(",", new List<SharedDrop>(_ortak.All).ConvertAll(d => NumaradanSilah(d.What)?.Name + " " + Uz(d.X - _x, d.Y - _y).ToString("0.0")));
            return $"boss {n}/{_bosslar.Bosses.Count} {BossAd(_bossYer[n])} {a.Boss.Species} zorluk {a.Site.Tier} yenildi {a.IsBeaten} uyanık {a.IsAwake} {a.Boss.Mood} can {a.Boss.Health:0}/{a.Boss.MaxHealth:0} boss yeri {a.Boss.X - a.Site.X:0.0} {a.Boss.Y - a.Site.Y:0.0} ben {_x - a.Site.X:0.0} {_y - a.Site.Y:0.0} canım {Benim.Health:0} arena {_sim.Fighters[Ben].Arena} yerde [{yer}] çanta [{string.Join(",", new List<ItemSettings>(Esyam.Bag).ConvertAll(e => e.Name))}] mesaj {_mesaj}";
        }
    }
}
