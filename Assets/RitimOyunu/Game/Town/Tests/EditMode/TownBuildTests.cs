using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    [TestFixture]
    public class TownBuildTests
    {
        [Test]
        public void PlacementNeedsFreeGroundOreAndGold()
        {
            var rig = new TownTestRig(gold: 40);
            TownSim town = rig.Town;
            Assert.AreEqual(PlaceResult.Ok, town.CanPlace(BuildingKind.Mine, new Cell(5, 10)));
            Assert.AreEqual(PlaceResult.NotOre, town.CanPlace(BuildingKind.Mine, new Cell(6, 10)));
            Assert.AreEqual(PlaceResult.Occupied, town.CanPlace(BuildingKind.Belt, new Cell(10, 10))); // Merkez
            Assert.AreEqual(PlaceResult.Occupied, town.CanPlace(BuildingKind.Belt, new Cell(1, 1)));   // Karakter
            Assert.AreEqual(PlaceResult.Outside, town.CanPlace(BuildingKind.Belt, new Cell(-1, 3)));

            rig.Mine(5, 10);
            Assert.AreEqual(0, town.Gold);
            Assert.AreEqual(50, town.CostOf(BuildingKind.Mine));
            Assert.AreEqual(PlaceResult.NoGold, town.CanPlace(BuildingKind.Mine, new Cell(5, 11)));
            rig.Click(TownTool.Belt, 6, 10);
            rig.Click(TownTool.Belt, 5, 10); // Madene bant tıkı
            rig.Click(TownTool.Mine, 1, 1);
            Assert.AreEqual(1, town.Stats.Placed);
            Assert.AreEqual(3, town.Stats.Refused);
            Assert.AreEqual(PlaceResult.NoGold, rig.Events[1].Refusal);
            Assert.AreEqual(PlaceResult.Occupied, rig.Events[2].Refusal);
            Assert.AreEqual(2, town.Buildings.Count); // Merkez ve maden
        }

        [Test]
        public void BuildingIsReadyAtOnceWithoutAnyTime()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Mine, new Cell(5, 10), Direction.Right);
            Assert.AreEqual(0, rig.Game.Clock.Tick);
            Assert.IsTrue(rig.At(5, 10) != null);
            Assert.IsFalse(rig.World.CanWalk(rig.Game.Player.Unit, new Cell(5, 10)));
            rig.Press(6, 10);
            Assert.IsTrue(rig.At(6, 10) != null); // Tuş bırakılmadan
            rig.Ticks(120);                       // Tam üretim süresi sonunda ilk cevher
            Assert.AreEqual(1, rig.Town.Ledger.Mined);
        }

        [Test]
        public void ManyBuildingsFitInTheSameInstant()
        {
            var rig = new TownTestRig();
            for (int x = 3; x < 13; x++) rig.Click(TownTool.Belt, x, 3);
            rig.Mine(5, 10);
            rig.Mine(5, 11);
            rig.Click(TownTool.Demolish, 3, 3);
            Assert.AreEqual(12, rig.Town.Stats.Placed);
            Assert.AreEqual(1, rig.Town.Stats.Demolished);
            Assert.AreEqual(0, rig.Game.Clock.Tick);
        }

        [Test]
        public void DemolishRefundsWhatWasPaid()
        {
            var rig = new TownTestRig(gold: 200);
            rig.Mine(5, 10); // 40
            rig.Mine(5, 11); // 50
            rig.Click(TownTool.Demolish, 5, 10);
            Assert.AreEqual(150, rig.Town.Gold);
            Assert.AreEqual(50, rig.Town.CostOf(BuildingKind.Mine));
            rig.Click(TownTool.Demolish, 5, 11);
            rig.Click(TownTool.Demolish, 5, 11);
            rig.Click(TownTool.Demolish, 10, 10); // Merkez yıkılmaz
            Assert.AreEqual(200, rig.Town.Gold);
            Assert.AreEqual(2, rig.Town.Stats.Demolished);
            Assert.AreEqual(2, rig.Town.Stats.Refused);
        }

        // ---- Sürükleme ----

        [Test]
        public void FastDragSkipsNoCell()
        {
            var rig = new TownTestRig();
            rig.Press(3, 3);
            rig.DragTo(18, 3); // Tek karede 15 hücre
            Assert.AreEqual("3,3R 4,3R 5,3R 6,3R 7,3R 8,3R 9,3R 10,3R 11,3R 12,3R 13,3R 14,3R 15,3R 16,3R 17,3R 18,3R", rig.Path);
            Assert.AreEqual(0, rig.Game.Clock.Tick);
            Assert.AreEqual(1000 - 16, rig.Town.Gold);
        }

        [Test]
        public void DragFollowsMouseCellByCell()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(6, 3), new Cell(6, 5));
            Assert.AreEqual("3,3R 4,3R 5,3R 6,3U 6,4U 6,5U", rig.Path);
        }

        [TestCase(2, 3, 6, 8)]
        [TestCase(18, 17, 3, 14)]
        [TestCase(12, 2, 4, 6)]
        [TestCase(3, 16, 19, 18)]
        public void DiagonalJumpIsFilledWithoutDiagonals(int fromX, int fromY, int toX, int toY)
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(fromX, fromY), new Cell(toX, toY));
            List<TownBuilding> belts = rig.Town.Buildings.Skip(1).ToList();
            int dx = System.Math.Abs(toX - fromX), dy = System.Math.Abs(toY - fromY);
            Assert.AreEqual(dx + dy + 1, belts.Count);
            for (int i = 1; i < belts.Count; i++)
                Assert.AreEqual(belts[i].Cell, belts[i - 1].Cell.Neighbour(belts[i - 1].Direction));
            // Aradaki hücreler farenin çizdiği düz çizgiden uzaklaşmaz
            foreach (TownBuilding b in belts)
                Assert.LessOrEqual(System.Math.Abs((b.Cell.X - fromX) * (toY - fromY) - (b.Cell.Y - fromY) * (toX - fromX)) /
                                   System.Math.Sqrt(dx * dx + dy * dy), 0.75);
        }

        [Test]
        public void GoingBackKeepsLaidBeltsAndBranchesWhereMouseTurns()
        {
            var rig = new TownTestRig();
            rig.Press(3, 3);
            rig.DragTo(8, 3);
            rig.DragTo(4, 3);
            Assert.AreEqual("3,3R 4,3R 5,3R 6,3R 7,3R 8,3R", rig.Path); // Titreyen el hattı bozmaz
            rig.DragTo(4, 5);
            rig.Town.Release();
            Assert.AreEqual("3,3R 4,3U 5,3R 6,3R 7,3R 8,3R 4,4U 4,5U", rig.Path);

            rig = new TownTestRig();
            rig.Press(3, 3);
            rig.DragTo(5, 3);
            rig.DragTo(5, 5);
            rig.DragTo(5, 3); // Köşeye geri dönüş, köşenin bağlantısını koparmaz
            Assert.AreEqual("3,3R 4,3R 5,3U 5,4U 5,5U", rig.Path);
        }

        [Test]
        public void DragFromMineToCentreConnectsAndIgnoresMouseInsideCentre()
        {
            var rig = new TownTestRig();
            rig.Mine(5, 10);
            rig.DragBelts(new Cell(5, 10), new Cell(10, 10), new Cell(9, 11), new Cell(10, 9), new Cell(9, 9));
            Assert.AreEqual("6,10R 7,10R 8,10R", rig.Path);
            rig.Wait(6);
            Assert.AreEqual(2, rig.Town.Ledger.Delivered);
        }

        [Test]
        public void DragTurnsBeltItLeavesButNotLineItJoins()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(6, 3));
            rig.DragBelts(new Cell(6, 3), new Cell(6, 5));   // Uç döner
            rig.DragBelts(new Cell(4, 3), new Cell(4, 4));   // Hattın ortası da döner
            rig.DragBelts(new Cell(3, 6), new Cell(3, 4), new Cell(3, 3)); // Var olan hatta birleşir
            Assert.AreEqual("3,3R 4,3U 5,3R 6,3U 6,4U 6,5U 4,4U 3,6D 3,5D 3,4D", rig.Path);
        }

        [Test]
        public void DragStopsWhenGoldRunsOut()
        {
            var rig = new TownTestRig(gold: 3);
            rig.Press(3, 3);
            rig.DragTo(9, 3);
            Assert.AreEqual("3,3R 4,3R 5,3R", rig.Path);
            Assert.AreEqual(0, rig.Town.Gold);
            Assert.AreEqual(PlaceResult.NoGold, rig.Events.Last().Refusal);
            rig.DragTo(12, 3); // Bu yol bitti
            rig.Town.Release();
            Assert.AreEqual(1, rig.Town.Stats.Refused);
        }

        [Test]
        public void PressedBeltIsLaidImmediatelyAndInterruptDoesNotUndoIt()
        {
            var rig = new TownTestRig();
            rig.Press(3, 3, Direction.Up);
            rig.Town.Interrupt();
            rig.DragTo(6, 3);
            Assert.AreEqual("3,3U", rig.Path);
        }

        [Test]
        public void SingleBeltPrefersCentreThenFlowThenJoiningThenGivenDirection()
        {
            var rig = new TownTestRig();
            Direction Suggest(int x, int y, Direction otherwise) => rig.Town.SuggestDirection(new Cell(x, y), otherwise);
            rig.Belt(6, 6, Direction.Right);
            Assert.AreEqual(Direction.Right, Suggest(8, 10, Direction.Up));
            Assert.AreEqual(Direction.Down, Suggest(10, 12, Direction.Left));
            Assert.AreEqual(Direction.Down, Suggest(6, 7, Direction.Left));
            Assert.AreEqual(Direction.Right, Suggest(7, 6, Direction.Left)); // Akışı sürdürür
            rig.Belt(7, 7, Direction.Up);
            Assert.AreEqual(Direction.Right, Suggest(7, 6, Direction.Up));   // Katılmadan önce gelir
            rig.Belt(8, 6, Direction.Left);
            Assert.AreEqual(Direction.Up, Suggest(7, 6, Direction.Down));    // Önü kapalı: katıl
            Assert.AreEqual(Direction.Left, Suggest(15, 15, Direction.Left));
        }

        // ---- Karakter ----

        [Test]
        public void NothingCanBeBuiltOnAnyCellThePlayerTouches()
        {
            var rig = new TownTestRig { WalkX = 1 };
            rig.Ticks(6); // 0,4 hücre: gövde iki hücreye birden değer
            Assert.AreEqual(PlaceResult.Occupied, rig.Town.CanPlace(BuildingKind.Belt, new Cell(1, 1)));
            Assert.AreEqual(PlaceResult.Occupied, rig.Town.CanPlace(BuildingKind.Belt, new Cell(2, 1)));
            Assert.AreEqual(PlaceResult.Ok, rig.Town.CanPlace(BuildingKind.Belt, new Cell(1, 2)));
            rig.Ticks(9); // Tam (2, 1)
            Assert.AreEqual(PlaceResult.Ok, rig.Town.CanPlace(BuildingKind.Belt, new Cell(1, 1)));
        }

        [Test]
        public void DraggedLineThroughPlayerIsCompletedWhenHeLeaves()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(1, 0), new Cell(1, 4));
            Assert.AreEqual("1,0U 1,2U 1,3U 1,4U", rig.Path);
            var planned = new List<PlannedBelt>();
            rig.Town.GetPlanned(planned);
            Assert.AreEqual(new Cell(1, 1), planned.Single().Cell);
            rig.Wait(1);
            Assert.AreEqual("1,0U 1,2U 1,3U 1,4U", rig.Path);
            rig.WalkX = 1;
            rig.Wait(0.5);
            Assert.AreEqual("1,0U 1,2U 1,3U 1,4U 1,1U", rig.Path);
            rig.Town.GetPlanned(planned);
            Assert.AreEqual(0, planned.Count);
        }

        [Test]
        public void HeldLineIsAlsoCompletedAndRightClickCancelsWaiting()
        {
            var rig = new TownTestRig { WalkX = 1 };
            rig.Press(1, 0);
            rig.DragTo(1, 3);
            rig.Wait(0.5);
            Assert.AreEqual("1,0U 1,2U 1,3U 1,1U", rig.Path);

            rig = new TownTestRig { WalkX = 1 };
            rig.DragBelts(new Cell(1, 0), new Cell(1, 3));
            rig.Town.Clear();
            rig.Wait(0.5);
            Assert.AreEqual("1,0U 1,2U 1,3U", rig.Path);
        }

        [Test]
        public void DemolishClickCancelsWaitingPath()
        {
            var rig = new TownTestRig { WalkX = 1 };
            rig.Ticks(6); // Gövde (1, 1) ve (2, 1)'e değer
            rig.WalkX = 0;
            rig.DragBelts(new Cell(0, 1), new Cell(3, 1));
            var planned = new List<PlannedBelt>();
            rig.Town.GetPlanned(planned);
            Assert.AreEqual(2, planned.Count);
            int gold = rig.Town.Gold;
            rig.Click(TownTool.Demolish, 1, 1);
            Assert.AreEqual(0, rig.Town.Stats.Refused);
            rig.Town.GetPlanned(planned);
            Assert.AreEqual(0, planned.Count); // Yolun bekleyen bütün hücreleri
            rig.WalkX = 1;
            rig.Wait(2);
            Assert.AreEqual(gold, rig.Town.Gold);
            Assert.AreEqual("0,1R 3,1R", rig.Path);
            rig.Click(TownTool.Demolish, 1, 1); // Artık gerçekten boş
            Assert.AreEqual(1, rig.Town.Stats.Refused);
        }

        [Test]
        public void WaitingBeltThatCannotBePaidIsReported()
        {
            var rig = new TownTestRig(gold: 4);
            rig.DragBelts(new Cell(1, 0), new Cell(1, 2));
            rig.DragBelts(new Cell(10, 2), new Cell(11, 2)); // Son altınlar başka yere gitti
            Assert.AreEqual(0, rig.Town.Gold);
            Assert.AreEqual(0, rig.Town.Stats.Refused);
            rig.WalkX = 1;
            rig.Wait(1);
            Assert.AreEqual(1, rig.Town.Stats.Refused);
            Assert.AreEqual(PlaceResult.NoGold, rig.Events.Last().Refusal);
            Assert.AreEqual(new Cell(1, 1), rig.Events.Last().Cell);
        }

        [Test]
        public void NewLineTakesOverWaitingCell()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(1, 0), new Cell(1, 3));
            rig.DragBelts(new Cell(0, 1), new Cell(3, 1));
            var planned = new List<PlannedBelt>();
            rig.Town.GetPlanned(planned);
            Assert.AreEqual(Direction.Right, planned.Single().Direction);
            rig.WalkX = 1;
            rig.Wait(1);
            Assert.AreEqual(Direction.Right, rig.At(1, 1).Direction);
        }

        [Test]
        public void PlayerWalksOverBeltsButNotIntoMines()
        {
            var map = new TownMap(new GridMap(12, 12), new Cell(8, 8), new Cell(1, 1));
            map.AddOre(new Cell(5, 1));
            var rig = new TownTestRig(map: map) { WalkX = 1 };
            rig.DragBelts(new Cell(2, 1), new Cell(4, 1));
            rig.Mine(5, 1);
            rig.Wait(3);
            Assert.AreEqual(4.5 - Walker.Radius, rig.Game.Player.Position.X, 1e-6);
            Assert.IsFalse(rig.World.CanBuild(new Cell(4, 1)));
            rig.Click(TownTool.Demolish, 4, 1); // Üstünde karakter varken de yıkılır
            Assert.AreEqual(0, rig.World.BuildingAt(new Cell(4, 1)));
            rig.Click(TownTool.Demolish, 5, 1);
            rig.Wait(0.5);
            Assert.IsTrue(rig.Game.Player.Position.X > 5); // Yol açılınca kaldığı yerden yürür
        }

        [Test]
        public void PlayerSurroundedByMinesIsFreedByDemolishing()
        {
            var map = new TownMap(new GridMap(12, 12), new Cell(8, 8), new Cell(3, 3));
            for (int x = 1; x < 6; x++)
            for (int y = 1; y < 6; y++) map.AddOre(new Cell(x, y));
            var rig = new TownTestRig(gold: 5000, map: map);
            for (int x = 1; x < 6; x++)
            for (int y = 1; y < 6; y++) rig.Click(TownTool.Mine, x, y);
            Assert.AreEqual(24, rig.Town.MineCount); // Karakterin hücresi boş kaldı
            for (int i = 0; i < 16; i++)
            {
                rig.WalkX = System.Math.Cos(i * 2.4);
                rig.WalkY = System.Math.Sin(i * 2.4);
                rig.Wait(0.3);
            }
            rig.Click(TownTool.Demolish, 4, 3);
            rig.Click(TownTool.Demolish, 5, 3);
            rig.WalkX = 1;
            rig.WalkY = 0;
            rig.Wait(1);
            Assert.IsTrue(rig.Game.Player.Position.X > 5.5);
        }
    }
}
