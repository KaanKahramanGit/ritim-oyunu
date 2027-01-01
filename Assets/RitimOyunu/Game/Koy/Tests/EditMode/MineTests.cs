using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Maden binası ve oda sahibinden gelen köyün kopyası.</summary>
    [TestFixture]
    public sealed class MineTests
    {
        private sealed class Store : IBaseStore
        {
            public int Wood = 1000, Stone = 1000;
            public bool TrySpend(int wood, int stone, int gold) { if (Wood < wood || Stone < stone) return false; Wood -= wood; Stone -= stone; return true; }
            public void ReturnWood(int wood) => Wood += wood;
        }

        private readonly BaseSettings _set = new BaseSettings();
        private static void Run(Mines mines, double seconds) { for (int i = 0; i < seconds * WorldClock.TicksPerSecond + 1; i++) mines.Tick(); }

        [Test]
        public void MineNeedsABaseADepositAndResources()
        {
            var mines = new Mines(_set); var full = new GoldDeposit(_set, 0); var empty = new GoldDeposit(_set, 0); empty.Take(int.MaxValue);
            var store = new Store();
            Assert.AreEqual(MineResult.NoBase, mines.TryBuild(3, full, false, store));
            Assert.AreEqual(MineResult.Empty, mines.TryBuild(4, empty, true, store));
            Assert.AreEqual(MineResult.NoResources, mines.TryBuild(3, full, true, new Store { Wood = _set.MineWood - 1 }));
            Assert.AreEqual(1000, store.Wood);
            Assert.AreEqual(MineResult.Ok, mines.TryBuild(3, full, true, store));
            Assert.AreEqual(1000 - _set.MineWood, store.Wood);
            Assert.AreEqual(1000 - _set.MineStone, store.Stone);
            Assert.AreEqual(MineResult.Taken, mines.TryBuild(3, full, true, store));
        }

        [Test]
        public void MineFillsItsOwnStoreAndStopsWhenFull()
        {
            var mines = new Mines(_set); var deposit = new GoldDeposit(_set, 0);
            mines.TryBuild(0, deposit, true, new Store());
            Mine mine = mines.At(0);
            Run(mines, _set.MineBuildSeconds - 1);
            Assert.IsFalse(mine.IsDone);
            Run(mines, 1);
            Assert.IsTrue(mine.IsDone);
            Assert.AreEqual(0, mine.Stored);
            Run(mines, _set.MineSeconds * 10);
            Assert.AreEqual(10, mine.Stored);
            Assert.AreEqual(deposit.Max - 10, deposit.Left);
            Run(mines, _set.MineSeconds * (_set.MineStore + 20));
            Assert.AreEqual(_set.MineStore, mine.Stored);
            Assert.AreEqual(deposit.Max - _set.MineStore, deposit.Left); // Beklemekle artmaz

            Assert.AreEqual(30, mines.Take(mine, 30));
            Assert.AreEqual(20, mines.Take(mine, 50));
            Assert.AreEqual(0, mines.Take(mine, 50));
        }

        [Test]
        public void MineStopsWhenTheDepositRunsDry()
        {
            var mines = new Mines(_set); var deposit = new GoldDeposit(_set, 0);
            deposit.Take(deposit.Max - 4);
            mines.TryBuild(0, deposit, true, new Store());
            Run(mines, _set.MineBuildSeconds + _set.MineSeconds * 20);
            Assert.AreEqual(4, mines.At(0).Stored);
            Assert.AreEqual(0, deposit.Left);
        }

        [Test]
        public void GuestShowsTheHostsMines()
        {
            var mines = new Mines(_set); var deposit = new GoldDeposit(_set, 0);
            mines.Mirror(new List<(int, int, float)> { (5, 12, 1), (99, 1, 1) }, n => n == 5 ? deposit : null);
            Assert.AreEqual(1, mines.All.Count);
            Assert.IsTrue(mines.At(5).IsDone && mines.At(5).Stored == 12);
        }

        [Test]
        public void GuestShowsTheHostsVillage()
        {
            VillageWorld World() => new VillageWorld(new GroundMap(200, new float[200 * 200], (x, y) => true), new WalkMap(200, (x, y) => true, 0.6),
                new VillageSettings(buildRadius: _set.BuildRadius), new TownSettings(), new NoOre(), bases: _set);
            VillageWorld host = World(), guest = World();
            Assert.AreEqual(SiteVerdict.Ok, host.TryFound(100, 100, 108, 100, 0.6)); host.Village.SetVisitor(20, 20, 0.6);
            for (int i = 0; i < 11 * WorldClock.TicksPerSecond; i++) host.Tick();
            Cell wall = host.Village.Grid.FromCentre(4, 0), gate = host.Village.Grid.FromCentre(4, 1);
            host.Village.TryBuildWall(wall, false, new Store()); host.Village.TryBuildWall(gate, true, new Store());
            host.Village.Walls.Hurt(host.Village.Walls.At(wall), 50);

            guest.MirrorFound(100, 100);
            void Copy()
            {
                var walls = new List<(int, int, bool, float)>();
                foreach (WallPiece w in host.Village.Walls.Pieces) walls.Add((w.Cell.X, w.Cell.Y, w.IsGate, (float)w.Body.Health));
                MainBuilding m = host.Village.Main;
                guest.Village.Mirror(m.IsDone, m.Level, m.IsUpgrading, m.Progress, m.Body.Health, false, walls);
            }
            Copy();
            Assert.IsTrue(guest.Village.Main.IsDone);
            Assert.AreEqual(2, guest.Village.Walls.Pieces.Count);
            Assert.AreEqual(100, guest.Village.Walls.At(wall).Body.Health, 1e-6);
            Assert.IsTrue(guest.Village.Walls.At(gate).IsGate);
            WallPiece same = guest.Village.Walls.At(wall);
            host.Village.DemolishWall(gate, new Store());
            Copy();
            Assert.IsTrue(same == guest.Village.Walls.At(wall)); // Duran parça yeniden kurulmaz
            Assert.IsTrue(guest.Village.Walls.At(gate) == null);
        }
    }
}
