using System;

namespace RitimOyunu.Game.Ganimet.Sim
{
    /// <summary>Yaratığın ailesindeki yeri. Her ailenin dört türü bu sırayla dizilidir.</summary>
    public enum LootRole { Swarm, Fighter, Special, Leader }

    /// <summary>Çıkacak silahın nadirliği. Hangi silah olduğunu havuz belirler.</summary>
    public readonly struct LootGrade : IEquatable<LootGrade>
    {
        public int Mods { get; }
        public bool IsUnique { get; }

        public LootGrade(int mods, bool isUnique) { Mods = mods; IsUnique = isUnique; }

        public bool Equals(LootGrade other) => Mods == other.Mods && IsUnique == other.IsUnique;
        public override bool Equals(object other) => other is LootGrade grade && Equals(grade);
        public override int GetHashCode() => Mods * 2 + (IsUnique ? 1 : 0);
        public override string ToString() => (IsUnique ? "unique, " : "") + Mods + " mod";
    }

    /// <summary>Ölen bir yaratığın bıraktıkları.</summary>
    public readonly struct Drop
    {
        /// <summary>Ailesinin malzemesi düştü mü?</summary>
        public bool Material { get; }
        /// <summary>Düşen eşyanın nadirliği; eşya düşmediyse null.</summary>
        public LootGrade? Weapon { get; }

        public Drop(bool material, LootGrade? weapon) { Material = material; Weapon = weapon; }
    }

    /// <summary>
    /// Haritadaki zorluk ve ganimet kuralları. Zarlar dışarıdan gelir: aynı seed aynı ganimeti verir ve odada zarı
    /// yalnız oda sahibi atar.
    /// </summary>
    public static class Loot
    {
        /// <summary>Bölgenin zorluğu, 1-5. Tabloda olmayan bölge en kolay sayılır.</summary>
        public static int Tier(LootSettings settings, int region) =>
            region >= 0 && region < settings.TierOfRegion.Length ? Clamp(settings.TierOfRegion[region]) : 1;

        /// <summary>Bu zorluktaki altın yatağının boyu: 0 küçük, 1 orta, 2 zengin.</summary>
        public static int GoldSize(LootSettings settings, int tier) => settings.GoldSizeOfTier[Clamp(tier) - 1];

        /// <summary>Kamp sandığındaki ya da yaratıktan düşen silahın nadirliği.</summary>
        /// <param name="random">0-1 arası sıradaki rastgele sayı.</param>
        /// <param name="luck">Nadir ve unique ağırlığının çarpanı: öldürenin ya da sandığı açanın şansı.</param>
        public static LootGrade Grade(LootSettings settings, int tier, Func<double> random, double luck = 1)
        {
            RarityRow row = settings.Rarity[Clamp(tier) - 1];
            double at = random() * ((double)row.White + row.Blue + (row.Rare + row.Unique) * luck);
            if (at < row.White) return new LootGrade(0, false);
            if (at < (double)row.White + row.Blue) return new LootGrade(settings.BlueMods, false);
            return new LootGrade(settings.RareMods, at >= (double)row.White + row.Blue + row.Rare * luck && row.Unique > 0);
        }

        /// <summary>Ölen yaratığın bıraktığı.</summary>
        /// <param name="tier">Yaratığın kampının zorluğu: silah düşme ihtimalini değil nadirliğini değiştirir.</param>
        public static Drop Roll(LootSettings settings, LootRole role, int tier, Func<double> random, double luck = 1, double chance = 1)
        {
            DropRow row = settings.Drops[(int)role];
            bool material = random() < row.Material;
            return new Drop(material, random() < row.Weapon * chance ? Grade(settings, tier, random, luck) : (LootGrade?)null);
        }

        private static int Clamp(int tier) => Math.Max(1, Math.Min(LootSettings.MaxTier, tier));
    }
}
