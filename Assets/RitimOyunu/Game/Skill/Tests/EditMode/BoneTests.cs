using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;

namespace RitimOyunu.Game.Skill.Tests
{
    /// <summary>Ölüm Şövalyesi, kendi sayılarıyla: kıymıklar, Ruh Çekimi, Dağılış ve Kemik Kafes.</summary>
    [TestFixture]
    public sealed class BoneTests
    {
        private static readonly HeroKit Kit = new HeroSettings().KitOf(10);
        private static readonly AbilitySettings Shards = Kit.Abilities[0], Drain = Kit.Abilities[1], Glide = Kit.Abilities[2], Cage = Kit.Abilities[3], Feast = Kit.Masteries[0], Rip = Kit.Masteries[1];

        private sealed class World : IFieldWorld
        {
            public readonly List<FieldCreature> All = new List<FieldCreature>();
            public bool IsSolid(int owner, double x, double z) => false;
            public IReadOnlyList<FieldCreature> Creatures => All;
        }

        private sealed class Scene
        {
            public readonly CombatSim Sim = new CombatSim(new CombatSettings());
            public readonly World World = new World();
            public readonly BoneField Field;
            public readonly List<BoneHit> Hits = new List<BoneHit>();
            /// <summary>Her tikte, adımdan önce.</summary>
            public Action<int> Before;
            public Fighter Knight => Sim.Fighters[0];

            /// <summary>Şövalye ortada, kuzeye bakar; ötekiler verilen yerlerde ona bakar.</summary>
            public Scene(AbilitySettings second, params (double X, double Z)[] foes)
            {
                Field = new BoneField(Sim, World);
                Sim.Add(0, 0, 0);
                foreach ((double x, double z) in foes) Sim.Add(x, z, 180);
                Equip(0, second);
            }

