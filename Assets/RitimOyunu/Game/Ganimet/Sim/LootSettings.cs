using System;

namespace RitimOyunu.Game.Ganimet.Sim
{
    /// <summary>Bir zorlukta çıkan silahın nadirlik ağırlıkları. Toplamları 100 ise yüzde gibi okunur.</summary>
    [Serializable]
    public sealed class RarityRow
    {
        /// <summary>Modsuz, 2 modlu, 3 modlu ve unique.</summary>
        public float White, Blue, Rare, Unique;

        public RarityRow() { }
        public RarityRow(float white, float blue, float rare, float unique) { White = white; Blue = blue; Rare = rare; Unique = unique; }
    }

    /// <summary>Bir yaratığın ölünce bıraktıkları. İki ihtimal ayrı ayrı denenir, ikisi birden çıkabilir.</summary>
    [Serializable]
    public sealed class DropRow
    {
        /// <summary>0-1 arası: ailesinin malzemesi ve havuzdan bir silah.</summary>
        public float Material, Weapon;

        public DropRow() { }
        public DropRow(float material, float weapon) { Material = material; Weapon = weapon; }
    }

    /// <summary>Bölge zorluğunun ve ganimetin bütün sayıları. Zorluk 1-5 arasıdır.</summary>
    [Serializable]
    public sealed class LootSettings
    {
        public const int MaxTier = 5;

        /// <summary>
        /// Sıra numarası haritadaki bölge numarasıdır. Altı başlangıç kampının bölgesi 1'dir ki kimse zor yerde başlamasın;
        /// ortadan uzaklaştıkça zorlaşır, köşeler ve iki özel yer 5'tir.
        /// </summary>
        public int[] TierOfRegion =
        {
            2, 1, 1, 1, 1, 1, 1, 2, // orta
            4, 4, 3, 3, 3,          // kuzey, buz
            3, 4, 3, 4, 3,          // doğu, yıldırım
            3, 4, 4, 4, 3,          // güney, ateş
            4, 3, 4, 3, 4,          // batı, karanlık
            5, 5, 4,                // kuzeydoğu
            5, 5, 4,                // güneydoğu
            5, 5, 4,                // güneybatı
            5, 5, 4,                // kuzeybatı
            5, 5                    // Donmuş yanardağ, Fırtına çukuru
        };

        /// <summary>Zorluğa göre altın yatağının boyu: 0 küçük, 1 orta, 2 zengin.</summary>
        public int[] GoldSizeOfTier = { 0, 0, 0, 1, 2 };

        /// <summary>Kamp sandığından ve yaratıktan çıkan silahın nadirliği, zorluk 1'den 5'e.</summary>
        public RarityRow[] Rarity =
        {
            new RarityRow(80, 20, 0, 0),
            new RarityRow(55, 40, 5, 0),
            new RarityRow(30, 50, 19, 1),
            new RarityRow(10, 50, 37, 3),
            new RarityRow(0, 40, 54, 6)
        };

        /// <summary>Sıra <see cref="LootRole"/> sırasıdır.</summary>
        public DropRow[] Drops =
        {
            new DropRow(0.10f, 0.005f),
            new DropRow(0.20f, 0.01f),
            new DropRow(0.35f, 0.03f),
            new DropRow(1, 0.10f)
        };

        /// <summary>Mavi ve nadir silahın mod sayısı; tezgâhtakiyle aynıdır.</summary>
        public int BlueMods = 2, RareMods = 3;
    }
}
