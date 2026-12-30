using System;
using NUnit.Framework;
using RitimOyunu.Sim;

namespace RitimOyunu.Tests
{
    [TestFixture]
    public class BeatTests
    {
        private readonly BeatClock _clock = new BeatClock(150);

        [Test]
        public void PeriodIs400Milliseconds() => Assert.AreEqual(0.4, _clock.PeriodAt(0), 1e-15);

        [Test]
        public void EveryBeatOfOneHourRoundTrips()
        {
            for (long beat = -10; beat <= 9000; beat++)
            {
                double time = _clock.TimeOfBeat(beat);
                Assert.AreEqual(beat, _clock.BeatAt(time));
                Assert.AreEqual(0.0, _clock.PhaseAt(time), 1e-9);
                Assert.AreEqual(beat, _clock.BeatAt(time + 0.399));
                Assert.AreEqual(beat - 1, _clock.BeatAt(time - 0.001));
            }
            Assert.AreEqual(3600.0, _clock.TimeOfBeat(9000), 1e-9);
        }

        [Test]
        public void PhaseIsHalfBetweenBeats() => Assert.AreEqual(0.5, _clock.PhaseAt(1000 * 0.4 + 0.2), 1e-9);

        // Pencere ve döngü sınırları: vuruş n'e göre ms -> vuruşta mı, en yakın vuruş ve döngü (n'e göre)
        [TestCase(0.0, true, 0, 0)]
        [TestCase(80.0, true, 0, 0)]
        [TestCase(-80.0, true, 0, 0)]
        [TestCase(80.01, false, 0, 1)]
        [TestCase(-80.01, false, 0, 0)]
        [TestCase(199.9, false, 0, 1)]
        [TestCase(200.0, false, 1, 1)]
        [TestCase(-200.0, false, 0, 0)]
        [TestCase(-319.9, false, -1, 0)]
        [TestCase(-320.0, true, -1, -1)]
        public void WindowBoundaries(double ms, bool onBeat, int nearest, int cycle)
        {
            var judge = new BeatJudge(_clock);
            foreach (long n in new long[] { 0, 1, 3, 7, 1500, 9000 })
            {
                BeatJudgement result = judge.Judge(_clock.TimeOfBeat(n) + ms / 1000.0);
                Assert.AreEqual(onBeat, result.IsOnBeat);
                Assert.AreEqual(n + nearest, result.NearestBeat);
                Assert.AreEqual(n + cycle, result.Cycle);
                Assert.AreEqual(ms / 1000.0 - nearest * 0.4, result.Offset, 1e-9);
            }
        }

        [Test]
        public void CyclesHaveNoGapOrOverlap()
        {
            var judge = new BeatJudge(_clock);
            long previous = judge.Judge(-1.0).Cycle;
            // 48 kHz'de her örnek: döngü ya aynı kalır ya bir artar; vuruşta basış hep o vuruşun döngüsündedir.
            for (int i = 1; i < 48000 * 20; i++)
            {
                BeatJudgement result = judge.Judge(-1.0 + i / 48000.0);
                Assert.IsTrue(result.Cycle == previous || result.Cycle == previous + 1);
                if (result.IsOnBeat) Assert.AreEqual(result.NearestBeat, result.Cycle);
                previous = result.Cycle;
            }
            Assert.AreEqual(48, previous); // Son an 18,99998 sn; 47. döngü 18,88 sn'de biter
        }

        [Test]
        public void WindowMustBeShorterThanHalfBeat() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new BeatJudge(_clock, 0.2));

        [TestCase(48000)]
        [TestCase(44100)]
        public void ClickStartsAtFirstSampleAndFitsShortestBeat(int sampleRate)
        {
            foreach (bool accent in new[] { true, false })
            {
                float[] click = MetronomePattern.Click(sampleRate, accent);
                Assert.AreEqual(0.5, click[0], 1e-6);
                Assert.AreEqual(0.0, click[click.Length - 1], 0.0);
                Assert.IsTrue(click.Length < 60.0 / TempoMap.FastestBpm * sampleRate);
            }
        }
    }
}
