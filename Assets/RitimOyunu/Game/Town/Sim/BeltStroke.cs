using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Farenin çizdiği bant yolu: komşu hücreler, çapraz yok. Kural bilmez; hücrelerin durumunu TownSim'den sorar.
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

            public Node(Cell cell, Direction direction, int building, bool canTurn)
            {
                Cell = cell;
                Direction = direction;
                Building = building;
                CanTurn = canTurn;
            }
        }

        public readonly List<Node> Nodes = new List<Node>();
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
            foreach (Node n in Nodes) copy.Nodes.Add(new Node(n.Cell, n.Direction, n.Building, n.CanTurn));
            return copy;
        }

        /// <summary>
        /// Yolu hedefe doğru uzatır. Her turda hedefe bir hücre yaklaşır ya da durur. Geri gidilirse sırada bekleyen
        /// hücreler silinir, konmuş olanlar kalır. Dolu hücrede yol durur; orası bant ya da merkezse son bant ona döner.
        /// </summary>
        public void ExtendTo(Cell target, Func<Cell, bool> isFree, Func<Cell, Cell, bool> accepts)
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
                    if (last.Building == 0)
                    {
                        Nodes.RemoveAt(Nodes.Count - 1);
                        // Silinen köşeye bakıp kalmasın; geldiği yönde sürsün.
                        if (Nodes.Count > 1) Last.Direction = DirectionTo(Nodes[Nodes.Count - 2].Cell, Last.Cell);
                        continue;
                    }
                    if (dx == 0 || dy == 0) return;
                    step = sidewaysFirst ? upright : sideways;
                }

                Cell next = last.Cell.Neighbour(step);
                bool free = isFree(next);
                if (!free && !accepts(last.Cell, next)) return;
                IsDragged = true;
                if (last.CanTurn) last.Direction = step;
                if (!free) return;
                Nodes.Add(new Node(next, step, 0, true));
            }
        }

        private bool IsPrevious(Cell cell) => Nodes.Count > 1 && Nodes[Nodes.Count - 2].Cell.Equals(cell);

        private static Direction DirectionTo(Cell from, Cell to) =>
            to.X > from.X ? Direction.Right : to.X < from.X ? Direction.Left : to.Y > from.Y ? Direction.Up : Direction.Down;
    }
}
