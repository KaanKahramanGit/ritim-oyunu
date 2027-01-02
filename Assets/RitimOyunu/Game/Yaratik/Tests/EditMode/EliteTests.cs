using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Seçkin yaratıklar: kim seçkin doğar ve her modun etkisi.</summary>
    [TestFixture]
    public sealed class EliteTests
    {
        private const CreatureMods Ice = CreatureMods.FrostTrail | CreatureMods.Brittle, Fire = CreatureMods.FireTrail | CreatureMods.Molten;
        private const CreatureMods All = (CreatureMods)255;

        /// <summary>Saldıran bir Tosvuran, oyuncudan uzakta.</summary>
        private static CreatureRig Fight(CreatureMods mods, out Creature c, float away = 8)
        {
            var rig = new CreatureRig();
            c = rig.Sim.AddTrial(Species.Rammer, 500, 500, 0.7f);
            rig.Player(500 + away, 500);
            rig.Sim.SetTrialMods(mods);
            rig.Sim.SetTrialsFight(true);
            return rig;
        }

        private static List<Creature> Many(int tier, CreatureMods pool, int count, Species species = Species.Rammer)
        {
            var rig = new CreatureRig(); var all = new List<Creature>();
            Clan k = rig.Sim.AddClan((Family)((int)species / 4), 400, 400, false, tier, pool);
            for (int i = 0; i < count; i++) all.Add(rig.Sim.Add(k, species, 400, 400, 0.7f));
            return all;
        }

        [Test]
        public void ElitesComeWithTheRegionsTierAndElement()
        {
            Assert.IsTrue(Many(5, CreatureMods.None, 300).All(c => c.Mods == CreatureMods.None));
            Assert.IsTrue(Many(2, All, 300).All(c => c.Mods == CreatureMods.None));
            Assert.IsTrue(Many(5, All, 300, Species.GreatHorn).All(c => c.Mods == CreatureMods.None)); // boss'lar sıradan kalır
            foreach ((int tier, double share, int mods) in new[] { (3, .05, 1), (4, .08, 2), (5, .12, 3) })
            {
                List<Creature> all = Many(tier, CreatureMods.StormCaller | CreatureMods.Shielded | CreatureMods.SoulEater | CreatureMods.Bloodthirsty, 4000);
                List<Creature> elite = all.Where(c => c.Mods != CreatureMods.None).ToList();
                Assert.AreEqual(share, elite.Count / 4000.0, .02);
                Assert.IsTrue(elite.All(c => CreatureSim.ModCount(c.Mods) == mods));
                float plain = all.First(c => c.Mods == CreatureMods.None).MaxHealth;
                Assert.AreEqual(plain * (1 + .35f * mods), elite[0].MaxHealth, .01f);
            }
            foreach (Creature c in Many(5, Ice | Fire, 2000).Where(c => c.Mods != CreatureMods.None))
                Assert.IsFalse((c.Mods & CreatureMods.Brittle) != 0 && (c.Mods & CreatureMods.Molten) != 0);
        }

        [TestCase(CreatureMods.FrostTrail, AttackElement.Cold)]
        [TestCase(CreatureMods.FireTrail, AttackElement.Fire)]
        public void TrailsStayAndBiteOnABeat(CreatureMods mod, AttackElement element)
        {
            CreatureRig rig = Fight(mod, out Creature c, 18);
            Assert.IsTrue(rig.Until(() => rig.Sim.Zones.Any(z => z.Attack.Lasts > 0 && rig.Sim.Tick > z.HitTick), 10) >= 0);
            DangerZone patch = rig.Sim.Zones.First(z => z.Attack.Lasts > 0);
            Assert.AreEqual(element, patch.Attack.Element);
            rig.Sim.SetTrialsFight(false);
            rig.Player(patch.X, patch.Y);
            var bites = new List<long>();
            rig.Run(2, () => { foreach (CreatureBlow b in rig.Sim.Blows) if (b.Attack.Lasts > 0) bites.Add(rig.Sim.Tick); });
            Assert.IsTrue(bites.Count >= 3 && bites.Count <= 5, bites.Count.ToString()); // üst üste binen izler tek sayılır
            for (int i = 1; i < bites.Count; i++) Assert.GreaterOrEqual(bites[i] - bites[i - 1], 30);
            rig.Run(6);
            Assert.AreEqual(0, rig.Sim.Zones.Count);
        }

        [TestCase(CreatureMods.Brittle, 1.5f)]
        [TestCase(CreatureMods.Molten, 3f)]
        public void TheyBurstAWhileAfterDeath(CreatureMods mod, float delay)
        {
            CreatureRig rig = Fight(mod, out Creature c, 3);
            rig.Sim.Hit(c, 9999, 1, 0, 0);
            Assert.IsFalse(c.IsAlive);
            int hits = 0; float at = -1, time = 0;
            rig.Run(delay + 1, () => { foreach (CreatureBlow b in rig.Sim.Blows) { hits++; at = time; } time += 1 / 60f; });
            Assert.AreEqual(1, hits);
            Assert.AreEqual(delay, at, .1f);
        }

        [Test]
        public void TheBurstCanBeEscaped()
        {
            CreatureRig rig = Fight(CreatureMods.Molten, out Creature c, 3);
            rig.Sim.Hit(c, 9999, 1, 0, 0);
            rig.Player(520, 500);
            int hits = 0;
            rig.Run(4, () => hits += rig.Sim.Blows.Count);
            Assert.AreEqual(0, hits);
        }

        [Test]
        public void StormCallerMarksTheGroundBeforeItStrikes()
        {
            CreatureRig rig = Fight(CreatureMods.StormCaller, out _, 15);
            Assert.IsTrue(rig.Until(() => rig.Sim.Zones.Any(z => z.Attack.Element == AttackElement.Lightning), 6) >= 0);
            DangerZone bolt = rig.Sim.Zones.First(z => z.Attack.Element == AttackElement.Lightning);
            Assert.AreEqual(72, bolt.HitTick - rig.Sim.Tick, 2);
            Assert.AreEqual(515, bolt.X, .01f);
        }

        [Test]
        public void TheShieldGoesFirstAndComesBackWhenLeftAlone()
        {
            CreatureRig rig = Fight(CreatureMods.Shielded, out Creature c, 200);
            float shield = c.Shield;
            Assert.AreEqual(c.MaxHealth / 2, shield, .01f);
            rig.Sim.Hit(c, shield - 1, 1, 0, 0);
            Assert.AreEqual(c.MaxHealth, c.Health, .01f);
            rig.Sim.Hit(c, 11, 1, 0, 0);
            Assert.AreEqual(c.MaxHealth - 10, c.Health, .01f);
            rig.Run(3.5f);
            Assert.AreEqual(0, c.Shield, .01f);
            rig.Run(5);
            Assert.AreEqual(shield, c.Shield, .01f);
        }

        [Test]
        public void SoulEatersGrowWithEachDeathNearby()
        {
            CreatureRig rig = Fight(CreatureMods.SoulEater, out Creature eater, 200);
            var prey = new List<Creature>();
            for (int i = 0; i < 7; i++) prey.Add(rig.Sim.AddTrial(Species.Cub, 503, 500, 0.5f));
            Creature far = rig.Sim.AddTrial(Species.Cub, 540, 500, 0.5f);
            float might = CreatureSim.Might(eater);
            rig.Sim.Hit(far, 9999, 1, 0, 0);
            Assert.AreEqual(0, eater.Souls);
            rig.Sim.Hit(prey[0], 9999, 1, 0, 0);
            Assert.AreEqual(1, eater.Souls);
            Assert.AreEqual(might * 1.1f, CreatureSim.Might(eater), .001f);
            foreach (Creature p in prey.Skip(1)) rig.Sim.Hit(p, 9999, 1, 0, 0);
            Assert.AreEqual(5, eater.Souls);
        }

        [Test]
        public void OnlyTheBloodthirstyFeed()
        {
            CreatureRig rig = Fight(CreatureMods.Bloodthirsty, out Creature c, 200);
            rig.Sim.Hit(c, 50, 1, 0, 0);
            rig.Sim.Feed(c, 10);
            Assert.AreEqual(c.MaxHealth - 20, c.Health, .01f);
            rig.Sim.SetTrialMods(CreatureMods.None);
            rig.Sim.Hit(c, 50, 1, 0, 0);
            rig.Sim.Feed(c, 10);
            Assert.AreEqual(c.MaxHealth - 50, c.Health, .01f);
        }

        [Test]
        public void GuestsSeeTheModsAndTheirZones()
        {
            CreatureRig host = Fight(All, out Creature c, 12), guest = Fight(CreatureMods.None, out Creature copy, 12);
            Assert.IsTrue(host.Until(() => host.Sim.Zones.Any(z => z.Attack.Element == AttackElement.Lightning), 8) >= 0);
            guest.Sim.Mirror(copy, CreatureSim.Capture(c));
            Assert.AreEqual(All, copy.Mods);
            Assert.AreEqual(c.Shield, copy.Shield);
            var zones = new List<DangerState>();
            host.Sim.CaptureZones(zones);
            guest.Sim.MirrorZones(zones);
            Assert.AreEqual(host.Sim.Zones.Count, guest.Sim.Zones.Count);
            Assert.AreEqual(string.Join(" ", host.Sim.Zones.Select(z => z.Attack.Name)), string.Join(" ", guest.Sim.Zones.Select(z => z.Attack.Name)));
        }
    }
}
