using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Haritada karakterin gövdesiyle nerelerden geçilir. Tek işi, ana bina konunca karakterin kapalı kalıp kalmayacağını
    /// söylemektir. Yol, yarım birimlik noktalardan dört yöne aranır; her engelin çevresinde küçük bir pay bırakılır, bu
    /// yüzden bulduğu yol gerçekten geçilir. Tam gövde kadar dar bir aralığı ise kapalı sayabilir.
    /// </summary>
    public sealed class WalkMap
    {
        /// <summary>Bu kadar yere (birim kare) ulaşan karakter dışarıdadır. Ağaçların arasında kalan cepler çok daha küçüktür.</summary>
        public const double FreeArea = 10000;

        private const int PerUnit = 2;         // Noktalar karelerin içine düşer, sınırına değil
        private const double Skin = 0.05;      // İki komşu noktanın arası da açık kalsın
        private const double FirstStep = 1;    // Karakterden ilk noktaya
        private const double Slack = 0.03;     // Oyunun itmesi bu kadar girinti bırakabilir
        // Noktanın baytı: iki bayrak, üstünde de noktaya kaç engelin değdiği
        private const byte Blocked = 1, Visited = 2, OneObstacle = 4;

        private readonly int _size, _side;
        private readonly double _body;
        private readonly Func<int, int, bool> _isOpen;
        private readonly byte[] _nodes;
        private readonly List<(double x, double y, double r)> _circles = new List<(double, double, double)>();
        private readonly List<(double x, double y, double r)> _near = new List<(double, double, double)>();
        private readonly List<int> _reached = new List<int>();

        /// <param name="isOpen">Kare yürünür mü?</param>
        /// <param name="body">Karakterin yarıçapı.</param>
        public WalkMap(int size, Func<int, int, bool> isOpen, double body)
        {
            _size = size;
            _side = size * PerUnit;
            _body = body;
            _isOpen = isOpen ?? throw new ArgumentNullException(nameof(isOpen));
            _nodes = new byte[_side * _side];
            for (int y = 0; y < _side; y++)
            for (int x = 0; x < _side; x++)
                if (!isOpen(x / PerUnit, y / PerUnit)) _nodes[y * _side + x] = Blocked;
        }

        /// <summary>Karakterin içinden geçemediği daire.</summary>
        public void AddObstacle(double x, double y, double radius)
        {
            _circles.Add((x, y, radius));
            ForEach(x, y, radius, node => _nodes[node] = checked((byte)(_nodes[node] + OneObstacle)));
        }

        /// <summary>AddObstacle ile aynı değerlerle eklenmiş bir daireyi kaldırır.</summary>
        public void RemoveObstacle(double x, double y, double radius)
        {
            if (_circles.Remove((x, y, radius))) ForEach(x, y, radius, node => _nodes[node] -= OneObstacle);
        }

        private void ForEach(double x, double y, double radius, Action<int> visit)
        {
            double r = radius + _body + Skin;
            for (int j = FirstNode(y - r); j <= LastNode(y + r); j++)
            for (int i = FirstNode(x - r); i <= LastNode(x + r); i++)
            {
                double dx = At(i) - x, dy = At(j) - y;
                if (dx * dx + dy * dy < r * r) visit(j * _side + i);
            }
        }

        /// <summary>Şu dikdörtgen dolarsa buradaki karakter yine de uzaklaşabilir mi?</summary>
        public bool CanLeave(double x, double y, double minX, double minY, double maxX, double maxY)
        {
            double Gap(double px, double py)
            {
                double dx = Math.Max(0, Math.Max(minX - px, px - maxX)), dy = Math.Max(0, Math.Max(minY - py, py - maxY));
                return Math.Sqrt(dx * dx + dy * dy);
            }

            _near.Clear();
            foreach ((double x, double y, double r) c in _circles)
                if (Distance(c.x - x, c.y - y) < c.r + _body + FirstStep) _near.Add(c);

            bool IsClear(double toX, double toY)
            {
                const int parts = 10;
                for (int i = 1; i <= parts; i++)
                {
                    double px = x + (toX - x) * i / parts, py = y + (toY - y) * i / parts;
                    if (!IsOpen(px, py) || Gap(px, py) < Math.Min(_body - Slack, Gap(x, y) - 0.01)) return false;
                    foreach ((double x, double y, double r) c in _near)
                        // Zaten içindeyse (ör. toplanmış kaynağın yeri) yalnız dışarı doğru çıkılır
                        if (Distance(c.x - px, c.y - py) < Math.Min(c.r + _body - Slack, Distance(c.x - x, c.y - y) - 0.01)) return false;
                }
                return true;
            }

            void Reach(int node)
            {
                if (_nodes[node] != 0 || Gap(At(node % _side), At(node / _side)) < _body + Skin) return;
                _nodes[node] = Visited;
                _reached.Add(node);
            }

            _reached.Clear();
            for (int j = FirstNode(y - FirstStep); j <= LastNode(y + FirstStep); j++)
            for (int i = FirstNode(x - FirstStep); i <= LastNode(x + FirstStep); i++)
                if (Distance(At(i) - x, At(j) - y) <= FirstStep && IsClear(At(i), At(j))) Reach(j * _side + i);

            const int enough = (int)(FreeArea * PerUnit * PerUnit);
            for (int next = 0; next < _reached.Count && _reached.Count < enough; next++)
            {
                int node = _reached[next], column = node % _side;
                if (column > 0) Reach(node - 1);
                if (column < _side - 1) Reach(node + 1);
                if (node >= _side) Reach(node - _side);
                if (node < _nodes.Length - _side) Reach(node + _side);
            }
            foreach (int node in _reached) _nodes[node] = 0;
            return _reached.Count >= enough;
        }

        private bool IsOpen(double x, double y) => x >= 0 && y >= 0 && x < _size && y < _size && _isOpen((int)x, (int)y);
        private static double At(int node) => (node + 0.5) / PerUnit;
        private int FirstNode(double from) => Math.Max(0, (int)Math.Ceiling(from * PerUnit - 0.5));
        private int LastNode(double to) => Math.Min(_side - 1, (int)Math.Floor(to * PerUnit - 0.5));
        private static double Distance(double dx, double dy) => Math.Sqrt(dx * dx + dy * dy);
    }
}
