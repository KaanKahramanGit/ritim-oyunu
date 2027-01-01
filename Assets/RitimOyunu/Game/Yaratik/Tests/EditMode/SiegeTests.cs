using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Base'i kuşatan sürünün yapılara vurması ve koruyucuların karşılığı.</summary>
    [TestFixture]
    public sealed class SiegeTests
    {
        /// <summary>Batısında tek parça sur olan base; sur yıkılınca yol ana binaya açılır.</summary>
        private sealed class Works : ISiegeWorks
        {
            public float Wall = 60, Main = 100000;
            public SiegeSpot Toward(float x, float y) => Wall > 0 && x < 390 ? new SiegeSpot { Id = 5, X = 390, Y = 400, Radius = 1 } : new SiegeSpot { Id = 0, X = 400, Y = 400, Radius = 3 };
        }

        private static CreatureRig Siege(out Works works, out Clan camp)
        {
            var rig = new CreatureRig();
            camp = rig.Camp(Family.Horned, 200, 400, Species.GreatHorn, Species.Scout, Species.Rammer, Species.Cub, Species.Cub);
            rig.Player(900, 900);
            works = new Works();
            rig.Villages.Add(new VillageSpot { X = 400, Y = 400, Works = works });
            rig.Run(0.1f);
            Assert.IsTrue(rig.Sim.BringSiege(0));
            Assert.IsFalse(rig.Sim.BringSiege(0));
            return rig;
        }

        private static void Run(CreatureRig rig, Works works, float seconds, System.Action each = null)
        {
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                rig.Run(1f / 60);
                foreach (SiegeBlow b in rig.Sim.SiegeBlows) if (b.Structure == 0) works.Main -= b.Damage; else { Assert.AreEqual(5, b.Structure); works.Wall -= b.Damage; }
                each?.Invoke();
            }
        }

        [Test]
        public void TheHerdBreaksTheWallThenTheMainBuilding()
        {
            CreatureRig rig = Siege(out Works works, out Clan camp);
            Run(rig, works, 40);
            Assert.LessOrEqual(works.Wall, 0);
            Assert.IsTrue(works.Main < 100000 - 100);
            Assert.IsTrue(rig.Sim.IsBesieged(0));
            Assert.AreEqual(0, rig.Sim.Blows.Count);
        }

        [Test]
        public void WithoutStructuresTheyOnlySurround()
        {
            CreatureRig rig = Siege(out Works works, out _);
            rig.Villages[0] = new VillageSpot { X = 400, Y = 400 };
            Run(rig, works, 20);
            Assert.AreEqual(100000, works.Main);
            Assert.IsTrue(rig.Sim.IsBesieged(0));
        }

        [TestCase(Family.Horned)]
        [TestCase(Family.Lost)]
        [TestCase(Family.Stone)]
        public void TheGuardDrivesTheHerdAwayAlone(Family family)
        {
            CreatureRig rig = Siege(out Works works, out Clan camp);
            works.Wall = 0;
            var guard = new GuardSim(rig.Sim, rig.Set, family, 400, 400, s => (int)s % 4 == 3 ? 2 : 0.8f, i => i == 1);
            Run(rig, works, 90, guard.Step);
            Assert.AreEqual(RaidState.None, camp.Raid);
            Assert.IsTrue(works.Main > 100000 - 800, family + " " + works.Main); // En düşük seviyeli base bile boss'u ayaktayken dayanır
        }
    }
}