            public void Equip(int id, AbilitySettings second) => Sim.SetAbilities(id, new[] { Shards, second, Glide, Cage }.Select(a => new AbilitySlot(a)).ToArray(), Kit.Trait);
            public void Stick(int target, int count, int owner = 0) => Sim.Sapped(new BoneHit(owner, target, Shards, 0, 0, count));
            public void Hurt(int id, double damage, double stagger = 0, int by = 1) =>
                Sim.Report(new RangedHit(new AbilitySettings { Name = "Deneme", Damage = damage, Stagger = stagger, CanBeBlocked = false, StartsFight = false }, 1, by, id, 0, 9));
            public void Press(int slot, double distance = 3, int by = 0, double aim = 0) => Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, by, CombatAction.Ability, aim, slot, distance)));

            public void Run(double seconds)
            {
                for (int i = 0; i < CombatSim.ToTicks(seconds); i++)
                {
                    Before?.Invoke(i);
                    Sim.Step();
                    Field.Step();
                    foreach (BoneHit h in Field.Hits) { Hits.Add(h); Sim.Sapped(h); } // haritanın yaptığı
                }
            }
        }

        // ---- kıymıklar

        [Test]
        public void ShardsStickStackAndExpire()
        {
            var s = new Scene(Drain, (0, 3));
            for (int i = 0; i < 5; i++) s.Sim.Report(new RangedHit(Shards, 1, 0, 1, 0, 0));
            s.Run(0.1);
            Assert.AreEqual(5, s.Sim.Splinters(0, 1));
            Assert.AreEqual(80, s.Sim.Fighters[1].Health, 1e-9);
            s.Run(5);
            for (int i = 0; i < 5; i++) s.Sim.Report(new RangedHit(Shards, 1, 0, 1, 0, 0));
            s.Run(0.1);
            Assert.AreEqual(8, s.Sim.Splinters(0, 1)); // üst sınır
            s.Run(7);
            Assert.AreEqual(8, s.Sim.Splinters(0, 1)); // yenisi süreyi tazeledi
            s.Run(1.1);
            Assert.AreEqual(0, s.Sim.Splinters(0, 1));
        }

        [Test]
        public void CleansingKeepsTheSplinters()
        {
            var s = new Scene(Drain, (0, 3));
            s.Sim.SetAbilities(1, new[] { new AbilitySlot(new AbilitySettings { Name = "Arınma", Windup = 0.1, Cooldown = 1, Cleanses = true }) }, new TraitSettings());
            s.Stick(1, 5);
            s.Sim.Report(new RangedHit(new AbilitySettings { Name = "Yavaşlatma", Damage = 1, CanBeBlocked = false, TargetEffect = new AbilityEffect { Duration = 5, MoveSpeed = 0.5 } }, 1, 0, 1, 0, 0));
            s.Run(0.1);
            Assert.AreEqual(2, s.Sim.Fighters[1].Effects.Count);
            s.Press(0, by: 1, aim: 180);
            s.Run(0.5);
            Assert.AreEqual(1, s.Sim.Fighters[1].Effects.Count); // yavaşlatma silindi
            Assert.AreEqual(5, s.Sim.Splinters(0, 1));
        }

        [Test]
        public void BlockedShardDoesNotStick()
        {
            var s = new Scene(Drain, (0, 3));
            s.Sim.Submit(new CombatCommand(s.Sim.Tick, 1, CombatAction.BlockDown, 180));
            s.Run(0.5);
            s.Sim.Report(new RangedHit(Shards, 1, 0, 1, 0, 0));
            s.Run(0.1);
            Assert.AreEqual(0, s.Sim.Splinters(0, 1));
            Assert.AreEqual(100, s.Sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void ShardsCostHealthButNeverKill()
        {
            var s = new Scene(Drain, (0, 3));
            s.Press(0);
            s.Run(0.7);
            Assert.AreEqual(94, s.Knight.Health, 0.5);
            s.Hurt(0, 90);
            s.Run(5);
            Assert.IsTrue(s.Knight.Health <= 6 && !s.Sim.IsReady(0, 0), s.Knight.Health.ToString());
        }

        [Test]
        public void SplintersOfTheDeadJumpToTheNearestFoe()
        {
            var s = new Scene(Drain, (0, 3), (0, 6), (0, 20));
            s.Stick(1, 7);
            s.Hurt(1, 500, by: 2); // kim öldürürse öldürsün
            s.Run(0.1);
            Assert.IsFalse(s.Sim.Fighters[1].IsAlive);
            Assert.AreEqual(4, s.Sim.Splinters(0, 2));
            Assert.AreEqual(0, s.Sim.Splinters(0, 3));
            s.Hurt(2, 500, by: 3);
            s.Run(0.1);
            Assert.AreEqual(0, s.Sim.Splinters(0, 3)); // 5 metreden uzak
        }

        [Test]
        public void SplintersJumpFromDeadCreatures()
        {
            var s = new Scene(Drain, (0, 20));
            s.World.All.Add(new FieldCreature(~7, 2, 2, 0.5));
            s.World.All.Add(new FieldCreature(~8, 4, 2, 0.5));
            s.Stick(~7, 6);
            s.Run(0.1);
            s.World.All.RemoveAt(0);
            s.Run(0.1);
            Assert.IsTrue(s.Sim.Splinters(0, ~7) == 0 && s.Sim.Splinters(0, ~8) == 4);
        }

        // ---- Ruh Çekimi

        [TestCase(0, 12, 3.6)]
        [TestCase(8, 36, 25.2)]
        public void DrainHurtsAndHealsBySplinters(int splinters, double damage, double heal)
        {
            var s = new Scene(Drain, (0, 5));
            s.Hurt(0, 60);
            if (splinters > 0) s.Stick(1, splinters);
            s.Press(1);
            s.Run(2);
            Assert.AreEqual(1, s.Knight.Bonds.Count);
            Assert.AreEqual(1 - 0.03 * splinters, s.Sim.Fighters[1].Stats.MoveSpeed, 1e-9);
            Assert.AreEqual(1, s.Sim.MoveScale(0), 1e-9); // bağ sürerken normal hızda yürür
            s.Run(2.5);
            Assert.AreEqual(100 - damage, s.Sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(40 + heal, s.Knight.Health, 1e-6);
            Assert.AreEqual(0, s.Sim.Splinters(0, 1)); // tamamlanınca düşer
            Assert.AreEqual(0, s.Knight.Bonds.Count);
            Assert.AreEqual(1, s.Sim.Fighters[1].Stats.MoveSpeed, 1e-9);
        }

        [Test]
        public void RunningAwayBreaksTheBondAndKeepsTheSplinters()
        {
            var s = new Scene(Drain, (0, 5));
            s.Stick(1, 4);
            s.Press(1);
            s.Before = i => { if (i == 90) s.Sim.Place(1, 0, 8.9, 180); };
            s.Run(1.75);
            Assert.AreEqual(1, s.Knight.Bonds.Count); // 8,9 metrede sürer
            s.Sim.Place(1, 0, 9.2, 180);
            s.Before = null;
            s.Run(0.25);
            Assert.AreEqual(0, s.Knight.Bonds.Count);
            Assert.IsTrue(s.Knight.Phase != FighterPhase.Strike);
            Assert.AreEqual(4, s.Sim.Splinters(0, 1));
            Assert.Greater(s.Sim.CooldownLeft(0, 1), 9);
        }

        [Test]
        public void StaggeringTheKnightBreaksTheBond()
        {
            foreach (AbilitySettings bond in new[] { Drain, Feast })
            {
                var s = new Scene(bond, (0, 5));
                s.Stick(1, 4);
                s.Press(1);
                s.Before = i => { if (i == 70) s.Hurt(0, 1, 0.3); };
                s.Run(1.25);
                Assert.IsTrue(s.Knight.Phase == FighterPhase.Staggered && s.Knight.Bonds.Count == 0, bond.Name);
                Assert.Greater(s.Sim.Splinters(0, 1), 2);
                Assert.Greater(s.Sim.CooldownLeft(0, 1), 11, bond.Name);
            }
        }

        [Test]
        public void BondIsBlockedOnlyWhileAttaching()
        {
            var s = new Scene(Drain, (0, 5));
            s.Sim.Submit(new CombatCommand(s.Sim.Tick, 1, CombatAction.BlockDown, 180));
            s.Run(0.5);
            s.Press(1);
            s.Run(1);
            Assert.IsTrue(s.Knight.Bonds.Count == 0 && s.Sim.Fighters[1].Health == 100);

            s = new Scene(Drain, (0, 5));
            s.Press(1);
            s.Before = i => { if (i == 50) s.Sim.Submit(new CombatCommand(s.Sim.Tick, 1, CombatAction.BlockDown, 180)); };
            s.Run(4);
            Assert.AreEqual(88, s.Sim.Fighters[1].Health, 1e-6); // sonradan blok kesmez
        }

        [Test]
        public void BondTakesTheOneNearestToTheCursorWithinReach()
        {
            var s = new Scene(Drain, (0, 2), (0, 6), (0, 7.5));
            s.Press(1, 6.5);
            s.Run(1);
            Assert.AreEqual(2, s.Knight.Bonds.Single()); // ulaşılamayana değil, imlece yakın olana
            Assert.AreEqual(CombatSim.NoTarget, new Scene(Drain, (0, 7.5)).Field.Aimed(0, 7, 0, 5));
        }

        /// <summary>Base'in koruyucusu kendi tarafına dokunmaz; kemikler de ona.</summary>
        [Test]
        public void FriendlyGuardsAreLeftAlone()
        {
            var s = new Scene(Drain, (20, 20));
            s.World.All.Add(new FieldCreature(~3, 0, 4, 0.5, 0));
            s.World.All.Add(new FieldCreature(~4, 0, 5, 0.5, 1));
            Assert.AreEqual(~4, s.Field.Aimed(0, Drain.Range, 0, 4));
            s.Press(3);
            s.Run(3);
            Assert.AreEqual(0, s.Sim.Splinters(0, ~3));
            Assert.Greater(s.Sim.Splinters(0, ~4), 0);
        }

        /// <summary>Sur ve bina: bağ ve kafes hasar verir, kıymık saplanır, can gelmez.</summary>
        [Test]
        public void StructuresTakeSplintersButGiveNoHealth()
        {
            var s = new Scene(Drain, (20, 20));
            s.World.All.Add(new FieldCreature(-50, 0, 7.5, 2, 1, FieldKind.Structure)); // yalnız kenarı menzilde ve kafeste
            s.World.All.Add(new FieldCreature(-51, 0, 3, 0.5, 0, FieldKind.Structure)); // kendi suru
            s.Hurt(0, 60);
            s.Press(1);
            s.Run(4);
            Assert.AreEqual(12, s.Hits.Sum(h => h.Damage), 1e-6);
            Assert.AreEqual(40, s.Knight.Health, 1e-6);
            s.Hits.Clear();
            s.Press(3);
            s.Run(8);
            Assert.AreEqual(24 + 3 * 6, s.Hits.Sum(h => h.Damage), 1e-6); // altı vuruş, kapanışta altı kıymık
            Assert.IsTrue(s.Hits.All(h => h.Target == -50));
            Assert.AreEqual(6, s.Sim.Splinters(0, -50));
            s.World.All.Add(new FieldCreature(~7, 0, 9, 0.5));
            s.World.All.RemoveAt(0); // yıkıldı
            s.Run(0.1);
            Assert.IsTrue(s.Sim.Splinters(0, -50) == 0 && s.Sim.Splinters(0, ~7) == 0); // kimseye sıçramadı
        }

        /// <summary>Tarete kıymık saplanır ve hasarı büyütür; can yine gelmez.</summary>
        [Test]
        public void TurretsTakeSplintersButGiveNoHealth()
        {
            var s = new Scene(Drain, (20, 20));
            int turret = TurretField.TargetOf(0);
            s.World.All.Add(new FieldCreature(turret, 0, 4, 0.5, 1, FieldKind.Turret));
            s.Hurt(0, 60);
            s.Stick(turret, 8);
            s.Press(1);
            s.Run(4);
            Assert.AreEqual(36, s.Hits.Sum(h => h.Damage), 1e-6);
            Assert.AreEqual(40, s.Knight.Health, 1e-6);
            s.Press(3);
            s.Run(3);
            Assert.Greater(s.Sim.Splinters(0, turret), 0);
        }

        [Test]
        public void SplintersDoNotJumpFromFallenTurrets()
        {
            var s = new Scene(Drain, (0, 6));
            int turret = TurretField.TargetOf(0);
            s.World.All.Add(new FieldCreature(turret, 0, 4, 0.5, 1, FieldKind.Turret));
            s.Stick(turret, 4);
            s.Run(0.1);
            s.World.All.Clear();
            s.Run(0.1);
            Assert.AreEqual(0, s.Sim.Splinters(0, turret));
            Assert.AreEqual(0, s.Sim.Splinters(0, 1));
        }

        /// <summary>Duvarın dibindeki rakip varken bağ sura gitmez; kıymık da sura sıçramaz.</summary>
        [Test]
        public void LivingTargetsComeBeforeStructures()
        {
            var s = new Scene(Drain, (0, 6));
            s.World.All.Add(new FieldCreature(-50, 0, 3, 0.5, 1, FieldKind.Structure));
            Assert.AreEqual(1, s.Field.Aimed(0, Drain.Range, 0, 3));
            s.World.All.Add(new FieldCreature(~7, 2, 2, 0.5));
            s.Stick(~7, 4);
            s.Run(0.1);
            s.World.All.RemoveAt(1);
            s.Run(0.1);
            Assert.AreEqual(0, s.Sim.Splinters(0, -50));
            Assert.AreEqual(4, s.Sim.Splinters(0, 1));
        }

        [Test]
        public void CreaturesGiveHalfTheHealth()
        {
            var s = new Scene(Drain, (0, 30));
            s.World.All.Add(new FieldCreature(~3, 0, 4, 0.5));
            s.Hurt(0, 60);
            s.Stick(~3, 8);
            s.Press(1);
            s.Run(4);
            Assert.AreEqual(36, s.Hits.Sum(h => h.Damage), 1e-6);
            Assert.AreEqual(40 + 12.6, s.Knight.Health, 1e-6);
            Assert.AreEqual(0, s.Sim.Splinters(0, ~3));
        }

        [Test]
        public void TheDyingCannotDrainBack()
        {
            var s = new Scene(Drain, (0, 5));
            s.Equip(1, Drain);
            s.Stick(1, 8);
            s.Stick(0, 8, owner: 1);
            s.Hurt(0, 80, by: 1);
            s.Hurt(1, 80, by: 0);
            s.Press(1);
            s.Press(1, by: 1, aim: 180);
            s.Run(4);
            Assert.AreEqual(s.Knight.IsAlive, s.Sim.Fighters[1].IsAlive); // eşit durumda numara üstünlük vermez
            Assert.AreEqual(s.Knight.Health, s.Sim.Fighters[1].Health, 1e-9);
        }

        // ---- ustalıklar

        [Test]
        public void FeastLastsUntilTheSplintersAreEaten()
        {
            var s = new Scene(Feast, (0, 5));
            s.Hurt(0, 60);
            s.Stick(1, 8);
            double mana = s.Knight.Mana;
            s.Press(1);
            s.Run(0.6 + 7.8);
            Assert.AreEqual(1, s.Knight.Bonds.Count);
            s.Run(0.6);
            Assert.AreEqual(0, s.Knight.Bonds.Count);
            Assert.AreEqual(32, s.Sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(40 + 38.4, s.Knight.Health, 1);
            Assert.AreEqual(mana - 72, s.Knight.Mana, 0.5);
            Assert.Greater(s.Sim.CooldownLeft(0, 1), 11);
        }

        [Test]
        public void FeastStopsWhenPressedAgain()
        {
            var s = new Scene(Feast, (0, 5));
            s.Stick(1, 8);
            s.Press(1);
            s.Run(2);
            s.Press(1);
            s.Run(0.2);
            Assert.AreEqual(0, s.Knight.Bonds.Count);
            Assert.AreEqual(7, s.Sim.Splinters(0, 1));
        }

        [Test]
        public void RipTearsEverySplinterAtOnce()
        {
            var s = new Scene(Rip, (0, 5));
            s.Hurt(0, 60);
            s.Stick(1, 8);
            s.Press(1);
            s.Run(1);
            Assert.AreEqual(60, s.Sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(56, s.Knight.Health, 1e-6);
            Assert.IsTrue(s.Sim.Splinters(0, 1) == 0 && s.Knight.Bonds.Count == 0);
        }

        // ---- Dağılış

        [Test]
        public void GlideIsUntouchableAndLeavesTwoSplinters()
        {
            var s = new Scene(Drain, (0, 1));
            s.Sim.Submit(new CombatCommand(s.Sim.Tick, 1, CombatAction.BlockDown, 180));
            s.Press(2);
            s.Before = i => { if (i == 20 || i == 30 || i == 40) s.Hurt(0, 10); };
            s.Run(0.9);
            Assert.AreEqual(100, s.Knight.Health, 0.01);
            Assert.AreEqual(2, s.Sim.Splinters(0, 1)); // bloklanmaz
            Assert.AreEqual(100, s.Sim.Fighters[1].Health, 1e-9);
            Assert.AreEqual(FighterPhase.Recovery, s.Knight.Phase);
            s.Before = null;
            s.Hurt(0, 10);
            s.Run(0.05);
            Assert.AreEqual(90, s.Knight.Health, 0.01); // toplanırken vurulur
        }

        // ---- Kemik Kafes

        [Test]
        public void CageHurtsEachSecondAndClosesOnTheSplinters()
        {
            var s = new Scene(Drain, (0, 3), (0, 8));
            s.Press(3);
            s.Run(0.8 + 5.5);
            Assert.AreEqual(100 - 5 * 4, s.Sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(5, s.Sim.Splinters(0, 1));
            Assert.AreEqual(1.1, s.Knight.Stats.MoveSpeed, 1e-9);
            s.Run(1);
            Assert.AreEqual(100 - 6 * 4 - 6 * 3, s.Sim.Fighters[1].Health, 1e-6);
            Assert.AreEqual(100, s.Sim.Fighters[2].Health, 1e-9); // dışarıdaki etkilenmez
            Assert.IsFalse(s.Knight.HasCage(s.Sim.Tick));
            s.Run(1);
            Assert.AreEqual(1, s.Knight.Stats.MoveSpeed, 1e-9);
        }

        [Test]
        public void CrossingTheRibsHurtsEvenInADash()
        {
            var s = new Scene(Drain, (0, 5.5));
            s.Press(3);
            s.Before = i => { if (i == 60) s.Sim.Submit(new CombatCommand(s.Sim.Tick, 1, CombatAction.Dodge, 0)); if (i == 63) s.Sim.Place(1, 0, 6.5, 0); };
            s.Run(1.1);
            Fighter foe = s.Sim.Fighters[1];
            Assert.AreEqual(FighterPhase.Dodge, foe.Phase);
            Assert.AreEqual(92, foe.Health, 1e-6);
            Assert.AreEqual(2, s.Sim.Splinters(0, 1));
            Assert.AreEqual(0.7, foe.Stats.MoveSpeed, 1e-9);
            s.Before = null;
            s.Run(1.1);
            Assert.IsTrue(foe.Health == 92 && foe.Stats.MoveSpeed == 1);
        }

        [Test]
        public void InsideTheCageTheBondTakesThree()
        {
            var s = new Scene(Drain, (0, 3), (3, 0), (-3, 0), (0, -4));
            s.Hurt(0, 80);
            s.Press(3);
            s.Run(1.5);
            for (int i = 1; i < 5; i++) s.Stick(i, 8);
            double health = s.Knight.Health, foe = s.Sim.Fighters[4].Health;
            s.Press(1);
            s.Run(1);
            Assert.AreEqual(3, s.Knight.Bonds.Count);
            s.Run(2.9);
            Assert.AreEqual(health + 25.2 * 2, s.Knight.Health, 1e-6); // asıl tam, iki ek yarım
            Assert.AreEqual(8, s.Sim.Splinters(0, 4)); // dördüncüye bağlanmadı
            Assert.Less(s.Sim.Fighters[4].Health, foe);
        }

        [Test]
        public void CageFallsWithItsOwner()
        {
            var s = new Scene(Drain, (0, 3));
            s.Press(3);
            s.Run(1);
            s.Hurt(0, 500);
            s.Run(0.1);
            double health = s.Sim.Fighters[1].Health;
            s.Sim.Revive(0);
            s.Run(3);
            Assert.AreEqual(health, s.Sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void GuestSeesBondsAndCage()
        {
            var s = new Scene(Drain, (0, 3));
            s.Press(3);
            s.Run(1.5);
            s.Press(1);
            s.Run(1);
            var state = new FighterState();
            s.Sim.Capture(0, state);
            var other = new Scene(Drain, (0, 3));
            other.Sim.IsMirror = true;
            other.Sim.Restore(0, state, 100, false);
            Assert.IsTrue(other.Knight.Bonds.Single() == 1 && other.Knight.Cage == Cage && other.Knight.CageEnd == s.Knight.CageEnd + 100 && other.Knight.CageRadius == 6);
            other.Sim.MirrorSplinters(0, ~4, 3);
            Assert.AreEqual(3, other.Sim.Splinters(0, ~4));
        }
    }
}
