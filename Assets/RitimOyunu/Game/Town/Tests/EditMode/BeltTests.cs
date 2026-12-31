using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    [TestFixture]
    public class BeltTests
    {
        private const double Step = 0.25; // Saniyede 4 hücre

        /// <summary>Bandı dolduracak kadar hızlı madenler.</summary>
        private static TownTestRig Fast(double beltSpeed = 4) =>
            new TownTestRig(settings: new TownSettings(1000, 1, 0, 1, 0.25, beltSpeed));

        [Test]
        public void BeltMovesFourCellsPerSecond()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(6, 11), new Cell(6, 14), new Cell(18, 14)); // Üç dik, on iki yatay adım
            rig.Mine(5, 11);
            rig.Wait(2);
            TownItem item = rig.At(6, 11).Item;
            Assert.AreEqual(5, item.PositionAt(rig.Town.BeltProgress(1)).X, 1e-9); // Madenden yeni çıkıyor
            rig.Wait(3);
            GridPoint at = item.PositionAt(rig.Town.BeltProgress(1));
            Assert.AreEqual(14, at.X, 1e-9); // 12 hücre: madenden bir, dik üç, yatay sekiz
            Assert.AreEqual(14, at.Y, 1e-9);
        }

        [Test]
        public void StolenOreLeavesTheBeltAndNeverBecomesGold()
        {
            var rig = new TownTestRig();
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
            Assert.IsFalse(rig.Town.TryTake(new Cell(6, 10))); // Bant boş
            Assert.IsFalse(rig.Town.TryTake(new Cell(5, 10))); // Maden, bant değil
            rig.Wait(2);
            int gold = rig.Town.Gold;
            Assert.IsTrue(rig.Town.TryTake(new Cell(6, 10)));
            Assert.IsFalse(rig.Town.TryTake(new Cell(6, 10)));
            rig.Wait(1.5);
            Assert.AreEqual(gold, rig.Town.Gold);
            Assert.AreEqual(rig.Town.Ledger.Mined, rig.Town.Ledger.Delivered + rig.Town.Ledger.Removed);
        }

        [Test]
        public void SixtySecondsGiveExactOreAndGold()
        {
            var rig = new TownTestRig(settings: new TownSettings());
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(9, 10)); // Üç bant
            Assert.AreEqual(60 - 40 - 3, rig.Town.Gold);
            rig.Wait(60);
            // Cevherler 2, 4 ... 60. saniyede çıkar; merkeze giriş 0,75 sn sonradır, sonuncusu henüz yolda
            Assert.AreEqual(30, rig.Town.Ledger.Mined);
            Assert.AreEqual(29, rig.Town.Ledger.Delivered);
            Assert.AreEqual(17 + 29, rig.Town.Gold);
            rig.Wait(0.75);
            Assert.AreEqual(17 + 30, rig.Town.Gold);
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(14)]
        public void MineBuiltBetweenBeltStepsStillMakesOneOreEveryTwoSeconds(int tick)
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(6, 10), new Cell(9, 10));
            rig.Ticks(tick);
            rig.Mine(5, 10);
            rig.Wait(2 + Step);
            Assert.AreEqual(1, rig.Town.Ledger.Mined);
            rig.Wait(200);
            Assert.AreEqual(101, rig.Town.Ledger.Mined);
        }

        [Test]
        public void UnevenSpeedsKeepTheirAverage()
        {
            // Ne tike ne birbirine tam bölünen sayılar
            var rig = new TownTestRig(settings: new TownSettings(1000, 1, 0, 1, 1.7, 3.5));
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
            rig.Wait(1700);
            Assert.AreEqual(1000, rig.Town.Ledger.Mined, 1);
        }

        [TestCase(4.0)]
        [TestCase(4.5)]
        [TestCase(7.0)]
        [TestCase(8.0)]
        [TestCase(3.3)]
        [TestCase(11.0)]
        public void LoadGlidesAtConstantSpeedWithEqualGaps(double speed)
        {
            var map = new TownMap(new GridMap(60, 20), new Cell(55, 15), new Cell(1, 1));
            var mine = new Cell(2, 5);
            map.AddOre(mine);
            var rig = new TownTestRig(map: map, settings: new TownSettings(startGold: 1000, beltSpeed: speed));
            rig.DragBelts(new Cell(3, 5), new Cell(3, 9), new Cell(50, 9));
            rig.Click(TownTool.Mine, mine.X, mine.Y);
            rig.Wait(2.4);
            var before = new Dictionary<int, GridPoint>();
            const double frame = 1 / 144.0;
            double gap = 2 * speed;
            for (int i = 0; i < 144 * Math.Min(6, 40 / speed); i++)
            {
                rig.Game.Advance(frame, 0, 0);
                double progress = rig.Town.BeltProgress(rig.Game.Clock.Blend);
                List<GridPoint> moving = new List<GridPoint>();
                foreach (TownItem item in rig.Town.Buildings.Where(b => b.Item != null).Select(b => b.Item).OrderBy(t => t.Id))
                {
                    GridPoint now = item.PositionAt(progress);
                    if (before.TryGetValue(item.Id, out GridPoint last) && last.DistanceTo(new GridPoint(mine)) > 1e-9)
                    {
                        // Köşede iki eksene bölünür: toplam yol sabittir. Ne duraklama ne sıçrama var.
                        double moved = Math.Abs(now.X - last.X) + Math.Abs(now.Y - last.Y);
                        Assert.AreEqual(speed * frame, moved, 1e-6);
                        moving.Add(now);
                    }
                    before[item.Id] = now;
                }
                if (gap != Math.Floor(gap)) continue; // Cevher hücre hücre çıkar; ara tam sayı değilse bir hücre oynar
                for (int k = 1; k < moving.Count; k++)
                    Assert.AreEqual(gap, Math.Abs(moving[k - 1].X - moving[k].X) + Math.Abs(moving[k - 1].Y - moving[k].Y), 1e-6);
            }
            Assert.IsTrue(before.Count >= 3);
        }

        [Test]
        public void ArrivingOreGlidesIntoCentre()
        {
            var rig = new TownTestRig();
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(9, 10));
            rig.Wait(2.75);
            TownItem item = rig.Town.Arrived.Single();
            Assert.AreEqual(8, item.PositionAt(rig.Town.BeltProgress(1)).X, 1e-9);
            rig.Ticks(14);
            Assert.AreEqual(8 + 14 / 15.0, item.PositionAt(rig.Town.BeltProgress(1)).X, 1e-9);
            rig.Ticks(1);
            Assert.AreEqual(0, rig.Town.Arrived.Count);
        }

        [Test]
        public void BlockedLineBacksUpStopsMineAndResumesWithoutLoss()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 10), new Cell(7, 10)); // 8 eksik
            rig.Mine(5, 10);
            rig.Wait(20 * Step);
            Assert.AreEqual(2, rig.Town.Ledger.Mined);
            Assert.AreEqual(2, rig.OnBelts);
            rig.Belt(8, 10, Direction.Right);
            rig.Wait(10 * Step);
            Assert.AreEqual(9, rig.Town.Ledger.Delivered); // İlk adımda 8'e geçer, sonra her adımda biri merkeze girer
        }

        [Test]
        public void BlockedMineDoesNotSaveUpOre()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(7, 10), new Cell(9, 10));
            rig.Mine(5, 10);
            rig.Wait(20); // Çıkışı yok
            rig.Belt(6, 10, Direction.Right);
            rig.Wait(4);
            Assert.AreEqual(2, rig.Town.Ledger.Mined); // Hemen bir, sonra iki saniyede bir; birikmiş 10 değil
        }

        [Test]
        public void ItemsNeverOvertake()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 10), new Cell(6, 14), new Cell(10, 14), new Cell(10, 11));
            rig.Mine(5, 10);
            var arrived = new List<int>();
            for (int i = 0; i < 60; i++)
            {
                rig.Wait(Step);
                arrived.AddRange(rig.Town.Arrived.Select(item => item.Id));
            }
            Assert.IsTrue(arrived.Count > 40);
            for (int i = 0; i < arrived.Count; i++) Assert.AreEqual(i + 1, arrived[i]);
        }

        [Test]
        public void SaturatedBeltDeliversFourItemsPerSecond()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 11), new Cell(6, 10), new Cell(9, 10));
            rig.DragBelts(new Cell(6, 9), new Cell(6, 10));
            rig.Mine(5, 9);
            rig.Mine(5, 11);
            rig.Mine(5, 10);
            rig.Wait(10);
            int before = rig.Town.Ledger.Delivered;
            rig.Wait(25);
            Assert.AreEqual(100, rig.Town.Ledger.Delivered - before);
        }

        [Test]
        public void MergeTakesTurns()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 11), new Cell(6, 10), new Cell(9, 10));
            rig.DragBelts(new Cell(6, 9), new Cell(6, 10));
            rig.Mine(5, 11);
            rig.Mine(5, 9);
            rig.Wait(10 * Step);
            TownBuilding junction = rig.At(6, 10);
            var sides = new List<int>();
            for (int i = 0; i < 40; i++)
            {
                rig.Wait(Step);
                sides.Add(junction.Item.From.Y);
            }
            for (int i = 1; i < sides.Count; i++) Assert.AreEqual(20, sides[i] + sides[i - 1]); // 9 ve 11 sırayla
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
            rig.Mine(5, 10);
            rig.Mine(5, 11);
            rig.Wait(5);
            Assert.AreEqual(5, rig.OnBelts);
            int mined = rig.Town.Ledger.Mined;
            TownBuilding first = rig.At(6, 10);
            int id = first.Item.Id;
            for (int i = 0; i < 3; i++)
            {
                rig.Wait(Step);
                Assert.IsTrue(first.Item.Id != id);
            }
            rig.Wait(Step); // Dört hücreli halka dört adımda tam döner
            Assert.AreEqual(id, first.Item.Id);
            Assert.AreEqual(mined, rig.Town.Ledger.Mined);

            rig.Click(TownTool.Demolish, 7, 9); // Halka açılınca kayıp yalnız yıkılan banttaki
            rig.Wait(2);
            Assert.AreEqual(1, rig.Town.Ledger.Removed);
        }

        [Test]
        public void HeadOnBeltsBlockAndMineIgnoresBeltPointingAtIt()
        {
            TownTestRig rig = Fast();
            rig.Belt(6, 10, Direction.Left);
            rig.Mine(5, 10);
            rig.Wait(2);
            Assert.AreEqual(0, rig.Town.Ledger.Mined);
            rig.Belt(4, 10, Direction.Left);
            rig.Belt(3, 10, Direction.Right);
            rig.Wait(2);
            Assert.AreEqual(1, rig.Town.Ledger.Mined);
            Assert.AreEqual(new Cell(4, 10), rig.Town.Buildings.Single(b => b.Item != null).Cell);
        }

        [Test]
        public void DemolishingLoadedBeltRemovesOnlyItsItem()
        {
            TownTestRig rig = Fast();
            rig.DragBelts(new Cell(6, 10), new Cell(7, 10));
            rig.Mine(5, 10);
            rig.Wait(2);
            Assert.AreEqual(2, rig.OnBelts);
            int gold = rig.Town.Gold;
            rig.Click(TownTool.Demolish, 7, 10);
            Assert.AreEqual(1, rig.Town.Ledger.Removed);
            Assert.AreEqual(gold + 1, rig.Town.Gold);
            Assert.AreEqual(1, rig.OnBelts);
        }

        [Test]
        public void HashSeesEveryKindOfChange()
        {
            ulong Hash(Action<TownTestRig> change)
            {
                TownTestRig rig = Fast();
                rig.Belt(6, 10, Direction.Right);
                change(rig);
                rig.WalkX = 0;
                rig.Wait(5);
                return rig.Game.StateHash();
            }

            var hashes = new HashSet<ulong>
            {
                Hash(r => { }),
                Hash(r => r.Mine(5, 10)),
                Hash(r => { r.Ticks(1); r.Mine(5, 10); }),
                Hash(r => r.Belt(7, 10, Direction.Right)),
                Hash(r => r.Belt(7, 10, Direction.Up)),
                Hash(r => r.Click(TownTool.Demolish, 6, 10)),
                Hash(r => r.Click(TownTool.Demolish, 7, 10)),
                Hash(r => r.Click(TownTool.Belt, 6, 10)),
                Hash(r => r.Press(6, 10)),
                Hash(r => r.DragBelts(new Cell(1, 0), new Cell(1, 2))),
                Hash(r => { r.WalkX = 1; r.Ticks(1); })
            };
            Assert.AreEqual(11, hashes.Count);
        }
    }
}
