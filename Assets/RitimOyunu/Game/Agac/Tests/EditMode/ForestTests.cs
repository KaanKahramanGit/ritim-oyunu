using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Agac.Sim;

namespace RitimOyunu.Game.Agac.Tests
{
    [TestFixture]
    public sealed class ForestTests
    {
        private const int A = 0, B = 1;

        private static ForestSim New() => new ForestSim(new ForestSettings());

        /// <summary>Ağaç devrilip yere çarpana ya da süre dolana kadar keser. Stamina hiç bitmez.</summary>
        private static List<ForestEvent> CutDown(ForestSim sim, Tree tree, float x, float y, int maxTicks = 6000)
        {
            var log = new List<ForestEvent>();
            for (int i = 0; i < maxTicks && tree.State != TreeState.Down; i++)
            {
                if (tree.State == TreeState.Standing) sim.Chop(A, tree, x, y, 100, out _);
                sim.Step();
                log.AddRange(sim.Events);
                sim.ClearEvents();
            }
            return log;
        }

        [Test]
        public void KindAndSizeDecideWood()
        {
            ForestSim sim = New();
            int Wood(TreeKind kind, float height) => sim.Add(0, 0, 0.5f, height, kind).Wood;
            Assert.AreEqual(3, Wood(TreeKind.Dead, 8));
            Assert.AreEqual(6, Wood(TreeKind.Birch, 9));
            Assert.AreEqual(10, Wood(TreeKind.Pine, 10));
            Assert.AreEqual(12, Wood(TreeKind.SnowyPine, 9));
            Assert.AreEqual(14, Wood(TreeKind.Red, 10));
            Assert.AreEqual(18, Wood(TreeKind.Oak, 10));
            Assert.AreEqual(80, Wood(TreeKind.Elder, 30));
            Assert.AreEqual(5, Wood(TreeKind.Pine, 6));   // Genç: yarısı
            Assert.AreEqual(20, Wood(TreeKind.Pine, 22)); // Büyük: iki katı
        }

        [Test]
        public void RemovedTreeCannotBeChopped()
        {
            ForestSim sim = New();
            Tree gone = sim.Add(10, 10, 0.5f, 10, TreeKind.Oak), stays = sim.Add(11.5f, 10, 0.5f, 10, TreeKind.Oak);
            sim.Remove(gone);
            Assert.IsFalse(sim.CanReach(gone, 10, 10));
            Assert.AreEqual(stays, sim.Nearest(10, 10, 0, 1));
            Assert.AreEqual(1, stays.Id);
        }

        [Test]
        public void TreeFallsAwayFromTheChopperAfterItsTime()
        {
            ForestSim sim = New();
            Tree pine = sim.Add(100, 100, 0.5f, 10, TreeKind.Pine);
            List<ForestEvent> log = CutDown(sim, pine, 98, 100);
            Assert.AreEqual(pine.Blows, log.Count(e => e.Kind == ForestEventKind.Blow));
            Assert.AreEqual(1, log.Count(e => e.Kind == ForestEventKind.Felled));
            Assert.AreEqual(1, log.Count(e => e.Kind == ForestEventKind.Landed));
            Assert.AreEqual(ForestEventKind.Landed, log[log.Count - 1].Kind);
            Assert.AreEqual(A, log[log.Count - 1].Worker);
            Assert.AreEqual(3.0, pine.FallStart / 60.0, 0.4); // Çam 3 saniye
            Assert.AreEqual(1.0, pine.FallX, 1e-4);
            Assert.AreEqual(0.0, pine.FallY, 1e-4);
        }

        [Test]
        public void OnlyWhatIsUnderTheTrunkIsCrushed()
        {
            ForestSim sim = New();
            Tree pine = sim.Add(100, 100, 0.5f, 20, TreeKind.Pine);
            CutDown(sim, pine, 98, 100);
            Assert.IsFalse(sim.Crushes(pine, 98, 100, 0.6f));  // Kesen
            Assert.IsTrue(sim.Crushes(pine, 110, 100, 0.6f));  // Tam altında
            Assert.IsTrue(sim.Crushes(pine, 110, 102, 0.6f));
            Assert.IsFalse(sim.Crushes(pine, 110, 104, 0.6f)); // Yana kaçmış
            Assert.IsFalse(sim.Crushes(pine, 118, 100, 0.6f)); // Tepesinin ötesinde
        }

