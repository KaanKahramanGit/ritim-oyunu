using System;

namespace RitimOyunu.Game.Sim
{
    /// <summary>Y ekseni "yukarı"dır (Unity'de dünya Z'si).</summary>
    public enum Direction { Up, Right, Down, Left }

    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Neighbour(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new Cell(X, Y + 1);
                case Direction.Right: return new Cell(X + 1, Y);
                case Direction.Down: return new Cell(X, Y - 1);
                default: return new Cell(X - 1, Y);
            }
        }

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => unchecked(X * 397 ^ Y);
        public override string ToString() => $"({X}, {Y})";
    }

    /// <summary>Hücreler arasındaki her nokta. Hücrenin ortası tam sayıdır, kenarı yarım.</summary>
    public readonly struct GridPoint
    {
        public readonly double X;
        public readonly double Y;

        public GridPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public GridPoint(Cell cell) : this(cell.X, cell.Y) { }

        public double DistanceTo(GridPoint other) =>
            Math.Sqrt((X - other.X) * (X - other.X) + (Y - other.Y) * (Y - other.Y));

        public static GridPoint Lerp(GridPoint a, GridPoint b, double t) =>
            new GridPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }

    /// <summary>Hangi hücrelere girilemeyeceğini bilir. Haritanın dışı kapalıdır.</summary>
    public sealed class GridMap
    {
        private readonly bool[] _blocked;

        public int Width { get; }
        public int Height { get; }

        public GridMap(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            _blocked = new bool[width * height];
        }

        public bool Contains(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;
        public bool IsBlocked(Cell cell) => !Contains(cell) || _blocked[cell.Y * Width + cell.X];

        public void Block(Cell cell)
        {
            if (!Contains(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            _blocked[cell.Y * Width + cell.X] = true;
        }

        public void Unblock(Cell cell)
        {
            if (!Contains(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            _blocked[cell.Y * Width + cell.X] = false;
        }
    }
}
