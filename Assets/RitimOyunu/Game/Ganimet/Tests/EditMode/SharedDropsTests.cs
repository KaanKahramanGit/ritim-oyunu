using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Ganimet.Sim;

namespace RitimOyunu.Game.Ganimet.Tests
{
    [TestFixture]
    public sealed class SharedDropsTests
    {
        private static List<(int Player, int What)> Step(SharedDrops drops)
        {
            var got = new List<(int, int)>();
            drops.Step((player, d) => got.Add((player, d.What)));
            return got;
        }

        [Test]
        public void OnlyOnePlayerGetsIt()
        {
            var drops = new SharedDrops(() => 0.5);
            drops.Add(7, 10, 10); int id = drops.All[0].Id;
            drops.Want(1, id, 12, 10); drops.Want(0, id, 11, 10); drops.Want(1, id, 12, 10);
            List<(int Player, int What)> got = Step(drops);
            Assert.IsTrue(got.Count == 1 && got[0].Player == 0 && got[0].What == 7 && drops.All.Count == 0); // yakın olan
            drops.Want(1, id, 10, 10);
            Assert.AreEqual(0, Step(drops).Count); // geç kalan alamaz
        }

        [Test]
        public void TieIsNotDecidedByPlayerNumber()
        {
            var dice = new Random(4); var wins = new int[3];
            for (int i = 0; i < 3000; i++)
            {
                var drops = new SharedDrops(dice.NextDouble);
                drops.Add(1, 0, 0);
                for (int p = 0; p < 3; p++) drops.Want(p, drops.All[0].Id, 3, 0);
                wins[Step(drops)[0].Player]++;
            }
            foreach (int w in wins) Assert.IsTrue(w > 850 && w < 1150);
        }

        [Test]
        public void OutOfReachIsIgnoredAndOthersStay()
        {
            var drops = new SharedDrops(() => 0.5);
            drops.Add(1, 0, 0); drops.Add(2, 3, 0);
            drops.Want(0, drops.All[0].Id, 30, 0);
            Assert.AreEqual(0, Step(drops).Count);
            Assert.IsTrue(drops.TryNearest(2, 0, out SharedDrop near) && near.What == 2);
            drops.Want(0, near.Id, 2, 0); Step(drops);
            Assert.IsTrue(drops.All.Count == 1 && drops.All[0].What == 1);
            Assert.IsFalse(drops.TryNearest(20, 0, out _));
        }
    }
}
