using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    /// <summary>Takımlar, odaya girip çıkma ve misafirin kendi dövüşçüsünü beklemeden işletmesi.</summary>
    [TestFixture]
    public sealed class CombatOnlineTests
    {
        private static readonly WeaponSettings Sword = new WeaponSettings { Damage = 9, SheathTime = 2, DrawDamage = 22, DrawRange = 3.5, DrawArc = 60 };
        private static readonly WeaponSettings Boomerang = new WeaponSettings { Damage = 11, HeavyDamage = 18, ThrowDistance = 8, ThrowSpeed = 7, ThrowDamage = 18 };
        private static readonly AbilitySettings Burst = new AbilitySettings { Name = "Patlama", Shape = AbilityShape.Circle, Damage = 20, Range = 0, Radius = 4 };

        private static CombatSim Duel()
        {
            var sim = new CombatSim(new CombatSettings());
            sim.Add(0, 0, 0);
            sim.Add(0, 1.5, 180);
            sim.SetAbilities(0, new[] { new AbilitySlot(Burst) });
            return sim;
        }

        private static void Do(CombatSim sim, int fighter, CombatAction action, double aim = 0, int slot = 0) =>
            Assert.IsTrue(sim.Submit(new CombatCommand(sim.Tick, fighter, action, aim, slot)));

        private static int Run(CombatSim sim, double seconds, CombatEventKind count = CombatEventKind.Hit)
        {
            int seen = 0;
            for (int i = 0; i < CombatSim.ToTicks(seconds); i++) { sim.Step(); seen += sim.Events.Count(e => e.Kind == count); }
            return seen;
        }

        private static void Attack(CombatSim sim, int fighter, double aim)
        {
            Do(sim, fighter, CombatAction.AttackHold, aim);
            sim.Step();
            Do(sim, fighter, CombatAction.AttackRelease, aim);
        }

        [Test]
        public void TeammatesInTheSameArenaCanHurtEachOther()
        {
            CombatSim sim = Duel();
            sim.SetTeam(0, 0); sim.SetTeam(1, 0); sim.SetArena(0, 3);
            Assert.IsFalse(sim.CanHarm(0, 1) || sim.CanHarm(1, 0)); // biri dışarıda
            sim.SetArena(1, 2);
            Assert.IsFalse(sim.CanHarm(0, 1)); // ayrı kamplarda
            sim.SetArena(1, 3);
            Assert.IsTrue(sim.CanHarm(0, 1) && sim.CanHarm(1, 0) && !sim.CanHarm(0, 0));
            Attack(sim, 0, 0);
            Assert.AreEqual(1, Run(sim, 2));
        }

        [Test]
        public void TeammatesCannotHurtEachOther()
        {
            CombatSim sim = Duel();
            sim.SetTeam(0, 0); sim.SetTeam(1, 0);
            Assert.IsFalse(sim.CanHarm(0, 1));
            Attack(sim, 0, 0);
            Assert.AreEqual(0, Run(sim, 2));
            Do(sim, 0, CombatAction.Ability);
            Assert.AreEqual(0, Run(sim, 2));
            sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0));
            Assert.AreEqual(0, Run(sim, 0.1));
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);

            sim.SetTeam(1, 1);
            Assert.IsTrue(sim.CanHarm(0, 1) && !sim.CanHarm(0, 0));
            Attack(sim, 0, 0);
            Assert.AreEqual(1, Run(sim, 2));
        }

        [TestCase(0, 100)]
        [TestCase(1, 64)]
        public void ThrownAxePassesThroughTeammates(int team, double health)
        {
            CombatSim sim = Duel();
            sim.Place(1, 0, 4, 180);
            sim.SetTeam(1, team);
            sim.SetWeapons(0, Boomerang, null);
            var thrown = new ThrownWeapons(sim, (owner, x, z) => false);
            Do(sim, 0, CombatAction.AttackHold);
            int away = 0;
            for (int i = 0; i < 260; i++) { sim.Step(); thrown.Step(); if (sim.Fighters[0].IsWeaponAway) away++; if (away == 1) Do(sim, 0, CombatAction.AttackRelease); }
            Assert.IsTrue(away > 60 && !sim.Fighters[0].IsWeaponAway);
            Assert.AreEqual(health, sim.Fighters[1].Health, 1);
        }

        [Test]
        public void TeammatesAttackIsNotCountered()
        {
            CombatSim sim = Duel();
            sim.SetTeam(0, 0); sim.SetTeam(1, 0);
            sim.SetWeapons(0, Sword, null);
            Run(sim, 2.1);
            Attack(sim, 1, 180);
            Run(sim, 0.4);
            Do(sim, 0, CombatAction.BlockDown);
            Assert.AreEqual(0, Run(sim, 0.5, CombatEventKind.Countered));
            Assert.AreEqual(100, sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void AbsentFighterIsNeitherHitNorHitting()
        {
            CombatSim sim = Duel();
            sim.SetWeapons(1, Sword, Boomerang);
            sim.Leave(1);
            Attack(sim, 0, 0);
            Assert.AreEqual(0, Run(sim, 2));
            Do(sim, 1, CombatAction.AttackHold, 180);
            Assert.AreEqual(0, Run(sim, 2, CombatEventKind.StrikeStarted));

            sim.Join(1, 0, 1.5, 180, false);
            Fighter back = sim.Fighters[1];
            Assert.IsTrue(back.IsPresent && back.IsAlive && back.Phase == FighterPhase.Free);
            Assert.IsTrue(back.Weapon == null && back.Hand == 0); // yerine geçtiği oyuncunun silahı kalmaz
            Assert.AreEqual(100, back.Health, 1e-9);
            Attack(sim, 0, 0);
            Assert.AreEqual(1, Run(sim, 2));
        }

        /// <summary>
        /// Misafir ve oda sahibi aynı basışları farklı saatlerde işler. Misafir, eski durumu alıp aradakileri yeniden oynayınca
        /// tam kendi beklediği yere gelmelidir; yoksa her pakette görüntü sıçrar.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ReplayOverOldStateLandsOnThePrediction(bool armed)
        {
            (WeaponSettings, WeaponSettings)[] sets = { (Sword, null), (null, Sword), (Sword, new WeaponSettings { Windup = 0.6 }), (null, null) };
            var hands = new List<(WeaponSettings, WeaponSettings)?>();
            const int late = 9;
            CombatSim host = Duel(), guest = Duel();
            host.Place(1, 0, 100, 0); // kimin değdiğini yalnız oda sahibi bilir; burada kendi hamlelerimiz sınanıyor
            for (int i = 0; i < 500; i++) host.Step(); // saatleri aynı değil
            int shift = host.Tick - guest.Tick;
            guest.IsMirror = true;
            var random = new Random(5);
            var pressed = new List<CombatCommand[]>();
            var state = new FighterState();
            for (int tick = 0; tick < 900; tick++)
            {
                var now = new List<CombatCommand>();
                void Press(CombatAction a, int slot = 0) => now.Add(new CombatCommand(tick, 0, a, random.Next(360), slot));
                int dice = random.Next(40);
                hands.Add(armed && random.Next(90) == 0 ? sets[random.Next(sets.Length)] : ((WeaponSettings, WeaponSettings)?)null);
                if (hands[tick].HasValue) guest.SetWeapons(0, hands[tick].Value.Item1, hands[tick].Value.Item2);
                if (armed && dice == 8) Press(CombatAction.SwapWeapon);
                if (dice == 0) Press(CombatAction.AttackHold);
                if (dice == 1 || dice == 2) Press(CombatAction.AttackRelease);
                if (dice == 3) Press(CombatAction.Dodge);
                if (dice == 4) Press(CombatAction.BlockDown);
                if (dice == 5 || dice == 6) Press(CombatAction.BlockUp);
                if (dice == 7) Press(CombatAction.Ability);
                pressed.Add(now.ToArray());
                foreach (CombatCommand c in now) guest.Submit(c);
                guest.Place(0, 0, 0, tick % 360);
                guest.StepMirror(0);

                if (tick < late) continue;
                if (hands[tick - late].HasValue) host.SetWeapons(0, hands[tick - late].Value.Item1, hands[tick - late].Value.Item2);
                foreach (CombatCommand c in pressed[tick - late]) host.Submit(new CombatCommand(host.Tick, 0, c.Action, c.Aim, c.Slot));
                host.Place(0, 0, 0, (tick - late) % 360);
                host.Step();

                Fighter mine = guest.Fighters[0];
                (FighterPhase, int, double, double, double) before = (mine.Phase, mine.PhaseEnd, mine.Stamina, mine.Mana, mine.Facing);
                (WeaponSettings, int, bool, bool, double) weapon = (mine.Weapon, mine.Hand, mine.IsSwapping, mine.IsDrawing, guest.SheathFraction(0));
                host.Capture(0, state);
                guest.Restore(0, state, tick - late + 1 - host.Tick, true);
                for (int t = tick - late + 1; t <= tick; t++) guest.Replay(0, t, pressed[t], t % 360, false, hands[t]);
                Assert.AreEqual(weapon, (mine.Weapon, mine.Hand, mine.IsSwapping, mine.IsDrawing, guest.SheathFraction(0)));
                Assert.AreEqual(before.Item1, mine.Phase);
                if (mine.Phase != FighterPhase.Free) Assert.AreEqual(before.Item2, mine.PhaseEnd); // boştayken evrenin sonu yoktur
                Assert.AreEqual(before.Item3, mine.Stamina, 1e-6);
                Assert.AreEqual(before.Item4, mine.Mana, 1e-6);
                Assert.AreEqual(before.Item5, mine.Facing, 1e-6);
                Assert.AreEqual(tick + 1, guest.Tick);
            }
            Assert.IsTrue(shift == 500);
        }

        /// <summary>Misafirde uçan balta görüntüdür: kimseye değmez, oda sahibi "döndü" deyince kaybolur.</summary>
        [Test]
        public void GuestOnlyShowsTheThrownAxe()
        {
            CombatSim host = Duel(), guest = Duel();
            host.Place(1, 0, 4, 180); guest.Place(1, 0, 4, 180);
            guest.IsMirror = true;
            host.SetWeapons(1, Boomerang, null);
            var real = new ThrownWeapons(host, (owner, x, z) => false);
            var shown = new ThrownWeapons(guest, (owner, x, z) => false);
            Do(host, 1, CombatAction.AttackHold, 180);
            var state = new FighterState();
            int seen = 0;
            for (int i = 0; i < 300; i++)
            {
                host.Step(); real.Step();
                bool threw = host.Events.Any(e => e.Kind == CombatEventKind.WeaponThrown);
                host.Capture(1, state);
                guest.Restore(1, state, 0, false);
                if (threw) { shown.Launch(1); Do(host, 1, CombatAction.AttackRelease, 180); }
                guest.StepMirror(0); shown.Step();
                if (shown.Flying.Count == 0) continue;
                seen++;
                if (real.Flying.Count > 0) Assert.AreEqual(real.Flying[0].Z, shown.Flying[0].Z, 0.3);
            }
            Assert.IsTrue(seen > 60 && shown.Flying.Count == 0);
            Assert.IsTrue(host.Fighters[0].Health < 100);
            Assert.AreEqual(100, guest.Fighters[0].Health, 1e-9);
        }

        /// <summary>Misafirin saati farklıdır; zehir vuruşunu kendi hesaplasa canı her pakette iner çıkar.</summary>
        [Test]
        public void GuestWaitsForTheHostToBePoisoned()
        {
            var venom = new AbilitySettings { TargetEffect = new AbilityEffect { Duration = 4, DamagePerSecond = 5, MoveSpeed = 0.5 } };
            CombatSim host = Duel(), guest = Duel();
            guest.IsMirror = true;
            host.Report(new RangedHit(venom, 1, 1, 0, 0, 0));
            host.Step();
            var state = new FighterState();
            host.Capture(0, state);
            guest.Restore(0, state, 0, true);
            for (int i = 0; i < 300; i++) guest.StepMirror(0);
            Assert.AreEqual(100, guest.Fighters[0].Health, 1e-9);
            Assert.AreEqual(0, guest.Fighters[0].Effects.Count);
        }

        [Test]
        public void GuestNeverDecidesAHit()
        {
            CombatSim guest = Duel();
            guest.IsMirror = true;
            int strikes = 0, hits = 0;
            Do(guest, 0, CombatAction.AttackHold);
            guest.StepMirror(0);
            Do(guest, 0, CombatAction.AttackRelease);
            for (int i = 0; i < 120; i++)
            {
                guest.StepMirror(0);
                strikes += guest.Events.Count(e => e.Kind == CombatEventKind.StrikeStarted);
                hits += guest.Events.Count(e => e.Kind == CombatEventKind.Hit);
            }
            Assert.IsTrue(strikes == 1 && hits == 0);
            Assert.AreEqual(100, guest.Fighters[1].Health, 1e-9);
        }
    }
}
