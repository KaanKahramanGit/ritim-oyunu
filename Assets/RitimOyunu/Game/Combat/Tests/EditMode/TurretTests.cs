using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    /// <summary>Ustanın taretleri: kurulması, ateşi, kızması, onarılması ve kırılması.</summary>
    [TestFixture]
    public sealed class TurretTests
    {
        private sealed class Land : IFieldWorld
        {
            public readonly List<FieldCreature> List = new List<FieldCreature>();
            /// <summary>Bu z'nin ötesi duvardır.</summary>
            public double Wall = 1000;
            public bool IsSolid(int owner, double x, double z) => z > Wall;
            public IReadOnlyList<FieldCreature> Creatures => List;
        }

        private sealed class Rig
        {
            public readonly Land Land = new Land();
            public readonly CombatSim Sim = new CombatSim(new CombatSettings { FreeMana = true });
            public readonly TurretField Field;
            public readonly List<TurretHit> Hits = new List<TurretHit>();

            /// <summary>0 ustadır ve kuzeye bakar; 1 rakiptir.</summary>
            public Rig(double foe = 50)
            {
                Sim.Add(0, 0, 0);
                Sim.Add(0, foe, 180);
                Sim.SetAbilities(0, new[]
                {
                    new AbilitySlot(new AbilitySettings { Name = "Çekiç", Shape = AbilityShape.Cone, Turret = TurretUse.Anger, Range = 2.8, Arc = 140, Cooldown = 0.1 }),
                    new AbilitySlot(new AbilitySettings { Name = "Taret", Shape = AbilityShape.Ground, Turret = TurretUse.Place, Range = 4, Cooldown = 0.1, StartsFight = false }),
                    new AbilitySlot(new AbilitySettings { Name = "Örs", Shape = AbilityShape.Circle, Turret = TurretUse.Repair, Radius = 3, Cooldown = 0.1 })
                });
                Field = new TurretField(Sim, Land, (x, z) => z <= Land.Wall);
            }

            public void Run(double seconds)
            {
                for (int i = 0; i < CombatSim.ToTicks(seconds); i++) { Sim.Step(); Field.Step(); Hits.AddRange(Field.Hits); }
            }

            public void Cast(int slot, double aim = 0, double distance = 2)
            {
                Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, 0, CombatAction.Ability, aim, slot, distance)));
                Run(1.2);
            }

            public Turret Only => Field.Turrets.Single();
        }

        [Test]
        public void TurretStandsWhereItWasPlacedAndShootsTheNearest()
        {
            var rig = new Rig(30);
            rig.Cast(1);
            Turret t = rig.Only;
            Assert.AreEqual(2, t.Z, 1e-6);
            Assert.AreEqual(50, t.Health, 1e-9);
            rig.Run(4);
            Assert.AreEqual(0, rig.Hits.Count); // menzilde kimse yok
            rig.Land.List.Add(new FieldCreature(-10, 0, 8, 0.5));
            rig.Land.List.Add(new FieldCreature(-11, 0, 6, 0.5));
            rig.Run(5);
            Assert.AreEqual(4, rig.Hits.Count); // 1,25 saniyede bir
            Assert.IsTrue(rig.Hits.All(h => h.Target == -11 && h.Owner == 0 && h.Damage == 5));
            Assert.AreEqual(2, t.Z, 1e-9); // yürümez
        }

        [Test]
        public void TurretHurtsEnemyPlayersButNotFriends()
        {
            var rig = new Rig(6);
            rig.Cast(1);
            rig.Run(3);
            Assert.IsTrue(rig.Sim.Fighters[1].Health < 91);
            rig = new Rig(6);
            rig.Sim.SetTeam(0, 0); rig.Sim.SetTeam(1, 0);
            rig.Cast(1);
            rig.Run(3);
            Assert.AreEqual(100, rig.Sim.Fighters[1].Health, 1e-9);
        }

        [Test]
        public void TurretDoesNotShootThroughWalls()
        {
            var rig = new Rig();
            rig.Land.Wall = 4;
            rig.Land.List.Add(new FieldCreature(-10, 0, 7, 0.5));
            rig.Cast(1);
            rig.Run(4);
            Assert.AreEqual(0, rig.Hits.Count);
        }

        [Test]
        public void HammerSlidesTheTurretAndMakesItAngry()
        {
            var rig = new Rig();
            rig.Cast(1);
            Turret t = rig.Only;
            rig.Cast(0);
            Assert.AreEqual(6, t.Z, 0.05); // dört metre kaydı
            Assert.IsTrue(rig.Field.IsAngry(t));
            rig.Land.List.Add(new FieldCreature(-10, 0, 9, 0.5));
            rig.Run(2.5);
            Assert.IsTrue(rig.Hits.Count >= 4 && rig.Hits.All(h => Math.Abs(h.Damage - 8) < 1e-9)); // iki kat hızlı, 1,6 kat sert
            rig.Run(4);
            Assert.IsFalse(rig.Field.IsAngry(t));
            rig.Hits.Clear();
            rig.Run(5);
            Assert.IsTrue(rig.Hits.Count == 4 && rig.Hits.All(h => h.Damage == 5));
        }

        [Test]
        public void HammerMissesATurretBehindAndWallsStopTheSlide()
        {
            var rig = new Rig();
            rig.Cast(1);
            rig.Cast(0, 180);
            Assert.IsTrue(!rig.Field.IsAngry(rig.Only) && Math.Abs(rig.Only.Z - 2) < 1e-6);
            rig.Land.Wall = 3.5;
            rig.Cast(0);
            Assert.IsTrue(rig.Field.IsAngry(rig.Only) && rig.Only.Z > 3 && rig.Only.Z <= 3.5);
        }

        [Test]
        public void AnvilRepairsAndAddsOneMoreUpToTheLimit()
        {
            var rig = new Rig();
            rig.Cast(2);
            Assert.AreEqual(0, rig.Field.Turrets.Count); // taret yoksa yenisi de çıkmaz
            rig.Cast(1);
            rig.Field.Hurt(rig.Only, 30);
            rig.Cast(2);
            Assert.AreEqual(2, rig.Field.Turrets.Count);
            Assert.IsTrue(rig.Field.Turrets.All(t => t.Health == 50));
            rig.Cast(2);
            Assert.AreEqual(3, rig.Field.Turrets.Count);
            rig.Cast(2);
            Assert.AreEqual(3, rig.Field.Turrets.Count); // sınır üç
            foreach (Turret a in rig.Field.Turrets)
                foreach (Turret b in rig.Field.Turrets)
                    if (a != b) Assert.IsTrue(Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)) > 1.5); // üst üste durmaz
            int oldest = rig.Field.Turrets[0].Number;
            rig.Cast(1, 90, 3);
            Assert.IsTrue(rig.Field.Turrets.Count == 3 && rig.Field.Turrets.All(t => t.Number != oldest)); // dördüncüsü en eskinin yerine
        }

        [Test]
        public void BrokenTurretsAndTurretsOfThoseWhoLeaveDisappear()
        {
            var rig = new Rig();
            rig.Cast(1);
            Turret t = rig.Only;
            Assert.IsTrue(rig.Field.Find(t.TargetId) == t && rig.Field.At(t.Slot) == t);
            rig.Field.Hurt(t, 20);
            Assert.AreEqual(30, t.Health, 1e-9);
            rig.Field.Hurt(t, 30);
            Assert.IsTrue(rig.Field.Turrets.Count == 0 && rig.Field.Find(t.TargetId) == null);
            rig.Cast(1);
            rig.Sim.SetAbilities(0, new AbilitySlot[0]); // başka karaktere geçti
            rig.Run(0.1);
            Assert.AreEqual(0, rig.Field.Turrets.Count);
        }

        [Test]
        public void GuestSeesTheSameTurrets()
        {
            var host = new Rig();
            host.Cast(1);
            host.Cast(0);
            host.Field.Hurt(host.Only, 12);
            var states = new List<TurretState>();
            host.Field.Capture(states);
            var guest = new Rig();
            guest.Field.Mirror(states, 0);
            Turret a = host.Only, b = guest.Only;
            Assert.IsTrue(b.Slot == a.Slot && b.Number == a.Number && b.X == a.X && b.Z == a.Z && b.Health == 38 && b.AngerEnd == a.AngerEnd);
            guest.Field.Mirror(states, 100);
            Assert.IsTrue(guest.Only == b && b.AngerEnd == a.AngerEnd + 100 && b.ShotTick == a.ShotTick); // hiç atmadıysa öyle kalır
            guest.Field.Mirror(new List<TurretState>(), 0);
            Assert.AreEqual(0, guest.Field.Turrets.Count);
        }
    }
}
