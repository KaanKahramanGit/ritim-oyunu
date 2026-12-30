using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    [TestFixture]
    public class BeltTests
    {
        /// <summary>Her vuruşta cevher çıkaran ve bandı dolduran madenler.</summary>
        private static TownTestRig Fast(int cellsPerBeat = 2) =>
            new TownTestRig(settings: new TownSettings(1000, 1, 0, 1, 4, 1, cellsPerBeat));

        [Test]
        public void MineMakesOneOreEveryFourBeatsAndBeltMovesTwoCells()
        {
            var rig = new TownTestRig();
            for (int x = 6; x <= 8; x++) rig.Belt(x, 10, Direction.Right);
            long built = rig.Beat;
            rig.Build(TownTool.Mine, 5, 10);
            rig.RunThrough(built + 4);
            Assert.AreEqual(new Cell(6, 10), rig.Town.Buildings.Single(b => b.Item != null).Cell);
            rig.RunThrough(built + 5);
            Assert.AreEqual(new Cell(8, 10), rig.Town.Buildings.Single(b => b.Item != null).Cell);
            Assert.AreEqual(0, rig.Town.Ledger.Delivered);
            rig.RunThrough(built + 6);
            Assert.AreEqual(1, rig.Town.Ledger.Delivered);
            rig.RunThrough(built + 404);
            Assert.AreEqual(101, rig.Town.Ledger.Mined);
            Assert.AreEqual(100, rig.Town.Ledger.Delivered);
        }

        [Test]
        public void TempoChangeDoesNotChangeItemsPerBeat()
        {
            int Run(BeatClock clock)
            {
                var rig = new TownTestRig(clock: clock);
                rig.Build(TownTool.Mine, 5, 10);
                rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
                rig.RunThrough(100);
                return rig.Town.Ledger.Delivered;
            }

            var varying = new BeatClock(new TempoMap());
            varying.Map.AddChange(16, 150, 4);
            varying.Map.AddChange(40, 80, 4);
            Assert.AreEqual(Run(new BeatClock(120)), Run(varying));
        }

        [Test]
        public void BlockedLineBacksUpStopsMineAndResumesWithoutLoss()
        {
            TownTestRig rig = Fast();
            for (int x = 6; x <= 7; x++) rig.Belt(x, 10, Direction.Right); // 8 eksik
            rig.Build(TownTool.Mine, 5, 10);
            rig.Wait(20);
            Assert.AreEqual(2, rig.Town.Ledger.Mined);
            Assert.AreEqual(2, rig.OnBelts);
            rig.Belt(8, 10, Direction.Right);
            rig.Wait(10);
            Assert.IsTrue(rig.Town.Ledger.Delivered >= 9);
        }

        [Test]
        public void BlockedMineDoesNotSaveUpOre()
        {
            var rig = new TownTestRig();
            rig.Belt(8, 10, Direction.Right);
            rig.Belt(7, 10, Direction.Right);
            rig.Build(TownTool.Mine, 5, 10);
            rig.Wait(40); // Çıkışı yok
            rig.Belt(6, 10, Direction.Right);
            rig.Wait(8);
            Assert.AreEqual(3, rig.Town.Ledger.Mined); // Hemen bir, sonra dört vuruşta bir; birikmiş 10 değil
        }

        [Test]
        public void ItemsNeverOvertakeAndGlideWithoutJumps()
        {
            var rig = new TownTestRig(settings: new TownSettings(1000, 1, 0, 1, 4, 1));
            rig.DragBelts(new Cell(6, 10), new Cell(6, 14), new Cell(10, 14), new Cell(10, 12)); // İki köşe
            rig.Build(TownTool.Mine, 5, 10);
            var arrived = new List<int>();
            var before = new Dictionary<int, GridPoint>();
            for (int i = 0; i < 60; i++)
            {
                rig.Wait(1);
                arrived.AddRange(rig.Town.Arrived.Select(item => item.Id));
                foreach (TownItem item in rig.Town.Arrived.Concat(rig.Town.Buildings.Where(b => b.Item != null).Select(b => b.Item)))
                {
                    if (before.TryGetValue(item.Id, out GridPoint last)) Assert.AreEqual(0, last.DistanceTo(item.PositionAt(0)), 1e-9);
                    for (double p = 0; p < 1; p += 0.05)
                        Assert.LessOrEqual(item.PositionAt(p).DistanceTo(item.PositionAt(p + 0.05)), 0.1 + 1e-9);
                    before[item.Id] = item.PositionAt(1);
                }
            }
            Assert.IsTrue(arrived.Count > 40);
            for (int i = 0; i < arrived.Count; i++) Assert.AreEqual(i + 1, arrived[i]);
        }

        [Test]
        public void ProgressRunsFromZeroToOneBetweenDecisions()
        {
            var clock = new BeatClock(new TempoMap());
            clock.Map.AddChange(8, 80, 4);
            var rig = new TownTestRig(clock: clock);
            for (long beat = 5; beat < 14; beat++)
            {
                rig.RunThrough(beat);
                Assert.AreEqual(0, rig.Town.ProgressAt(rig.At(beat, 80)), 1e-9);
                Assert.AreEqual(1, rig.Town.ProgressAt(rig.At(beat + 1, 80)), 1e-9);
                Assert.AreEqual(0.5, rig.Town.ProgressAt((rig.At(beat, 80) + rig.At(beat + 1, 80)) / 2), 1e-9);
            }
        }

        [Test]
        public void SaturatedBeltDeliversTwoItemsPerBeat()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 11), new Cell(6, 10), new Cell(9, 10));
            rig.DragBelts(new Cell(6, 9), new Cell(6, 10));
            rig.Build(TownTool.Mine, 5, 9);
            rig.Build(TownTool.Mine, 5, 11);
            rig.Build(TownTool.Mine, 5, 10);
            rig.Wait(20);
            int before = rig.Town.Ledger.Delivered;
            rig.Wait(50);
            Assert.AreEqual(100, rig.Town.Ledger.Delivered - before);
        }

        [Test]
        public void MergeTakesTurns()
        {
            TownTestRig rig = Fast(1); // Ana hat tek yanın verdiği kadarını taşır
            rig.DragBelts(new Cell(6, 11), new Cell(6, 10), new Cell(9, 10));
            rig.DragBelts(new Cell(6, 9), new Cell(6, 10));
            TownBuilding top = rig.Build(TownTool.Mine, 5, 11), bottom = rig.Build(TownTool.Mine, 5, 9);
            Assert.IsTrue(top != null && bottom != null);
            rig.Wait(10);
            var sides = new List<int>();
            TownBuilding junction = rig.Town.BuildingAt(new Cell(6, 10));
            for (int i = 0; i < 40; i++)
            {
                rig.Wait(1);
                sides.Add((int)junction.Item.PositionAt(0).Y);
            }
            Assert.AreEqual(20, sides.Count(y => y == 11));
            Assert.AreEqual(20, sides.Count(y => y == 9));
        }

        [Test]
        public void LoopKeepsTurningEvenWhenFull()
        {
            TownTestRig rig = Fast();
            // 6..7 x 9..10 halkası; maden sürekli doldurur
            rig.Belt(6, 10, Direction.Right);
            rig.Belt(7, 10, Direction.Down);
            rig.Belt(7, 9, Direction.Left);
            rig.Belt(6, 9, Direction.Up);
            rig.Belt(6, 11, Direction.Down); // Halkaya dışarıdan giren hat
            rig.Build(TownTool.Mine, 5, 10);
            rig.Build(TownTool.Mine, 5, 11);
            rig.Wait(10);
            Assert.AreEqual(5, rig.OnBelts);
            int mined = rig.Town.Ledger.Mined;
            TownBuilding first = rig.Town.BuildingAt(new Cell(6, 10));
            int id = first.Item.Id;
            rig.Wait(1);
            Assert.IsTrue(first.Item.Id != id);
            rig.Wait(1); // İki hücre/vuruş: dört hücreli halka iki vuruşta tam döner
            Assert.AreEqual(id, first.Item.Id);
            Assert.AreEqual(mined, rig.Town.Ledger.Mined);

            rig.Build(TownTool.Demolish, 7, 9); // Halka açılınca kayıp yalnız yıkılan banttaki
            rig.Wait(5);
            Assert.AreEqual(1, rig.Town.Ledger.Removed);
        }

        [Test]
        public void HeadOnBeltsBlockAndMineIgnoresBeltPointingAtIt()
        {
            TownTestRig rig = Fast();
            rig.Belt(6, 10, Direction.Left);
            rig.Build(TownTool.Mine, 5, 10);
            rig.Wait(5);
            Assert.AreEqual(0, rig.Town.Ledger.Mined);
            rig.Belt(4, 10, Direction.Left);
            rig.Belt(3, 10, Direction.Right);
            rig.Wait(5);
            Assert.AreEqual(1, rig.Town.Ledger.Mined);
            Assert.AreEqual(new Cell(4, 10), rig.Town.Buildings.Single(b => b.Item != null).Cell);
        }

        [Test]
        public void DemolishingLoadedBeltRemovesOnlyItsItem()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 10), new Cell(7, 10));
            rig.Build(TownTool.Mine, 5, 10);
            rig.Wait(5);
            Assert.AreEqual(2, rig.OnBelts);
            int gold = rig.Town.Gold;
            rig.Build(TownTool.Demolish, 7, 10);
            Assert.AreEqual(1, rig.Town.Ledger.Removed);
            Assert.AreEqual(gold + 1, rig.Town.Gold);
            Assert.AreEqual(1, rig.OnBelts);
        }

        // ---- Rastgele oyun ----

        private static BeatClock VaryingClock()
        {
            var clock = new BeatClock(new TempoMap());
            clock.Map.AddChange(20, 150, 4);
            clock.Map.AddChange(60, 90, 4);
            clock.Map.AddChange(120, 135);
            return clock;
        }

        private readonly struct Act
        {
            public readonly double Time;
            public readonly Action<MoveSession, TownSim> Send;

            public Act(double time, Action<MoveSession, TownSim> send)
            {
                Time = time;
                Send = send;
            }
        }

        /// <summary>Rastgele tıklar, sürüklemeler, yıkımlar ve yürüyüş.</summary>
        private static List<Act> RandomActs(int seed, double until)
        {
            var random = new Random(seed);
            var acts = new List<Act>();
            double time = 0.2;
            Cell Any() => new Cell(3 + random.Next(9), 6 + random.Next(9));
            void Add(Action<MoveSession, TownSim> send)
            {
                double at = time;
                acts.Add(new Act(at, send));
            }
            while (time < until)
            {
                double t = time;
                Cell cell = Any();
                var direction = (Direction)random.Next(4);
                int roll = random.Next(10);
                TownTool tool = roll < 3 ? TownTool.Mine : roll < 8 ? TownTool.Belt : TownTool.Demolish;
                Add((s, town) => town.Press(tool, cell, direction, t));
                int drags = random.Next(4);
                for (int i = 0; i < drags; i++)
                {
                    time += random.NextDouble() * 0.3;
                    double d = time;
                    Cell to = Any();
                    Add((s, town) => town.DragTo(to, d));
                }
                time += random.NextDouble() * 0.2;
                double r = time;
                int end = random.Next(20);
                if (end == 0) Add((s, town) => town.Clear(r));
                else if (end == 1) Add((s, town) => town.Interrupt(r));
                else if (end != 2) Add((s, town) => town.Release(r)); // Bazen bırakma kaybolur
                if (roll % 3 == 0) Add((s, town) => town.Rotate(cell, roll, r));
                Add((s, town) => s.Sim.Press(direction, r));
                time += 0.05;
                double u = time;
                Add((s, town) => s.Sim.Release(direction, u));
                time += random.NextDouble() * 0.6;
            }
            return acts;
        }

        /// <summary>Kareler arasında yalnız zamanı gelmiş olaylar verilir; Unity sürücüsü gibi.</summary>
        private static string Play(int seed, double until, Func<double> frame)
        {
            var rig = new TownTestRig(gold: 200, clock: VaryingClock());
            var trace = new List<string>();
            var hasher = new Hasher(beat => trace.Add($"{beat}:{rig.Town.StateHash():x}:{rig.Town.Gold}"));
            rig.Session.Pipeline.Add(BeatStage.Intent, hasher);
            List<Act> acts = RandomActs(seed, until);
            int next = 0;
            double now = 0.1;
            while (now < until + 2)
            {
                now = Math.Min(until + 2, now + frame());
                while (next < acts.Count && acts[next].Time <= now) acts[next++].Send(rig.Session, rig.Town);
                rig.Session.AdvanceTo(now);
                rig.CheckBooks();
            }
            return string.Join("\n", trace);
        }

        private sealed class Hasher : IBeatSystem
        {
            private readonly Action<long> _action;
            public Hasher(Action<long> action) => _action = action;
            public void OnBeat(BeatContext beat) => _action(beat.Beat);
        }

        [Test]
        public void ResultDoesNotDependOnFrameRate()
        {
            var results = new HashSet<string>();
            for (int seed = 0; seed < 25; seed++)
            {
                string smooth = Play(seed, 60, () => 1 / 144.0);
                var jitter = new Random(seed);
                Assert.IsTrue(smooth == Play(seed, 60, () => 1 / 30.0));
                Assert.IsTrue(smooth == Play(seed, 60, () => jitter.NextDouble() * 0.2));
                Assert.IsTrue(smooth == Play(seed, 60, () => 1.7)); // Takılma: bir karede birkaç vuruş
                Assert.IsTrue(results.Add(smooth));                 // Özet farklı oyunları ayırır
            }
        }

        [Test]
        public void RandomBeltFieldsConserveItems()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var random = new Random(seed);
                TownTestRig rig = Fast(1 + seed % 3);
                for (int i = 0; i < 60; i++)
                {
                    int x = 4 + random.Next(5), y = 8 + random.Next(5);
                    TownTool tool = random.Next(8) == 0 ? TownTool.Demolish : random.Next(4) == 0 ? TownTool.Mine : TownTool.Belt;
                    rig.Click(tool, new Cell(x, y), rig.Beat, 0, (Direction)random.Next(4));
                    rig.Town.Rotate(new Cell(4 + random.Next(5), 8 + random.Next(5)), 1, rig.At(rig.Beat, 10));
                    rig.RunThrough(rig.Beat++); // Defteri her vuruşta denetler
                }
            }
        }

        [Test]
        public void HashSeesEveryKindOfChange()
        {
            ulong Hash(Action<TownTestRig> change)
            {
                TownTestRig rig = Fast();
                rig.Belt(6, 10, Direction.Right);
                change(rig);
                rig.RunThrough(30);
                return rig.Town.StateHash();
            }

            var hashes = new HashSet<ulong>
            {
                Hash(r => { }),
                Hash(r => r.Click(TownTool.Mine, new Cell(5, 10), 10)),
                Hash(r => r.Click(TownTool.Mine, new Cell(5, 10), 11)),
                Hash(r => r.Click(TownTool.Mine, new Cell(5, 10), 10, 150)),
                Hash(r => r.Click(TownTool.Belt, new Cell(7, 10), 10)),
                Hash(r => r.Click(TownTool.Belt, new Cell(7, 10), 10, 0, Direction.Up)),
                Hash(r => r.Click(TownTool.Demolish, new Cell(6, 10), 10)),
                Hash(r => r.Click(TownTool.Mine, new Cell(7, 10), 10))
            };
            Assert.AreEqual(8, hashes.Count);
        }
    }
}
