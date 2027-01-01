using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Online.Sim
{
    /// <summary>Depodaki ya da yığındaki bir göz. Kind -1 ise Count eşyanın taşıma numarasıdır.</summary>
    public struct SlotState { public int Kind, Count; }

    /// <summary>Yerdeki yığın: zindanın sandığı.</summary>
    public sealed class PileState
    {
        public int Id;
        public float X, Y;
        public bool IsChest, IsLocked;
        public readonly List<SlotState> Slots = new List<SlotState>();
    }

    /// <summary>
    /// Odanın ortak dünyası: base, depo, maden binaları, azalan kaynaklar, kesilen ağaçlar. Seyrek değişir; bu yüzden durumla birlikte
    /// değil kendi paketiyle, yalnız değişince ve misafir aldığını bildirene kadar gider. Her paket dünyanın tamamıdır.
    /// </summary>
    public sealed class WorldState
    {
        /// <summary>İçeriği her değişince artar; ilki 1'dir.</summary>
        public int Revision;
        public bool HasBase, IsLost, IsDone, IsWorking, IsBesieged;
        /// <summary>Base'i kuran oyuncu.</summary>
        public int Owner;
        /// <summary>Base'in ya da yıkıldıysa zindanın yeri.</summary>
        public float X, Y;
        public int Level, Capacity;
        /// <summary>Süren inşaatın payı, binde.</summary>
        public int Progress;
        public int Health;
        public readonly List<(int X, int Y, bool IsGate, float Health)> Walls = new List<(int, int, bool, float)>();
        public readonly List<SlotState> Stash = new List<SlotState>();
        public readonly List<PileState> Piles = new List<PileState>();
        /// <summary>İlk hâlinden farklı kaynaklar: sırası ve kalanı.</summary>
        public readonly List<(int Node, int Left)> Nodes = new List<(int, int)>();
        public readonly List<(int Node, int Stored, float Progress)> Mines = new List<(int, int, float)>();
        /// <summary>Kesilen ağaçlar, kesilme sırasıyla: numarası ve devrildiği yön (derece).</summary>
        public readonly List<(int Tree, float Way)> Trees = new List<(int, float)>();

        public void Clear()
        {
            HasBase = IsLost = IsDone = IsWorking = IsBesieged = false;
            Owner = Level = Capacity = Progress = Health = 0;
            X = Y = 0;
            Walls.Clear(); Stash.Clear(); Piles.Clear(); Nodes.Clear(); Mines.Clear(); Trees.Clear();
        }
    }

    /// <summary>Oda sahibinde: dünya değişti mi, hangi misafir hangisini aldı?</summary>
    public sealed class WorldFeed
    {
        private readonly PacketWriter _packet = new PacketWriter();
        private byte[] _last = Array.Empty<byte>();

        public int Revision { get; private set; }
        public byte[] Data => _last;

        /// <summary>İçerik öncekinden farklıysa yeni sürüm olur.</summary>
        public bool Offer(WorldState world)
        {
            world.Revision = Revision;
            Codec.WriteWorld(_packet, world);
            if (Revision > 0 && Same()) return false;
            world.Revision = ++Revision;
            Codec.WriteWorld(_packet, world);
            _last = new byte[_packet.Length];
            Array.Copy(_packet.Data, _last, _packet.Length);
            return true;
        }

        private bool Same()
        {
            if (_packet.Length != _last.Length) return false;
            for (int i = 0; i < _last.Length; i++) if (_packet.Data[i] != _last[i]) return false;
            return true;
        }
    }

    public sealed partial class Codec
    {
        private const int MaxWalls = 1024, MaxSlots = 1024, MaxPiles = 64, MaxNodes = 8192, MaxTrees = 65536;

        public static void WriteWorld(PacketWriter w, WorldState s)
        {
            w.Clear();
            w.Byte((int)PacketKind.World);
            w.Int(s.Revision);
            w.Flags(s.HasBase, s.IsLost, s.IsDone, s.IsWorking, s.IsBesieged);
            if (s.HasBase || s.IsLost) { w.Byte(s.Owner); w.Float(s.X); w.Float(s.Y); w.Byte(s.Level); }
            if (s.HasBase)
            {
                w.Int(s.Progress); w.Int(s.Health); w.Int(s.Capacity);
                w.Int(s.Walls.Count);
                foreach ((int x, int y, bool gate, float health) in s.Walls) { w.Byte(x); w.Byte(y); w.Int((int)Math.Ceiling(health) * 2 + (gate ? 1 : 0)); }
                WriteSlots(w, s.Stash);
            }
            w.Int(s.Piles.Count);
            foreach (PileState p in s.Piles) { w.Int(p.Id); w.Float(p.X); w.Float(p.Y); w.Flags(p.IsChest, p.IsLocked); WriteSlots(w, p.Slots); }
            w.Int(s.Nodes.Count);
            int before = 0;
            foreach ((int node, int left) in s.Nodes) { w.Int(node - before); w.Int(left); before = node; }
            w.Int(s.Mines.Count);
            foreach ((int node, int stored, float progress) in s.Mines) { w.Int(node); w.Int(stored); w.Byte((int)(progress * 200)); }
            w.Int(s.Trees.Count);
            foreach ((int tree, float way) in s.Trees) { w.Int(tree); w.Byte((int)Math.Round((way / 360 - Math.Floor(way / 360)) * 256) & 255); }
        }

        public static WorldState ReadWorld(PacketReader r)
        {
            var s = new WorldState { Revision = r.Int() };
            int flags = r.Byte();
            s.HasBase = (flags & 1) != 0; s.IsLost = (flags & 2) != 0; s.IsDone = (flags & 4) != 0; s.IsWorking = (flags & 8) != 0; s.IsBesieged = (flags & 16) != 0;
            if (s.HasBase || s.IsLost)
            {
                s.Owner = r.Byte(); s.X = r.Float(); s.Y = r.Float(); s.Level = r.Byte();
                if (s.Owner >= OnlineRules.MaxPlayers) throw new PacketException("Bozuk base.");
            }
            if (s.HasBase)
            {
                s.Progress = r.Int(); s.Health = r.Int(); s.Capacity = r.Int();
                for (int i = r.Count(MaxWalls); i > 0; i--) { int x = r.Byte(), y = r.Byte(), wall = r.Int(); s.Walls.Add((x, y, (wall & 1) != 0, wall / 2)); }
                ReadSlots(r, s.Stash);
            }
            for (int i = r.Count(MaxPiles); i > 0; i--)
            {
                var p = new PileState { Id = r.Int(), X = r.Float(), Y = r.Float() };
                int kind = r.Byte();
                p.IsChest = (kind & 1) != 0; p.IsLocked = (kind & 2) != 0;
                ReadSlots(r, p.Slots);
                s.Piles.Add(p);
            }
            int before = 0;
            for (int i = r.Count(MaxNodes); i > 0; i--) { before += r.Int(); s.Nodes.Add((before, r.Int())); }
            for (int i = r.Count(MaxNodes); i > 0; i--) s.Mines.Add((r.Int(), r.Int(), r.Byte() / 200f));
            for (int i = r.Count(MaxTrees); i > 0; i--) s.Trees.Add((r.Int(), r.Byte() * 360 / 256f));
            return s;
        }

        private static void WriteSlots(PacketWriter w, List<SlotState> slots)
        {
            w.Int(slots.Count);
            foreach (SlotState s in slots) { w.Int(s.Kind); w.Int(s.Count); }
        }

        private static void ReadSlots(PacketReader r, List<SlotState> slots)
        {
            for (int i = r.Count(MaxSlots); i > 0; i--) slots.Add(new SlotState { Kind = r.Int(), Count = r.Int() });
        }
    }
}
