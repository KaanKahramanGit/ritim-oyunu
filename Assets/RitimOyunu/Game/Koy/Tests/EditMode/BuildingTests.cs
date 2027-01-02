using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Kaynak, savunma ve ekipman binaları: kurma, yükseltme, hasar, onarım, depo ve kuleler.</summary>
    [TestFixture]
    public sealed class BuildingTests
    {
        private static readonly BuildingSettings Set = new BuildingSettings();
        private static readonly Cell Wood = new Cell(16, 10), Stone = new Cell(2, 10);

        /// <summary>Ortasında ana bina, doğusunda odunluk, batısında taş yatağı olan kasaba.</summary>
        private static TownSim Town(int gold = 1000, int wood = 200, int stone = 200, int inside = 100)
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            map.AddMine(new Cell(15, 9), new OreMine(inside, Resource.Wood));
            map.AddMine(new Cell(1, 9), new OreMine(inside, Resource.Stone));
            var town = new TownSim(new World(map.Grid), map, new TownSettings(startGold: gold));
            town.Deposit(Resource.Wood, wood, true);
            town.Deposit(Resource.Stone, stone, true);
            return town;
        }

        private static TownBuilding Build(TownSim town, BuildingKind kind, int x, int y)
        {
            town.Chosen = kind;
            town.Press(TownTool.Build, new Cell(x, y), default);
            town.Release();
            return town.BuildingAt(new Cell(x, y));
        }

        private static void Upgrade(TownSim town, TownBuilding b) => town.Press(TownTool.Upgrade, b.Cell, default);
        private static void Run(TownSim town, double seconds) { for (int i = 0; i < seconds * 60; i++) town.Tick(); }

        private static void Drag(TownSim town, Cell from, Cell to)
        {
            town.Press(TownTool.Belt, from, default);
            town.DragTo(to);
            town.Release();
        }

        [Test]
        public void EveryKindCanBeBuiltOnceAndCostsWhatTheTableSays()
        {
            foreach (BuildingSpec spec in Set.Buildings)
            {
                TownSim town = Town();
                Cell at = spec.Kind == BuildingKind.LumberCamp ? Wood : spec.Kind == BuildingKind.Quarry ? Stone : new Cell(5, 5);
                TownBuilding b = Build(town, spec.Kind, at.X, at.Y);
                Assert.AreEqual(spec.Kind, b.Kind);
                Assert.AreEqual(200 - spec.Wood, town.Wood);
                Assert.AreEqual(200 - spec.Stone, town.Stone);
                Assert.AreEqual(1000, town.Gold);
                Assert.AreEqual(spec.Blows, b.Blows);
                int count = town.Buildings.Count;
                Build(town, spec.Kind, at.X, at.Y);
                Assert.AreEqual(count, town.Buildings.Count); // üst üste olmaz
                town.Press(TownTool.Demolish, at, default);
                Assert.AreEqual(200, town.Wood); // sağlam bina tam iade
                Assert.AreEqual(200, town.Stone);
            }
        }

        [Test]
        public void ResourceBuildingsOnlyFitTheirDeposit()
        {
            TownSim town = Town();
            Assert.AreEqual(PlaceResult.NotStone, town.CanPlace(BuildingKind.Quarry, Wood));
            Assert.AreEqual(PlaceResult.NotWood, town.CanPlace(BuildingKind.LumberCamp, Stone));
            Assert.AreEqual(PlaceResult.NotWood, town.CanPlace(BuildingKind.LumberCamp, new Cell(5, 5)));
            Assert.AreEqual(PlaceResult.NoMaterial, Town(wood: 0).CanPlace(BuildingKind.LumberCamp, Wood));
        }

        [Test]
        public void LumberCampFillsTheStorageThenStops()
        {
            TownSim town = Town(wood: 190, inside: 250);
            TownBuilding camp = Build(town, BuildingKind.LumberCamp, Wood.X, Wood.Y);
            Drag(town, Wood, new Cell(10, 10));
            Assert.IsTrue(town.IsConnected(camp));
            Run(town, 10);
            Assert.IsTrue(town.Wood > 170 && town.Wood <= 175);
            Run(town, 200);
            Assert.IsTrue(town.Wood >= Set.BaseStorage && town.Wood <= Set.BaseStorage + 5); // yoldakiler varır
            int left = camp.Ore.Left;
            Assert.IsTrue(left > 0);
            Build(town, BuildingKind.Store, 5, 5);
            Assert.AreEqual(Set.BaseStorage + Set.StoreSpace[0], town.Storage);
            Run(town, 30);
            Assert.IsTrue(camp.Ore.Left < left);
        }

        [Test]
        public void HigherLevelWorksFaster()
        {
            int Delivered(int level)
            {
                TownSim town = Town(stone: 20);
                TownBuilding pit = Build(town, BuildingKind.Quarry, Stone.X, Stone.Y);
                for (int i = 1; i < level; i++) Upgrade(town, pit);
                Assert.AreEqual(level, pit.Level);
                Drag(town, Stone, new Cell(10, 10));
                Run(town, 62);
                return town.Ledger.Delivered;
            }
            int one = Delivered(1), two = Delivered(2), three = Delivered(3);
            Assert.IsTrue(one >= 28 && one <= 31);
            Assert.IsTrue(two > one + 5 && three > two + 10);
        }

        [Test]
        public void UpgradeCostsGoldAndStopsAtTheLastLevel()
        {
            TownSim town = Town(gold: 200);
            TownBuilding tower = Build(town, BuildingKind.ArcherTower, 5, 5);
            Upgrade(town, tower);
            Assert.AreEqual(160, town.Gold);
            Assert.AreEqual(28, tower.Blows);
            Upgrade(town, tower);
            Assert.AreEqual(60, town.Gold);
            Assert.AreEqual(-1, town.UpgradeCost(tower));
            Upgrade(town, tower);
            Assert.AreEqual(3, tower.Level);
            Assert.AreEqual(60, town.Gold);
            town.Press(TownTool.Demolish, tower.Cell, default);
            Assert.AreEqual(200, town.Gold);
        }

        [Test]
        public void DamageLowersTheRefundAndRepairCostsHalf()
        {
            TownSim town = Town();
            TownBuilding tower = Build(town, BuildingKind.ArcherTower, 5, 5); // 25 odun 15 taş, 14 darbe
            Assert.IsTrue(town.Strike(tower.Id, 7));
            Assert.AreEqual((7, 4), town.RepairCost(tower));
            Upgrade(town, tower); // önce onarır
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(14, tower.Blows);
            Assert.AreEqual(200 - 25 - 7, town.Wood);
            town.Strike(tower.Id, 7);
            int wood = town.Wood;
            town.Press(TownTool.Demolish, tower.Cell, default);
            Assert.AreEqual(wood + 12, town.Wood);
        }

        [Test]
        public void BrokenBuildingFallsButTheDepositStays()
        {
            TownSim town = Town();
            var seen = new List<TownEventKind>();
            town.Happened += e => seen.Add(e.Kind);
            TownBuilding camp = Build(town, BuildingKind.LumberCamp, Wood.X, Wood.Y), wall = Build(town, BuildingKind.Wall, 5, 5);
            town.Strike(camp.Id, 99);
            town.Strike(wall.Id, 99);
            Assert.IsTrue(town.BuildingAt(Wood).IsBareDeposit);
            Assert.IsTrue(town.BuildingAt(new Cell(5, 5)) == null);
            Assert.AreEqual(2, seen.Count(k => k == TownEventKind.Destroyed));
            Assert.AreEqual(180, town.Wood); // yıkılanın bedeli dönmez
            Assert.IsFalse(town.Strike(town.BuildingAt(new Cell(10, 10)).Id, 99)); // ana bina yıkılmaz
            Assert.IsFalse(town.Strike(camp.Id, 1)); // çıplak yatak vurulmaz
            Assert.AreEqual(BuildingKind.LumberCamp, Build(town, BuildingKind.LumberCamp, Wood.X, Wood.Y).Kind);
        }

        [Test]
        public void WorkshopImprovesGearUpToItsLevel()
        {
            TownSim town = Town(gold: 300, wood: 200, stone: 200);
            var gear = new Gear(new GearSettings());
            TownBuilding smith = Build(town, BuildingKind.WeaponSmith, 5, 5);
            Assert.AreEqual(GearResult.Done, gear.Improve(town, smith));
            Assert.AreEqual(285, town.Gold);
            Assert.IsTrue(Math.Abs(gear.DamageScale - 1.1) < 1e-9);
            Assert.AreEqual(1.0, gear.TakenScale);
            Assert.AreEqual(GearResult.LevelTooLow, gear.Improve(town, smith));
            Upgrade(town, smith);
            Assert.AreEqual(GearResult.Done, gear.Improve(town, smith));
            Assert.AreEqual(2, gear.Weapon);
            Assert.AreEqual(GearResult.NotWorkshop, gear.Improve(town, town.BuildingAt(new Cell(10, 10))));
        }

        [Test]
        public void WallsAreDraggedAndStopWhenStoneRunsOut()
        {
            TownSim town = Town(stone: 9);
            town.Chosen = BuildingKind.Wall;
            town.Press(TownTool.Build, new Cell(3, 4), default);
            town.DragTo(new Cell(12, 4));
            town.Release();
            Assert.AreEqual(4, town.Buildings.Count(b => b.Kind == BuildingKind.Wall));
            Assert.AreEqual(1, town.Stone);
            town.DragTo(new Cell(12, 6)); // bırakınca sürmez
            Assert.AreEqual(4, town.Buildings.Count(b => b.Kind == BuildingKind.Wall));
        }

        [Test]
        public void GateLetsTheOwnerThroughButNotCreatures()
        {
            Village v = Founded();
            Cell gate = v.Grid.FromCentre(5, 0), wall = v.Grid.FromCentre(5, 1);
            v.Town.Chosen = BuildingKind.Gate;
            v.Town.Press(TownTool.Build, gate, default);
            v.Town.Chosen = BuildingKind.Wall;
            v.Town.Press(TownTool.Build, wall, default);
            v.Town.Release();
            GridPoint g = v.Grid.ToMap(gate), w = v.Grid.ToMap(wall);
            double x = g.X, y = g.Y + 0.4;
            Assert.AreEqual(0, v.PushOut(ref x, ref y, 0.5, true));
            Assert.IsTrue(v.PushOut(ref x, ref y, 0.5) > 0);
            Assert.IsTrue(v.Hits(g.X, g.Y, 0.5));
            x = w.X; y = w.Y;
            Assert.IsTrue(v.PushOut(ref x, ref y, 0.5, true) > 0);
        }

        [Test]
        public void TowerShootsTheNearestThreatInRange()
        {
            Village v = Founded();
            v.Town.Chosen = BuildingKind.ArcherTower;
            v.Town.Press(TownTool.Build, v.Grid.FromCentre(5, 0), default);
            TownBuilding tower = v.Town.Buildings.Last();
            GridPoint at = v.MiddleOf(tower);
            v.Threats = new[] { new TowerTarget(1, at.X + 10, at.Y), new TowerTarget(2, at.X, at.Y + 8), new TowerTarget(3, at.X + 30, at.Y) };
            var landed = new List<TowerShot>();
            for (int i = 0; i < 480; i++) { _world.Tick(); landed.AddRange(v.Towers.Landed); }
            Assert.IsTrue(landed.Count >= 9 && landed.Count <= 10); // 0,8 sn'de bir
            Assert.IsTrue(landed.All(s => s.Target == 2));
            v.Threats = new[] { new TowerTarget(3, at.X + 30, at.Y) };
            for (int i = 0; i < 60; i++) _world.Tick();
            Assert.AreEqual(0, v.Towers.Flying.Count);
            v.IsBesieged = true; // kuşatmada üretim durur, kule durmaz
            v.Threats = new[] { new TowerTarget(1, at.X + 10, at.Y) };
            _world.Tick();
            Assert.AreEqual(1, v.Towers.Flying.Count);
        }

        [Test]
        public void CreatureFindsTheNearestBreakableBuilding()
        {
            Village v = Founded();
            Assert.IsTrue(v.NearestTarget(0, 0, out _, out _) == null);
            v.Town.Chosen = BuildingKind.Wall;
            v.Town.Press(TownTool.Build, v.Grid.FromCentre(5, 0), default);
            v.Town.Press(TownTool.Build, v.Grid.FromCentre(-5, 0), default);
            v.Town.Release();
            TownBuilding east = v.NearestTarget(v.Grid.CentreX + 30, v.Grid.CentreY, out double x, out double y);
            Assert.AreEqual(v.Grid.FromCentre(5, 0), east.Cell);
            Assert.IsTrue(Math.Abs(x - (v.Grid.CentreX + 11)) < 1e-9 && Math.Abs(y - v.Grid.CentreY) < 1e-9);
        }

        private VillageWorld _world;

        private Village Founded()
        {
            const int size = 200;
            var ground = new GroundMap(size, new float[size * size], (x, y) => true);
            _world = new VillageWorld(ground, new WalkMap(size, (x, y) => true, 0.6), new VillageSettings(buildRadius: 40), new TownSettings(), new TemporaryOre(0));
            Assert.AreEqual(SiteVerdict.Ok, _world.TryFound(100, 100, 100, 106, 0.6));
            _world.Village.SetVisitor(10, 10, 0.6);
            for (int i = 0; i < 660; i++) _world.Tick();
            _world.Village.Town.Deposit(Resource.Wood, 200);
            _world.Village.Town.Deposit(Resource.Stone, 200);
            return _world.Village;
        }
    }
}
