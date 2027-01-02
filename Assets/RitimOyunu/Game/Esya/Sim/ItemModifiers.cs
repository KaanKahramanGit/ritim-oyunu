using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Esya.Sim
{
    public enum Rarity { Normal, Magic, Rare, Unique }

    public enum ModStat
    {
        Health, Mana, Stamina, Regen, Guard, Speed, Haste, Block, Dodge, VenomWard, Pressure, Finisher,
        Melee, Projectile, Spell, Poison, Fire, Cold, Lightning,
        ManaRegen, HealthRegen, CastSpeed, Cooldown, ManaCost, Area, Duration, Heal, Buff, Shield,
        DodgeCost, Travel, Steady, FlaskPower, FlaskCharge,
        CreatureDamage, KillHeal, Luck, Gather, Craft, Extraction, Heavy, Gold, Sight
    }

    public readonly struct ItemMod
    {
        public readonly ModStat Stat;
        public readonly int Value;
        /// <summary>Normalin üstünde güçlü gelen mod; yalnız haritada bulunan eşyada olur.</summary>
        public readonly bool IsPerfect;
        public ItemMod(ModStat stat, int value, bool isPerfect = false) { Stat = stat; Value = value; IsPerfect = isPerfect; }

        public void Apply(FighterStats stats)
        {
            double bonus = 1 + Value / 100.0, reduction = 1 - Value / 100.0;
            switch (Stat)
            {
                case ModStat.Health: stats.ExtraHealth += Value; break;
                case ModStat.Mana: stats.ExtraMana += Value; break;
                case ModStat.Stamina: stats.ExtraStamina += Value; break;
                case ModStat.Regen: stats.StaminaRegen *= bonus; break;
                case ModStat.Guard: stats.DamageTaken *= reduction; break;
                case ModStat.Speed: stats.MoveSpeed *= bonus; break;
                case ModStat.Haste: stats.AttackRate *= bonus; break;
                case ModStat.Block: stats.BlockedCost *= reduction; break;
                case ModStat.Dodge: stats.DodgeDistance *= bonus; break;
                case ModStat.VenomWard: stats.PoisonTaken *= reduction; break;
                case ModStat.Pressure: stats.StaminaDamage *= bonus; break;
                case ModStat.Finisher: stats.FinisherDamage *= bonus; stats.ExhaustedDamage *= bonus; break;
                case ModStat.Melee: stats.MeleeDamage *= bonus; break;
                case ModStat.Projectile: stats.ProjectileDamage *= bonus; break;
                case ModStat.Spell: stats.SpellDamage *= bonus; break;
                case ModStat.Poison: stats.PoisonDamage *= bonus; break;
                case ModStat.Fire: stats.FireTaken *= reduction; break;
                case ModStat.Cold: stats.ColdTaken *= reduction; break;
                case ModStat.Lightning: stats.LightningTaken *= reduction; break;
                case ModStat.ManaRegen: stats.ManaRegen *= bonus; break;
                case ModStat.HealthRegen: stats.HealthRegen *= bonus; break;
                case ModStat.CastSpeed: stats.CastRate *= bonus; break;
                case ModStat.Cooldown: stats.Cooldown *= reduction; break;
                case ModStat.ManaCost: stats.ManaCost *= reduction; break;
                case ModStat.Area: stats.AreaSize *= bonus; break;
                case ModStat.Duration: stats.BuffTime *= bonus; break;
                case ModStat.Heal: stats.HealPower *= bonus; break;
                case ModStat.Buff: stats.BuffPower *= bonus; break;
                case ModStat.Shield: stats.ShieldPower *= bonus; break;
                case ModStat.DodgeCost: stats.DodgeCost *= reduction; break;
                case ModStat.Travel: stats.TravelSpeed *= bonus; break;
                case ModStat.Steady: stats.StaggerTaken *= reduction; break;
                case ModStat.FlaskPower: stats.FlaskPower *= bonus; break;
                case ModStat.FlaskCharge: stats.FlaskCharge *= bonus; break;
                case ModStat.CreatureDamage: stats.CreatureDamage *= bonus; break;
                case ModStat.KillHeal: stats.KillHeal += Value; break;
                case ModStat.Luck: stats.Luck *= bonus; break;
                case ModStat.Gather: stats.GatherRate *= bonus; break;
                case ModStat.Craft: stats.CraftRate *= bonus; break;
                case ModStat.Extraction: stats.ExtractionRate *= bonus; break;
                case ModStat.Heavy: stats.HeavyDamage *= bonus; break;
                case ModStat.Gold: stats.ExtraGold += Value; break;
                case ModStat.Sight: stats.Sight *= bonus; break;
            }
        }
    }

    /// <summary>Bir eşyada aynı türden gelen modların toplamı; ekranda da dövüşte de bu işler.</summary>
    public readonly struct ModTotal
    {
        public readonly ItemMod Sum;
        public readonly int Count;
        public ModTotal(ItemMod sum, int count) { Sum = sum; Count = count; }
    }

    [Serializable]
    public struct ModRange
    {
        public ModStat Stat;
        public int Min, Max;
        /// <summary>Havuzdaki ağırlığı: 5 olan, 10 olanın yarısı kadar gelir.</summary>
        public int Weight;
        public ModRange(ModStat stat, int min, int max, int weight = 10) { Stat = stat; Min = min; Max = max; Weight = weight; }
    }

    /// <summary>Silahın mod havuzunu seçer; öteki parçalarda None.</summary>
    public enum WeaponClass { None, Melee, Ranged, Magic, Shield }

    /// <summary>Bir eşya tipinin mod havuzu. Unique sürümde ilk sıradaki mod hep bulunur.</summary>
    [Serializable]
    public sealed class ModPool
    {
        public GearKind Kind;
        public WeaponClass Class;
        public ModRange[] Mods;

        public ModPool() { }
        public ModPool(GearKind kind, WeaponClass type, params ModRange[] mods) { Kind = kind; Class = type; Mods = mods; }
    }

    // The roll seed travels with the item. No mutable random stream is needed to reconstruct a trade.
    internal struct ItemRandom
    {
        private uint _state;
        public ItemRandom(uint seed) { _state = seed; }
        public int Next(int bound)
        {
            _state = unchecked(_state * 1664525u + 1013904223u);
            return (int)(((ulong)_state * (uint)bound) >> 32);
        }
    }

    [Serializable]
    public sealed class ModifierSettings
    {
        /// <summary>Tohumun bu biti eşyanın haritada bulunduğunu söyler: yalnız onlarda kusursuz mod çıkar.</summary>
        public const int FoundBit = 1 << 16;
        public const int SeedLimit = 1 << 17;

        public int MagicChance = 35, RareChance = 18, UniqueChance = 2;
        /// <summary>Bir eşyada aynı mod en çok kaç kez gelir. Unique'lerde tekrar etmez.</summary>
        public int MaxStack = 3;
        /// <summary>Haritada bulunan eşyanın her modu için yüzde ihtimal, ve kusursuz modun gücü (yüzde).</summary>
        public int PerfectChance = 3, PerfectPower = 150;

        public ModPool[] Pools =
        {
            new ModPool(GearKind.Helmet, WeaponClass.None,
                new ModRange(ModStat.Mana, 10, 25), new ModRange(ModStat.ManaRegen, 20, 50), new ModRange(ModStat.CastSpeed, 4, 8),
                new ModRange(ModStat.Cooldown, 4, 8), new ModRange(ModStat.Fire, 10, 20, 6), new ModRange(ModStat.Cold, 10, 20, 6),
                new ModRange(ModStat.Lightning, 10, 20, 6), new ModRange(ModStat.Extraction, 5, 10, 5), new ModRange(ModStat.Sight, 5, 10, 5)),
            new ModPool(GearKind.Body, WeaponClass.None,
                new ModRange(ModStat.Health, 20, 40), new ModRange(ModStat.Guard, 4, 8), new ModRange(ModStat.Block, 8, 15),
                new ModRange(ModStat.Stamina, 8, 15), new ModRange(ModStat.HealthRegen, 50, 100, 6), new ModRange(ModStat.Shield, 10, 20, 6),
                new ModRange(ModStat.VenomWard, 10, 20, 5)),
            new ModPool(GearKind.Gloves, WeaponClass.None,
                new ModRange(ModStat.Haste, 5, 10), new ModRange(ModStat.CastSpeed, 4, 8), new ModRange(ModStat.Melee, 6, 12),
                new ModRange(ModStat.Projectile, 6, 12), new ModRange(ModStat.Pressure, 10, 20), new ModRange(ModStat.Finisher, 10, 20),
                new ModRange(ModStat.Heavy, 8, 15, 7), new ModRange(ModStat.Gather, 10, 25, 5)),
            new ModPool(GearKind.Boots, WeaponClass.None,
                new ModRange(ModStat.Speed, 4, 8), new ModRange(ModStat.Dodge, 8, 15), new ModRange(ModStat.DodgeCost, 8, 15),
                new ModRange(ModStat.Travel, 6, 12), new ModRange(ModStat.Regen, 6, 12), new ModRange(ModStat.VenomWard, 10, 20, 5)),
            new ModPool(GearKind.Belt, WeaponClass.None,
                new ModRange(ModStat.Stamina, 10, 20), new ModRange(ModStat.Health, 10, 20), new ModRange(ModStat.FlaskPower, 10, 25),
                new ModRange(ModStat.FlaskCharge, 20, 40), new ModRange(ModStat.Steady, 10, 20), new ModRange(ModStat.Craft, 10, 20, 5),
                new ModRange(ModStat.Gold, 5, 15, 5)),
            new ModPool(GearKind.Necklace, WeaponClass.None,
                new ModRange(ModStat.Spell, 6, 12), new ModRange(ModStat.Area, 6, 12), new ModRange(ModStat.Duration, 8, 15),
                new ModRange(ModStat.ManaCost, 5, 10), new ModRange(ModStat.Heal, 10, 20), new ModRange(ModStat.Buff, 10, 20),
                new ModRange(ModStat.Mana, 10, 25, 5)),
            new ModPool(GearKind.Ring, WeaponClass.None,
                new ModRange(ModStat.Melee, 4, 8), new ModRange(ModStat.Projectile, 4, 8), new ModRange(ModStat.Spell, 4, 8),
                new ModRange(ModStat.Poison, 4, 8), new ModRange(ModStat.CreatureDamage, 8, 15), new ModRange(ModStat.Luck, 5, 10),
                new ModRange(ModStat.KillHeal, 3, 6), new ModRange(ModStat.Extraction, 5, 10, 5)),
            new ModPool(GearKind.Weapon, WeaponClass.Melee,
                new ModRange(ModStat.Melee, 10, 20), new ModRange(ModStat.Haste, 5, 10), new ModRange(ModStat.Pressure, 10, 20),
                new ModRange(ModStat.Finisher, 10, 20), new ModRange(ModStat.Dodge, 5, 10), new ModRange(ModStat.Block, 8, 15, 5),
                new ModRange(ModStat.Projectile, 10, 20, 5)),
            new ModPool(GearKind.Weapon, WeaponClass.Ranged,
                new ModRange(ModStat.Projectile, 10, 20), new ModRange(ModStat.Haste, 5, 10), new ModRange(ModStat.Finisher, 10, 20),
                new ModRange(ModStat.Poison, 10, 20), new ModRange(ModStat.Dodge, 5, 10), new ModRange(ModStat.Block, 8, 15, 5),
                new ModRange(ModStat.Melee, 10, 20, 5)),
            new ModPool(GearKind.Weapon, WeaponClass.Magic,
                new ModRange(ModStat.Spell, 10, 20), new ModRange(ModStat.Area, 8, 15), new ModRange(ModStat.CastSpeed, 5, 10),
                new ModRange(ModStat.ManaCost, 5, 10), new ModRange(ModStat.Haste, 5, 10), new ModRange(ModStat.Melee, 10, 20, 5),
                new ModRange(ModStat.Block, 8, 15, 5)),
            new ModPool(GearKind.Weapon, WeaponClass.Shield,
                new ModRange(ModStat.Block, 8, 15), new ModRange(ModStat.Melee, 10, 20), new ModRange(ModStat.Pressure, 10, 20),
                new ModRange(ModStat.Guard, 3, 6), new ModRange(ModStat.Health, 10, 20), new ModRange(ModStat.Projectile, 10, 20, 5)),
        };

        internal Rarity Choose(ref ItemRandom random)
        {
            int roll = random.Next(100);
            if (roll < UniqueChance) return Rarity.Unique;
            if (roll < UniqueChance + RareChance) return Rarity.Rare;
            if (roll < UniqueChance + RareChance + MagicChance) return Rarity.Magic;
            return Rarity.Normal;
        }

        public static WeaponClass ClassOf(ItemSettings item)
        {
            if (!item.IsWeapon) return WeaponClass.None;
            switch (item.Weapon.Type)
            {
                case WeaponType.Bow: case WeaponType.Crossbow: case WeaponType.Gun: case WeaponType.Blowpipe:
                case WeaponType.Mortar: case WeaponType.Javelin: case WeaponType.MixedKnife: return WeaponClass.Ranged;
                case WeaponType.Staff: case WeaponType.Book: case WeaponType.Instrument: case WeaponType.Flask: return WeaponClass.Magic;
                case WeaponType.Shield: return WeaponClass.Shield;
                default: return WeaponClass.Melee;
            }
        }

        public ModPool PoolFor(ItemSettings item)
        {
            WeaponClass type = ClassOf(item);
            foreach (ModPool pool in Pools) if (pool.Kind == item.Kind && pool.Class == type) return pool;
            throw new InvalidOperationException("Mod havuzu yok: " + item.Id);
        }

        public ItemSettings Create(ItemSettings item, Rarity rarity, int seed)
        {
            item = item.Template;
            if (!item.CanRoll) return item;
            if (item.IsUnique) rarity = Rarity.Unique;
            if (rarity == Rarity.Normal) return item;
            bool isUnique = rarity == Rarity.Unique;
            if (isUnique) seed = 0;
            if (seed < 0 || seed >= SeedLimit) throw new ArgumentOutOfRangeException(nameof(seed));

            // Use a stable ID hash, independent of platform, catalogue order and runtime string hashing.
            uint key = (uint)seed;
            foreach (char ch in item.Id) key = unchecked(key * 16777619u ^ ch);
            var random = new ItemRandom(key);
            int count = rarity switch
            {
                Rarity.Magic => 2, Rarity.Rare => 3 + random.Next(4), Rarity.Unique => 4,
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            };
            bool isFound = (seed & FoundBit) != 0;
            ModRange[] pool = PoolFor(item).Mods;
            var taken = new int[pool.Length];
            var mods = new ItemMod[count];
            for (int i = 0; i < count; i++)
            {
                // The defining stat of an archetype is always present on its unique version.
                int pick = isUnique && i == 0 ? 0 : Draw(pool, taken, isUnique ? 1 : MaxStack, ref random);
                taken[pick]++;
                ModRange range = pool[pick];
                int value = isUnique ? range.Max : range.Min + random.Next(range.Max - range.Min + 1);
                bool isPerfect = isFound && random.Next(100) < PerfectChance;
                mods[i] = new ItemMod(range.Stat, isPerfect ? (value * PerfectPower + 50) / 100 : value, isPerfect);
            }
            return item.WithMods(rarity, seed, mods);
        }

        /// <summary>Ağırlıklı çekiliş; sınırına ulaşan mod havuzdan çıkar.</summary>
        private static int Draw(ModRange[] pool, int[] taken, int most, ref ItemRandom random)
        {
            int total = 0;
            for (int i = 0; i < pool.Length; i++) if (taken[i] < most) total += pool[i].Weight;
            if (total <= 0) throw new InvalidOperationException("Mod havuzu bu kadar moda yetmiyor.");
            int at = random.Next(total);
            for (int i = 0; ; i++)
                if (taken[i] < most && (at -= pool[i].Weight) < 0) return i;
        }
    }

    public sealed partial class ItemSettings
    {
        public bool CanRoll => Kind != GearKind.None && !IsFlask;
        public Rarity Tier => IsUnique ? Rarity.Unique : _tier;
        public ItemSettings Template => _template ?? this;
        public int RollSeed { get; private set; }
        /// <summary>Çekilen modlar tek tek; aynı tür birden çok kez bulunabilir.</summary>
        public IReadOnlyList<ItemMod> Mods { get; private set; } = Array.Empty<ItemMod>();
        /// <summary>Aynı türden modlar toplanmış hâlde.</summary>
        public IReadOnlyList<ModTotal> ModTotals { get; private set; } = Array.Empty<ModTotal>();
        private ItemSettings _template;
        private Rarity _tier;

        internal ItemSettings WithMods(Rarity rarity, int seed, ItemMod[] mods)
        {
            // Preserve the catalogue WeaponSettings reference used by the combat and network code.
            var copy = (ItemSettings)MemberwiseClone();
            copy._template = this;
            copy._tier = rarity;
            copy.IsUnique = rarity == Rarity.Unique;
            copy.RollSeed = seed;
            copy.Mods = Array.AsReadOnly(mods);
            var totals = new List<ModTotal>();
            foreach (ItemMod mod in mods)
            {
                int at = totals.FindIndex(t => t.Sum.Stat == mod.Stat);
                if (at < 0) { totals.Add(new ModTotal(mod, 1)); continue; }
                ItemMod old = totals[at].Sum;
                totals[at] = new ModTotal(new ItemMod(mod.Stat, old.Value + mod.Value, old.IsPerfect || mod.IsPerfect), totals[at].Count + 1);
            }
            copy.ModTotals = totals.AsReadOnly();
            return copy;
        }
    }

    public sealed partial class ItemsSettings
    {
        // Zero is an empty slot. 8 bits for the catalogue number, 2 for rarity and 17 for the seed (the top one marks items found on the map).
        public int Encode(ItemSettings item)
        {
            if (item == null) return 0;
            int index = Array.IndexOf(Items, item.Template);
            if (index < 0 || index >= 255) throw new ArgumentException("Eşya katalogda yok.");
            return (index + 1) | ((int)item.Tier << 8) | (item.RollSeed << 10);
        }

        public ItemSettings Decode(int code)
        {
            int index = (code & 255) - 1;
            if (index < 0 || index >= Items.Length || (uint)code >= (1u << 27)) return null;
            var item = Items[index];
            var rarity = (Rarity)((code >> 8) & 3);
            if (item.IsUnique && rarity != Rarity.Unique || !item.CanRoll && rarity != Rarity.Normal) return null;
            if ((rarity == Rarity.Normal || rarity == Rarity.Unique) && code >> 10 != 0) return null;
            return Modifiers.Create(item, rarity, code >> 10);
        }
    }

    // Only equipped pieces count. A stowed weapon must never give bonuses to the other hand.
    public sealed class GearLoadout
    {
        public const int Capacity = (int)GearSlot.Health;
        private readonly ItemSettings[] _items = new ItemSettings[Capacity];
        private readonly int[] _codes = new int[Capacity];
        public IReadOnlyList<int> Codes => _codes;

        public GearLoadout(ItemsSettings settings, Inventory inventory)
        {
            for (int i = 0; i < Capacity; i++)
            {
                _items[i] = inventory.Slots[i];
                _codes[i] = settings.Encode(_items[i]);
            }
        }

        public GearLoadout(ItemsSettings settings, IReadOnlyList<int> codes)
        {
            if (codes == null || codes.Count != Capacity) return;
            for (int i = 0; i < Capacity; i++)
            {
                var item = settings.Decode(codes[i]);
                if (!Inventory.Accepts(i, item)) continue;
                _items[i] = item;
                _codes[i] = codes[i];
            }
        }

        public bool Matches(IReadOnlyList<int> codes)
        {
            if (codes == null || codes.Count != Capacity) return false;
            for (int i = 0; i < Capacity; i++) if (_codes[i] != codes[i]) return false;
            return true;
        }

        public void Apply(FighterStats stats, int hand, WeaponSettings weapon)
        {
            for (int i = 0; i < Capacity; i++)
            {
                var item = _items[i];
                if (item == null || item.IsWeapon && (i != hand || item.Weapon != weapon)) continue;
                foreach (ModTotal mod in item.ModTotals) mod.Sum.Apply(stats);
            }
        }
    }
}
