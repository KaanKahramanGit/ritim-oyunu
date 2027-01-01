using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Altın beklemekle artmaz: sınırlı madenler, conveyor ile çekme ve ana binaya bırakma.</summary>
    [TestFixture]
    public sealed class GoldTests
    {
        private const double Body = 0.6;
        private static readonly GoldSettings Set = new GoldSettings();
        private static GoldMines _map;

        /// <summary>Gerçek haritanın madenleri; tohum oyundakiyle aynıdır.</summary>
        private static GoldMines OnMap() => _map = _map ?? Pick();
        private static GoldMines Pick() => new GoldMines(MapFile.Load().Ground, MapFile.Load().Walk, Bases(), Set, 20270101);
        private static List<GridPoint> Bases() =>
            MapFile.Load().Places.Where(p => p.kind == "baz").Select(p => new GridPoint(p.area.X, p.area.Y)).ToList();

        /// <summary>Ortası boş, düz arazide tek maden ve ondan 20 birim batıya kurulmuş, inşaatı bitmiş köy.</summary>
        private static VillageWorld Founded(int gold, out GoldMine mine)
        {
            const int size = 200;
            var ground = new GroundMap(size, new float[size * size], (x, y) => true);
            var walk = new WalkMap(size, (x, y) => true, Body);
            var set = new GoldSettings { NearMines = 1, NearMineGold = gold, NearFrom = 0, NearTo = 1, MinGap = 1000, DepositWood = 0, DepositStone = 0 };
            var mines = new GoldMines(ground, walk, new[] { new GridPoint(100, 100) }, set, 3);
            Assert.AreEqual(1, mines.All.Count);
            mine = mines.All[0];
            ground.AddObstacle(mine.X, mine.Y, GoldMines.Radius);
            var world = new VillageWorld(ground, walk, new VillageSettings(buildRadius: set.BuildRadius),
                new TownSettings(startGold: set.StartGold), mines);
            Assert.AreEqual(SiteVerdict.Ok, world.TryFound(mine.X - 20, mine.Y, mine.X - 20, mine.Y + 6, Body));
            world.Village.SetVisitor(10, 10, Body);
            Run(world, 11);
            return world;
        }

        private static void Run(VillageWorld world, double seconds) { for (int i = 0; i < seconds * 60; i++) world.Tick(); }

        private static void Quarry(VillageWorld world, GoldMine mine)
        {
            TownSim town = world.Village.Town;
            town.Deposit(Resource.Wood, 25);
            town.Deposit(Resource.Stone, 10);
            town.Chosen = BuildingKind.Quarry;
            town.Press(TownTool.Build, world.Village.Grid.CellAt(mine.X, mine.Y), Direction.Up);
            town.Release();
            Assert.AreEqual(0, town.Wood + town.Stone);
        }

        /// <summary>Madenin ortasından ana binaya sürükler.</summary>
        private static void Connect(VillageWorld world, GoldMine mine)
        {
            Village v = world.Village;
            v.Town.Press(TownTool.Belt, v.Grid.CellAt(mine.X, mine.Y), Direction.Up);
            v.Town.DragTo(v.Grid.CellAt(v.Grid.CentreX, mine.Y));
            v.Town.Release();
        }

        [Test]
        public void MapHasMinesNearEveryStartAndAcrossTheMap()
        {
            GoldMines mines = OnMap();
            Assert.IsTrue(mines.All.Count >= 60);
            foreach (GridPoint home in Bases())
                Assert.AreEqual(Set.NearMines, mines.All.Count(m => m.Ore.Total == Set.NearMineGold && home.DistanceTo(new GridPoint(m.X, m.Y)) <= Set.NearTo + 1));
            foreach (GoldMine a in mines.All)
                foreach (GoldMine b in mines.All)
                    Assert.IsTrue(a == b || new GridPoint(a.X, a.Y).DistanceTo(new GridPoint(b.X, b.Y)) >= Set.MinGap);
            Assert.IsTrue(mines.All.Select(m => m.Ore.Total).All(t => t == Set.NearMineGold || t >= Set.MinMineGold && t <= Set.MaxMineGold));
        }

        [Test]
        public void MinesAreAlwaysInTheSamePlaces()
        {
            GoldMines a = OnMap(), b = Pick();
            Assert.IsTrue(a.All.Select(m => (m.X, m.Y, m.Ore.Total)).SequenceEqual(b.All.Select(m => (m.X, m.Y, m.Ore.Total))));
        }

        [Test]
        public void EveryMineCanBeReachedByAVillage()
        {
            GroundMap ground = MapFile.Load().Ground;
            foreach (GoldMine m in OnMap().Deposits) ground.AddObstacle(m.X, m.Y, GoldMines.Radius);
            try
            {
                var world = new VillageWorld(ground, MapFile.Load().Walk, new VillageSettings(buildRadius: Set.BuildRadius), new TownSettings(), OnMap());
                foreach (GoldMine m in OnMap().All)
                {
                    bool found = false;
                    for (int i = 0; i < 160 && !found; i++)
                    {
                        double angle = i % 32 * Math.PI / 16, far = 12 + i / 32 * 5;
                        found = world.CheckSite(m.X + Math.Cos(angle) * far, m.Y + Math.Sin(angle) * far, out TownMap map) == SiteVerdict.Ok &&
                                map.Mines.Any(x => x.ore == m.Ore);
                    }
                    Assert.IsTrue(found);
                }
            }
            finally { foreach (GoldMine m in OnMap().Deposits) ground.RemoveObstacle(m.X, m.Y, GoldMines.Radius); }
        }

        [Test]
        public void GoldDoesNotGrowByWaiting()
        {
            VillageWorld world = Founded(50, out GoldMine mine);
            Run(world, 300);
            Assert.AreEqual(Set.StartGold, world.Village.Town.Gold);
            Assert.AreEqual(50, mine.Ore.Left); // conveyor bağlanmadan maden boşalmaz
        }

        [Test]
        public void ConveyorEmptiesTheMineThenStops()
        {
            VillageWorld world = Founded(50, out GoldMine mine);
            TownSim town = world.Village.Town;
            int emptied = 0;
            town.Happened += e => { if (e.Kind == TownEventKind.MineEmptied) emptied++; };
            Connect(world, mine);
            Run(world, 20);
            Assert.AreEqual(50, mine.Ore.Left); // üstünde taş ocağı yokken conveyor çekmez
            Quarry(world, mine);
            int belts = town.Buildings.Count(b => b.Kind == BuildingKind.Belt);
            Assert.IsTrue(belts > 0 && belts <= 10);
            Assert.AreEqual(Set.StartGold - belts, town.Gold);
            Run(world, 20);
            Assert.IsTrue(town.Gold > Set.StartGold - belts + 5 && mine.Ore.Left > 0);
            Run(world, 200);
            Assert.AreEqual(0, mine.Ore.Left);
            Assert.AreEqual(1, emptied);
            Assert.AreEqual(Set.StartGold - belts + 50, town.Gold); // ne eksik ne fazla
            Run(world, 200);
            Assert.AreEqual(Set.StartGold - belts + 50, town.Gold);
        }

        [Test]
        public void MineWaitsUntilTheConveyorReachesTheMainBuilding()
        {
            VillageWorld world = Founded(50, out GoldMine mine);
            Village v = world.Village;
            Quarry(world, mine);
            v.Town.Press(TownTool.Belt, v.Grid.CellAt(mine.X, mine.Y), Direction.Up);
            v.Town.DragTo(v.Grid.CellAt(v.Grid.CentreX + 8, mine.Y)); // ana binaya varmadan bırakılır
            v.Town.Release();
            TownBuilding deposit = v.Town.BuildingAt(v.Grid.CellAt(mine.X, mine.Y));
            Run(world, 20);
            Assert.IsFalse(v.Town.IsConnected(deposit));
            Assert.AreEqual(50, mine.Ore.Left);
            v.Town.Press(TownTool.Belt, v.Grid.CellAt(v.Grid.CentreX + 8, mine.Y), Direction.Up);
            v.Town.DragTo(v.Grid.CellAt(v.Grid.CentreX, mine.Y));
            v.Town.Release();
            Assert.IsTrue(v.Town.IsConnected(deposit));
            Run(world, 20);
            Assert.IsTrue(mine.Ore.Left < 50);
        }

        [Test]
        public void HandDiggingTakesWhatIsLeft()
        {
            var ore = new OreMine(5);
            Assert.AreEqual(3, ore.Take(3));
            Assert.AreEqual(2, ore.Take(3));
            Assert.AreEqual(0, ore.Take(3));
        }

        [Test]
        public void MostMinesHaveWoodAndStoneNearby()
        {
            GoldMines mines = OnMap();
            int both = mines.All.Count(m => new[] { Resource.Wood, Resource.Stone }.All(r =>
                mines.Companions.Any(c => c.Ore.Resource == r && new GridPoint(c.X, c.Y).DistanceTo(new GridPoint(m.X, m.Y)) <= Set.CompanionTo + 1)));
            TestContext.WriteLine($"{mines.All.Count} madenin {both} tanesinin yanında hem odun hem taş var");
            Assert.IsTrue(both >= mines.All.Count * 9 / 10);
        }

        [Test]
        public void MapMineCannotBeDemolished()
        {
            VillageWorld world = Founded(50, out GoldMine mine);
            Village v = world.Village;
            Cell cell = v.Grid.CellAt(mine.X, mine.Y);
            v.Town.Press(TownTool.Demolish, cell, Direction.Up);
            v.Town.Release();
            Assert.IsTrue(v.Town.BuildingAt(cell)?.Ore == mine.Ore);
            v.Town.Press(TownTool.Belt, cell, Direction.Up); // sürüklemeden tık bir şey yapmaz
            v.Town.Release();
            Assert.AreEqual(0, v.Town.Buildings.Count(b => b.Kind == BuildingKind.Belt));
        }

        [Test]
        public void DepositIsSafeAndCounted()
        {
            VillageWorld world = Founded(50, out _);
            TownSim town = world.Village.Town;
            town.Deposit(35);
            Assert.AreEqual(Set.StartGold + 35, town.Gold);
            Assert.AreEqual(35, town.Ledger.Deposited);
        }

        [Test]
        public void MainBuildingCannotCoverAMine()
        {
            VillageWorld world = Founded(50, out GoldMine mine);
            Assert.AreEqual(SiteVerdict.Obstacle, world.CheckSite(mine.X + 1, mine.Y, out _));
            Assert.AreEqual(SiteVerdict.NoRoom, world.CheckSite(mine.X + 5, mine.Y, out _));
        }
    }
}
