using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    /// <summary>Seri, ısı, atılma, çeken fırlatma, mıknatıs ve imlece nişan.</summary>
    [TestFixture]
    public sealed class NewWeaponTests
    {
        private const int Windup = 30, Heavy = 54;

        private static WeaponSettings Daggers(bool any = false) => new WeaponSettings { Damage = 7, ComboHits = 3, ComboDamage = any ? 18 : 24, ComboAnyTarget = any };
        private static WeaponSettings Hammer() => new WeaponSettings { Damage = 10, HeavyDamage = 20, HeatMax = 3, BlockedScale = 0.72, BlastDamage = 28, BlastRadius = 1.8 };
        private static WeaponSettings Anchor() => new WeaponSettings { Damage = 12, HeavyDamage = 22, LeapDistance = 6, LeapDamage = 14 };
        private static WeaponSettings Hook() => new WeaponSettings { ThrowDistance = 8, ThrowSpeed = 7, ThrowDamage = 18, ThrowPull = 2 };
        private static WeaponSettings Undertow() => new WeaponSettings { ThrowDistance = 6, ThrowSpeed = 18, ThrowDamage = 14, ThrowPull = 6, ThrowCatches = true };
        private static WeaponSettings Mace(bool world = false) => new WeaponSettings { Damage = 10, HeavyDamage = 20, MarkTime = 6, PulseDamage = 12, MarksWorld = world };

        /// <summary>0 numara kuzeye bakar; ötekiler ona bakar. Hamlelerin hareketi yürüyüşün yerine burada uygulanır.</summary>
        private sealed class Rig
        {
            public readonly CombatSim Sim = new CombatSim(new CombatSettings());
            public readonly ThrownWeapons Thrown;
            public readonly MagnetMarks Magnet;
            public readonly List<CombatEvent> Log = new List<CombatEvent>();
            public Fighter A => Sim.Fighters[0];
            public Fighter B => Sim.Fighters[1];
            public Fighter C => Sim.Fighters[2];

            public Rig(WeaponSettings weapon, params (double X, double Z)[] others)
            {
                Sim.Add(0, 0, 0);
                foreach ((double x, double z) in others) Sim.Add(x, z, 180);
                Sim.SetWeapons(0, weapon, null);
                Thrown = new ThrownWeapons(Sim, (o, x, z) => false);
                Magnet = new MagnetMarks(Sim, id => null);
            }

            public void Do(int who, CombatAction action, double aim) => Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, who, action, aim)));

            public void Step(int count = 1)
            {
                for (int i = 0; i < count; i++)
                {
                    foreach (Fighter f in Sim.Fighters)
                    {
                        double speed = Sim.ForcedSpeed(f.Id) / CombatSim.TicksPerSecond, angle = Sim.ForcedDirection(f.Id) * Math.PI / 180;
                        Sim.Place(f.Id, f.X + Math.Sin(angle) * speed, f.Z + Math.Cos(angle) * speed, f.Facing);
                    }
                    Sim.Step(); Log.AddRange(Sim.Events); Thrown.Step(); Magnet.Step();
                }
            }

            public void Strike(int who = 0, double aim = 0) { Do(who, CombatAction.Attack, aim); Step(Windup + 40); }
            public void HeavyStrike(double aim = 0) { Do(0, CombatAction.AttackHold, aim); Step(Heavy + 2); Do(0, CombatAction.AttackRelease, aim); }
            public int Count(CombatEventKind kind) => Log.Count(e => e.Kind == kind);
        }

        [Test]
        public void ThirdHitInARowIsHeavyThenStartsOver()
        {
            var rig = new Rig(Daggers(), (0, 1));
            rig.Strike(); rig.Strike();
            Assert.AreEqual(86, rig.B.Health, 1e-9);
            Assert.AreEqual(1, rig.Sim.ComboFraction(0), 0);
            rig.Strike();
            Assert.AreEqual(62, rig.B.Health, 1e-9);
            Assert.AreEqual(0, rig.A.ComboCount);
        }

        [Test]
        public void MissAndBlockBreakTheCombo()
        {
            var rig = new Rig(Daggers(), (0, 1));
            rig.Strike(); rig.Strike();
            rig.Sim.Place(1, 0, 9, 180); rig.Strike();
            Assert.AreEqual(0, rig.A.ComboCount);
            rig.Sim.Place(1, 0, 1, 180); rig.Step(120); rig.Strike();
            Assert.AreEqual(1, rig.A.ComboCount);
            rig.Do(1, CombatAction.BlockDown, 180); rig.Strike();
            Assert.AreEqual(0, rig.A.ComboCount);
        }

        [Test]
        public void OnlyTheUniqueKeepsTheComboAcrossTargets()
        {
            foreach (bool any in new[] { false, true })
            {
                var rig = new Rig(Daggers(any), (0, 1), (0, 9));
                rig.Strike(); rig.Strike();
                rig.Sim.Place(1, 0, 9, 180); rig.Sim.Place(2, 0, 1, 180);
                rig.Strike();
                Assert.AreEqual(any ? 82 : 93, rig.C.Health, 1e-9);
            }
        }

        [Test]
        public void ThreeBlocksHeatTheHammerAndTheHeavyBlasts()
        {
            var rig = new Rig(Hammer(), (0, 1), (0, -1.5));
            rig.Do(0, CombatAction.BlockDown, 0); rig.Step(30);
            for (int i = 0; i < 3; i++) rig.Strike(1, 180);
            Assert.AreEqual(3, rig.A.Heat);
            Assert.AreEqual(100, rig.A.Health, 0);
            rig.Do(0, CombatAction.BlockUp, 0); rig.Step(2);
            Assert.IsTrue(rig.A.Stamina >= 35); // patlatacak stamina kalmalı
            rig.HeavyStrike();
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blasted));
            Assert.AreEqual(72, rig.B.Health, 1e-9);
            Assert.AreEqual(72, rig.C.Health, 1e-9); // arkadaki de
            Assert.AreEqual(0, rig.A.Heat);
        }

        [Test]
        public void BlockedCreatureBlowsHeatTheHammerButSkillsDoNot()
        {
            var rig = new Rig(Hammer(), (0, 9));
            rig.Do(0, CombatAction.BlockDown, 0); rig.Step(30);
            rig.Sim.Report(new RangedHit(RangedKind.Creature, 0, 0, 0, 1, 7)); rig.Step();
            Assert.AreEqual(1, rig.A.Heat);
            rig.Sim.Report(new RangedHit(RangedKind.CreatureSkill, 0, 0, 0, 1, 7)); rig.Step();
            Assert.AreEqual(1, rig.A.Heat);
            Assert.IsTrue(rig.A.Health < 100);
        }

        [Test]
        public void HeatFadesOneByOneWithoutContact()
        {
            var rig = new Rig(Hammer(), (0, 1));
            rig.Do(0, CombatAction.BlockDown, 0); rig.Step(30);
            rig.Strike(1, 180); rig.Strike(1, 180);
            Assert.AreEqual(2, rig.A.Heat);
            rig.Step(240);
            Assert.AreEqual(1, rig.A.Heat);
            rig.Step(240);
            Assert.AreEqual(0, rig.A.Heat);
        }

        [Test]
        public void AnchorPullsTheOwnerThroughAndNeedsTime()
        {
            var rig = new Rig(Anchor(), (0, 4));
            rig.HeavyStrike(); rig.Step(30);
            Assert.AreEqual(6, rig.A.Z, 0.4);
            Assert.AreEqual(86, rig.B.Health, 1e-9);
            Assert.IsTrue(rig.B.Z > 4.5);
            double z = rig.A.Z;
            rig.Step(60); rig.HeavyStrike(); rig.Step(30);
            Assert.AreEqual(z, rig.A.Z, 0.01); // beklerken yerinde vurur
            Assert.IsTrue(rig.Sim.LeapFraction(0) < 1);
        }

        [Test]
        public void HookPassesGoingOutAndDragsOnTheWayBack()
        {
            var rig = new Rig(Hook(), (0, 5));
            rig.HeavyStrike(); rig.Step(45);
            Assert.AreEqual(100, rig.B.Health, 0);
            rig.Step(120);
            Assert.AreEqual(82, rig.B.Health, 1e-9);
            Assert.AreEqual(3, rig.B.Z, 0.15);
            Assert.IsFalse(rig.A.IsWeaponAway);
        }

        [Test]
        public void UndertowBringsTheFirstOneItTouches()
        {
            var rig = new Rig(Undertow(), (0, 5), (0, 5.8));
            rig.HeavyStrike(); rig.Step(60);
            Assert.AreEqual(86, rig.B.Health, 1e-9);
            Assert.AreEqual(ThrownWeapons.PullGap, rig.B.Z, 0.15);
            Assert.AreEqual(100, rig.C.Health, 0);
            Assert.AreEqual(0, rig.A.Z, 0);
            Assert.IsFalse(rig.A.IsWeaponAway);
        }

        [Test]
        public void BlockingTheUndertowStopsThePull()
        {
            var rig = new Rig(Undertow(), (0, 5));
            rig.Do(1, CombatAction.BlockDown, 180);
            rig.HeavyStrike(); rig.Step(60);
            Assert.AreEqual(100, rig.B.Health, 0);
            Assert.AreEqual(5, rig.B.Z, 0);
        }

        [Test]
        public void MarkedPairCrashesIntoEachOther()
        {
            var rig = new Rig(Mace(), (-0.8, 1.2), (0.8, 1.2));
            rig.Strike();
            Assert.AreEqual(2, rig.Magnet.Marks.Count);
            rig.Sim.Place(1, -3, 3, 180); rig.Sim.Place(2, 3, 3, 180);
            rig.HeavyStrike(); rig.Step(30);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Pulsed));
            Assert.AreEqual(78, rig.B.Health, 1e-9);
            Assert.AreEqual(78, rig.C.Health, 1e-9);
            Assert.AreEqual(-0.4, rig.B.X, 0.2);
            Assert.AreEqual(0.4, rig.C.X, 0.2);
            Assert.AreEqual(0, rig.Magnet.Marks.Count);
        }

        [Test]
        public void SingleMarkIsPulledToTheOwnerWithoutDamage()
        {
            var rig = new Rig(Mace(), (0, 1));
            rig.Strike();
            rig.Sim.Place(1, 0, 5, 180);
            rig.HeavyStrike(); rig.Step(30);
            Assert.AreEqual(90, rig.B.Health, 1e-9);
            Assert.AreEqual(2, rig.B.Z, 0.2);
        }

        [Test]
        public void TargetCrashesIntoAMarkedTree()
        {
            var rig = new Rig(Mace(true), (0, 1));
            rig.Strike();
            rig.Magnet.Mark(0, int.MinValue + 5, 4, 1, true); rig.Step();
            rig.HeavyStrike(); rig.Step(30);
            Assert.AreEqual(78, rig.B.Health, 1e-9);
            Assert.AreEqual(3.1, rig.B.X, 0.2);
        }

        [Test]
        public void MarksExpireAndThenTheHeavySwings()
        {
            var rig = new Rig(Mace(), (0, 1));
            rig.Strike(); rig.Step(360);
            Assert.AreEqual(0, rig.Magnet.Marks.Count);
            double before = rig.B.Health; // beklerken can doldu
            rig.HeavyStrike();
            Assert.AreEqual(0, rig.Count(CombatEventKind.Pulsed));
            Assert.AreEqual(20, before - rig.B.Health, 1); // hazırlık sürerken de doluyor
        }

        [Test]
        public void ShotsGoExactlyWhereTheCursorIs()
        {
            foreach (double aim in new[] { 10.0, 44, 60, 80, 130, 200 })
            {
                var sim = new CombatSim(new CombatSettings());
                sim.Add(0, 0, 0, true);
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Attack, aim));
                double shot = double.NaN;
                for (int i = 0; i < 60 && double.IsNaN(shot); i++)
                {
                    sim.Step();
                    if (sim.Events.Any(e => e.Kind == CombatEventKind.StrikeStarted)) shot = sim.Fighters[0].ActionDirection;
                }
                Assert.AreEqual(aim, shot, 0.01);
            }
        }

        [Test]
        public void ShotFollowsALateFlickOfTheCursor()
        {
            var sim = new CombatSim(new CombatSettings());
            sim.Add(0, 0, 0, true);
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Attack, 350));
            for (int i = 0; i < 28; i++) sim.Step();
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Aim, 30));
            for (int i = 0; i < 4; i++) sim.Step();
            Assert.AreEqual(30, sim.Fighters[0].ActionDirection, 0.01);
        }
    }
}
