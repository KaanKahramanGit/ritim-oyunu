using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;

namespace RitimOyunu.Game.Skill.Tests
{
    /// <summary>Araf'ın ultisi kötü etkileri siler, ama içinde durulan alan etkisini geri bırakır. Kendi sayılarıyla.</summary>
    [TestFixture]
    public sealed class ArafTests
    {
        private static readonly HeroKit Araf = new HeroSettings().KitOf(9), Knight = new HeroSettings().KitOf(10), Guardian = new HeroSettings().KitOf(1);
        private static readonly AbilitySettings Judgement = Araf.Abilities[3], Fallen = Araf.Masteries[0], Rebel = Araf.Masteries[1];
        private static AbilitySettings Ultimate(int i) => i == 0 ? Judgement : i == 1 ? Fallen : Rebel;

        private sealed class World : IFieldWorld
        {
            public bool IsSolid(int owner, double x, double z) => false;
            public IReadOnlyList<FieldCreature> Creatures { get; } = new List<FieldCreature>();
        }

        private CombatSim _sim;
        private BoneField _bones;

        /// <summary>0: Araf, ultisi tek tuşunda. 1: 3 metre ötede Ölüm Şövalyesi.</summary>
        private void Meet(AbilitySettings ultimate)
        {
            _sim = new CombatSim(new CombatSettings());
            _bones = new BoneField(_sim, new World());
            _sim.Add(0, 0, 0);
            _sim.Add(0, 3, 180);
            _sim.SetAbilities(0, new[] { new AbilitySlot(ultimate) }, Araf.Trait);
            _sim.SetAbilities(1, Knight.Abilities.Select(a => new AbilitySlot(a)).ToArray(), Knight.Trait);
        }

        private void Run(double seconds)
        {
            for (int i = 0; i < CombatSim.ToTicks(seconds); i++) { _sim.Step(); _bones.Step(); }
        }

        private void Press(int id, int slot = 0) => Assert.IsTrue(_sim.Submit(new CombatCommand(_sim.Tick, id, CombatAction.Ability, 0, slot, 0)));

        private void Afflict(double stagger = 0, double calm = 0)
        {
            _sim.Sapped(new BoneHit(1, 0, Knight.Abilities[0], 0, 0, 5));
            foreach (AbilityEffect e in new[] { new AbilityEffect { Duration = 9, MoveSpeed = 0.5 }, new AbilityEffect { Duration = 9, DamagePerSecond = 4 }, new AbilityEffect { Duration = 9, Damage = 0.7 } })
                _sim.Report(new RangedHit(new AbilitySettings { Name = "Deneme", Damage = 1, Stagger = stagger, CalmTime = calm, CanBeBlocked = false, TargetEffect = e }, 1, 1, 0, 0, 3));
            Run(0.05);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UltimateClearsEveryBadEffect(int which)
        {
            Meet(Ultimate(which));
            Afflict();
            Assert.AreEqual(4, _sim.Fighters[0].Effects.Count(e => e.Source == 1));
            Press(0);
            Run(1);
            Assert.AreEqual(0, _sim.Fighters[0].Effects.Count(e => e.Source != 0));
            Assert.AreEqual(0, _sim.Splinters(1, 0));
            Assert.GreaterOrEqual(_sim.Fighters[0].Stats.MoveSpeed, 1);
            double health = _sim.Fighters[0].Health;
            Run(2);
            Assert.AreEqual(health, _sim.Fighters[0].Health, 1e-9); // zehir de bitti
        }

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(0, 4)] // korku: uzun sendeleme
        [TestCase(2, 4)]
        public void UltimateBreaksStaggerAndFearAtOnce(int which, double calm)
        {
            Meet(Ultimate(which));
            Afflict(1, calm);
            Assert.AreEqual(FighterPhase.Staggered, _sim.Fighters[0].Phase);
            Press(0);
            _sim.Step();
            Assert.AreNotEqual(FighterPhase.Staggered, _sim.Fighters[0].Phase);
            Assert.AreEqual(0, _sim.Fighters[0].Effects.Count(e => e.Source != 0));
            Assert.Greater(_sim.CooldownLeft(0, 0), 39); // bedelsiz değil
        }

        [Test]
        public void OtherUltimatesDoNotBreakStagger()
        {
            Meet(Guardian.Abilities[3]);
            Afflict(1);
            Press(0);
            _sim.Step();
            Assert.AreEqual(FighterPhase.Staggered, _sim.Fighters[0].Phase);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void TheAreaStoodInTakesHoldAgain(int which)
        {
            Meet(Ultimate(which));
            Press(1, 3);
            Run(3.2); // kafes ayakta
            Assert.Greater(_sim.Splinters(1, 0), 1);
            Press(0);
            int least = 99;
            for (int i = 0; i < 60; i++) { Run(1.0 / 60); least = System.Math.Min(least, _sim.Splinters(1, 0)); }
            Assert.AreEqual(0, least); // anlık kurtuldu
            Run(1);
            Assert.Greater(_sim.Splinters(1, 0), 0); // içeride durdukça geri gelir
        }

        [Test]
        public void SlowingGroundSlowsAgainOnItsNextBeat()
        {
            Meet(Rebel);
            var ground = new AbilitySettings { Name = "Çark", Shape = AbilityShape.Ground, Damage = 1, CanBeBlocked = false, TargetEffect = new AbilityEffect { Duration = 1.2, MoveSpeed = 0.5 } };
            bool fast = false;
            for (int i = 0; i < 150; i++)
            {
                if (i % 30 == 0) _sim.Report(new RangedHit(ground, 1, 1, 0, 0, 3)); // haritanın yerdeki alanı
                if (i == 35) Press(0);
                _sim.Step();
                if (i > 35 && _sim.Fighters[0].Stats.MoveSpeed > 1) fast = true;
            }
            Assert.IsTrue(fast);
            Assert.Less(_sim.Fighters[0].Stats.MoveSpeed, 0.6);
        }
    }
}
