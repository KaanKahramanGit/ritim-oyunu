using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Saldıran yaratıklar, kampın sırası, anahtar, sandık ve tecrübe topları.</summary>
    [TestFixture]
    public sealed class CampTests
    {
        private sealed class Rig
        {
            public readonly Plain Land = new Plain();
            public readonly CreatureSettings Set = new CreatureSettings();
            public readonly CreatureSim Sim;
            public readonly CampWorld World;
            public readonly CampSim Camp;
            public readonly CampPlan Plan;
            public readonly CreatureTarget[] Players = { new CreatureTarget { LookY = 1 }, new CreatureTarget { LookY = 1, IsIgnored = true } };
            public readonly List<CampEvent> Seen = new List<CampEvent>();
            public readonly List<CreatureBlow> Blows = new List<CreatureBlow>();
            private static readonly List<VillageSpot> None = new List<VillageSpot>();

            public Rig(uint seed = 5, float size = 1)
            {
                Sim = new CreatureSim(Land, Set, seed);
                World = new CampWorld(Sim, Set, Land, new[] { new CampSite(400, 500, Family.Horned, 3) }, s => size, seed);
                Camp = World.Camps[0]; Plan = Camp.Plan;
                Put(0, 0, -6);
            }

            /// <summary>Kapıya göre: doğu, kuzey.</summary>
            public void Put(int player, float east, float north) { Players[player].X = Plan.GateX + east; Players[player].Y = Plan.GateY - north; }

            public void Run(float seconds, Action each = null)
            {
                int ticks = (int)Math.Round(seconds * 60);
                for (int i = 0; i < ticks; i++)
                {
                    each?.Invoke();
                    Sim.Step(Players, None, 12, 1);
                    World.Step(Players);
                    Blows.AddRange(Sim.Blows); Seen.AddRange(World.Events);
                    World.ClearEvents(); Sim.ClearEvents();
                }
            }

            public bool Saw(CampEventKind kind) => Seen.Exists(e => e.Kind == kind);
            public void Kill(Creature c) => Sim.Hit(c, 100000, 0, 1, 0);
            public void KillWave() { foreach (Creature c in Camp.Pack) if (c.IsAlive) Kill(c); }

            /// <summary>Kapıyı açar ve bütün dalgaları keser.</summary>
            public void ReachBoss()
            {
                Put(0, 0, -2);
                Assert.IsTrue(Camp.OpenGate(0, Players));
                Put(0, 20, 3);
                for (int i = 0; i < 60 && Camp.Stage == CampStage.Waves; i++) { Run(0.5f); KillWave(); }
                Assert.AreEqual(CampStage.Boss, Camp.Stage);
            }
        }

        private static CreatureRig Trial(Species species, float gap, bool fight = true)
        {
            var rig = new CreatureRig();
            rig.Sim.AddTrial(species, 400, 400, 1);
            rig.Sim.SetTrialsFight(fight);
            rig.Player(400 + 1 + gap, 400);
            return rig;
        }

        // ---- Saldırılar ----

        [Test]
        public void TrialCreaturesFightOnlyWhenAsked()
        {
            foreach (Species s in (Species[])Enum.GetValues(typeof(Species)))
            {
                int blows = 0;
                CreatureRig rig = Trial(s, 2, false);
                rig.Run(6, () => blows += rig.Sim.Blows.Count);
                Assert.AreEqual(0, blows + rig.Sim.Zones.Count);
                rig.Sim.SetTrialsFight(true);
                rig.Run(6, () => blows += rig.Sim.Blows.Count);
                Assert.IsTrue(blows > 0);
                rig.Sim.SetTrialsFight(false);
                blows = 0;
                rig.Run(8, () => blows += rig.Sim.Blows.Count);
                Assert.AreEqual(0, blows);
                Creature c = rig.Sim.Trials[0];
                Assert.IsTrue(Math.Abs(c.X - 400) < 2 && Math.Abs(c.Y - 400) < 2); // yerine döndü
            }
        }

        /// <summary>Her saldırının uyarısı görülür: darbeden önce yerde en az 0,4 saniye durur ve hedefin altında açılır.</summary>
        [Test]
        public void EveryAttackShowsItsPlaceBeforeItHits()
        {
            var set = new CreatureSettings();
            Assert.AreEqual(12, set.Arms.Length);
            foreach (CreatureArms arms in set.Arms)
            {
                Assert.GreaterOrEqual(arms.Attacks.Length, 2); // düz vuruş ve en az bir yetenek
                Assert.IsFalse(arms.Attacks[0].IsSkill);
                foreach (CreatureAttack a in arms.Attacks)
                {
                    Assert.IsTrue(a.Name.Length > 0 && a.Damage > 0 && a.Cooldown > a.Windup);
                    Assert.GreaterOrEqual(a.Windup, a.IsSkill ? 0.7f : 0.45f);
                }
            }
        }

        /// <summary>Uyarı görününce yana yürümek yetmese bile koşmak ya da dash (0,25 sn'de 7,8 birim) boss'un her yeteneğinden kurtarır.</summary>
        [Test]
        public void BossSkillsCanBeEscapedByRunning()
        {
            CreatureAttack[] attacks = new CreatureSettings().Arms[(int)Species.GreatHorn].Attacks;
            foreach (CreatureAttack a in attacks.Where(a => a.IsSkill))
                Assert.LessOrEqual((a.Shape == AttackShape.Slam ? a.Radius * 0.5f : a.Radius) + 0.6f, (a.Windup - 0.3f) * 14.3f); // 0,3 sn tepki
        }

        /// <summary>Saldıran yaratık oyuncu uzaktayken yakındaki tarete vurur; saldırmayan onu hiç görmez.</summary>
        [Test]
        public void OnlyFightingCreaturesSeeTurrets()
        {
            foreach (bool fight in new[] { true, false })
            {
                var sim = new CreatureSim(new Plain(), new CreatureSettings(), 7);
                sim.AddTrial(Species.Carved, 400, 400, 1);
                sim.SetTrialsFight(fight);
                var targets = new[] { new CreatureTarget { X = 440, Y = 400, LookY = 1, IsIgnored = true }, new CreatureTarget { X = 402, Y = 400, LookY = 1, IsIgnored = true, IsTurret = true }, new CreatureTarget { X = 401, Y = 400, IsIgnored = true } };
                var blows = new List<CreatureBlow>();
                for (int i = 0; i < 360; i++) { sim.Step(targets, new List<VillageSpot>(), 12, 1); blows.AddRange(sim.Blows); sim.ClearEvents(); }
                Assert.AreEqual(fight, blows.Count > 0);
                Assert.IsTrue(blows.TrueForAll(b => b.Target == 1)); // boş yuva hedef olmaz
            }
        }

        [Test]
        public void SteppingOutOfTheZoneAvoidsTheHit()
        {
            foreach (bool escapes in new[] { false, true })
            {
                CreatureRig rig = Trial(Species.Carved, 1);
                int blows = 0;
                Assert.IsTrue(rig.Until(() => rig.Sim.Zones.Count > 0, 5) >= 0);
                DangerZone z = rig.Sim.Zones[0];
                Assert.IsTrue(z.HitTick > rig.Sim.Tick);
                if (escapes) rig.Player(z.X + z.Radius + 2, z.Y);
                while (rig.Sim.Tick < z.HitTick) rig.Run(1 / 60f, () => { });
                blows += rig.Sim.Blows.Count;
                Assert.AreEqual(escapes ? 0 : 1, blows);
            }
        }

        [Test]
        public void ChargeGoesStraightAndHitsOnce()
        {
            CreatureRig rig = Trial(Species.Rammer, 10);
            var blows = new List<CreatureBlow>();
            Assert.IsTrue(rig.Until(() => rig.Sim.Zones.Any(z => z.Shape == AttackShape.Charge), 5) >= 0);
            rig.Run(1.8f, () => blows.AddRange(rig.Sim.Blows));
            Assert.AreEqual(1, blows.Count(b => b.Attack.Shape == AttackShape.Charge));

            rig = Trial(Species.Rammer, 10); blows.Clear();
            rig.Until(() => rig.Sim.Zones.Any(z => z.Shape == AttackShape.Charge), 5);
            rig.Player(411, 408); // yana kaçtı
            rig.Run(1.8f, () => blows.AddRange(rig.Sim.Blows));
            Assert.AreEqual(0, blows.Count(b => b.Attack.Shape == AttackShape.Charge));
        }

        [Test]
        public void DeadCreatureTakesItsUnfinishedAttackAway()
        {
            CreatureRig rig = Trial(Species.Carved, 1);
            rig.Until(() => rig.Sim.Zones.Count > 0, 5);
            rig.Sim.Hit(rig.Sim.Trials[0], 100000, 1, 0, 0);
            Assert.AreEqual(0, rig.Sim.Zones.Count);
        }

        [Test]
        public void HiddenAndDeadPlayersAreLeftAlone()
        {
            foreach (bool hidden in new[] { true, false })
            {
                CreatureRig rig = Trial(Species.Cub, 2);
                rig.Players[0].IsHidden = hidden; rig.Players[0].IsIgnored = !hidden;
                int blows = 0;
                rig.Run(5, () => blows += rig.Sim.Blows.Count);
                Assert.AreEqual(0, blows);
            }
        }

        // ---- Kampın sırası ----

        [Test]
        public void NothingHappensUntilTheGateOpens()
        {
            var rig = new Rig();
            rig.Run(20);
            Assert.AreEqual(CampStage.Closed, rig.Camp.Stage);
            Assert.IsTrue(rig.Camp.Pack.All(c => !c.IsAlive) && rig.Camp.Boss.Mood == Mood.Sleep);
            Assert.IsTrue(rig.Camp.IsBlocked(400, 500, 0.5f));
            rig.Put(0, 0, -20);
            Assert.IsFalse(rig.Camp.OpenGate(0, rig.Players)); // uzaktan açılmaz
            rig.Put(0, 0, -2);
            Assert.IsTrue(rig.Camp.OpenGate(0, rig.Players));
            Assert.IsFalse(rig.Camp.OpenGate(0, rig.Players));
            Assert.IsFalse(rig.Camp.IsBlocked(400, 500, 0.5f));
            rig.Run(2);
            Assert.IsTrue(rig.Camp.Wave == 1 && rig.Camp.Pack.Count(c => c.IsAlive) == 3);
            Assert.IsTrue(rig.Camp.Pack.Where(c => c.IsAlive).All(c => c.Species == Species.Cub)); // önce en zayıflar
        }

        [Test]
        public void EveryWaveIsHarderThanTheLast()
        {
            var set = new CreatureSettings();
            float last = 0; int count = 0;
            foreach (CampWave w in set.Camp.Waves)
            {
                float health = w.Creatures.Sum(s => set.TrialHealth[(int)s]);
                Assert.IsTrue(health > last && w.Creatures.Length >= count);
                last = health; count = w.Creatures.Length;
            }
        }

        [Test]
        public void WavesThenBossThenKeyThenChest()
        {
            var rig = new Rig();
            rig.Put(0, 0, -2);
            rig.Camp.OpenGate(0, rig.Players);
            rig.Put(0, 20, 3);
            for (int wave = 1; wave <= 4; wave++)
            {
                rig.Run(3);
                Assert.IsTrue(rig.Camp.Wave == wave && rig.Camp.Left == rig.Set.Camp.Waves[wave - 1].Creatures.Length);
                Assert.IsTrue(rig.Camp.IsBlocked(400, rig.Plan.InnerY, 0.5f)); // iç kapı boss'a kadar kapalı
                rig.Kill(rig.Camp.Boss);
                Assert.IsTrue(rig.Camp.Boss.IsAlive); // uyurken dokunulmaz
                rig.KillWave();
            }
            rig.Run(4);
            Assert.IsTrue(rig.Camp.Stage == CampStage.Boss && rig.Saw(CampEventKind.BossWoke) && !rig.Camp.IsBlocked(400, rig.Plan.InnerY, 0.5f));
            rig.Kill(rig.Camp.Boss); rig.Run(0.1f);
            Assert.IsTrue(rig.Camp.Stage == CampStage.Key && rig.Camp.KeyOnGround);

            rig.Players[0].X = rig.Plan.ChestX; rig.Players[0].Y = rig.Plan.ChestY + 3;
            Assert.IsFalse(rig.Camp.OpenChest(0, rig.Players)); // anahtarsız açılmaz
            rig.Players[0].X = rig.Camp.KeyX; rig.Players[0].Y = rig.Camp.KeyY; rig.Run(0.1f);
            Assert.AreEqual(0, rig.Camp.KeyHolder);
            Assert.IsFalse(rig.Camp.OpenChest(0, rig.Players)); // uzaktan da
            rig.Players[0].X = rig.Plan.ChestX; rig.Players[0].Y = rig.Plan.ChestY + 3;
            int xp = Lying(rig, false), gold = Lying(rig, true);
            Assert.IsTrue(rig.Camp.OpenChest(0, rig.Players));
            Assert.AreEqual(xp + 100, Lying(rig, false)); Assert.AreEqual(gold + rig.Set.Camp.ChestGold, Lying(rig, true));
            Assert.AreEqual(CampStage.Open, rig.Camp.Stage);
        }

        [Test]
        public void KeyFallsWhereItsCarrierDies()
        {
            var rig = new Rig();
            rig.ReachBoss();
            rig.Kill(rig.Camp.Boss); rig.Run(0.1f);
            rig.Players[0].X = rig.Camp.KeyX; rig.Players[0].Y = rig.Camp.KeyY; rig.Run(0.1f);
            rig.Put(0, 5, 30); rig.Players[0].IsIgnored = true; rig.Run(0.1f);
            Assert.IsTrue(rig.Camp.KeyOnGround && rig.Camp.KeyHolder == -1 && rig.Saw(CampEventKind.KeyLost));
            Assert.AreEqual(405, rig.Camp.KeyX, 0.01);
            rig.Players[1].IsIgnored = false; rig.Put(1, 5, 30); rig.Run(0.1f); // arkadaşı alır
            Assert.AreEqual(1, rig.Camp.KeyHolder);
            rig.Put(1, 0, -200); rig.Players[1].IsIgnored = true; rig.Run(0.1f); // kampın dışında ölünce boss'un yerine döner
            Assert.IsTrue(rig.Plan.Arena.Contains(rig.Camp.KeyX, rig.Camp.KeyY));
        }

        [Test]
        public void EmptyCampClosesAndHeals()
        {
            var rig = new Rig();
            rig.ReachBoss();
            rig.Sim.Hit(rig.Camp.Boss, 300, 0, 1, 0);
            rig.Put(0, 0, -30);
            rig.Run(15);
            Assert.AreEqual(CampStage.Boss, rig.Camp.Stage); // dönecek kadar zaman var
            rig.Run(6);
            Assert.IsTrue(rig.Camp.Stage == CampStage.Closed && rig.Saw(CampEventKind.Reset));
            Assert.IsTrue(rig.Camp.Boss.Mood == Mood.Sleep && rig.Camp.Boss.Health == rig.Camp.Boss.MaxHealth);
        }

        [Test]
        public void MorePlayersMeanTougherCreatures()
        {
            float First(bool two)
            {
                var rig = new Rig();
                rig.Players[1].IsIgnored = !two; rig.Put(0, 0, -2); rig.Put(1, 3, -4);
                rig.Camp.OpenGate(0, rig.Players); rig.Run(2);
                return rig.Camp.Pack.First(c => c.IsAlive).MaxHealth;
            }
            Assert.AreEqual(First(false) * 1.6f, First(true), 0.01);
        }

        /// <summary>Kapının önü oyuncularındır: dışarıdakine kimse saldırmaz, dışarı kimse çıkmaz, dışarıdan da vurulmaz.</summary>
        [Test]
        public void FrontOfTheGateIsLeftToPlayers()
        {
            var rig = new Rig();
            rig.Put(0, 0, -2); rig.Camp.OpenGate(0, rig.Players);
            rig.Run(12);
            Assert.IsTrue(rig.Camp.Wave == 1 && rig.Blows.Count == 0);
            rig.Put(0, 0, 25);
            rig.Run(3);
            Assert.IsTrue(rig.Blows.Count > 0);
            rig.Put(0, 0, -3); rig.Run(1); rig.Blows.Clear();
            rig.Run(10, () => { foreach (Creature c in rig.Camp.Pack) if (c.IsAlive) Assert.IsTrue(rig.Plan.Yard.Contains(c.X, c.Y)); });
            Assert.AreEqual(0, rig.Blows.Count);
            Creature cub = rig.Camp.Pack.First(c => c.IsAlive);
            Assert.IsFalse(rig.World.CanHurt(cub, 400, 510));
            Assert.IsTrue(rig.World.CanHurt(cub, 400, 480));
        }

        /// <summary>Uzun bir savaşta kimse çitin, kutunun ya da çadırın içine girmez; boss kendi alanından çıkmaz ama avludakini de vurur.</summary>
        [Test]
        public void CreaturesStayInsideTheFences()
        {
            var rig = new Rig();
            rig.ReachBoss(); rig.Blows.Clear();
            var random = new Random(3);
            float north = 60, east = 0;
            for (int i = 0; i < 48; i++)
            {
                if (i % 4 == 0) { north = 50 + random.Next(20); east = random.Next(-12, 13); }
                rig.Put(0, east, i < 32 ? north : 30);
                rig.Run(1, () => Assert.IsTrue(rig.Plan.Arena.Contains(rig.Camp.Boss.X, rig.Camp.Boss.Y, 0.5f)));
                if (i == 31) { Assert.IsTrue(rig.Blows.Count > 3); Assert.IsTrue(rig.Blows.Any(b => b.Attack.IsSkill)); rig.Blows.Clear(); }
            }
            Assert.IsTrue(rig.Blows.Any(b => b.Attack.Shape == AttackShape.Rain));
        }

        [TestCase(1, 2)]
        [TestCase(18, 25)]
        [TestCase(-18, 4)]
        [TestCase(-17, 41)]
        public void NobodyGetsStuckBehindCratesAndTents(float east, float north)
        {
            foreach (float size in new[] { 0.35f, 0.5f, 0.7f, 1 })
            for (uint seed = 1; seed <= 6; seed++)
            {
                var rig = new Rig(seed, size);
                rig.Set.Arms[(int)Species.Cub].Attacks = new[] { rig.Set.Arms[(int)Species.Cub].Attacks[0] }; // sıçrama yolu kısaltmasın
                rig.Put(0, 0, -2);
                Assert.IsTrue(rig.Camp.OpenGate(0, rig.Players));
                rig.Put(0, east, north);
                rig.Run(14);
                Assert.AreEqual(3, rig.Camp.Left);
                foreach (Creature c in rig.Camp.Pack)
                    if (c.IsAlive) Assert.IsTrue(MathF.Sqrt((c.X - rig.Players[0].X) * (c.X - rig.Players[0].X) + (c.Y - rig.Players[0].Y) * (c.Y - rig.Players[0].Y)) < 6);
            }
        }

        [Test]
        public void FencePushesOutOnTheSideYouStand()
        {
            var rig = new Rig();
            foreach (int side in new[] { -1, 1 })
            {
                float x = 390, y = 500 + side * 0.3f;
                Assert.IsTrue(rig.World.Push(ref x, ref y, 0.6f) > 0);
                Assert.AreEqual(500 + side * 1.3f, y, 0.01);
                Assert.IsFalse(rig.Camp.IsBlocked(x, y, 0.59f));
            }
            float a = 300, b = 300;
            Assert.AreEqual(0, rig.World.Push(ref a, ref b, 0.6f), 0);
            foreach (var s in CampPlan.SpawnSpots.Select(rig.Plan.At)) Assert.IsFalse(rig.Camp.IsBlocked(s.X, s.Y, 1)); // kimse eşyanın içine doğmaz
            Assert.IsFalse(rig.Camp.IsBlocked(rig.Plan.BossX, rig.Plan.BossY, 2.5f));
        }

        // ---- Kutular ve tecrübe ----

        [Test]
        public void CratesBreakOnceAndComeBackWithTheCamp()
        {
            var rig = new Rig();
            rig.Put(0, 0, -30);
            Assert.IsTrue(rig.Camp.Break(0, 0));
            Assert.IsFalse(rig.Camp.Break(0, 0));
            Assert.AreEqual(5, rig.World.Orbs.All.Sum(o => o.Amount));
            Assert.IsFalse(rig.Camp.IsBlocked(rig.Camp.Crates[0].X, rig.Camp.Crates[0].Y, 0.1f));
            rig.Camp.Reset();
            Assert.IsFalse(rig.Camp.Crates[0].IsBroken);
            Assert.AreEqual(5, rig.World.Orbs.All.Sum(o => o.Amount)); // yerdeki tecrübe silinmez
        }

        [Test]
        public void DeadCreatureDropsXpAndWhoeverStepsOnItTakesIt()
        {
            var rig = new Rig();
            rig.Put(0, 100, -100);
            Creature boss = rig.Sim.AddTrial(Species.GreatHorn, 700, 700, 1);
            rig.Kill(boss); rig.Run(0.1f);
            Assert.AreEqual(120, Lying(rig, false));
            Assert.AreEqual(6, rig.World.Orbs.All.Count(o => !o.IsGold));
            rig.Players[1].IsIgnored = false; XpOrb first = rig.World.Orbs.All.First(o => !o.IsGold); rig.Players[1].X = first.X; rig.Players[1].Y = first.Y;
            rig.Run(0.2f);
            Assert.IsFalse(rig.Saw(CampEventKind.OrbTaken)); // önce düştüğü görülür
            rig.Run(1);
            CampEvent taken = rig.Seen.First(e => e.Kind == CampEventKind.OrbTaken);
            Assert.IsTrue(taken.Player == 1 && taken.Value == 20);
            for (int i = 0; i < 40 && rig.World.Orbs.All.Count > 0; i++) { rig.Players[1].X = rig.World.Orbs.All[0].X; rig.Players[1].Y = rig.World.Orbs.All[0].Y; rig.Run(0.1f); }
            Assert.AreEqual(120, rig.Seen.Where(e => e.Kind == CampEventKind.OrbTaken).Sum(e => e.Value)); // ne eksik ne fazla
        }

        private static int Lying(Rig rig, bool gold) => rig.World.Orbs.All.Where(o => o.IsGold == gold).Sum(o => o.Amount);

        [Test]
        public void OrbsWorkWithoutACamp()
        {
            var land = new Plain(); var set = new CreatureSettings();
            var sim = new CreatureSim(land, set, 1);
            var camp = new CampWorld(sim, set, land, new CampSite[0], null, 1);
            var players = new[] { new CreatureTarget { X = 100, Y = 100 } };
            for (int i = 0; i < 500; i++) { Creature c = sim.AddTrial(Species.Cub, 300 + i, 300, 1); sim.Hit(c, 1000, 1, 0, 0); }
            sim.Step(players, new List<VillageSpot>(), 12, 1); camp.Step(players);
            Assert.IsTrue(camp.Orbs.All.Count <= 400 && camp.Orbs.All.Where(o => !o.IsGold).Sum(o => o.Amount) == 500 * 8 && camp.Orbs.All.Where(o => o.IsGold).Sum(o => o.Amount) == 500 * set.Camp.Gold[(int)Species.Cub]);
            var state = new CampState(); camp.Capture(state, 300, 300); // misafire yalnız yakınındakiler gider
            Assert.IsTrue(state.Orbs.Count == 80 && state.Orbs.All(o => o.X < 400));
            Assert.IsFalse(camp.OpenGate(0, players) || camp.OpenChest(0, players)); camp.Restart();
            Assert.IsTrue(camp.Nearest(0, 0) == null);
        }

        [Test]
        public void DeadPlayersGoldFallsWholeAndWhoeverStepsOnItTakesIt()
        {
            var rig = new Rig();
            rig.Put(0, 100, -100); rig.Players[0].IsIgnored = true; // ölü
            rig.World.Orbs.DropGold(137, 700, 700);
            Assert.AreEqual(137, rig.World.Orbs.All.Sum(o => o.Amount));
            Assert.IsTrue(rig.World.Orbs.All.All(o => o.IsGold) && rig.World.Orbs.All.Count <= 6);
            rig.Camp.Reset(); rig.Run(1);
            Assert.AreEqual(137, rig.World.Orbs.All.Sum(o => o.Amount)); // beklemekle eksilmez, artmaz
            rig.Players[1].IsIgnored = false;
            for (int i = 0; i < 40 && rig.World.Orbs.All.Count > 0; i++) { rig.Players[1].X = rig.World.Orbs.All[0].X; rig.Players[1].Y = rig.World.Orbs.All[0].Y; rig.Run(0.1f); }
            Assert.AreEqual(137, rig.Seen.Where(e => e.Kind == CampEventKind.GoldTaken && e.Player == 1).Sum(e => e.Value));
            Assert.IsFalse(rig.Saw(CampEventKind.OrbTaken));
        }

        [Test]
        public void GoldIsTakenOnlyUpToWhatCanBeCarried()
        {
            var rig = new Rig(); rig.Put(0, 100, -100); rig.Players[0].IsIgnored = true;
            rig.World.Orbs.DropGold(20, 700, 700);
            rig.Players[1].IsIgnored = false; rig.Players[1].X = rig.World.Orbs.All[0].X; rig.Players[1].Y = rig.World.Orbs.All[0].Y; rig.Players[1].GoldRoom = 0;
            rig.Run(1); int before = rig.World.Orbs.All.Sum(o => o.Amount); Assert.AreEqual(20, before);
            rig.Players[1].GoldRoom = 3; rig.Run(1 / 60f);
            int taken = rig.Seen.Where(e => e.Kind == CampEventKind.GoldTaken).Sum(e => e.Value);
            Assert.IsTrue(taken > 0); Assert.AreEqual(20, taken + rig.World.Orbs.All.Sum(o => o.Amount)); // kalan yerde durur
        }

        [Test]
        public void CreaturesBossAndChestDropGold()
        {
            var rig = new Rig();
            rig.Put(0, 100, -100);
            rig.Kill(rig.Sim.AddTrial(Species.Rammer, 700, 700, 1)); rig.Run(0.1f);
            Assert.AreEqual(4, rig.World.Orbs.All.Where(o => o.IsGold).Sum(o => o.Amount));
            rig.Kill(rig.Sim.AddTrial(Species.GreatHorn, 700, 800, 1)); rig.Run(0.1f);
            Assert.AreEqual(64, rig.World.Orbs.All.Where(o => o.IsGold).Sum(o => o.Amount));
        }

        // ---- Misafirin gördüğü ----

        [Test]
        public void GuestSeesTheSameCampAndDangers()
        {
            Rig host = new Rig(), guest = new Rig(9);
            host.ReachBoss(); host.Camp.Break(3, 0); host.Put(0, 0, 58);
            host.Run(1.8f);
            var zones = new List<DangerState>(); var state = new CampState();
            for (int i = 0; i < 300 && zones.Count == 0; i++) { host.Run(1 / 60f); host.Sim.CaptureZones(zones); }
            Assert.IsTrue(zones.Count > 0);
            host.World.Capture(state, host.Players[0].X, host.Players[0].Y); guest.World.Mirror(state); guest.Sim.MirrorZones(zones); guest.Sim.MirrorZones(zones);
            Assert.IsTrue(guest.Camp.Stage == CampStage.Boss && guest.Camp.IsInnerOpen && guest.Camp.Crates[3].IsBroken && !guest.Camp.Crates[0].IsBroken);
            Assert.AreEqual(host.World.Orbs.All.Count, guest.World.Orbs.All.Count);
            Assert.AreEqual(host.Sim.Zones.Count, guest.Sim.Zones.Count);
            DangerZone a = host.Sim.Zones[0], b = guest.Sim.Zones[0];
            Assert.IsTrue(a.Attack.Name == b.Attack.Name && a.X == b.X && a.HitTick - host.Sim.Tick == b.HitTick - guest.Sim.Tick);
            guest.Sim.MirrorZones(new List<DangerState>());
            Assert.AreEqual(0, guest.Sim.Zones.Count);
        }

        // ---- Birden çok kamp ----

        /// <summary>Kuzeyde kolay bir Boynuzlu, doğuda en zor iki aile.</summary>
        private static (CampWorld, CreatureSim, CreatureTarget[]) Three()
        {
            var land = new Plain(); var set = new CreatureSettings(); var sim = new CreatureSim(land, set, 3);
            var world = new CampWorld(sim, set, land, new[] { new CampSite(400, 500, Family.Horned, 1), new CampSite(700, 500, Family.Lost, 5), new CampSite(1000, 500, Family.Stone, 5) }, s => 1, 3);
            return (world, sim, new[] { new CreatureTarget { LookY = 1 }, new CreatureTarget { LookY = 1, IsIgnored = true } });
        }

        private static List<CampEvent> Run(CampWorld world, CreatureSim sim, CreatureTarget[] players, float seconds)
        {
            var seen = new List<CampEvent>();
            for (int i = 0; i < seconds * 60; i++)
            {
                sim.Step(players, new List<VillageSpot>(), 12, 1); world.Step(players);
                seen.AddRange(world.Events); world.ClearEvents(); sim.ClearEvents();
            }
            return seen;
        }

        private static void At(CreatureTarget[] players, float x, float y) { players[0].X = x; players[0].Y = y; }

        /// <summary>Kapıdan sandığa kadar bütün kampı bitirir.</summary>
        private static List<CampEvent> Finish(CampWorld world, CreatureSim sim, CreatureTarget[] players, CampSim camp, Func<CampSim, int> reward = null)
        {
            At(players, camp.Plan.GateX, camp.Plan.GateY + 2);
            Assert.IsTrue(world.OpenGate(0, players));
            At(players, camp.Plan.GateX + 20, camp.Plan.GateY - 3);
            for (int i = 0; i < 60 && camp.Stage == CampStage.Waves; i++) { Run(world, sim, players, 0.5f); foreach (Creature c in camp.Pack) if (c.IsAlive) sim.Hit(c, 100000, 0, 1, 0); }
            Assert.AreEqual(CampStage.Boss, camp.Stage);
            sim.Hit(camp.Boss, 100000, 0, 1, 0); Run(world, sim, players, 0.1f);
            At(players, camp.KeyX, camp.KeyY); Run(world, sim, players, 0.1f);
            At(players, camp.Plan.ChestX, camp.Plan.ChestY + 3);
            Assert.IsTrue(world.OpenChest(0, players, reward));
            return Run(world, sim, players, 0.1f);
        }

        [Test]
        public void EachCampFightsItsOwnWar()
        {
            (CampWorld world, CreatureSim sim, CreatureTarget[] players) = Three();
            At(players, 700, 502);
            Assert.IsTrue(world.OpenGate(0, players) && world.Camps[1].Stage == CampStage.Waves && world.Camps[0].Stage == CampStage.Closed && world.Camps[2].Stage == CampStage.Closed);
            Run(world, sim, players, 2);
            Assert.IsTrue(world.Camps[1].Pack.Any(c => c.IsAlive) && world.Camps[0].Pack.Concat(world.Camps[2].Pack).All(c => !c.IsAlive));
            Assert.IsTrue(world.IsBlocked(400, 500, 0.5f) && !world.IsBlocked(700, 500, 0.5f));
            Assert.IsTrue(world.Camps[1] == world.Nearest(720, 560));
            Assert.IsTrue(world.Camps[2] == world.Nearest(720, 560, c => c.Family == Family.Stone));
            Assert.IsTrue(world.Camps[0] == world.Inside(400, 480));
            Assert.IsTrue(world.Inside(400, 510) == null); // kapının önü kampın içi sayılmaz
        }

        [Test]
        public void CampHasItsRegionsFamilyAndStrength()
        {
            (CampWorld world, CreatureSim sim, CreatureTarget[] players) = Three(); var set = new CreatureSettings();
            foreach (CampSim c in world.Camps)
            {
                Assert.IsTrue(c.Pack.All(p => p.Family == c.Family) && c.Boss.Family == c.Family && (int)c.Boss.Species % 4 == 3);
                Assert.AreEqual(world.Camps[0].Pack.Count, c.Pack.Count);
                Assert.AreEqual(set.TrialHealth[(int)c.Boss.Species] * set.TierHealth[c.Tier - 1], c.Boss.MaxHealth, 0.01);
                Assert.AreEqual(set.TierDamage[c.Tier - 1], CreatureSim.Might(c.Boss), 0.001);
            }
        }

        [Test]
        public void EveryFamilysBossHurtsThePlayer() { for (int i = 0; i < 3; i++) BossHurts(i); }

        private static void BossHurts(int number)
        {
            (CampWorld world, CreatureSim sim, CreatureTarget[] players) = Three(); CampSim camp = world.Camps[number];
            At(players, camp.Plan.GateX, 502); world.OpenGate(0, players); At(players, camp.Plan.GateX + 20, 497);
            for (int i = 0; i < 60 && camp.Stage == CampStage.Waves; i++) { Run(world, sim, players, 0.5f); foreach (Creature c in camp.Pack) if (c.IsAlive) sim.Hit(c, 100000, 0, 1, 0); }
            At(players, camp.Plan.GateX + 10, camp.Plan.InnerY - 3); bool hurt = false; // kapının hemen arkası: yürümeyen boss da gelmeli
            for (int i = 0; i < 60 * 30 && !hurt; i++) { sim.Step(players, new List<VillageSpot>(), 12, 1); world.Step(players); hurt = sim.Blows.Any(b => b.Creature == camp.Boss); sim.ClearEvents(); world.ClearEvents(); }
            Assert.IsTrue(hurt, camp.Family + " boss'u vuramadı");
        }

        [Test]
        public void FinishedCampStaysFinishedUntilTheMatchEnds()
        {
            (CampWorld world, CreatureSim sim, CreatureTarget[] players) = Three(); CampSim camp = world.Camps[2]; int asked = 0;
            List<CampEvent> seen = Finish(world, sim, players, camp, c => { asked = c.Tier; return 42; });
            Assert.AreEqual(5, asked); // ödül kampın zorluğuna göre sorulur
            Assert.AreEqual(42, seen.Single(e => e.Kind == CampEventKind.ChestOpened).Value);
            At(players, 100, 100); Run(world, sim, players, 60);
            Assert.AreEqual(CampStage.Open, camp.Stage); // boş kalınca kapanmaz
            camp.Reset(); Assert.AreEqual(CampStage.Open, camp.Stage);
            At(players, 1000, 502); Assert.IsFalse(world.OpenGate(0, players));
            At(players, 400, 502); Assert.IsTrue(world.OpenGate(0, players)); // ötekiler açılır
            world.Restart();
            Assert.IsTrue(world.Camps.All(c => c.Stage == CampStage.Closed) && world.Orbs.All.Count == 0);
        }

        [Test]
        public void GuestLearnsWhichCampsAreFinished()
        {
            (CampWorld host, CreatureSim sim, CreatureTarget[] players) = Three(); (CampWorld guest, _, _) = Three();
            Finish(host, sim, players, host.Camps[2]);
            At(players, 700, 502); host.OpenGate(0, players); Run(host, sim, players, 2);
            var state = new CampState(); host.Capture(state, 700, 502); guest.Mirror(state);
            Assert.IsTrue(state.Number == 1 && guest.Camps[2].Stage == CampStage.Open && guest.Camps[1].Stage == CampStage.Waves && guest.Camps[1].Wave == 1 && guest.Camps[0].Stage == CampStage.Closed);
            host.Restart(); host.Capture(state, 1000, 502); guest.Mirror(state);
            Assert.AreEqual(CampStage.Closed, guest.Camps[2].Stage);
        }
    }
}
