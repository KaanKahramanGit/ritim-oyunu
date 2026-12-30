using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Testlerin ortak kurulumu: 21x21 harita, merkez (9..11, 9..11), oyuncu (1, 1), cevher (5, 10) ve çevresi.</summary>
    internal sealed class TownTestRig
    {
        public readonly BeatClock Clock;
        public readonly MoveSession Session;
        public readonly TownSim Town;
        public readonly List<BuildClick> Resolved = new List<BuildClick>();
        /// <summary>Sıradaki eylemin vuruşu.</summary>
        public long Beat = 4;

        public World World => Session.World;

        public TownTestRig(int gold = 1000, BeatClock clock = null, TownSettings settings = null, TownMap map = null)
        {
            Clock = clock ?? new BeatClock(120);
            map = map ?? SmallMap();
            Session = new MoveSession(Clock, map.Grid, new MoveSettings(), map.Start, 0.1);
            Town = new TownSim(Clock, World, Session.Pipeline, map, settings ?? new TownSettings(startGold: gold));
            Town.ClickResolved += Resolved.Add;
        }

        public static TownMap SmallMap()
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            foreach (int x in new[] { 4, 5 })
            foreach (int y in new[] { 9, 10, 11 }) map.AddOre(new Cell(x, y));
            return map;
        }

        public double At(long beat, double ms = 0) => Clock.TimeOfBeat(beat) + ms / 1000;

        /// <summary>Bu vuruşun kararı verilene kadar ilerler.</summary>
        public void RunThrough(long beat)
        {
            Session.AdvanceTo(At(beat, 90));
            CheckBooks();
        }

        public void Click(TownTool tool, Cell cell, long beat, double ms = 0, Direction direction = Direction.Right)
        {
            Town.Press(tool, cell, direction, At(beat, ms));
            Town.Release(At(beat, ms));
        }

        /// <summary>Tam vuruşta tıklar, sonraki vuruşa geçer.</summary>
        public TownBuilding Build(TownTool tool, int x, int y, Direction direction = Direction.Right)
        {
            Click(tool, new Cell(x, y), Beat, 0, direction);
            RunThrough(Beat++);
            return Town.BuildingAt(new Cell(x, y));
        }

        public TownBuilding Belt(int x, int y, Direction direction) => Build(TownTool.Belt, x, y, direction);

        /// <summary>Verilen köşelerden geçen yolu sürükler ve hepsi döşenene kadar ilerler.</summary>
        public void DragBelts(params Cell[] corners)
        {
            Town.Press(TownTool.Belt, corners[0], Direction.Right, At(Beat));
            foreach (Cell corner in corners.Skip(1)) Town.DragTo(corner, At(Beat, 10));
            Town.Release(At(Beat, 20));
            var planned = new List<PlannedBuilding>();
            do
            {
                RunThrough(Beat++);
                Town.GetPlanned(planned);
            } while (planned.Count > 0);
        }

        public void Wait(int beats)
        {
            for (int i = 0; i < beats; i++) RunThrough(Beat++);
        }

        public int OnBelts => Town.Buildings.Count(b => b.Item != null);

        /// <summary>Altın ve cevher ne çoğalır ne kaybolur; hücre başına tek cevher.</summary>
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
                    Assert.IsTrue(b.Kind == BuildingKind.Belt && b.IsDone);
                    Assert.AreEqual(b.Cell, b.Item.Cell);
                }
        }
    }
}
