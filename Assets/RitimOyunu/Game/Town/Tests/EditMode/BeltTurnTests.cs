using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Konmuş bantların yönünü değiştirmek: tık, tekerlek ve üstünden sürükleme.</summary>
    [TestFixture]
    public class BeltTurnTests
    {
        private static string Path(TownTestRig rig) =>
            string.Join(" ", rig.Town.Buildings.Where(b => b.Kind == BuildingKind.Belt)
                .Select(b => $"{b.Cell.X},{b.Cell.Y}{b.Direction.ToString()[0]}"));

        /// <summary>Oyunda yaşanan durum: hat merkezin altından sağa geçmiş, ucu boşta, bantlar cevher dolu.</summary>
        private static TownTestRig StuckLine()
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            map.AddOre(new Cell(2, 8));
            var rig = new TownTestRig(map: map);
            rig.Build(TownTool.Mine, 2, 8);
            rig.DragBelts(new Cell(3, 8), new Cell(10, 8));
            rig.Wait(60);
            Assert.AreEqual(8, rig.OnBelts);
            Assert.AreEqual(0, rig.Town.Ledger.Delivered);
            Assert.IsFalse(rig.Town.HasOutlet(new Cell(10, 8), Direction.Right));
            return rig;
        }

        private static void CheckFlows(TownTestRig rig, int gold)
        {
            rig.Wait(20);
            Assert.IsTrue(rig.Town.Ledger.Delivered >= 8);
            Assert.AreEqual(gold + rig.Town.Ledger.Delivered, rig.Town.Gold); // Çevirmek ücretsiz
            Assert.AreEqual(0, rig.Town.Ledger.Removed);
        }

        [Test]
        public void StuckLineIsFixedByDraggingItsEndToCentre()
        {
            TownTestRig rig = StuckLine();
            int gold = rig.Town.Gold;
            rig.DragBelts(new Cell(10, 8), new Cell(10, 9));
            Assert.AreEqual(Direction.Up, rig.Town.BuildingAt(new Cell(10, 8)).Direction);
            CheckFlows(rig, gold);
        }

        [Test]
        public void StuckLineIsFixedByClicksOnly()
        {
            TownTestRig rig = StuckLine();
            int gold = rig.Town.Gold, correct = rig.Town.Stats.Correct, wrong = rig.Town.Stats.Wrong;
            for (int i = 0; i < 3; i++) rig.Click(TownTool.Belt, new Cell(10, 8), rig.Beat, -60 + 40 * i); // Aynı vuruşta üç tık
            rig.RunThrough(rig.Beat++);
            Assert.AreEqual(Direction.Up, rig.Town.BuildingAt(new Cell(10, 8)).Direction);
            Assert.AreEqual(correct, rig.Town.Stats.Correct);
            Assert.AreEqual(wrong, rig.Town.Stats.Wrong);
            Assert.AreEqual(0, rig.Town.Stats.Ignored);
            CheckFlows(rig, gold);
        }

        [Test]
        public void StuckLineIsFixedByWheelOnly()
        {
            TownTestRig rig = StuckLine();
            int gold = rig.Town.Gold;
            rig.Town.Rotate(new Cell(10, 8), -1, rig.At(rig.Beat, -200));
            Assert.AreEqual(Direction.Right, rig.Town.BuildingAt(new Cell(10, 8)).Direction); // Kararı bekler
            var turned = new Dictionary<int, Direction>();
            rig.Town.GetPlanned(new List<PlannedBuilding>(), turned);
            Assert.AreEqual(Direction.Up, turned.Single().Value);                             // Ama hemen gösterilir
            rig.RunThrough(rig.Beat++);
            Assert.AreEqual(Direction.Up, rig.Town.BuildingAt(new Cell(10, 8)).Direction);
            CheckFlows(rig, gold);
        }

        [Test]
        public void TurningDoesNotUseTheBeat()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 6, Direction.Right);
            rig.Click(TownTool.Belt, new Cell(6, 6), 8, -10);
            rig.Town.Rotate(new Cell(6, 6), 1, rig.At(8, -5));
            rig.Click(TownTool.Mine, new Cell(5, 10), 8);
            rig.Click(TownTool.Belt, new Cell(6, 6), 8, 10); // Hak bittikten sonra da çevrilir
            rig.Town.Rotate(new Cell(15, 15), 1, rig.At(8, 20)); // Boş yer
            rig.Town.Rotate(new Cell(10, 10), 1, rig.At(8, 20)); // Merkez
            rig.RunThrough(8);
            Assert.AreEqual(2, rig.Town.Stats.Correct);
            Assert.AreEqual(3, rig.Town.Stats.Rotated);
            Assert.AreEqual("6,6U", Path(rig));
            Assert.AreEqual(ClickClass.Rotated, rig.Resolved[1].Class);
        }

        [Test]
        public void InterruptedClickDoesNotTurn()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 6, Direction.Right);
            rig.Town.Press(TownTool.Belt, new Cell(6, 6), Direction.Up, rig.At(8));
            rig.Town.Interrupt(rig.At(8, 10));
            rig.RunThrough(8);
            Assert.AreEqual("6,6R", Path(rig));
        }

        [Test]
        public void DraggingOverLineReversesAllOfItAndIsFree()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(6, 3));
            int gold = rig.Town.Gold;
            rig.DragBelts(new Cell(6, 3), new Cell(3, 3));
            Assert.AreEqual("3,3L 4,3L 5,3L 6,3L", Path(rig));
            Assert.AreEqual(gold, rig.Town.Gold);
        }

        [Test]
        public void DragAlongLineContinuesPastItsEnd()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(5, 3));
            rig.DragBelts(new Cell(3, 3), new Cell(5, 3), new Cell(5, 5));
            Assert.AreEqual("3,3R 4,3R 5,3U 5,4U 5,5U", Path(rig));
        }

        [Test]
        public void CrossingTurnsTheCrossedBeltAndGoingBackRestoresIt()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 4), new Cell(5, 4));
            rig.DragBelts(new Cell(4, 3), new Cell(4, 5), new Cell(4, 3));
            Assert.AreEqual(Direction.Right, rig.Town.BuildingAt(new Cell(4, 4)).Direction);
            rig.DragBelts(new Cell(4, 3), new Cell(4, 5));
            Assert.AreEqual("3,4R 4,4U 5,4R 4,3U 4,5U", Path(rig));
        }

        [Test]
        public void ShownPlanMatchesWhatHappens()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var random = new Random(seed);
                var rig = new TownTestRig();
                for (int i = 0; i < 12; i++) rig.Belt(3 + random.Next(4), 3 + random.Next(4), (Direction)random.Next(4));
                var before = rig.Town.Buildings.ToDictionary(b => b.Id, b => b.Direction);
                Cell Any() => new Cell(3 + random.Next(4), 3 + random.Next(4));
                rig.Town.Press(TownTool.Belt, Any(), Direction.Up, rig.At(rig.Beat));
                for (int i = random.Next(4); i > 0; i--) rig.Town.DragTo(Any(), rig.At(rig.Beat, 10));
                rig.Town.Release(rig.At(rig.Beat, 20));
                Cell wheel = Any();
                if (rig.Town.IsBelt(wheel)) rig.Town.Rotate(wheel, random.Next(4), rig.At(rig.Beat, 30)); // Sürücü de böyle yapar

                var planned = new List<PlannedBuilding>();
                var turned = new Dictionary<int, Direction>();
                rig.Town.GetPlanned(planned, turned);
                rig.Wait(25);
                foreach (KeyValuePair<int, Direction> old in before)
                    Assert.AreEqual(turned.TryGetValue(old.Key, out Direction now) ? now : old.Value,
                        rig.Town.Buildings.Single(b => b.Id == old.Key).Direction);
                Assert.AreEqual(before.Count + planned.Count, rig.Town.Buildings.Count);
                foreach (PlannedBuilding p in planned) Assert.AreEqual(p.Direction, rig.Town.BuildingAt(p.Cell).Direction);
            }
        }
    }
}
