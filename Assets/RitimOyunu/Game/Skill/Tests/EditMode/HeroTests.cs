using System;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;

namespace RitimOyunu.Game.Skill.Tests
{
    /// <summary>Seviyeler, pasifler, yetenek tuşları ve ulti dereceleri.</summary>
    [TestFixture]
    public sealed class HeroTests
    {
        private const int Warrior = 0, Archer = 3, Mage = 4;
        private static readonly HeroSettings Settings = new HeroSettings();
        private static readonly SkillSettings Skills = new SkillSettings();
        private static readonly SkillTree Tree = new SkillTree(Skills);

        private static void Do(HeroSim sim, HeroAction action, int value = 0, int player = 0)
        {
            Assert.IsTrue(sim.Submit(new HeroCommand(sim.Tick, player, action, value)));
            sim.Step();
        }

        private static HeroSim Hero(int classIndex, int level)
        {
            var sim = new HeroSim(Settings);
            sim.AddPlayer(classIndex);
            if (level > 1) Do(sim, HeroAction.GainLevels, level - 1);
            Assert.AreEqual(level, sim.Level(0));
            return sim;
        }

        private static SkillTotals Totals(HeroSim sim, params string[] nodes)
        {
            var build = new SkillBuild(Tree, new SkillSettings { StartPoints = 200 }, sim.Kit(0).Class);
            foreach (string name in nodes) Assert.IsTrue(build.Take(Tree.Nodes.First(n => n.Name == name).Id));
            return build.Totals.With(sim.Passive(0), Skills);
        }

        [Test]
        public void EveryClassHasPassiveThreeSkillsAndUltimate()
        {
            Assert.AreEqual(11, Settings.Kits.Select(k => k.Class).Distinct().Count());
            Assert.AreEqual(44, Settings.Kits.SelectMany(k => k.Abilities).Select(a => a.Name).Distinct().Count());
            foreach (HeroKit kit in Settings.Kits)
            {
                Assert.IsTrue(kit.PassiveName.Length > 0 && kit.PassivePerLevel.All(p => p.Value > 0));
                AbilitySettings ultimate = kit.Abilities[HeroSettings.Ultimate];
                foreach (AbilitySettings a in kit.Abilities)
                {
                    Assert.IsTrue(a.Description.Length > 0 && a.Cooldown > 0);
                    Assert.AreEqual(kit.Trait.Kind == TraitKind.BloodDebt, a.ManaCost == 0, a.Name); // canla ödeyen mana harcamaz
                    if (kit.Trait.Kind != TraitKind.Bones) Assert.AreEqual(a.ManaCost == 0, a.HealthCost + a.HealthShare > 0, a.Name); // Ölüm Şövalyesi ikisini birden öder
                    Assert.LessOrEqual(a.ManaCost, 100); // başlangıç manasıyla kullanılabilir
                    // Vuran her yeteneğin hazırlığı görülür; kısa hazırlık yalnız kaçışlarındır
                    bool harms = a.Damage > 0 || a.Bond.Kind != BondKind.None || a.Cage.Time > 0;
                    bool light = kit.Class == 9 && (a.Name == "Işık Halkası" || a.Name == "Kanat Hamlesi"); // onaylanan istisna: düşük hasarlı savunma ve kaçış
                    if (light) Assert.LessOrEqual(a.Damage, 10, a.Name);
                    else if (harms) Assert.GreaterOrEqual(a.Windup, 0.5, a.Name);
                    if (harms && a.Shape == AbilityShape.Ground) Assert.GreaterOrEqual(a.Delay, 0.5, a.Name);
                    Assert.IsTrue(harms || a.Heals || a.Dash != 0 || a.SelfEffect.Duration > 0 || a.Turret == TurretUse.Place || a.Shield > 0 || a.Summon.Kind != SummonKind.None);
                    if (a != ultimate) Assert.IsTrue(ultimate.Cooldown > a.Cooldown && (ultimate.ManaCost > a.ManaCost || ultimate.HealthShare > 0));
                }
            }
        }

        [Test]
        public void TransformedBodiesBringTheirOwnSkills()
        {
            HeroSim sim = Hero(9, 10);
            AbilitySlot[] slots = sim.Slots(0, Totals(sim));
            HeroForm[] forms = sim.Kit(0).Forms;
            Assert.IsTrue(forms.Length == 2 && forms.All(f => f.Abilities.Length == 3 && f.Abilities.All(a => a.Description.Length > 0 && a.Damage > 0)));
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(slots[i].In(BodyForm.Devil).Ability == forms[0].Abilities[i] && slots[i].In(BodyForm.Angel).Ability == forms[1].Abilities[i]);
                Assert.AreEqual(slots[i].Power, slots[i].In(BodyForm.Devil).Power, 1e-9);
            }
            Assert.IsTrue(slots[3].In(BodyForm.Devil).Ability == slots[3].Ability);
        }

