using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class WorldTests
    {
        private static World NewWorld()
        {
            var map = new GridMap(8, 6);
            map.Block(new Cell(7, 5));
            return new World(map);
        }

        [Test]
        public void CellHoldsOnlyOneThing()
        {
            World world = NewWorld();
            int a = world.AddUnit(new Cell(1, 1));
            int b = world.AddUnit(new Cell(3, 1));
            var middle = new Cell(2, 1);

            Assert.Throws<ArgumentException>(() => world.AddUnit(new Cell(1, 1)));
            Assert.IsTrue(world.TryReserve(a, middle));
            Assert.IsFalse(world.TryReserve(b, middle));          // Önce ayıran alır
            Assert.IsFalse(world.CanWalk(b, new Cell(1, 1)));     // Eski hücre taşınana kadar dolu
            Assert.IsFalse(world.CanBuild(middle));
            Assert.IsFalse(world.CanBuild(new Cell(1, 1)));
            Assert.Throws<ArgumentException>(() => world.AddUnit(middle));

            world.CommitMove(a);
            Assert.AreEqual(middle, world.CellOf(a));
            Assert.AreEqual(a, world.UnitAt(middle));
            Assert.AreEqual(0, world.ReservedBy(middle));
            Assert.IsTrue(world.CanBuild(new Cell(1, 1)));
            Assert.IsFalse(world.CanBuild(middle));
        }

        [Test]
        public void TwoStepsReserveBothCellsAndReturningHomeWorks()
        {
            World world = NewWorld();
            int unit = world.AddUnit(new Cell(1, 1));
            Assert.IsTrue(world.TryReserve(unit, new Cell(2, 1)));
            Assert.IsTrue(world.TryReserve(unit, new Cell(1, 1))); // Git-gel: kendi hücresi ona açık
            Assert.IsFalse(world.CanBuild(new Cell(2, 1)));
            world.CommitMove(unit);
            Assert.AreEqual(unit, world.UnitAt(new Cell(1, 1)));
            Assert.IsTrue(world.CanBuild(new Cell(2, 1)));
            Assert.AreEqual(0, world.ReservedBy(new Cell(1, 1)));
        }

        [Test]
        public void LargeBuildingIsAllOrNothing()
        {
            World world = NewWorld();
            world.AddUnit(new Cell(3, 3));
            long version = world.Version;
            ulong hash = world.StateHash();
            Assert.AreEqual(0, world.TryBuild(new Cell(1, 1), 3, 3));  // Köşesinde birim var
            Assert.AreEqual(0, world.TryBuild(new Cell(6, 0), 3, 3));  // Haritadan taşıyor
            Assert.AreEqual(0, world.TryBuild(new Cell(-1, 0)));
            Assert.AreEqual(0, world.TryBuild(new Cell(5, 3), 3, 3));  // Engel var
            Assert.AreEqual(version, world.Version);
            Assert.IsTrue(hash == world.StateHash());

            int id = world.TryBuild(new Cell(0, 0), 3, 3);
            Assert.IsTrue(id > 0);
            for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++) Assert.AreEqual(id, world.BuildingAt(new Cell(x, y)));
            Assert.AreEqual(0, world.TryBuild(new Cell(2, 2)));
            Assert.IsTrue(world.TryGetBuilding(id, out Building building));
            Assert.AreEqual(3, building.Width);

            world.RemoveBuilding(id);
            Assert.IsTrue(hash == world.StateHash()); // Arkasında iz kalmaz
            Assert.IsTrue(world.CanBuild(new Cell(0, 0), 3, 3));
        }

        [Test]
        public void EveryChangeRaisesVersionAndRemovedUnitLeavesNothing()
        {
            World world = NewWorld();
            ulong empty = world.StateHash();
            var versions = new List<long> { world.Version };
            int unit = world.AddUnit(new Cell(0, 0));
            versions.Add(world.Version);
            world.TryReserve(unit, new Cell(1, 0));
            versions.Add(world.Version);
            world.CancelReservations(unit);
            versions.Add(world.Version);
            world.TryReserve(unit, new Cell(0, 1));
            versions.Add(world.Version);
            world.RemoveUnit(unit);
            versions.Add(world.Version);
            for (int i = 1; i < versions.Count; i++) Assert.IsTrue(versions[i] > versions[i - 1]);
            Assert.IsTrue(empty == world.StateHash());
            Assert.Throws<ArgumentException>(() => world.CellOf(unit));
        }

        [Test]
        public void PlayerCannotEnterBuildingOrReservedCell()
        {
            var world = new World(new GridMap(5, 5));
            var player = new Walker(world, new Cell(2, 2), 4);
            world.TryBuild(new Cell(3, 2));
            int mob = world.AddUnit(new Cell(2, 4));
            Assert.IsTrue(world.TryReserve(mob, new Cell(2, 3)));
            for (int i = 0; i < 60; i++) player.Tick(1, 0);
            for (int i = 0; i < 60; i++) player.Tick(0, 1);
            Assert.AreEqual(new Cell(2, 2), world.CellOf(player.Unit));
            Assert.AreEqual(2.5 - Walker.Radius, player.Position.X, 1e-6);
            Assert.AreEqual(2.5 - Walker.Radius, player.Position.Y, 1e-6);
        }

        [Test]
        public void VisitorHoldsCellsWithoutLivingInOne()
        {
            World world = NewWorld();
            ulong empty = world.StateHash();
            int visitor = world.AddVisitor();
            Assert.IsTrue(world.TryReserve(visitor, new Cell(1, 1)));
            Assert.IsTrue(world.TryReserve(visitor, new Cell(2, 1)));
            Assert.IsFalse(world.TryReserve(visitor, new Cell(7, 5))); // Engel
            Assert.IsFalse(world.CanBuild(new Cell(1, 1)));
            Assert.Throws<ArgumentException>(() => world.AddUnit(new Cell(2, 1)));
            Assert.Throws<InvalidOperationException>(() => world.CellOf(visitor));
            Assert.Throws<InvalidOperationException>(() => world.CommitMove(visitor));
            world.RemoveUnit(visitor);
            Assert.IsTrue(empty == world.StateHash());
        }

        [Test]
        public void WalkableBuildingFillsTheCellButLetsUnitsThrough()
        {
            World world = NewWorld();
            int unit = world.AddUnit(new Cell(1, 1));
            Assert.IsTrue(world.TryBuild(new Cell(2, 1), walkable: true) != 0);
            Assert.IsFalse(world.CanBuild(new Cell(2, 1)));
            Assert.AreEqual(0, world.TryBuild(new Cell(2, 1), walkable: true));
            Assert.IsTrue(world.TryReserve(unit, new Cell(2, 1)));
        }
    }
}
