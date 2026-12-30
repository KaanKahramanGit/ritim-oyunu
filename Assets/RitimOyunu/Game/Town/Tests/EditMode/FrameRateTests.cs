using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Aynı girdiler, hangi kare süreleriyle oynanırsa oynansın her tikte aynı durumu verir.</summary>
    [TestFixture]
    public class FrameRateTests
    {
        private const int Seconds = 60;

        /// <summary>Kare süreleri: sabit, düzensiz ve kısa takılmalı.</summary>
        private static IEnumerable<Func<double>> Frames(int seed)
        {
            yield return () => 1 / 60.0;
            yield return () => 1 / 30.0;
            yield return () => 1 / 144.0;
            yield return () => (float)(1 / 144.0); // Unity'nin verdiği tür
            var jitter = new Random(seed);
            yield return () => jitter.NextDouble() * 0.05;
            var stutter = new Random(seed + 1);
            yield return () => stutter.Next(20) == 0 ? 0.24 : 0.007;
        }

        /// <summary>Girdiler tik numarasıyla verilir: farkı yalnız kare süresi yaratabilsin.</summary>
        private static string Play(int seed, Func<double> frame)
        {
            var rig = new TownTestRig(gold: 200);
            var random = new Random(seed);
            var trace = new List<string>();
            double walkX = 0, walkY = 0;
            rig.Game.Ticked += () =>
            {
                long tick = rig.Game.Clock.Tick;
                if (tick > Seconds * WorldClock.TicksPerSecond) return;
                trace.Add(rig.Game.StateHash().ToString("x"));
                rig.CheckBooks();
                if (random.Next(12) == 0) Act(rig, random);
            };
            // Yürüme yönü kareyle gelir; burada bütün oyun boyunca sabit tutulur
            double angle = random.NextDouble() * 6;
            walkX = Math.Cos(angle);
            walkY = Math.Sin(angle);
            while (rig.Game.Clock.Tick < Seconds * WorldClock.TicksPerSecond) rig.Game.Advance(frame(), walkX, walkY);
            return string.Join("\n", trace);
        }

        private static void Act(TownTestRig rig, Random random)
        {
            Cell Any() => new Cell(1 + random.Next(11), 1 + random.Next(13));
            TownSim town = rig.Town;
            int roll = random.Next(20);
            if (roll < 4) town.Press(TownTool.Mine, new Cell(4 + random.Next(2), 9 + random.Next(3)), Direction.Up);
            else if (roll < 8) town.Press(TownTool.Belt, Any(), (Direction)random.Next(4));
            else if (roll < 13) town.DragTo(Any());
            else if (roll < 15) town.Release();
            else if (roll < 17) town.Rotate(Any(), random.Next(-3, 4));
            else if (roll < 19) town.Press(TownTool.Demolish, Any(), default);
            else if (random.Next(2) == 0) town.Clear();
            else town.Interrupt();
        }

        [Test]
        public void EveryTickIsIdenticalAtAnyFrameRate()
        {
            var different = new HashSet<string>();
            for (int seed = 0; seed < 12; seed++)
            {
                string expected = null;
                foreach (Func<double> frame in Frames(seed))
                {
                    string trace = Play(seed, frame);
                    expected = expected ?? trace;
                    Assert.IsTrue(expected == trace);
                }
                Assert.IsTrue(different.Add(expected)); // Özet farklı oyunları ayırır
            }
        }

        [Test]
        public void SameTotalTimeGivesSameTownWithoutSpecialInput()
        {
            var hashes = new HashSet<ulong>();
            foreach (double fps in new[] { 30.0, 60, 75, 144, 240 })
            {
                var rig = new TownTestRig(settings: new TownSettings());
                rig.Mine(5, 10);
                rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
                for (int i = 0; i < fps * 60; i++) rig.Game.Advance(1 / fps, 1, 0.3);
                Assert.AreEqual(3600, rig.Game.Clock.Tick);
                Assert.AreEqual(17 + 29, rig.Town.Gold);
                hashes.Add(rig.Game.StateHash());
            }
            Assert.AreEqual(1, hashes.Count);
        }

        [TestCase(4.5)]
        [TestCase(7.0)]
        [TestCase(8.0)]
        public void AnyBeltSpeedIsIndependentOfFrameRate(double speed)
        {
            var hashes = new HashSet<ulong>();
            foreach (double fps in new[] { 30.0, 60, 144 })
            {
                var rig = new TownTestRig(settings: new TownSettings(startGold: 1000, beltSpeed: speed));
                rig.Mine(5, 10);
                rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
                for (int i = 0; i < fps * 60; i++) rig.Game.Advance(1 / fps, 0, 0);
                Assert.IsTrue(rig.Town.Ledger.Delivered >= 29);
                hashes.Add(rig.Game.StateHash());
            }
            Assert.AreEqual(1, hashes.Count);
        }

        [Test]
        public void PausedGameChangesNothing()
        {
            var rig = new TownTestRig();
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
            rig.Wait(5);
            ulong before = rig.Game.StateHash();
            for (int i = 0; i < 1000; i++) rig.Game.Advance(0, 1, 1);
            Assert.IsTrue(before == rig.Game.StateHash());
        }
    }
}