        [Test]
        public void GuestsShareASectorButKeepTheirAttributes()
        {
            foreach (GuestClass g in Skills.Guests)
            {
                Assert.AreEqual(30, g.Strength + g.Dexterity + g.Intelligence);
                var build = new SkillBuild(Tree, Skills, g.Class);
                Assert.IsTrue(build.Sector == Skills.SectorOf(g.Host) && build.Totals.Style == g.Style);
                Assert.AreEqual(g.Intelligence, build.Totals[SkillStat.Intelligence], 1e-9);
            }
        }

        [Test]
        public void SkillsOpenEveryTwoLevelsAndUltimateAtTen()
        {
            for (int level = 1; level <= 12; level++)
            {
                HeroSim sim = Hero(Warrior, level);
                bool[] open = sim.Slots(0, Totals(sim)).Select(s => s.Open).ToArray();
                Assert.AreEqual(level >= 2, open[0]);
                Assert.AreEqual(level >= 4, open[1]);
                Assert.AreEqual(level >= 6, open[2]);
                Assert.AreEqual(level >= 10, open[3]);
            }
        }

        [Test]
        public void UltimateGetsOnePointEveryLevelAfterItOpens()
        {
            HeroSim sim = Hero(Warrior, 9);
            Assert.AreEqual(0, sim.UltimateRank(0));
            Do(sim, HeroAction.RankUltimate);
            Do(sim, HeroAction.GainLevels, 1);
            Assert.AreEqual(1, sim.UltimateRank(0));
            Assert.AreEqual(0, sim.UltimatePoints(0));
            Do(sim, HeroAction.GainLevels, 1);
            Assert.AreEqual(1, sim.UltimatePoints(0));
            Do(sim, HeroAction.RankUltimate);
            Do(sim, HeroAction.RankUltimate);
            Assert.AreEqual(2, sim.UltimateRank(0));
            Do(sim, HeroAction.GainLevels, 1000);
            Assert.AreEqual(15, sim.Level(0));
            Assert.AreEqual(4, sim.UltimatePoints(0));
            for (int i = 0; i < 9; i++) Do(sim, HeroAction.RankUltimate);
            Assert.AreEqual(6, sim.UltimateRank(0));
            Assert.AreEqual(6, sim.MaxUltimateRank);
            Do(sim, HeroAction.GainLevels, 1);
            Assert.AreEqual(0, sim.Changed.Count);
        }

        [Test]
        public void LastLevelLetsOneSkillBeMasteredInTwoWays()
        {
            HeroSim sim = Hero(Warrior, 14);
            Do(sim, HeroAction.ChooseMastery, 0);
            Assert.AreEqual(-1, sim.Mastery(0));
            Do(sim, HeroAction.GainLevels, 1);
            Assert.IsTrue(sim.CanChooseMastery(0) && sim.Ability(0, 2) == sim.Kit(0).Abilities[2]);
            foreach (int option in new[] { 0, 1 })
            {
                Do(sim, HeroAction.ChooseMastery, option);
                AbilitySettings a = sim.Slots(0, Totals(sim))[2].Ability;
                Assert.IsTrue(a == sim.Kit(0).Masteries[option] && a.Channel);
                Assert.IsTrue(option == 0 ? a.HealthPerSecond > 0 : a.ManaPerSecond > 0);
            }
            Do(sim, HeroAction.ChooseMastery, 2);
            Assert.AreEqual(1, sim.Mastery(0));
            Do(sim, HeroAction.NewRun);
            Assert.AreEqual(-1, sim.Mastery(0));
            foreach (HeroKit kit in Settings.Kits)
            {
                Assert.IsTrue(kit.MasterySlot < HeroSettings.Ultimate || kit.Trait.Kind == TraitKind.Scales); // yalnız Araf'ın ultisi ustalaşır
                foreach (AbilitySettings a in kit.Masteries)
                {
                    Assert.IsTrue(a.Name.Length > 0 && a.Description.Length > 0 && a.Cooldown > 0);
                    if (a.Damage > 0) Assert.GreaterOrEqual(a.Windup, 0.5, a.Name);
                    if (a.Channel) Assert.IsTrue(a.ManaPerSecond + a.HealthPerSecond > 0 || a.Pulse && a.ManaCost > 0); // sınırsız ama bedelsiz değil
                }
            }
        }

