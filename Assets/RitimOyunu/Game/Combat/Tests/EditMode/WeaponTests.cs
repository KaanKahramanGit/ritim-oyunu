using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    [TestFixture]
    public sealed class WeaponTests
    {
        private const int Windup = 30, Sheath = 120, Swap = 30;

        private static WeaponSettings Sword() => new WeaponSettings { Damage = 9, SheathTime = 2, DrawDamage = 22, DrawRange = 3.5, DrawArc = 60 };
        private static WeaponSettings Boomerang() => new WeaponSettings { Damage = 11, HeavyDamage = 18, ThrowDistance = 8, ThrowSpeed = 7, ThrowDamage = 18 };

        /// <summary>A (0) kuzeye, B (1) güneye bakar.</summary>
        private sealed class Rig
        {
            public readonly CombatSim Sim = new CombatSim(new CombatSettings());
            public readonly ThrownWeapons Thrown;
            public readonly Fighter A, B;
            public readonly List<CombatEvent> Log = new List<CombatEvent>();
            public double Wall = double.MaxValue;

            public Rig(double distance, WeaponSettings weapon = null, WeaponSettings other = null, bool ranged = false)
            {
                A = Sim.Add(0, 0, 0, ranged);
                B = Sim.Add(0, distance, 180);
                Sim.SetWeapons(0, weapon, other);
                Thrown = new ThrownWeapons(Sim, (owner, x, z) => z >= Wall);
            }

            public void Do(Fighter fighter, CombatAction action) =>
                Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, fighter.Id, action, fighter == A ? 0 : 180)));

            public void Step(int count = 1)
            {
                for (int i = 0; i < count; i++) { Sim.Step(); Log.AddRange(Sim.Events); Thrown.Step(); }
            }

            public void Strike(Fighter fighter) { Do(fighter, CombatAction.Attack); Step(Windup + 1); }
            public int Count(CombatEventKind kind) => Log.Count(e => e.Kind == kind);
        }

        [Test]
        public void FullSheathHitsHardFromAfarOnlyOnce()
        {
            var rig = new Rig(3.4, Sword());
            rig.Step(Sheath);
            Assert.AreEqual(1, rig.Sim.SheathFraction(0), 0);
            rig.Strike(rig.A);
            Assert.AreEqual(78, rig.B.Health, 0);
            rig.Step(60);
            rig.Strike(rig.A); // 2 sn dolmadı: kısa menzil yetişmez
            Assert.AreEqual(78, rig.B.Health, 0);
        }

        [Test]
        public void UnsheathedSwordIsWeakAndShort()
        {
            var rig = new Rig(1.5, Sword());
            rig.Strike(rig.A);
            Assert.AreEqual(91, rig.B.Health, 0);
        }

        [Test]
        public void SheathRefillsAfterTwoSecondsWithoutStriking()
        {
            var rig = new Rig(3.4, Sword());
            rig.Step(Sheath);
            rig.Strike(rig.A);
            rig.Step(Sheath - Windup);
            rig.Strike(rig.A);
            Assert.AreEqual(56, rig.B.Health, 1); // savaş dışı dolma başlamış olabilir
        }

        [Test]
        public void FeintKeepsTheSheathFull()
        {
            var rig = new Rig(3.4, Sword());
            rig.Step(Sheath);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(10);
            rig.Do(rig.A, CombatAction.Cancel);
            rig.Step(20);
            Assert.AreEqual(1, rig.Sim.SheathFraction(0), 0);
        }

        [Test]
        public void PerfectBlockWithFullSheathCounters()
        {
            var rig = new Rig(1.5, Sword());
            rig.Step(Sheath);
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(Windup - 5);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step(8);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(1, rig.Count(CombatEventKind.Countered));
            Assert.AreEqual(100, rig.A.Health, 0);
            Assert.AreEqual(78, rig.B.Health, 0);
            rig.Step(60);
            Assert.AreEqual(78, rig.B.Health, 0); // Bir kez vurur
            Assert.AreEqual(1, rig.Count(CombatEventKind.Hit));
        }

        [Test]
        public void EarlyBlockBreaksTheSheathWithoutCounter()
        {
            var rig = new Rig(1.5, Sword());
            rig.Step(Sheath);
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(5);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step(Windup);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(0, rig.Count(CombatEventKind.Countered));
            Assert.IsTrue(rig.Sim.SheathFraction(0) < 0.5);
        }

        [Test]
        public void PerfectBlockWithEmptySheathDoesNotCounter()
        {
            var rig = new Rig(1.5, Sword());
            rig.Do(rig.B, CombatAction.Attack);
            rig.Step(Windup - 5);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step(8);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(0, rig.Count(CombatEventKind.Countered));
        }

        [Test]
        public void DeflectedArrowIsNotCountered()
        {
            var rig = new Rig(3, Sword());
            rig.Step(Sheath);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step();
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 3));
            rig.Step(10);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(0, rig.Count(CombatEventKind.Countered));
            Assert.AreEqual(100, rig.B.Health, 0);
        }

        /// <summary>Ağır saldırıyı basılı tutar; silah elden çıkana kadar ilerletir.</summary>
        private static void Throw(Rig rig)
        {
            rig.Do(rig.A, CombatAction.AttackHold);
            for (int i = 0; i < 120 && !rig.A.IsWeaponAway; i++) rig.Step();
            rig.Do(rig.A, CombatAction.AttackRelease);
        }

        [Test]
        public void ThrownAxeHitsBothWaysAndComesBack()
        {
            var rig = new Rig(4, Boomerang());
            Throw(rig);
            Assert.AreEqual(1, rig.Count(CombatEventKind.WeaponThrown));
            Assert.AreEqual(100, rig.B.Health, 0); // Fırlatırken yakına değmez
            rig.Step(60);
            Assert.AreEqual(82, rig.B.Health, 0);
            Assert.IsTrue(rig.A.IsWeaponAway);
            rig.Step(90);
            Assert.AreEqual(64, rig.B.Health, 0);
            Assert.IsFalse(rig.A.IsWeaponAway);
            Assert.AreEqual(0, rig.Thrown.Flying.Count);
        }

        [Test]
        public void ThrownAxeReachesItsRangeAndTurnsAtWalls()
        {
            foreach (double wall in new[] { double.MaxValue, 4 })
            {
                var rig = new Rig(30, Boomerang()) { Wall = wall };
                Throw(rig);
                double farthest = 0;
                for (int i = 0; i < 200 && rig.A.IsWeaponAway; i++)
                {
                    rig.Step();
                    foreach (ThrownWeapon t in rig.Thrown.Flying) farthest = System.Math.Max(farthest, t.Z);
                }
                Assert.IsFalse(rig.A.IsWeaponAway);
                Assert.AreEqual(System.Math.Min(8, wall), farthest, 0.2);
            }
        }

        [Test]
        public void FistsWhileTheAxeIsAwayAndNoSwap()
        {
            var rig = new Rig(1.2, Boomerang(), Sword());
            Throw(rig);
            rig.Sim.Place(1, 5, 5, 180); // Baltanın yolundan çekilir
            rig.Do(rig.A, CombatAction.SwapWeapon);
            rig.Step(45);
            Assert.IsTrue(rig.A.IsWeaponAway);
            Assert.AreEqual(0, rig.A.Hand);
            rig.Sim.Place(1, 0, 1.2, 180);
            rig.Do(rig.A, CombatAction.Attack);
            double before = rig.B.Health;
            for (int i = 0; i < 40 && rig.Log.Count(e => e.Kind == CombatEventKind.StrikeStarted) < 2; i++) rig.Step();
            Assert.AreEqual(before - 4, rig.B.Health, 0.001);
        }

        [Test]
        public void DeathCallsTheAxeBack()
        {
            var rig = new Rig(30, Boomerang());
            Throw(rig);
            rig.Sim.Report(new RangedHit(RangedKind.FallingTree, 1, 0, 0, 0, 500));
            rig.Step(3);
            Assert.IsFalse(rig.A.IsAlive);
            Assert.AreEqual(0, rig.Thrown.Flying.Count);
            Assert.IsFalse(rig.A.IsWeaponAway);
        }

        [Test]
        public void SwapTakesTimeAndHoldsTheAttack()
        {
            WeaponSettings axe = Boomerang();
            var rig = new Rig(1.5, Sword(), axe);
            rig.Do(rig.A, CombatAction.SwapWeapon);
            rig.Step(5);
            rig.Do(rig.A, CombatAction.Attack);
            rig.Step(Swap - 10);
            Assert.AreEqual(0, rig.A.Hand);
            Assert.IsTrue(rig.A.Phase == FighterPhase.Free);
            rig.Step(10 + Windup + 1);
            Assert.AreEqual(1, rig.A.Hand);
            Assert.AreEqual(89, rig.B.Health, 0);
        }

        [Test]
        public void BlockWorksWhileSwapping()
        {
            var rig = new Rig(1.5, Sword(), Boomerang());
            rig.Do(rig.A, CombatAction.SwapWeapon);
            rig.Do(rig.A, CombatAction.BlockDown);
            rig.Step(Swap + 1);
            Assert.IsTrue(rig.A.IsBlocking);
            Assert.AreEqual(1, rig.A.Hand);
        }

        [Test]
        public void RangedCharacterStrikesWithTheWeaponInHand()
        {
            var rig = new Rig(1.5, Boomerang(), null, true);
            Assert.IsFalse(rig.A.Ranged);
            rig.Strike(rig.A);
            Assert.AreEqual(89, rig.B.Health, 0);
            rig.Step(60);
            rig.Do(rig.A, CombatAction.SwapWeapon); // Boş el: karakterin kendi oku
            rig.Step(Swap + 1);
            Assert.IsTrue(rig.A.Ranged);
        }

        [Test]
        public void SlowWeaponWarnsLonger()
        {
            var rig = new Rig(1.5, new WeaponSettings { Damage = 5, Windup = 0.6 });
            rig.Strike(rig.A);
            Assert.AreEqual(100, rig.B.Health, 0);
            rig.Step(6);
            Assert.AreEqual(95, rig.B.Health, 0);
            var fast = new Rig(1.5, new WeaponSettings { Windup = 0.1 });
            Assert.AreEqual(Windup, fast.Sim.WindupTicksOf(0)); // Hiçbir silah ortak hazırlıktan hızlı değildir
        }

        [Test]
        public void SettingTheSameWeaponKeepsTheSheath()
        {
            WeaponSettings sword = Sword();
            var rig = new Rig(3, sword);
            rig.Step(Sheath);
            rig.Sim.SetWeapons(0, sword, Boomerang());
            Assert.AreEqual(1, rig.Sim.SheathFraction(0), 0);
        }
    }
}
