using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Izgaraya bağlı olmadan, her yöne yürüyen birim. Gövdesi dairedir; giremeyeceği hücreye çarpınca kenarı boyunca
    /// kayar. Nereye girilebileceğini World söyler.
    ///
    /// Gövdenin değdiği bütün hücreler World'de bu birime ayrılır. Bu yüzden üstüne ya da ayağının ucuna bina konamaz
    /// ve birim binanın içinde kalamaz. Yine de bir engelle çakışırsa en yakın açık kenardan dışarı itilir.
    /// </summary>
    public sealed class Walker
    {
        /// <summary>Gövdenin yarıçapı, hücre.</summary>
        public const double Radius = 0.3;

        private const double TouchTolerance = 1e-6; // Kenara yaslanmak, yandaki hücreye değmek sayılmaz
        private const double SolveTolerance = 1e-9;
        private const int SolveSteps = 8;

        private readonly World _world;
        private readonly double _step;
        private readonly List<Cell> _touched = new List<Cell>(); // İlki merkezin hücresi
        private readonly List<Cell> _next = new List<Cell>();
        private GridPoint _previous;

        public int Unit { get; }
        public GridPoint Position { get; private set; }
        /// <summary>Son yürüyüş yönü, birim vektör. Başta aşağı bakar.</summary>
        public GridPoint Facing { get; private set; } = new GridPoint(0, -1);

        /// <param name="speed">Saniyede hücre.</param>
        public Walker(World world, Cell start, double speed)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _step = speed / WorldClock.TicksPerSecond;
            // Bir tikte gövdesinden uzağa gidemezse engelin içinden geçemez.
            if (!(speed > 0) || _step >= Radius) throw new ArgumentOutOfRangeException(nameof(speed));
            Unit = world.AddUnit(start);
            _touched.Add(start);
            Position = _previous = new GridPoint(start);
        }

        /// <summary>Çizilecek konum. blend: WorldClock.Blend.</summary>
        public GridPoint PositionAt(double blend) => GridPoint.Lerp(_previous, Position, blend);

        /// <summary>Bir tik yürür. Yönün boyu 1'i aşarsa kısaltılır; çapraz yürüyüş hızlı olmaz.</summary>
        public void Tick(double directionX, double directionY)
        {
            _previous = Position;
            double x = Position.X, y = Position.Y;
            double length = Math.Sqrt(directionX * directionX + directionY * directionY);
            if (length > 1e-6 && !double.IsInfinity(length)) // NaN da buradan geçemez
            {
                Facing = new GridPoint(directionX / length, directionY / length);
                double distance = _step * Math.Min(1, length);
                x += Facing.X * distance;
                y += Facing.Y * distance;
            }
            // Sığmadığı köşede yerinde kalır; ama zaten bir engelle çakışıyorsa çıkmasına izin verilir.
            if (!PushOut(ref x, ref y) && !Overlaps(Position.X, Position.Y)) return;
            Position = new GridPoint(x, y);
            Occupy();
        }

        private static int Nearest(double value) => (int)Math.Floor(value + 0.5);

        private bool Overlaps(double x, double y) => FindDeepest(x, y, out _, out _);

        /// <summary>Dışarı iter; hâlâ çakışıyorsa false.</summary>
        private bool PushOut(ref double x, ref double y)
        {
            for (int i = 0; i < SolveSteps; i++)
            {
                if (!FindDeepest(x, y, out double pushX, out double pushY)) return true;
                x += pushX;
                y += pushY;
            }
            return !Overlaps(x, y);
        }

        /// <summary>En çok girilen engel ve ondan kurtaran itme. Çakışma yoksa false.</summary>
        private bool FindDeepest(double x, double y, out double pushX, out double pushY)
        {
            pushX = pushY = 0;
            double deepest = SolveTolerance;
            int centreX = Nearest(x), centreY = Nearest(y);
            for (int cellY = centreY - 1; cellY <= centreY + 1; cellY++)
            for (int cellX = centreX - 1; cellX <= centreX + 1; cellX++)
            {
                double depth = Depth(x, y, cellX, cellY, out double awayX, out double awayY);
                if (depth <= deepest || _world.CanWalk(Unit, new Cell(cellX, cellY))) continue;
                deepest = depth;
                if (awayX == 0 && awayY == 0) ExitSide(x, y, cellX, cellY, out awayX, out awayY, out depth);
                pushX = awayX * depth;
                pushY = awayY * depth;
            }
            return deepest > SolveTolerance;
        }

        /// <summary>Gövde hücreye ne kadar giriyor? away: hücreden uzağa birim vektör, merkez hücrenin içindeyse sıfır.</summary>
        private static double Depth(double x, double y, int cellX, int cellY, out double awayX, out double awayY)
        {
            awayX = x - Math.Max(cellX - 0.5, Math.Min(cellX + 0.5, x));
            awayY = y - Math.Max(cellY - 0.5, Math.Min(cellY + 0.5, y));
            double distance = Math.Sqrt(awayX * awayX + awayY * awayY);
            if (distance > 0)
            {
                awayX /= distance;
                awayY /= distance;
            }
            return Radius - distance;
        }

        /// <summary>Merkez engelin içindeyken: en yakın kenar, açık bir hücreye çıkanlar önce.</summary>
        private void ExitSide(double x, double y, int cellX, int cellY, out double awayX, out double awayY, out double depth)
        {
            awayX = awayY = depth = 0;
            double best = double.PositiveInfinity;
            var cell = new Cell(cellX, cellY);
            for (int d = 0; d < 4; d++)
            {
                Cell next = cell.Neighbour((Direction)d);
                int sideX = next.X - cellX, sideY = next.Y - cellY;
                double exit = 0.5 + Radius - (x - cellX) * sideX - (y - cellY) * sideY;
                double cost = _world.CanWalk(Unit, next) ? exit : exit + 10;
                if (cost >= best) continue;
                best = cost;
                awayX = sideX;
                awayY = sideY;
                depth = exit;
            }
        }

        private void Occupy()
        {
            int centreX = Nearest(Position.X), centreY = Nearest(Position.Y);
            _next.Clear();
            _next.Add(new Cell(centreX, centreY));
            for (int cellY = centreY - 1; cellY <= centreY + 1; cellY++)
            for (int cellX = centreX - 1; cellX <= centreX + 1; cellX++)
                if ((cellX != centreX || cellY != centreY) &&
                    Depth(Position.X, Position.Y, cellX, cellY, out _, out _) > TouchTolerance)
                    _next.Add(new Cell(cellX, cellY));
            if (Same(_next, _touched)) return;

            _world.CancelReservations(Unit);
            if (!_world.CellOf(Unit).Equals(_next[0]) && _world.TryReserve(Unit, _next[0])) _world.CommitMove(Unit);
            for (int i = 1; i < _next.Count; i++) _world.TryReserve(Unit, _next[i]);
            _touched.Clear();
            _touched.AddRange(_next);
        }

        private static bool Same(List<Cell> a, List<Cell> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!a[i].Equals(b[i])) return false;
            return true;
        }
    }
}
