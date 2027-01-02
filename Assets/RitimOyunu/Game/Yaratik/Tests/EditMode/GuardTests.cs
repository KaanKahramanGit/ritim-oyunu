using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Base'in koruyucu boss'u.</summary>
    [TestFixture]
    public sealed class GuardTests
    {
        private sealed class Rig
        {
            public readonly CreatureSettings Set = new CreatureSettings();
            public readonly CreatureSim Sim;
            public readonly GuardSim Guard;
            /// <summary>0: base'in sahibi, 1: rakip.</summary>
            public readonly CreatureTarget[] Players = { new CreatureTarget { LookY = 1, X = 400, Y = 410 }, new CreatureTarget { LookY = 1, X = 900, Y = 900 } };
            public readonly List<CreatureBlow> Blows = new List<CreatureBlow>();
            public readonly HashSet<string> Used = new HashSet<string>();

            public Rig(Family family = Family.Horned)
            {
                Sim = new CreatureSim(new Plain(), Set, 7);
                Guard = new GuardSim(Sim, Set, family, 400, 400, s => (int)s % 4 == 3 ? 2 : 0.8f, i => i == 1);
            }

            public void Run(float seconds, Action each = null)
            {
                for (int i = 0; i < (int)Math.Round(seconds * 60); i++)
                {
                    each?.Invoke();
                    Sim.Step(Players, Array.Empty<VillageSpot>(), 12, 1);
                    Guard.Step();
                    Blows.AddRange(Sim.Blows);
                    if (Guard.Boss.Attack != null) Used.Add(Guard.Boss.Attack.Name);
                    Sim.ClearEvents();
                }
            }

            public void Kill(Creature c) => Sim.Hit(c, 100000, 0, 1, 0);
        }

        [Test]
        public void EveryRegionHasABossAndTheyAreEquallyStrong()
        {
            var g = new GuardSettings();
            Assert.AreEqual(42, g.FamilyOfRegion.Length);
            foreach (int f in g.FamilyOfRegion) Assert.IsTrue(f >= 0 && f < 3);
            Assert.AreEqual("400 650 900 1200", string.Join(" ", g.Levels.Select(l => l.Health)));
            foreach (CreatureArms arms in g.Arms)
                for (int i = 0; i < 4; i++)
                {
                    Assert.AreEqual(g.Arms[0].Attacks[i].Damage, arms.Attacks[i].Damage);
                    Assert.AreEqual(g.Arms[0].Attacks[i].Cooldown, arms.Attacks[i].Cooldown);
                }
        }

        [TestCase(Family.Horned)]
        [TestCase(Family.Lost)]
        [TestCase(Family.Stone)]
        public void NeverTouchesItsOwner(Family family)
        {
            var rig = new Rig(family);
            rig.Guard.SetLevel(3);
            rig.Run(30);
            Assert.AreEqual(0, rig.Blows.Count);
            rig.Players[1].X = 400; rig.Players[1].Y = 411; // Rakip, sahibin dibinde: alan saldırısı yalnız rakibe değer
            rig.Run(30);
            Assert.IsTrue(rig.Blows.Count > 0);
            Assert.IsTrue(rig.Blows.All(b => b.Target == 1));
        }

        [TestCase(Family.Horned)]
        [TestCase(Family.Lost)]
        [TestCase(Family.Stone)]
        public void EachLevelOpensANewSkill(Family family)
        {
            CreatureAttack[] attacks = new GuardSettings().Arms[(int)family].Attacks;
            for (int level = 0; level < 3; level++)
            {
                var rig = new Rig(family);
                rig.Guard.SetLevel(level);
                int tick = 0;
                rig.Run(90, () => // Rakip yaklaşıp uzaklaşır: her saldırının menziline girer
                {
                    double a = tick++ / 60.0;
                    float r = 6 + 12 * (float)(0.5 + 0.5 * Math.Sin(a * 0.5));
                    rig.Players[1].X = rig.Guard.Boss.X + r; rig.Players[1].Y = rig.Guard.Boss.Y;
                    if (Math.Abs(rig.Players[1].X - 400) > 30) rig.Players[1].X = 400 - r;
                });
                foreach (string name in rig.Used) Assert.IsTrue(Array.FindIndex(attacks, t => t.Name == name) <= 1 + level, name);
                Assert.IsTrue(rig.Used.Contains(attacks[1 + level].Name), family + " " + level + ": " + string.Join(", ", rig.Used));
            }
        }

        [TestCase(Family.Horned)]
        [TestCase(Family.Lost)]
        [TestCase(Family.Stone)]
        public void ReachesTheAttackedSideButNeverLeavesTheBase(Family family)
        {
            var rig = new Rig(family);
            rig.Players[1].X = 381; rig.Players[1].Y = 400;
            bool close = false;
            rig.Run(20, () => close |= Gap(rig.Guard.Boss, rig.Players[1]) < 8);
            Assert.IsTrue(close);
            rig.Players[1].X = 400 - 33; // Görür ama alanından çıkmaz
            rig.Run(30, () => Assert.IsTrue(Math.Abs(rig.Guard.Boss.X - 400) <= rig.Set.Guard.Roam && Math.Abs(rig.Guard.Boss.Y - 400) <= rig.Set.Guard.Roam));
            rig.Players[1].X = 900;
            rig.Run(30);
            Assert.IsTrue(Math.Abs(rig.Guard.Boss.X - 400) < 12 && Math.Abs(rig.Guard.Boss.Y - 400) < 12); // Yerine döner
            Assert.AreEqual(0, rig.Guard.Boss.Sink, 1e-6);
        }

        [Test]
        public void ComesBackAfterAWhileWithFullHealth()
        {
            var rig = new Rig();
            rig.Run(1);
            rig.Kill(rig.Guard.Boss);
            Assert.IsFalse(rig.Guard.Boss.IsAlive);
            rig.Run(119);
            Assert.IsFalse(rig.Guard.Boss.IsAlive);
            Assert.IsTrue(rig.Guard.SecondsToReturn > 0 && rig.Guard.SecondsToReturn < 3);
            rig.Run(2);
            Assert.IsTrue(rig.Guard.Boss.IsAlive);
            Assert.AreEqual(400, rig.Guard.Boss.Health, 0.01);
        }

        [Test]
        public void LevelUpAddsTheDifferenceAndBringsHelpers()
        {
            var rig = new Rig();
            rig.Sim.Hit(rig.Guard.Boss, 300, 0, 1, 0);
            Assert.AreEqual(0, rig.Guard.Helpers.Count(h => h.IsAlive));
            rig.Guard.SetLevel(1);
            Assert.AreEqual(350, rig.Guard.Boss.Health, 0.01);
            rig.Guard.SetLevel(2);
            Assert.AreEqual(2, rig.Guard.Helpers.Count(h => h.IsAlive));
            rig.Guard.SetLevel(3);
            Assert.AreEqual(4, rig.Guard.Helpers.Count(h => h.IsAlive));
            Assert.AreEqual(1200, rig.Guard.Boss.MaxHealth, 0.01);
            rig.Kill(rig.Guard.Helpers[0]);
            rig.Run(rig.Set.Guard.HelperRespawn + 1);
            Assert.AreEqual(4, rig.Guard.Helpers.Count(h => h.IsAlive));
        }

        [Test]
        public void NoHelpersWhileTheBossIsDownAndNobodyAfterTheBaseIsGone()
        {
            var rig = new Rig();
            rig.Guard.SetLevel(3);
            foreach (Creature h in rig.Guard.Helpers) rig.Kill(h);
            rig.Kill(rig.Guard.Boss);
            rig.Run(60);
            Assert.AreEqual(0, rig.Guard.Helpers.Count(h => h.IsAlive));
            rig.Run(155);
            Assert.AreEqual(4, rig.Guard.Helpers.Count(h => h.IsAlive));
            rig.Guard.Dismiss();
            Assert.IsFalse(rig.Guard.Boss.IsAlive || rig.Guard.Helpers.Any(h => h.IsAlive));
        }

        private static float Gap(Creature c, CreatureTarget t) => MathF.Sqrt((c.X - t.X) * (c.X - t.X) + (c.Y - t.Y) * (c.Y - t.Y));

        [Test]
        public void TheFallenBaseBecomesADungeonWithAStrongerBoss()
        {
            float last = 0;
            for (int level = 0; level < 4; level++)
            {
                var rig = new Rig();
                rig.Guard.SetLevel(level);
                rig.Kill(rig.Guard.Boss); // Ölüyken yıkılsa da zindanda kalkar
                rig.Run(0.1f);
                rig.Guard.Fall();
                rig.Run(5);
                Assert.IsFalse(rig.Guard.Boss.IsAlive);
                Assert.IsFalse(rig.Guard.IsCleared);
                rig.Run(2);
                Assert.IsTrue(rig.Guard.Boss.IsAlive);
                Assert.AreEqual(rig.Guard.Now.Health * 1.5f, rig.Guard.Boss.MaxHealth, 0.01f);
                Assert.IsTrue(rig.Guard.Boss.MaxHealth > last);
                last = rig.Guard.Boss.MaxHealth;
                Assert.AreEqual(Math.Min(4, rig.Guard.Now.Helpers + 2), rig.Guard.Helpers.Count(h => h.IsAlive));
                rig.Kill(rig.Guard.Boss);
                rig.Run(300);
                Assert.IsTrue(rig.Guard.IsCleared);
                Assert.IsFalse(rig.Guard.Boss.IsAlive); // Bir daha gelmez
            }
        }
    }
}
