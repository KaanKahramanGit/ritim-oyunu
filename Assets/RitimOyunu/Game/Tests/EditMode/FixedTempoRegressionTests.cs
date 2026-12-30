using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    /// <summary>
    /// Sabit 150 BPM'de davranış, değişken tempo eklenmeden önceki kodla (6612384) bit bit aynı kalmalı.
    /// Beklenen özetler o eski kodla üretildi; kural bilerek değişirse yeniden üretilmelidir.
    /// </summary>
    [TestFixture]
    public class FixedTempoRegressionTests
    {
        private ulong _hash;

        private void Add(long value)
        {
            for (int i = 0; i < 64; i += 8) _hash = unchecked((_hash ^ (byte)(value >> i)) * 1099511628211UL);
        }

        private void Add(double value) => Add(BitConverter.DoubleToInt64Bits(value));

        private void Add(MoveStep s)
        {
            Add(s.Cycle); Add((long)s.Direction); Add(s.To.X); Add(s.To.Y); Add(s.Start); Add(s.Land); Add(s.FromHold ? 1L : 0L);
        }

        [Test]
        public void MovementIsIdenticalToFixedTempoVersion()
        {
            _hash = 14695981039346656037UL;
            for (int seed = 0; seed < 100; seed++)
            {
                var random = new Random(seed);
                var rig = new MoveTestRig();
                List<Key> keys = Keys.Random(random, 0.2, 60);
                foreach (Key key in keys) key.Send(rig.Sim);
                rig.Sim.AdvanceTo(62);
                foreach (MoveStep step in rig.Started) Add(step);
                foreach (MoveStep step in rig.Decided) Add(step);
                foreach (PressRecord p in rig.Resolved)
                {
                    Add((long)p.Class); Add(p.ResolvedAt); Add(p.Judgement.Offset); Add(p.Judgement.Cycle);
                }
            }
            Assert.AreEqual("73021F2B6D45C2D0", _hash.ToString("X16"));
        }

        [Test]
        public void JudgementIsIdenticalToFixedTempoVersion()
        {
            _hash = 14695981039346656037UL;
            var clock = new BeatClock(150);
            var judge = new BeatJudge(clock);
            for (int i = -20000; i < 400000; i++)
            {
                double time = i * 0.0013;
                BeatJudgement j = judge.Judge(time);
                Add(j.NearestBeat); Add(j.Offset); Add(j.IsOnBeat ? 1L : 0L); Add(j.Cycle);
                Add(clock.BeatAt(time)); Add(clock.PhaseAt(time)); Add(clock.TimeOfBeat(i));
            }
            Assert.AreEqual("546E6C859B3818A4", _hash.ToString("X16"));
        }
    }
}
