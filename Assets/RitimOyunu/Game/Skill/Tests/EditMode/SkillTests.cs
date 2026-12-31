using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Skill.Sim;

namespace RitimOyunu.Game.Skill.Tests
{
    [TestFixture]
    public sealed class SkillTests
    {
        private const int Warrior = 0, Guardian = 1, Assassin = 2, Archer = 3, Mage = 4, Drummer = 5, Alchemist = 6;

        private static readonly SkillSettings Settings = new SkillSettings();
        private static readonly SkillTree Tree = new SkillTree(Settings);

        private static SkillBuild Build(int classIndex, int points)
        {
            var build = new SkillBuild(Tree, new SkillSettings { StartPoints = points }, classIndex);
            Assert.AreEqual(points, build.Free);
            return build;
        }

        private static int Find(string name) => Tree.Nodes.First(n => n.Name == name).Id;
        private static int Cost(SkillBuild build, int node) => build.PathTo(node).Count;

        // ---- ağacın biçimi

        [Test]
        public void EveryClassReachesEveryNodeWithoutForeignStarts()
        {
            foreach (ClassSkills c in Settings.Classes)
            {
                SkillBuild build = Build(c.Class, 0);
                foreach (SkillNode node in Tree.Nodes)
                    Assert.AreEqual(node.Kind == SkillNodeKind.Start, Cost(build, node.Id) == 0);
            }
        }

        [Test]
        public void NeighbourOpensAfterTenPoints()
        {
            int count = Tree.SectorCount;
            foreach (ClassSkills c in Settings.Classes)
            {
                SkillBuild build = Build(c.Class, 0);
                int s = build.Sector;
                bool Own(SkillNode n) => n.Sector == s && n.Kind != SkillNodeKind.Gate;
                int gates = Tree.Nodes.Count(n => n.Kind == SkillNodeKind.Gate && Cost(build, n.Id) == SkillTree.GateDepth);
                Assert.AreEqual(2, gates); // sağa ve sola
                int[] near = Tree.Nodes.Where(n => n.Kind != SkillNodeKind.Start && n.Kind != SkillNodeKind.Gate &&
                    (n.Sector == (s + 1) % count || n.Sector == (s + count - 1) % count)).Select(n => Cost(build, n.Id)).ToArray();
                Assert.AreEqual(SkillTree.GateDepth + 1, near.Min());
                Assert.GreaterOrEqual(Tree.Nodes.Count(Own), 60);
            }
        }

        [Test]
        public void EachClassStartsSomewhereElse()
        {
            Assert.AreEqual(8, Settings.Classes.Select(c => c.Class).Distinct().Count());
            Assert.AreEqual(8, Enumerable.Range(0, 8).Select(Tree.StartOf).Distinct().Count());
        }

        [Test]
        public void BigNodesGiveMuchAndTakeSomething()
        {
            SkillNode[] big = Tree.Nodes.Where(n => n.Kind == SkillNodeKind.Keystone).ToArray();
            Assert.AreEqual(32, big.Length);
            Assert.AreEqual(32, big.Select(n => n.Name).Distinct().Count());
            foreach (SkillNode node in big)
            {
                Assert.IsTrue(node.Effects.Any(e => e.Value < 0));
                Assert.IsFalse(node.Effects.Any(e => e.Stat == SkillStat.MaxHealth && e.Value < 0)); // bedel can olmaz
                SkillAmount first = node.Effects[0];
                Assert.GreaterOrEqual(first.Value, Settings.Rule(first.Stat).Notable * 2.5, node.Name);
                Assert.GreaterOrEqual(Settings.Classes.Min(c => Cost(Build(c.Class, 0), node.Id)), 13, node.Name);
            }
        }

