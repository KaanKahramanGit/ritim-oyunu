using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    /// <summary>Canla ödenen güç, terazi ve dönüşüm, kalkan, izler, çağrılan yaratıklar.</summary>
    [TestFixture]
    public sealed class TraitTests
    {
        private static readonly CombatSettings S = new CombatSettings();
        private static readonly TraitSettings Debt = new TraitSettings { Kind = TraitKind.BloodDebt, PowerPerMissing = 0.3 };

        private sealed class Empty : IFieldWorld
        {
            public readonly List<FieldCreature> All = new List<FieldCreature>();
            public bool IsSolid(int owner, double x, double z) => false;
            public IReadOnlyList<FieldCreature> Creatures => All;
        }

        private static TraitSettings Scales() => new TraitSettings
        {
            Kind = TraitKind.Scales, BalancePower = 0.1, BalanceRest = 5, BalanceWait = 3, BalanceStrike = 5, Devil = new AbilityEffect { Duration = 12, Damage = 1.25 }, Angel = new AbilityEffect { Duration = 12, SpellBonus = 0.3 },
            ClawEvery = 3, ClawBonus = 0.5, BloodShare = 0.2, ShieldShare = 0.3, ShieldMax = 25, ShieldTime = 4, Burst = 8
        };

        private static CombatSim Duel(double distance, TraitSettings trait, params AbilitySlot[] slots)
        {
            var sim = new CombatSim(S);
            sim.Add(0, 0, 0);
            sim.Add(0, distance, 180);
            sim.SetAbilities(0, slots, trait);
            return sim;
        }

        private static AbilitySlot Slot(AbilitySettings a, AbilitySettings devil = null, AbilitySettings angel = null) => new AbilitySlot(a, devil: devil, angel: angel);

        private static void Cast(CombatSim sim, int slot = 0, double seconds = 1.1)
        {
            Assert.IsTrue(sim.IsReady(0, slot), "hazır değil: " + slot);
            Assert.IsTrue(sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Ability, 0, slot)));
            Run(sim, seconds);
        }

        private static void Run(CombatSim sim, double seconds) { for (int i = 0; i < CombatSim.ToTicks(seconds); i++) sim.Step(); }

        private static AbilitySettings Shift(double balance) => new AbilitySettings { Name = "Kaydır" + balance, Shape = AbilityShape.Self, ManaCost = 0, Cooldown = 0.1, Windup = 0.1, Recovery = 0.1, StartsFight = false, Balance = balance };
        private static AbilitySettings Judge() => new AbilitySettings { Name = "Hüküm", Shape = AbilityShape.Self, ManaCost = 0, Cooldown = 0.1, FormTime = 12, StartsFight = false, SelfEffect = new AbilityEffect { Duration = 6, Damage = 1.1 } };
        private static AbilitySettings Cut(double damage = 10) => new AbilitySettings { Name = "Kes", Shape = AbilityShape.Cone, ManaCost = 0, Cooldown = 0.1, Damage = damage };

        // ---- Kan Borcu

        [Test]
        public void HealthPaysAndMissingHealthStrengthens()
        {
            var blood = new AbilitySettings { Shape = AbilityShape.Cone, Type = DamageType.Spell, ManaCost = 0, HealthCost = 50, Cooldown = 0.1, Damage = 10 };
            CombatSim sim = Duel(1.5, Debt, Slot(blood));
            Cast(sim);
            Assert.AreEqual(50, sim.Fighters[0].Health, 1e-9);
            Assert.AreEqual(100 - 10 * 1.15, sim.Fighters[1].Health, 1e-9); // bedel ödendikten sonra eksik olan yarım can
            Assert.IsFalse(sim.IsReady(0, 0)); // son canıyla ödeyemez
        }

        [Test]
        public void ShareOfCurrentHealthIsPaid()
        {
            var share = new AbilitySettings { Shape = AbilityShape.Self, ManaCost = 0, HealthShare = 0.3, Cooldown = 0.1, StartsFight = false };
            CombatSim sim = Duel(5, Debt, Slot(share));
            Assert.AreEqual(30, sim.HealthCost(0, 0), 1e-9);
            Cast(sim, seconds: 0.8);
            Assert.AreEqual(70, sim.Fighters[0].Health, 1); // savaş dışında can biraz dolar
            Assert.AreEqual(21, sim.HealthCost(0, 0), 0.5);
        }

        [Test]
        public void HealsForEachTarget()
        {
            var wave = new AbilitySettings { Shape = AbilityShape.Cone, ManaCost = 0, HealthCost = 20, Damage = 1, HealPerTarget = 4, Range = 4, Arc = 120 };
            CombatSim sim = Duel(1.5, Debt, Slot(wave));
            sim.Add(1, 1.5, 180);
            Cast(sim);
            Assert.AreEqual(88, sim.Fighters[0].Health, 1e-9);
        }

        [Test]
        public void SpreadingWaveReachesTheFarOneLater()
        {
            var wave = new AbilitySettings { Shape = AbilityShape.Cone, ManaCost = 0, Strike = 0.5, Damage = 10, Range = 6, Arc = 100, Spreads = true };
            CombatSim sim = Duel(5.5, null, Slot(wave));
            sim.Add(0, 1, 180);
            int near = -1, far = -1;
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Ability));
            for (int i = 0; i < 90; i++)
            {
                sim.Step();
                if (near < 0 && sim.Fighters[2].Health < 100) near = i;
                if (far < 0 && sim.Fighters[1].Health < 100) far = i;
            }
            Assert.IsTrue(near > 0 && far > near + 15, near + " " + far);
        }

        [Test]
        public void DazedOneResistsForAWhile()
        {
            var fear = new AbilitySettings { Shape = AbilityShape.Cone, ManaCost = 0, Cooldown = 0.1, Damage = 1, Stagger = 0.3, CalmTime = 4 };
            CombatSim sim = Duel(1.5, null, Slot(fear));
            int Dazed() { int n = 0; sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Ability)); for (int i = 0; i < 70; i++) { sim.Step(); if (sim.Fighters[1].Phase == FighterPhase.Staggered) n++; } return n; }
            Assert.Greater(Dazed(), 10);
            Assert.AreEqual(0, Dazed());
            Run(sim, 4);
            Assert.Greater(Dazed(), 10);
        }

        // ---- terazi

        [Test]
        public void ScaleGivesPowerAndReturnsToMiddle()
        {
            CombatSim sim = Duel(20, Scales(), Slot(Shift(-50)), Slot(Shift(50)));
            Cast(sim, seconds: 0.5);
            Assert.Less(sim.Fighters[0].Balance, -45);
            Assert.Greater(sim.Fighters[0].Stats.MeleeDamage, 1.04);
            Assert.AreEqual(1, sim.Fighters[0].Stats.SpellDamage, 1e-9);
            Assert.AreEqual(-50, sim.Fighters[0].Balance, 1e-9); // hemen boşalmaz
            Run(sim, 14);
            Assert.AreEqual(0, sim.Fighters[0].Balance, 1e-9);
            Assert.AreEqual(1, sim.Fighters[0].Stats.MeleeDamage, 1e-9);
        }

        [TestCase(-100, BodyForm.Devil)]
        [TestCase(100, BodyForm.Angel)]
        public void FullScaleTransformsThenStartsFromTheMiddle(double side, BodyForm form)
        {
            AbilitySettings human = Shift(side), devil = Cut(), angel = Cut();
            CombatSim sim = Duel(20, Scales(), Slot(human, devil, angel), Slot(Judge()));
            Cast(sim, seconds: 0.35);
            Cast(sim, 1);
            Assert.AreEqual(form, sim.Fighters[0].Form);
            Assert.AreEqual(0, sim.Fighters[0].Balance, 1e-9);
            Assert.IsTrue(sim.Ability(0, 0).Ability == (form == BodyForm.Devil ? devil : angel));
            Run(sim, 12);
            Assert.AreEqual(BodyForm.Human, sim.Fighters[0].Form);
            Assert.IsTrue(sim.Ability(0, 0).Ability == human && sim.Fighters[0].Effects.Count == 0);
        }

        [TestCase(-20, -25)]
        [TestCase(20, 25)]
        [TestCase(0, 0)] // ağır basan yan yok
        [TestCase(98, 100)]
        public void WeaponStrikeFillsTheHeavierSideOnce(double before, double after)
        {
            CombatSim sim = Duel(1.2, Scales(), Slot(Judge()));
            sim.Add(1, 1.2, 180); // iki hedefe değen darbe bir kez sayılır
            sim.SetBalance(0, before);
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Attack)); Run(sim, 1.5);
            Assert.Less(sim.Fighters[1].Health, 100);
            Assert.AreEqual(after, sim.Fighters[0].Balance, 1e-9);
            sim.Dealt(0, ~5, 10, null); // yaratığa inen de sayılır
            Assert.AreEqual(Math.Max(-100, Math.Min(100, after + 5 * Math.Sign(before))), sim.Fighters[0].Balance, 1e-9);
        }

        [Test]
        public void TrialCanSetTheScaleUnlessItIsBroken()
        {
            CombatSim sim = Duel(1.2, Scales(), Slot(Judge()));
            sim.SetBalance(0, 250); // uçta durur
            Assert.AreEqual(100, sim.Fighters[0].Balance, 1e-9);
            Assert.Greater(sim.Fighters[0].Stats.SpellDamage, 1.05);
            sim.SetBalance(1, 50); // terazisi olmayana işlemez
            Assert.AreEqual(0, sim.Fighters[1].Balance, 1e-9);
        }

        [Test]
        public void HalfFullScaleOnlyStrengthens()
        {
            CombatSim sim = Duel(20, Scales(), Slot(Shift(-50)), Slot(Judge()));
            Cast(sim, seconds: 0.35);
            Cast(sim, 1);
            Assert.IsTrue(sim.Fighters[0].Form == BodyForm.Human && sim.Fighters[0].Effects.Count == 1);
        }

        [Test]
        public void RebelNeverTransformsAndIsAlwaysStronger()
        {
            var rebel = new AbilitySettings { Name = "Başkaldırı", Shape = AbilityShape.Self, ManaCost = 0, Cooldown = 40, StartsFight = false, BreaksBalance = true, SelfEffect = new AbilityEffect { Duration = 10, Damage = 1.3 }, Lasting = new AbilityEffect { Duration = 1, Damage = 1.12 } };
            CombatSim sim = Duel(20, Scales(), Slot(Shift(-100)), Slot(rebel));
            Cast(sim, seconds: 0.35);
            Assert.AreEqual(0, sim.Fighters[0].Balance, 0);
            Assert.AreEqual(1.12, sim.Fighters[0].Stats.MeleeDamage, 1e-9);
            Cast(sim, 1);
            Assert.AreEqual(1.3, sim.Fighters[0].Stats.MeleeDamage, 1e-9); // toplam budur, üst üste binmez
            Run(sim, 10);
            Assert.AreEqual(1.12, sim.Fighters[0].Stats.MeleeDamage, 1e-9);
        }

        [Test]
        public void DevilHitsHarderEveryThirdTimeAndBleedsTheMarked()
        {
            var tear = new AbilitySettings { Name = "Parçala", Shape = AbilityShape.Cone, ManaCost = 0, Damage = 1, Mark = AbilityMark.Blood, TargetEffect = new AbilityEffect { Duration = 4 } };
            CombatSim sim = Duel(1.2, Scales(), Slot(Shift(-100), tear), Slot(Judge()));
            Cast(sim, seconds: 0.35);
            Cast(sim, 1);
            var losses = new List<double>();
            for (int i = 0; i < 3; i++)
            {
                double before = sim.Fighters[1].Health;
                sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Attack));
                Run(sim, 1.2);
                losses.Add(before - sim.Fighters[1].Health);
            }
            Assert.AreEqual(losses[0], losses[1], 1e-6);
            Assert.AreEqual(losses[0] * 1.5, losses[2], 1e-6);

            sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 1.2, 40));
            sim.Step();
            Cast(sim);
            double mine = sim.Fighters[0].Health, his = sim.Fighters[1].Health;
            sim.Submit(new CombatCommand(sim.Tick, 0, CombatAction.Attack));
            Run(sim, 1);
            Assert.AreEqual((his - sim.Fighters[1].Health) * 0.2, sim.Fighters[0].Health - mine, 1e-6);
        }

        [Test]
        public void AngelTurnsAbilityDamageIntoShieldAndBreaksSealOnce()
        {
            var spear = new AbilitySettings { Name = "Mızrak", Shape = AbilityShape.Cone, Type = DamageType.Spell, ManaCost = 0, Cooldown = 30, Damage = 20, Mark = AbilityMark.Seal, TargetEffect = new AbilityEffect { Duration = 4 } };
            var ring = new AbilitySettings { Name = "Yargı", Shape = AbilityShape.Circle, Type = DamageType.Spell, ManaCost = 0, Cooldown = 0.1, Damage = 10, Radius = 3, SealBonus = 10 };
            CombatSim sim = Duel(1.5, Scales(), Slot(Shift(100), null, spear), Slot(Judge(), null, ring), Slot(Judge()));
            Cast(sim, seconds: 0.35);
            Cast(sim, 2);
            Cast(sim);
            Assert.AreEqual(74, sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(26 * 0.3, sim.Fighters[0].Shield, 1e-6);
            Cast(sim, 1);
            Assert.AreEqual(74 - 26, sim.Fighters[1].Health, 1e-6); // mühürlüye 10 fazla
            Cast(sim, 1);
            Assert.AreEqual(74 - 26 - 13, sim.Fighters[1].Health, 1e-6); // mühür bir kez tükenir
            Assert.LessOrEqual(sim.Fighters[0].Shield, 25);

            double health = sim.Fighters[0].Health, shield = sim.Fighters[0].Shield;
            sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 1.5, shield / 2));
            sim.Step();
            Assert.IsTrue(sim.Fighters[0].Health >= health - 1e-9 && sim.Fighters[0].Shield < shield); // önce kalkan gider
            Run(sim, 4);
            Assert.AreEqual(0, sim.Fighters[0].Shield, 0);
        }

        [Test]
        public void SealedTargetMakesFirstAbilityReady()
        {
            var spear = new AbilitySettings { Name = "Mızrak", Shape = AbilityShape.Cone, ManaCost = 0, Cooldown = 30, Damage = 1, Mark = AbilityMark.Seal, TargetEffect = new AbilityEffect { Duration = 4 } };
            var land = new AbilitySettings { Name = "İniş", Shape = AbilityShape.Circle, ManaCost = 0, Cooldown = 0.1, Damage = 1, Radius = 3, SealRefreshes = true };
            CombatSim sim = Duel(1.5, Scales(), Slot(spear), Slot(land));
            Cast(sim);
            Assert.IsFalse(sim.IsReady(0, 0));
            Cast(sim, 1);
            Assert.IsTrue(sim.IsReady(0, 0));
        }

        // ---- çağrılanlar

        private static AbilitySettings Calls(SummonKind kind, int count = 1) => new AbilitySettings
        {
            Name = kind.ToString(), Shape = AbilityShape.Ground, Radius = 1.4, Stagger = 0.6, TargetEffect = new AbilityEffect { Duration = kind == SummonKind.Sleeper ? 0.5 : 0, MoveSpeed = 0.8 },
            Summon = new SummonSettings { Kind = kind, Time = 6, Damage = 8, Interval = 1.5, Reach = 2, Speed = 2, Sight = 8, Count = count, Health = kind == SummonKind.Swarm ? 12 : 0 }
        };

        private static (CombatSim Sim, SummonField Field) Field(double distance)
        {
            CombatSim sim = Duel(distance, null);
            return (sim, new SummonField(sim, new Empty()));
        }

        private static void Run(CombatSim sim, SummonField field, double seconds) { for (int i = 0; i < CombatSim.ToTicks(seconds); i++) { sim.Step(); field.Step(); } }

        [Test]
        public void TentacleStrikesInRhythmAndOnceMoreWhenItStuns()
        {
            (CombatSim sim, SummonField field) = Field(5);
            field.Call(0, Calls(SummonKind.Tentacle), 1, 0, 5);
            Run(sim, field, 7);
            Assert.AreEqual(100 - 4 * 8, sim.Fighters[1].Health, 1);
            Assert.AreEqual(0, field.Summons.Count);

            (sim, field) = Field(5);
            AbilitySettings a = Calls(SummonKind.Tentacle);
            a.Damage = 6;
            sim.Report(new RangedHit(a, 1, 0, 1, 0, 5));
            field.Call(0, a, 1, 0, 5);
            Run(sim, field, 7);
            Assert.AreEqual(100 - 6 - 5 * 8, sim.Fighters[1].Health, 1);
        }

        [Test]
        public void WalkerFollowsAndSwarmDiesToBlows()
        {
            (CombatSim sim, SummonField field) = Field(5);
            field.Call(0, Calls(SummonKind.Walker), 1, 0, 0);
            Run(sim, field, 2.5);
            Assert.Greater(field.Summons[0].Z, 3);

            (sim, field) = Field(1);
            field.Call(0, Calls(SummonKind.Swarm, 4), 1, 0, 0.5);
            Assert.AreEqual(4, field.Summons.Count);
            for (int i = 0; i < 3; i++) { sim.Submit(new CombatCommand(sim.Tick, 1, CombatAction.Attack, 180)); Run(sim, field, 1); }
            Assert.Less(field.Summons.Count, 4);
        }

        [Test]
        public void SummonsStrikeFoeTurretsButNotTheirOwn()
        {
            const int own = -1000000, foe = own - 1;
            CombatSim sim = Duel(50, null);
            var world = new Empty();
            var field = new SummonField(sim, world);
            world.All.Add(new FieldCreature(own, 0, 1, 0.5, 0)); // çağıranın tareti
            foreach (SummonKind kind in new[] { SummonKind.Tentacle, SummonKind.Sleeper })
            {
                int hits = 0;
                field.Call(0, Calls(kind), 1, 0, 0);
                for (int i = 0; i < 120; i++) { sim.Step(); field.Step(); hits += field.Hits.Count; }
                Assert.AreEqual(0, hits, kind.ToString());
                world.All.Add(new FieldCreature(foe, 0, -1, 0.5, 1)); // rakibin
                for (int i = 0; i < 120; i++) { sim.Step(); field.Step(); foreach (SummonHit h in field.Hits) { hits++; Assert.AreEqual(foe, h.Target); } }
                Assert.Greater(hits, 0, kind.ToString());
                world.All.RemoveAt(1);
                field.Clear();
            }
        }

        [Test]
        public void VortexPullsAndTurnsOnItsCallerWhenItHitsNobody()
        {
            (CombatSim sim, SummonField field) = Field(5);
            field.Call(0, Calls(SummonKind.Sleeper), 1, 0, 9);
            (double x, double z) = field.PullOn(1);
            Assert.IsTrue(Math.Abs(x) < 1e-9 && Math.Abs(z - 2) < 1e-9);
            Assert.AreEqual((0.0, 0.0), field.PullOn(0)); // çağıranı çekmez
            Run(sim, field, 1);
            Assert.AreEqual(0.8, sim.Fighters[1].Stats.MoveSpeed, 1e-9);
            sim.Submit(new CombatCommand(sim.Tick, 1, CombatAction.Dodge, 180));
            sim.Step();
            Assert.AreEqual((0.0, 0.0), field.PullOn(1));
            Run(sim, field, 6);
            Assert.AreEqual(92, sim.Fighters[0].Health, 1);

            (sim, field) = Field(5);
            field.Call(0, Calls(SummonKind.Sleeper), 1, 0, 5);
            Run(sim, field, 6.5);
            Assert.AreEqual(100, sim.Fighters[0].Health, 1e-9);
            Assert.Less(sim.Fighters[1].Health, 80);
        }
    }
}
