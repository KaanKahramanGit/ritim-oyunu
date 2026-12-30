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
    public class TownBuildTests
    {
        private static readonly Cell Ore = new Cell(5, 10);

        [Test]
        public void PlacementNeedsFreeGroundOreAndGold()
        {
            var rig = new TownTestRig(gold: 40);
            TownSim town = rig.Town;
            Assert.AreEqual(PlaceResult.Ok, town.CanPlace(BuildingKind.Mine, Ore));
            Assert.AreEqual(PlaceResult.NotOre, town.CanPlace(BuildingKind.Mine, new Cell(6, 10)));
            Assert.AreEqual(PlaceResult.Occupied, town.CanPlace(BuildingKind.Belt, new Cell(10, 10))); // Merkez
            Assert.AreEqual(PlaceResult.Occupied, town.CanPlace(BuildingKind.Belt, new Cell(1, 1)));   // Oyuncu
            Assert.AreEqual(PlaceResult.Outside, town.CanPlace(BuildingKind.Belt, new Cell(-1, 3)));

            rig.Build(TownTool.Mine, 5, 10);
            Assert.AreEqual(0, town.Gold);
            Assert.AreEqual(50, town.CostOf(BuildingKind.Mine));
            Assert.AreEqual(PlaceResult.NoGold, town.CanPlace(BuildingKind.Mine, new Cell(5, 11)));
            rig.Build(TownTool.Belt, 6, 10);
            rig.Build(TownTool.Belt, 5, 10);
            Assert.AreEqual(1, town.Stats.Correct);
            Assert.AreEqual(2, town.Stats.Refused);
            Assert.AreEqual(PlaceResult.NoGold, town.Log[1].Refusal);
            Assert.AreEqual(2, town.Buildings.Count); // Merkez ve maden
        }

        [Test]
        public void CellReservedByPlayerIsRefusedAndLeftCellIsFree()
        {
            var rig = new TownTestRig();
            rig.Session.Sim.Press(Direction.Right, rig.At(4, -20));
            rig.Session.AdvanceTo(rig.At(4));
            Assert.AreEqual(PlaceResult.Occupied, rig.Town.CanPlace(BuildingKind.Belt, new Cell(2, 1)));
            rig.Click(TownTool.Belt, new Cell(2, 1), 4, 10);
            rig.Click(TownTool.Belt, new Cell(1, 1), 4, 20); // Kararda oyuncu buradan çıkmış olur
            rig.RunThrough(4);
            Assert.AreEqual(ClickClass.Refused, rig.Resolved[0].Class);
            Assert.AreEqual(ClickClass.Correct, rig.Resolved[1].Class); // Konamayan tık vuruşu harcamaz
        }

        [TestCase(-81.0, false)]
        [TestCase(-80.0, true)]
        [TestCase(0.0, true)]
        [TestCase(80.0, true)]
        [TestCase(-250.0, false)]
        public void ClickIsJudgedLikeAStep(double ms, bool onBeat)
        {
            var rig = new TownTestRig();
            rig.Click(TownTool.Mine, Ore, 8, ms);
            rig.RunThrough(7);
            Assert.IsTrue(rig.Town.BuildingAt(Ore) == null);
            rig.RunThrough(8);
            Assert.AreEqual(onBeat, rig.Town.BuildingAt(Ore).IsDone);
            Assert.AreEqual(onBeat ? 1 : 0, rig.Town.Stats.Correct);
            Assert.AreEqual(onBeat ? 0 : 1, rig.Town.Stats.Wrong);
        }

        [Test]
        public void ClickJustAfterWindowBelongsToNextBeat()
        {
            var rig = new TownTestRig();
            rig.Click(TownTool.Mine, Ore, 8, 81);
            rig.RunThrough(8);
            Assert.IsTrue(rig.Town.BuildingAt(Ore) == null);
            rig.RunThrough(9);
            Assert.IsFalse(rig.Town.BuildingAt(Ore).IsDone);
        }

        [TestCase(90.0)]
        [TestCase(150.0)]
        public void ClassificationFollowsTempoChange(double bpm)
        {
            foreach (double ms in new[] { -81.0, -80, 0, 80, 81 })
            for (long beat = 7; beat <= 14; beat++) // Değişim 8'de başlar, 12'de biter
            {
                var clock = new BeatClock(new TempoMap());
                clock.Map.AddChange(8, bpm, 4);
                var rig = new TownTestRig(clock: clock);
                rig.Click(TownTool.Mine, Ore, beat, ms);
                rig.RunThrough(beat + 1);
                BuildClick click = rig.Resolved.Single();
                Assert.AreEqual(Math.Abs(ms) <= 80 ? ClickClass.Correct : ClickClass.Wrong, click.Class);
                Assert.AreEqual(ms > 80 ? beat + 1 : beat, click.Judgement.Cycle);
            }
        }

        [Test]
        public void WindowFollowsMovementSettings()
        {
            var rig = new TownTestRig();
            rig.Session.RequestSettings(new MoveSettings(0.050));
            rig.RunThrough(4);
            rig.Click(TownTool.Mine, Ore, 8, 60);
            rig.RunThrough(9);
            Assert.AreEqual(1, rig.Town.Stats.Wrong);
        }

        [Test]
        public void OneBuildingPerBeatAndExtraClicksAreFree()
        {
            var rig = new TownTestRig();
            rig.Click(TownTool.Mine, Ore, 8, -200);
            rig.Click(TownTool.Mine, new Cell(5, 11), 8, 0);
            rig.Click(TownTool.Belt, new Cell(6, 11), 8, 70);
            rig.Click(TownTool.Demolish, Ore, 8, 75);
            rig.RunThrough(12);
            Assert.AreEqual(2, rig.Town.Buildings.Count);
            Assert.AreEqual(960, rig.Town.Gold);
            Assert.AreEqual(1, rig.Town.Stats.Wrong);
            Assert.AreEqual(3, rig.Town.Stats.Ignored);
            Assert.AreEqual(0, rig.Town.Stats.Correct);
        }

        [Test]
        public void ClicksOfSkippedBeatsKeepTheirOwnBeats()
        {
            var rig = new TownTestRig();
            rig.Click(TownTool.Mine, Ore, 8);
            rig.Click(TownTool.Mine, new Cell(5, 11), 9);
            rig.RunThrough(20); // Tek karede
            Assert.AreEqual(2, rig.Town.Stats.Correct);
            Assert.AreEqual(3, rig.Town.Buildings.Count);
        }

        [Test]
        public void ScaffoldFinishesAfterFourBeatsAndMineStartsThen()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 10, Direction.Right);
            rig.Click(TownTool.Mine, Ore, 8, -150);
            rig.RunThrough(11);
            Assert.IsFalse(rig.Town.BuildingAt(Ore).IsDone);
            Assert.IsFalse(rig.World.CanWalk(1, Ore));
            rig.RunThrough(12);
            Assert.IsTrue(rig.Town.BuildingAt(Ore).IsDone);
            rig.RunThrough(15);
            Assert.AreEqual(0, rig.Town.Ledger.Mined);
            rig.RunThrough(16);
            Assert.AreEqual(1, rig.Town.Ledger.Mined);
        }

        [Test]
        public void ScaffoldBeltCarriesNothing()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 10, Direction.Right);
            rig.Build(TownTool.Mine, 5, 10); // 5. vuruş: ilk cevher 9'da
            rig.Click(TownTool.Belt, new Cell(7, 10), 9, -150);
            rig.RunThrough(12);
            Assert.IsTrue(rig.Town.BuildingAt(new Cell(6, 10)).Item != null);
            Assert.IsTrue(rig.Town.BuildingAt(new Cell(7, 10)).Item == null);
            rig.RunThrough(13);
            Assert.IsTrue(rig.Town.BuildingAt(new Cell(7, 10)).Item != null);
        }

        [Test]
        public void BuildingNeverTouchesMovement()
        {
            string Walk(bool build)
            {
                var rig = new TownTestRig();
                var steps = new Random(3);
                var clicks = new Random(4);
                for (long beat = 4; beat < 100; beat++)
                {
                    var direction = (Direction)steps.Next(4);
                    double ms = steps.Next(-200, 200);
                    rig.Session.Sim.Press(direction, rig.At(beat, ms));
                    rig.Session.Sim.Release(direction, rig.At(beat, ms + 60));
                    // Bantlar oyuncunun yolunun üstüne de konur
                    if (build) rig.Click(TownTool.Belt, new Cell(clicks.Next(9), clicks.Next(9)), beat, clicks.Next(-240, 240));
                    rig.RunThrough(beat);
                }
                MoveStats s = rig.Session.Sim.Stats;
                Assert.IsTrue(s.Correct > 10 && s.Wrong > 10);
                Assert.AreEqual(build, rig.Town.Stats.Correct > 10 && rig.Town.Stats.Wrong > 10);
                return $"{s.Correct} {s.Wrong} {s.Walk} {s.Ignored} {s.HoldSteps} {rig.Session.Sim.Cell} " +
                       string.Join(",", rig.Session.Sim.Log.Select(p => p.Class + ":" + p.ResolvedAt.ToString("R")));
            }

            Assert.AreEqual(Walk(false), Walk(true));
        }

        [Test]
        public void PlayerWalksOverBeltsButNotMinesOrCentre()
        {
            var rig = new TownTestRig();
            rig.Belt(2, 1, Direction.Up);
            Assert.IsTrue(rig.World.CanWalk(1, new Cell(2, 1)));
            Assert.IsFalse(rig.World.CanBuild(new Cell(2, 1)));
            Assert.AreEqual(0, rig.World.TryBuild(new Cell(2, 1), walkable: true));
            Assert.IsFalse(rig.World.CanWalk(1, new Cell(9, 9)));
            rig.Build(TownTool.Mine, 5, 10);
            Assert.IsFalse(rig.World.CanWalk(1, Ore));

            rig.Session.Sim.Press(Direction.Right, rig.At(rig.Beat));
            rig.Session.Sim.Release(Direction.Right, rig.At(rig.Beat, 20));
            rig.RunThrough(rig.Beat++);
            Assert.AreEqual(new Cell(2, 1), rig.Session.Sim.Cell);
            rig.Build(TownTool.Demolish, 2, 1); // Üstünde oyuncu varken de yıkılır
            Assert.AreEqual(1, rig.World.UnitAt(new Cell(2, 1)));
            Assert.AreEqual(0, rig.World.BuildingAt(new Cell(2, 1)));
        }

        [Test]
        public void DemolishRefundsWhatWasPaid()
        {
            var rig = new TownTestRig(gold: 200);
            rig.Build(TownTool.Mine, 5, 10); // 40
            rig.Build(TownTool.Mine, 5, 11); // 50
            rig.Build(TownTool.Demolish, 5, 10);
            Assert.AreEqual(150, rig.Town.Gold);
            Assert.AreEqual(50, rig.Town.CostOf(BuildingKind.Mine));
            rig.Build(TownTool.Demolish, 5, 11);
            rig.Build(TownTool.Demolish, 5, 11);
            rig.Build(TownTool.Demolish, 10, 10); // Merkez yıkılmaz
            Assert.AreEqual(200, rig.Town.Gold);
            Assert.AreEqual(2, rig.Town.Stats.Demolished);
            Assert.AreEqual(2, rig.Town.Stats.Refused);
            Assert.AreEqual(2, rig.Town.Stats.Correct); // Yıkım yargıya girmez
        }

        // ---- Sürükleme ----

        private static string Path(TownTestRig rig) =>
            string.Join(" ", rig.Town.Buildings.Where(b => b.Kind == BuildingKind.Belt)
                .Select(b => $"{b.Cell.X},{b.Cell.Y}{b.Direction.ToString()[0]}"));

        [Test]
        public void DragLaysOneConnectedCellPerBeat()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4, 200)); // Vuruş dışı
            rig.Town.DragTo(new Cell(6, 3), rig.At(5));
            rig.Town.DragTo(new Cell(6, 5), rig.At(5, 60));
            rig.Town.Release(rig.At(5, 70));
            for (int beat = 5; beat <= 10; beat++)
            {
                rig.RunThrough(beat);
                Assert.AreEqual(beat - 4, rig.Town.Buildings.Count - 1);
            }
            Assert.AreEqual("3,3R 4,3R 5,3R 6,3U 6,4U 6,5U", Path(rig));
            rig.RunThrough(12);
            Assert.AreEqual(6, rig.Town.Buildings.Count - 1);
            Assert.IsTrue(rig.Town.Buildings.All(b => b.IsDone));
            Assert.AreEqual(0, rig.Town.Stats.Correct + rig.Town.Stats.Wrong);
            Assert.AreEqual(6, rig.Town.Stats.DragBelts);
            Assert.AreEqual(ClickClass.Drag, rig.Resolved.Single().Class);
        }

        [Test]
        public void DiagonalJumpIsFilledWithoutDiagonals()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(2, 3), new Cell(6, 8));
            var cells = rig.Town.Buildings.Skip(1).ToList();
            Assert.AreEqual(10, cells.Count);
            for (int i = 1; i < cells.Count; i++)
                Assert.AreEqual(cells[i].Cell, cells[i - 1].Cell.Neighbour(cells[i - 1].Direction));
        }

        [Test]
        public void GoingBackRemovesWaitingCellsButKeepsLaidOnes()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(8, 3), rig.At(4, 10));
            rig.RunThrough(5); // 3 ve 4 kondu
            rig.Town.DragTo(new Cell(3, 3), rig.At(6, -100));
            rig.Town.DragTo(new Cell(4, 5), rig.At(6, -50)); // 4'ten yukarı
            rig.Town.Release(rig.At(6));
            rig.RunThrough(12);
            Assert.AreEqual("3,3R 4,3U 4,4U 4,5U", Path(rig));
        }

        [Test]
        public void DragFromMineToCentreConnects()
        {
            var rig = new TownTestRig();
            rig.Build(TownTool.Mine, 5, 10);
            rig.DragBelts(Ore, new Cell(10, 10));
            Assert.AreEqual("6,10R 7,10R 8,10R", Path(rig));
            rig.Wait(12);
            Assert.IsTrue(rig.Town.Ledger.Delivered >= 2);
        }

        [Test]
        public void DragTurnsBeltItLeavesButNotLineItJoins()
        {
            var rig = new TownTestRig();
            rig.DragBelts(new Cell(3, 3), new Cell(6, 3));
            rig.DragBelts(new Cell(6, 3), new Cell(6, 5));   // Uç döner
            rig.DragBelts(new Cell(4, 3), new Cell(4, 4));   // Hattın ortası da döner
            rig.DragBelts(new Cell(3, 6), new Cell(3, 4), new Cell(3, 3)); // Var olan hatta birleşir
            Assert.AreEqual("3,3R 4,3U 5,3R 6,3U 6,4U 6,5U 4,4U 3,6D 3,5D 3,4D", Path(rig));
        }

        [Test]
        public void SlowDragTurnsAlreadyLaidCorner()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(4, 3), rig.At(5));
            rig.RunThrough(7);
            Assert.AreEqual("3,3R 4,3R", Path(rig));
            rig.Town.DragTo(new Cell(4, 4), rig.At(8));
            rig.RunThrough(8);
            Assert.AreEqual("3,3R 4,3U 4,4U", Path(rig));
        }

        [Test]
        public void DragStopsWithoutGoldAndClearCancelsQueue()
        {
            var rig = new TownTestRig(gold: 3);
            rig.DragBelts(new Cell(3, 3), new Cell(9, 3));
            Assert.AreEqual(3, rig.Town.Buildings.Count - 1);
            Assert.AreEqual(0, rig.Town.Gold);

            rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(9, 3), rig.At(4, 10));
            rig.Town.Clear(rig.At(6));
            rig.RunThrough(12);
            Assert.AreEqual(2, rig.Town.Buildings.Count - 1);
        }

        [Test]
        public void QueueWaitsForPlayerStandingInTheWay()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(1, 0), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(1, 2), rig.At(4, 10));
            rig.Town.Release(rig.At(4, 20));
            rig.RunThrough(8);
            Assert.AreEqual("1,0U", Path(rig));
            rig.Session.Sim.Press(Direction.Right, rig.At(9));
            rig.Session.Sim.Release(Direction.Right, rig.At(9, 20));
            rig.RunThrough(10);
            Assert.AreEqual("1,0U 1,1U 1,2U", Path(rig));
        }

        [Test]
        public void ClickGoesBeforeQueueInItsBeat()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(6, 3), rig.At(4, 10));
            rig.Town.Release(rig.At(4, 20));
            rig.Click(TownTool.Mine, Ore, 5);
            rig.RunThrough(5);
            Assert.AreEqual(3, rig.Town.Buildings.Count); // Merkez, ilk bant, maden
            rig.RunThrough(8);
            Assert.AreEqual(6, rig.Town.Buildings.Count);
        }

        [Test]
        public void HeldClickIsJudgedOnReleaseAndInterruptIsNotCounted()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.RunThrough(6);
            Assert.AreEqual(0, rig.Resolved.Count);
            Assert.IsTrue(rig.Town.BuildingAt(new Cell(3, 3)) != null); // Bina beklemez
            rig.Town.Release(rig.At(7));
            rig.Town.Press(TownTool.Belt, new Cell(3, 5), Direction.Up, rig.At(8, 150));
            rig.Town.Interrupt(rig.At(8, 200));
            rig.RunThrough(9);
            Assert.AreEqual(ClickClass.Correct, rig.Resolved[0].Class);
            Assert.AreEqual(ClickClass.Cancelled, rig.Resolved[1].Class);
            Assert.AreEqual(0, rig.Town.Stats.Wrong);
        }

        [Test]
        public void SingleBeltPrefersCentreThenFlowThenJoiningThenGivenDirection()
        {
            var rig = new TownTestRig();
            rig.Belt(6, 6, Direction.Right);
            Assert.AreEqual(Direction.Right, rig.Town.SuggestDirection(new Cell(8, 10), Direction.Up));
            Assert.AreEqual(Direction.Down, rig.Town.SuggestDirection(new Cell(10, 12), Direction.Left));
            Assert.AreEqual(Direction.Down, rig.Town.SuggestDirection(new Cell(6, 7), Direction.Left));
            Assert.AreEqual(Direction.Right, rig.Town.SuggestDirection(new Cell(7, 6), Direction.Left)); // Akışı sürdürür
            rig.Belt(7, 7, Direction.Up);
            Assert.AreEqual(Direction.Right, rig.Town.SuggestDirection(new Cell(7, 6), Direction.Up));   // Katılmadan önce gelir
            rig.Belt(8, 6, Direction.Left);
            Assert.AreEqual(Direction.Up, rig.Town.SuggestDirection(new Cell(7, 6), Direction.Down));    // Önü kapalı: katıl
            Assert.AreEqual(Direction.Left, rig.Town.SuggestDirection(new Cell(15, 15), Direction.Left));
        }

        [Test]
        public void PlannedPathMatchesWhatIsLaid()
        {
            var rig = new TownTestRig();
            rig.Town.Press(TownTool.Belt, new Cell(3, 3), Direction.Up, rig.At(4));
            rig.Town.DragTo(new Cell(6, 3), rig.At(4, 10));
            rig.Town.DragTo(new Cell(5, 6), rig.At(4, 20));
            var planned = new List<PlannedBuilding>();
            ulong before = rig.Town.StateHash();
            rig.Town.GetPlanned(planned);
            Assert.IsTrue(before == rig.Town.StateHash());
            string expected = string.Join(" ", planned.Select(p => $"{p.Cell.X},{p.Cell.Y}{p.Direction.ToString()[0]}"));
            rig.Town.Release(rig.At(4, 30));
            rig.RunThrough(20);
            Assert.AreEqual(expected, Path(rig));
        }
    }
}
