using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Testlerin ortak kurulumu: 21x21 harita, merkez (9..11, 9..11), oyuncu (1, 1), cevher (4..5, 9..11).</summary>
    internal sealed class TownTestRig
    {
        public readonly TownGame Game;
        public readonly List<TownEvent> Events = new List<TownEvent>();
        /// <summary>Karakterin yürüme yönü.</summary>
        public double WalkX, WalkY;

        public TownSim Town => Game.Town;
        public World World => Game.World;
        public double Now => (double)Game.Clock.Tick / WorldClock.TicksPerSecond;

        public TownTestRig(int gold = 1000, TownSettings settings = null, TownMap map = null)
        {
            Game = new TownGame(map ?? SmallMap(), settings ?? new TownSettings(startGold: gold));
            Town.Happened += Events.Add;
        }

        public static TownMap SmallMap()
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            foreach (int x in new[] { 4, 5 })
            foreach (int y in new[] { 9, 10, 11 }) map.AddOre(new Cell(x, y));
            return map;
        }

        public void Click(TownTool tool, int x, int y, Direction direction = Direction.Right)
        {
            Town.Press(tool, new Cell(x, y), direction);
            Town.Release();
        }

        public TownBuilding At(int x, int y) => Town.BuildingAt(new Cell(x, y));

        public TownBuilding Mine(int x, int y)
        {
            Click(TownTool.Mine, x, y);
            return At(x, y);
        }

        public TownBuilding Belt(int x, int y, Direction direction)
        {
            Click(TownTool.Belt, x, y, direction);
            return At(x, y);
        }

        public void Press(int x, int y, Direction direction = Direction.Right) => Town.Press(TownTool.Belt, new Cell(x, y), direction);
        public void DragTo(int x, int y) => Town.DragTo(new Cell(x, y));

        /// <summary>Verilen köşelerden geçen yolu sürükler.</summary>
        public void DragBelts(params Cell[] corners)
        {
            Press(corners[0].X, corners[0].Y);
            foreach (Cell corner in corners.Skip(1)) Town.DragTo(corner);
            Town.Release();
        }

        public void Ticks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Game.Advance(1.0 / WorldClock.TicksPerSecond, WalkX, WalkY);
                CheckBooks();
            }
        }

        public void Wait(double seconds) => Ticks((int)System.Math.Round(seconds * WorldClock.TicksPerSecond));

        /// <summary>Konma sırasıyla bütün bantlar: "x,y" ve yönün ilk harfi.</summary>
        public string Path => string.Join(" ", Town.Buildings.Where(b => b.Kind == BuildingKind.Belt)
            .Select(b => $"{b.Cell.X},{b.Cell.Y}{b.Direction.ToString()[0]}"));

        public int OnBelts => Town.Buildings.Count(b => b.Item != null);

        /// <summary>Altın ve cevher ne çoğalır ne kaybolur; hücre başına tek cevher; karakter binanın içinde değil.</summary>
        public void CheckBooks()
        {
            TownLedger l = Town.Ledger;
            Assert.AreEqual(l.Mined, OnBelts + l.Delivered + l.Removed);
            Assert.AreEqual(Town.Gold, Town.Settings.StartGold + l.Delivered - l.Spent + l.Refunded);
            Assert.AreEqual(l.Spent - l.Refunded, Town.Buildings.Sum(b => b.Paid));
            Assert.IsTrue(Town.Gold >= 0);
            Assert.AreEqual(OnBelts, Town.Buildings.Where(b => b.Item != null).Select(b => b.Item.Id).Distinct().Count());
            foreach (TownBuilding b in Town.Buildings)
                if (b.Item != null)
                {
                    Assert.IsTrue(b.Kind == BuildingKind.Belt);
                    Assert.AreEqual(b.Cell, b.Item.Cell);
                }
            WalkerChecks.IsClear(World, Game.Player);
        }
    }

    internal static class WalkerChecks
    {
        /// <summary>Gövde hiçbir engele girmiyor ve değdiği her hücre karaktere ayrılmış.</summary>
        public static void IsClear(World world, Walker walker)
        {
            double x = walker.Position.X, y = walker.Position.Y;
            for (int cellX = (int)x - 1; cellX <= (int)x + 2; cellX++)
            for (int cellY = (int)y - 1; cellY <= (int)y + 2; cellY++)
            {
                double dx = System.Math.Max(0, System.Math.Abs(x - cellX) - 0.5), dy = System.Math.Max(0, System.Math.Abs(y - cellY) - 0.5);
                if (dx * dx + dy * dy >= (Walker.Radius - 1e-5) * (Walker.Radius - 1e-5)) continue;
                var cell = new Cell(cellX, cellY);
                Assert.IsTrue(world.CanWalk(walker.Unit, cell));
                Assert.IsFalse(world.CanBuild(cell));
            }
        }
    }
}
