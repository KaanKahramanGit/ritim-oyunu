using System;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>Nadirlik eşyanın üstündeki mod sayısından çıkar; silahın kendisine bağlı değildir.</summary>
    public enum Rarity { White, Blue, Rare, Unique }

    /// <summary>
    /// Oyuncunun elindeki ya da deposundaki tek bir eşya: temel eşya ve üstündeki mod sayısı. Modların ne olduğu henüz
    /// yapılmadı; şimdilik yalnız sayıları tutulur ve hiçbir şeyi değiştirmez.
    /// </summary>
    public sealed class Item
    {
        public ItemSettings Base { get; }
        public int Mods { get; }

        public Item(ItemSettings item, int mods = 0)
        {
            Base = item ?? throw new ArgumentNullException(nameof(item));
            Mods = Math.Max(0, mods);
        }

        public Rarity Rarity => Base.IsUnique ? Rarity.Unique : Mods >= 3 ? Rarity.Rare : Mods > 0 ? Rarity.Blue : Rarity.White;
        public string Id => Base.Id;
        public string Name => Base.Name;
        public bool IsWeapon => Base.IsWeapon;
        public ToolKind Tool => Base.Tool;
        public WeaponSettings Weapon => Base.Weapon;
    }
}
