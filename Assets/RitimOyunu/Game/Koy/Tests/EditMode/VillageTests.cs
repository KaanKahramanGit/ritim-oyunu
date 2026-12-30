using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Gerçek haritanın altı base'inde köy.</summary>
    [TestFixture]
    public class VillageTests
    {
        private const double Body = 0.6; // Haritadaki karakterin yarıçapı

        private sealed class OpenField : IVillageGround
        {
            public readonly List<GroundObstacle> Obstacles = new List<GroundObstacle>();
            public Func<double, double, bool> Open = (x, y) => true;
            public bool IsOpen(double x, double y) => Open(x, y);
            public IEnumerable<GroundObstacle> ObstaclesNear(double x, double y, double distance) => Obstacles;
        }

        private static Village New(int index, int gold = 60)
        {
            MapFile map = MapFile.Load();
            return new Village(map.Bases[index].x, map.Bases[index].y, new VillageSettings(), new TownSettings(startGold: gold), map);
        }

        private static IEnumerable<Cell> Cells(Village village)
        {
            for (int y = 0; y < village.Grid.Size; y++)
            for (int x = 0; x < village.Grid.Size; x++) yield return new Cell(x, y);
        }

        private static List<Cell> OreCells(Village village) => Cells(village).Where(village.Town.Map.IsOre).ToList();

        private static string Drawing(Village village) => string.Join("\n", Enumerable.Range(0, village.Grid.Size).Reverse()
            .Select(y => string.Concat(Enumerable.Range(0, village.Grid.Size).Select(x =>
            {
                var cell = new Cell(x, y);
                return village.World.BuildingAt(cell) != 0 ? 'M' : village.Town.Map.IsOre(cell) ? 'o' : village.World.CanBuild(cell) ? '.' : ' ';
            }))));

        [Test]
        public void MapHasSixBases()
        {
            Assert.AreEqual(6, MapFile.Load().Bases.Count);
            Assert.IsTrue(MapFile.Load().Resources.Count > 200);
            TestContext.WriteLine("Turuncu base (M ana bina, o cevher, . boş):\n" + Drawing(New(0)));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void CellsAndMapPointsConvertBothWays(int index)
        {
            Village village = New(index);
            VillageGrid grid = village.Grid;
            (string name, double x, double y) home = MapFile.Load().Bases[index];
            Assert.AreEqual(grid.FromCentre(0, 0), grid.CellAt(home.x, home.y));
            foreach (Cell cell in Cells(village))
            {
                GridPoint middle = grid.ToMap(cell);
                foreach (double dx in new[] { -0.99, 0, 0.99 })
                foreach (double dy in new[] { -0.99, 0, 0.99 })
                    Assert.AreEqual(cell, grid.CellAt(middle.X + dx, middle.Y + dy));
                Cell offset = grid.OffsetOf(cell);
                Assert.AreEqual(cell, grid.FromCentre(offset.X, offset.Y));
                GridPoint back = grid.ToMap(grid.ToGrid(middle.X + 0.3, middle.Y - 0.7));
                Assert.AreEqual(middle.X + 0.3, back.X, 1e-9);
                Assert.AreEqual(middle.Y - 0.7, back.Y, 1e-9);
            }
            // Kuzey haritada küçülen y, ızgarada Up; doğu ikisinde de artı
            GridPoint north = grid.ToMap(grid.FromCentre(0, 0).Neighbour(Direction.Up));
            Assert.AreEqual(home.y - 2, north.Y, 1e-9);
            Assert.AreEqual(home.x + 2, grid.ToMap(grid.FromCentre(1, 0)).X, 1e-9);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void BuildableCellsAreInsideAreaAndTrulyFree(int index)
        {
            Village village = New(index);
            MapFile map = MapFile.Load();
            (string name, double x, double y) home = map.Bases[index];
            var free = Cells(village).Where(c => village.World.CanBuild(c)).ToList();
            Assert.IsTrue(free.Count >= 60);
            foreach (Cell cell in free)
            {
                GridPoint middle = village.Grid.ToMap(cell);
                for (double dx = -0.95; dx < 1; dx += 0.19)
                for (double dy = -0.95; dy < 1; dy += 0.19)
                {
                    double x = middle.X + dx, y = middle.Y + dy;
                    Assert.IsTrue(map.IsOpen(x, y));
                    Assert.IsTrue(Math.Sqrt((x - home.x) * (x - home.x) + (y - home.y) * (y - home.y)) < 13);
                    foreach (GroundObstacle o in map.ObstaclesNear(x, y, 0))
                        Assert.IsTrue((o.X - x) * (o.X - x) + (o.Y - y) * (o.Y - y) >= o.Radius * o.Radius);
                    // Kapı ve önündeki yol
                    Assert.IsFalse(Math.Abs(x - home.x) < 3 && y < home.y - 5);
                }
            }
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                Assert.AreEqual(BuildingKind.Centre, village.Town.BuildingAt(village.Grid.FromCentre(x, y)).Kind);
        }

        /// <summary>Cevherli bir hücreden ana binaya, boş hücrelerden en kısa yol; ilki cevher, sonuncusu ana bina.</summary>
        private static List<Cell> PathToCentre(Village village, Cell ore)
        {
            var from = new Dictionary<Cell, Cell> { { ore, ore } };
            var queue = new Queue<Cell>();
            queue.Enqueue(ore);
            while (queue.Count > 0)
            {
                Cell cell = queue.Dequeue();
                if (village.Town.BuildingAt(cell)?.Kind == BuildingKind.Centre)
                {
                    var path = new List<Cell> { cell };
                    while (!path[0].Equals(ore)) path.Insert(0, from[path[0]]);
                    return path;
                }
                if (!cell.Equals(ore) && !village.World.CanBuild(cell)) continue;
                for (int d = 0; d < 4; d++)
                {
                    Cell next = cell.Neighbour((Direction)d);
                    if (from.ContainsKey(next) || village.Town.Map.IsOre(next) || !village.World.Contains(next)) continue;
                    from[next] = cell;
                    queue.Enqueue(next);
                }
            }
            return null;
        }

        private static void Connect(Village village, Cell ore)
        {
            village.Town.Press(TownTool.Mine, ore, default);
            village.Town.Release();
            Assert.AreEqual(BuildingKind.Mine, village.Town.BuildingAt(ore).Kind);
            List<Cell> path = PathToCentre(village, ore);
            Assert.IsTrue(path != null);
            village.Town.Press(TownTool.Belt, ore, default);
            foreach (Cell cell in path.Skip(1)) village.Town.DragTo(cell);
            village.Town.Release();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void EveryBaseHasTwoPatchesThatReallyFeedTheCentre(int index)
        {
            Village village = New(index);
            List<Cell> ore = OreCells(village);
            Assert.AreEqual(8, ore.Count);
            Assert.IsTrue(ore.SequenceEqual(OreCells(New(index)))); // Belirlenimci
            Cell first = ore[0], last = ore[7];
            Assert.IsTrue(ore.Take(4).All(c => c.X - first.X >= 0 && c.X - first.X < 2 && c.Y - first.Y >= 0 && c.Y - first.Y < 2));
            Assert.IsTrue(ore.Skip(4).All(c => last.X - c.X >= 0 && last.X - c.X < 2 && last.Y - c.Y >= 0 && last.Y - c.Y < 2));

            // 60 altınla ilk maden hemen bağlanabilir
            Connect(village, ore[3]);
            for (int i = 0; i < 600; i++) village.Town.Tick();
            Assert.IsTrue(village.Town.Ledger.Delivered >= 3);

            // Bir yatak tamamen madenle dolu olsa da ötekinin yolu açık
            foreach (bool south in new[] { true, false })
            {
                village = New(index, 5000);
                var full = south ? ore.Take(4) : ore.Skip(4);
                foreach (Cell cell in full)
                {
                    village.Town.Press(TownTool.Mine, cell, default);
                    village.Town.Release();
                }
                Assert.IsTrue((south ? ore.Skip(4) : ore.Take(4)).Any(c => PathToCentre(village, c) != null));
            }
        }

        [Test]
        public void WaterMountainAndObstaclesCloseCells()
        {
            var settings = new VillageSettings();
            var field = new OpenField { Open = (x, y) => x < 106 }; // Doğuda su
            field.Obstacles.Add(new GroundObstacle(92.5, 100.5, 0.4)); // yalnız (-4, 0) hücresinin içinde
            field.Obstacles.Add(new GroundObstacle(95, 106, 0.2));   // (-3, -3) ile (-2, -3) arasındaki kenar
            var village = new Village(100, 100, settings, new TownSettings(), field);
            bool Free(int x, int y) => village.World.CanBuild(village.Grid.FromCentre(x, y));
            Assert.IsTrue(Free(2, 0));
            Assert.IsFalse(Free(3, 0));  // 105-107
            Assert.IsFalse(Free(-4, 0));
            Assert.IsTrue(Free(-5, 0));
            Assert.IsFalse(Free(-3, -3));
            Assert.IsFalse(Free(-2, -3));
            Assert.IsTrue(Free(-3, -2));
        }

        [Test]
        public void TooSmallSiteIsReportedInsteadOfMadeUp()
        {
            var field = new OpenField { Open = (x, y) => Math.Abs(x - 100) < 4 && Math.Abs(y - 100) < 4 };
            Assert.Throws<InvalidOperationException>(() => new Village(100, 100, new VillageSettings(), new TownSettings(), field));
        }

        // ---- Karakter ----

        [Test]
        public void PlayerNeverEntersBuildingsAndNothingIsBuiltOnHim()
        {
            MapFile map = MapFile.Load();
            for (int seed = 0; seed < 30; seed++)
            {
                var random = new Random(seed);
                Village village = New(seed % 6, 100000);
                (string name, double x, double y) home = map.Bases[seed % 6];
                double x = home.x + 1, y = home.y + 5;
                Assert.IsFalse(village.Hits(x, y, Body));
                village.SetVisitor(x, y, Body);
                for (int i = 0; i < 300; i++)
                {
                    var cell = new Cell(random.Next(village.Grid.Size), random.Next(village.Grid.Size));
                    TownTool tool = village.Town.Map.IsOre(cell) && random.Next(3) > 0 ? TownTool.Mine
                        : random.Next(4) == 0 ? TownTool.Demolish : TownTool.Belt;
                    village.Town.Press(tool, cell, default);
                    village.Town.Release();
                    Assert.IsFalse(village.Hits(x, y, Body - 1e-6));

                    // Haritanın yürüyüşü: dash'te bile parça en çok 0,4 birimdir
                    double angle = random.NextDouble() * 2 * Math.PI;
                    for (int step = random.Next(40); step >= 0; step--)
                    {
                        double nextX = x + Math.Cos(angle) * 0.4, nextY = y + Math.Sin(angle) * 0.4;
                        for (int k = 0; k < 6 && village.PushOut(ref nextX, ref nextY, Body) > 0; k++) { }
                        Assert.IsFalse(village.Hits(nextX, nextY, Body - 1e-6));
                        Assert.LessOrEqual(Math.Abs(nextX - x) + Math.Abs(nextY - y), 1.2); // Işınlanmaz
                        x = nextX;
                        y = nextY;
                        village.SetVisitor(x, y, Body);
                        Cell under = village.Grid.CellAt(x, y);
                        Assert.IsFalse(village.World.CanBuild(under));
                    }
                }
            }
        }

        [Test]
        public void LeavingFreesTheCellsAndWaitingBeltIsLaid()
        {
            Village village = New(0);
            Cell cell = village.Grid.FromCentre(0, -3);
            GridPoint at = village.Grid.ToMap(cell);
            ulong empty = village.World.StateHash();
            village.SetVisitor(at.X, at.Y, Body);
            Assert.AreEqual(PlaceResult.Occupied, village.Town.CanPlace(BuildingKind.Belt, cell));
            Assert.AreEqual(PlaceResult.Ok, village.Town.CanPlace(BuildingKind.Belt, village.Grid.FromCentre(1, -3)));
            village.SetVisitor(at.X + 0.8, at.Y, Body); // İki hücreye değer
            Assert.AreEqual(PlaceResult.Occupied, village.Town.CanPlace(BuildingKind.Belt, village.Grid.FromCentre(1, -3)));

            village.SetVisitor(at.X + 400, at.Y - 300, Body); // Haritanın öbür ucu
            Assert.IsTrue(empty == village.World.StateHash());

            village.SetVisitor(at.X, at.Y, Body);
            village.Town.Press(TownTool.Belt, village.Grid.FromCentre(-2, -3), default);
            village.Town.DragTo(village.Grid.FromCentre(2, -3));
            village.Town.Release();
            village.Town.Tick();
            Assert.AreEqual(4, village.Town.Stats.Placed);
            village.SetVisitor(at.X, at.Y + 6, Body);
            village.Town.Tick();
            Assert.AreEqual(5, village.Town.Stats.Placed);
        }

        // ---- Bütün köyler ----

        private static VillageWorld All()
        {
            MapFile map = MapFile.Load();
            var all = new VillageWorld();
            foreach ((string name, double x, double y) home in map.Bases) all.Add(home.x, home.y, new VillageSettings(), new TownSettings(), map);
            return all;
        }

        [Test]
        public void VillagesAreSeparateAndKeepWorkingOnOneClock()
        {
            VillageWorld all = All();
            Connect(all.Villages[0], OreCells(all.Villages[0])[3]);
            Connect(all.Villages[4], OreCells(all.Villages[4])[4]);
            ulong idle = all.Villages[2].World.StateHash();
            int before = all.Villages[0].Town.Gold;
            foreach (Village village in all.Villages) village.SetVisitor(500, 500, Body); // Oyuncu uzakta
            for (int i = 0; i < 144 * 60; i++) all.Advance(1 / 144.0);
            Assert.AreEqual(3600, all.Clock.Tick);
            Assert.AreEqual(30, all.Villages[0].Town.Ledger.Mined);
            Assert.AreEqual(29, all.Villages[0].Town.Ledger.Delivered);
            Assert.AreEqual(before + 29, all.Villages[0].Town.Gold);
            Assert.AreEqual(29, all.Villages[4].Town.Ledger.Delivered);
            foreach (int other in new[] { 1, 2, 3, 5 })
            {
                Assert.AreEqual(60, all.Villages[other].Town.Gold);
                Assert.AreEqual(1, all.Villages[other].Town.Buildings.Count); // Yalnız ana bina
            }
            Assert.IsTrue(idle == all.Villages[2].World.StateHash());
        }

        [Test]
        public void SameActionsGiveSameVillagesAtAnyFrameRate()
        {
            var results = new HashSet<string>();
            foreach (double fps in new[] { 30.0, 60, 144 })
            {
                VillageWorld all = All();
                foreach (Village village in all.Villages) Connect(village, OreCells(village)[3]);
                for (int i = 0; i < fps * 30; i++) all.Advance(1 / fps);
                results.Add(string.Join(",", all.Villages.Select(v => v.Town.StateHash())));
            }
            Assert.AreEqual(1, results.Count);
        }

        // ---- İmleç ----

        [Test]
        public void CursorRayFindsRaisedGroundFromEveryCameraAngle()
        {
            double Height(double x, double y) => 3 + 1.5 * Math.Sin(x * 0.2) + Math.Cos(y * 0.17);
            var random = new Random(2);
            for (int i = 0; i < 500; i++)
            {
                double x = random.NextDouble() * 60, y = random.NextDouble() * 60, turn = random.NextDouble() * 2 * Math.PI;
                double pitch = 0.65 + random.NextDouble() * 0.38, far = 42 + random.NextDouble() * 128; // Kameranın aralığı
                double dx = Math.Cos(turn) * Math.Cos(pitch), dy = Math.Sin(turn) * Math.Cos(pitch), dh = -Math.Sin(pitch);
                Assert.IsTrue(TerrainPick.TryHit(x - dx * far, y - dy * far, Height(x, y) - dh * far, dx, dy, dh, 260, Height,
                    out double hitX, out double hitY));
                Assert.AreEqual(x, hitX, 0.01);
                Assert.AreEqual(y, hitY, 0.01);
            }
            Assert.IsFalse(TerrainPick.TryHit(0, 0, 50, 1, 0, 0, 260, Height, out _, out _)); // Ufka bakan ışın
        }
    }
}
