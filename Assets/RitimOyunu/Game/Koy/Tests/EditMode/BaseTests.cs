using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>Base seviyesi, sur, onarım, yıkılma ve altın yatakları.</summary>
    [TestFixture]
    public sealed class BaseTests
    {
        private sealed class Store : IBaseStore
        {
            public int Wood, Stone, Gold;
            public bool TrySpend(int wood, int stone, int gold)
            {
                if (Wood < wood || Stone < stone || Gold < gold) return false;
                Wood -= wood; Stone -= stone; Gold -= gold;
                return true;
            }
            public void ReturnWood(int wood) => Wood += wood;
        }

        private sealed class Rig
        {
            public readonly BaseSettings Set = new BaseSettings();
            public readonly VillageWorld World;
            public readonly Store Store = new Store { Wood = 10000, Stone = 10000, Gold = 10000 };
            public Village Base => World.Village;

            public Rig(bool finish = true)
            {
                World = new VillageWorld(new GroundMap(200, new float[200 * 200], (x, y) => true), new WalkMap(200, (x, y) => true, 0.6),
                    new VillageSettings(buildRadius: Set.BuildRadius), new TownSettings(), new NoOre(), bases: Set);
                Assert.AreEqual(SiteVerdict.Ok, World.TryFound(100, 100, 108, 100, 0.6));
                if (finish) Run(Set.Levels[0].BuildSeconds);
                Base.SetVisitor(20, 20, 0.6);
            }

            public void Run(double seconds) { for (int i = 0; i < (int)Math.Round(seconds * 60); i++) World.Tick(); }
            public void Raise(int level)
            {
                while (Base.Main.Level < level)
                {
                    Assert.AreEqual(BaseResult.Ok, Base.TryUpgrade(Store));
                    Run(Base.NextLevel.BuildSeconds);
                }
            }
            public Cell At(int x, int y) => Base.Grid.FromCentre(x, y);
            public WallPiece Wall(int x, int y, bool gate = false)
            {
                Assert.AreEqual(BaseResult.Ok, Base.TryBuildWall(At(x, y), gate, Store));
                return Base.Walls.At(At(x, y));
            }
        }

        [Test]
        public void UpgradePaysOnceAndRaisesTheLevelWhenItEnds()
        {
            var rig = new Rig(false);
            Assert.AreEqual(BaseResult.NotOpen, rig.Base.TryUpgrade(rig.Store));
            rig.Run(rig.Set.Levels[0].BuildSeconds);
            rig.Store.Gold = rig.Set.Levels[1].Gold - 1;
            Assert.AreEqual(BaseResult.NoResources, rig.Base.TryUpgrade(rig.Store));
            Assert.AreEqual(10000, rig.Store.Wood);
            rig.Store.Gold++;
            Assert.AreEqual(BaseResult.Ok, rig.Base.TryUpgrade(rig.Store));
            Assert.AreEqual(0, rig.Store.Gold);
            Assert.AreEqual(BaseResult.Busy, rig.Base.TryUpgrade(rig.Store));
            rig.Run(rig.Set.Levels[1].BuildSeconds - 0.1);
            Assert.AreEqual(0, rig.Base.Main.Level);
            Assert.IsTrue(rig.Base.Main.IsDone); // Yükselirken base çalışır
            rig.Run(0.2);
            Assert.AreEqual(1, rig.Base.Main.Level);
            Assert.IsFalse(rig.Base.Main.IsUpgrading);
            rig.Store.Gold = 10000;
            rig.Raise(3);
            Assert.AreEqual(BaseResult.MaxLevel, rig.Base.TryUpgrade(rig.Store));
        }

        [Test]
        public void LevelsCostMoreEachTimeAndStoneOnlyAtTheEnd()
        {
            BaseLevel[] levels = new BaseSettings().Levels;
            Assert.AreEqual("150 300 500 750", string.Join(" ", levels.Select(l => l.WallHealth)));
            Assert.AreEqual("10 20 30 40", string.Join(" ", levels.Select(l => l.StashSlots)));
            for (int i = 1; i < 4; i++)
            {
                Assert.IsTrue(levels[i].Wood > levels[i - 1].Wood && levels[i].Gold > levels[i - 1].Gold);
                Assert.AreEqual(i == 3, levels[i].Stone > 0);
            }
        }

        [Test]
        public void LevelUpAddsOnlyTheDifference()
        {
            var rig = new Rig();
            rig.Raise(1);
            WallPiece wall = rig.Wall(4, 0);
            rig.Base.Walls.Hurt(wall, 180);
            Assert.AreEqual(120, wall.Body.Health, 1e-6);
            Assert.AreEqual(BaseResult.Ok, rig.Base.TryUpgrade(rig.Store));
            rig.Run(20); // Onarım 20 saniyeden sonra başlar
            Assert.AreEqual(2, rig.Base.Main.Level);
            Assert.AreEqual(320, wall.Body.Health, 1e-6);
            Assert.AreEqual(500, wall.Body.Max, 1e-6);
        }

        [Test]
        public void DamageIsRepairedOnlyAfterAQuietWhile()
        {
            var rig = new Rig();
            WallPiece wall = rig.Wall(4, 0);
            rig.Base.Walls.Hurt(wall, 100);
            rig.Run(19);
            rig.Base.Walls.Hurt(wall, 10);
            rig.Run(20);
            Assert.AreEqual(40, wall.Body.Health, 1e-6);
            rig.Run(10);
            Assert.AreEqual(55, wall.Body.Health, 1e-3);
            rig.Run(100);
            Assert.AreEqual(150, wall.Body.Health, 1e-6);
        }

        [Test]
        public void WallStopsEveryoneAndTheGateOnlyStrangers()
        {
            var rig = new Rig();
            rig.Wall(4, 0);
            rig.Wall(4, 1, true);
            GridPoint wall = rig.Base.Grid.ToMap(rig.At(4, 0)), gate = rig.Base.Grid.ToMap(rig.At(4, 1));
            Assert.AreEqual(rig.Set.Levels[0].WallHealth / 2, rig.Base.Walls.At(rig.At(4, 1)).Body.Max, 1e-6);
            double Push(GridPoint at, bool friend) { double x = at.X + 0.1, y = at.Y - 0.1; return rig.Base.PushOut(ref x, ref y, 0.3, friend); }
            Assert.IsTrue(Push(wall, true) > 0);
            Assert.IsTrue(Push(wall, false) > 0);
            Assert.IsTrue(Push(gate, false) > 0);
            Assert.AreEqual(0, Push(gate, true), 1e-9);
            Assert.IsTrue(rig.Base.Hits(gate.X, gate.Y, 0.3));
        }

        [Test]
        public void BrokenPieceLeavesAHoleThatMustBeDrawnAgain()
        {
            var rig = new Rig();
            WallPiece wall = rig.Wall(4, 0);
            Assert.IsFalse(rig.Base.Walls.Hurt(wall, 149));
            Assert.IsTrue(rig.Base.Walls.Hurt(wall, 5));
            Assert.IsFalse(rig.Base.Walls.Hurt(wall, 5));
            GridPoint at = rig.Base.Grid.ToMap(rig.At(4, 0));
            Assert.IsFalse(rig.Base.Hits(at.X, at.Y, 0.3));
            rig.Run(200);
            Assert.AreEqual(0, rig.Base.Walls.Pieces.Count);
            rig.Wall(4, 0);
        }

        [Test]
        public void WallCostsWoodAndADamagedOneReturnsLess()
        {
            var rig = new Rig();
            rig.Store.Wood = 4;
            WallPiece wall = rig.Wall(4, 0);
            Assert.AreEqual(2, rig.Store.Wood);
            Assert.AreEqual(BaseResult.Occupied, rig.Base.TryBuildWall(rig.At(4, 0), false, rig.Store));
            Assert.AreEqual(BaseResult.Occupied, rig.Base.TryBuildWall(rig.At(0, 0), false, rig.Store)); // Ana bina
            rig.Base.Walls.Hurt(wall, 75);
            rig.Wall(4, 0, true); // Kapıya çevirmek bedava, hasarı kalır
            Assert.AreEqual(2, rig.Store.Wood);
            Assert.AreEqual(0.5, rig.Base.Walls.At(rig.At(4, 0)).Body.Share, 1e-6);
            Assert.IsTrue(rig.Base.DemolishWall(rig.At(4, 0), rig.Store));
            Assert.AreEqual(3, rig.Store.Wood);
            Assert.IsFalse(rig.Base.DemolishWall(rig.At(4, 0), rig.Store));
            rig.Store.Wood = 1;
            Assert.AreEqual(BaseResult.NoResources, rig.Base.TryBuildWall(rig.At(4, 0), false, rig.Store));
        }

        [Test]
        public void NothingIsBuiltOnThePlayer()
        {
            var rig = new Rig();
            GridPoint at = rig.Base.Grid.ToMap(rig.At(5, 2));
            rig.Base.SetVisitor(at.X, at.Y, 0.6);
            Assert.AreEqual(BaseResult.Occupied, rig.Base.TryBuildWall(rig.At(5, 2), false, rig.Store));
        }

        [Test]
        public void DraggingFastLeavesNoGaps()
        {
            var cells = new List<Cell>();
            foreach ((int x, int y) in new[] { (5, 0), (0, -4), (-3, 7), (6, 6), (-9, -2), (0, 0) })
            {
                var last = new Cell(2, 3);
                Walls.Line(last, new Cell(2 + x, 3 + y), cells);
                Assert.AreEqual(Math.Abs(x) + Math.Abs(y), cells.Count);
                foreach (Cell cell in cells)
                {
                    Assert.AreEqual(1, Math.Abs(cell.X - last.X) + Math.Abs(cell.Y - last.Y));
                    last = cell;
                }
                Assert.IsTrue(last.Equals(new Cell(2 + x, 3 + y)));
            }
        }

        [Test]
        public void LostBaseCannotBeFoundedAgainUntilTheNextMatch()
        {
            var rig = new Rig();
            Assert.IsFalse(rig.Base.HurtMain(rig.Set.Levels[0].MainHealth - 1));
            Assert.IsTrue(rig.Base.HurtMain(5));
            rig.World.Lose();
            Assert.IsTrue(rig.Base == null);
            Assert.AreEqual(SiteVerdict.AlreadyFounded, rig.World.TryFound(100, 100, 108, 100, 0.6));
            rig.World.Restart();
            Assert.AreEqual(SiteVerdict.Ok, rig.World.TryFound(100, 100, 108, 100, 0.6));
        }

        [Test]
        public void DepositsRunOutAndAreRicherNearTheMiddle()
        {
            var set = new BaseSettings();
            Assert.AreEqual(2, new GoldDeposit(set, 500).Size);
            Assert.AreEqual(1, new GoldDeposit(set, 800).Size);
            Assert.AreEqual(0, new GoldDeposit(set, 1100).Size);
            var small = new GoldDeposit(set, 1100);
            int needed = 0;
            foreach (BaseLevel level in set.Levels) needed += level.Gold;
            Assert.IsTrue(small.Max >= needed); // Küçük yatak da 3. seviyeye yeter, yalnız daha yavaş
            Assert.IsTrue(set.Deposits[0].PerDig < set.Deposits[2].PerDig);
            Assert.AreEqual(2, small.Dig(set, 2)); // Taşıyacak yeri kadar
            Assert.AreEqual(0, small.Dig(set, 0));
            int dug = 2;
            while (small.Left > 0) { Assert.IsTrue(small.Pieces(6) > 0); dug += small.Dig(set, 50); }
            Assert.AreEqual(small.Max, dug);
            Assert.AreEqual(0, small.Dig(set, 50));
            Assert.AreEqual(0, small.Pieces(6));
            small.Refill();
            Assert.AreEqual(small.Max, small.Left);
        }

        [Test]
        public void TheGroupPaysMoreButLessPerPlayer()
        {
            var rig = new Rig();
            rig.Base.Players = 4;
            Assert.AreEqual(25, rig.Base.StashSlots);
            BaseCost cost = rig.Base.NextCost;
            Assert.AreEqual("168 0 140", cost.Wood + " " + cost.Stone + " " + cost.Gold);
            int gold = rig.Store.Gold;
            rig.Raise(3);
            Assert.AreEqual(140 + 420 + 700, gold - rig.Store.Gold);
            Assert.AreEqual(1260, rig.Base.Spent.Gold);
            Assert.AreEqual(420, rig.Base.Spent.Stone);
            Assert.AreEqual(55, rig.Base.StashSlots);
            for (int level = 1; level < 4; level++)
                for (int players = 2; players < 5; players++)
                    Assert.IsTrue(rig.Set.CostOf(level, players).Gold < rig.Set.Levels[level].Gold * players);
        }

        [Test]
        public void TheFirstWallOnTheWayIsWhatAttackersHit()
        {
            var rig = new Rig();
            GridPoint west = rig.Base.Grid.ToMap(rig.At(-7, 0)), east = rig.Base.Grid.ToMap(rig.At(7, 0));
            Assert.IsTrue(rig.Base.Blocking(west.X, west.Y, 0.6) == null);
            WallPiece outer = rig.Wall(-5, 0), inner = rig.Wall(-3, 0);
            Assert.AreEqual(outer, rig.Base.Blocking(west.X, west.Y, 0.6));
            Assert.IsTrue(rig.Base.Blocking(east.X, east.Y, 0.6) == null);
            rig.Base.Walls.Hurt(outer, 1000);
            Assert.AreEqual(inner, rig.Base.Blocking(west.X, west.Y, 0.6));
        }
    }
}
