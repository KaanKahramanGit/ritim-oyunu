using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    public readonly struct GridSpot
    {
        public readonly float X, Y;
        public GridSpot(float x, float y) { X = x; Y = y; }
    }

    /// <summary>
    /// Bir noktaya haritanın her yerinden yürüme uzaklığı, 2 birimlik karelerle. Arama tiklere bölünür: büyük harita tek
    /// karede takılma yapmaz ve sonuç kare hızından etkilenmez.
    /// </summary>
    public sealed class DistanceField
    {
        public const float CellSize = 2;
        private const float Pad = 0.8f;
        private const int Unseen = int.MaxValue;
        private static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly Func<float, float, float, bool> _canStand;
        private readonly int _left, _top, _size;
        private readonly int[] _distance;
        private readonly bool[] _done;
        private readonly Queue<int>[] _queues = { new Queue<int>(), new Queue<int>(), new Queue<int>(), new Queue<int>() };
        private int _pending;

        public bool IsDone { get; private set; }
        /// <summary>Aranan yerlerden yürüyerek en yakın olanın sırası, yoksa -1.</summary>
        public int Nearest { get; private set; } = -1;

        /// <param name="seedRadius">Hedefin ortası dolu olabilir (ana bina); bu yarıçaptaki boş kareler başlangıçtır.</param>
        public DistanceField(ICreatureWorld world, float x, float y, float radius, float seedRadius) : this(world.CanStand, x, y, radius, seedRadius) { }

        public DistanceField(Func<float, float, float, bool> canStand, float x, float y, float radius, float seedRadius)
        {
            _canStand = canStand;
            _size = (int)Math.Ceiling(radius / CellSize) * 2 + 1;
            _left = (int)Math.Floor(x / CellSize) - _size / 2;
            _top = (int)Math.Floor(y / CellSize) - _size / 2;
            _distance = new int[_size * _size];
            _done = new bool[_size * _size];
            for (int i = 0; i < _distance.Length; i++) _distance[i] = Unseen;
            int around = (int)Math.Ceiling(seedRadius / CellSize), centre = _size / 2;
            for (int j = -around; j <= around; j++)
                for (int i = -around; i <= around; i++)
                {
                    int cell = (centre + j) * _size + centre + i;
                    float sx = CentreX(cell), sy = CentreY(cell);
                    if ((sx - x) * (sx - x) + (sy - y) * (sy - y) > seedRadius * seedRadius || !_canStand(sx, sy, Pad)) continue;
                    _distance[cell] = 0;
                    _queues[0].Enqueue(cell);
                    _pending++;
                }
            IsDone = _pending == 0;
        }

        private float CentreX(int cell) => (_left + cell % _size + 0.5f) * CellSize;
        private float CentreY(int cell) => (_top + cell / _size + 0.5f) * CellSize;

        private int CellAt(float x, float y)
        {
            int i = (int)Math.Floor(x / CellSize) - _left, j = (int)Math.Floor(y / CellSize) - _top;
            return i < 0 || j < 0 || i >= _size || j >= _size ? -1 : j * _size + i;
        }

        private int _current;

        /// <summary>En çok bu kadar kareye bakar. Aranan yerlerden biri bulununca arama biter.</summary>
        public void Step(int budget, IReadOnlyList<GridSpot> wanted = null)
        {
            while (budget-- > 0 && !IsDone)
            {
                while (_pending > 0 && _queues[_current & 3].Count == 0) _current++;
                if (_pending == 0) { IsDone = true; return; }
                int cell = _queues[_current & 3].Dequeue();
                _pending--;
                if (_done[cell]) continue;
                _done[cell] = true;
                float x = CentreX(cell), y = CentreY(cell);
                if (wanted != null && Nearest < 0)
                    for (int w = 0; w < wanted.Count; w++)
                    {
                        float a = wanted[w].X - x, b = wanted[w].Y - y;
                        if (a * a + b * b >= 25) continue;
                        Nearest = w;
                        IsDone = true;
                        return;
                    }
                int column = cell % _size, row = cell / _size;
                for (int d = 0; d < 8; d++)
                {
                    int i = column + Dx[d], j = row + Dy[d];
                    if (i < 0 || j < 0 || i >= _size || j >= _size) continue;
                    int next = j * _size + i, far = _current + (d < 4 ? 2 : 3); // 2 ve 3: 1 ile karekök 2'nin tam sayılı karşılığı
                    if (_distance[next] <= far || _done[next]) continue;
                    float nx = CentreX(next), ny = CentreY(next);
                    if (!_canStand(nx, ny, Pad) || !_canStand((x + nx) / 2, (y + ny) / 2, Pad)) continue;
                    _distance[next] = far;
                    _queues[far & 3].Enqueue(next);
                    _pending++;
                }
            }
        }

        /// <summary>Bu noktadan hedefe doğru sıradaki yer. Aranmamış ya da ulaşılamayan yerdeyse false.</summary>
        public bool TryNext(float x, float y, out float nextX, out float nextY)
        {
            nextX = x; nextY = y;
            int cell = CellAt(x, y);
            if (cell < 0) return false;
            int best = Unseen, at = -1, reach = _distance[cell] == Unseen ? 2 : 1;
            for (int j = -reach; j <= reach; j++)
                for (int i = -reach; i <= reach; i++)
                {
                    int c = cell % _size + i, r = cell / _size + j;
                    if (c < 0 || r < 0 || c >= _size || r >= _size || i == 0 && j == 0) continue;
                    int other = r * _size + c;
                    if (_distance[other] >= best) continue;
                    if (reach == 1 && (_distance[other] >= _distance[cell] || !_canStand((x + CentreX(other)) / 2, (y + CentreY(other)) / 2, 0.7f))) continue;
                    best = _distance[other];
                    at = other;
                }
            if (at < 0) return false;
            nextX = CentreX(at); nextY = CentreY(at);
            return true;
        }

        /// <summary>Verilen yerden hedefe yol; ters çevrilmiş hâlde, yani hedeften o yere.</summary>
        public List<GridSpot> PathFromTargetTo(float x, float y)
        {
            var path = new List<GridSpot>();
            int cell = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < _distance.Length; i++) // Yerin kendisi çadırın içinde olabilir: en yakın aranmış kare
            {
                if (!_done[i]) continue;
                float a = CentreX(i) - x, b = CentreY(i) - y, d = a * a + b * b;
                if (d < nearest) { nearest = d; cell = i; }
            }
            while (cell >= 0)
            {
                path.Add(new GridSpot(CentreX(cell), CentreY(cell)));
                int back = -1;
                for (int d = 0; d < 8 && _distance[cell] > 0; d++)
                {
                    int i = cell % _size + Dx[d], j = cell / _size + Dy[d];
                    if (i < 0 || j < 0 || i >= _size || j >= _size) continue;
                    int other = j * _size + i;
                    if (_done[other] && _distance[other] == _distance[cell] - (d < 4 ? 2 : 3) &&
                        _canStand((CentreX(cell) + CentreX(other)) / 2, (CentreY(cell) + CentreY(other)) / 2, Pad)) { back = other; break; }
                }
                cell = back;
            }
            path.Reverse();
            return path;
        }
    }
}
