using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>Crafting bench'in bir base seviyesindeki hâli.</summary>
    [Serializable]
    public sealed class BenchLevel
    {
        /// <summary>Çıkan eşyanın nadirliği; mod sayısını ve modları bu belirler (ModifierSettings).</summary>
        public Rarity Tier;
        /// <summary>0-1 arası unique ihtimali.</summary>
        public float UniqueChance;
        /// <summary>Odun ve taşın yanında istediği altın.</summary>
        public int Gold;
    }

    [Serializable]
    public sealed class BenchSettings
    {
        /// <summary>Bir eşyanın bedeli: hangisi çıkacağı belli olmadığı için hepsinin aynıdır.</summary>
        public int Wood = 15, Stone = 20;
        /// <summary>Sıra numarası base seviyesidir. 3. seviye 2.'den unique ihtimali ve istediği altınla ayrılır.</summary>
        public BenchLevel[] Levels = { new BenchLevel(), new BenchLevel { Tier = Rarity.Magic }, new BenchLevel { Tier = Rarity.Rare }, new BenchLevel { Tier = Rarity.Rare, UniqueChance = 0.05f, Gold = 10 } };
        /// <summary>Blueprint'i baştan açık silahlar.</summary>
        public string[] OpenFromStart = { "kinli-kilic", "ucleme-hanceri", "donen-balta", "kor-cekici" };
    }

    /// <summary>
    /// Tezgâh: önce eşya tipini eşit şansla, sonra o tipten bir eşyayı çeker; seçilemez. Silahta ve unique'te açık blueprint gerekir, blueprint o
    /// silahla haritadan çıkınca açılır. Modsuz kademede yalnız silah çıkar, çünkü modsuz zırh ve takı hiçbir şey vermez.
    /// </summary>
    public static class Bench
    {
        public static BenchLevel At(ItemsSettings settings, int level) => settings.Bench.Levels[Math.Max(0, Math.Min(settings.Bench.Levels.Length - 1, level))];

        /// <param name="random">0-1 arası sıradaki rastgele sayı.</param>
        /// <returns>Yapılan eşya; çıkabilecek bir şey yoksa null.</returns>
        public static ItemSettings Forge(ItemsSettings settings, int level, ICollection<string> open, Func<double> random)
        {
            BenchLevel now = At(settings, level);
            bool isUnique = random() < now.UniqueChance && Pool(settings, open, true).Count > 0; // Açık unique yoksa sıradan eşya çıkar
            return Draw(settings, open, isUnique ? Rarity.Unique : now.Tier, random, 0);
        }

        /// <summary>Haritada bulunan eşya: blueprint istemez, çünkü blueprint silahı bulup çıkarınca açılır. Modları kusursuz gelebilir.</summary>
        public static ItemSettings Pick(ItemsSettings settings, Rarity tier, Func<double> random)
        {
            return Draw(settings, null, tier, random, ModifierSettings.FoundBit);
        }

        private static ItemSettings Draw(ItemsSettings settings, ICollection<string> open, Rarity tier, Func<double> random, int found)
        {
            var kinds = new List<List<ItemSettings>>();
            for (GearKind kind = GearKind.Weapon; kind <= GearKind.Belt; kind++)
            {
                if (kind != GearKind.Weapon && tier == Rarity.Normal) break;
                List<ItemSettings> pool = kind == GearKind.Weapon ? Pool(settings, open, tier == Rarity.Unique) : new List<ItemSettings>();
                if (kind != GearKind.Weapon)
                    foreach (ItemSettings item in settings.Items)
                        if (item.Kind == kind && item.IsUnique == (tier == Rarity.Unique)) pool.Add(item);
                if (pool.Count > 0) kinds.Add(pool);
            }
            if (kinds.Count == 0) return null;
            return settings.Modifiers.Create(One(One(kinds)), tier, (int)(random() * ModifierSettings.FoundBit) | found);

            T One<T>(List<T> from) => from[Math.Min(from.Count - 1, (int)(random() * from.Count))];
        }

        /// <summary>Tezgâhtan çıkabilecek silahlar; open null ise hepsi.</summary>
        public static List<ItemSettings> Pool(ItemsSettings settings, ICollection<string> open, bool unique)
        {
            var pool = new List<ItemSettings>();
            foreach (ItemSettings item in settings.Items)
                if (item.IsWeapon && item.IsUnique == unique && (open == null || open.Contains(item.Id))) pool.Add(item);
            return pool;
        }
    }
}
