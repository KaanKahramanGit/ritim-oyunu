using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>Crafting bench'in bir base seviyesindeki hâli.</summary>
    [Serializable]
    public sealed class BenchLevel
    {
        /// <summary>Çıkan silahın nadirliği; mod sayısını ve modları bu belirler (ModifierSettings).</summary>
        public Rarity Tier;
        /// <summary>0-1 arası unique ihtimali.</summary>
        public float UniqueChance;
        /// <summary>Odun ve taşın yanında istediği altın.</summary>
        public int Gold;
    }

    [Serializable]
    public sealed class BenchSettings
    {
        /// <summary>Bir silahın bedeli: hangisi çıkacağı belli olmadığı için hepsinin aynıdır.</summary>
        public int Wood = 15, Stone = 20;
        /// <summary>Sıra numarası base seviyesidir. 3. seviye 2.'den unique ihtimali ve istediği altınla ayrılır.</summary>
        public BenchLevel[] Levels = { new BenchLevel(), new BenchLevel { Tier = Rarity.Magic }, new BenchLevel { Tier = Rarity.Rare }, new BenchLevel { Tier = Rarity.Rare, UniqueChance = 0.05f, Gold = 10 } };
        /// <summary>Blueprint'i baştan açık silahlar.</summary>
        public string[] OpenFromStart = { "kinli-kilic", "ucleme-hanceri", "donen-balta", "kor-cekici" };
    }

    /// <summary>
    /// Tezgâh: blueprint'i açık silahlardan rastgele birini yapar, silah seçilemez. Blueprint, o silahla haritadan çıkınca açılır;
    /// unique'ler için de gerekir.
    /// </summary>
    public static class Bench
    {
        public static BenchLevel At(ItemsSettings settings, int level) => settings.Bench.Levels[Math.Max(0, Math.Min(settings.Bench.Levels.Length - 1, level))];

        /// <param name="random">0-1 arası sıradaki rastgele sayı.</param>
        /// <returns>Yapılan silah; açık blueprint yoksa null.</returns>
        public static ItemSettings Forge(ItemsSettings settings, int level, ICollection<string> open, Func<double> random)
        {
            BenchLevel now = At(settings, level);
            List<ItemSettings> uniques = Pool(settings, open, true), normal = Pool(settings, open, false);
            bool isUnique = random() < now.UniqueChance && uniques.Count > 0; // Açık unique yoksa sıradan silah çıkar
            List<ItemSettings> pool = isUnique ? uniques : normal;
            return Draw(settings, pool, isUnique ? Rarity.Unique : now.Tier, random);
        }

        /// <summary>Haritada bulunan silah: blueprint istemez, çünkü blueprint silahı bulup çıkarınca açılır.</summary>
        public static ItemSettings Pick(ItemsSettings settings, Rarity tier, Func<double> random)
        {
            return Draw(settings, Pool(settings, null, tier == Rarity.Unique), tier, random);
        }

        private static ItemSettings Draw(ItemsSettings settings, List<ItemSettings> pool, Rarity tier, Func<double> random) => pool.Count == 0 ? null
            : settings.Modifiers.Create(pool[Math.Min(pool.Count - 1, (int)(random() * pool.Count))], tier, (ushort)(random() * 65536));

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
