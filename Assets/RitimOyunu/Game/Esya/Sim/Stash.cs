using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>Dolu bir göz: ya bir eşya ya da tek türden kaynak yığını.</summary>
    public sealed class StashSlot
    {
        public ItemSettings Item { get; internal set; }
        /// <summary>Kaynağın türü; eşyaysa -1.</summary>
        public int Kind { get; internal set; } = -1;
        public int Count { get; internal set; }
    }

    /// <summary>
    /// Base'in deposu: kaynak ve eşya aynı gözleri paylaşır. Yalnız o maçındır; dışarı çıkarılacak şey çantaya alınmalıdır.
    /// Yıkılan base'in yağması da budur. Birkaç oyuncu aynı depoyu kullanabilir.
    /// </summary>
    public sealed class Stash
    {
        private readonly List<StashSlot> _slots = new List<StashSlot>();
        private readonly int _stack;

        /// <summary>Küçülse de içindekiler kalır, yalnız yenisi sığmaz.</summary>
        public int Capacity { get; set; }
        /// <summary>Yalnız dolu gözler.</summary>
        public IReadOnlyList<StashSlot> Slots => _slots;
        public bool IsEmpty => _slots.Count == 0;

        public Stash(int capacity, int stackSize)
        {
            if (stackSize <= 0) throw new ArgumentOutOfRangeException(nameof(stackSize));
            Capacity = capacity;
            _stack = stackSize;
        }

        public bool Add(ItemSettings item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (_slots.Count >= Capacity) return false;
            _slots.Add(new StashSlot { Item = item });
            return true;
        }

        /// <returns>Sığan miktar.</returns>
        public int Add(int kind, int count)
        {
            int left = Math.Max(0, count);
            foreach (StashSlot slot in _slots)
            {
                if (slot.Kind != kind) continue;
                int fits = Math.Min(left, _stack - slot.Count);
                slot.Count += fits;
                left -= fits;
            }
            while (left > 0 && _slots.Count < Capacity)
            {
                int fits = Math.Min(left, _stack);
                _slots.Add(new StashSlot { Kind = kind, Count = fits });
                left -= fits;
            }
            return Math.Max(0, count) - left;
        }

        public int CountOf(int kind)
        {
            int count = 0;
            foreach (StashSlot slot in _slots) if (slot.Kind == kind) count += slot.Count;
            return count;
        }

        /// <summary>Sondaki yığından başlayarak alır.</summary>
        /// <returns>Alınabilen miktar.</returns>
        public int Take(int kind, int count)
        {
            int left = Math.Max(0, count);
            for (int i = _slots.Count - 1; i >= 0 && left > 0; i--)
                if (_slots[i].Kind == kind) left -= TakeAt(i, left);
            return Math.Max(0, count) - left;
        }

        /// <returns>Bu eşya depodaysa çıkarılır; yoksa false.</returns>
        public bool Take(ItemSettings item)
        {
            int at = _slots.FindIndex(s => s.Item != null && s.Item == item);
            if (at < 0) return false;
            _slots.RemoveAt(at);
            return true;
        }

        /// <summary>Misafir: gözler oda sahibinden gelir.</summary>
        public void Mirror(IEnumerable<(ItemSettings Item, int Kind, int Count)> slots)
        {
            _slots.Clear();
            foreach ((ItemSettings item, int kind, int count) in slots) _slots.Add(new StashSlot { Item = item, Kind = item == null ? kind : -1, Count = count });
        }

        internal int TakeAt(int slot, int count)
        {
            int taken = Math.Min(count, _slots[slot].Count);
            _slots[slot].Count -= taken;
            if (_slots[slot].Count <= 0) _slots.RemoveAt(slot);
            return taken;
        }

        internal void RemoveAt(int slot) => _slots.RemoveAt(slot);
    }
}
