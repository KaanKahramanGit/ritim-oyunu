using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Gerçek haritada ana bina kurmak ve köyü işletmek.</summary>
    [TestFixture]
    public class VillageTests
    {
        private const double Body = 0.6; // Haritadaki karakterin yarıçapı

        private static VillageWorld New(int gold = 60, GroundMap ground = null)
        {
            var settings = new VillageSettings();
            return new VillageWorld(ground ?? MapFile.Load().Ground, settings, new TownSettings(startGold: gold), new TemporaryOre(settings.OrePatches));
        }

        /// <summary>Düz ve boş deneme zemini.</summary>
        private static GroundMap Field(Func<int, int, bool> isOpen = null, Func<int, int, float> height = null)
        {
            const int size = 200;
            var heights = new float[size * size];
            if (height != null)
                for (int i = 0; i < heights.Length; i++) heights[i] = height(i % size, i / size);
            return new GroundMap(size, heights, isOpen ?? ((x, y) => true));
        }

        /// <summary>Haritadan rastgele uygun yerler, hep aynı sırayla.</summary>
        private static List<(int x, int y)> GoodSites(int count, int seed = 5)
        {
            var random = new Random(seed);
            VillageWorld world = New();
            var sites = new List<(int, int)>();
            while (sites.Count < count)
            {
                int x = random.Next(MapFile.Size), y = random.Next(MapFile.Size);
                if (world.CheckSite(x, y, out _) == SiteVerdict.Ok) sites.Add((x, y));
            }
            return sites;
        }

        /// <summary>Karakter güneyinde dururken kurar.</summary>
        private static VillageWorld Found(int x, int y, int gold = 60, bool finish = true)
        {
            VillageWorld world = New(gold);
            Assert.AreEqual(SiteVerdict.Ok, world.TryFound(x, y, x, y + 5, Body));
            for (int i = 0; finish && i < 100; i++) world.Advance(0.1);
            Assert.AreEqual(finish, world.Village.Main.IsDone);
            return world;
        }

        private static IEnumerable<Cell> Cells(TownMap map)
        {
            for (int y = 0; y < map.Grid.Height; y++)
            for (int x = 0; x < map.Grid.Width; x++) yield return new Cell(x, y);
        }

        private static List<Cell> OreCells(TownMap map) => Cells(map).Where(map.IsOre).ToList();

        // ---- Yer seçimi ----

        /// <summary>GroundMap'ten bağımsız, dosyadaki dairelerle: bu dikdörtgene inşa edilebilir mi?</summary>
        private static bool IsFree(double minX, double minY, double maxX, double maxY, double maxRise)
        {
            MapFile map = MapFile.Load();
            if (minX < 0 || minY < 0 || maxX > MapFile.Size || maxY > MapFile.Size) return false;
            float low = float.MaxValue, high = float.MinValue;
            for (int y = (int)minY; y < maxY; y++)
            for (int x = (int)minX; x < maxX; x++)
            {
                if (!map.IsOpen(x, y)) return false;
                low = Math.Min(low, map.Heights[y * MapFile.Size + x]);
                high = Math.Max(high, map.Heights[y * MapFile.Size + x]);
            }
            if (high - low > maxRise) return false;
            bool Touches(double x, double y, double r)
            {
                double dx = x - Math.Max(minX, Math.Min(maxX, x)), dy = y - Math.Max(minY, Math.Min(maxY, y));
                return dx * dx + dy * dy < r * r;
            }
            if (map.Obstacles.Any(o => Touches(o.X, o.Y, o.R)) || map.Places.Any(p => Touches(p.area.X, p.area.Y, p.area.R))) return false;
            // Kampın kuzeyindeki kapı yolu
            return !map.Places.Any(p => p.kind == "baz" && maxX > p.area.X - 2 && minX < p.area.X + 2 && maxY > p.area.Y - 20 && minY < p.area.Y);
        }

        [Test]
        public void VerdictMatchesTheRawMapAndWhatIsReallyBuilt()
        {
            var random = new Random(1);
            var counts = new Dictionary<SiteVerdict, int>();
            for (int i = 0; i < 1500; i++)
            {
                double x = random.NextDouble() * MapFile.Size, y = random.NextDouble() * MapFile.Size;
                double cx = VillageWorld.Snap(x), cy = VillageWorld.Snap(y);
                VillageWorld world = New();
                SiteVerdict verdict = world.CheckSite(x, y, out TownMap map);
                counts[verdict] = counts.TryGetValue(verdict, out int n) ? n + 1 : 1;
                Assert.AreEqual(IsFree(cx - 3, cy - 3, cx + 3, cy + 3, 1), verdict == SiteVerdict.Ok || verdict == SiteVerdict.NoRoom);
                Assert.AreEqual(verdict == SiteVerdict.Ok, map != null);

                // Kurma aynı kararı verir; reddedilirse hiçbir şey değişmez
                Assert.AreEqual(verdict, world.TryFound(x, y, cx, cy + 5, Body));
                Assert.AreEqual(verdict == SiteVerdict.Ok, world.Village != null);
                if (world.Village == null) continue;
                foreach (Cell cell in Cells(map))
                {
                    if (map.Grid.IsBlocked(cell) || world.Village.World.BuildingAt(cell) != 0) continue;
                    GridPoint p = world.Village.Grid.ToMap(cell);
                    Assert.IsTrue(IsFree(p.X - 1, p.Y - 1, p.X + 1, p.Y + 1, 1));
                    Assert.IsTrue(Math.Sqrt(Math.Pow(Math.Abs(p.X - cx) + 1, 2) + Math.Pow(Math.Abs(p.Y - cy) + 1, 2)) <= 13);
                }
            }
            Assert.IsTrue(counts[SiteVerdict.Ok] > 50);
            TestContext.WriteLine("1500 rastgele yer: " + string.Join(", ", counts.OrderBy(c => -c.Value).Select(c => $"{c.Key} {c.Value}")));
        }

        [Test]
        public void ShareOfTheMapThatCanBeSettled()
        {
            MapFile map = MapFile.Load();
            VillageWorld world = New();
            var regions = new Dictionary<string, Dictionary<SiteVerdict, int>>();
            for (int y = 3; y < MapFile.Size; y += 6)
            for (int x = 3; x < MapFile.Size; x += 6)
            {
                SiteVerdict verdict = world.CheckSite(x, y, out _);
                foreach (string name in new[] { map.Regions[map.RegionAt(x, y)], "BÜTÜN HARİTA" })
                {
                    if (!regions.TryGetValue(name, out Dictionary<SiteVerdict, int> counts)) regions.Add(name, counts = new Dictionary<SiteVerdict, int>());
                    counts[verdict] = counts.TryGetValue(verdict, out int n) ? n + 1 : 1;
                }
            }
            foreach (KeyValuePair<string, Dictionary<SiteVerdict, int>> region in regions)
            {
                double total = region.Value.Values.Sum();
                TestContext.WriteLine($"{region.Key}: " + string.Join(", ", ((SiteVerdict[])Enum.GetValues(typeof(SiteVerdict)))
                    .Where(region.Value.ContainsKey).Select(v => $"{v} %{100 * region.Value[v] / total:F1}")));
                Assert.IsTrue(region.Value.ContainsKey(SiteVerdict.Ok)); // Her bölgede kurulacak yer var
            }
        }

        [Test]
        public void EachReasonIsReported()
        {
            GroundMap ground = Field((x, y) => x < 150, (x, y) => y < 40 ? y * 0.3f : 12);
            ground.AddObstacle(60, 100, 0.5);
            ground.AddReserved(100, 100, 9);
            ground.AddCamp(100, 160, 14);
            VillageWorld world = New(ground: ground);
            SiteVerdict At(double x, double y) => world.CheckSite(x, y, out _);
            Assert.AreEqual(SiteVerdict.Ok, At(40, 100));
            Assert.AreEqual(SiteVerdict.Closed, At(148, 100));
            Assert.AreEqual(SiteVerdict.Closed, At(2, 100));      // Harita kenarı
            Assert.AreEqual(SiteVerdict.Obstacle, At(62.4, 101.6));
            Assert.AreEqual(SiteVerdict.Reserved, At(90, 100));
            Assert.AreEqual(SiteVerdict.Reserved, At(100, 141));  // Kapı yolu
            Assert.AreEqual(SiteVerdict.Ok, At(100, 185));        // Kampın öbür yanı serbest
            Assert.AreEqual(SiteVerdict.Steep, At(40, 20));

            Assert.AreEqual(SiteVerdict.TooFar, world.Check(40, 100, 40, 112.5, Body, out _));
            Assert.AreEqual(SiteVerdict.PlayerInWay, world.Check(40, 100, 43.5, 100, Body, out _));
            Assert.AreEqual(SiteVerdict.Ok, world.Check(40, 100, 43.7, 100, Body, out _));

            GroundMap island = Field((x, y) => Math.Abs(x - 100) < 5 && Math.Abs(y - 100) < 5);
            Assert.AreEqual(SiteVerdict.NoRoom, New(ground: island).CheckSite(100, 100, out _));
        }

        [Test]
        public void PreviewIsFastEnoughForEveryFrame()
        {
            VillageWorld world = New();
            List<(int x, int y)> sites = GoodSites(200); // En pahalısı: uygun yerde cevher de aranır
            foreach ((int x, int y) in sites) world.CheckSite(x, y, out _);
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 5; i++)
                foreach ((int x, int y) in sites) world.CheckSite(x, y, out _);
            double each = watch.Elapsed.TotalMilliseconds / (5 * sites.Count);
            TestContext.WriteLine($"Uygunluk hesabı: {each:F3} ms");
            Assert.LessOrEqual(each, 2);
        }

        // ---- Kurma hakkı ve inşaat ----

        [Test]
        public void OnlyOneMainBuildingEver()
        {
            List<(int x, int y)> sites = GoodSites(2);
            VillageWorld world = Found(sites[0].x, sites[0].y);
            Village village = world.Village;
            Assert.AreEqual(SiteVerdict.AlreadyFounded, world.TryFound(sites[1].x, sites[1].y, sites[1].x, sites[1].y + 5, Body));
            Assert.IsTrue(village == world.Village);

            // Yıkılamaz
            village.Town.Press(TownTool.Demolish, village.Grid.FromCentre(0, 0), default);
            village.Town.Press(TownTool.Demolish, village.Grid.FromCentre(1, -1), default);
            Assert.AreEqual(BuildingKind.Centre, village.Town.BuildingAt(village.Grid.FromCentre(0, 0)).Kind);
            Assert.AreEqual(0, village.Town.Stats.Demolished);
        }

        [Test]
        public void ConstructionTakesTenSecondsAtAnyFrameRate()
        {
            (int x, int y) = GoodSites(1)[0];
            foreach (double fps in new[] { 30.0, 60, 144 })
            {
                VillageWorld world = Found(x, y, finish: false);
                Assert.AreEqual(0, world.Village.Main.Level);
                Assert.AreEqual(10, world.Village.Main.SecondsLeft, 1e-9);
                for (int i = 0; i < fps * 5; i++) world.Advance(1 / fps);
                Assert.AreEqual(0.5, world.Village.Main.Progress, 1e-9);
                while (world.Clock.Tick < 598) world.Advance(1 / fps);
                Assert.IsFalse(world.Village.Main.IsDone);
                while (world.Clock.Tick < 600) world.Advance(1 / fps);
                Assert.IsTrue(world.Village.Main.IsDone);
                Assert.AreEqual(60, world.Village.Town.Gold); // Ücretsiz
            }
        }

        [Test]
        public void NothingCanBeBuiltUntilItIsFinishedButItAlreadyTakesSpace()
        {
            (int x, int y) = GoodSites(1)[0];
            VillageWorld world = Found(x, y, finish: false);
            Village village = world.Village;
            Cell ore = OreCells(village.Town.Map)[0];
            var refusals = new List<PlaceResult>();
            village.Town.Happened += e => refusals.Add(e.Refusal);
            foreach (TownTool tool in new[] { TownTool.Mine, TownTool.Belt, TownTool.Demolish })
            {
                village.Town.Press(tool, ore, default);
                village.Town.DragTo(village.Grid.FromCentre(0, -3));
                village.Town.Release();
            }
            Assert.IsTrue(refusals.SequenceEqual(new[] { PlaceResult.NotOpen, PlaceResult.NotOpen, PlaceResult.NotOpen }));
            Assert.AreEqual(1, village.Town.Buildings.Count);
            Assert.AreEqual(60, village.Town.Gold);
            Assert.IsTrue(village.Hits(x, y + 3, Body));

            for (int i = 0; i < 100; i++) world.Advance(0.1);
            village.Town.Press(TownTool.Mine, ore, default);
            Assert.AreEqual(1, village.Town.MineCount);
        }

        // ---- Izgara ----

        [Test]
        public void CellsAndMapPointsConvertBothWays()
        {
            foreach ((int x, int y) in GoodSites(6))
            {
                var grid = new VillageGrid(x, y, new VillageSettings());
                Assert.AreEqual(grid.FromCentre(0, 0), grid.CellAt(x, y));
                for (int i = 0; i < grid.Size * grid.Size; i++)
                {
                    var cell = new Cell(i % grid.Size, i / grid.Size);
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
                Assert.AreEqual(y - 2, grid.ToMap(grid.FromCentre(0, 0).Neighbour(Direction.Up)).Y, 1e-9);
                Assert.AreEqual(x + 2, grid.ToMap(grid.FromCentre(1, 0)).X, 1e-9);
            }
        }

        // ---- Cevher ----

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

        private static void Connect(Village village, IEnumerable<Cell> patch)
        {
            Cell ore = patch.Where(c => PathToCentre(village, c) != null).OrderBy(c => PathToCentre(village, c).Count).First();
            List<Cell> path = PathToCentre(village, ore);
            village.Town.Press(TownTool.Mine, ore, default);
            village.Town.Press(TownTool.Belt, ore, default);
            foreach (Cell cell in path.Skip(1)) village.Town.DragTo(cell);
            village.Town.Release();
        }

        /// <summary>İlk hücrenin ait olduğu 2x2 yatak ve kalanlar.</summary>
        private static (List<Cell> first, List<Cell> second) Patches(TownMap map)
        {
            List<Cell> ore = OreCells(map);
            Assert.AreEqual(8, ore.Count);
            bool Square(List<Cell> c) => c.Count == 4 && c.Max(o => o.X) - c.Min(o => o.X) == 1 && c.Max(o => o.Y) - c.Min(o => o.Y) == 1;
            // Yan yana düşmüş olabilirler; iki kareye ayrılan bir bölüş aranır
            foreach (Cell corner in ore)
            {
                List<Cell> first = ore.Where(c => c.X - corner.X >= 0 && c.X - corner.X < 2 && c.Y - corner.Y >= 0 && c.Y - corner.Y < 2).ToList();
                List<Cell> second = ore.Except(first).ToList();
                if (Square(first) && Square(second)) return (first, second);
            }
            throw new AssertionException("Cevher iki 2x2 yatak değil");
        }

        [Test]
        public void EveryFoundedVillageHasTwoPatchesThatReallyFeedTheCentre()
        {
            foreach ((int x, int y) in GoodSites(150))
            {
                Village village = Found(x, y).Village;
                (List<Cell> first, List<Cell> second) = Patches(village.Town.Map);
                New().CheckSite(x, y, out TownMap again);
                Assert.IsTrue(OreCells(village.Town.Map).SequenceEqual(OreCells(again))); // Belirlenimci

                foreach (List<Cell> patch in new[] { first, second })
                {
                    VillageWorld world = Found(x, y, 5000);
                    // Öteki yatak tamamen madenle doluyken bile
                    foreach (Cell cell in patch == first ? second : first) world.Village.Town.Press(TownTool.Mine, cell, default);
                    Connect(world.Village, patch);
                    for (int i = 0; i < 100; i++) world.Advance(0.1);
                    Assert.IsTrue(world.Village.Town.Ledger.Delivered >= 1);
                }
            }
        }

        [Test]
        public void VillageKeepsWorkingWhilePlayerIsAway()
        {
            (int x, int y) = GoodSites(1)[0];
            VillageWorld world = Found(x, y);
            Connect(world.Village, Patches(world.Village.Town.Map).first);
            world.Village.SetVisitor(-500, 2000, Body);
            for (int i = 0; i < 144 * 60; i++) world.Advance(1 / 144.0);
            Assert.AreEqual(30, world.Village.Town.Ledger.Mined, 1);
            Assert.IsTrue(world.Village.Town.Ledger.Delivered >= 26);
        }

        // ---- Karakter ----

        [Test]
        public void PlayerNeverEntersBuildingsAndIsNeverTrapped()
        {
            List<(int x, int y)> sites = GoodSites(30, 9);
            for (int seed = 0; seed < sites.Count; seed++)
            {
                var random = new Random(seed);
                // Kurarken binaya yapışık dursun
                double x = sites[seed].x + 3 + Body, y = sites[seed].y + random.Next(-3, 4);
                VillageWorld world = New(100000);
                Assert.AreEqual(SiteVerdict.Ok, world.TryFound(sites[seed].x, sites[seed].y, x, y, Body));
                Village village = world.Village;
                Assert.IsFalse(village.Hits(x, y, Body - 1e-6));
                for (int i = 0; i < 300; i++)
                {
                    world.Advance(0.1);
                    var cell = new Cell(random.Next(village.Grid.Size), random.Next(village.Grid.Size));
                    TownTool tool = village.Town.Map.IsOre(cell) && random.Next(3) > 0 ? TownTool.Mine
                        : random.Next(4) == 0 ? TownTool.Demolish : TownTool.Belt;
                    village.Town.Press(tool, cell, default);
                    village.Town.Release();
                    Assert.IsFalse(village.Hits(x, y, Body - 1e-6));

                    // Haritanın yürüyüşü: dash'te bile parça en çok 0,4 birimdir
                    double angle = random.NextDouble() * 2 * Math.PI;
                    for (int step = random.Next(40); step >= 0; step--) Step(village, ref x, ref y, angle);
                }
                // Bütün madenler yıkılınca bir yöne dümdüz çıkıp gidebilir
                foreach (Cell cell in OreCells(village.Town.Map)) village.Town.Press(TownTool.Demolish, cell, default);
                double away = Math.Atan2(y - sites[seed].y, x - sites[seed].x), fromX = x, fromY = y;
                for (int i = 0; i < 100; i++) Step(village, ref x, ref y, away);
                Assert.IsTrue(Math.Abs(x - fromX) + Math.Abs(y - fromY) > 30);
            }
        }

        private static void Step(Village village, ref double x, ref double y, double angle)
        {
            double nextX = x + Math.Cos(angle) * 0.4, nextY = y + Math.Sin(angle) * 0.4;
            for (int k = 0; k < 6 && village.PushOut(ref nextX, ref nextY, Body) > 0; k++) { }
            Assert.IsFalse(village.Hits(nextX, nextY, Body - 1e-6));
            Assert.LessOrEqual(Math.Abs(nextX - x) + Math.Abs(nextY - y), 1.2); // Işınlanmaz
            x = nextX;
            y = nextY;
            village.SetVisitor(x, y, Body);
            Assert.IsFalse(village.World.CanBuild(village.Grid.CellAt(x, y)));
        }

        [Test]
        public void LeavingFreesTheCellsAndWaitingBeltIsLaid()
        {
            VillageWorld world = New(ground: Field());
            Assert.AreEqual(SiteVerdict.Ok, world.TryFound(100, 100, 100, 110, Body));
            for (int i = 0; i < 100; i++) world.Advance(0.1);
            Village village = world.Village;
            village.SetVisitor(400, 400, Body);
            Cell cell = village.Grid.FromCentre(0, -3);
            GridPoint at = village.Grid.ToMap(cell);
            ulong empty = village.World.StateHash();
            village.SetVisitor(at.X, at.Y, Body);
            Assert.AreEqual(PlaceResult.Occupied, village.Town.CanPlace(BuildingKind.Belt, cell));
            Assert.AreEqual(PlaceResult.Ok, village.Town.CanPlace(BuildingKind.Belt, village.Grid.FromCentre(1, -3)));
            village.SetVisitor(at.X + 0.8, at.Y, Body); // İki hücreye değer
            Assert.AreEqual(PlaceResult.Occupied, village.Town.CanPlace(BuildingKind.Belt, village.Grid.FromCentre(1, -3)));
            village.SetVisitor(at.X + 400, at.Y - 300, Body);
            Assert.IsTrue(empty == village.World.StateHash());

            village.SetVisitor(at.X, at.Y, Body);
            village.Town.Press(TownTool.Belt, village.Grid.FromCentre(-2, -3), default);
            village.Town.DragTo(village.Grid.FromCentre(2, -3));
            village.Town.Release();
            world.Advance(0.1);
            Assert.AreEqual(4, village.Town.Stats.Placed);
            village.SetVisitor(at.X, at.Y + 6, Body);
            world.Advance(0.1);
            Assert.AreEqual(5, village.Town.Stats.Placed);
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
