using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    [TestFixture]
    public sealed class CombatTests
    {
        private const int Windup = 30; // 0,5 sn

        /// <summary>A (0) kuzeye, B (1) güneye bakar; aralarında 1,5 m vardır.</summary>
        private sealed class Rig
        {
            public readonly CombatSim Sim;
            public readonly Fighter A, B;
            public readonly List<CombatEvent> Log = new List<CombatEvent>();

            public Rig(CombatSettings settings = null)
            {
                Sim = new CombatSim(settings ?? new CombatSettings());
                A = Sim.Add(0, 0, 0);
                B = Sim.Add(0, 1.5, 180);
            }

            public void Do(Fighter fighter, CombatAction action, double aim) =>
                Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, fighter.Id, action, aim)));

            public void Do(Fighter fighter, CombatAction action) => Do(fighter, action, fighter == A ? 0 : 180);

            public void Step(int count = 1)
            {
                for (int i = 0; i < count; i++) { Sim.Step(); Log.AddRange(Sim.Events); }
            }

            public int Count(CombatEventKind kind) => Log.Count(e => e.Kind == kind);
        }

        [Test]
        public void RealAttackHitsAfterWindupAndCostsStamina()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup);
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(100, rig.A.Stamina, 0);
            rig.Step();
            Assert.AreEqual(88, rig.B.Health, 0);
            Assert.AreEqual(80, rig.A.Stamina, 0);
            rig.Step(60);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Hit)); // Aynı darbe iki kez vurmaz
        }

        [Test]
        public void HeldBlockStopsDamageButCostsStamina()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(Windup + 1);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(65, rig.B.Stamina, 0.2); // 10 basış, 25 darbe
        }

        [Test]
        public void FeintCostsOnlyTheAttackerWhenIgnored()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup);
            rig.Do(rig.A, CombatAction.Cancel); // Darbenin çıkacağı adım: hâlâ iptal edilebilir
            rig.Step();
            Assert.AreEqual(90, rig.A.Stamina, 0);
            Assert.AreEqual(100, rig.B.Stamina, 0);
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(FighterPhase.Free, rig.B.Phase);
        }

        [Test]
        public void FeintDoesNotOpenABlockHeldFromBefore()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step();
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Step();
            Assert.AreEqual(0, rig.Count(CombatEventKind.Baited));
            Assert.IsTrue(rig.B.IsBlocking);
        }

        [Test]
        public void StrikeCannotBeCancelled()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Step();
            Assert.AreEqual(FighterPhase.Strike, rig.A.Phase);
            Assert.AreEqual(80, rig.A.Stamina, 0);
        }

        [Test]
        public void SameTickPressAndCancelDoesNotDependOnFighterOrder()
        {
            foreach (bool aAttacks in new[] { true, false })
            {
                var rig = new Rig();
                Fighter attacker = aAttacks ? rig.A : rig.B, defender = aAttacks ? rig.B : rig.A;
                rig.Do(attacker, CombatAction.Attack);
                rig.Step(10);
                rig.Do(attacker, CombatAction.Cancel);
                rig.Do(defender, CombatAction.BlockDown);
                rig.Step();
                Assert.AreEqual(FighterPhase.Open, defender.Phase);
            }
        }

        [Test]
        public void SimultaneousStrikesBothLand()
        {
            var rig = new Rig(new CombatSettings { AttackDamage = 100 });
            rig.Do(rig.A, CombatAction.Attack);
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(Windup + 1);
            Assert.IsFalse(rig.A.IsAlive);
            Assert.IsFalse(rig.B.IsAlive);
        }

        [TestCase(0, 0)]
        [TestCase(20, 0)]
        [TestCase(30, 45)]
        [TestCase(85, 45)]
        [TestCase(330, 315)]
        [TestCase(275, 315)]
        public void MovesGoOnlyForwardOrToTheTwoDiagonals(double aim, double direction)
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack, aim);
            rig.Step();
            Assert.AreEqual(direction, rig.A.ActionDirection, 1e-6);
            Assert.AreEqual(0, rig.A.Facing, 0);
        }

        [TestCase(20, CombatEventKind.Blocked)]
        [TestCase(12, CombatEventKind.Deflected)]
        [TestCase(9, CombatEventKind.Deflected)]
        [TestCase(8, CombatEventKind.Hit)]
        public void BlockBehindNeedsTimeToTurn(int ticksBefore, CombatEventKind result)
        {
            var rig = new Rig();
            rig.Sim.Place(1, 0, 1.5, 0);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup - ticksBefore);
            rig.Do(rig.B, CombatAction.BlockDown, 180);
            rig.Step(ticksBefore + 1);
            Assert.AreEqual(1, rig.Count(result));
        }

        [TestCase(0.05, 0.1)]
        [TestCase(0.1, 0.1)]
        [TestCase(0.3, 0.1)]
        public void MouseOnlyBackBlockIsAlwaysSlowerThanTwoKeys(double walkTurn, double keyGap)
        {
            var settings = new CombatSettings { WalkTurnTime = walkTurn, TwoKeyGap = keyGap, StanceTurnSpeed = 1 };
            int byHand = CombatSim.ToTicks(Math.Max(walkTurn, keyGap));
            foreach (double aim in new double[] { 100, 180, 250 })
            {
                var rig = new Rig(settings);
                rig.Do(rig.A, CombatAction.BlockDown, aim);
                rig.Step(byHand + 1);
                Assert.IsTrue(rig.A.IsTurningBack); // Elle dönen bu anda çoktan koruyor
                rig.Step(3);
                Assert.IsFalse(rig.A.IsTurningBack);
                Assert.AreEqual(aim, rig.A.Facing, 1e-6);
            }
        }

        [Test]
        public void WalkingAroundLetsYouBlockWhatWasBehind()
        {
            var rig = new Rig();
            rig.Sim.Place(1, 0, 1.5, 0);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup - 9);
            rig.Sim.Place(1, 0, 1.5, 180);
            rig.Do(rig.B, CombatAction.BlockDown, 180);
            rig.Step(10);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
        }

        [Test]
        public void MashingAttackEndsInExhaustion()
        {
            var rig = new Rig();
            for (int i = 0; i < 60 * 6; i++)
            {
                rig.Do(rig.A, CombatAction.Attack);
                rig.Step();
            }
            CombatEvent exhausted = rig.Log.First(e => e.Kind == CombatEventKind.Exhausted);
            Assert.AreEqual(5, rig.Log.Count(e => e.Kind == CombatEventKind.StrikeStarted && e.Tick < exhausted.Tick));
            // Yorgunken basmak işe yaramaz
            Assert.IsFalse(rig.Log.Any(e => e.Kind == CombatEventKind.WindupStarted
                && e.Tick > exhausted.Tick && e.Tick < exhausted.Tick + 60));
        }

        [Test]
        public void LastStaminaStillBuysOneLastMomentBlock()
        {
            var rig = new Rig(new CombatSettings { BlockPressCost = 100 });
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup - 5);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(6);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            rig.Step(20);
            Assert.AreEqual(FighterPhase.Exhausted, rig.B.Phase);
        }

        [Test]
        public void StaminaReturnsWhenRestingAndCrawlsWhileBlocking()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step();
            rig.Do(rig.A, CombatAction.BlockUp);
            rig.Step(39);
            Assert.AreEqual(95, rig.A.Stamina, 1e-6);  // 10 adım tam hız
            Assert.AreEqual(91, rig.B.Stamina, 1e-6);  // 10 adım beşte bir hız
        }

        [TestCase(12, 2)]
        [TestCase(13, 1)]
        public void OnlyARecentAttackPressIsRemembered(int ticksEarly, int attacks)
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            int free = Windup + 6 + 24;
            rig.Step(free - ticksEarly);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(ticksEarly + 5);
            Assert.AreEqual(attacks, rig.Count(CombatEventKind.WindupStarted));
        }

        [Test]
        public void CommandsForAnotherTickAreRejected()
        {
            var rig = new Rig();
            Assert.IsFalse(rig.Sim.Submit(new CombatCommand(5, 0, CombatAction.Attack)));
            Assert.IsFalse(rig.Sim.Submit(new CombatCommand(0, 9, CombatAction.Attack)));
            Assert.IsFalse(rig.Sim.Submit(new CombatCommand(0, 0, CombatAction.Attack, double.NaN)));
        }

        [TestCase(12, true)]
        [TestCase(0, true)]
        [TestCase(13, false)]
        public void LastMomentWindowIsExact(int ticksBefore, bool lastMoment)
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup - ticksBefore);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(ticksBefore + 1);
            Assert.AreEqual(lastMoment ? 1 : 0, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(lastMoment ? 0 : 1, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(lastMoment ? 65 : 80, rig.A.Stamina, 0);
            Assert.AreEqual(lastMoment ? FighterPhase.Recovery : FighterPhase.Strike, rig.A.Phase);
        }

        [Test]
        public void ThirdDeflectBreaksAnAttackerWhoNeverRests()
        {
            var rig = new Rig();
            for (int i = 0; i < 3; i++)
            {
                rig.Do(rig.A, CombatAction.Attack);
                rig.Step(Windup);
                rig.Do(rig.B, CombatAction.BlockDown);
                rig.Step();
                rig.Do(rig.B, CombatAction.BlockUp);
                rig.Step(24);
            }
            Assert.AreEqual(3, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(FighterPhase.Exhausted, rig.A.Phase);
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(Windup + 1);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Finisher));
            Assert.AreEqual(70, rig.A.Health, 0);
        }

        [Test]
        public void CounterAttackCanBeDeflectedBack()
        {
            var rig = new Rig();
            Fighter attacker = rig.A, defender = rig.B;
            for (int i = 0; i < 4; i++)
            {
                rig.Do(attacker, CombatAction.Attack);
                rig.Step(Windup);
                rig.Do(defender, CombatAction.BlockDown);
                rig.Step();
                rig.Do(defender, CombatAction.BlockUp);
                rig.Step(0);
                Assert.AreEqual(i + 1, rig.Count(CombatEventKind.Deflected));
                (attacker, defender) = (defender, attacker); // Savuşturan hemen karşı saldırır
            }
            Assert.AreEqual(10, rig.A.Stamina, 1); // Arada çok az dolar
            Assert.AreEqual(10, rig.B.Stamina, 1);
        }

        [Test]
        public void FeintGivesAnEdgeButNotAFreeHit()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup - 6);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(5);
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Step();
            Assert.AreEqual(FighterPhase.Open, rig.B.Phase);
            Assert.AreEqual(90, rig.A.Stamina, 0);
            Assert.AreEqual(90, rig.B.Stamina, 0);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1); // B bloğu hiç bırakmadı; açıklığı bitince kalkan yeniden kalkar
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
        }

        [Test]
        public void WhoeverCancelsCannotBlockAtOnce()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(10);
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step(12);
            Assert.IsFalse(rig.A.IsBlocking);
            rig.Step();
            Assert.IsTrue(rig.A.IsBlocking);
        }

        [Test]
        public void HitInterruptsAWindupButNotAStrike()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(5);
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(Windup - 4);
            Assert.AreEqual(88, rig.B.Health, 0);
            Assert.AreEqual(FighterPhase.Staggered, rig.B.Phase);
            Assert.AreEqual(90, rig.B.Stamina, 0);
            rig.Step(40);
            Assert.AreEqual(100, rig.A.Health, 0);
        }

        [Test]
        public void ReleasedBlockWaitsUnlessItMetAStrike()
        {
            var wasted = new Rig();
            wasted.Do(wasted.B, CombatAction.BlockDown);
            wasted.Step(5);
            wasted.Do(wasted.B, CombatAction.BlockUp);
            wasted.Step();
            wasted.Do(wasted.B, CombatAction.BlockDown); // Boşa gitmez, beklemenin sonunda kalkar
            wasted.Step(11);
            Assert.IsFalse(wasted.B.IsBlocking);
            wasted.Step();
            Assert.IsTrue(wasted.B.IsBlocking);

            var useful = new Rig();
            useful.Do(useful.A, CombatAction.Attack);
            useful.Do(useful.B, CombatAction.BlockDown);
            useful.Step(Windup + 1);
            useful.Do(useful.B, CombatAction.BlockUp);
            useful.Step();
            useful.Do(useful.B, CombatAction.BlockDown);
            useful.Step();
            Assert.IsTrue(useful.B.IsBlocking);
        }

        [Test]
        public void MashingBlockEndsInExhaustion()
        {
            var rig = new Rig();
            for (int i = 0; i < 400; i++)
            {
                rig.Do(rig.B, i % 2 == 0 ? CombatAction.BlockDown : CombatAction.BlockUp);
                rig.Step();
            }
            CombatEvent exhausted = rig.Log.First(e => e.Kind == CombatEventKind.Exhausted);
            Assert.AreEqual(10, rig.Log.Count(e => e.Kind == CombatEventKind.BlockRaised && e.Tick < exhausted.Tick));
        }

        [Test]
        public void StanceFollowsTheMouseAtALimitedSpeed()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.BlockDown, 0);
            rig.Step();
            rig.Do(rig.A, CombatAction.Aim, 170);
            rig.Step(10);
            Assert.AreEqual(30, rig.A.Facing, 1e-6); // 180 derece/sn
            Assert.IsTrue(rig.A.ActionDirection <= 75 + 1e-6);
            rig.Step(60);
            Assert.AreEqual(170, rig.A.Facing, 1e-6);
            Assert.AreEqual(170, rig.A.ActionDirection, 1e-6);
        }

        [Test]
        public void ShieldReachesTheDiagonalAtOnce()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.BlockDown, 60);
            rig.Step();
            Assert.GreaterOrEqual(rig.A.ActionDirection, 45);
            Assert.LessOrEqual(rig.A.Facing, 3 + 1e-6);
        }

        [Test]
        public void FaceStaysForAMomentAfterReleasingBlock()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step();
            Assert.AreEqual(0.5, rig.Sim.MoveScale(1), 0);
            rig.Do(rig.B, CombatAction.BlockUp);
            rig.Step(15);
            rig.Sim.Place(1, 0, 1.5, 0);
            Assert.AreEqual(180, rig.B.Facing, 1e-6);
            rig.Step();
            rig.Sim.Place(1, 0, 1.5, 0);
            Assert.AreEqual(0, rig.B.Facing, 0);
        }

        [Test]
        public void BlockBehindStartsTurningOnTheSameTick()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.BlockDown, 170);
            rig.Step();
            Assert.IsTrue(rig.A.IsTurningBack);
            Assert.GreaterOrEqual(rig.A.Facing, 15);
            rig.Step(9);
            Assert.IsFalse(rig.A.IsTurningBack);
            Assert.AreEqual(170, rig.A.Facing, 1e-6);
        }

        [Test]
        public void AttackBehindTurnsFirstAndLandsLater()
        {
            var rig = new Rig();
            rig.Sim.Place(0, 0, 0, 180); // A'nın sırtı B'ye dönük
            rig.Do(rig.A, CombatAction.Attack, 0);
            rig.Step();
            Assert.IsTrue(rig.A.IsTurningBack);
            Assert.AreEqual(FighterPhase.Windup, rig.A.Phase);
            Assert.IsTrue(Math.Abs(rig.A.Facing - 180) >= 15); // Tuş karşılıksız kalmaz
            rig.Step(9);
            Assert.IsFalse(rig.A.IsTurningBack);
            Assert.AreEqual(0, rig.A.Facing, 1e-6);
            rig.Step(Windup - 1);
            Assert.AreEqual(0, rig.Count(CombatEventKind.Hit)); // Elle dönüp vuran bu ana kadar çoktan vurmuştu
            rig.Step();
            Assert.AreEqual(1, rig.Count(CombatEventKind.Hit));
            Assert.AreEqual(0, rig.A.Facing, 1e-6);
        }

        [Test]
        public void AttackBehindCanBeCancelledWhileTurning()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack, 180);
            rig.Step(4);
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Step();
            Assert.AreEqual(FighterPhase.Free, rig.A.Phase);
            Assert.IsFalse(rig.A.IsTurningBack);
            Assert.AreEqual(90, rig.A.Stamina, 0);
        }

        [Test]
        public void StartedAttackCannotBeTurnedBehind()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack, 0);
            rig.Step(2);
            rig.Do(rig.A, CombatAction.Aim, 170);
            rig.Step(Windup - 3);
            Assert.AreEqual(0, rig.A.Facing, 0);
            Assert.AreEqual(45, rig.A.ActionDirection, 1e-6);
        }

        [Test]
        public void ArrowHurtsAndStaggersButForcesNoFight()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(5);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, -5));
            rig.Step();
            Assert.AreEqual(90, rig.B.Health, 0);
            Assert.AreEqual(FighterPhase.Staggered, rig.B.Phase); // Hazırlığı kesilir
            Assert.IsFalse(rig.A.InFight);
            Assert.IsFalse(rig.B.InFight);
            rig.Step(10);
            Assert.AreEqual(FighterPhase.Free, rig.B.Phase);
            Assert.IsTrue(rig.Sim.TryRun(1)); // Kaçan koşmaya devam edebilir
        }

        [TestCase(-5, 20, 100, 80)]
        [TestCase(-5, 5, 100, 90)]
        [TestCase(5, 5, 90, 90)]
        public void ShieldStopsArrowsItFaces(double fromZ, int ticksBefore, double health, double stamina)
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.BlockDown); // B, A'ya bakar (-Z)
            rig.Step(ticksBefore);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, fromZ));
            rig.Step();
            Assert.AreEqual(health, rig.B.Health, 0);
            Assert.AreEqual(stamina, rig.B.Stamina, 0);
            Assert.AreEqual(100, rig.A.Stamina, 0); // Uzaktaki, savuşturulunca stamina kaybetmez
        }

        [Test]
        public void ArrowFliesThroughADodge()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.Dodge, 90);
            rig.Step(3);
            Assert.IsFalse(rig.Sim.CanBeHit(1));
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, -5));
            rig.Step();
            Assert.AreEqual(100, rig.B.Health, 0);
            rig.Step(15);
            Assert.IsTrue(rig.Sim.CanBeHit(1));
        }

        [Test]
        public void PoisonIgnoresTheShieldAndDoesNotStagger()
        {
            var rig = new Rig(new CombatSettings { BrewTime = 0 }); // yalnız gazın kendisi
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step();
            rig.Sim.Report(new RangedHit(RangedKind.Poison, 0, 1, 0, 0));
            rig.Step(60);
            Assert.AreEqual(94.4, rig.B.Health, 1e-9); // 4 hasarın bir saniyelik karşılığı 8, oyuncuya %70

            Assert.IsTrue(rig.B.IsBlocking);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Poisoned));
            Assert.IsFalse(rig.B.InFight);
        }

        [Test]
        public void DrumWaveStartsAFightAndRangedDamageCanKill()
        {
            var rig = new Rig();
            rig.Sim.Report(new RangedHit(RangedKind.Drum, 0, 1, 0, 0));
            rig.Step();
            Assert.IsTrue(rig.A.InFight && rig.B.InFight);
            for (int i = 0; i < 30; i++) { rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, -5)); rig.Step(); }
            Assert.IsFalse(rig.B.IsAlive);
            Assert.AreEqual(0, rig.B.Health, 0);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Died));
        }

        [Test]
        public void HoldingTheButtonMakesTheAttackHeavy()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.AttackHold);
            rig.Step(Windup + 1);
            Assert.IsTrue(rig.A.IsHeavy);
            Assert.AreEqual(1, rig.Count(CombatEventKind.ChargeStarted));
            Assert.AreEqual(100, rig.B.Health, 0);
            rig.Do(rig.A, CombatAction.AttackRelease); // Artık hafife dönmez
            rig.Step(23);
            Assert.AreEqual(100, rig.B.Health, 0);
            rig.Step();
            Assert.AreEqual(75, rig.B.Health, 0);
            Assert.AreEqual(65, rig.A.Stamina, 0);
            rig.Step(120);
            Assert.IsFalse(rig.A.IsHeavy);
        }

        [Test]
        public void HoldingOnDoesNotRepeatTheAttack()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.AttackHold);
            rig.Step(300);
            Assert.AreEqual(1, rig.Count(CombatEventKind.StrikeStarted));
        }

        [Test]
        public void ReleasingEarlyKeepsTheAttackLight()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.AttackHold);
            rig.Step(Windup - 1);
            rig.Do(rig.A, CombatAction.AttackRelease);
            rig.Step(2);
            Assert.AreEqual(88, rig.B.Health, 0);
            Assert.AreEqual(80, rig.A.Stamina, 0);
        }

        [Test]
        public void ChargeCanBeCancelledAndInterrupted()
        {
            var cancelled = new Rig();
            cancelled.Do(cancelled.A, CombatAction.AttackHold);
            cancelled.Step(Windup + 10);
            cancelled.Do(cancelled.A, CombatAction.Cancel);
            cancelled.Step(60);
            Assert.AreEqual(100, cancelled.B.Health, 0);
            Assert.AreEqual(0, cancelled.Count(CombatEventKind.StrikeStarted));

            var hit = new Rig();
            hit.Do(hit.A, CombatAction.AttackHold);
            hit.Step(5);
            hit.Do(hit.B, CombatAction.Attack);
            hit.Step(Windup + 40);
            Assert.AreEqual(100, hit.B.Health, 0);
            Assert.IsFalse(hit.A.IsHeavy);
        }

        [TestCase(40, 40, CombatEventKind.Blocked)]
        [TestCase(5, 90, CombatEventKind.Deflected)]
        public void HeavyTiresTheShieldUnlessDeflected(int ticksBefore, double stamina, CombatEventKind result)
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.AttackHold);
            rig.Step(Windup + 24 - ticksBefore);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(ticksBefore + 1);
            Assert.AreEqual(1, rig.Count(result));
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(stamina, rig.B.Stamina, 1);
        }

        [Test]
        public void HeavyArrowPushesAndDrainsStamina()
        {
            var rig = new Rig();
            rig.Sim.Report(new RangedHit(RangedKind.HeavyArrow, 0, 1, 0, 0)); // A'dan B'ye, +Z yönünde
            rig.Step();
            Assert.AreEqual(86, rig.B.Health, 0);
            Assert.AreEqual(70, rig.B.Stamina, 0);
            Assert.AreEqual(0, rig.Sim.ForcedDirection(1), 1e-6);
            double moved = 0;
            for (int i = 0; i < 30; i++) { moved += rig.Sim.ForcedSpeed(1) / CombatSim.TicksPerSecond; rig.Step(); }
            Assert.AreEqual(2.5, moved, 0.2);

            var blocked = new Rig();
            blocked.Do(blocked.B, CombatAction.BlockDown);
            blocked.Step(30);
            blocked.Sim.Report(new RangedHit(RangedKind.HeavyArrow, 0, 1, 0, 0));
            blocked.Step();
            Assert.AreEqual(100, blocked.B.Health, 0);
            Assert.AreEqual(0, blocked.Sim.ForcedSpeed(1), 0);
        }

        [Test]
        public void DodgeIsSafeOnlyAtItsStart()
        {
            foreach ((int before, bool hit) in new[] { (2, false), (20, true) })
            {
                var rig = new Rig();
                rig.Do(rig.A, CombatAction.Attack);
                rig.Step(Windup - before);
                rig.Do(rig.B, CombatAction.Dodge, 90);
                rig.Step(before + 1);
                Assert.AreEqual(hit ? 88 : 100, rig.B.Health, 0);
                Assert.AreEqual(75, rig.B.Stamina, 0);
            }
        }

        [Test]
        public void DodgeAndLungeCoverTheirDistance()
        {
            var rig = new Rig(new CombatSettings { LungeDistance = 1.8 });
            rig.Sim.Place(1, 0, 50, 180);
            foreach ((CombatAction action, double metres) in new[] { (CombatAction.Dodge, 3.0), (CombatAction.Attack, 1.8) })
            {
                rig.Do(rig.A, action, 0);
                double moved = 0;
                for (int i = 0; i < 90; i++) { moved += rig.Sim.ForcedSpeed(0) / CombatSim.TicksPerSecond; rig.Step(); }
                Assert.AreEqual(metres, moved, 1e-6);
            }
        }

        /// <summary>Çalıda savaşta olmayan görünmez; saldırınca (rakibe değmese de) görünür, 3 sn sonra yeniden kaybolur.</summary>
        [Test]
        public void CoverHidesUntilYouAttack()
        {
            var rig = new Rig();
            rig.Sim.Place(1, 0, 50, 180);
            rig.Step();
            Assert.IsFalse(rig.A.IsHidden);
            rig.Sim.SetCover(0, true);
            rig.Step();
            Assert.IsTrue(rig.A.IsHidden);
            rig.Do(rig.A, CombatAction.Dodge, 0);
            rig.Step();
            Assert.IsTrue(rig.A.IsHidden); // Dash saldırı değildir
            rig.Step(60);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step();
            Assert.IsFalse(rig.A.IsHidden);
            rig.Step(Windup + 179); // Süre darbeden sayılır
            Assert.IsFalse(rig.A.IsHidden);
            rig.Step();
            Assert.IsTrue(rig.A.IsHidden);
            rig.Sim.SetCover(0, false);
            rig.Step();
            Assert.IsFalse(rig.A.IsHidden);
        }

        /// <summary>Çalıya gelen saldırı içindekini vurur ve gösterir. Ok savaş başlatmaz ama gösterir; yakın darbe savaş bitene kadar gösterir.</summary>
        [Test]
        public void AttacksIntoCoverHurtAndReveal()
        {
            var rig = new Rig();
            rig.Sim.SetCover(1, true);
            rig.Step();
            Assert.IsTrue(rig.B.IsHidden);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0));
            rig.Step();
            Assert.AreEqual(90, rig.B.Health, 0);
            Assert.IsFalse(rig.B.IsHidden);
            Assert.IsFalse(rig.B.InFight);
            rig.Step(180);
            Assert.IsTrue(rig.B.IsHidden);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            Assert.AreEqual(78, rig.B.Health, 0);
            Assert.IsFalse(rig.B.IsHidden);
            rig.Step(300);
            Assert.IsFalse(rig.B.IsHidden); // 5 sn geçti, savaş sürüyor
            rig.Step(60);
            Assert.IsTrue(rig.B.IsHidden);
        }

        /// <summary>Hafif ya da basılı tutulan saldırı baştan sona yerinde yapılır: ne tuşla yürünür ne ileri atılınır.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void AttackerStandsStillForTheWholeAttack(bool heavy)
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            if (heavy) rig.Do(rig.A, CombatAction.AttackHold);
            bool struck = false;
            for (int i = 0; i < 200; i++)
            {
                rig.Step();
                if (rig.A.Phase == FighterPhase.Free) break;
                struck |= rig.A.Phase == FighterPhase.Strike;
                Assert.AreEqual(0, rig.Sim.MoveScale(0), 0);
                Assert.AreEqual(0, rig.Sim.ForcedSpeed(0), 0);
            }
            Assert.IsTrue(struck);
            Assert.AreEqual(FighterPhase.Free, rig.A.Phase);
            Assert.AreEqual(1, rig.Sim.MoveScale(0), 0);
        }

        /// <summary>Dash ve saldırıya birlikte basılırsa hazırlık yerinde yapılır, sonra ileri atılarak bir kez vurulur. Uzakçı da atılır.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void PressingDodgeAndAttackDashesForward(bool ranged)
        {
            var rig = new Rig();
            rig.Sim.SetRanged(0, ranged);
            rig.Sim.Place(1, 0, 4.5, 180); // yerinde vuran yetişemez
            rig.Do(rig.A, CombatAction.Dodge);
            rig.Do(rig.A, CombatAction.AttackHold);
            double z = 0;
            for (int i = 0; i < 90; i++)
            {
                double forced = rig.Sim.ForcedSpeed(0);
                Assert.IsTrue(forced == 0 || rig.A.Phase == FighterPhase.Strike && rig.A.IsDashing);
                z += forced / CombatSim.TicksPerSecond;
                rig.Sim.Place(0, 0, z, 0);
                rig.Step();
            }
            Assert.AreEqual(3, z, 1e-6);
            Assert.AreEqual(ranged ? 0 : 1, rig.Count(CombatEventKind.Hit));
            Assert.AreEqual(ranged ? 100 : 88, rig.B.Health, 0);
            Assert.AreEqual(1, rig.Count(CombatEventKind.StrikeStarted));
            Assert.AreEqual(0, rig.Count(CombatEventKind.ChargeStarted));
        }

        /// <summary>İki tuş 0,1 saniye içinde basılırsa sırası önemli değildir; dash başladıysa geri alınır, bedeli iade edilir.</summary>
        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(5, false)]
        public void AttackAndDodgeTogetherLunge(int apart, bool attackFirst)
        {
            var rig = new Rig();
            rig.Do(rig.A, attackFirst ? CombatAction.Attack : CombatAction.Dodge);
            if (apart > 0) rig.Step(apart);
            rig.Do(rig.A, attackFirst ? CombatAction.Dodge : CombatAction.Attack);
            bool dashed = false;
            for (int i = 0; i < 60; i++) { rig.Step(); dashed |= rig.A.IsDashing; }
            Assert.IsTrue(dashed);
            Assert.AreEqual(1, rig.Count(CombatEventKind.StrikeStarted));
        }

        /// <summary>Dash'in ardından basılan saldırı, yol bitince 0,3 saniyelik hazırlıkla ve %60 hasarla çıkar.</summary>
        [Test]
        public void AttackAfterDodgeIsQuickAndWeak()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Dodge);
            rig.Step(10);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(15 - 10 + 18 - 1);
            Assert.AreEqual(0, rig.Count(CombatEventKind.StrikeStarted));
            rig.Step(3);
            Assert.AreEqual(1, rig.Count(CombatEventKind.StrikeStarted));
            Assert.AreEqual(100 - 12 * 0.6, rig.B.Health, 1e-6);
            Assert.AreEqual(65, rig.A.Stamina, 1e-6); // 25 dash, 10 saldırı
        }

        [Test]
        public void DashCostsItsOwnStaminaAndCanBeDeflected()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Dodge);
            rig.Do(rig.A, CombatAction.AttackHold);
            rig.Step(Windup - 5);
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step(6);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(55, rig.A.Stamina, 0); // 30 atılma, 15 savuşturulma
            Assert.AreEqual(0, rig.Sim.ForcedSpeed(0), 0);
        }

        /// <summary>Saldıran yerinde durduğu için yalnız çok yakındaki yürüyerek kaçamaz.</summary>
        [TestCase(0.4, 3.1, true)]
        [TestCase(1.5, 3.1, false)]
        [TestCase(1.5, 0, true)]
        [TestCase(2.0, 5.9, false)]
        public void WalkingAwayDoesNotEscapeAnAttack(double distance, double speed, bool caught)
        {
            var rig = new Rig();
            double a = 0, b = distance;
            rig.Do(rig.A, CombatAction.Attack);
            for (int i = 0; i < 45; i++)
            {
                double forced = rig.Sim.ForcedSpeed(0);
                a += (forced > 0 ? forced : 3.1 * rig.Sim.MoveScale(0)) / 60;
                if (rig.B.Phase == FighterPhase.Free) b += speed / 60;
                rig.Sim.Place(0, 0, a, 0);
                rig.Sim.Place(1, 0, b, 0);
                rig.Step();
            }
            Assert.AreEqual(caught ? 1 : 0, rig.Count(CombatEventKind.Hit));
        }

        [Test]
        public void RunningCostsStaminaOnlyInAFightAndNeverBreaks()
        {
            var rig = new Rig();
            for (int i = 0; i < 120; i++) { Assert.IsTrue(rig.Sim.TryRun(1)); rig.Step(); }
            Assert.AreEqual(100, rig.B.Stamina, 0);

            rig = new Rig(new CombatSettings { FightTime = 100, RunInFight = true, RunCostPerSecond = 50 });
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            Assert.IsTrue(rig.B.InFight);
            Assert.IsFalse(rig.Sim.TryRun(1)); // Darbe yiyen hemen koşamaz
            rig.Step(60);
            int ran = 0;
            for (int i = 0; i < 180; i++) { if (rig.Sim.TryRun(1)) ran++; rig.Step(); }
            Assert.GreaterOrEqual(ran, 100);
            Assert.LessOrEqual(ran, 150);
            Assert.AreEqual(0, rig.Count(CombatEventKind.Exhausted));
        }

        [Test]
        public void NobodyRunsInAFightAndRunningReturnsWhenItEnds()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            for (int i = 0; i < 350; i++) { Assert.IsFalse(rig.Sim.TryRun(0) || rig.Sim.TryRun(1)); rig.Step(); }
            rig.Step(10);
            Assert.IsTrue(rig.Sim.TryRun(0) && rig.Sim.TryRun(1));
            rig.Sim.EnterFight(0); // Yaratığa vurdu
            rig.Step();
            Assert.IsFalse(rig.Sim.TryRun(0));
            Assert.IsTrue(rig.Sim.TryRun(1));
        }

        [Test]
        public void FightEndsAfterSixQuietSeconds()
        {
            var rig = new Rig();
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            rig.Step(359);
            Assert.IsTrue(rig.A.InFight);
            rig.Step();
            Assert.IsFalse(rig.A.InFight);
            Assert.IsFalse(rig.B.InFight);
        }

        [Test]
        public void RangedFighterAimsFreelyInFrontAndDoesNotStrikeByHand()
        {
            var rig = new Rig();
            rig.Sim.SetRanged(0, true);
            rig.Do(rig.A, CombatAction.Attack, 17);
            rig.Step();
            Assert.AreEqual(17, rig.A.ActionDirection, 1e-6);
            rig.Step(60);
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(1, rig.Count(CombatEventKind.StrikeStarted));
        }

        [Test]
        public void ReviveStartsFresh()
        {
            var rig = new Rig(new CombatSettings { AttackDamage = 100 });
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Windup + 1);
            Assert.IsFalse(rig.B.IsAlive);
            rig.Sim.Revive(1);
            rig.Step();
            Assert.AreEqual(FighterPhase.Free, rig.B.Phase);
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.IsFalse(rig.B.InFight);
        }

        [Test]
        public void DummyMixesRealAttacksAndLateFeints()
        {
            var rig = new Rig(new CombatSettings { AttackDamage = 0, HeavyDamage = 0, StaggerTime = 0.02 });
            var brain = new DummyBrain(rig.Sim, 1, 0, new DummySettings(), 7);
            for (int i = 0; i < 60 * 300; i++) { brain.Think(); rig.Step(); }
            int feints = rig.Count(CombatEventKind.Cancelled), real = rig.Count(CombatEventKind.StrikeStarted);
            double share = feints / (double)(feints + real);
            Assert.GreaterOrEqual(feints + real, 60);
            Assert.GreaterOrEqual(share, 0.2);
            Assert.LessOrEqual(share, 0.5);
        }

        [Test]
        public void DummyDeflectsSometimesAndFallsForFeints()
        {
            var rig = new Rig(new CombatSettings { AttackDamage = 0, HeavyDamage = 0 });
            var brain = new DummyBrain(rig.Sim, 1, 0, new DummySettings { MinWait = 1000, MaxWait = 1000, RiposteChance = 0 }, 5);
            for (int i = 0; i < 60 * 300; i++)
            {
                if (i % 180 == 0) rig.Do(rig.A, CombatAction.Attack);
                if (i % 360 == Windup - 1) rig.Do(rig.A, CombatAction.Cancel);
                brain.Think();
                rig.Step();
            }
            Assert.GreaterOrEqual(rig.Count(CombatEventKind.Deflected), 8);
            Assert.GreaterOrEqual(rig.Count(CombatEventKind.Hit), 15);
            Assert.GreaterOrEqual(rig.Count(CombatEventKind.Baited), 8);
        }

        [Test]
        public void DummyDoesNotSwingAtSomeoneFarAway()
        {
            var rig = new Rig();
            rig.Sim.Place(0, 0, -10, 0);
            var brain = new DummyBrain(rig.Sim, 1, 0, new DummySettings(), 3);
            for (int i = 0; i < 600; i++) { brain.Think(); rig.Step(); }
            Assert.AreEqual(0, rig.Count(CombatEventKind.WindupStarted));
        }

        [Test]
        public void RandomFightsKeepTheRulesAndRepeatExactly()
        {
            for (int seed = 0; seed < 100; seed++)
                Assert.AreEqual(RandomFight(seed), RandomFight(seed));
        }

        private static string RandomFight(int seed)
        {
            var random = new Random(seed);
            var sim = new CombatSim(new CombatSettings());
            for (int i = 0; i < 4; i++) sim.Add(random.NextDouble() * 3, random.NextDouble() * 3, random.Next(360));
            double hash = 0;
            for (int tick = 0; tick < 1200; tick++)
            {
                for (int id = 0; id < 4; id++)
                {
                    if (random.Next(6) == 0)
                        sim.Submit(new CombatCommand(tick, id, (CombatAction)random.Next(8), random.Next(360)));
                    if (random.Next(3) == 0) sim.TryRun(id);
                    if (sim.Fighters[id].IsAlive)
                        sim.Place(id, random.NextDouble() * 3, random.NextDouble() * 3, random.Next(360));
                }
                sim.Step();
                foreach (Fighter f in sim.Fighters)
                {
                    Assert.IsTrue(f.Stamina >= 0 && f.Stamina <= 100 && f.Health >= 0 && f.Health <= 100);
                    Assert.IsTrue(f.Facing >= 0 && f.Facing < 360);
                    Assert.IsFalse(f.IsBlocking && f.Phase != FighterPhase.Free);
                    Assert.IsFalse(f.IsTurningBack && !f.IsBlocking && f.Phase != FighterPhase.Windup);
                    Assert.IsTrue(f.IsAlive == f.Health > 0);
                    hash = (hash * 31 + f.Stamina + f.Health * 7 + f.Facing * 13 + (int)f.Phase) % 1000003;
                }
            }
            return hash.ToString("R");
        }

        [Test]
        public void WorkCostsStaminaAndRevealsAHiddenWorker()
        {
            var rig = new Rig();
            rig.Sim.SetCover(rig.A.Id, true);
            rig.Step();
            Assert.IsTrue(rig.A.IsHidden);
            Assert.IsTrue(rig.Sim.CanWork(rig.A.Id));
            rig.Sim.Work(rig.A.Id, 4);
            rig.Step();
            Assert.IsFalse(rig.A.IsHidden);
            Assert.AreEqual(96.0, rig.A.Stamina, 1e-9);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step();
            Assert.IsFalse(rig.Sim.CanWork(rig.A.Id)); // Saldırırken iş görülmez
        }

        [Test]
        public void FallingTreeCannotBeBlockedAndBringsItsOwnDamage()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.BlockDown);
            rig.Step();
            rig.Sim.Report(new RangedHit(RangedKind.FallingTree, rig.A.Id, rig.B.Id, 0, 0, 37));
            rig.Step();
            Assert.AreEqual(63.0, rig.B.Health, 1e-9);
            Assert.AreEqual(0, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(1, rig.Count(CombatEventKind.Hit));
        }

        [Test]
        public void DashEscapesTheFallingTree()
        {
            var rig = new Rig();
            rig.Do(rig.B, CombatAction.Dodge, 90);
            rig.Step(2);
            rig.Sim.Report(new RangedHit(RangedKind.FallingTree, rig.A.Id, rig.B.Id, 0, 0, 37));
            rig.Step();
            Assert.AreEqual(100.0, rig.B.Health, 1e-9);
        }

        /// <summary>Yaratığın düz vuruşu bloklanır, yeteneği bloklanmaz; vuran yerine hedefin kendisi yazılır.</summary>
        [Test]
        public void CreatureBlowCanBeBlockedButItsSkillCannot()
        {
            foreach (bool skill in new[] { false, true })
            {
                var rig = new Rig();
                rig.Do(rig.B, CombatAction.BlockDown);
                rig.Step(30); // son an bloğu geçsin
                rig.Sim.Report(new RangedHit(skill ? RangedKind.CreatureSkill : RangedKind.Creature, rig.B.Id, rig.B.Id, rig.B.X + Math.Sin(rig.B.Facing * Math.PI / 180), rig.B.Z + Math.Cos(rig.B.Facing * Math.PI / 180), 9));
                rig.Step();
                Assert.AreEqual(skill ? 91.0 : 100.0, rig.B.Health, 1e-9);
                Assert.AreEqual(skill ? 0 : 1, rig.Count(CombatEventKind.Blocked));
            }
        }

        [Test]
        public void CreatureHitsPlayersOfTheSameTeamAndDashEscapes()
        {
            var rig = new Rig();
            rig.Sim.SetTeam(0, 0); rig.Sim.SetTeam(1, 0);
            rig.Sim.Report(new RangedHit(RangedKind.Creature, rig.B.Id, rig.B.Id, 0, 0, 9));
            rig.Step();
            Assert.AreEqual(91.0, rig.B.Health, 1e-9);
            rig.Step(120);
            double before = rig.B.Health;
            rig.Do(rig.B, CombatAction.Dodge, 90);
            rig.Step(2);
            rig.Sim.Report(new RangedHit(RangedKind.CreatureSkill, rig.B.Id, rig.B.Id, 0, 0, 30));
            rig.Step();
            Assert.GreaterOrEqual(rig.B.Health, before);
        }
    }
}
