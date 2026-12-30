using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    /// <summary>Hareket kuralları tempo değişirken de aynı kalmalı.</summary>
    [TestFixture]
    public class MoveTempoTests
    {
        // Geçiş vuruşu 12: ani ve kademeli, yavaşlama ve hızlanma.
        [TestCase(80.0, 160.0, 0)]
        [TestCase(160.0, 80.0, 0)]
        [TestCase(100.0, 150.0, 4)]
        [TestCase(150.0, 100.0, 4)]
        public void PressesAroundChangeAreClassifiedByRealBeats(double from, double to, int ramp)
        {
            var map = new TempoMap(from);
            map.AddChange(12, to, ramp);
            var clock = new BeatClock(map);
            for (long beat = 10; beat <= 18; beat++)
            {
                double begin = clock.TimeOfBeat(beat - 1) + 0.0805, end = clock.TimeOfBeat(beat) + 0.080;
                for (double time = begin; time < end; time += 0.001)
                {
                    var rig = new MoveTestRig(clock: clock);
                    rig.Sim.Press(Direction.Right, time);
                    rig.Sim.Release(Direction.Right, time + 0.030);
                    rig.Run(25);
                    bool onBeat = time >= clock.TimeOfBeat(beat) - 0.080;
                    Assert.AreEqual(onBeat ? PressClass.Correct : PressClass.Wrong, rig.Resolved[0].Class);
                    Assert.AreEqual(beat, rig.Resolved[0].Judgement.Cycle);
                    Assert.AreEqual(1, rig.Decided.Count);
                    Assert.AreEqual(beat, rig.Decided[0].Cycle);
                    Assert.AreEqual(21, rig.Sim.Cell.X);
                }
            }
        }

        [TestCase(80.0, 160.0, 0)]
        [TestCase(160.0, 80.0, 0)]
        [TestCase(80.0, 160.0, 4)]
        [TestCase(160.0, 80.0, 4)]
        public void OnBeatPressEveryBeatAcrossChange(double from, double to, int ramp)
        {
            var random = new Random(1);
            var map = new TempoMap(from);
            map.AddChange(20, to, ramp);
            var rig = new MoveTestRig(new GridMap(100, 1), new Cell(0, 0), new BeatClock(map));
            for (long beat = 5; beat < 45; beat++) rig.Tap(Direction.Right, beat, random.NextDouble() * 160 - 80, 40);
            rig.Run(50);
            Assert.AreEqual(40, rig.Sim.Stats.Correct);
            Assert.AreEqual(40, rig.Sim.Cell.X);
        }

        /// <summary>Oyundaki gibi: tempo çalarken yazılır, kurallar gecikme ayarlı zamanla kare kare ilerler.</summary>
        private static MoveTestRig PlayLive(double fps, double heardOffset, List<Key> keys, double seconds, GridMap grid, Cell start)
        {
            var random = new Random(9);
            var map = new TempoMap(120);
            var director = new TempoDirector(map);
            var rig = new MoveTestRig(grid, start, new BeatClock(map));
            director.SetVariable(true, 0);
            int next = 0;
            bool selected = false;
            for (double song = 0; song < seconds + 1; song += (0.7 + 0.6 * random.NextDouble()) / fps)
            {
                director.Update(song);
                if (!selected && song > seconds / 2)
                {
                    selected = true;
                    director.SelectBpm(140);
                }
                double now = Math.Max(rig.Sim.Time, Math.Min(song - heardOffset, seconds + 0.5)); // Herkes aynı anda biter
                while (next < keys.Count && keys[next].Time <= now) keys[next++].Send(rig.Sim);
                rig.Sim.AdvanceTo(now);
            }
            rig.Sim.AdvanceTo(seconds + 0.5);
            Assert.AreEqual(0, rig.Sim.LateEventCount);
            return rig;
        }

        [TestCase(30.0, 0.0)]
        [TestCase(60.0, 0.3)]
        [TestCase(144.0, -0.2)]
        public void HoldingTenMinutesOfVariableTempoIsOneStepPerBeat(double fps, double heardOffset)
        {
            var keys = new List<Key> { new Key(1.0, Direction.Right, 0) }; // 2. vuruş, tam vuruşta
            MoveTestRig rig = PlayLive(fps, heardOffset, keys, 600, new GridMap(2000, 1), new Cell(0, 0));
            double worst = 0;
            for (int i = 0; i < rig.Decided.Count; i++)
            {
                MoveStep step = rig.Decided[i];
                Assert.AreEqual(2 + i, step.Cycle); // Ne eksik ne çift
                Assert.IsFalse(step.Blocked);
                if (i > 0) worst = Math.Max(worst, Math.Abs(step.Land - rig.Clock.TimeOfBeat(step.Cycle)));
            }
            TestContext.WriteLine($"{fps} fps, gecikme {heardOffset * 1000} ms: {rig.Decided.Count} vuruşta {rig.Sim.Cell.X} adım, " +
                $"varış vuruştan en çok {worst * 1000:F6} ms uzakta");
            Assert.IsTrue(rig.Decided.Count > 1100);
            Assert.AreEqual(rig.Decided.Count, rig.Sim.Cell.X);
            Assert.LessOrEqual(worst, 1e-9);
        }

        [Test]
        public void LiveTempoChangesAreFrameRateIndependent()
        {
            const double seconds = 120;
            int steps = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                List<Key> keys = Keys.Random(new Random(seed), 0.2, seconds);
                var grid = new GridMap(41, 41);
                var start = new Cell(20, 20);
                MoveTestRig reference = PlayLive(1000, 0, keys, seconds, grid, start);
                foreach (double fps in new[] { 30.0, 60.0, 144.0 })
                foreach (double heard in new[] { -0.2, 0.0, 0.3 })
                    Assert.AreEqual(reference.Trace(), PlayLive(fps, heard, keys, seconds, grid, start).Trace());

                // Baştan bilinen tempo haritası da aynı sonucu verir: geç yazma hiçbir kararı etkilemez.
                var offline = new MoveTestRig(grid, start, reference.Clock);
                foreach (Key key in keys) key.Send(offline.Sim);
                offline.Sim.AdvanceTo(seconds + 0.5);
                Assert.AreEqual(reference.Trace(), offline.Trace());
                steps += reference.Decided.Count;
            }
            TestContext.WriteLine($"30 dizi, 9 kare hızı/gecikme bileşimi, {steps} adım: hepsi bire bir aynı");
        }

        [Test]
        public void SettingsMustFitFastestTempo()
        {
            var clock = new BeatClock(new TempoMap(80));
            new MoveSettings().Validate(clock);
            // 390 ms: 150'de sığardı, 160'ta (375 ms) sığmaz; şu anki tempo 80 olsa da reddedilir.
            var tooLong = new MoveSettings(window: 0.130);
            tooLong.Validate(new BeatClock(150));
            Assert.Throws<ArgumentException>(() => tooLong.Validate(clock));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BeatJudge(clock, 0.190));
        }

        [Test]
        public void CorrectRateIsSplitByTempo()
        {
            var map = new TempoMap(100);
            map.AddChange(12, 150, 4);
            var clock = new BeatClock(map);
            var session = new MoveSession(clock, new GridMap(100, 1), new MoveSettings(), new Cell(0, 0), 0.1);
            // Vuruş 12 değişim anıdır ama ona 100 BPM'lik aralıktan girilir.
            var presses = new[] { (10L, 0.0), (11L, -0.2), (12L, 0.0), (20L, 0.0), (21L, 0.0), (22L, -0.15) };
            foreach ((long beat, double offset) in presses)
            {
                double time = clock.TimeOfBeat(beat) + offset;
                session.Sim.Press(Direction.Right, time);
                session.Sim.Release(Direction.Right, time + 0.03);
            }
            session.AdvanceTo(clock.TimeOfBeat(30));
            Assert.AreEqual(2, session.TempoStats.Rows.Count);
            Assert.AreEqual(100, session.TempoStats.Rows[0].Bpm);
            Assert.AreEqual(2, session.TempoStats.Rows[0].Correct);
            Assert.AreEqual(1, session.TempoStats.Rows[0].Wrong);
            Assert.AreEqual(150, session.TempoStats.Rows[1].Bpm);
            Assert.AreEqual(2.0 / 3, session.TempoStats.Rows[1].CorrectRate, 1e-9);
        }
    }
}
