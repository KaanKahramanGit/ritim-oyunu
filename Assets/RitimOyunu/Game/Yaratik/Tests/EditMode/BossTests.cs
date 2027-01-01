using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    [TestFixture]
    public sealed class BossTests
    {
        private sealed class Rig
        {
            public readonly CreatureSettings Set = new CreatureSettings();
            public readonly CreatureSim Sim;
            public readonly CampWorld Camps;
            public readonly BossWorld World;
            public readonly CreatureTarget[] Players = { new CreatureTarget { X = 100, Y = 100, LookY = 1 }, new CreatureTarget { X = 100, Y = 100, LookY = 1 } };
            public readonly List<BossEvent> Seen = new List<BossEvent>();
            public int Day = 1;
            public int Blows;
            private static readonly List<VillageSpot> None = new List<VillageSpot>();
            public BossArena First => World.Bosses[0];

            public Rig(Species species = Species.GreatHorn, int tier = 3)
            {
                var land = new Plain();
                Sim = new CreatureSim(land, Set, 7);
                Camps = new CampWorld(Sim, Set, land, new CampSite[0], null, 7);
                World = new BossWorld(Sim, Set, land, new[] { new BossSite(500, 500, 15, species, tier, 3), new BossSite(900, 500, 15, Species.Hearth, 5, 3) }, Camps.Orbs);
            }

            public void Put(int player, float east, float south) { Players[player].X = 500 + east; Players[player].Y = 500 + south; }

            public void Run(float seconds, Action each = null)
            {
                for (int i = 0; i < seconds * 60; i++)
                {
                    Sim.Step(Players, None, 12, Day); Camps.Step(Players); World.Step(Players);
                    Blows += Sim.Blows.Count; Seen.AddRange(World.Events); each?.Invoke();
                    Sim.ClearEvents(); Camps.ClearEvents(); World.ClearEvents();
                }
            }

            public void Kill() => Sim.Hit(First.Boss, 1000000, 0, 1, 0);
            public int Count(BossEventKind kind) => Seen.Count(e => e.Kind == kind);
        }

        [Test]
        public void BossSleepsUntilSomeoneEntersTheRing()
        {
            var rig = new Rig();
            rig.Put(0, 0, 17); rig.Run(5); // alanın içinde ama taş halkanın dışında
            Assert.IsFalse(rig.First.IsAwake);
            rig.Kill();
            Assert.IsTrue(rig.First.Boss.IsAlive); // uyurken dokunulmaz
            rig.Put(0, 0, 14); rig.Run(0.1f);
            Assert.IsTrue(rig.First.IsAwake && rig.Count(BossEventKind.Woke) == 1 && !rig.World.Bosses[1].IsAwake);
        }

        [Test]
        public void EveryBossHurtsAndStaysInItsArena()
        {
            foreach (Species s in new[] { Species.GreatHorn, Species.Caller, Species.Hearth })
            {
                var rig = new Rig(s); float far = 0;
                rig.Put(0, 0, 13); rig.Run(0.1f); rig.Put(0, 17, 0);
                rig.Run(20, () => far = Math.Max(far, MathF.Sqrt((rig.First.Boss.X - 500) * (rig.First.Boss.X - 500) + (rig.First.Boss.Y - 500) * (rig.First.Boss.Y - 500))));
                Assert.IsTrue(rig.Blows > 0, s + " vuramadı");
                Assert.IsTrue(far <= rig.First.Radius, s + " alanından çıktı");
            }
        }

        [Test]
        public void OnlyThoseInsideFight()
        {
            var rig = new Rig(); BossArena a = rig.First;
            Assert.IsTrue(rig.Camps.CanHurt(a.Boss, 500, 518) && !rig.Camps.CanHurt(a.Boss, 500, 521));
            Assert.IsFalse(rig.Camps.CanHurt(a.Boss, 516, 516)); // köşeler alanın dışıdır
            rig.Put(0, 0, 13); rig.Run(0.1f); rig.Put(0, 0, 25);
            rig.Run(9);
            Assert.AreEqual(-1, a.Boss.Watching);
            Assert.IsTrue(rig.World.Inside(500, 518) == 0 && rig.World.Inside(516, 516) == -1 && rig.World.Inside(900, 500) == 1);
        }

        [Test]
        public void HealthFollowsRegionAndCrowd()
        {
            var rig = new Rig(tier: 1); Creature boss = rig.First.Boss;
            float alone = rig.Set.TrialHealth[(int)Species.GreatHorn] * rig.Set.TierHealth[0] * rig.Set.Boss.HealthScale;
            rig.Put(0, 0, 13); rig.Run(0.1f);
            Assert.AreEqual(alone, boss.MaxHealth, 0.01);
            Assert.AreEqual(rig.Set.TierDamage[0], CreatureSim.Might(boss), 0.001);
            rig.Sim.Hit(boss, alone / 2, 0, 1, 0);
            rig.Put(1, 3, 13); rig.Run(0.1f);
            Assert.AreEqual(alone * 1.6f, boss.MaxHealth, 0.01);
            Assert.AreEqual(0.5, boss.Health / boss.MaxHealth, 0.001); // yenen hasarın payı korunur
            rig.Put(1, 200, 200); rig.Run(0.1f); rig.Put(1, 3, 13); rig.Run(0.1f);
            Assert.AreEqual(alone * 1.6f, boss.MaxHealth, 0.01); // girip çıkmak canı büyütmez
        }

        [Test]
        public void EmptyArenaHealsTheBoss()
        {
            var rig = new Rig();
            rig.Put(0, 0, 13); rig.Run(0.1f);
            rig.Sim.Hit(rig.First.Boss, 300, 0, 1, 0);
            rig.Players[0].IsIgnored = true; rig.Run(9);
            Assert.IsTrue(rig.First.IsAwake);
            rig.Run(2);
            Assert.IsTrue(!rig.First.IsAwake && rig.First.Boss.Health == rig.First.Boss.MaxHealth && rig.Count(BossEventKind.Slept) == 1);
        }

        [Test]
        public void BeatenBossStaysDeadUntilTheNextMatch()
        {
            var rig = new Rig();
            rig.Put(0, 0, 13); rig.Run(0.1f); rig.Kill(); rig.Put(0, 300, 300); rig.Run(0.1f);
            Assert.IsTrue(rig.First.IsBeaten && !rig.First.IsAwake && rig.Count(BossEventKind.Beaten) == 1);
            Assert.AreEqual(rig.Set.Boss.Xp + rig.Set.Camp.Xp[(int)Species.GreatHorn], rig.Camps.Orbs.All.Where(o => !o.IsGold).Sum(o => o.Amount));
            rig.Day = 3; rig.Run(15); rig.Put(0, 0, 13); rig.Run(5);
            Assert.IsTrue(!rig.First.Boss.IsAlive && rig.Count(BossEventKind.Beaten) == 1 && rig.Count(BossEventKind.Woke) == 1);
            Assert.AreEqual(1, rig.World.Beaten);
            var guest = new Rig(); guest.World.Mirror(rig.World.Beaten);
            Assert.IsTrue(guest.First.IsBeaten && !guest.World.Bosses[1].IsBeaten);
            rig.World.Restart();
            Assert.IsTrue(!rig.First.IsBeaten && rig.First.Boss.IsAlive && !rig.First.IsAwake && rig.World.Beaten == 0);
        }
    }
}