        [Test]
        public void TallerTreesHurtMoreWithinLimits()
        {
            ForestSim sim = New();
            float Damage(float height) => sim.Damage(sim.Add(0, 0, 0.5f, height, TreeKind.Pine));
            Assert.AreEqual(8f, Damage(3));
            Assert.AreEqual(20f, Damage(10));
            Assert.AreEqual(40f, Damage(20));
            Assert.AreEqual(60f, Damage(46));
        }

        [Test]
        public void EachBlowCostsStaminaAndATiredChopperRestsThenGoesOn()
        {
            ForestSim sim = New();
            Tree elder = sim.Add(100, 100, 2, 30, TreeKind.Elder);
            double stamina = 30, spent = 0;
            int swings = 0, restTicks = 0;
            for (int i = 0; i < 20000 && elder.State == TreeState.Standing; i++)
            {
                ChopState state = sim.Chop(A, elder, 96.5f, 100, stamina, out double cost);
                if (cost > 0) swings++;
                stamina -= cost;
                spent += cost;
                Assert.IsTrue(stamina > 0); // Kesmek karakteri kırmaz
                if (state == ChopState.Resting) { restTicks++; stamina += 0.5; }
                sim.Step();
            }
            Assert.AreEqual(TreeState.Falling, elder.State);
            Assert.AreEqual(elder.Blows, swings);
            Assert.AreEqual(elder.Blows * 4.0, spent, 1e-6);
            Assert.IsTrue(restTicks > 60);
        }

        [Test]
        public void LettingGoLosesOnlyTheUnfinishedBlow()
        {
            ForestSim sim = New();
            Tree oak = sim.Add(100, 100, 0.5f, 10, TreeKind.Oak);
            for (int i = 0; i < 60; i++) { sim.Chop(A, oak, 98, 100, 100, out _); sim.Step(); }
            int done = oak.BlowsDone;
            Assert.IsTrue(done > 0);
            for (int round = 0; round < 20; round++) // Kısa basışlar ağacı kesmez
            {
                for (int i = 0; i < 5; i++) { sim.Chop(A, oak, 98, 100, 100, out _); sim.Step(); }
                sim.Stop(A);
            }
            Assert.AreEqual(done, oak.BlowsDone);
            CutDown(sim, oak, 98, 100);
            Assert.AreEqual(oak.Blows, oak.BlowsDone); // Kaldığı yerden sürdü
        }

        [Test]
        public void TwoPeopleCutTwiceAsFastAndOnlyOneFellsIt()
        {
            ForestSim sim = New();
            Tree oak = sim.Add(100, 100, 0.5f, 10, TreeKind.Oak);
            int felled = 0;
            for (int i = 0; i < 2000 && oak.State == TreeState.Standing; i++)
            {
                sim.Chop(A, oak, 98, 100, 100, out _);
                sim.Chop(B, oak, 102, 100, 100, out _);
                felled += sim.Events.Count(e => e.Kind == ForestEventKind.Felled);
                sim.Step();
                sim.ClearEvents();
            }
            Assert.AreEqual(1, felled);
            Assert.AreEqual(3.0, oak.FallStart / 60.0, 0.4); // Tek başına 6 saniye
        }

        [Test]
        public void OnlyStandingTreesWithinReachCanBeCut()
        {
            ForestSim sim = New();
            Tree left = sim.Add(98, 100, 0.5f, 10, TreeKind.Pine), right = sim.Add(102, 100, 0.5f, 10, TreeKind.Pine);
            Assert.AreEqual(left, sim.Nearest(100, 100, -1, 0));  // Eşit uzakta: bakılan
            Assert.AreEqual(right, sim.Nearest(100, 100, 1, 0));
            Assert.AreEqual(null, sim.Nearest(110, 100, -1, 0));
            Assert.AreEqual(ChopState.None, sim.Chop(A, left, 110, 100, 100, out double cost));
            Assert.AreEqual(0.0, cost);
            CutDown(sim, right, 100, 100);
            Assert.AreEqual(left, sim.Nearest(100, 100, 1, 0));
        }

        [Test]
        public void TreesAreFoundOnBothSidesOfZero()
        {
            ForestSim sim = New();
            Tree tree = sim.Add(-0.5f, 15.9f, 0.3f, 10, TreeKind.Birch);
            Assert.AreEqual(tree, sim.Nearest(1, 16.5f, 0, 1));
        }
    }
}