        [Test]
        public void SmallAndMiddleNodesHaveNoDownside()
        {
            foreach (SkillNode node in Tree.Nodes.Where(n => n.Kind != SkillNodeKind.Keystone))
                Assert.IsTrue(node.Effects.All(e => e.Value > 0));
            foreach (StatRule rule in Settings.Stats) Assert.IsTrue(rule.Small < rule.Notable);
        }

        [Test]
        public void EveryStatIsSomewhereInTheTree()
        {
            foreach (SkillStat stat in Enum.GetValues(typeof(SkillStat)))
                Assert.IsTrue(Tree.Nodes.Any(n => n.Effects.Any(e => e.Stat == stat && e.Value > 0)));
            Assert.AreEqual(SkillRules.StatCount, Settings.Stats.Select(r => r.Stat).Distinct().Count());
        }

        [Test]
        public void NodesDoNotOverlapAndLinksDoNotCross()
        {
            IReadOnlyList<SkillNode> n = Tree.Nodes;
            for (int i = 0; i < n.Count; i++)
            {
                Assert.LessOrEqual(Math.Sqrt(n[i].X * n[i].X + n[i].Y * n[i].Y), SkillTree.Radius + 1e-9);
                for (int j = i + 1; j < n.Count; j++)
                    Assert.GreaterOrEqual(Distance(n[i], n[j]), 0.35, i + " " + j);
            }
            var links = n.SelectMany(a => a.Links.Where(b => b > a.Id).Select(b => (A: a, B: n[b]))).ToArray();
            for (int i = 0; i < links.Length; i++)
                for (int j = i + 1; j < links.Length; j++)
                {
                    var (p, q) = (links[i], links[j]);
                    if (p.A == q.A || p.A == q.B || p.B == q.A || p.B == q.B) continue;
                    Assert.IsFalse(Side(p.A, p.B, q.A) * Side(p.A, p.B, q.B) < 0 && Side(q.A, q.B, p.A) * Side(q.A, q.B, p.B) < 0);
                }
        }

