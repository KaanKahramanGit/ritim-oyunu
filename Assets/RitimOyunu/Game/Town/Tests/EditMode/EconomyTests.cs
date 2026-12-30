using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    /// <summary>Gerçek haritada, aklı başında bir oyuncu: hep en ucuz yeni madeni kurar.</summary>
    [TestFixture]
    public class EconomyTests
    {
        private sealed class Plan
        {
            public Cell Mine;
            public readonly List<Cell> Path = new List<Cell>(); // Bant hücreleri, sonra bağlanılan hücre
            public int Belts => Path.Count - 1;
        }

        /// <summary>Madenden merkeze ya da çalışan bir banda en kısa boş yol.</summary>
        private static Plan Cheapest(TownTestRig rig, TownMap map)
        {
            Plan best = null;
            for (int y = 0; y < map.Grid.Height; y++)
            for (int x = 0; x < map.Grid.Width; x++)
            {
                var ore = new Cell(x, y);
                if (!map.IsOre(ore) || !rig.World.CanBuild(ore)) continue;
                var from = new Dictionary<Cell, Cell>();
                var queue = new Queue<Cell>();
                queue.Enqueue(ore);
                while (queue.Count > 0)
                {
                    Cell cell = queue.Dequeue();
                    TownBuilding there = rig.Town.BuildingAt(cell);
                    if (there != null)
                    {
                        if (there.Kind == BuildingKind.Mine) continue;
                        if (there.Kind == BuildingKind.Belt && cell.Neighbour(there.Direction).Equals(from[cell])) continue;
                        var plan = new Plan { Mine = ore };
                        for (Cell c = cell; !c.Equals(ore); c = from[c]) plan.Path.Insert(0, c);
                        if (best == null || plan.Belts < best.Belts) best = plan;
                        break;
                    }
                    for (int d = 0; d < 4; d++)
                    {
                        Cell next = cell.Neighbour((Direction)d);
                        if (next.Equals(ore) || from.ContainsKey(next) || map.IsOre(next) ||
                            rig.World.UnitAt(next) != 0 || !rig.World.Contains(next)) continue;
                        from[next] = cell;
                        queue.Enqueue(next);
                    }
                }
            }
            return best;
        }

        /// <returns>Madenlerin kurulup bağlandığı anlar, saniye.</returns>
        private static List<double> Play(TownTestRig rig, TownMap map, double seconds, int maxMines = int.MaxValue)
        {
            var built = new List<double>();
            while (rig.Now < seconds)
            {
                Plan plan = built.Count < maxMines ? Cheapest(rig, map) : null;
                if (plan == null || rig.Town.Gold < rig.Town.CostOf(BuildingKind.Mine) + plan.Belts)
                {
                    rig.Wait(0.5);
                    continue;
                }
                Assert.IsTrue(rig.Mine(plan.Mine.X, plan.Mine.Y) != null);
                if (plan.Belts > 0) rig.DragBelts(new[] { plan.Mine }.Concat(plan.Path).ToArray());
                built.Add(rig.Now);
                rig.Wait(2); // Eli en az bu kadar sürer
            }
            return built;
        }

        [Test]
        public void SensiblePlayerGrowsSteadily()
        {
            TownMap map = TownMap.CreateDefault();
            var rig = new TownTestRig(map: map, settings: new TownSettings());
            List<double> seconds = Play(rig, map, 600);
            TestContext.WriteLine("Madenler bağlandı (sn): " + string.Join(", ", seconds.Select(s => s.ToString("F0"))));
            TestContext.WriteLine($"10 dk: {rig.Town.MineCount} maden, {rig.Town.Ledger.Delivered} cevher geldi, {rig.Town.Gold} altın");

            Assert.LessOrEqual(seconds[0], 10);         // Hemen başlar
            Assert.GreaterOrEqual(seconds[1], 60);
            Assert.LessOrEqual(seconds[1], 120);
            Assert.GreaterOrEqual(rig.Town.MineCount, 6);
            Assert.LessOrEqual(rig.Town.MineCount, 16);
            // Kartopu yok: yeni maden arası, sonlara doğru da yarım dakikadan belirgin kısa olmaz
            Assert.GreaterOrEqual(seconds[seconds.Count - 1] - seconds[seconds.Count - 2], 20);
        }

        [Test]
        public void OneMineEarnsHalfGoldPerSecond()
        {
            TownMap map = TownMap.CreateDefault();
            var rig = new TownTestRig(map: map, settings: new TownSettings());
            Play(rig, map, 20, 1);
            int before = rig.Town.Ledger.Delivered;
            rig.Wait(120);
            Assert.AreEqual(60, rig.Town.Ledger.Delivered - before);
        }

        [Test]
        public void PatchesNeedFiveToNineBelts()
        {
            TownMap map = TownMap.CreateDefault();
            var needed = new List<int>();
            for (int y = 0; y < map.Grid.Height; y++)
            for (int x = 0; x < map.Grid.Width; x++)
            {
                var ore = new Cell(x, y);
                if (!map.IsOre(ore)) continue;
                int dx = Math.Max(0, Math.Max(map.CentreCorner.X - x, x - map.CentreCorner.X - 2));
                int dy = Math.Max(0, Math.Max(map.CentreCorner.Y - y, y - map.CentreCorner.Y - 2));
                needed.Add(dx + dy - 1);
            }
            Assert.AreEqual(24, needed.Count);
            Assert.AreEqual(5, needed.Min());
            // Yatakların en yakın hücreleri: 2x2'de en uzak hücre en çok 2 bant daha ister
            Assert.LessOrEqual(needed.Max(), 11);
            Assert.IsFalse(map.IsOre(map.Start));
            Assert.AreEqual(41, map.Grid.Width);
        }
    }
}
