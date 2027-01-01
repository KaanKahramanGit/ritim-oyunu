using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    [TestFixture]
    public sealed class FlaskTests
    {
        private static CombatSim Start(int charge = 100)
        {
            var sim = new CombatSim(new CombatSettings { HealthRegenPerSecond = 0, ManaRegenPerSecond = 0 });
            sim.Add(0, 0, 0);
            var state = new FighterState();
            sim.Capture(0, state);
            state.Health = state.Mana = 10;
            state.HealthFlask = state.ManaFlask = new FlaskState(charge);
            sim.Restore(0, state, 0, true);
            sim.SetEquipment(0, CombatSim.HealthBottle | CombatSim.ManaBottle);
            return sim;
        }

        [Test]
        public void FiveSecondsCannotBeRefreshedOrStackedBySpamming()
        {
            var sim = Start();
            Fighter f = sim.Fighters[0];
            sim.EnterFight(0);
            for (int i = 0; i < 300; i++)
            {
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.DrinkHealth));
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.DrinkHealth));
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.DrinkMana));
                sim.Step();
                Assert.AreEqual(80, f.HealthFlask.Charge);
                Assert.AreEqual(80, f.ManaFlask.Charge);
                Assert.AreEqual(299 - i, f.HealthFlask.Left);
                Assert.AreEqual(10 + (i + 1) * .1, f.Health, 1e-6);
                Assert.AreEqual(f.Health, f.Mana, 1e-6);
            }
            Assert.AreEqual(DrinkResult.Ready, sim.CanDrink(0, true));
        }

        [Test]
        public void OnlyKillerRefillsAndEquipmentDoesNotResetCharge()
        {
            var sim = Start(17);
            sim.Add(2, 2, 90);
            sim.RefillFlasks(1, 5);
            Assert.AreEqual(DrinkResult.Empty, sim.CanDrink(0, false));
            sim.RefillFlasks(0, 3);
            sim.SetEquipment(0, 0);
            Assert.AreEqual(DrinkResult.Missing, sim.CanDrink(0, false));
            sim.SetEquipment(0, CombatSim.ManaBottle);
            sim.Submit(new CombatCommand(0, 0, CombatAction.DrinkMana));
            sim.Step();
            Assert.AreEqual(0, sim.Fighters[0].ManaFlask.Charge);
            Assert.AreEqual(20, sim.Fighters[0].HealthFlask.Charge);
            sim.RefillFlasks(0, 5);
            Assert.AreEqual(299, sim.Fighters[0].ManaFlask.Left);
            Assert.AreEqual(100, sim.Fighters[1].ManaFlask.Charge);
        }

        [Test]
        public void LevelAppliesAtUseAndReplayPreservesProgress()
        {
            var sim = Start();
            sim.SetHeroLevel(0, 3);
            sim.Submit(new CombatCommand(0, 0, CombatAction.DrinkHealth));
            sim.Step();
            var state = new FighterState();
            sim.Capture(0, state);
            sim.SetHeroLevel(0, 15);
            sim.Step();
            sim.Restore(0, state, 0, true);
            sim.Replay(0, 1, null, 0, false);
            for (int i = 2; i < 300; i++) sim.Step();
            Assert.AreEqual(50, sim.Fighters[0].Health, 1e-6);
            Assert.AreEqual(100, sim.FlaskAmount(0), 1e-6);
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.DrinkHealth));
            for (int i = 0; i < 300; i++) sim.Step();
            Assert.AreEqual(sim.MaxHealth(0), sim.Fighters[0].Health, 1e-6);
            Assert.AreEqual(DrinkResult.Full, sim.CanDrink(0, false));
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.DrinkHealth));
            sim.Step();
            Assert.AreEqual(60, sim.Fighters[0].HealthFlask.Charge);
        }
    }
}
