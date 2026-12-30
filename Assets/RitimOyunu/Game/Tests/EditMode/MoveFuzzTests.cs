using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class MoveFuzzTests
    {
        private const double Seconds = 40;
        private const double End = Seconds + 5; // En uzun takılmadan sonra da herkes aynı anda bitirir
        // En uzun görsel yol 2 hücre (erken adım + borç adımı), süresi 80 ms.
        private const double MaxSpeed = 2 / 0.080;

        private static GridMap RandomMap(Random random)
        {
            var map = new GridMap(9, 9);
            for (int i = 0; i < 16; i++)
            {
                var cell = new Cell(random.Next(9), random.Next(9));
                if (!cell.Equals(new Cell(4, 4))) map.Block(cell);
            }
            return map;
        }

        private static MoveTestRig Play(int seed, Func<double> frameLength, bool checkView)
        {
            var random = new Random(seed);
            var rig = new MoveTestRig(RandomMap(random), new Cell(4, 4));
            List<Key> keys = Keys.Random(random, 0.2, Seconds);
            int next = 0;
            double previous = rig.Sim.Time;
            GridPoint position = rig.View.PositionAt(previous);
            for (double now = previous; now < Seconds + 1;)
            {
                now += frameLength();
                while (next < keys.Count && keys[next].Time <= now) keys[next++].Send(rig.Sim);
                rig.Sim.AdvanceTo(now);
                if (!checkView) continue;

                GridPoint moved = rig.View.PositionAt(now);
                Assert.LessOrEqual(moved.DistanceTo(position), MaxSpeed * (now - previous) + 1e-6);
                // Hiç çapraz değil: en az bir eksen hep tam hücrede.
                double offX = Math.Abs(moved.X - Math.Round(moved.X)), offY = Math.Abs(moved.Y - Math.Round(moved.Y));
                Assert.LessOrEqual(Math.Min(offX, offY), 1e-9);
                Assert.IsFalse(rig.Map.IsBlocked(new Cell((int)Math.Floor(moved.X + 1e-9), (int)Math.Floor(moved.Y + 1e-9))));
                Assert.IsFalse(rig.Map.IsBlocked(new Cell((int)Math.Ceiling(moved.X - 1e-9), (int)Math.Ceiling(moved.Y - 1e-9))));
                // Görsel, kesin hücrenin en çok iki adım önünde ya da arkasındadır (erken adım + borç adımı).
                Assert.LessOrEqual(moved.DistanceTo(new GridPoint(rig.Sim.Cell)), 2 + 1e-9);
                position = moved;
                previous = now;
            }
            rig.Sim.AdvanceTo(End);
            Assert.AreEqual(0, rig.Sim.LateEventCount);
            return rig;
        }

        [Test]
        public void InvariantsHoldForRandomInput()
        {
            int steps = 0, presses = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                MoveTestRig rig = Play(seed, () => 0.001, true);
                Cell cell = new Cell(4, 4);
                long lastCycle = long.MinValue;
                foreach (MoveStep step in rig.Decided)
                {
                    Assert.IsTrue(step.Cycle >= lastCycle);
                    lastCycle = step.Cycle;
                    Assert.AreEqual(cell, step.From);
                    Assert.LessOrEqual(new GridPoint(step.From).DistanceTo(new GridPoint(step.To)), 1);
                    Assert.IsFalse(rig.Map.IsBlocked(step.To));
                    cell = step.To;
                    Assert.AreEqual(0.080, step.Land - step.Start, 1e-9);
                }
                AssertAtMostOneExtraStep(rig.Decided);
                var correct = new HashSet<long>();
                var offBeat = new HashSet<long>();
                foreach (PressRecord press in rig.Resolved)
                    if (press.Class != PressClass.Ignored && !press.Judgement.IsOnBeat) offBeat.Add(press.Judgement.Cycle);
                foreach (PressRecord press in rig.Resolved)
                {
                    if (press.Class == PressClass.Correct) Assert.IsTrue(correct.Add(press.Judgement.Cycle));
                    // Sonuç, karar anından en çok 20 ms sonra belli olur.
                    double decide = rig.Clock.TimeOfBeat(press.Judgement.Cycle) + 0.080;
                    Assert.LessOrEqual(press.ResolvedAt, decide + 0.020 + 1e-6);
                    // Pencere içi basış ya doğrudur ya da o vuruşta zaten doğru vardır
                    // Pencere dışı basış ancak aynı döngüde değerlendirilmiş bir başkası varsa yok sayılır
                    if (press.Class == PressClass.Ignored)
                        Assert.IsTrue((press.Judgement.IsOnBeat ? correct : offBeat).Contains(press.Judgement.Cycle));
                    if (press.Class != PressClass.Ignored)
                        Assert.AreEqual(press.Judgement.IsOnBeat, press.Class == PressClass.Correct);
                }
                steps += rig.Decided.Count;
                presses += rig.Resolved.Count;
            }
            TestContext.WriteLine($"300 dizi: {presses} basış, {steps} adım");
        }

        /// <summary>Birbirini izleyen HER N vuruşta en çok N+1 yer değiştirme.</summary>
        private static void AssertAtMostOneExtraStep(List<MoveStep> decided)
        {
            List<MoveStep> moves = decided.FindAll(step => !step.Blocked);
            for (int i = 0; i < moves.Count; i++)
            for (int j = i; j < moves.Count; j++)
                Assert.LessOrEqual(j - i + 1, moves[j].Cycle - moves[i].Cycle + 1 + 1);
        }

        [TestCase(30.0)]
        [TestCase(60.0)]
        [TestCase(144.0)]
        [TestCase(240.0)]
        public void FrameRateDoesNotChangeResult(double fps)
        {
            for (int seed = 0; seed < 100; seed++)
                Assert.AreEqual(Play(seed, () => 0.001, false).Trace(), Play(seed, () => 1 / fps, false).Trace());
        }

        [Test]
        public void HitchesDoNotChangeResult()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var random = new Random(1000 + seed);
                Func<double> frame = () =>
                    random.NextDouble() < 0.03 ? random.NextDouble() * 3 : 0.004 + random.NextDouble() * 0.03;
                Assert.AreEqual(Play(seed, () => 0.001, false).Trace(), Play(seed, frame, false).Trace());
            }
        }

        [Test]
        public void AdvancingExactlyToEventAndTimerInstantsChangesNothing()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                MoveTestRig reference = Play(seed, () => 0.001, false);

                // Önce tam olayın / iç zamanlayıcının anına ilerle, olayı SONRA ver.
                var random = new Random(seed);
                var rig = new MoveTestRig(RandomMap(random), new Cell(4, 4));
                foreach (Key key in Keys.Random(random, 0.2, Seconds))
                {
                    foreach (MoveStep step in reference.Started)
                        if (step.Start > rig.Sim.Time && step.Start < key.Time) rig.Sim.AdvanceTo(step.Start);
                    rig.Sim.AdvanceTo(key.Time);
                    key.Send(rig.Sim);
                }
                rig.Sim.AdvanceTo(End);
                Assert.AreEqual(reference.Trace(), rig.Trace());
            }
        }

        [Test]
        public void HeldKeySkipsABeatOnlyToPayDebt()
        {
            // Bir tuş döngünün başından kararına kadar basılıysa, borç yokken o döngünün mutlaka bir adımı vardır.
            // Borç, kesinleşen adımlardan simülasyondan bağımsız hesaplanır.
            int checkedBeats = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                MoveTestRig rig = Play(seed, () => 0.01, false);
                var random = new Random(seed);
                RandomMap(random);
                var attempts = new Dictionary<long, int>();
                var moves = new Dictionary<long, int>();
                foreach (MoveStep step in rig.Decided)
                {
                    attempts[step.Cycle] = attempts.TryGetValue(step.Cycle, out int a) ? a + 1 : 1;
                    if (!step.Blocked) moves[step.Cycle] = moves.TryGetValue(step.Cycle, out int m) ? m + 1 : 1;
                }
                var inDebt = new HashSet<long>();
                int credit = 1;
                for (long n = 0; n < 200; n++)
                {
                    if (credit < 1) inDebt.Add(n);
                    credit = Math.Min(1, credit - (moves.TryGetValue(n, out int m) ? m : 0) + 1);
                }

                var downAt = new double[4];
                for (int i = 0; i < 4; i++) downAt[i] = double.NaN;
                foreach (Key key in Keys.Random(random, 0.2, Seconds))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (key.Kind == 1 && i != (int)key.Direction || key.Kind == 0) continue;
                        if (double.IsNaN(downAt[i])) continue;
                        for (long n = 1; rig.At(n, 80) < key.Time; n++)
                        {
                            if (rig.At(n, -320) <= downAt[i] || inDebt.Contains(n)) continue;
                            Assert.IsTrue(attempts.ContainsKey(n));
                            checkedBeats++;
                        }
                        downAt[i] = double.NaN;
                    }
                    if (key.Kind == 0) downAt[(int)key.Direction] = key.Time;
                }
            }
            Assert.IsTrue(checkedBeats > 1000);
        }

        // Seri basış: saniyede 4, 6, 10; tek yön ve dönüşümlü iki yön.
        [TestCase(4.0, false)]
        [TestCase(4.0, true)]
        [TestCase(6.0, false)]
        [TestCase(6.0, true)]
        [TestCase(10.0, false)]
        [TestCase(10.0, true)]
        public void FastTapping(double perSecond, bool alternate)
        {
            var random = new Random(7);
            var rig = new MoveTestRig(new GridMap(400, 400), new Cell(2, 2));
            var presses = new List<double>();
            for (double time = 1; time < 61; time += (0.85 + 0.3 * random.NextDouble()) / perSecond)
            {
                Direction direction = alternate && presses.Count % 2 == 1 ? Direction.Up : Direction.Right;
                rig.Sim.Press(direction, time);
                rig.Sim.Release(direction, time + 0.040);
                presses.Add(time);
            }
            rig.Sim.AdvanceTo(62);

            AssertAtMostOneExtraStep(rig.Decided);
            var beatsWithWindowPress = new HashSet<long>();
            foreach (PressRecord press in rig.Resolved)
                if (press.Judgement.IsOnBeat) beatsWithWindowPress.Add(press.Judgement.Cycle);
            // Penceresine basılan her vuruş doğru sayıldı; erken basışlar hiçbirini yakmadı.
            Assert.AreEqual(beatsWithWindowPress.Count, rig.Sim.Stats.Correct);
            MoveStats stats = rig.Sim.Stats;
            TestContext.WriteLine($"saniyede {perSecond}, dönüşümlü {alternate}: {presses.Count} basış, " +
                $"yok sayılan %{100.0 * stats.Ignored / presses.Count:F0}, doğru {stats.Correct}, adım {rig.Decided.Count}");
        }

        // Tuş ezmek cezasız kalmamalı: vuruşların en az %80'inde bir yanlış, hiçbirinde birden çok değil.
        [TestCase(6.0, 0.0)]
        [TestCase(6.0, 0.4)]
        [TestCase(10.0, 0.0)]
        [TestCase(10.0, 0.4)]
        public void MashingIsPunishedOnMostBeats(double perSecond, double jitter)
        {
            const int beats = 1500;
            double worst = 1;
            int correct = 0, wrong = 0;
            for (int phase = 0; phase < 10; phase++)
            {
                var random = new Random(phase);
                var rig = new MoveTestRig(new GridMap(2000, 2), new Cell(0, 0));
                double end = rig.At(beats + 2, 80);
                for (double time = rig.At(2, 80.1 + phase * 10); time < end;
                     time += (1 + jitter * (2 * random.NextDouble() - 1)) / perSecond)
                {
                    rig.Sim.Press(Direction.Right, time);
                    rig.Sim.Release(Direction.Right, time + 0.040);
                }
                rig.Run(beats + 5);

                var wrongCycles = new HashSet<long>();
                foreach (PressRecord press in rig.Resolved)
                    if (press.Class == PressClass.Wrong) Assert.IsTrue(wrongCycles.Add(press.Judgement.Cycle));
                worst = Math.Min(worst, (double)wrongCycles.Count / beats);
                correct += rig.Sim.Stats.Correct;
                wrong += rig.Sim.Stats.Wrong;
                AssertAtMostOneExtraStep(rig.Decided);
            }
            TestContext.WriteLine($"ezme saniyede {perSecond}, oynama ±%{jitter * 100:F0}: 1500 vuruşta ortalama " +
                $"{correct / 10} doğru, {wrong / 10} yanlış; yanlışlı vuruş en az %{worst * 100:F1}");
            Assert.GreaterOrEqual(worst, 0.80);
        }

        [Test]
        public void OnBeatAndWalkingPlayersNeverGetFalseWrong()
        {
            var random = new Random(5);
            var onBeat = new MoveTestRig(new GridMap(2000, 2), new Cell(0, 0));
            for (int beat = 2; beat < 1502; beat++) onBeat.Tap(Direction.Right, beat, random.NextDouble() * 160 - 80, 60);
            onBeat.Run(1505);
            Assert.AreEqual(1500, onBeat.Sim.Stats.Correct);
            Assert.AreEqual(0, onBeat.Sim.Stats.Wrong);

            // Rastgele anlarda yön değiştirip 180 ms'den uzun tutan yürüyüşçü; eski tuşu biraz geç bırakır.
            var walker = new MoveTestRig(new GridMap(2000, 2000), new Cell(1000, 1000));
            double time = 1;
            for (int i = 0; i < 1000; i++)
            {
                double next = time + 0.2 + random.NextDouble() * 1.5;
                walker.Sim.Press((Direction)(i % 4), time);
                if (i > 0) walker.Sim.Release((Direction)((i - 1) % 4), time + 0.015);
                time = next;
            }
            walker.Sim.AdvanceTo(time + 2);
            Assert.AreEqual(0, walker.Sim.Stats.Wrong);
            Assert.IsTrue(walker.Sim.Stats.Walk > 300);
        }

        /// <summary>Görseli 1 ms aralıkla izleyip basıştan harekete ve hücreye varışa geçen süreyi ölçer.</summary>
        [Test]
        public void ResponseIsImmediateAndArrivalIs80Ms()
        {
            double maxStart = 0, minArrive = double.MaxValue, maxArrive = 0;
            for (int ms = -319; ms <= 80; ms++)
            {
                var rig = new MoveTestRig();
                rig.Tap(Direction.Up, 10, ms, 30);
                double started = -1, arrived = -1;
                for (int after = 0; arrived < 0; after++)
                {
                    rig.Run(10, ms + after);
                    double moved = rig.View.PositionAt(rig.At(10, ms + after)).Y - 20;
                    if (started < 0 && moved > 1e-6) started = after;
                    if (moved >= 1 - 1e-6) arrived = after;
                }
                maxStart = Math.Max(maxStart, started);
                minArrive = Math.Min(minArrive, arrived);
                maxArrive = Math.Max(maxArrive, arrived);
            }
            TestContext.WriteLine($"harekete başlama en çok {maxStart} ms, varış {minArrive}-{maxArrive} ms (1 ms örnekleme)");
            Assert.LessOrEqual(maxStart, 1);
            Assert.AreEqual(80, minArrive, 1);
            Assert.AreEqual(80, maxArrive, 1);
        }
    }
}
