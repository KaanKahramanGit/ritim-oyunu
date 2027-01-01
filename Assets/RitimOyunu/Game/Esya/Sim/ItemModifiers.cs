using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Esya.Sim
{
    public enum Rarity { Normal, Magic, Rare, Unique }
    public enum ModStat { Health, Mana, Stamina, Regen, Guard, Speed, Haste, Damage, Block, Dodge, VenomWard, Pressure, Finisher }

    public readonly struct ItemMod
    {
        public readonly ModStat Stat;
        public readonly int Value;
        public ItemMod(ModStat stat, int value) { Stat = stat; Value = value; }

        internal void Apply(FighterStats stats)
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
                case ModStat.Damage:
                    stats.MeleeDamage *= bonus; stats.ProjectileDamage *= bonus;
                    stats.SpellDamage *= bonus; stats.PoisonDamage *= bonus; break;
                case ModStat.Block: stats.BlockedCost *= reduction; break;
                case ModStat.Dodge: stats.DodgeDistance *= bonus; break;
                case ModStat.VenomWard: stats.PoisonTaken *= reduction; break;
                case ModStat.Pressure: stats.StaminaDamage *= bonus; break;
                case ModStat.Finisher: stats.FinisherDamage *= bonus; stats.ExhaustedDamage *= bonus; break;
            }
        }
    }

    [Serializable]
    public struct ModRange
    {
        public ModStat Stat;
        public int Min, Max;
        public ModRange(ModStat stat, int min, int max) { Stat = stat; Min = min; Max = max; }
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
        public int MagicChance = 35, RareChance = 18, UniqueChance = 2;
        public ModRange[] Ranges =
        {
            new ModRange(ModStat.Health, 6, 14),
            new ModRange(ModStat.Mana, 5, 12),
            new ModRange(ModStat.Stamina, 4, 9),
            new ModRange(ModStat.Regen, 4, 9),
            new ModRange(ModStat.Guard, 2, 5),
            new ModRange(ModStat.Speed, 3, 6),
            new ModRange(ModStat.Haste, 3, 7),
            new ModRange(ModStat.Damage, 3, 7),
            new ModRange(ModStat.Block, 4, 9),
            new ModRange(ModStat.Dodge, 3, 7),
            new ModRange(ModStat.VenomWard, 5, 12),
            new ModRange(ModStat.Pressure, 4, 10),
            new ModRange(ModStat.Finisher, 6, 12),
        };

        private static readonly ModStat[] Weapon = { ModStat.Damage, ModStat.Haste, ModStat.Pressure, ModStat.Finisher, ModStat.Regen, ModStat.Block, ModStat.Dodge };
        private static readonly ModStat[] Armor = { ModStat.Health, ModStat.Guard, ModStat.Stamina, ModStat.Block, ModStat.VenomWard, ModStat.Regen, ModStat.Mana };
        private static readonly ModStat[] Boots = { ModStat.Speed, ModStat.Dodge, ModStat.Stamina, ModStat.Regen, ModStat.Health, ModStat.VenomWard, ModStat.Guard };
        private static readonly ModStat[] Gloves = { ModStat.Haste, ModStat.Damage, ModStat.Pressure, ModStat.Stamina, ModStat.Block, ModStat.Regen, ModStat.Finisher };
        private static readonly ModStat[] Jewelry = { ModStat.Mana, ModStat.Health, ModStat.Damage, ModStat.Regen, ModStat.Haste, ModStat.VenomWard, ModStat.Stamina, ModStat.Finisher };

        internal Rarity Choose(ref ItemRandom random)
        {
            int roll = random.Next(100);
            if (roll < UniqueChance) return Rarity.Unique;
            if (roll < UniqueChance + RareChance) return Rarity.Rare;
            if (roll < UniqueChance + RareChance + MagicChance) return Rarity.Magic;
            return Rarity.Normal;
        }

        public ItemSettings Create(ItemSettings item, Rarity rarity, ushort seed)
        {
            item = item.Template;
            if (!item.CanRoll) return item;
            if (item.IsUnique) rarity = Rarity.Unique;
            if (rarity == Rarity.Normal) return item;
            if (rarity == Rarity.Unique) seed = 0;

            // Use a stable ID hash, independent of platform, catalogue order and runtime string hashing.
            uint key = seed;
            foreach (char ch in item.Id) key = unchecked(key * 16777619u ^ ch);
            var random = new ItemRandom(key);
            int count = rarity switch
            {
                Rarity.Magic => 2, Rarity.Rare => 3 + random.Next(4), Rarity.Unique => 4,
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            };
            ModStat[] pool = item.Kind switch
            {
                GearKind.Weapon => Weapon, GearKind.Boots => Boots, GearKind.Gloves => Gloves,
                GearKind.Necklace or GearKind.Ring => Jewelry, _ => Armor
            };
            var choices = (ModStat[])pool.Clone();
            var mods = new ItemMod[count];
            for (int i = 0; i < count; i++)
            {
                // The defining stat of an archetype is always present on its unique version.
                int pick = rarity == Rarity.Unique && i == 0 ? 0 : i + random.Next(choices.Length - i);
                (choices[i], choices[pick]) = (choices[pick], choices[i]);
                ModRange range = RangeFor(choices[i]);
                int value = rarity == Rarity.Unique ? range.Max : range.Min + random.Next(range.Max - range.Min + 1);
                mods[i] = new ItemMod(choices[i], value);
            }
            return item.WithMods(rarity, seed, mods);
        }

        private ModRange RangeFor(ModStat stat)
        {
            foreach (var range in Ranges)
                if (range.Stat == stat && range.Min > 0 && range.Max >= range.Min && range.Max < 100) return range;
            throw new InvalidOperationException("Geçersiz eşya modu aralığı: " + stat);
        }
    }

    public sealed partial class ItemSettings
    {
        public bool CanRoll => Kind != GearKind.None && !IsFlask;
        public Rarity Tier => IsUnique ? Rarity.Unique : _tier;
        public ItemSettings Template => _template ?? this;
        public ushort RollSeed { get; private set; }
        public IReadOnlyList<ItemMod> Mods { get; private set; } = Array.Empty<ItemMod>();
        private ItemSettings _template;
        private Rarity _tier;

        internal ItemSettings WithMods(Rarity rarity, ushort seed, ItemMod[] mods)
        {
            // Preserve the catalogue WeaponSettings reference used by the combat and network code.
            var copy = (ItemSettings)MemberwiseClone();
            copy._template = this;
            copy._tier = rarity;
            copy.IsUnique = rarity == Rarity.Unique;
            copy.RollSeed = seed;
            copy.Mods = Array.AsReadOnly(mods);
            return copy;
        }
    }

    public sealed partial class ItemsSettings
    {
        // Zero is an empty slot. 8 bits for the catalogue number, 2 for rarity and 16 for the seed.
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
            if (index < 0 || index >= Items.Length || (uint)code >= (1u << 26)) return null;
            var item = Items[index];
            var rarity = (Rarity)((code >> 8) & 3);
            if (item.IsUnique && rarity != Rarity.Unique || !item.CanRoll && rarity != Rarity.Normal) return null;
            if ((rarity == Rarity.Normal || rarity == Rarity.Unique) && code >> 10 != 0) return null;
            return Modifiers.Create(item, rarity, (ushort)(code >> 10));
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
                foreach (var mod in item.Mods) mod.Apply(stats);
            }
        }
    }
}
