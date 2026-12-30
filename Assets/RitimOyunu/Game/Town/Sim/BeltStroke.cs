using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Farenin çizdiği bant yolu: komşu hücreler, çapraz yok. Hücrelerin durumunu TownSim'den sorar.
    /// Yol var olan bantların üstünden geçebilir; geçilen bant yolun yönüne döner. Yolun BİTTİĞİ var olan bant dönmez
    /// (hatta katılma), yalnız kafa kafaya geliyorsa döner.
    /// </summary>
    internal sealed class BeltStroke
    {
        internal sealed class Node
        {
            public readonly Cell Cell;
            public Direction Direction;
            public bool CanTurn;
            /// <summary>Konmuş bandın World kimliği; 0: sırada bekliyor.</summary>
            public int Building;
            /// <summary>Bu yol çizilmeden önce de vardı.</summary>
            public readonly bool Existing;
            /// <summary>Yol buraya uğramadan önceki yönü.</summary>
            public readonly Direction Original;

            public Node(Cell cell, Direction direction, int building, bool canTurn, bool existing = false)
                : this(cell, direction, building, canTurn, existing, direction)
            {
            }

            private Node(Cell cell, Direction direction, int building, bool canTurn, bool existing, Direction original)
            {
                Existing = existing;
                Original = original;
                Cell = cell;
                Direction = direction;
                Building = building;
                CanTurn = canTurn;
            }

            public Node Clone() => new Node(Cell, Direction, Building, CanTurn, Existing, Original);
        }

        public readonly List<Node> Nodes = new List<Node>();
        /// <summary>Geri gidilince yoldan çıkan var olan bantlar; eski yönlerine döndürülmelidir.</summary>
        public readonly List<Node> Dropped = new List<Node>();
        /// <summary>Yolu başlatan tık. Önizleme kopyasında null olabilir.</summary>
        public readonly BuildClick Click;
        /// <summary>Hiç sürüklenmeden bırakılırsa tıkın alacağı sınıf.</summary>
        public ClickClass ClassIfClick;
        public bool IsDragged;
        public bool IsReleased;

        public BeltStroke(BuildClick click, Node first)
        {
            Click = click;
            if (first != null) Nodes.Add(first);
        }

        public Node Last => Nodes[Nodes.Count - 1];
        public Node NextToLay => IsDragged ? Nodes.Find(n => n.Building == 0) : null;

        public BeltStroke Clone()
        {
            var copy = new BeltStroke(Click, null) { IsDragged = IsDragged, IsReleased = IsReleased };
            foreach (Node n in Nodes) copy.Nodes.Add(n.Clone());
            return copy;
        }

        /// <summary>
        /// Yolu hedefe doğru uzatır. Her turda hedefe bir hücre yaklaşır ya da durur. Geri gidilirse sırada bekleyen
        /// hücreler silinir, bu yolla konmuş olanlar kalır. Geçilemeyen hücrede yol durur; orası cevher alıyorsa
        /// (merkez, sıradaki bant) son bant ona döner.
        /// </summary>
        /// <param name="existing">Hücredeki var olan bandın düğümü; bant yoksa null.</param>
        public void ExtendTo(Cell target, Func<Cell, bool> isFree, Func<Cell, Cell, bool> accepts, Func<Cell, Node> existing)
        {
            while (!Last.Cell.Equals(target))
            {
                Node last = Last;
                int dx = target.X - last.Cell.X, dy = target.Y - last.Cell.Y;
                Direction sideways = dx > 0 ? Direction.Right : Direction.Left;
                Direction upright = dy > 0 ? Direction.Up : Direction.Down;
                bool sidewaysFirst = Math.Abs(dx) >= Math.Abs(dy);
                Direction step = sidewaysFirst ? sideways : upright;

                if (IsPrevious(last.Cell.Neighbour(step)))
                {
                    if (last.Building == 0 || last.Existing)
                    {
                        if (last.Existing) Dropped.Add(last);
                        Nodes.RemoveAt(Nodes.Count - 1);
                        // Silinen köşeye bakıp kalmasın; geldiği yönde sürsün.
                        if (Nodes.Count > 1) Arrive(Last, DirectionTo(Nodes[Nodes.Count - 2].Cell, Last.Cell));
                        else if (Last.Existing) Last.Direction = Last.Original;
                        continue;
                    }
                    if (dx == 0 || dy == 0) return;
                    step = sidewaysFirst ? upright : sideways;
                }

                Cell next = last.Cell.Neighbour(step);
                Node own = Nodes.Find(n => n.Cell.Equals(next));
                Node added = own != null ? null : isFree(next) ? new Node(next, step, 0, true) : existing(next);
                bool joins = own != null ? own.Direction != Opposite(step) : accepts(last.Cell, next);
                if (added == null && !joins) return;
                IsDragged = true;
                if (last.CanTurn) last.Direction = step;
                if (added == null) return;
                Arrive(added, step);
                Nodes.Add(added);
            }
        }

        /// <summary>Yolun ucundaki hücrenin yönü. Var olan bant, geleni kabul ediyorsa kendi yönünde kalır.</summary>
        private static void Arrive(Node node, Direction step) =>
            node.Direction = node.Existing && node.Original != Opposite(step) ? node.Original : step;

        private static Direction Opposite(Direction direction) => (Direction)(((int)direction + 2) % 4);

        private bool IsPrevious(Cell cell) => Nodes.Count > 1 && Nodes[Nodes.Count - 2].Cell.Equals(cell);

        private static Direction DirectionTo(Cell from, Cell to) =>
            to.X > from.X ? Direction.Right : to.X < from.X ? Direction.Left : to.Y > from.Y ? Direction.Up : Direction.Down;
    }
}
