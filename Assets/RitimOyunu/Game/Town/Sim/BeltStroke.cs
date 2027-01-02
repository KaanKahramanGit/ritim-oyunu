using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Farenin çizdiği bant yolu: komşu hücreler, çapraz yok. Hücrelerin durumunu TownSim'den sorar.
    /// Yol var olan bantların üstünden geçebilir; geçilen bant yolun yönüne döner. Yolun BİTTİĞİ var olan bant dönmez
    /// (hatta katılma), yalnız kafa kafaya geliyorsa döner.
    ///
    /// Buradaki yönler isteneni söyler. Var olan bant, yolun sonraki bandı gerçekten konmadan çevrilmez (TownSim);
    /// böylece altın yetmeyince ya da karakter beklenirken çalışan hat bozulmaz.
    /// </summary>
    internal sealed class BeltStroke
    {
        internal sealed class Node
        {
            public readonly Cell Cell;
            public Direction Direction;
            /// <summary>Konmuş binanın World kimliği; 0: karakterin çekilmesini bekliyor.</summary>
            public int Building;
            /// <summary>Yönü değişebilir mi? Yolun başladığı madende hayır.</summary>
            public readonly bool CanTurn;
            /// <summary>Bu yol çizilmeden önce de vardı.</summary>
            public readonly bool Existing;
            /// <summary>Yol buraya uğramadan önceki yönü.</summary>
            public readonly Direction Original;
            /// <summary>Yol bittikten sonra bekliyorsa: ait olduğu yol.</summary>
            public BeltStroke Stroke;
            /// <summary>Yol bittikten sonra bekliyorsa: bu bant konunca ona dönecek var olan bant; yoksa null.</summary>
            public Node Feeder;

            /// <summary>Yeni bant.</summary>
            public Node(Cell cell, Direction direction)
            {
                Cell = cell;
                Direction = Original = direction;
                CanTurn = true;
            }

            /// <summary>Yoldan önce de duran bina.</summary>
            public Node(TownBuilding building) : this(building, building.Cell) { }

            /// <summary>Birden çok hücreli madende yolun çıktığı hücre.</summary>
            public Node(TownBuilding building, Cell cell) : this(cell, building.Direction)
            {
                Building = building.Id;
                CanTurn = building.Kind == BuildingKind.Belt;
                Existing = true;
            }
        }

        public readonly List<Node> Nodes = new List<Node>();
        /// <summary>Geri gidilince yoldan çıkan var olan bantlar; eski yönlerine döndürülmelidir.</summary>
        public readonly List<Node> Dropped = new List<Node>();
        public bool IsDragged { get; private set; }

        public BeltStroke(Node first) => Nodes.Add(first);

        public Node Last => Nodes[Nodes.Count - 1];

        /// <summary>
        /// Yolu hedefe doğru uzatır. Her turda hedefe bir hücre
        /// yaklaşır ya da durur. Geri gidilirse yolun ucu geri çekilir: konmuş bant yerinde kalır, yol oradan başka yöne
        /// sürebilir. Geçilemeyen hücrede durur; orası cevher alıyorsa (merkez) son bant ona döner.
        /// </summary>
        /// <param name="existing">Hücredeki var olan bandın düğümü; bant yoksa null.</param>
        public void ExtendTo(Cell target, Func<Cell, bool> isFree, Func<Cell, Cell, bool> accepts, Func<Cell, Node> existing)
        {
            while (!Last.Cell.Equals(target))
            {
                Node last = Last;
                int dx = target.X - last.Cell.X, dy = target.Y - last.Cell.Y;
                Direction step = Math.Abs(dx) >= Math.Abs(dy)
                    ? dx > 0 ? Direction.Right : Direction.Left
                    : dy > 0 ? Direction.Up : Direction.Down;
                Cell next = last.Cell.Neighbour(step);
                if (Nodes.Count > 1 && Nodes[Nodes.Count - 2].Cell.Equals(next))
                {
                    StepBack();
                    continue;
                }

                Node own = Nodes.Find(n => n.Cell.Equals(next));
                Node added = own != null ? null : isFree(next) ? new Node(next, step) : existing(next);
                bool joins = own != null ? own.Direction != Opposite(step) : accepts(last.Cell, next);
                if (added == null && !joins) return;
                IsDragged = true;
                if (last.CanTurn) last.Direction = step;
                if (added == null) return;
                Arrive(added, step);
                Nodes.Add(added);
            }
        }

        private void StepBack()
        {
            Node left = Last;
            Nodes.RemoveAt(Nodes.Count - 1);
            if (left.Existing) Dropped.Add(left);
            else if (left.Building != 0) return; // Kondu ve kalıyor; önceki bant ona akmayı sürdürür
            // Artık olmayan köşeye bakıp kalmasın; geldiği yönde sürsün.
            if (Nodes.Count > 1) Arrive(Last, DirectionTo(Nodes[Nodes.Count - 2].Cell, Last.Cell));
            else if (Last.Existing) Last.Direction = Last.Original;
        }

        /// <summary>Yolun ucundaki hücrenin yönü. Var olan bant, geleni kabul ediyorsa kendi yönünde kalır.</summary>
        private static void Arrive(Node node, Direction step) =>
            node.Direction = node.Existing && node.Original != Opposite(step) ? node.Original : step;

        private static Direction Opposite(Direction direction) => (Direction)(((int)direction + 2) % 4);

        private static Direction DirectionTo(Cell from, Cell to) =>
            to.X > from.X ? Direction.Right : to.X < from.X ? Direction.Left : to.Y > from.Y ? Direction.Up : Direction.Down;
    }
}
