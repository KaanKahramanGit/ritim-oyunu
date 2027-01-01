using System;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Haritada gezen yaratıkların dövüşü: kim ne zaman saldırır, ne zaman bırakır, ölen ne zaman döner.</summary>
    [TestFixture]
    public sealed class WildFightTests
    {
        private static Creature One(CreatureRig rig, Species species, int tier = 3)
        {
            Clan k = rig.Sim.AddClan((Family)((int)species / 4), 400, 400, false, tier);
            return rig.Sim.Add(k, species, 400, 400, 0.7f);
        }

        /// <summary>Yaratığın yanına, ona bakmadan konur; gömülüyse önce çıkmasını bekler.</summary>
        private static bool HurtsPlayer(CreatureRig rig, Creature c, bool strikeFirst)
        {
            rig.Player(c.X + 4, c.Y); rig.Players[0].LookX = 1; rig.Players[0].LookY = 0;
            bool hurt = false;
            rig.Until(() => hurt, 25, () =>
            {
                if (strikeFirst && rig.Sim.Tick % 120 == 0 && c.IsSolid && !c.IsFighting) rig.Sim.Hit(c, 1, 1, 0, 0);
                foreach (CreatureBlow b in rig.Sim.Blows) hurt |= b.Creature == c && b.Target == 0;
            });
            return hurt;
        }

        [Test]
        public void EverySpeciesCanHurtThePlayer()
        {
            for (int i = 0; i < 12; i++)
            {
                var rig = new CreatureRig { Hour = i / 4 == (int)Family.Lost ? 23 : 12 };
                Creature c = One(rig, (Species)i);
                Assert.IsTrue(c.MaxHealth > 0);
                Assert.GreaterOrEqual(HurtsPlayer(rig, c, true) ? 1 : 0, 1, ((Species)i).ToString());
            }
        }

        [TestCase(Species.Rammer)]
        [TestCase(Species.GreatHorn)]
        [TestCase(Species.Crawler)]
        [TestCase(Species.Sentry)]
        [TestCase(Species.Caller)]
        [TestCase(Species.Carved)]
        [TestCase(Species.Digger)]
        [TestCase(Species.Hearth)]
        public void TheseAttackOnTheirOwn(Species species)
        {
            var rig = new CreatureRig { Hour = (int)species / 4 == (int)Family.Lost ? 23 : 12 };
            Assert.IsTrue(HurtsPlayer(rig, One(rig, species), false));
        }

        [TestCase(Species.Cub)]
        [TestCase(Species.Scout)]
        [TestCase(Species.Lantern)]
        public void TheseOnlyFightBack(Species species)
        {
            var rig = new CreatureRig();
            Assert.IsFalse(HurtsPlayer(rig, One(rig, species), false));
        }

        [Test]
        public void HarderRegionsHaveStrongerCreatures()
        {
            var rig = new CreatureRig();
            float health = 0, power = 0;
            for (int tier = 1; tier <= 5; tier++)
            {
                Creature c = One(rig, Species.Rammer, tier);
                Assert.IsTrue(c.MaxHealth > health); Assert.IsTrue(CreatureSim.Might(c) > power);
                health = c.MaxHealth; power = CreatureSim.Might(c);
                if (tier == 3) { Assert.AreEqual(rig.Set.TrialHealth[(int)Species.Rammer], c.MaxHealth, 0.01); Assert.AreEqual(1, power, 0.001); }
            }
        }

        [Test]
        public void TheDeadComeBackNextMorningWithFullHealth()
        {
            var rig = new CreatureRig();
            Creature c = One(rig, Species.Rammer);
            rig.Player(c.X + 10, c.Y); rig.Run(0.1f);
            rig.Sim.Hit(c, 1000, 1, 0, 0);
            Assert.IsFalse(c.IsAlive);
            rig.Players[0].IsIgnored = true;
            rig.Hour = 23; rig.Run(1); Assert.IsFalse(c.IsAlive);
            rig.Day = 2; rig.Hour = 3; rig.Run(1); Assert.IsFalse(c.IsAlive);
            rig.Hour = 7; rig.Run(0.1f);
            Assert.IsTrue(c.IsAlive); Assert.IsFalse(c.IsFighting); Assert.AreEqual(c.MaxHealth, c.Health);
        }

        [Test]
        public void FamilyNearbyHelpsTheOneThatIsHit()
        {
            var rig = new CreatureRig();
            Clan k = rig.Sim.AddClan(Family.Horned, 400, 400, false);
            Creature a = rig.Sim.Add(k, Species.Cub, 416, 400, 0.5f), b = rig.Sim.Add(k, Species.Cub, 418, 404, 0.5f), far = rig.Sim.Add(k, Species.Cub, 384, 400, 0.5f);
            rig.Player(a.X + 3, a.Y);
            rig.Sim.Hit(a, 1, 1, 0, 0);
            Assert.IsTrue(a.IsFighting); Assert.IsTrue(b.IsFighting); Assert.IsFalse(far.IsFighting);
        }

        [Test]
        public void RunningFarEnoughEndsTheFightAndHealsTheCreature()
        {
            var rig = new CreatureRig();
            Creature c = One(rig, Species.Rammer);
            rig.Player(c.X + 8, c.Y); rig.Run(0.5f);
            rig.Sim.Hit(c, 50, 1, 0, 0);
            Assert.IsTrue(c.IsFighting);
            float far = 0;
            Assert.IsTrue(rig.Until(() => !c.IsFighting, 90, () => { rig.Players[0].X += 6f / 60; far = Math.Max(far, CreatureRig.Home(c)); }) >= 0);
            Assert.LessOrEqual(far, rig.Set.Leash + 10 + 28); // Hücum en çok bir boy taşar
            Assert.IsTrue(rig.Until(() => c.Health >= c.MaxHealth, 40) >= 0);
        }

        [Test]
        public void ArcherOutOfSightIsStillAnswered()
        {
            var rig = new CreatureRig();
            Creature c = One(rig, Species.GreatHorn);
            rig.Player(c.X + 45, c.Y); rig.Run(0.5f);
            Assert.IsFalse(c.IsFighting);
            rig.Sim.Hit(c, 10, 1, 0, 0);
            bool hurt = false;
            rig.Until(() => hurt, 15, () => { foreach (CreatureBlow b in rig.Sim.Blows) hurt |= b.Target == 0; });
            Assert.IsTrue(hurt);
            Assert.LessOrEqual(CreatureRig.Home(c), rig.Set.LeaderReach + 1);
        }

        [Test]
        public void HidingEndsTheFight()
        {
            var rig = new CreatureRig();
            Creature c = One(rig, Species.Rammer);
            rig.Player(c.X + 15, c.Y); rig.Run(0.5f);
            Assert.IsTrue(c.IsFighting);
            rig.Players[0].IsHidden = true; rig.Player(c.X, c.Y + 30);
            Assert.IsTrue(rig.Until(() => !c.IsFighting, 10) >= rig.Set.WildForget - 1);
        }

        [Test]
        public void FrozenSentryDoesNotAttackWhileWatched()
        {
            var rig = new CreatureRig { Hour = 23 };
            Creature c = One(rig, Species.Sentry);
            rig.Player(c.X, c.Y + 3); rig.Players[0].LookX = 0; rig.Players[0].LookY = -1;
            rig.Run(8);
            Assert.AreEqual(Mood.Frozen, c.Mood); Assert.IsFalse(c.IsFighting);
        }

        [Test]
        public void EveryAttackIsShownOnTheGroundFirst()
        {
            var rig = new CreatureRig();
            Clan k = rig.Sim.AddClan(Family.Horned, 400, 400, false);
            rig.Sim.Add(k, Species.Rammer, 400, 400, 0.7f); rig.Sim.Add(k, Species.GreatHorn, 396, 400, 1);
            rig.Player(408, 400);
            var warned = new System.Collections.Generic.HashSet<CreatureAttack>(); int blows = 0;
            rig.Run(20, () =>
            {
                foreach (CreatureBlow b in rig.Sim.Blows) { blows++; Assert.IsTrue(warned.Contains(b.Attack)); }
                foreach (DangerZone z in rig.Sim.Zones) if (z.HitTick > rig.Sim.Tick + 10) warned.Add(z.Attack);
            });
            Assert.IsTrue(blows > 0);
        }
    }
}
