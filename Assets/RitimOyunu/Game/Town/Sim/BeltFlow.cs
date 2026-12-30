using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Bantlardaki cevheri bir hücre ilerletir. Bütün cevherler aynı anda hareket eder; sonuç bantların konma
    /// sırasına bağlı değildir. Hücrede tek cevher durur, önü tıkalı olan bekler.
    ///
    /// Birleşmede yanlar sırayla geçer. Tamamen dolu bir halka döner; dışarıdan gelen, halkada boşluk bekler.
    /// Bant, baktığı yönden cevher almaz; kafa kafaya iki bant birbirini tıkar ama cevher kaybolmaz.
    /// </summary>
    internal sealed class BeltFlow
    {
        private sealed class Slot
        {
            public TownBuilding Belt;
            public TownBuilding Next; // Cevherin gireceği bant ya da merkez; yoksa null
            public Slot NextSlot;     // Next de cevherliyse onun kaydı
            public int Walk;
            public bool? Moves;
        }

        private readonly Func<Cell, TownBuilding> _buildingAt;
        private readonly Dictionary<TownBuilding, Slot> _slots = new Dictionary<TownBuilding, Slot>();
        private readonly Dictionary<TownBuilding, Slot> _winners = new Dictionary<TownBuilding, Slot>();
        private readonly List<Slot> _loaded = new List<Slot>();
        private readonly List<Slot> _chain = new List<Slot>();

        public BeltFlow(Func<Cell, TownBuilding> buildingAt) => _buildingAt = buildingAt;

        /// <param name="step">Bu vuruştaki kaçıncı hücre (1'den başlar).</param>
        /// <param name="delivered">Merkeze varan her cevher için çağrılır.</param>
        public void Advance(List<TownBuilding> buildings, int step, Action<TownItem> delivered)
        {
            _slots.Clear();
            _winners.Clear();
            _loaded.Clear();
            foreach (TownBuilding belt in buildings)
            {
                if (belt.Item == null) continue;
                var slot = new Slot { Belt = belt, Next = TargetOf(belt) };
                _loaded.Add(slot);
                _slots.Add(belt, slot);
            }
            foreach (Slot slot in _loaded)
                if (slot.Next != null) _slots.TryGetValue(slot.Next, out slot.NextSlot);

            FindFullLoops();
            ChooseWinners();
            foreach (Slot slot in _loaded) Decide(slot);
            Apply(step, delivered);
        }

        private TownBuilding TargetOf(TownBuilding belt)
        {
            TownBuilding next = _buildingAt(belt.Cell.Neighbour(belt.Direction));
            if (next == null || !next.IsDone) return null;
            if (next.Kind == BuildingKind.Centre) return next;
            return next.Kind == BuildingKind.Belt && !next.Cell.Neighbour(next.Direction).Equals(belt.Cell) ? next : null;
        }

        private void FindFullLoops()
        {
            int walk = 0;
            foreach (Slot start in _loaded)
            {
                walk++;
                Slot slot = start;
                while (slot != null && slot.Walk == 0)
                {
                    slot.Walk = walk;
                    slot = slot.NextSlot;
                }
                if (slot == null || slot.Walk != walk) continue;
                Slot first = slot;
                do
                {
                    slot.Moves = true;
                    _winners[slot.Next] = slot;
                    slot = slot.NextSlot;
                } while (slot != first);
            }
        }

        private void ChooseWinners()
        {
            foreach (Slot slot in _loaded)
            {
                if (slot.Next == null || slot.Next.Kind == BuildingKind.Centre) continue;
                if (!_winners.TryGetValue(slot.Next, out Slot best) || best.Moves == null && Rank(slot) < Rank(best))
                    _winners[slot.Next] = slot;
            }
        }

        /// <summary>En son giren yan en sona kalır.</summary>
        private static int Rank(Slot slot) => (SideOf(slot) - slot.Next.LastSide + 3) % 4;

        /// <summary>Cevher, gireceği bandın hangi yanından geliyor?</summary>
        private static int SideOf(Slot slot) => ((int)slot.Belt.Direction + 2) % 4;

        /// <summary>Önündeki dolu bantların sonuna bakar. Halkalar önceden karara bağlandığı için zincir biter.</summary>
        private void Decide(Slot slot)
        {
            _chain.Clear();
            bool moves;
            while (true)
            {
                if (slot.Moves != null)
                {
                    moves = slot.Moves.Value;
                    break;
                }
                _chain.Add(slot);
                if (slot.Next == null)
                {
                    moves = false;
                    break;
                }
                if (slot.Next.Kind == BuildingKind.Centre)
                {
                    moves = true;
                    break;
                }
                if (_winners[slot.Next] != slot)
                {
                    moves = false;
                    break;
                }
                if (slot.NextSlot == null)
                {
                    moves = true;
                    break;
                }
                slot = slot.NextSlot;
            }
            foreach (Slot passed in _chain) passed.Moves = moves;
        }

        private void Apply(int step, Action<TownItem> delivered)
        {
            _chain.Clear();
            foreach (Slot slot in _loaded)
                if (slot.Moves == true) _chain.Add(slot);
            var items = new TownItem[_chain.Count];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = _chain[i].Belt.Item;
                _chain[i].Belt.Item = null;
            }
            for (int i = 0; i < items.Length; i++)
            {
                Slot slot = _chain[i];
                items[i].Enter(slot.Belt.Cell.Neighbour(slot.Belt.Direction), step);
                if (slot.Next.Kind == BuildingKind.Centre) delivered(items[i]);
                else
                {
                    slot.Next.Item = items[i];
                    slot.Next.LastSide = SideOf(slot);
                }
            }
        }
    }
}
