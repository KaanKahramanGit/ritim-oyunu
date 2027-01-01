using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>Haritada yerde duran bir eşya.</summary>
    public sealed class GroundItem
    {
        public readonly int Id;
        public readonly ItemSettings Item;
        public readonly double X, Y;

        internal GroundItem(int id, ItemSettings item, double x, double y)
        {
            Id = id;
            Item = item;
            X = x;
            Y = y;
        }
    }

    /// <summary>Yere bırakılan eşyalar. Alınana kadar maç boyunca dururlar. Rastgelelik yoktur.</summary>
    public sealed class GroundItems
    {
        private readonly List<GroundItem> _items = new List<GroundItem>();
        private int _next;

        public IReadOnlyList<GroundItem> Items => _items;

        /// <summary>Üst üste binmesin diye yanında başka eşya varsa çevresinde boş yer arar.</summary>
        /// <param name="gap">İki eşyanın arasındaki en az uzaklık.</param>
        /// <param name="isFree">Buraya eşya konur mu? null: her yere.</param>
        public GroundItem Drop(ItemSettings item, double x, double y, double gap, Func<double, double, bool> isFree = null)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            double bestX = x, bestY = y;
            for (int ring = 0; ring < 6; ring++)
            {
                int count = ring == 0 ? 1 : ring * 6;
                for (int i = 0; i < count; i++)
                {
                    double angle = Math.PI * 2 * i / count, px = x + Math.Cos(angle) * ring * gap, py = y + Math.Sin(angle) * ring * gap;
                    if (Nearest(px, py, gap * 0.99) != null || ring > 0 && isFree != null && !isFree(px, py)) continue;
                    bestX = px;
                    bestY = py;
                    ring = 6;
                    break;
                }
            }
            var dropped = new GroundItem(_next++, item, bestX, bestY);
            _items.Add(dropped);
            return dropped;
        }

        /// <summary>Bu uzaklığın içindeki en yakın eşya, yoksa null.</summary>
        public GroundItem Nearest(double x, double y, double reach)
        {
            GroundItem best = null;
            double limit = reach * reach;
            foreach (GroundItem item in _items)
            {
                double a = item.X - x, b = item.Y - y, d = a * a + b * b;
                if (d > limit || best != null && d == limit) continue;
                best = item;
                limit = d;
            }
            return best;
        }

        public bool Remove(GroundItem item) => _items.Remove(item);
    }
}
