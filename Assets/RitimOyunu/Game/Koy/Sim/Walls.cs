using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Surun bir hücrelik parçası ya da kapısı.</summary>
    public sealed class WallPiece
    {
        /// <summary>World'deki bina kimliği.</summary>
        public int Id { get; internal set; }
        public Cell Cell { get; internal set; }
        /// <summary>Kapıdan yalnız base'in sahibi ve takımı geçer.</summary>
        public bool IsGate { get; internal set; }
        public Durability Body { get; internal set; }
    }

    /// <summary>
    /// Base'in suru. Oyuncu parça parça çizer; parçanın canı base seviyesiyle büyür. Yıkılan parça kendiliğinden geri gelmez.
    /// Bedeli haritanın kuralları öder: burada yalnız yer ve can vardır.
    /// </summary>
    public sealed class Walls
    {
        private readonly World _world;
        private readonly BaseSettings _settings;
        private readonly Dictionary<int, WallPiece> _byId = new Dictionary<int, WallPiece>();
        private readonly List<WallPiece> _pieces = new List<WallPiece>();
        private int _level;

        public IReadOnlyList<WallPiece> Pieces => _pieces;

        internal Walls(World world, BaseSettings settings)
        {
            _world = world;
            _settings = settings;
        }

        public WallPiece At(Cell cell) => _byId.TryGetValue(_world.BuildingAt(cell), out WallPiece piece) ? piece : null;

        /// <summary>Boş hücreye sur ya da kapı; duran surun yerine de kapı (ve tersi) konabilir.</summary>
        public bool CanBuild(Cell cell, bool gate)
        {
            WallPiece old = At(cell);
            return old == null ? _world.CanBuild(cell) : old.IsGate != gate;
        }

        /// <summary>Duran surun kapıya çevrilmesi bedavadır.</summary>
        public int CostOf(Cell cell) => At(cell) == null ? _settings.WallWood : 0;

        /// <returns>Konan parça; yer uygun değilse null.</returns>
        internal WallPiece Build(Cell cell, bool gate)
        {
            if (!CanBuild(cell, gate)) return null;
            WallPiece piece = At(cell);
            if (piece == null)
            {
                piece = new WallPiece { Id = _world.TryBuild(cell), Cell = cell, IsGate = gate, Body = new Durability(_settings, HealthOf(gate)) };
                _byId.Add(piece.Id, piece);
                _pieces.Add(piece);
                return piece;
            }
            double share = piece.Body.Share; // Hasarlı suru kapıya çevirmek onu onarmaz
            piece.IsGate = gate;
            piece.Body = new Durability(_settings, HealthOf(gate));
            piece.Body.Hurt(piece.Body.Max * (1 - share));
            return piece;
        }

        /// <returns>Geri verilecek odun: sağlam parçanınki tam, hasarlınınki canı kadardır.</returns>
        internal int Demolish(Cell cell)
        {
            WallPiece piece = At(cell);
            if (piece == null) return 0;
            Remove(piece);
            return (int)(_settings.WallWood * piece.Body.Share + 1e-9);
        }

        /// <returns>Bu darbeyle yıkıldıysa true.</returns>
        public bool Hurt(WallPiece piece, double damage)
        {
            if (piece.Body.IsBroken) return false;
            piece.Body.Hurt(damage);
            if (!piece.Body.IsBroken) return false;
            Remove(piece);
            return true;
        }

        internal void SetLevel(int level)
        {
            _level = level;
            foreach (WallPiece piece in _pieces) piece.Body.Raise(HealthOf(piece.IsGate));
        }

        /// <summary>Misafir: parçalar oda sahibinden gelir.</summary>
        internal void Mirror(int level, IReadOnlyList<(int X, int Y, bool IsGate, float Health)> from)
        {
            _level = level;
            var keep = new HashSet<Cell>();
            foreach ((int x, int y, bool gate, float health) in from)
            {
                var cell = new Cell(x, y);
                keep.Add(cell);
                WallPiece piece = CanBuild(cell, gate) ? Build(cell, gate) : At(cell);
                piece?.Body.Mirror(HealthOf(piece.IsGate), health);
            }
            for (int i = _pieces.Count - 1; i >= 0; i--) if (!keep.Contains(_pieces[i].Cell)) Remove(_pieces[i]);
        }

        internal void Tick()
        {
            foreach (WallPiece piece in _pieces) piece.Body.Tick();
        }

        private double HealthOf(bool gate) => _settings.Levels[_level].WallHealth * (gate ? _settings.GateHealth : 1);

        private void Remove(WallPiece piece)
        {
            _world.RemoveBuilding(piece.Id);
            _byId.Remove(piece.Id);
            _pieces.Remove(piece);
        }

        /// <summary>Hızlı çekilen farenin atladığı hücreler: from hariç, to dahil. Komşular kenar paylaşır, surda çapraz delik kalmaz.</summary>
        public static void Line(Cell from, Cell to, List<Cell> into)
        {
            into.Clear();
            int x = from.X, y = from.Y, dx = Math.Abs(to.X - x), dy = Math.Abs(to.Y - y), sx = Math.Sign(to.X - x), sy = Math.Sign(to.Y - y);
            for (int i = 0, j = 0; i < dx || j < dy;)
            {
                if (j >= dy || i < dx && (2 * i + 1) * dy <= (2 * j + 1) * dx) { x += sx; i++; } else { y += sy; j++; }
                into.Add(new Cell(x, y));
            }
        }
    }
}