        [Test]
        public void PassiveWorksFromFirstLevelAndGrows()
        {
            HeroSim sim = Hero(Archer, 1);
            double one = Totals(sim)[SkillStat.AttackSpeed];
            Do(sim, HeroAction.GainLevels, 9);
            double ten = Totals(sim)[SkillStat.AttackSpeed];
            Assert.AreEqual(1.8 + 1.75, one, 1e-9);
            Assert.AreEqual(1.8 + 17.5, ten, 1e-9);
            Assert.AreEqual(1 + ten / 100, Totals(sim).ForFighter().AttackRate, 1e-9);
        }

        [Test]
        public void PassiveAndTreeShareTheLimit()
        {
            HeroSim sim = Hero(Archer, 15);
            SkillTotals t = Totals(sim, "Çevik Eller", "Rüzgârın Oğlu", "Bıçak Fırtınası");
            Assert.AreEqual(Skills.Rule(SkillStat.AttackSpeed).Max, t[SkillStat.AttackSpeed], 1e-9);
        }

        [Test]
        public void TreeStrengthensSkills()
        {
            HeroSim sim = Hero(Mage, 10);
            AbilitySlot[] plain = sim.Slots(0, Totals(sim)), strong = sim.Slots(0, Totals(sim, "Büyü Bilgisi", "Büyü Seli", "Zaman Bükümü"));
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(strong[i].Power > plain[i].Power);
                Assert.IsTrue(strong[i].Recharge > 1.2);
            }
            Assert.IsTrue(strong[3].Power / plain[3].Power > strong[0].Power / plain[0].Power); // ulti gücü yalnız ultiye
            foreach (ClassSkills c in Skills.Classes) // her karakter kendi diliminde bulur
                foreach (SkillStat stat in new[] { SkillStat.SkillPower, SkillStat.UltimatePower })
                    Assert.IsTrue(Tree.Nodes.Any(n => n.Sector == Skills.SectorOf(c.Class) && n.Kind == SkillNodeKind.Notable && n.Effects.Any(e => e.Stat == stat)));
        }

        [Test]
        public void LevelsAndRanksRaisePower()
        {
            HeroSim sim = Hero(Warrior, 2);
            Assert.AreEqual(1, sim.Slots(0, Totals(sim))[0].Power, 1e-9);
            Do(sim, HeroAction.GainLevels, 10);
            Assert.AreEqual(1.175, sim.Slots(0, Totals(sim))[0].Power, 1e-9);
            double before = sim.Slots(0, Totals(sim))[3].Power;
            Do(sim, HeroAction.RankUltimate);
            Assert.AreEqual(before + 0.12, sim.Slots(0, Totals(sim))[3].Power, 1e-9);
        }

        [Test]
        public void LevelBelongsToPlayerRankToClassAndNewRunResets()
        {
            HeroSim sim = Hero(Warrior, 11);
            sim.AddPlayer(Mage);
            Do(sim, HeroAction.RankUltimate);
            Do(sim, HeroAction.SelectClass, Mage);
            Assert.AreEqual(11, sim.Level(0));
            Assert.AreEqual(1, sim.UltimateRank(0));
            Assert.AreEqual(1, sim.Level(1));
            Do(sim, HeroAction.SelectClass, Warrior);
            Assert.AreEqual(2, sim.UltimateRank(0));
            Do(sim, HeroAction.SelectClass, 99);
            Assert.AreEqual(0, sim.Changed.Count);
            Do(sim, HeroAction.NewRun);
            Assert.AreEqual(1, sim.Level(0));
            Do(sim, HeroAction.GainLevels, 10);
            Assert.AreEqual(1, sim.UltimateRank(0));
            Assert.IsFalse(sim.Submit(new HeroCommand(sim.Tick + 1, 0, HeroAction.NewRun)));
            Assert.IsFalse(sim.Submit(new HeroCommand(sim.Tick, 5, HeroAction.NewRun)));
        }

        [Test]
        public void XpFillsLevelsAndEachAsksForMore()
        {
            HeroSim sim = Hero(Warrior, 1);
            Assert.AreEqual(20, sim.XpToNext(0));
            Do(sim, HeroAction.GainXp, 19);
            Assert.IsTrue(sim.Level(0) == 1 && sim.Xp(0) == 19 && sim.Changed.Count == 0);
            Do(sim, HeroAction.GainXp, 3);
            Assert.IsTrue(sim.Level(0) == 2 && sim.Xp(0) == 2 && sim.Changed.Count == 1);
            Assert.AreEqual(30, sim.XpToNext(0));
            Do(sim, HeroAction.GainXp, 28 + 40 + 5); // iki seviye birden
            Assert.IsTrue(sim.Level(0) == 4 && sim.Xp(0) == 5);
            Do(sim, HeroAction.GainXp, 0); Do(sim, HeroAction.GainXp, -50);
            Assert.AreEqual(5, sim.Xp(0));
            Do(sim, HeroAction.SelectClass, Mage); // tecrübe de oyuncunundur
            Assert.AreEqual(5, sim.Xp(0));
            Do(sim, HeroAction.GainXp, int.MaxValue);
            Assert.IsTrue(sim.Level(0) == 15 && sim.Xp(0) == 0 && sim.XpToNext(0) == 0);
            Do(sim, HeroAction.GainXp, 50);
            Assert.AreEqual(0, sim.Changed.Count);
            Do(sim, HeroAction.NewRun);
            Assert.IsTrue(sim.Level(0) == 1 && sim.Xp(0) == 0);
            Do(sim, HeroAction.GainXp, 1190); // başından sonuna kadar gereken
            Assert.AreEqual(15, sim.Level(0));
        }

        [Test]
        public void GuestTakesLevelFromTheRoomOwner()
        {
            HeroSim sim = Hero(Warrior, 3);
            Assert.IsFalse(sim.Mirror(0, 3, 12));
            Assert.AreEqual(12, sim.Xp(0));
            Assert.IsTrue(sim.Mirror(0, 5, 1));
            Assert.AreEqual(5, sim.Level(0));
            sim.Mirror(0, 900, 0);
            Assert.AreEqual(15, sim.Level(0));
        }

        [Test]
        public void EveryLevelAddsHealth()
        {
            foreach (HeroKit kit in Settings.Kits)
            {
                Assert.AreEqual(0, Hero(kit.Class, 1).LevelHealth(0), 0); Assert.AreEqual(0, Hero(kit.Class, 1).LevelMana(0), 0);
                Assert.AreEqual(10, Hero(kit.Class, 2).LevelHealth(0), 1e-9); Assert.AreEqual(5, Hero(kit.Class, 2).LevelMana(0), 1e-9);
                Assert.AreEqual(140, Hero(kit.Class, 15).LevelHealth(0), 1e-9); Assert.AreEqual(70, Hero(kit.Class, 15).LevelMana(0), 1e-9);
            }
            HeroSim sim = Hero(Warrior, 6);
            Do(sim, HeroAction.SelectClass, Mage); // seviye oyuncunundur
            Assert.AreEqual(50, sim.LevelHealth(0), 1e-9); Assert.AreEqual(25, sim.LevelMana(0), 1e-9);
            Do(sim, HeroAction.NewRun);
            Assert.AreEqual(0, sim.LevelHealth(0), 0); Assert.AreEqual(0, sim.LevelMana(0), 0);
        }

        [Test]
        public void EveryAbilityRunsInCombat()
        {
            foreach (HeroKit kit in Settings.Kits)
                for (int slot = 0; slot < HeroSettings.AbilityCount; slot++)
                {
                    HeroSim hero = Hero(kit.Class, 10);
                    SkillTotals totals = Totals(hero);
                    var combat = new CombatSim(new CombatSettings());
                    combat.Add(0, 0, 0, SkillRules.IsCaster(totals.Style) || totals.Style == AttackStyle.Projectile);
                    combat.Add(0, 1.2, 180);
                    combat.SetStats(0, totals.ForFighter());
                    combat.Revive(0);
                    combat.SetAbilities(0, hero.Slots(0, totals), kit.Trait);
                    double mana = combat.Fighters[0].Mana, health = combat.Fighters[0].Health;
                    combat.Submit(new CombatCommand(combat.Tick, 0, CombatAction.Ability, 0, slot, 5));
                    int cast = 0;
                    for (int i = 0; i < 300 && (i == 0 || combat.Fighters[0].Phase != FighterPhase.Free); i++)
                    {
                        combat.Step();
                        cast += combat.Events.Count(e => e.Kind == CombatEventKind.AbilityCast);
                    }
                    AbilitySettings a = kit.Abilities[slot];
                    Assert.AreEqual(1, cast);
                    Assert.IsTrue(a.ManaCost > 0 ? combat.Fighters[0].Mana < mana : combat.Fighters[0].Health < health);
                    if (a.StrikesNearby && a.Damage > 0) Assert.IsTrue(combat.Fighters[1].Health < 100);
                    if (a.SelfEffect.Duration > 0 && a.Cage.Time <= 0) Assert.AreEqual(1, combat.Fighters[0].Effects.Count);
                }
        }
    }
}
