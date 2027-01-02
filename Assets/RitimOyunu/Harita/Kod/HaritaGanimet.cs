using System;
using System.Collections.Generic;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Ganimet.Client;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Ölen yaratığın bıraktıkları: ailesinin malzemesi ve nadiren bir silah. Kurallar Game/Ganimet'tedir; yere düşen, base'in
    /// yığınlarıyla aynı yoldan F ile alınır (HaritaBase.cs). Çizimler geçicidir. Odada boss ganimeti gibi ortaktır (HaritaBoss.cs).
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Aile sırasıyla malzemeler ve yerdeki çizimleri. Haritada noktaları yok, yalnız yaratıktan gelirler.</summary>
        private static readonly (string Id, string Cizim)[] AileMalzeme = { ("boynuz", "sivri"), ("yanki", "kristal"), ("kor", "komur") };

        private LootSettings _ganimet; private uint _ganimetZar;

        /// <summary>Yaratıklardan önce de sorulur: kampın gücü bölgenin zorluğundan gelir.</summary>
        private LootSettings Ganimet
        {
            get
            {
                if (_ganimet != null) return _ganimet;
                var ayar = Resources.Load<LootTuning>("Harita/GanimetAyarlari");
                if (!ayar) Debug.LogError("Harita: ganimet ayar dosyası bulunamadı, başlangıç değerleri kullanılıyor");
                return _ganimet = ayar ? ayar.Settings : new LootSettings();
            }
        }

        private double GanimetZari()
        {
            if (_ganimetZar == 0) _ganimetZar = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            _ganimetZar ^= _ganimetZar << 13; _ganimetZar ^= _ganimetZar >> 17; _ganimetZar ^= _ganimetZar << 5;
            return _ganimetZar / 4294967296.0;
        }

        private void GanimetDusur(Creature c, int olduren)
        {
            if (Misafir) return;
            int mod = CreatureSim.ModCount(c.Mods); // seçkin daha çok ve daha iyi düşürür
            Drop d = Loot.Roll(Ganimet, (LootRole)((int)c.Species % 4), c.Clan.Tier, GanimetZari, (olduren >= 0 ? Guc(olduren).Luck : 1) * (1 + mod * yaratikAyari.Creatures.Elite.LuckPerMod), mod > 0 ? yaratikAyari.Creatures.Elite.DropScale : 1);
            ItemSettings silah = d.Weapon is LootGrade g ? Bench.Pick(_esyaAyar, Kademe(g), GanimetZari) : null;
            if (silah == null && !d.Material) return;
            if (Online) // odada yere düşen ortaktır: herkes görür, ilk alan alır
            {
                if (silah != null) _ortak.Add(_esyaAyar.Encode(silah), c.X, c.Y);
                if (d.Material) _ortak.Add(-1 - TurNo(AileMalzeme[(int)c.Family].Id), c.X + 1.4f, c.Y); return;
            }
            var s = new Stash(2, _baseAyar.StackSize); var ad = new List<string>(); var m = AileMalzeme[(int)c.Family];
            if (silah != null) { s.Add(silah); ad.Add(silah.Name); }
            if (d.Material) { int tur = TurNo(m.Id); s.Add(tur, 1); ad.Add(_v.Turler[tur].ad); }
            _yigin.Add(new Yigin { No = ++_yiginNo, X = c.X, Y = c.Y, Icerik = s, Ad = string.Join(" ve ", ad), Cizim = silah != null ? "sandik" : m.Cizim, Boy = silah != null ? 2 : 1.4f });
            if (silah == null || !Gorur(c.X, c.Y)) return;
            for (int i = 0; i < 3; i++) HalkaEkle(c.X, c.Y, .4f, 2.5f + i, .5f, .6f, NadirRenk(silah), i * .12f);
            Mesaj("Eşya düştü: " + silah.Name + " (" + NadirYazi(silah) + ")", 5);
        }
    }
}
