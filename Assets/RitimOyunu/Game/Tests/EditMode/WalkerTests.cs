using System;
using NUnit.Framework;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class WalkerTests
    {
        private static void Walk(Walker walker, double x, double y, int ticks = 60)
        {
            for (int i = 0; i < ticks; i++) walker.Tick(x, y);
        }

        private static World NewWorld(params Cell[] blocks)
        {
            var map = new GridMap(12, 12);
            foreach (Cell cell in blocks) map.Block(cell);
            return new World(map);
        }

        /// <summary>Gövdenin en yakın engele uzaklığı.</summary>
        private static double Clearance(World world, Walker walker)
        {
            double nearest = double.PositiveInfinity;
            for (int x = -1; x <= world.Width; x++)
            for (int y = -1; y <= world.Height; y++)
            {
                if (world.CanWalk(walker.Unit, new Cell(x, y))) continue;
                double dx = Math.Max(0, Math.Abs(walker.Position.X - x) - 0.5), dy = Math.Max(0, Math.Abs(walker.Position.Y - y) - 0.5);
                nearest = Math.Min(nearest, Math.Sqrt(dx * dx + dy * dy) - Walker.Radius);
            }
            return nearest;
        }

        [TestCase(1.0, 0.0)]
        [TestCase(1.0, 1.0)]
        [TestCase(-3.0, 0.7)]
        [TestCase(0.2, -0.98)]
        public void SpeedIsTheSameInEveryDirection(double x, double y)
        {
            var walker = new Walker(NewWorld(), new Cell(6, 6), 4);
            Walk(walker, x, y);
            Assert.AreEqual(4, walker.Position.DistanceTo(new GridPoint(6, 6)), 1e-3);
            double length = Math.Sqrt(x * x + y * y);
            Assert.AreEqual(x / length, walker.Facing.X, 1e-9);
            Walk(walker, 0, 0);
            Assert.AreEqual(4, walker.Position.DistanceTo(new GridPoint(6, 6)), 1e-3); // Bırakınca durur
            Assert.AreEqual(y / length, walker.Facing.Y, 1e-9);                         // Baktığı yön kalır
        }

        [Test]
        public void StopsAtWallsAndMapEdgeAndSlidesAlong()
        {
            World world = NewWorld(new Cell(8, 5), new Cell(8, 6), new Cell(8, 7), new Cell(8, 8));
            var walker = new Walker(world, new Cell(6, 6), 4);
            Walk(walker, 1, 0);
            Assert.AreEqual(7.5 - Walker.Radius, walker.Position.X, 1e-6);
            Walk(walker, 1, 1, 30); // Duvara bastırarak yukarı: hücre sınırlarına takılmaz
            Assert.AreEqual(7.5 - Walker.Radius, walker.Position.X, 1e-6);
            Assert.AreEqual(6 + 2 / Math.Sqrt(2), walker.Position.Y, 1e-3);
            Walk(walker, -1, 0, 600);
            Assert.AreEqual(-0.5 + Walker.Radius, walker.Position.X, 1e-6);
        }

        [Test]
        public void ReservesEveryCellItTouchesAndLeavesNothingBehind()
        {
            World world = NewWorld();
            ulong empty = world.StateHash();
            var walker = new Walker(world, new Cell(5, 5), 6); // Tikte 0,1 hücre
            Walk(walker, 1, 0, 3);
            Assert.IsFalse(world.CanBuild(new Cell(5, 5)));
            Assert.IsFalse(world.CanBuild(new Cell(6, 5)));
            Assert.IsTrue(world.CanBuild(new Cell(5, 6)));
            Walk(walker, 0, 1, 3); // Köşede dört hücre
            Assert.IsFalse(world.CanBuild(new Cell(5, 6)));
            Assert.IsFalse(world.CanBuild(new Cell(6, 6)));
            Walk(walker, 1, 1, 600);
            Assert.AreEqual(new Cell(11, 11), world.CellOf(walker.Unit));
            world.RemoveUnit(walker.Unit);
            Assert.IsTrue(empty == world.StateHash());
        }

        [Test]
        public void CannotPassBetweenDiagonalBlocksOrIntoOtherUnits()
        {
            World world = NewWorld(new Cell(6, 7), new Cell(7, 6));
            var walker = new Walker(world, new Cell(6, 6), 4);
            Walk(walker, 1, 1, 300);
            Assert.IsTrue(walker.Position.X < 6.5 && walker.Position.Y < 6.5);
            world.AddUnit(new Cell(5, 6));
            Walk(walker, -1, 0, 300);
            Assert.AreEqual(5.5 + Walker.Radius, walker.Position.X, 1e-6);
        }

        [Test]
        public void RandomWalkNeverEntersBlocksAndNeverGetsStuck()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var random = new Random(seed);
                World world = NewWorld();
                var walker = new Walker(world, new Cell(5, 5), 4);
                for (int i = 0; i < 400; i++)
                {
                    // Yürürken çevresine rastgele binalar konup yıkılır
                    var cell = new Cell(random.Next(12), random.Next(12));
                    int there = world.BuildingAt(cell);
                    if (there != 0) world.RemoveBuilding(there);
                    else world.TryBuild(cell, walkable: random.Next(4) == 0);
                    double angle = random.NextDouble() * 2 * Math.PI;
                    for (int t = random.Next(12); t >= 0; t--)
                    {
                        GridPoint before = walker.Position;
                        walker.Tick(Math.Cos(angle), Math.Sin(angle));
                        Assert.GreaterOrEqual(Clearance(world, walker), -1e-6);
                        Assert.LessOrEqual(before.DistanceTo(walker.Position), 0.1); // Işınlanmaz (bir adım 0,067)
                    }
                }
                for (int id = 1; id < 1000; id++) // Bütün binalar kalkınca her yere gidebilir
                    if (world.TryGetBuilding(id, out _)) world.RemoveBuilding(id);
                Walk(walker, 1, 0, 300);
                Assert.AreEqual(11.5 - Walker.Radius, walker.Position.X, 1e-6);
            }
        }

        [Test]
        public void IfAnObstacleEverAppearsOnTopItIsPushedOut()
        {
            // Oyunda olamaz (World izin vermez); ayırması elle kaldırılıp zorla kuruluyor
            World world = NewWorld();
            var walker = new Walker(world, new Cell(5, 5), 4);
            Walk(walker, 1, 0, 5); // 5,33: sağdaki hücreye de değer
            world.CancelReservations(walker.Unit);
            Assert.IsTrue(world.TryBuild(new Cell(6, 5)) != 0);
            walker.Tick(0, 0);
            Assert.GreaterOrEqual(Clearance(world, walker), -1e-6);
            Walk(walker, 0, 1);
            Assert.IsTrue(walker.Position.Y > 8);
        }

        [TestCase(double.PositiveInfinity, 0.0)]
        [TestCase(double.NegativeInfinity, double.PositiveInfinity)]
        [TestCase(double.NaN, 1.0)]
        public void InvalidDirectionIsIgnored(double x, double y)
        {
            var walker = new Walker(NewWorld(), new Cell(5, 5), 4);
            Walk(walker, x, y, 3);
            Assert.AreEqual(5, walker.Position.X, 0);
            Assert.AreEqual(-1, walker.Facing.Y, 0);
            Walk(walker, 1, 0);
            Assert.AreEqual(9, walker.Position.X, 1e-3);
        }

        [Test]
        public void DrawnPositionRunsBetweenTicks()
        {
            var walker = new Walker(NewWorld(), new Cell(5, 5), 6);
            walker.Tick(1, 0);
            walker.Tick(1, 0);
            Assert.AreEqual(5.1, walker.PositionAt(0).X, 1e-9);
            Assert.AreEqual(5.15, walker.PositionAt(0.5).X, 1e-9);
            Assert.AreEqual(5.2, walker.PositionAt(1).X, 1e-9);
        }
    }
}
