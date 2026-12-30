using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Konmuş bantların yönünü değiştirmek: tık, tekerlek ve üstünden sürükleme.</summary>
    [TestFixture]
    public class BeltTurnTests
    {
        /// <summary>Oyunda yaşanan durum: hat merkezin altından sağa geçmiş, ucu boşta, bantlar cevher dolu.</summary>
        private static TownTestRig StuckLine()
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            map.AddOre(new Cell(2, 8));
            var rig = new TownTestRig(map: map);
            rig.Mine(2, 8);
            rig.DragBelts(new Cell(3, 8), new Cell(10, 8));
            rig.Wait(30);
            Assert.AreEqual(8, rig.OnBelts);
            Assert.AreEqual(0, rig.Town.Ledger.Delivered);
            Assert.IsFalse(rig.Town.HasOutlet(new Cell(10, 8), Direction.Right));
            return rig;
        }

        private static void CheckFlows(TownTestRig rig, int gold)
        {
            Assert.AreEqual(Direction.Up, rig.At(10, 8).Direction);
            Assert.IsTrue(rig.Town.HasOutlet(new Cell(10, 8), Direction.Up));
            rig.Wait(10);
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
            CheckFlows(rig, gold);
        }

        [Test]
        public void StuckLineIsFixedByClicksOnly()
        {
            TownTestRig rig = StuckLine();
            int gold = rig.Town.Gold;
            for (int i = 0; i < 3; i++) rig.Click(TownTool.Belt, 10, 8);
            Assert.AreEqual(3, rig.Town.Stats.Rotated);
            CheckFlows(rig, gold);
        }

        [Test]
        public void StuckLineIsFixedByWheelOnly()
        {
            TownTestRig rig = StuckLine();
            int gold = rig.Town.Gold;
            Assert.IsTrue(rig.Town.Rotate(new Cell(10, 8), -1));
            CheckFlows(rig, gold);
        }

        [Test]
        public void OnlyBeltsRotate()
        {
            var rig = new TownTestRig();
            rig.Mine(5, 10);
            Assert.IsFalse(rig.Town.Rotate(new Cell(5, 10), 1));
            Assert.IsFalse(rig.Town.Rotate(new Cell(10, 10), 1));
            Assert.IsFalse(rig.Town.Rotate(new Cell(15, 15), 1));
            Assert.IsFalse(rig.Town.Rotate(new Cell(-1, 0), 1));
            Assert.AreEqual(0, rig.Town.Stats.Rotated);
        }

        [Test]
        public void InterruptedClickDoesNotTurn()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 6, Direction.Right);
            rig.Press(6, 6);
            rig.Town.Interrupt();
            rig.Town.Release();
            Assert.AreEqual("6,6R", rig.Path);
        }

        [Test]
        public void DraggingOverLineReversesAllOfItAndIsFree()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(6, 3));
            int gold = rig.Town.Gold;
            rig.DragBelts(new Cell(6, 3), new Cell(3, 3));
            Assert.AreEqual("3,3L 4,3L 5,3L 6,3L", rig.Path);
            Assert.AreEqual(gold, rig.Town.Gold);
        }

        [Test]
        public void DragAlongLineContinuesPastItsEnd()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(5, 3));
            rig.DragBelts(new Cell(3, 3), new Cell(5, 3), new Cell(5, 5));
            Assert.AreEqual("3,3R 4,3R 5,3U 5,4U 5,5U", rig.Path);
        }

        [Test]
        public void CrossingTurnsTheCrossedBeltAndGoingBackRestoresIt()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 4), new Cell(5, 4));
            rig.Press(4, 3);
            rig.DragTo(4, 5);
            Assert.AreEqual("3,4R 4,4U 5,4R 4,3U 4,5U", rig.Path);
            rig.DragTo(4, 3);
            Assert.AreEqual(Direction.Right, rig.At(4, 4).Direction);
        }

        [Test]
        public void TurningKeepsOreOnEveryBelt()
        {
            TownTestRig rig = StuckLine();
            for (int i = 0; i < 40; i++)
            {
                rig.Click(TownTool.Belt, 3 + i * 5 % 8, 8);
                rig.Ticks(7); // Defteri her tikte denetler
            }
            Assert.AreEqual(0, rig.Town.Ledger.Removed);
        }
    }
}
