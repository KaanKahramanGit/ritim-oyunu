using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Sim
{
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

    /// <summary>
    /// Karakterin ekrandaki konumu. Kuralları etkilemez; hareket basışla hemen başlar, kesinleşmeyi beklemez.
    ///
    /// Yeni adım, önceki görsel bitmeden gelebilir. O zaman kalan yol ile yeni hücre, yeni adımın süresi içinde
    /// art arda oynatılır: konum sıçramaz, çapraz gitmez ve son basışın hücresine varış hiç gecikmez.
    /// </summary>
    public sealed class MoveView
    {
        private List<GridPoint> _path = new List<GridPoint>();
        private double _length;
        private double _start, _end;

        public Direction Facing { get; private set; }

        public MoveView(GridMoveSim sim)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));
            _path.Add(new GridPoint(sim.Cell));
            _start = _end = sim.Time;
            Facing = sim.Facing;
            sim.StepStarted += OnStepStarted;
        }

        /// <summary>Verilen andaki konum. Son başlayan adımdan önceki bir an için o adımın çıkış noktasıdır.</summary>
        public GridPoint PositionAt(double time) => Locate(time, out _);

        /// <summary>Verilen anda görsel hareket bitmiş, karakter hücresinde duruyor mu?</summary>
        public bool IsIdleAt(double time) => time >= _end;

        /// <param name="next">Yolda sıradaki köşenin numarası; yol bittiyse nokta sayısı.</param>
        private GridPoint Locate(double time, out int next)
        {
            next = _path.Count;
            if (time >= _end) return _path[_path.Count - 1];
            double remaining = _length * Math.Max(0, time - _start) / (_end - _start);
            for (next = 1; next < _path.Count; next++)
            {
                double segment = _path[next - 1].DistanceTo(_path[next]);
                if (remaining < segment) return GridPoint.Lerp(_path[next - 1], _path[next], remaining / segment);
                remaining -= segment;
            }
            return _path[_path.Count - 1];
        }

        private void OnStepStarted(MoveStep step)
        {
            Facing = step.Direction;
            if (step.Blocked) return; // Süren bir görsel varsa bozulmaz

            var path = new List<GridPoint> { Locate(step.Start, out int next) };
            // Son nokta atlanır: o zaten yeni adımın çıkış hücresidir.
            for (; next < _path.Count - 1; next++) path.Add(_path[next]);
            path.Add(new GridPoint(step.From));
            path.Add(new GridPoint(step.To));

            _path = path;
            _length = 0;
            for (int i = 1; i < path.Count; i++) _length += path[i - 1].DistanceTo(path[i]);
            _start = step.Start;
            _end = step.Land;
        }
    }
}
