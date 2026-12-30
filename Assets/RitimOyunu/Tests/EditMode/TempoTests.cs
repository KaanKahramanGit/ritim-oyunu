using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Sim;

namespace RitimOyunu.Tests
{
    [TestFixture]
    public class TempoTests
    {
        private static TempoMap RandomMap(Random random, int changes)
        {
            var map = new TempoMap(80 + random.NextDouble() * 80);
            long beat = 0;
            for (int i = 0; i < changes; i++)
            {
                int ramp = random.Next(3) * 4;
                beat += 4 * (1 + random.Next(6));
                map.AddChange(beat, 80 + random.NextDouble() * 80, ramp);
                beat += ramp;
            }
            return map;
        }

        [Test]
        public void BeatsRoundTripAcrossChanges()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var clock = new BeatClock(RandomMap(new Random(seed), 40));
                for (long beat = -10; beat < clock.Map.LastChangeBeat + 50; beat++)
                {
                    double time = clock.TimeOfBeat(beat);
                    Assert.AreEqual(beat, clock.BeatAt(time));
                    Assert.AreEqual(0.0, clock.PhaseAt(time), 1e-9);
                    Assert.AreEqual(beat - 1, clock.BeatAt(time - 1e-6));
                    Assert.AreEqual(clock.PeriodAt(beat), clock.TimeOfBeat(beat + 1) - time, 1e-9);
                    Assert.AreEqual(0.5, clock.PhaseAt(time + clock.PeriodAt(beat) / 2), 1e-6);
                }
            }
        }

        [Test]
        public void ManyChangesDoNotAccumulateError()
        {
            // Her ölçüde değişen tempo, 20 000 vuruş (yaklaşık 3 saat); karşılaştırma 28 basamaklı toplamla.
            var random = new Random(1);
            var map = new TempoMap(120);
            for (long beat = 4; beat < 20000; beat += 4) map.AddChange(beat, 80 + random.Next(81));
            decimal exact = 0;
            double worst = 0;
            for (long beat = 0; beat < 20000; beat++)
            {
                worst = Math.Max(worst, Math.Abs((double)((decimal)map.TimeOfBeat(beat) - exact)));
                exact += 60m / (decimal)map.BpmAt(beat);
            }
            TestContext.WriteLine($"5000 tempo değişikliği, {map.TimeOfBeat(20000) / 3600:F1} saat: en büyük hata {worst * 1e6:F6} mikrosaniye");
            Assert.LessOrEqual(worst, 1e-6);
        }

        [Test]
        public void RampChangesEveryBeatAndArrivesOnTime()
        {
            var map = new TempoMap(100);
            map.AddChange(8, 150, 4);
            double[] expected = { 100, 110, 120, 130, 140, 150, 150 };
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], map.BpmAt(7 + i), 1e-9);
            Assert.AreEqual(8 * 0.6, map.TimeOfBeat(8), 1e-12); // Değişen vuruşun kendi zamanı aynı
        }

        [Test]
        public void StartedAndPastBeatsNeverChange()
        {
            var map = new TempoMap(120);
            map.AddChange(16, 140, 4);
            var before = new List<double>();
            for (long beat = -4; beat <= 24; beat++) before.Add(map.TimeOfBeat(beat));
            map.AddChange(24, 90);
            for (long beat = -4; beat <= 24; beat++) Assert.AreEqual(before[(int)beat + 4], map.TimeOfBeat(beat), 0.0);

            map.AddChange(24, 100); // Henüz başlamadı: yerine geçer
            Assert.AreEqual(100.0, map.BpmAt(24), 0.0);
            Assert.AreEqual(140.0, map.BpmAt(23), 0.0);

            map.LockUntil(map.TimeOfBeat(24));
            Assert.Throws<ArgumentException>(() => map.AddChange(24, 110)); // Başladı
            Assert.Throws<ArgumentException>(() => map.AddChange(20, 110)); // Geçmiş
            map.AddChange(28, 110);
        }

        [Test]
        public void InvalidChangesAreRejected()
        {
            var map = new TempoMap(120);
            Assert.Throws<ArgumentException>(() => map.AddChange(6, 130));   // Ölçü başı değil
            Assert.Throws<ArgumentException>(() => map.AddChange(0, 130));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.AddChange(4, 79.9));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.AddChange(4, 160.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.AddChange(4, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TempoMap(200));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TempoMap(120, 60, 160));
            Assert.AreEqual(120.0, map.LastBpm, 0.0);
        }

        [Test]
        public void EveryInstantBelongsToOneCycleAtAnyTempo()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var clock = new BeatClock(RandomMap(new Random(seed), 20));
                var judge = new BeatJudge(clock);
                double end = clock.TimeOfBeat(clock.Map.LastChangeBeat + 8);
                long previous = judge.Judge(0).Cycle;
                for (double time = 0; time < end; time += 0.0007)
                {
                    BeatJudgement j = judge.Judge(time);
                    Assert.IsTrue(j.Cycle == previous || j.Cycle == previous + 1);
                    Assert.IsTrue(time > clock.TimeOfBeat(j.Cycle - 1) + 0.080 && time <= clock.TimeOfBeat(j.Cycle) + 0.080 + 2e-6);
                    Assert.AreEqual(Math.Abs(time - clock.TimeOfBeat(j.NearestBeat)) <= 0.080 + 1e-6, j.IsOnBeat);
                    Assert.LessOrEqual(Math.Abs(j.Offset), Math.Abs(time - clock.TimeOfBeat(j.NearestBeat - 1)) + 2e-6);
                    Assert.LessOrEqual(Math.Abs(j.Offset), Math.Abs(time - clock.TimeOfBeat(j.NearestBeat + 1)));
                    previous = j.Cycle;
                }
            }
        }

        [Test]
        public void VariableModeFollowsPattern()
        {
            var map = new TempoMap(120);
            var director = new TempoDirector(map);
            director.SetVariable(true, 0);
            Assert.IsTrue(director.TryGetNextChange(0, out long left, out double next));
            Assert.AreEqual(36, left); // Kipe girilen ölçüden sonra 8 ölçü
            Assert.AreEqual(138.0, next, 1e-9);
            for (double now = 0; now < 80; now += 0.016) director.Update(now);

            double[] expected = { 120, 138, 120, 102, 120, 138 };
            for (int i = 0; i < expected.Length && map.TimeOfBeat(36 + 32 * i) < 80; i++)
            {
                Assert.AreEqual(expected[i], map.BpmAt(35 + 32 * i), 1e-9);
                Assert.IsTrue(map.BpmAt(36 + 32 * i) != expected[i]); // Geçiş tam burada başlar
            }

            // Kapatınca seçili tempoya döner ve orada kalır.
            director.SetVariable(false, 80);
            for (double now = 80; now < 120; now += 0.016) director.Update(now);
            Assert.AreEqual(120.0, map.LastBpm, 0.0);
            Assert.IsFalse(director.TryGetNextChange(120, out left, out next));
        }

        [Test]
        public void SelectionWaitsForNextBarAndLastChoiceWins()
        {
            var map = new TempoMap(120); // Ölçü 2 sn
            var director = new TempoDirector(map);
            director.Update(4.1);
            director.SelectBpm(150);
            director.Update(4.2);
            director.SelectBpm(100);
            for (double now = 4.2; now < 9; now += 0.016) director.Update(now);
            Assert.AreEqual(120.0, map.BpmAt(11), 0.0);
            Assert.AreEqual(100.0, map.BpmAt(12), 0.0); // 6. saniye

            // Ölçü başına 0,3 sn'den az kala seçilirse bir sonraki ölçüye kalır.
            double bar = map.TimeOfBeat(20);
            director.Update(bar - 0.2);
            director.SelectBpm(150);
            for (double now = bar - 0.2; now < bar + 4; now += 0.016) director.Update(now);
            Assert.AreEqual(100.0, map.BpmAt(20), 0.0);
            Assert.AreEqual(150.0, map.BpmAt(24), 0.0);
        }

        [Test]
        public void VariableModeIsClampedToSupportedRange()
        {
            foreach (double bpm in new double[] { 80, 90, 150, 160 })
            {
                var map = new TempoMap(bpm);
                var director = new TempoDirector(map);
                director.SetVariable(true, 0);
                for (double now = 0; now < 120; now += 0.016) director.Update(now); // Aralık dışı olsa hata verirdi
                for (long beat = 0; beat < map.LastChangeBeat; beat++)
                    Assert.IsTrue(map.BpmAt(beat) >= 80 && map.BpmAt(beat) <= 160);
            }
        }

        // Metronomun kurduğu her tık, 10 dakika boyunca sürekli değişen tempoda vuruşun kesin zamanında olmalı.
        [TestCase(48000, 60.0, false)]
        [TestCase(44100, 60.0, false)]
        [TestCase(48000, 30.0, true)]
        [TestCase(48000, 144.0, true)]
        public void MetronomeMatchesBeatsForTenMinutes(int sampleRate, double fps, bool hitches)
        {
            var random = new Random(3);
            var clock = new BeatClock(new TempoMap(120));
            var director = new TempoDirector(clock.Map);
            var clicks = new ClickScheduler(clock, 1, -0.2);
            var scheduled = new List<double>();
            director.SetVariable(true, 0);
            double nextChoice = 60;
            for (double now = -0.2; now < 600;)
            {
                director.Update(now);
                if (now > nextChoice) // Arada oyuncu da rastgele tempo seçer
                {
                    director.SelectBpm(100 + 10 * random.Next(6));
                    nextChoice = now + random.NextDouble() * 60;
                }
                while (clicks.TryTakeNext(now, out long beat, out double time))
                {
                    Assert.AreEqual(scheduled.Count, beat); // Ne atlanan ne çift tık
                    Assert.GreaterOrEqual(time, now + 0.05);
                    scheduled.Add(time);
                }
                now += hitches && random.NextDouble() < 0.01 ? 0.5 : (0.8 + 0.4 * random.NextDouble()) / fps;
            }

            // Karşılaştırma haritanın kendi zamanıyla değil, bağımsız hesaplanan kesin toplamla yapılır.
            decimal exact = 0;
            double worst = 0, slowest = 999, fastest = 0;
            for (int beat = 0; beat < scheduled.Count; beat++)
            {
                double sample = Math.Round(scheduled[beat] * sampleRate); // Ses sistemi tam örneğe yuvarlar
                worst = Math.Max(worst, Math.Abs(sample / sampleRate - (double)exact));
                slowest = Math.Min(slowest, clock.BpmAt(beat));
                fastest = Math.Max(fastest, clock.BpmAt(beat));
                exact += 60m / (decimal)clock.BpmAt(beat);
            }
            TestContext.WriteLine($"{sampleRate} Hz, {fps} fps, takılma {hitches}: {scheduled.Count} tık, tempo {slowest:F0}-{fastest:F0}, " +
                $"vuruşa en büyük uzaklık {worst * 1000:F4} ms");
            Assert.AreEqual(0, clicks.MissedClicks);
            Assert.IsTrue(fastest - slowest > 30);
            Assert.LessOrEqual(worst, 0.5 / sampleRate + 1e-7);
        }

        [Test]
        public void LongFreezeSkipsClicksButKeepsTheBeat()
        {
            var clock = new BeatClock(120.0);
            var clicks = new ClickScheduler(clock, 1, 0.1);
            while (clicks.TryTakeNext(0.1, out _, out _)) { }
            Assert.IsTrue(clicks.TryTakeNext(5.02, out long beat, out double time));
            Assert.AreEqual(11, beat);
            Assert.AreEqual(5.5, time, 1e-12);
            Assert.AreEqual(9, clicks.MissedClicks); // 2..10
        }

        [Test]
        public void CalibrationClickIgnoresGameTempo()
        {
            var clicks = new ClickScheduler(LatencyCalibration.Clock, LatencyCalibration.BeatsPerClick, 10.0);
            Assert.IsFalse(clicks.TryTakeNext(10.0, out _, out double time));
            Assert.AreEqual(11.2, time, 1e-9);
            Assert.IsTrue(clicks.TryTakeNext(10.7, out _, out time));
            Assert.AreEqual(11.2, time, 1e-9);
            Assert.IsFalse(clicks.TryTakeNext(10.7, out _, out time));
            Assert.AreEqual(12.8, time, 1e-9);
        }
    }
}