        private static double Distance(SkillNode a, SkillNode b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        /// <summary>c, a-b doğrusunun hangi yanında? Üstündeyse 0.</summary>
        private static int Side(SkillNode a, SkillNode b, SkillNode c)
        {
            double cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            return Math.Abs(cross) < 1e-9 ? 0 : Math.Sign(cross);
        }

        // ---- puan harcama

        [Test]
        public void TakingFarNodeBuysWholePathOrNothing()
        {
            SkillBuild build = Build(Assassin, 6);
            int node = Find("Keskin Uç");
            Assert.AreEqual(7, Cost(build, node));
            Assert.IsFalse(build.Take(node));
            Assert.AreEqual(0, build.Spent);

            build = Build(Assassin, 7);
            Assert.IsTrue(build.Take(node));
            Assert.AreEqual(0, build.Free);
            Assert.IsTrue(build.Has(node));
            Assert.IsFalse(build.Take(node));
        }

        [Test]
        public void RefundKeepsTheRestConnected()
        {
            SkillBuild build = Build(Warrior, 20);
            int node = Find("Kılıç Eğitimi");
            List<int> path = build.PathTo(node);
            build.Take(node);
            Assert.IsFalse(build.Refund(path[0]));
            Assert.IsFalse(build.Refund(Tree.StartOf(build.Sector)));
            Assert.IsTrue(build.Refund(node));
            Assert.AreEqual(17, build.Free);

            // Öteki koldan da bağlanınca ilk node geri alınabilir
            build.Take(node);
            foreach (int other in Tree.Nodes[node].Links) build.Take(other);
            int second = Tree.Nodes[Tree.StartOf(build.Sector)].Links.First(l => l != path[0]);
            build.Take(second);
            foreach (int next in Tree.Nodes[second].Links) build.Take(next);
            Assert.IsTrue(build.CanRefund(path[0]));
        }

        [Test]
        public void RefundAllReturnsEverything()
        {
            SkillBuild build = Build(Mage, 40);
            double before = build.Totals[SkillStat.SpellDamage];
            build.Take(Find("Sınırsız Güç"));
            Assert.IsTrue(build.Totals[SkillStat.SpellDamage] > before + 40);
            build.RefundAll();
            Assert.AreEqual(40, build.Free);
            Assert.AreEqual(before, build.Totals[SkillStat.SpellDamage], 0);
        }

        // ---- nitelikler ve toplamlar

        [Test]
        public void StartingAttributesDependOnClass()
        {
            SkillTotals t = Build(Assassin, 0).Totals;
            Assert.AreEqual(20, t[SkillStat.Dexterity], 0);
            Assert.AreEqual(5, t[SkillStat.Strength], 0);
            Assert.AreEqual(5, t[SkillStat.Intelligence], 0);
            foreach (ClassSkills c in Settings.Classes) Assert.AreEqual(30, c.Strength + c.Dexterity + c.Intelligence);
        }

        [Test]
        public void AttributesGiveALittleOnTheirOwn()
        {
            SkillTotals guardian = Build(Guardian, 0).Totals, assassin = Build(Assassin, 0).Totals, mage = Build(Mage, 0).Totals;
            Assert.AreEqual(4, guardian[SkillStat.MaxHealth], 1e-9);
            Assert.AreEqual(2, assassin[SkillStat.AttackSpeed], 1e-9);
            Assert.AreEqual(20, mage[SkillStat.MaxMana], 1e-9);
        }

        [Test]
        public void TotalsStayWithinLimits()
        {
            foreach (ClassSkills c in Settings.Classes)
            {
                SkillBuild build = Build(c.Class, 2000);
                foreach (SkillNode node in Tree.Nodes) build.Take(node.Id);
                foreach (StatRule rule in Settings.Stats)
                {
                    Assert.LessOrEqual(build.Totals[rule.Stat], rule.Max);
                    Assert.GreaterOrEqual(build.Totals[rule.Stat], rule.Min);
                }
                FighterStats f = build.Totals.ForFighter();
                Assert.IsTrue(f.DamageTaken > 0 && f.PoisonTaken > 0 && f.BlockedCost > 0 && f.AttackRate > 0 && f.MoveSpeed > 0);
            }
        }

        [Test]
        public void SpeedUsesOwnKindFullyAndTheOtherByItsShare()
        {
            SkillBuild mage = Build(Mage, 60), warrior = Build(Warrior, 60);
            mage.Take(Find("Zaman Bükümü"));
            warrior.Take(Find("Bıçak Fırtınası"));
            double share = Settings.OtherStyleShare / 100;
            Assert.AreEqual(1 + (mage.Totals[SkillStat.CastSpeed] + mage.Totals[SkillStat.AttackSpeed] * share) / 100, mage.Totals.ForFighter().AttackRate, 1e-9);
            Assert.AreEqual(1 + (warrior.Totals[SkillStat.AttackSpeed] + warrior.Totals[SkillStat.CastSpeed] * share) / 100, warrior.Totals.ForFighter().AttackRate, 1e-9);
        }

        [Test]
        public void EveryGoodStatChangesSomethingForEveryClass()
        {
            // Dövüş dışındakiler haritada işler: toplama, çıkış, inşa; yetenek gücü ve beklemesi tuşlarda
            var outside = new[] { SkillStat.GatherSpeed, SkillStat.ExtractionSpeed, SkillStat.CraftSpeed, SkillStat.SkillPower, SkillStat.SkillRecharge, SkillStat.UltimatePower };
            foreach (ClassSkills c in Settings.Classes)
            {
                SkillTotals bare = Build(c.Class, 0).Totals;
                string Numbers(SkillTotals t) => string.Join(" ", typeof(FighterStats).GetFields().Select(f => f.GetValue(t.ForFighter())));
                foreach (SkillStat stat in Enum.GetValues(typeof(SkillStat)))
                {
                    if (SkillRules.IsAttribute(stat) || outside.Contains(stat)) continue;
                    SkillTotals more = bare.With(new[] { new SkillAmount(stat, 10) }, Settings);
                    Assert.IsTrue(Numbers(bare) != Numbers(more));
                }
            }
        }

        [Test]
        public void PoisonNodesMakeAnAssassinPoisonous()
        {
            SkillBuild build = Build(Assassin, 100);
            Assert.AreEqual(0, build.Totals.ForFighter().VenomShare, 0);
            build.Take(Find("Veba Ustası")); // Simyacı'nın dilimi
            Assert.GreaterOrEqual(build.Totals.ForFighter().VenomShare, 0.6);
            Assert.AreEqual(0, Build(Alchemist, 0).Totals.With(new[] { new SkillAmount(SkillStat.PoisonDamage, 50) }, Settings).ForFighter().VenomShare, 0);
        }

        [Test]
        public void SharedDamageHasACeiling()
        {
            var all = new[] { SkillStat.MeleeDamage, SkillStat.ProjectileDamage, SkillStat.SpellDamage }.Select(s => new SkillAmount(s, 500)).ToArray();
            foreach (ClassSkills c in Settings.Classes)
                Assert.AreEqual(Settings.MaxDamageBonus, Build(c.Class, 0).Totals.With(all, Settings).DamageBonus(c.Style), 1e-9);
            SkillTotals half = Build(Warrior, 0).Totals.With(new[] { new SkillAmount(SkillStat.SpellDamage, 20) }, Settings);
            Assert.AreEqual(10, half.DamageBonus(AttackStyle.Melee), 1e-9);
        }

        // ---- komutlar

        [Test]
        public void CommandsRunOnTheirTickAndClassesKeepTheirOwnTree()
        {
            var sim = new SkillSim(new SkillSettings());
            int me = sim.AddPlayer(Drummer), other = sim.AddPlayer(Drummer);
            void Do(SkillAction action, int value = 0)
            {
                Assert.IsTrue(sim.Submit(new SkillCommand(sim.Tick, me, action, value)));
                sim.Step();
            }

            Assert.IsFalse(sim.Submit(new SkillCommand(sim.Tick + 1, me, SkillAction.GrantTrialPoints)));
            Do(SkillAction.GrantTrialPoints);
            int node = Tree.Nodes[Tree.StartOf(sim.Build(me).Sector)].Links[0];
            Do(SkillAction.Take, node);
            Assert.AreEqual(1, sim.Changed.Count);
            Assert.AreEqual(9, sim.Build(me).Free);
            Assert.AreEqual(0, sim.Build(other).Points);

            Do(SkillAction.SelectClass, Archer);
            Assert.AreEqual(0, sim.Build(me).Points);
            Do(SkillAction.SelectClass, 99);
            Assert.AreEqual(0, sim.Changed.Count);
            Do(SkillAction.SelectClass, Drummer);
            Assert.IsTrue(sim.Build(me).Has(node));
            Do(SkillAction.RefundAll);
            Assert.AreEqual(10, sim.Build(me).Free);
            sim.Step();
            Assert.AreEqual(0, sim.Changed.Count);
        }

        [Test]
        public void SameSettingsGiveSameTree()
        {
            var again = new SkillTree(new SkillSettings());
            Assert.AreEqual(Tree.Nodes.Count, again.Nodes.Count);
            for (int i = 0; i < again.Nodes.Count; i++)
            {
                Assert.AreEqual(Tree.Nodes[i].Name, again.Nodes[i].Name);
                Assert.IsTrue(Tree.Nodes[i].Links.SequenceEqual(again.Nodes[i].Links));
            }
            TestContext.WriteLine($"{Tree.Nodes.Count} node, {Tree.Nodes.Sum(n => n.Links.Count) / 2} bağ; Simyacı'dan Veba Ustası {Cost(Build(Alchemist, 0), Find("Veba Ustası"))} puan");
        }
    }
}
