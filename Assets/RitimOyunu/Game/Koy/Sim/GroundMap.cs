using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Bir yere neden inşa edilemez?</summary>
    [Flags]
    public enum GroundFlag : byte
    {
        None = 0,
        /// <summary>Su, dağ ya da haritanın dışı.</summary>
        Closed = 1,
        /// <summary>Ağaç, kaya, kaynak.</summary>
        Obstacle = 2,
        /// <summary>Başlangıç kampı, çıkış, mağara, yaratık kampı, harabe gibi yerler.</summary>
        Reserved = 4
    }

    /// <summary>
    /// Haritanın inşaya bakan yüzü: her 1x1 birimlik kare için kapalılık ve yükseklik. Harita yüklenince bir kez
    /// doldurulur; sorgu yalnız karelere bakar, bu yüzden önizleme her karede sorulabilir. Karenin ortası +0,5'tedir.
    /// </summary>
    public sealed class GroundMap
    {
        private const double GatePathHalfWidth = 3, GatePathLength = 6;

        private readonly byte[] _flags;
        /// <summary>Her kareye kaç engel değiyor: biri kalkınca ötekiler kareyi kapalı tutar.</summary>
        private readonly byte[] _obstacles;
        private readonly float[] _heights;

        public int Size { get; }

        /// <param name="heights">Her karenin ortasındaki yükseklik, satır satır.</param>
        /// <param name="isOpen">Kare yürünür mü?</param>
        public GroundMap(int size, float[] heights, Func<int, int, bool> isOpen)
        {
            if (heights == null || heights.Length != size * size) throw new ArgumentException("Yükseklik sayısı uymuyor.", nameof(heights));
            Size = size;
            _heights = heights;
            _flags = new byte[size * size];
            _obstacles = new byte[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (!isOpen(x, y)) _flags[y * size + x] = (byte)GroundFlag.Closed;
        }

        public void AddObstacle(double x, double y, double radius) => ForEach(x, y, radius, i =>
        {
            _obstacles[i] = checked((byte)(_obstacles[i] + 1));
            _flags[i] |= (byte)GroundFlag.Obstacle;
        });

        /// <summary>AddObstacle ile aynı değerlerle eklenmiş bir engeli kaldırır.</summary>
        public void RemoveObstacle(double x, double y, double radius) => ForEach(x, y, radius, i =>
        {
            if (_obstacles[i] > 0 && --_obstacles[i] == 0) _flags[i] &= unchecked((byte)~GroundFlag.Obstacle);
        });

        public void AddReserved(double x, double y, double radius) => ForEach(x, y, radius, i => _flags[i] |= (byte)GroundFlag.Reserved);

        /// <summary>Başlangıç kampı ve kuzeydeki kapısının önündeki yol.</summary>
        public void AddCamp(double x, double y, double radius)
        {
            AddReserved(x, y, radius);
            for (double d = 0; d <= GatePathLength; d++) AddReserved(x, y - radius - d, GatePathHalfWidth);
        }

        /// <summary>Dairenin değdiği karelerin sırası.</summary>
        private void ForEach(double x, double y, double radius, Action<int> visit)
        {
            for (int j = Math.Max(0, (int)Math.Floor(y - radius)); j <= Math.Min(Size - 1, (int)Math.Floor(y + radius)); j++)
            for (int i = Math.Max(0, (int)Math.Floor(x - radius)); i <= Math.Min(Size - 1, (int)Math.Floor(x + radius)); i++)
            {
                double dx = x - Math.Max(i, Math.Min(i + 1, x)), dy = y - Math.Max(j, Math.Min(j + 1, y));
                if (dx * dx + dy * dy < radius * radius) visit(j * Size + i);
            }
        }

        /// <summary>Dikdörtgene değen bütün karelerin engelleri ve yükseklik farkı.</summary>
        public GroundFlag Look(double minX, double minY, double maxX, double maxY, out double rise)
        {
            const double edge = 1e-6; // Kenarı paylaşan kare sayılmaz
            int x0 = (int)Math.Floor(minX + edge), x1 = (int)Math.Floor(maxX - edge);
            int y0 = (int)Math.Floor(minY + edge), y1 = (int)Math.Floor(maxY - edge);
            rise = 0;
            if (x0 < 0 || y0 < 0 || x1 >= Size || y1 >= Size) return GroundFlag.Closed;
            int flags = 0;
            float low = float.MaxValue, high = float.MinValue;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int index = y * Size + x;
                flags |= _flags[index];
                low = Math.Min(low, _heights[index]);
                high = Math.Max(high, _heights[index]);
            }
            rise = high - low;
            return (GroundFlag)flags;
        }
    }
}
