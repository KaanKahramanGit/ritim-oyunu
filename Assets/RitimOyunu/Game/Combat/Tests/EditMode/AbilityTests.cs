using System;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    /// <summary>Tuşlardaki yetenekler, mana, süren etkiler ve savaş dışında dinlenme.</summary>
    [TestFixture]
    public sealed class AbilityTests
    {
        private static readonly CombatSettings S = new CombatSettings();

        private static CombatSim Duel(params AbilitySettings[] abilities) => DuelAt(1.5, abilities);

        /// <summary>0 kuzeye, 1 ona bakar; aralarında distance metre vardır.</summary>
        private static CombatSim DuelAt(double distance, params AbilitySettings[] abilities)
        {
            var sim = new CombatSim(S);
            sim.Add(0, 0, 0);
            sim.Add(0, distance, 180);
            sim.SetAbilities(0, abilities.Select(a => new AbilitySlot(a)).ToArray());
            return sim;
        }

        private static void Do(CombatSim sim, int fighter, CombatAction action, double aim = 0, int slot = 0) =>
            Assert.IsTrue(sim.Submit(new CombatCommand(sim.Tick, fighter, action, aim, slot)));

        private static int Run(CombatSim sim, double seconds, CombatEventKind count = CombatEventKind.Hit)
        {
            int seen = 0;
            for (int i = 0; i < CombatSim.ToTicks(seconds); i++)
            {
                sim.Step();
                seen += sim.Events.Count(e => e.Kind == count);
            }
            return seen;
        }

        private static AbilitySettings Cone(double damage = 20) => new AbilitySettings { Name = "Dilim", Shape = AbilityShape.Cone, Damage = damage };

        // ---- mana, bekleme ve iptal

        [Test]
        public void AbilitySpendsManaNotStaminaAndWaits()
        {
            CombatSim sim = Duel(Cone());
            Fighter me = sim.Fighters[0], other = sim.Fighters[1];
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.4);
            Assert.IsTrue(me.Casting != null && me.Phase == FighterPhase.Windup);
            Assert.AreEqual(100, me.Mana, 1e-9); // hazırlık bedavadır, bedel çıkınca ödenir
            Run(sim, 1);
            Assert.AreEqual(80, me.Mana, 1e-9);
            Assert.AreEqual(100, me.Stamina, 1e-9);
            Assert.AreEqual(80, other.Health, 1e-9);
            Assert.IsTrue(sim.CooldownLeft(0, 0) > 8 && sim.CooldownFraction(0, 0) < 1);

            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Assert.AreEqual(80, other.Health, 1e-9); // beklerken çıkmaz
            Run(sim, 9);
            double before = other.Health; // savaş bitince biraz can doldu
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.7);
            Assert.AreEqual(before - 20, other.Health, 1);
        }

        [Test]
        public void ClosedOrTooExpensiveAbilityDoesNotStart()
        {
            CombatSim sim = Duel();
            sim.SetAbilities(0, new[] { new AbilitySlot(Cone(), open: false), new AbilitySlot(new AbilitySettings { ManaCost = 101, Damage = 5 }) });
            for (int slot = -1; slot < 3; slot++)
            {
                Do(sim, 0, CombatAction.Ability, slot: slot);
                sim.Step();
                Assert.IsTrue(sim.Fighters[0].Phase == FighterPhase.Free);
                Assert.IsFalse(sim.IsReady(0, slot));
            }
        }

        [Test]
        public void CancelledAbilityKeepsManaAndCooldown()
        {
            CombatSim sim = Duel(Cone());
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.3);
            Do(sim, 0, CombatAction.Cancel);
            Run(sim, 1);
            Assert.AreEqual(100, sim.Fighters[0].Mana, 1e-9);
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);
            Assert.IsTrue(sim.IsReady(0, 0));
        }

        [Test]
        public void RechargeAndPowerComeFromTheSlot()
        {
            CombatSim sim = Duel();
            sim.SetAbilities(0, new[] { new AbilitySlot(Cone(), true, 1.5, 2) });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.7);
            Assert.AreEqual(70, sim.Fighters[1].Health, 1e-9);
            Assert.LessOrEqual(sim.CooldownLeft(0, 0), 5);
        }

        [Test]
        public void SwappingCharactersDoesNotResetCooldown()
        {
            AbilitySettings mine = Cone();
            CombatSim sim = Duel(mine);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            sim.SetAbilities(0, new[] { new AbilitySlot(Cone()) });
            Assert.IsTrue(sim.IsReady(0, 0));
            sim.SetAbilities(0, new[] { new AbilitySlot(mine) });
            Assert.IsFalse(sim.IsReady(0, 0));
        }

        // ---- darbe

        [Test]
        public void BlockAndDodgeWorkAgainstAbilities()
        {
            CombatSim sim = Duel(Cone());
            Do(sim, 1, CombatAction.BlockDown, 180);
            Run(sim, 0.4);
            Do(sim, 0, CombatAction.Ability);
            Assert.AreEqual(1, Run(sim, 0.7, CombatEventKind.Blocked));
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);

            sim = Duel(Cone());
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.45);
            Do(sim, 1, CombatAction.Dodge, 90);
            Run(sim, 0.5);
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void ManyHitsLandOncePerBeat()
        {
            var spin = new AbilitySettings { Shape = AbilityShape.Circle, Damage = 5, Hits = 5, Strike = 2, Radius = 3, MoveScale = 0.5 };
            CombatSim sim = Duel(spin);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.6);
            Assert.AreEqual(0.5, sim.MoveScale(0), 1e-9);
            Assert.AreEqual(4, Run(sim, 2.5));
            Assert.AreEqual(75, sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void ConeMissesBehindAndFar()
        {
            foreach (double z in new[] { -1.5, 5 })
            {
                CombatSim sim = DuelAt(z, Cone());
                Do(sim, 0, CombatAction.Ability);
                Assert.AreEqual(0, Run(sim, 1));
            }
        }

        [Test]
        public void AimedAbilityLandsWhereTheMouseIs()
        {
            foreach (double aim in new[] { 0.0, 30, 80, 135, 180, 260 })
            {
                CombatSim sim = Duel(new AbilitySettings { Shape = AbilityShape.Ground });
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Ability, aim, 0, 7));
                double seconds = 0;
                for (int i = 0; i < 90 && seconds == 0; i++)
                {
                    sim.Step();
                    if (sim.Events.Any(e => e.Kind == CombatEventKind.AbilityCast)) seconds = i / (double)CombatSim.TicksPerSecond;
                }
                Assert.AreEqual(aim, sim.Fighters[0].ActionDirection, 1e-6);
                Assert.AreEqual(7, sim.Fighters[0].AimDistance, 0);
                Assert.AreEqual(aim <= 45 ? 0.5 : 0.5 + S.BackTurnTime, seconds, 0.02); // dönüş bedava değil
            }
        }

        [Test]
        public void DashMovesForwardOrBack()
        {
            foreach (double dash in new[] { 5.0, -5.0 })
            {
                CombatSim sim = Duel(new AbilitySettings { Shape = AbilityShape.Dash, Dash = dash, Strike = 0.25 });
                Do(sim, 0, CombatAction.Ability, 90);
                double moved = 0;
                for (int i = 0; i < 60; i++)
                {
                    sim.Step();
                    double speed = sim.ForcedSpeed(0);
                    moved += speed / CombatSim.TicksPerSecond;
                    if (speed > 0) Assert.AreEqual(dash > 0 ? 90 : 270, sim.ForcedDirection(0), 1e-9);
                }
                Assert.AreEqual(5, moved, 1e-6);
                Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9); // yarıçapı olmayan atılma vurmaz
            }
        }

        [Test]
        public void SafeAndUnstoppableAbilitiesResist()
        {
            CombatSim sim = Duel(new AbilitySettings { Shape = AbilityShape.Circle, Strike = 2, Damage = 1, Radius = 3, Safe = true });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.6);
            sim.Report(new RangedHit(RangedKind.HeavyArrow, 1, 0, 0, 3));
            sim.Step();
            Assert.AreEqual(100, sim.Fighters[0].Health, 1e-9);

            sim = Duel(new AbilitySettings { Shape = AbilityShape.Self, Unstoppable = true });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.2);
            sim.Report(new RangedHit(RangedKind.HeavyArrow, 1, 0, 0, 3));
            sim.Step();
            Assert.IsTrue(sim.Fighters[0].Health < 100 && sim.Fighters[0].Phase == FighterPhase.Windup);
        }

        [Test]
        public void ReportedAbilityHitUsesItsOwnNumbers()
        {
            var meteor = new AbilitySettings { Shape = AbilityShape.Ground, Type = DamageType.Spell, Damage = 40, Stagger = 0.5, Push = 2, CanBeBlocked = false, StartsFight = false };
            CombatSim sim = Duel(meteor);
            sim.SetStats(0, new FighterStats { SpellDamage = 1.5, MeleeDamage = 3 });
            Do(sim, 1, CombatAction.BlockDown, 180);
            Run(sim, 0.4);
            sim.Report(new RangedHit(meteor, 1, 0, 1, 0, 0));
            sim.Step();
            Fighter target = sim.Fighters[1];
            Assert.AreEqual(40, target.Health, 1e-9);
            Assert.IsTrue(target.Phase == FighterPhase.Staggered);
            Assert.AreEqual(0, sim.ForcedDirection(1), 1e-9);
            Assert.IsFalse(target.InFight);
        }

        // ---- durdurulana kadar sürenler

        private static AbilitySettings Endless(double mana, double health) => new AbilitySettings
            { Shape = AbilityShape.Circle, Damage = 1, Hits = 2, Strike = 1, Radius = 3, ManaCost = 10, Cooldown = 5, Channel = true, ManaPerSecond = mana, HealthPerSecond = health };

        [Test]
        public void ChannelRunsUntilPressedAgainAndThenCoolsDown()
        {
            CombatSim sim = Duel(Endless(5, 0));
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.5);
            Assert.AreEqual(16, Run(sim, 8));
            Fighter me = sim.Fighters[0];
            Assert.IsTrue(me.IsChannelling);
            Assert.AreEqual(50, me.Mana, 0.2);
            Assert.AreEqual(0, sim.CooldownLeft(0, 0), 0);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.1);
            Assert.IsTrue(!me.IsChannelling && me.Phase == FighterPhase.Recovery);
            Assert.IsTrue(sim.CooldownLeft(0, 0) > 4.8);
            Run(sim, 1);
            Assert.IsTrue(me.Phase == FighterPhase.Free); // durduran basış yeniden başlatmaz
        }

        [Test]
        public void FreeManaTurnsOffOnlyTheManaPrice()
        {
            var sim = new CombatSim(new CombatSettings { FreeMana = true });
            sim.Add(0, 0, 0);
            sim.Add(0, 2, 180);
            sim.SetAbilities(0, new[] { new AbilitySlot(new AbilitySettings { ManaCost = 500, Damage = 5 }), new AbilitySlot(Endless(50, 0)), new AbilitySlot(Endless(0, 40)) });
            Fighter me = sim.Fighters[0];
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 2);
            Assert.AreEqual(100, me.Mana, 1e-9);
            Assert.IsTrue(sim.CooldownLeft(0, 0) > 0); // bekleme süresi yine işler
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 8);
            Assert.IsTrue(me.IsChannelling);
            Assert.AreEqual(100, me.Mana, 1e-9);
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 1);
            Do(sim, 0, CombatAction.Ability, slot: 2);
            Run(sim, 4);
            Assert.IsTrue(!me.IsChannelling && me.Health < 50); // can bedeli de işler
        }

        [Test]
        public void ChannelStopsWhenItsPriceRunsOut()
        {
            CombatSim sim = Duel(Endless(30, 0));
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 4.5);
            Assert.IsFalse(sim.Fighters[0].IsChannelling);
            Assert.LessOrEqual(sim.Fighters[0].Mana, 0.6);

            sim = Duel(Endless(0, 40));
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 4);
            Assert.IsTrue(sim.Fighters[0].IsAlive && !sim.Fighters[0].IsChannelling);
            Assert.AreEqual(1, sim.Fighters[0].Health, 0.7);
        }

        [Test]
        public void HealthCostNeverKillsTheUser()
        {
            CombatSim sim = Duel(new AbilitySettings { Shape = AbilityShape.Self, ManaCost = 0, HealthCost = 60 });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Assert.AreEqual(40, sim.Fighters[0].Health, 1.1);
            Run(sim, 9);
            Assert.IsFalse(sim.IsReady(0, 0));
        }

        // ---- süren etkiler

        [Test]
        public void BuffScalesAndEndsOnTime()
        {
            var shout = new AbilitySettings { Shape = AbilityShape.Self, SelfEffect = new AbilityEffect { Duration = 2, Damage = 1.2, MoveSpeed = 1.1 } };
            CombatSim sim = Duel(shout);
            sim.SetStats(0, new FighterStats { BuffPower = 1.5, MeleeDamage = 2 });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.6);
            Fighter me = sim.Fighters[0];
            Assert.AreEqual(2.6, me.Stats.MeleeDamage, 1e-9);
            Assert.AreEqual(1.15, me.Stats.MoveSpeed, 1e-9);
            sim.SetStats(0, new FighterStats { BuffPower = 1.5 }); // ağaç değişse de etki sürer
            Assert.AreEqual(1.3, me.Stats.MeleeDamage, 1e-9);
            Run(sim, 2);
            Assert.AreEqual(1, me.Stats.MeleeDamage, 1e-9);
            Assert.AreEqual(0, me.Effects.Count);
        }

        [Test]
        public void SlowRenewsInsteadOfStacking()
        {
            var ice = new AbilitySettings { Damage = 1, TargetEffect = new AbilityEffect { Duration = 1, MoveSpeed = 0.5 } };
            CombatSim sim = Duel(ice);
            for (int i = 0; i < 3; i++)
            {
                sim.Report(new RangedHit(ice, 1, 0, 1, 0, 0));
                Run(sim, 0.5);
            }
            Assert.AreEqual(1, sim.Fighters[1].Effects.Count);
            Assert.AreEqual(0.5, sim.MoveScale(1), 1e-9);
            Run(sim, 0.6);
            Assert.AreEqual(1, sim.MoveScale(1), 1e-9);
        }

        [Test]
        public void VenomKillsOverTimeAndHealingStopsAtTheTop()
        {
            var venom = new AbilitySettings { Damage = 90, TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 5 } };
            CombatSim sim = Duel(venom, new AbilitySettings { Shape = AbilityShape.Self, Heal = 20 });
            sim.Report(new RangedHit(venom, 1, 0, 1, 0, 0));
            Run(sim, 1.1);
            Assert.AreEqual(10 - 5 * S.PoisonOnPlayers, sim.Fighters[1].Health, 1e-9);
            Assert.AreEqual(1, Run(sim, 2, CombatEventKind.Died));
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 1);
            Assert.AreEqual(100, sim.Fighters[0].Health, 1e-9);
            sim.Revive(1);
            Assert.AreEqual(0, sim.Fighters[1].Effects.Count);
        }

        [Test]
        public void HealPowerRaisesHealing()
        {
            CombatSim sim = Duel(new AbilitySettings { Shape = AbilityShape.Self, Heal = 20 });
            sim.SetStats(0, new FighterStats { HealPower = 1.5 });
            sim.Report(new RangedHit(new AbilitySettings { Damage = 60, StartsFight = false }, 1, 1, 0, 0, 1));
            sim.Step();
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Assert.AreEqual(70, sim.Fighters[0].Health, 1e-9);
        }

        [Test]
        public void SmokeHidesUntilTheFirstStrike()
        {
            var smoke = new AbilitySettings { Shape = AbilityShape.Self, SelfEffect = new AbilityEffect { Duration = 4, Hidden = true } };
            CombatSim sim = Duel(smoke, Cone());
            sim.Report(new RangedHit(RangedKind.Drum, 1, 0, 0, 1)); // savaş sürerken de kaybolur
            sim.Step();
            Fighter me = sim.Fighters[0];
            Run(sim, 0.5);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1.2);
            Assert.IsTrue(me.IsHidden);
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 0.1);
            Assert.IsFalse(me.IsHidden);

            sim = Duel(smoke);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Assert.IsTrue(sim.Fighters[0].IsHidden);
            sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 1));
            Run(sim, 0.1);
            Assert.IsFalse(sim.Fighters[0].IsHidden);

            sim = Duel(smoke);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 5);
            Assert.IsFalse(sim.Fighters[0].IsHidden);
        }

        [Test]
        public void CleansingRemovesOnlyWhatOthersGave()
        {
            var ice = new AbilitySettings { Damage = 1, TargetEffect = new AbilityEffect { Duration = 9, MoveSpeed = 0.5 } };
            var speed = new AbilitySettings { Shape = AbilityShape.Self, SelfEffect = new AbilityEffect { Duration = 9, MoveSpeed = 1.2 } };
            CombatSim sim = Duel(speed, new AbilitySettings { Shape = AbilityShape.Self, Cleanses = true });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1.2);
            sim.Report(new RangedHit(ice, 1, 1, 0, 0, 1));
            Run(sim, 0.5);
            Assert.AreEqual(0.6, sim.MoveScale(0), 1e-9);
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 1.2);
            Assert.AreEqual(1.2, sim.MoveScale(0), 1e-9);
        }

        [Test]
        public void PoisonedStrikeUsesPoisonDamageForItsVenom()
        {
            var knife = new AbilitySettings { Damage = 10, TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 5 } };
            CombatSim sim = Duel(knife);
            sim.SetStats(0, new FighterStats { PoisonDamage = 2 });
            sim.Report(new RangedHit(knife, 1, 0, 1, 0, 0));
            Run(sim, 4.5);
            Assert.AreEqual(100 - 10 - 40 * S.PoisonOnPlayers, sim.Fighters[1].Health, 1e-9);
        }

        // ---- oyuncuya işleyen zehir

        /// <summary>Adım adım can kayıpları.</summary>
        private static System.Collections.Generic.List<(int Tick, double Loss)> Losses(CombatSim sim, double seconds, Action<int> before = null)
        {
            var losses = new System.Collections.Generic.List<(int, double)>();
            for (int i = 0; i < CombatSim.ToTicks(seconds); i++)
            {
                before?.Invoke(i);
                double health = sim.Fighters[1].Health;
                sim.Step();
                if (sim.Fighters[1].Health < health) losses.Add((sim.Tick, health - sim.Fighters[1].Health));
            }
            return losses;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(30)]
        [TestCase(59)]
        public void PoisonBitesOncePerBeatHoweverManyThereAre(int start)
        {
            var knife = new AbilitySettings { TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 4 } };
            var acid = new AbilitySettings { TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 3 } };
            CombatSim sim = Duel(knife);
            for (int i = 0; i < start; i++) sim.Step();
            sim.Report(new RangedHit(knife, 1, 0, 1, 0, 0));
            sim.Report(new RangedHit(acid, 1, 0, 1, 0, 0));
            var losses = Losses(sim, 6);
            Assert.AreEqual(4, losses.Count); // hangi tikte başlarsa başlasın dört saniye dört vuruştur
            for (int i = 0; i < 4; i++) Assert.AreEqual(7 * S.PoisonOnPlayers, losses[i].Loss, 1e-9);
            for (int i = 1; i < 4; i++) Assert.AreEqual(CombatSim.ToTicks(S.PoisonBeat), losses[i].Tick - losses[i - 1].Tick);
        }

        [Test]
        public void OverlappingCloudsOfOnePlayerCountOnce()
        {
            CombatSim sim = Duel();
            sim.Apply(new CombatSettings { BrewTime = 0 }); // yalnız gazın kendisi
            var losses = Losses(sim, 3.05, i =>
            {
                if (i < 170 && i % 30 == 5) for (int k = 0; k < 3; k++) sim.Report(new RangedHit(RangedKind.Poison, 0, 1, 0, 0));
                if (i < 170 && i % 30 == 20) sim.Report(new RangedHit(RangedKind.HeavyPoison, 0, 1, 0, 0));
            });
            Assert.AreEqual(3, losses.Count);
            foreach ((int _, double loss) in losses) Assert.AreEqual(S.HeavyPoison.Damage / S.PoisonInterval * S.PoisonBeat * S.PoisonOnPlayers, loss, 1e-9);
        }

        /// <summary>Simyacının düz vuruşu, asidi ve vebası üst üste biner: iki zehir iki kat, üç zehir üç kat vurur.</summary>
        [Test]
        public void DifferentPoisonsStackAndTheSameOneOnlyRenews()
        {
            var acid = new AbilitySettings { TargetEffect = new AbilityEffect { Duration = 6, DamagePerSecond = 4 } };
            var plague = new AbilitySettings { TargetEffect = new AbilityEffect { Duration = 6, DamagePerSecond = 4 } };
            for (int count = 1; count <= 3; count++)
            {
                CombatSim sim = Duel();
                for (int again = 0; again < 3; again++)
                {
                    sim.Report(new RangedHit(acid, 1, 0, 1, 0, 0));
                    if (count > 1) sim.Report(new RangedHit(plague, 1, 0, 1, 0, 0));
                    if (count > 2) sim.Report(new RangedHit(RangedKind.Poison, 0, 1, 0, 0));
                    sim.Step();
                }
                Assert.AreEqual(count, sim.PoisonStacks(1));
                Assert.AreEqual(0, sim.PoisonStacks(0));
                Run(sim, 2); // düz vuruşun gazı da geçsin
                double before = sim.Fighters[1].Health;
                Run(sim, 3);
                Assert.AreEqual(count * 4 * 3 * S.PoisonOnPlayers, before - sim.Fighters[1].Health, 1e-9);
                Run(sim, 2);
                Assert.AreEqual(0, sim.PoisonStacks(1)); // son değişten altı saniye sonra biter
            }
        }

        // ---- davul: basılınca her saniye bir vuruş

        private static AbilitySettings Drum(double damage = 8) => new AbilitySettings
            { Name = "Davul", Shape = AbilityShape.Circle, Radius = 3, Damage = damage, CanBeBlocked = false, Strike = 1, Recovery = 0.15, ManaCost = 6, Cooldown = 3, Channel = true, Pulse = true };

        private static AbilitySettings Song() => new AbilitySettings
            { Name = "Şifa", Shape = AbilityShape.Self, Strike = 1, Recovery = 0.15, ManaCost = 7, Cooldown = 3, Heal = 4, AllyRadius = 5, Channel = true, Pulse = true, StartsFight = false };

        [Test]
        public void DrumBeatsOncePerSecondAndEveryBeatCostsMana()
        {
            CombatSim sim = Duel(Drum());
            Fighter me = sim.Fighters[0];
            Do(sim, 0, CombatAction.Ability);
            while (me.Phase != FighterPhase.Strike) sim.Step();
            Assert.AreEqual(1, sim.Events.Count(e => e.Kind == CombatEventKind.Hit)); // ilk vuruş çıktığı anda
            Run(sim, 0.5);
            Assert.AreEqual(94, me.Mana, 1e-9);
            Assert.AreEqual(4, Run(sim, 4));
            Assert.AreEqual(70, me.Mana, 1e-9);
            Assert.AreEqual(60, sim.Fighters[1].Health, 1e-9);
            Do(sim, 0, CombatAction.Ability);
            Assert.AreEqual(0, Run(sim, 2)); // yeniden basınca susar
            Assert.IsTrue(!me.IsChannelling && me.Phase == FighterPhase.Free && sim.CooldownLeft(0, 0) > 0);
        }

        [Test]
        public void DrumFallsSilentWhenManaRunsOut()
        {
            CombatSim sim = Duel(Drum(1));
            Do(sim, 0, CombatAction.Ability);
            Assert.AreEqual(16, Run(sim, 20)); // 100 mana, vuruşu 6
            Assert.IsFalse(sim.Fighters[0].IsChannelling);
            Assert.AreEqual(4, sim.Fighters[0].Mana, 1e-9);
        }

        [Test]
        public void AnotherSkillOrDashCutsTheDrum()
        {
            CombatSim sim = Duel(Drum(), Song());
            Fighter me = sim.Fighters[0];
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Do(sim, 0, CombatAction.Ability, slot: 1);
            Run(sim, 1);
            Assert.IsTrue(me.IsChannelling && me.CastingSlot == 1); // tek basışla öteki davula geçer
            Do(sim, 0, CombatAction.Dodge, 90);
            Run(sim, 0.3);
            Assert.IsFalse(me.IsChannelling);
            Assert.AreEqual(FighterPhase.Dodge, me.Phase);
        }

        /// <summary>0 çalar; 1 yakındaki dost, 2 uzaktaki dost, 3 yakındaki rakip.</summary>
        private static CombatSim Band(AbilitySettings ability)
        {
            CombatSim sim = DuelAt(2, ability);
            sim.Add(0, 20, 180);
            sim.Add(2, 0, 180);
            sim.SetTeam(1, 0); sim.SetTeam(2, 0); sim.SetTeam(3, 1); sim.SetTeam(0, 0);
            return sim;
        }

        [Test]
        public void SongHealsNearbyFriendsOnly()
        {
            CombatSim sim = Band(Song());
            for (int i = 0; i < 4; i++) sim.Report(new RangedHit(RangedKind.Creature, i, i, 0, 0, 50));
            sim.Step();
            double[] before = sim.Fighters.Select(f => f.Health).ToArray();
            Assert.IsTrue(before.All(h => h < 60));
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 3.9);
            double[] gain = sim.Fighters.Select((f, i) => f.Health - before[i]).ToArray();
            Assert.AreEqual(16, gain[0], 1e-9);
            Assert.AreEqual(16, gain[1], 1e-9);
            Assert.AreEqual(0, gain[2], 1e-9);
            Assert.AreEqual(0, gain[3], 1e-9);
        }

        [Test]
        public void TempoReachesFriendsAndTheirCleanseKeepsIt()
        {
            CombatSim sim = Band(new AbilitySettings { Shape = AbilityShape.Self, AllyRadius = 6, StartsFight = false, SelfEffect = new AbilityEffect { Duration = 6, MoveSpeed = 1.3, AttackRate = 1.3 } });
            sim.SetAbilities(1, new[] { new AbilitySlot(new AbilitySettings { Shape = AbilityShape.Self, Cleanses = true }) });
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Assert.AreEqual("1,1,0,0", string.Join(",", sim.Fighters.Select(f => f.Effects.Count)));
            sim.Report(new RangedHit(RangedKind.Poison, 3, 1, 0, 0));
            sim.Step();
            Assert.AreEqual(1, sim.PoisonStacks(1));
            Do(sim, 1, CombatAction.Ability);
            Run(sim, 1);
            Assert.IsTrue(sim.PoisonStacks(1) == 0 && sim.Fighters[1].Effects.Count == 1); // zehir gider, dostun temposu kalır
        }

        [Test]
        public void GasAbilitySlowsAtOnceButBitesOnTheBeat()
        {
            var plague = new AbilitySettings { Shape = AbilityShape.Ground, Type = DamageType.Poison, Damage = 6, Hits = 10, Interval = 0.5, CanBeBlocked = false, StartsFight = false,
                TargetEffect = new AbilityEffect { Duration = 0.8, MoveSpeed = 0.8 } };
            CombatSim sim = Duel(plague, new AbilitySettings { Shape = AbilityShape.Self, Cleanses = true });
            Run(sim, 0.1);
            sim.Report(new RangedHit(plague, 1, 0, 1, 0, 0));
            sim.Step();
            Assert.AreEqual(100, sim.Fighters[1].Health, 0);
            Assert.AreEqual(0.8, sim.MoveScale(1), 1e-9);
            Run(sim, 1);
            Assert.AreEqual(100 - 12 * S.PoisonOnPlayers, sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void SinglePoisonBlastHitsAtOnceInFull()
        {
            var blast = new AbilitySettings { Shape = AbilityShape.Ground, Type = DamageType.Poison, Damage = 26, CanBeBlocked = false };
            CombatSim sim = Duel(blast);
            sim.Report(new RangedHit(blast, 1, 0, 1, 0, 0));
            sim.Step();
            Assert.AreEqual(74, sim.Fighters[1].Health, 1e-9);
        }

        // ---- çekme

        [TestCase(5.0, 5.0 - 1.2)]
        [TestCase(5.9, 4.5)]
        [TestCase(1.0, 0.0)]
        public void PullBringsTheTargetCloseButNotThrough(double distance, double moved)
        {
            var pull = new AbilitySettings { Shape = AbilityShape.Circle, Damage = 5, Radius = 6, Stagger = 0.8, Push = -4.5 };
            CombatSim sim = DuelAt(distance, pull);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.52);
            Assert.AreEqual(FighterPhase.Staggered, sim.Fighters[1].Phase);
            Assert.AreEqual(180, sim.ForcedDirection(1), 1e-6); // atan güneyinde duruyor
            double way = 0;
            for (int i = 0; i < 60; i++) { way += sim.Fighters[1].Phase == FighterPhase.Staggered ? sim.ForcedSpeed(1) / CombatSim.TicksPerSecond : 0; sim.Step(); }
            Assert.AreEqual(moved, way, 0.25);
        }

        // ---- dinlenme

        [Test]
        public void HealthAndManaReturnOnePerSecondOutsideCombat()
        {
            CombatSim sim = Duel(Cone());
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 1);
            Run(sim, S.FightTime - 1);
            Assert.AreEqual(80, sim.Fighters[1].Health, 1e-9); // savaş sürerken dolmaz
            Assert.AreEqual(80, sim.Fighters[0].Mana, 1e-9);
            Run(sim, 0.6);
            double health = sim.Fighters[1].Health, mana = sim.Fighters[0].Mana;
            Assert.IsTrue(sim.Fighters[0].IsResting && sim.Fighters[1].IsResting);
            Run(sim, 10);
            Assert.AreEqual(health + 10, sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(mana + 10, sim.Fighters[0].Mana, 1e-6);
            Run(sim, 60);
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);
            Assert.AreEqual(100, sim.Fighters[0].Mana, 1e-9);
        }

        [Test]
        public void ArrowsInterruptRestWithoutStartingFight()
        {
            CombatSim sim = Duel();
            Run(sim, 1);
            Assert.IsTrue(sim.Fighters[1].IsResting);
            sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0));
            sim.Step();
            Assert.IsFalse(sim.Fighters[1].IsResting);
            Assert.IsFalse(sim.Fighters[1].InFight);
            Assert.AreEqual(90, sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void SameCommandsGiveSameResult()
        {
            string Play()
            {
                CombatSim sim = Duel(Cone(), new AbilitySettings { Shape = AbilityShape.Circle, Damage = 7, Hits = 3, Strike = 1, Radius = 3, TargetEffect = new AbilityEffect { Duration = 2, DamagePerSecond = 3 } });
                for (int i = 0; i < 1500; i++)
                {
                    if (i % 97 == 0) Do(sim, 0, CombatAction.Ability, i % 360, i / 97 % 2);
                    if (i % 131 == 0) Do(sim, 1, CombatAction.Attack, 180);
                    sim.Step();
                }
                return string.Join("|", sim.Fighters.Select(f => f.Health + " " + f.Mana + " " + f.Stamina + " " + f.Phase));
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void BrokenCommandsAreRejected()
        {
            CombatSim sim = Duel(Cone());
            Assert.IsFalse(sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Ability, 0, 0, double.NaN)));
            Assert.IsFalse(sim.Submit(new CombatCommand(sim.Tick + 1, 0, CombatAction.Ability)));
            Assert.Throws<ArgumentNullException>(() => new AbilitySlot(null));
        }

        // ---- çalı, atılarak saldırı ve devrilen ağaçla birlikte

        /// <summary>Vuran yetenek çalıdakini gösterir; kendine can basmak göstermez.</summary>
        [TestCase(20, false)]
        [TestCase(0, true)]
        public void OnlyHarmfulAbilitiesRevealFromCover(double damage, bool stillHidden)
        {
            CombatSim sim = DuelAt(40, new AbilitySettings { Name = "Deneme", Shape = AbilityShape.Circle, Damage = damage, Heal = 20 - damage });
            sim.SetCover(0, true);
            sim.Step();
            Assert.IsTrue(sim.Fighters[0].IsHidden);
            Do(sim, 0, CombatAction.Ability);
            Run(sim, 0.2);
            Assert.IsTrue(sim.Fighters[0].Casting != null);
            Assert.AreEqual(stillHidden, sim.Fighters[0].IsHidden);
        }

        /// <summary>Dash ile birlikte basılan yetenek kendi hareketini yapar, atılarak saldırıya dönmez.</summary>
        [Test]
        public void DodgePressDoesNotTurnAnAbilityIntoADashAttack()
        {
            CombatSim sim = Duel(Cone());
            Do(sim, 0, CombatAction.Dodge);
            Do(sim, 0, CombatAction.Ability);
            for (int i = 0; i < 120; i++)
            {
                sim.Step();
                Assert.IsFalse(sim.Fighters[0].IsDashing);
                Assert.AreEqual(0, sim.ForcedSpeed(0), 0);
            }
            Assert.AreEqual(100, sim.Fighters[0].Stamina, 1e-9);
        }

        /// <summary>Kaçınma mesafesi güçlendirmesi yeni dash'e de işler.</summary>
        [Test]
        public void DodgeDistanceStatStretchesTheDash()
        {
            CombatSim sim = DuelAt(40);
            sim.SetStats(0, new FighterStats { DodgeDistance = 1.5 });
            Do(sim, 0, CombatAction.Dodge);
            double way = 0;
            for (int i = 0; i < 90; i++) { sim.Step(); way += sim.ForcedSpeed(0) / CombatSim.TicksPerSecond; }
            Assert.AreEqual(S.DodgeDistance * 1.5, way, 0.2);
        }

        /// <summary>Ağacın hasarı boyundan gelir: kesenin büyü gücü artırmaz, hedefin zırhı azaltır.</summary>
        [Test]
        public void FallingTreeIgnoresFellersPowerButNotArmour()
        {
            CombatSim sim = Duel();
            sim.SetStats(0, new FighterStats { SpellDamage = 3 });
            sim.SetStats(1, new FighterStats { DamageTaken = 0.5 });
            sim.Report(new RangedHit(RangedKind.FallingTree, 0, 1, 0, 0, 30));
            sim.Step();
            Assert.AreEqual(85, sim.Fighters[1].Health, 1e-9);
        }

        /// <summary>Yaratıklara verilen hasar, dövüşçülere verilenin zırhtan önceki hâlidir.</summary>
        [Test]
        public void AbilityDamageForCreaturesUsesTheSameScale()
        {
            CombatSim sim = Duel(Cone());
            sim.SetStats(0, new FighterStats { MeleeDamage = 1.5 });
            Assert.AreEqual(sim.AbilityDamage(0, 0), sim.AbilityDamage(0, sim.Ability(0, 0).Ability, 1), 1e-9);
            Assert.AreEqual(30, sim.AbilityDamage(0, 0), 1e-9);
        }
    }
}
