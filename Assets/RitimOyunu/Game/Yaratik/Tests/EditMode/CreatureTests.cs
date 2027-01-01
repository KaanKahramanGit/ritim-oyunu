using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    [TestFixture]
    public sealed class CreatureTests
    {
        private static readonly Species[] Horned = { Species.GreatHorn, Species.Scout, Species.Rammer, Species.Cub, Species.Cub };

        /// <summary>Gözcü ile oyuncuyu karşı karşıya getirir.</summary>
        private static CreatureRig MeetScout(out Clan camp, out Creature scout)
        {
            var rig = new CreatureRig();
            camp = rig.Camp(Family.Horned, 400, 400, Horned);
            scout = camp.Members[1];
            rig.Player(scout.X + 12, scout.Y);
            return rig;
        }

        // ---- Deneme kampı ----

        /// <summary>Bir ailenin dört türü yan yana; oyuncu yakınlarında.</summary>
        private static CreatureRig TrialCamp(out Creature small, out Creature boss)
        {
            var rig = new CreatureRig();
            for (int i = 0; i < 12; i++) rig.Sim.AddTrial((Species)i, 400 + i % 4 * 6, 400, 0.7f);
            rig.Sim.ShowTrials(Family.Horned);
            small = rig.Sim.Trials[0]; boss = rig.Sim.Trials[3];
            rig.Player(405, 412);
            return rig;
        }

        [Test]
        public void OnlyTheKillingHitOrPoisonCreditsItsOwnerOnce()
        {
            var rig = TrialCamp(out var small, out var boss);
            rig.Sim.Hit(small, small.Health, 0, 0, 0, 1);
            rig.Sim.Hit(small, 10, 0, 0, 0, 2);
            rig.Sim.Afflict(boss, "Venom", boss.Health * 120, 1, 2, source: 3);
            rig.Run(.5f);
            var deaths = rig.Seen.FindAll(e => e.Kind == CreatureEventKind.Died);
            Assert.AreEqual(2, deaths.Count);
            Assert.AreEqual(1, deaths[0].Killer);
            Assert.AreEqual(3, deaths[1].Killer);
            Assert.AreEqual(1, rig.Set.FlaskRefill[(int)small.Species]);
            Assert.AreEqual(5, rig.Set.FlaskRefill[(int)boss.Species]);
        }

        [Test]
        public void TrialCampShowsOneFamilyWithDifferentHealth()
        {
            CreatureRig rig = TrialCamp(out Creature small, out Creature boss);
            rig.Run(1);
            foreach (Creature c in rig.Sim.Trials) Assert.AreEqual(c.Family == Family.Horned, c.IsAlive);
            var pools = new HashSet<float>();
            foreach (Creature c in rig.Sim.Trials) if (c.IsAlive) Assert.IsTrue(pools.Add(c.MaxHealth));
            Assert.GreaterOrEqual(boss.MaxHealth, small.MaxHealth * 10);
            Assert.AreEqual(12, rig.Set.TrialHealth.Length);
        }

        [Test]
        public void TrialCreatureTakesDamageDiesAndComesBackOnlyWithReset()
        {
            CreatureRig rig = TrialCamp(out Creature small, out Creature boss);
            rig.Run(0.1f);
            rig.Sim.Hit(small, 15, 1, 0, 0.2f); rig.Sim.Hit(boss, 15, 1, 0, 0.2f);
            Assert.AreEqual(small.MaxHealth - 15, small.Health); Assert.AreEqual(boss.MaxHealth - 15, boss.Health);
            rig.Sim.Hit(small, 1000, 1, 0, 0.2f); rig.Run(0.1f);
            Assert.IsFalse(small.IsAlive); Assert.IsTrue(rig.Saw(CreatureEventKind.Died));
            Assert.AreEqual(small.MaxHealth, small.Taken); // Fazlası sayılmaz
            rig.Day = 3; rig.Hour = 12; rig.Run(1);
            Assert.IsFalse(small.IsAlive);
            rig.Sim.ShowTrials(Family.Horned);
            Assert.IsTrue(small.IsAlive); Assert.AreEqual(small.MaxHealth, small.Health); Assert.AreEqual(boss.MaxHealth, boss.Health);
        }

        [Test]
        public void TrialCreatureIsPushedAndWalksBackSlowerWhenSlowed()
        {
            float Back(float pace)
            {
                CreatureRig rig = TrialCamp(out Creature small, out _);
                rig.Run(0.1f); rig.Sim.Hit(small, 1, -1, 0, 0.4f); rig.Run(0.4f);
                Assert.IsTrue(400 - small.X > 3);
                rig.Sim.Afflict(small, "Yavaş", 0, pace, 20);
                return rig.Until(() => 400 - small.X < 1, 20);
            }
            float free = Back(1), slowed = Back(0.5f);
            Assert.IsTrue(free > 0); Assert.IsTrue(slowed > free * 1.6f);
        }

        [Test]
        public void PoisonHurtsOverTimeAndStacksOnlyWhenAsked()
        {
            CreatureRig rig = TrialCamp(out Creature small, out Creature boss);
            rig.Sim.Afflict(boss, "Zehir", 10, 1, 2); rig.Sim.Afflict(boss, "Zehir", 10, 1, 2); // Yenilenir, toplanmaz
            for (int i = 0; i < 9; i++) rig.Sim.Afflict(small, "Birikir", 1, 1, 2, 5);
            rig.Run(3);
            Assert.IsTrue(Math.Abs(boss.MaxHealth - boss.Health - 20) < 0.5f);
            Assert.IsTrue(Math.Abs(small.MaxHealth - small.Health - 10) < 0.5f);
            Assert.AreEqual(0, boss.Afflictions.Count);
        }

        [Test]
        public void WildCreatureWithoutHealthIgnoresPoison()
        {
            var rig = new CreatureRig();
            Creature ram = rig.Camp(Family.Horned, 400, 400, Species.Rammer).Members[0];
            rig.Sim.Afflict(ram, "Zehir", 100, 0.5f, 5); rig.Run(2);
            Assert.IsTrue(ram.IsAlive); Assert.AreEqual(0, ram.Afflictions.Count);
        }

        // ---- Gözcü ve baskın ----

        [Test]
        public void ScoutStaresFirstThenTracksFromAfar()
        {
            CreatureRig rig = MeetScout(out _, out Creature scout);
            Assert.IsTrue(rig.Until(() => scout.Mood == Mood.Stare, 1) >= 0);
            Assert.IsTrue(rig.Until(() => scout.Mood == Mood.Track, 2) >= 1.4f);
            rig.Run(20, () => rig.Players[0].X += 8f / 60);
            Assert.AreEqual(Mood.Track, scout.Mood);
            Assert.GreaterOrEqual(rig.Gap(scout), 8);
            Assert.LessOrEqual(rig.Gap(scout), 40);
        }

        [Test]
        public void ScoutLosesHiddenPlayer()
        {
            CreatureRig rig = MeetScout(out _, out Creature scout);
            rig.Run(3);
            rig.Players[0].IsHidden = true;
            Assert.IsTrue(rig.Until(() => rig.Saw(CreatureEventKind.ScoutLost), 8) >= 4.5f);
            Assert.IsTrue(scout.Mood != Mood.Track);
        }

        [Test]
        public void KilledScoutBringsNobodyAndReturnsNextMorning()
        {
            CreatureRig rig = MeetScout(out Clan camp, out Creature scout);
            rig.Run(3);
            for (int i = 0; i < 2; i++) { rig.Sim.Hit(scout, 12, 1, 0, 0.2f); rig.Run(0.5f); }
            Assert.IsTrue(scout.IsAlive);
            rig.Sim.Hit(scout, 12, 1, 0, 0.2f); // Üçüncü hafif vuruş
            Assert.IsFalse(scout.IsAlive);
            rig.Villages.Add(new VillageSpot { X = rig.Players[0].X, Y = rig.Players[0].Y });
            rig.Run(60);
            Assert.AreEqual(RaidState.None, camp.Raid);
            rig.Day = 2; rig.Hour = 3; rig.Run(1);
            Assert.IsFalse(scout.IsAlive);
            rig.Hour = 7; rig.Run(0.1f);
            Assert.IsTrue(scout.IsAlive);
        }

        [Test]
        public void SurvivingScoutBringsTheWholeCampAndSiegeHoldsUntilTenHits()
        {
            CreatureRig rig = MeetScout(out Clan camp, out Creature scout);
            rig.Villages.Add(new VillageSpot { X = 560, Y = 400 });
            rig.Run(2);
            Assert.IsTrue(rig.Until(() => rig.Saw(CreatureEventKind.VillageFound), 60, () => { if (rig.Players[0].X < 560) rig.Players[0].X += 8f / 60; }) >= 0);
            Assert.IsTrue(rig.Until(() => camp.Raid == RaidState.Gathering, 60) >= 0);
            Assert.IsTrue(rig.Until(() => camp.Raid == RaidState.Marching, 40) >= 29);
            Assert.IsFalse(rig.Sim.IsBesieged(0));
            Assert.IsTrue(rig.Until(() => rig.Sim.IsBesieged(0), 90) >= 0);
            rig.Run(10);
            foreach (Creature c in camp.Members)
                Assert.GreaterOrEqual(40, MathF.Sqrt((c.X - 560) * (c.X - 560) + (c.Y - 400) * (c.Y - 400)), c.Species + " " + c.Mood); // Bütün kamp geldi

            Creature near = camp.Members[0];
            for (int i = 0; i < 9; i++) { rig.Sim.Hit(near, 12, 1, 0, 0.1f); rig.Run(0.5f); }
            Assert.IsTrue(rig.Sim.IsBesieged(0));
            rig.Sim.Hit(near, 12, 1, 0, 0.1f);
            Assert.IsFalse(rig.Sim.IsBesieged(0));
            Assert.IsTrue(rig.Until(() => CreatureRig.Home(near) < 15, 90) >= 0);
        }

        [Test]
        public void OneSwingThroughTheHerdCountsOnce()
        {
            CreatureRig rig = MeetScout(out Clan camp, out _);
            rig.Villages.Add(new VillageSpot { X = 520, Y = 400 });
            rig.Run(3);
            Assert.IsTrue(rig.Until(() => rig.Sim.IsBesieged(0), 200, () => { if (rig.Players[0].X < 520) rig.Players[0].X += 8f / 60; }) >= 0);
            foreach (Creature c in camp.Members) rig.Sim.Hit(c, 12, 1, 0, 0.1f);
            Assert.AreEqual(1, camp.RaidHits);
        }

        private sealed class OneWall : IRaidTargets
        {
            public int Left = 12;
            public bool TryNearest(int village, float x, float y, out float atX, out float atY, out int building)
            {
                atX = 535; atY = 400; building = 7;
                return Left > 0;
            }
        }

        [Test]
        public void BesiegersBreakTheNearestBuildingThenCircle()
        {
            CreatureRig rig = MeetScout(out Clan camp, out _);
            rig.Villages.Add(new VillageSpot { X = 520, Y = 400 });
            var wall = new OneWall(); int blows = 0;
            rig.Sim.RaidTargets = wall;
            rig.Run(3);
            Assert.IsTrue(rig.Until(() => rig.Sim.IsBesieged(0), 200, () => { if (rig.Players[0].X < 520) rig.Players[0].X += 8f / 60; }) >= 0);
            Assert.IsTrue(rig.Until(() => wall.Left <= 0, 60, () =>
            {
                foreach (RaidBlow b in rig.Sim.RaidBlows) { Assert.AreEqual(7, b.Building); wall.Left -= b.Blows; blows++; }
            }) >= 0);
            Assert.IsTrue(blows > 0);
            rig.Run(20);
            Assert.AreEqual(0, rig.Sim.RaidBlows.Count);
            Assert.IsTrue(rig.Sim.IsBesieged(0));
        }

        [Test]
        public void ReportingScoutIsFasterThanWalkingAndSlowerThanRunning()
        {
            var set = new CreatureSettings();
            Assert.GreaterOrEqual(set.ScoutReportSpeed, 9.9);
            Assert.LessOrEqual(set.ScoutReportSpeed, 14.2);
            foreach (float speed in new[] { set.CubFleeSpeed, set.ScoutFollowSpeed, set.CrawlerSpeed, set.SentrySpeed, set.LanternSpeed, set.PebbleRollSpeed, set.CarvedSpeed, set.DiggerSpeed, set.RaidSpeed })
                Assert.LessOrEqual(speed, 14.2);
        }

        // ---- Boynuzlular ----

        [Test]
        public void ScaredCubRunsHomeAndCallsTheAdults()
        {
            var rig = new CreatureRig();
            Clan camp = rig.Camp(Family.Horned, 400, 400, Species.Rammer, Species.Cub);
            Creature cub = camp.Members[1], rammer = camp.Members[0];
            rig.Player(cub.X + 3, cub.Y);
            Assert.IsTrue(rig.Until(() => cub.Mood == Mood.Flee, 1) >= 0);
            Assert.IsTrue(rig.Until(() => cub.Mood != Mood.Flee, 15) >= 0);
            Assert.LessOrEqual(CreatureRig.Home(cub), 12);
            Assert.IsTrue(rig.Until(() => rammer.Mood == Mood.Hunt || rammer.Mood == Mood.Windup, 2) >= 0);
        }

        [Test]
        public void RammerPawsThenChargesStraightAndStunsItselfOnATree()
        {
            var rig = new CreatureRig();
            Clan camp = rig.Camp(Family.Horned, 400, 400, Species.Rammer);
            Creature c = camp.Members[0];
            rig.Land.Trees.Add((c.X + 20, c.Y, 1.5f));
            rig.Player(c.X + 14, c.Y);
            Assert.IsTrue(rig.Until(() => c.Mood == Mood.Windup, 1) >= 0);
            float y = c.Y;
            Assert.IsTrue(rig.Until(() => c.Mood == Mood.Charge, 2) >= 0.9f);
            rig.Player(c.X + 14, c.Y + 12); // Yana çekilen kurtulur
            Assert.IsTrue(rig.Until(() => c.Mood == Mood.Stunned, 2) >= 0);
            Assert.AreEqual(y, c.Y, 0.6);
        }

        [Test]
        public void HornedSleepAtHomeAtNight()
        {
            var rig = new CreatureRig { Hour = 23 };
            Clan camp = rig.Camp(Family.Horned, 400, 400, Horned);
            rig.Player(400, 490);
            rig.Run(60);
            foreach (Creature c in camp.Members) { Assert.AreEqual(Mood.Sleep, c.Mood); Assert.LessOrEqual(CreatureRig.Home(c), 15); }
        }

        [Test]
        public void GreatHornNeverLeavesTheCamp()
        {
            var rig = new CreatureRig();
            Creature c = rig.Camp(Family.Horned, 400, 400, Species.GreatHorn).Members[0];
            rig.Player(412, 400);
            float far = 0;
            rig.Run(40, () => far = Math.Max(far, CreatureRig.Home(c)));
            Assert.IsTrue(rig.Saw(CreatureEventKind.Roared));
            Assert.LessOrEqual(far, 9);
        }

        // ---- Kayıplar ----

        [Test]
        public void CrawlersStirBeforeTheyEmergeTogetherAndNeverUnderThePlayer()
        {
            var rig = new CreatureRig { Hour = 23 };
            Clan camp = rig.Camp(Family.Lost, 400, 400, Species.Crawler, Species.Crawler, Species.Crawler, Species.Crawler);
            rig.Player(400, 430);
            bool stirred = false;
            Assert.IsTrue(rig.Until(() => rig.Saw(CreatureEventKind.Emerged), 20, () => { rig.Players[0].Y -= 8f / 60; stirred |= camp.Members[0].IsStirring && camp.Members[0].Mood == Mood.Buried; }) >= 0);
            Assert.IsTrue(stirred);
            foreach (CreatureEvent e in rig.Seen)
                Assert.GreaterOrEqual(MathF.Sqrt((e.X - rig.Players[0].X) * (e.X - rig.Players[0].X) + (e.Y - rig.Players[0].Y) * (e.Y - rig.Players[0].Y)), 1.8);
            rig.Run(1.5f);
            Assert.GreaterOrEqual(rig.Seen.FindAll(e => e.Kind == CreatureEventKind.Emerged).Count, 3);
            rig.Player(400, 480);
            Assert.IsTrue(rig.Until(() => { foreach (Creature c in camp.Members) if (c.Mood != Mood.Buried) return false; return true; }, 40) >= 0);
        }

        [Test]
        public void SentryFreezesWhileWatchedAndCreepsWhenIgnored()
        {
            var rig = new CreatureRig { Hour = 23 };
            Creature c = rig.Camp(Family.Lost, 400, 400, Species.Sentry).Members[0];
            rig.Player(c.X, c.Y + 18);
            rig.Players[0].LookX = 0; rig.Players[0].LookY = -1; // Ona bakıyor
            float x = c.X, y = c.Y;
            rig.Run(5);
            Assert.AreEqual(x, c.X, 1e-4); Assert.AreEqual(y, c.Y, 1e-4);
            rig.Players[0].LookY = 1;
            rig.Run(2);
            Assert.GreaterOrEqual(18 - rig.Gap(c), 8);
            rig.Run(5);
            Assert.GreaterOrEqual(rig.Gap(c), 3);
        }

        [Test]
        public void LanternLeadsThePlayerToTheCrawlers()
        {
            var rig = new CreatureRig { Hour = 23 };
            Clan camp = rig.Camp(Family.Lost, 400, 400, Species.Lantern, Species.Crawler, Species.Crawler);
            Creature c = camp.Members[0];
            rig.Player(400, 440);
            rig.Until(() => CreatureRig.Home(c) > 24, 60);
            rig.Player(c.X + 12, c.Y);
            Assert.IsTrue(rig.Until(() => rig.Saw(CreatureEventKind.Emerged), 60, () => // Işığın peşinden gider
            {
                float a = c.X - rig.Players[0].X, b = c.Y - rig.Players[0].Y, d = MathF.Sqrt(a * a + b * b);
                if (d > 5) { rig.Players[0].X += a / d * 7 / 60; rig.Players[0].Y += b / d * 7 / 60; }
            }) >= 0);
        }

        [Test]
        public void CallerWakesEveryCrawlerButNeverMoves()
        {
            var rig = new CreatureRig { Hour = 12 };
            Clan camp = rig.Camp(Family.Lost, 400, 400, Species.Caller, Species.Crawler, Species.Crawler, Species.Crawler);
            Creature c = camp.Members[0];
            float x = c.X;
            rig.Player(c.X, c.Y - 7);
            rig.Run(2);
            Assert.IsTrue(rig.Saw(CreatureEventKind.Called));
            Assert.AreEqual(3, rig.Seen.FindAll(e => e.Kind == CreatureEventKind.Emerged).Count);
            rig.Sim.Hit(c, 12, 1, 0, 0.5f); rig.Run(1);
            Assert.AreEqual(x, c.X, 1e-4);
        }

        // ---- Taşkanlar ----

        [Test]
        public void PebblesRollAwayWhenSteppedOnAndGatherAgain()
        {
            var rig = new CreatureRig();
            Clan camp = rig.Camp(Family.Stone, 400, 400, Species.Pebble, Species.Pebble, Species.Pebble);
            Creature c = camp.Members[0]; float x = c.X, y = c.Y;
            Assert.AreEqual(Mood.Pile, c.Mood);
            rig.Player(x + 1.5f, y);
            rig.Run(1.5f);
            foreach (Creature o in camp.Members) Assert.GreaterOrEqual(MathF.Sqrt((o.X - x) * (o.X - x) + (o.Y - y) * (o.Y - y)), 5);
            rig.Player(x + 30, y);
            Assert.IsTrue(rig.Until(() => { foreach (Creature o in camp.Members) if (o.Mood != Mood.Pile) return false; return true; }, 40) >= 0);
        }

        [Test]
        public void CarvedStandsBetweenPlayerAndCampButDoesNotChase()
        {
            var rig = new CreatureRig();
            Creature c = rig.Camp(Family.Stone, 400, 400, Species.Carved).Members[0];
            rig.Player(400, 418);
            rig.Run(8);
            Assert.AreEqual(400, c.X, 2); Assert.AreEqual(408.5, c.Y, 2);
            rig.Player(400, 445); rig.Run(20);
            Assert.LessOrEqual(CreatureRig.Home(c), 11);
        }

        [Test]
        public void DiggerTunnelsRumblesThenEruptsNearThePlayer()
        {
            var rig = new CreatureRig();
            Creature c = rig.Camp(Family.Stone, 400, 400, Species.Digger).Members[0];
            rig.Player(400, 425);
            bool rumbled = false;
            Assert.IsTrue(rig.Until(() => rig.Saw(CreatureEventKind.Erupted), 20, () => rumbled |= c.Mood == Mood.Rumble && c.IsStirring) >= 0);
            Assert.IsTrue(rumbled);
            Assert.GreaterOrEqual(rig.Gap(c), rig.Set.SafeGap);
            Assert.LessOrEqual(rig.Gap(c), 8);
            Assert.IsTrue(rig.Until(() => c.Mood == Mood.Buried, 10) >= 0);
        }

        [TestCase(23, false, false)]
        [TestCase(23, true, true)]
        [TestCase(12, false, true)]
        public void LanternShowsItsOwnerAtNightFromDaytimeDistance(float hour, bool lit, bool seen)
        {
            var rig = new CreatureRig { Hour = hour };
            rig.Set.SleepScale = 1; // Uyku ayrı kural, burada ölçülmüyor
            Creature c = rig.Camp(Family.Horned, 400, 400, Species.Rammer).Members[0];
            rig.Player(c.X, c.Y + (rig.Set.SightDay + rig.Set.SightNight) / 2 + c.Radius);
            rig.Players[0].IsLit = lit;
            rig.Run(0.5f);
            Assert.AreEqual(seen, c.Watching >= 0);
        }

        [Test]
        public void StonesGatherAroundTheHearthAtNight()
        {
            var rig = new CreatureRig { Hour = 23 };
            Clan camp = rig.Camp(Family.Stone, 400, 400, Species.Hearth, Species.Digger, Species.Carved, Species.Pebble, Species.Pebble);
            rig.Player(400, 490);
            rig.Run(40);
            foreach (Creature c in camp.Members) { Assert.LessOrEqual(CreatureRig.Home(c), 12); Assert.LessOrEqual(c.Sink, 0.01); }
        }

        // ---- Genel ----

        [Test]
        public void EveryShowMovesAndStaysInItsPen()
        {
            var rig = new CreatureRig();
            for (int i = 0; i < 12; i++) rig.Sim.AddShow((Species)i, 100 + i * 20, 100, 0.7f);
            var moods = new HashSet<Mood>[12];
            for (int i = 0; i < 12; i++) moods[i] = new HashSet<Mood>();
            rig.Run(25, () => { foreach (Creature c in rig.Sim.Creatures) { moods[c.Id].Add(c.Mood); Assert.LessOrEqual(Math.Abs(c.X - 100 - c.Id * 20), 6.1); Assert.LessOrEqual(Math.Abs(c.Y - 100), 3); } });
            for (int i = 0; i < 9; i++) Assert.GreaterOrEqual(moods[i].Count, 2);
        }

        [Test]
        public void SameSeedGivesSameWorld()
        {
            string Play()
            {
                var rig = new CreatureRig(null, 99);
                rig.Camp(Family.Horned, 400, 400, Horned); rig.Camp(Family.Lost, 460, 400, Species.Caller, Species.Sentry, Species.Crawler);
                rig.Player(430, 400); rig.Run(30, () => rig.Players[0].X += 0.03f);
                string s = ""; foreach (Creature c in rig.Sim.Creatures) s += $"{c.X:R} {c.Y:R} {c.Mood};";
                return s;
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void EveryHornedCampCanBeReachedOnTheRealMap()
        {
            var map = new RealMap();
            CreatureSim sim = map.Fill(new CreatureSettings(), 5);
            var camps = new List<GridSpot>();
            foreach (Clan k in sim.Clans) if (k.Family == Family.Horned && !k.IsBoss) camps.Add(new GridSpot(k.X, k.Y));
            Assert.GreaterOrEqual(camps.Count, 10);
            var time = Stopwatch.StartNew(); int found = 0, total = 0; double worst = 0;
            for (int y = 120; y < 900; y += 130)
                for (int x = 120; x < 900; x += 130)
                {
                    if (!map.CanStand(x, y, 3)) continue;
                    var field = new DistanceField(map, x, y, 700, 9);
                    while (!field.IsDone) { double a = time.Elapsed.TotalMilliseconds; field.Step(2500, camps); worst = Math.Max(worst, time.Elapsed.TotalMilliseconds - a); }
                    total++;
                    if (field.Nearest < 0) continue;
                    found++;
                    List<GridSpot> path = field.PathFromTargetTo(camps[field.Nearest].X, camps[field.Nearest].Y);
                    Assert.GreaterOrEqual(path.Count, 1);
                    for (int i = 1; i < path.Count; i++) Assert.IsTrue(map.CanStand((path[i].X + path[i - 1].X) / 2, (path[i].Y + path[i - 1].Y) / 2, 0.7f));
                }
            TestContext.WriteLine($"{total} köy yerinden {found} tanesinden kampa yol var; en uzun arama tiki {worst:0.0} ms");
            Assert.AreEqual(total, found);
        }

        /// <summary>Gerçek haritada bütün akış: gözcü görür, izler, köyü bulur, kampa ulaşır, sürü köyü sarar.</summary>
        [Test]
        public void RaidsReachVillagesOnTheRealMap()
        {
            var map = new RealMap(); int sieges = 0, tries = 0; string log = "";
            foreach (int pick in new[] { 0, 3, 5, 7, 9, 11 })
            {
                var rig = new CreatureRigOnMap(map, pick);
                if (!rig.IsReady) continue;
                tries++;
                string end = rig.Play();
                log += $" {pick}:{end}";
                if (end == "sardı") sieges++;
            }
            TestContext.WriteLine(log);
            Assert.GreaterOrEqual(sieges, tries - 1);
        }

        [Test]
        public void TheWholeMapTicksWithinBudget()
        {
            var map = new RealMap();
            CreatureSim sim = map.Fill(new CreatureSettings(), 5);
            var player = new[] { new CreatureTarget { X = 480, Y = 420, LookY = 1 } };
            var time = Stopwatch.StartNew(); double worst = 0;
            const int ticks = 60 * 60;
            for (int i = 0; i < ticks; i++)
            {
                player[0].X = 480 + 300 * MathF.Sin(i / 900f); player[0].Y = 480 + 300 * MathF.Cos(i / 900f);
                double a = time.Elapsed.TotalMilliseconds;
                sim.Step(player, Array.Empty<VillageSpot>(), i / 60f * 24 / 60, 1); sim.ClearEvents();
                if (i > 60) worst = Math.Max(worst, time.Elapsed.TotalMilliseconds - a);
            }
            double mean = time.Elapsed.TotalMilliseconds / ticks;
            TestContext.WriteLine($"{sim.Creatures.Count} yaratık: tik ortalaması {mean:0.000} ms, en uzunu {worst:0.0} ms");
            Assert.LessOrEqual(mean, 2);
            foreach (Creature c in sim.Creatures) Assert.IsTrue(map.IsGround(c.X, c.Y));
        }
    }

    /// <summary>Gerçek haritada bir gözcüye rastlayıp onu kesmeden evine dönen oyuncu.</summary>
    internal sealed class CreatureRigOnMap
    {
        private readonly RealMap _map; private readonly CreatureSim _sim; private readonly Creature _scout;
        private readonly List<GridSpot> _way; private readonly VillageSpot[] _village;
        public bool IsReady => _way != null && _way.Count > 5;

        public CreatureRigOnMap(RealMap map, int pick)
        {
            _map = map;
            _sim = map.Fill(new CreatureSettings(), (uint)(pick + 1));
            var scouts = new List<Creature>();
            foreach (Creature c in _sim.Creatures) if (c.Species == Species.Scout) scouts.Add(c);
            _scout = scouts[pick % scouts.Count];
            for (int k = 0; k < 40 && _way == null; k++)
            {
                float a = k * 2.4f, r = 70 + k * 2, x = _scout.X + MathF.Cos(a) * r, y = _scout.Y + MathF.Sin(a) * r;
                if (!map.CanStand(x, y, 5)) continue;
                var field = new DistanceField(map, x, y, 300, 3);
                field.Step(int.MaxValue, new[] { new GridSpot(_scout.X, _scout.Y) });
                if (field.Nearest != 0) continue;
                _way = field.PathFromTargetTo(_scout.X, _scout.Y); _way.Reverse();
                _village = new[] { new VillageSpot { X = x, Y = y } };
            }
        }

        public string Play()
        {
            var player = new[] { new CreatureTarget { X = _way[3].X, Y = _way[3].Y, LookY = 1 } };
            int at = 3; string end = "görmedi";
            for (int i = 0; i < 60 * 500; i++)
            {
                if (_scout.Mood == Mood.Track || at > 3 || i > 600) // Gördükten sonra yürüyerek köyüne döner
                {
                    GridSpot s = _way[Math.Min(at, _way.Count - 1)];
                    float a = s.X - player[0].X, b = s.Y - player[0].Y, d = MathF.Sqrt(a * a + b * b);
                    if (d < 0.3f) at++; else { player[0].X += a / d * Math.Min(d, 8f / 60); player[0].Y += b / d * Math.Min(d, 8f / 60); }
                }
                _sim.Step(player, _village, 10, 1);
                foreach (CreatureEvent e in _sim.Events)
                {
                    if (e.Kind == CreatureEventKind.Noticed && e.Creature.Species == Species.Scout) end = "gördü";
                    if (e.Kind == CreatureEventKind.ScoutLost) end = "izini kaybetti";
                    if (e.Kind == CreatureEventKind.VillageFound) end = "köyü buldu";
                    if (e.Kind == CreatureEventKind.RaidGathering) end = "çağırdı";
                    if (e.Kind == CreatureEventKind.RaidMarching) end = "yürüyor";
                    if (e.Kind == CreatureEventKind.RaidArrived) return "sardı";
                }
                _sim.ClearEvents();
            }
            return end;
        }
    }
}
