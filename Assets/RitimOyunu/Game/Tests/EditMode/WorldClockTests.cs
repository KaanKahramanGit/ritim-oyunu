using System;
using NUnit.Framework;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class WorldClockTests
    {
        [TestCase(24.0)]
        [TestCase(30.0)]
        [TestCase(59.94)]
        [TestCase(60.0)]
        [TestCase(144.0)]
        [TestCase(1000.0)]
        public void SameTimeGivesSameTicksAtAnyFrameRate(double fps)
        {
            var clock = new WorldClock();
            int calls = 0;
            int frames = (int)Math.Round(fps * 600);
            for (int i = 0; i < frames; i++) clock.Advance(600.0 / frames, () => calls++);
            Assert.AreEqual(36000, clock.Tick);
            Assert.AreEqual(36000, calls);
        }

        [Test]
        public void IrregularFramesNeitherLoseNorGainTime()
        {
            var random = new Random(1);
            var clock = new WorldClock();
            double total = 0;
            for (int i = 0; i < 200000; i++)
            {
                double frame = random.NextDouble() * 0.05;
                total += frame;
                clock.Advance(frame, () => { });
                Assert.AreEqual(total * 60, clock.Tick + clock.Blend, 1e-3);
            }
        }

        [Test]
        public void LongStallIsCutInsteadOfRunningHundredsOfTicks()
        {
            var clock = new WorldClock();
            clock.Advance(30, () => { });
            Assert.AreEqual(15, clock.Tick); // 0,25 sn
            clock.Advance(1 / 60.0, () => { });
            Assert.AreEqual(16, clock.Tick); // Atılan süre sonradan geri gelmez
        }

        [Test]
        public void ZeroTimeStopsAndBadTimeIsRejected()
        {
            var clock = new WorldClock();
            clock.Advance(0.01, () => { });
            double blend = clock.Blend;
            for (int i = 0; i < 100; i++) clock.Advance(0, () => { });
            Assert.AreEqual(0, clock.Tick);
            Assert.AreEqual(blend, clock.Blend, 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-0.1, () => { }));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.NaN, () => { }));
        }

        [Test]
        public void TickIsAlreadyCountedWhenSystemsRun()
        {
            var clock = new WorldClock();
            long expected = 0;
            clock.Advance(0.1, () => Assert.AreEqual(++expected, clock.Tick));
            Assert.AreEqual(6, expected);
        }
    }
}
