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

        private const int SolveSteps = 8;

        private readonly World _world;
        private readonly Func<Cell, bool> _solid;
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
            _solid = cell => !_world.CanWalk(Unit, cell);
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

        private bool Overlaps(double x, double y) => CellBody.FindDeepest(x, y, Radius, _solid, out _, out _) > 0;

        /// <summary>Dışarı iter; hâlâ çakışıyorsa false.</summary>
        private bool PushOut(ref double x, ref double y)
        {
            for (int i = 0; i < SolveSteps; i++)
            {
                if (CellBody.FindDeepest(x, y, Radius, _solid, out double pushX, out double pushY) <= 0) return true;
                x += pushX;
                y += pushY;
            }
            return !Overlaps(x, y);
        }

        private void Occupy()
        {
            CellBody.GetTouched(Position.X, Position.Y, Radius, _next);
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
