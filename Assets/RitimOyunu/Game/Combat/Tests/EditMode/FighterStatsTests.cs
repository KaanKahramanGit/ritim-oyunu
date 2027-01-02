using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    [TestFixture]
    public sealed class FighterStatsTests
    {
        /// <summary>A (0) kuzeye, B (1) güneye bakar; aralarında 1,5 m vardır.</summary>
        private static CombatSim Duel(FighterStats a = null, FighterStats b = null)
        {
            var sim = new CombatSim(new CombatSettings { BrewTime = 0 }); // gazın bıraktığı zehir AbilityTests'te ölçülür
            sim.Add(0, 0, 0);
            sim.Add(0, 1.5, 180);
            if (a != null) sim.SetStats(0, a);
            if (b != null) sim.SetStats(1, b);
            return sim;
        }

        private static void Do(CombatSim sim, int who, CombatAction action, double aim) =>
            Assert.IsTrue(sim.Submit(new CombatCommand(sim.Tick, who, action, aim)));

        private static void Steps(CombatSim sim, int count)
        {
            for (int i = 0; i < count; i++) sim.Step();
        }

        /// <summary>A'nın hafif saldırısının darbeye ve boşa çıkana kadar geçen adımları.</summary>
        private static void Measure(FighterStats stats, out int strike, out int free)
        {
            CombatSim sim = Duel(stats);
            Do(sim, 0, CombatAction.Attack, 0);
            sim.Step();
            strike = free = 0;
            for (int i = 1; i < 300 && free == 0; i++)
            {
                sim.Step();
                FighterPhase phase = sim.Fighters[0].Phase;
                if (strike == 0 && phase == FighterPhase.Strike) strike = i;
                if (phase == FighterPhase.Free) free = i;
            }
        }

        [Test]
        public void AttackRateChangesWholeAttackButNeverTheWindup()
        {
            Measure(new FighterStats(), out int strike, out int normal);
            Assert.AreEqual(60, normal);
            Measure(new FighterStats { AttackRate = 1.2 }, out int fastStrike, out int fast);
            Assert.AreEqual(strike, fastStrike);
            Assert.AreEqual(50, fast);
            Measure(new FighterStats { AttackRate = 0.8 }, out int slowStrike, out int slow);
            Assert.AreEqual(strike, slowStrike);
            Assert.AreEqual(75, slow);
            Measure(new FighterStats { AttackRate = 5 }, out _, out int fastest);
            Assert.AreEqual(42, fastest); // toparlanma 0,1 sn'nin altına inmez
        }

        [Test]
        public void DamageUsesAttackerAndTargetStats()
        {
            CombatSim sim = Duel(new FighterStats { MeleeDamage = 1.5 }, new FighterStats { DamageTaken = 0.5 });
            Do(sim, 0, CombatAction.Attack, 0);
            Steps(sim, 31);
            Assert.AreEqual(100 - 12 * 1.5 * 0.5, sim.Fighters[1].Health, 1e-9);
        }

        [TestCase(RangedKind.Arrow, 10.0)]
        [TestCase(RangedKind.Magic, 0.0)]
        [TestCase(RangedKind.Poison, 0.0)]
        public void RangedDamageUsesItsOwnStat(RangedKind kind, double extra)
        {
            CombatSim plain = Duel(), strong = Duel(new FighterStats { ProjectileDamage = 2 });
            foreach (CombatSim sim in new[] { plain, strong })
            {
                sim.Report(new RangedHit(kind, 0, 1, 0, 0));
                sim.Step();
            }
            Assert.AreEqual(extra, plain.Fighters[1].Health - strong.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void ArmourDoesNotStopPoisonButResistDoes()
        {
            CombatSim armour = Duel(null, new FighterStats { DamageTaken = 0.5 }), resist = Duel(null, new FighterStats { PoisonTaken = 0.5 });
            foreach (CombatSim sim in new[] { armour, resist })
            {
                sim.Report(new RangedHit(RangedKind.Poison, 0, 1, 0, 0));
                Steps(sim, 61);
            }
            Assert.AreEqual(100 - Touch, armour.Fighters[1].Health, 1e-9);
            Assert.AreEqual(100 - Touch / 2, resist.Fighters[1].Health, 1e-9);
        }

        /// <summary>Gaza bir kez değmenin hasarı: bir vuruşluk zehir, oyuncu payıyla.</summary>
        private static readonly double Share = new CombatSettings().PoisonOnPlayers, Touch = 4 * 2 * Share;

        private static double After(CombatSim sim, RangedKind kind, double seconds)
        {
            sim.Report(new RangedHit(kind, 0, 1, 0, 0));
            Steps(sim, CombatSim.ToTicks(seconds));
            return 100 - sim.Fighters[1].Health;
        }

        [Test]
        public void VenomShareAddsPoisonToEveryHitButPoison()
        {
            Assert.AreEqual(10 + 5 * Share, After(Duel(new FighterStats { VenomShare = 0.5 }), RangedKind.Arrow, 5), 0.1);
            Assert.AreEqual(10 + 2.5 * Share, After(Duel(new FighterStats { VenomShare = 0.5 }, new FighterStats { PoisonTaken = 0.5 }), RangedKind.Arrow, 5), 0.1);
            Assert.AreEqual(Touch, After(Duel(new FighterStats { VenomShare = 0.5 }), RangedKind.Poison, 5), 1e-9);
            Assert.AreEqual(20, After(Duel(new FighterStats { VenomShare = 0.5 }), RangedKind.FallingTree, 5), 1e-9);
        }

        [Test]
        public void VenomStacksUpToItsLimit()
        {
            CombatSim sim = Duel(new FighterStats { VenomShare = 0.4, ProjectileDamage = 0.1 }); // darbe 1, zehri 0,4
            for (int i = 0; i < 12; i++) sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0));
            Steps(sim, 1);
            Assert.AreEqual(1, sim.Fighters[1].Effects.Count);
            double before = sim.Fighters[1].Health;
            Steps(sim, 60);
            Assert.AreEqual(5 * 0.4 / 4 * Share, before - sim.Fighters[1].Health, 0.02);
        }

        [TestCase(RangedKind.Magic, 5.0)]
        [TestCase(RangedKind.Drum, 8.0)]
        [TestCase(RangedKind.Arrow, 10.0)]
        public void ElementResistOnlyStopsItsElement(RangedKind kind, double expected) =>
            Assert.AreEqual(expected, After(Duel(null, new FighterStats { ColdTaken = 0.5 }), kind, 0.1), 1e-9);

        [Test]
        public void ExhaustedTargetTakesMoreFromEveryKind()
        {
            CombatSim sim = Duel(new FighterStats { ExhaustedDamage = 1.5 });
            for (int i = 0; i < 12 && sim.Fighters[1].Phase != FighterPhase.Exhausted; i++)
            {
                Do(sim, 1, CombatAction.Dodge, 90);
                Steps(sim, 31);
            }
            Assert.IsTrue(sim.Fighters[1].Phase == FighterPhase.Exhausted);
            double before = sim.Fighters[1].Health;
            sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0));
            Steps(sim, 1);
            Assert.AreEqual(15, before - sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void SwappingStatsNeverHeals()
        {
            CombatSim sim = Duel();
            sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 1.5));
            sim.Step();
            Assert.AreEqual(90, sim.Fighters[0].Health, 1e-9);
            sim.SetStats(0, new FighterStats { ExtraHealth = 50, ExtraStamina = 20 });
            Assert.AreEqual(150, sim.MaxHealth(0), 0);
            Assert.AreEqual(135, sim.Fighters[0].Health, 1e-9);
            Assert.AreEqual(120, sim.Fighters[0].Stamina, 1e-9);
            sim.SetStats(0, new FighterStats());
            Assert.AreEqual(90, sim.Fighters[0].Health, 1e-9);
            sim.SetStats(0, new FighterStats { ExtraHealth = -500 });
            Assert.IsTrue(sim.Fighters[0].IsAlive && sim.Fighters[0].Health > 0);
        }

        [Test]
        public void BlockedHitCostUsesBothSides()
        {
            CombatSim sim = Duel(new FighterStats { StaminaDamage = 1.2 }, new FighterStats { BlockedCost = 0.5, StaminaRegen = 0 });
            Do(sim, 1, CombatAction.BlockDown, 180);
            sim.Step();
            Do(sim, 0, CombatAction.Attack, 0);
            Steps(sim, 31);
            Assert.AreEqual(100 - 10 - 25 * 1.2 * 0.5, sim.Fighters[1].Stamina, 1e-9);
        }

        [Test]
        public void SpeedStatsReachMovementAndDodge()
        {
            CombatSim sim = Duel(new FighterStats { MoveSpeed = 1.1, DodgeDistance = 1.5 });
            Assert.AreEqual(1.1, sim.MoveScale(0), 1e-9);
            Assert.AreEqual(1, sim.MoveScale(1), 0);
            Do(sim, 0, CombatAction.Dodge, 90);
            Do(sim, 1, CombatAction.Dodge, 90);
            sim.Step();
            Assert.AreEqual(sim.ForcedSpeed(1) * 1.5, sim.ForcedSpeed(0), 1e-9);
        }

        [Test]
        public void GearStatsReachTheRules()
        {
            CombatSim Alone(FighterStats s)
            {
                var sim = new CombatSim(new CombatSettings());
                sim.Add(0, 0, 0);
                sim.SetStats(0, s);
                return sim;
            }
            Assert.AreEqual(1.1, Alone(new FighterStats { TravelSpeed = 1.1 }).MoveScale(0), 1e-9);
            CombatSim fight = Alone(new FighterStats { TravelSpeed = 1.1 });
            fight.EnterFight(0);
            fight.Step();
            Assert.AreEqual(1, fight.MoveScale(0), 1e-9);
            Assert.AreEqual(new CombatSettings().FlaskBase * 1.5, Alone(new FighterStats { FlaskPower = 1.5 }).FlaskAmount(0), 1e-9);

            CombatSim dash = Alone(new FighterStats { DodgeCost = 0.5 });
            Do(dash, 0, CombatAction.Dodge, 0);
            Steps(dash, 10);
            CombatSim plain = Alone(new FighterStats());
            Do(plain, 0, CombatAction.Dodge, 0);
            Steps(plain, 10);
            Assert.AreEqual((100 - plain.Fighters[0].Stamina) / 2, 100 - dash.Fighters[0].Stamina, 1e-6);

            CombatSim kill = Duel(new FighterStats { KillHeal = 5, MeleeDamage = 50 }, new FighterStats { MeleeDamage = 1 });
            Do(kill, 1, CombatAction.Attack, 180);
            Steps(kill, 70);
            double hurt = kill.Fighters[0].Health;
            Assert.Less(hurt, 95);
            Do(kill, 0, CombatAction.Attack, 0);
            Steps(kill, 40);
            Assert.IsFalse(kill.Fighters[1].IsAlive);
            Assert.AreEqual(hurt + 5, kill.Fighters[0].Health, 1e-6);
        }

        [Test]
        public void HeavyDamageRaisesOnlyHeavyAttacks()
        {
            double Hit(CombatAction action, double heavy)
            {
                CombatSim sim = Duel(new FighterStats { HeavyDamage = heavy });
                Do(sim, 0, action, 0);
                Steps(sim, 90);
                return 100 - sim.Fighters[1].Health;
            }
            Assert.AreEqual(Hit(CombatAction.Attack, 1), Hit(CombatAction.Attack, 1.5), 1e-9);
            double plain = Hit(CombatAction.AttackHold, 1);
            Assert.Greater(plain, Hit(CombatAction.Attack, 1));
            Assert.AreEqual(plain * 1.5, Hit(CombatAction.AttackHold, 1.5), 1e-9);
        }

        [Test]
        public void ChillSlowsAndColdResistanceShortensIt()
        {
            var sim = new CombatSim(new CombatSettings());
            sim.Add(0, 0, 0);
            sim.Add(0, 50, 0);
            sim.SetStats(1, new FighterStats { ColdTaken = 0.5 });
            sim.ChillFor(0, 2);
            sim.ChillFor(0, 0.5); // kısa olan uzunu kesmez
            sim.ChillFor(1, 2);
            Assert.AreEqual(0.6, sim.MoveScale(0), 1e-9);
            Steps(sim, 90);
            Assert.AreEqual(0.6, sim.MoveScale(0), 1e-9);
            Assert.AreEqual(1, sim.MoveScale(1), 1e-9);
            Steps(sim, 40);
            Assert.AreEqual(1, sim.MoveScale(0), 1e-9);
        }

        [Test]
        public void GroundHitsUseTheirElementAndDoNotStagger()
        {
            var sim = new CombatSim(new CombatSettings());
            sim.Add(0, 0, 0);
            sim.SetStats(0, new FighterStats { FireTaken = 0.5 });
            sim.Report(new RangedHit(RangedKind.Ground, 0, 0, 0, 0, 10, element: DamageElement.Fire));
            sim.Step();
            Assert.AreEqual(95, sim.Fighters[0].Health, 1e-6);
            Assert.AreEqual(FighterPhase.Free, sim.Fighters[0].Phase);
        }
    }
}
