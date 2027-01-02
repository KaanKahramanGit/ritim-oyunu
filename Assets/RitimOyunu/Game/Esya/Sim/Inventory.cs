using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    // Coordinates are top-left cell numbers. List order is independent of spatial order.
    public sealed class Inventory
    {
        public const int HandCount = 2;
        private readonly ItemsSettings _settings;
        private readonly List<ItemSettings> _bag = new List<ItemSettings>();
        private readonly List<int> _cells = new List<int>();
        private readonly ItemSettings[] _slots = new ItemSettings[(int)GearSlot.Count];
        private static readonly GearKind[] Kinds =
        {
            GearKind.Weapon, GearKind.Weapon, GearKind.Helmet, GearKind.Body, GearKind.Boots,
            GearKind.Gloves, GearKind.Ring, GearKind.Ring, GearKind.Necklace, GearKind.Belt,
            GearKind.Health, GearKind.Mana
        };
        internal Inventory(ItemsSettings settings, IMaterials materials)
        {
            _settings = settings;
            Materials = materials ?? throw new ArgumentNullException(nameof(materials));
            Hands = new ArraySegment<ItemSettings>(_slots, 0, HandCount);
        }

        internal IMaterials Materials { get; }
        public IReadOnlyList<ItemSettings> Hands { get; }
        public IReadOnlyList<ItemSettings> Bag => _bag;
        public IReadOnlyList<ItemSettings> Slots => _slots;
        public int Columns => _settings.BagColumns;
        public int Capacity => _settings.BagSize;
        public int Revision { get; internal set; }
        public int Cell(int index) => _cells[index];
        public bool InFight { get; internal set; }
        internal readonly HashSet<string> Open = new HashSet<string>();
        /// <summary>Blueprint'i açık silahların kimlikleri.</summary>
        public ICollection<string> Blueprints => Open;
        /// <summary>Base'inin deposu, yoksa null. Takım aynı depoyu paylaşır. Haritadan bildirilir.</summary>
        public Stash Stash { get; internal set; }
        /// <summary>Tezgâhın seviyesi: base'inki.</summary>
        public int BenchLevel { get; internal set; }
        /// <summary>Base'i kuşatma altında: tezgâh çalışmaz.</summary>
        public bool IsBesieged { get; internal set; }
        /// <summary>Yanında durduğu yığın, yoksa null. Haritadan bildirilir.</summary>
        public Stash Pile { get; internal set; }
        public bool AtBase { get; internal set; }
        public bool Has(ToolKind tool)
        {
            foreach (ItemSettings item in _slots) if (item != null && item.Tool == tool) return true;
            foreach (ItemSettings item in _bag) if (item.Tool == tool) return true;
            return false;
        }

        public static bool Accepts(int slot, ItemSettings item) =>
            slot >= 0 && slot < Kinds.Length && item != null && Kinds[slot] == item.Kind;

        public int AutoSlot(ItemSettings item, int activeHand)
        {
            int preferred = -1;
            for (int i = 0; i < Kinds.Length; ++i)
            {
                int slot = i < HandCount && activeHand == 1 ? 1 - i : i;
                if (!Accepts(slot, item)) continue;
                if (_slots[slot] == null) return slot;
                if (preferred < 0) preferred = slot;
            }
            return preferred;
        }

        public bool Fits(ItemSettings item, int cell, int skip = -1)
        {
            if (cell < 0 || cell >= Capacity || item == null) return false;
            var (w, h) = item.Size;
            int x = cell % Columns, y = cell / Columns;
            if (w > Columns - x || cell + (long)(h - 1) * Columns + w > Capacity) return false;
            for (int i = 0; i < _bag.Count; ++i)
            {
                if (i == skip) continue;
                var (iw, ih) = _bag[i].Size;
                int ix = _cells[i] % Columns, iy = _cells[i] / Columns;
                if (ix < x + w && x < ix + iw && iy < y + h && y < iy + ih) return false;
            }
            return true;
        }

        public bool HasRoomFor(ItemSettings item) => Free(item) >= 0;

        internal int Free(ItemSettings item, int skip = -1)
        {
            for (int cell = 0; cell < Capacity; cell++)
                if (Fits(item, cell, skip)) return cell;
            return -1;
        }

        internal bool Add(ItemSettings item, int cell = -1)
        {
            if (cell == -1) cell = Free(item);
            if (!Fits(item, cell)) return false;
            _bag.Add(item);
            _cells.Add(cell);
            Revision++;
            return true;
        }

        internal void Remove(int index)
        {
            _bag.RemoveAt(index);
            _cells.RemoveAt(index);
            Revision++;
        }

        internal void SetSlot(int slot, ItemSettings item)
        {
            _slots[slot] = item;
            Revision++;
        }

        internal ItemResult Transfer(ItemCommand cmd, out ItemSettings item)
        {
            item = null;
            int slot = cmd.Hand, i = cmd.Index;
            if (cmd.Action == ItemAction.Unequip || cmd.Action == ItemAction.SwapSlots || cmd.Action == ItemAction.DropHand)
            {
                if (slot < 0 || slot >= _slots.Length || (item = _slots[slot]) == null) return ItemResult.NotAllowed;
                if (InFight) return ItemResult.InFight;
                if (cmd.Action == ItemAction.SwapSlots)
                {
                    if (!Accepts(i, item)) return ItemResult.NotAllowed;
                    SetSlot(slot, _slots[i]);
                    SetSlot(i, item);
                    return ItemResult.Done;
                }
                if (cmd.Action == ItemAction.DropHand && item.IsFlask) return ItemResult.NotAllowed;
                if (cmd.Action != ItemAction.DropHand && !Add(item, cmd.Cell)) return ItemResult.BagFull;
                SetSlot(slot, null);
                return ItemResult.Done;
            }

            if (i < 0 || i >= _bag.Count) return ItemResult.NotAllowed;
            item = _bag[i];
            switch (cmd.Action)
            {
                case ItemAction.Move:
                    if (!Fits(item, cmd.Cell, i)) return ItemResult.BagFull;
                    _cells[i] = cmd.Cell;
                    Revision++;
                    return ItemResult.Done;
                case ItemAction.Drop:
                    if (item.IsFlask) return ItemResult.NotAllowed;
                    Remove(i);
                    return ItemResult.Done;
                case ItemAction.Equip:
                    if (!Accepts(slot, item)) return ItemResult.NotAllowed;
                    if (InFight) return ItemResult.InFight;
                    // Find space for displaced equipment before touching either container.
                    var old = _slots[slot];
                    if (old == null) Remove(i);
                    else
                    {
                        int dest = Fits(old, _cells[i], i) ? _cells[i] : Free(old, i);
                        if (dest < 0) return ItemResult.BagFull;
                        _cells[i] = dest;
                        _bag[i] = old;
                    }
                    SetSlot(slot, item);
                    return ItemResult.Done;
                default: return ItemResult.NotAllowed;
            }
        }
    }
}
