using System;
using System.Collections.Generic;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    /// <summary>Testlerin ortak kurulumu. Zamanlar "vuruş n + ms" olarak verilir.</summary>
    internal sealed class MoveTestRig
    {
        public readonly BeatClock Clock;
        public readonly GridMap Map;
        public readonly GridMoveSim Sim;
        public readonly MoveView View;
        public readonly List<MoveStep> Started = new List<MoveStep>();
        public readonly List<MoveStep> Decided = new List<MoveStep>();
        public readonly List<PressRecord> Resolved = new List<PressRecord>();

        public MoveTestRig(GridMap map = null, Cell? start = null, BeatClock clock = null)
        {
            Clock = clock ?? new BeatClock(150);
            Map = map ?? new GridMap(41, 41);
            Sim = new GridMoveSim(Clock, Map, new MoveSettings(), start ?? new Cell(20, 20), 0.1);
            View = new MoveView(Sim);
            Sim.StepStarted += Started.Add;
            Sim.StepDecided += Decided.Add;
            Sim.PressResolved += Resolved.Add;
        }

        public double At(long beat, double ms) => Clock.TimeOfBeat(beat) + ms / 1000;
        public void Down(Direction d, long beat, double ms) => Sim.Press(d, At(beat, ms));
        public void Up(Direction d, long beat, double ms) => Sim.Release(d, At(beat, ms));
        public void Tap(Direction d, long beat, double ms, double heldMs)
        {
            Down(d, beat, ms);
            Up(d, beat, ms + heldMs);
        }
        public void Run(long beat, double ms = 0) => Sim.AdvanceTo(At(beat, ms));

        /// <summary>Sonuçların bire bir (yuvarlamasız) karşılaştırılabilir dökümü.</summary>
        public string Trace()
        {
            var lines = new List<string>();
            foreach (MoveStep s in Started) lines.Add("B " + Line(s));
            foreach (MoveStep s in Decided) lines.Add("K " + Line(s));
            foreach (PressRecord p in Resolved)
                lines.Add($"S {p.Direction} {p.Time:R} {p.Class} {p.ResolvedAt:R} {p.Blocked} {p.Judgement.Cycle}");
            return string.Join("\n", lines) + $"\n{Sim.Cell} {Sim.Facing}";
        }

        private static string Line(MoveStep s) =>
            $"{s.Cycle} {s.Direction} {s.From} {s.To} {s.Start:R} {s.Land:R} {s.FromHold}";
    }

    internal readonly struct Key
    {
        public readonly double Time;
        public readonly Direction Direction;
        public readonly int Kind; // 0 bas, 1 bırak, 2 hepsini iptal et

        public Key(double time, Direction direction, int kind)
        {
            Time = time;
            Direction = direction;
            Kind = kind;
        }

        public void Send(GridMoveSim sim)
        {
            if (Kind == 0) sim.Press(Direction, Time);
            else if (Kind == 1) sim.Release(Direction, Time);
            else sim.CancelAll(Time);
        }
    }

    internal static class Keys
    {
        /// <summary>Rastgele, ama her tuş için tutarlı (bas-bırak-bas) olay dizisi.</summary>
        public static List<Key> Random(Random random, double from, double to)
        {
            var keys = new List<Key>();
            var down = new bool[4];
            double time = from;
            while (true)
            {
                // Kimi kısa aralıklı (tuş ezme), kimi uzun (tutma); bazen aynı anda iki olay.
                double roll = random.NextDouble();
                time += roll < 0.05 ? 0 : roll < 0.5 ? random.NextDouble() * 0.12 : random.NextDouble() * 0.7;
                if (time >= to) return keys;
                if (random.NextDouble() < 0.02)
                {
                    keys.Add(new Key(time, default, 2));
                    Array.Clear(down, 0, 4);
                    continue;
                }
                int d = random.Next(4);
                keys.Add(new Key(time, (Direction)d, down[d] ? 1 : 0));
                down[d] = !down[d];
            }
        }
    }
}
