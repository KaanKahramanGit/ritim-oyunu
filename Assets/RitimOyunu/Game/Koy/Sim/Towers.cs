using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Kulelerin ateş edebileceği bir canavar; yeri harita birimindedir.</summary>
    public readonly struct TowerTarget
    {
        public readonly int Id;
        public readonly double X, Y;

        public TowerTarget(int id, double x, double y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    /// <summary>Havadaki ok ya da taş.</summary>
    public sealed class TowerShot
    {
        public int Target { get; internal set; }
        public BuildingKind Tower { get; internal set; }
        public double FromX { get; internal set; }
        public double FromY { get; internal set; }
        /// <summary>Düşeceği yer. Okunki hedefiyle birlikte kayar, taşınki atılırken bellidir.</summary>
        public double ToX { get; internal set; }
        public double ToY { get; internal set; }
        public long StartTick { get; internal set; }
        public long EndTick { get; internal set; }
        public double Damage { get; internal set; }
        public double Radius { get; internal set; }

        /// <summary>Yolun ne kadarı bitti, 0-1.</summary>
        public double Progress(double tick) => Math.Max(0, Math.Min(1, (tick - StartTick) / (EndTick - StartTick)));
    }

    /// <summary>
    /// Köyün kuleleri. Hedefleri harita söyler, kule en yakındakine ateş eder; değen mermileri harita yaratıklara uygular.
    /// Kuşatma altında da çalışır.
    /// </summary>
    public sealed class Towers
    {
        private readonly Village _village;
        private readonly Dictionary<int, long> _ready = new Dictionary<int, long>();
        private readonly List<TowerShot> _shots = new List<TowerShot>(), _landed = new List<TowerShot>();
        private long _tick;

        public IReadOnlyList<TowerShot> Flying => _shots;
        /// <summary>Son tikte yerine varanlar.</summary>
        public IReadOnlyList<TowerShot> Landed => _landed;
        public long Tick => _tick;

        internal Towers(Village village) => _village = village;

        internal void Step(IReadOnlyList<TowerTarget> targets)
        {
            _tick++;
            _landed.Clear();
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                TowerShot shot = _shots[i];
                if (shot.Radius <= 0)
                    foreach (TowerTarget t in targets)
                        if (t.Id == shot.Target) { shot.ToX = t.X; shot.ToY = t.Y; }
                if (_tick < shot.EndTick) continue;
                _landed.Add(shot);
                _shots.RemoveAt(i);
            }
            if (targets.Count == 0) return;
            foreach (TownBuilding building in _village.Town.Buildings)
            {
                TowerSpec spec = _village.Town.Settings.Buildings.FindTower(building.Kind);
                if (spec == null || _ready.TryGetValue(building.Id, out long ready) && _tick < ready) continue;
                GridPoint at = _village.MiddleOf(building);
                TowerTarget? best = null;
                double near = spec.Range;
                foreach (TowerTarget t in targets)
                {
                    double d = at.DistanceTo(new GridPoint(t.X, t.Y));
                    if (d < spec.MinRange || d > near) continue;
                    near = d;
                    best = t;
                }
                if (best == null) continue;
                _ready[building.Id] = _tick + Ticks(spec.Seconds[building.Level - 1]);
                _shots.Add(new TowerShot
                {
                    Target = best.Value.Id, Tower = building.Kind, FromX = at.X, FromY = at.Y, ToX = best.Value.X, ToY = best.Value.Y,
                    StartTick = _tick, EndTick = _tick + Math.Max(1, Ticks(near / spec.Speed)), Damage = spec.Damage, Radius = spec.Radius
                });
            }
        }

        private static long Ticks(double seconds) => (long)Math.Round(seconds * WorldClock.TicksPerSecond);
    }
}
