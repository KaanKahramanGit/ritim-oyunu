using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;

namespace RitimOyunu.Game.Esya.Tests
{
    /// <summary>İkinci silah dalgası: her silahın kuralı, oyundaki başlangıç sayılarıyla.</summary>
    [TestFixture]
    public sealed class ArsenalTests
    {
        private static readonly ItemsSettings Items = new ItemsSettings();

        private sealed class World : IFieldWorld
        {
            public Func<double, double, bool> Solid = (x, z) => false;
            public readonly List<FieldCreature> List = new List<FieldCreature>();
            public bool IsSolid(int owner, double x, double z) => Solid(x, z);
            public IReadOnlyList<FieldCreature> Creatures => List;
        }

        /// <summary>A sıfırda kuzeye bakar, B önünde durur ve güneye bakar. İkisi de yürümez.</summary>
        private sealed class Rig
        {
            public readonly CombatSim Sim = new CombatSim(new CombatSettings());
            public readonly World World = new World();
            public readonly WeaponField Field;
            public readonly ThrownWeapons Thrown;
            public readonly List<CombatEvent> Log = new List<CombatEvent>();
            public readonly List<FieldHit> Hits = new List<FieldHit>();
            public readonly List<FieldEvent> Happened = new List<FieldEvent>();
            public Fighter A => Sim.Fighters[0];
            public Fighter B => Sim.Fighters[1];
            public Fighter C => Sim.Fighters[2];
            public double Lost => 100 - B.Health;
            public bool Pushes = true;
            /// <summary>Her adımda A'nın yürüdüğü yol.</summary>
            public double Walk;

            public Rig(string weapon, double gap = 1.2, string second = null, params (double X, double Z)[] others)
            {
                Sim.Add(0, 0, 0);
                Sim.Add(0, gap, 180);
                foreach ((double x, double z) in others) Sim.Add(x, z, 180);
                Sim.SetWeapons(0, Get(weapon), second == null ? null : Get(second));
                Field = new WeaponField(Sim, World);
                Thrown = new ThrownWeapons(Sim, (o, x, z) => false);
                Sim.Locate = id => { foreach (FieldCreature c in World.List) if (c.Id == id) return (c.X, c.Z); return null; };
                Step(2);
            }

            public void Do(int who, CombatAction action, double aim = 0, double distance = 0, int slot = 0) =>
                Assert.IsTrue(Sim.Submit(new CombatCommand(Sim.Tick, who, action, aim, slot, distance)));

            public void Step(int count = 1)
            {
                for (int i = 0; i < count; i++)
                {
                    foreach (Fighter f in Sim.Fighters)
                    {
                        double speed = Pushes ? Sim.ForcedSpeed(f.Id) / CombatSim.TicksPerSecond : 0, angle = Sim.ForcedDirection(f.Id) * Math.PI / 180;
                        Sim.Place(f.Id, f.X + Math.Sin(angle) * speed + (f.Id == 0 ? Walk : 0), f.Z + Math.Cos(angle) * speed, f.Facing);
                    }
                    Sim.Step(); Log.AddRange(Sim.Events);
                    Thrown.Step(); Field.Step(); Hits.AddRange(Field.Hits); Happened.AddRange(Field.Events);
                }
            }

            /// <summary>Hafif saldırı; evre bitene ve mermi varana kadar.</summary>
            public void Light(double aim = 0, double distance = 0, int then = 110) { Do(0, CombatAction.Attack, aim, distance); Step(then); }
            public void Heavy(double aim = 0, double distance = 0, int then = 110)
            {
                Do(0, CombatAction.AttackHold, aim, distance);
                for (int i = 0; i < 120 && A.Phase != FighterPhase.Strike; i++) { if (A.IsHolding) Do(0, CombatAction.AttackRelease); Step(); }
                Do(0, CombatAction.AttackRelease);
                Step(then);
            }
            public void Lunge(int then = 110) { Do(0, CombatAction.Attack); Do(0, CombatAction.Dodge); Step(then); }
            public void Swap(int then = 60) { Do(0, CombatAction.SwapWeapon); Step(then); }
            public void Rest() { Sim.Revive(1); Sim.Place(1, 0, 1.2, 180); Step(260); }
            public int Count(CombatEventKind kind) => Log.Count(e => e.Kind == kind);
            public int Count(FieldEventKind kind) => Happened.Count(e => e.Kind == kind);
        }

        private static WeaponSettings Get(string id) => Items.Find(id).Weapon;
        private static IEnumerable<string> Weapons() => Items.Items.Where(i => i.IsWeapon).Select(i => i.Id);

        /// <summary>Hangi silahta kaldığını da yazar.</summary>
        private static void Check(bool ok, string what) { if (!ok) throw new InvalidOperationException(what); }

        [Test]
        public void EveryWeaponHasATypeAndSafeWindup()
        {
            Assert.AreEqual(63, Weapons().Count());
            foreach (ItemSettings i in Items.Items.Where(i => i.IsWeapon))
            {
                Check(i.Weapon.Type != WeaponType.None, i.Id);
                Check(i.Weapon.Windup >= 0.5 && (i.Weapon.QuickWindup == 0 || i.Weapon.QuickWindup >= 0.5), i.Id);
                Check(i.Description.Length > 0, i.Id);
            }
        }

        /// <summary>Hafif, ağır, atılma ve dash sonrası: hiçbiri takılıp kalmaz.</summary>
        [Test]
        public void EveryWeaponFinishesEveryAttack()
        {
            foreach (string id in Weapons())
            foreach (double gap in new[] { 1.2, 6 })
            {
                var rig = new Rig(id, gap);
                rig.World.List.Add(new FieldCreature(~7, 3, 5, 0.5));
                rig.Field.AddCorpse(0, 1, 1);
                rig.Light(0, gap, 200);
                Check(rig.A.Phase == FighterPhase.Free, id + ": hafif");
                rig.Heavy(0, gap, 200);
                Check(rig.A.Phase == FighterPhase.Free, id + ": ağır");
                rig.Lunge(200);
                Check(rig.A.Phase == FighterPhase.Free, id + ": atılma");
                rig.Do(0, CombatAction.Dodge); rig.Step(12); rig.Do(0, CombatAction.Attack, 0, gap); rig.Step(200);
                Check(rig.A.Phase == FighterPhase.Free, id + ": dash sonrası");
                rig.Step(1600);
                Check(!rig.A.IsWeaponAway, id + ": silah geri dönmedi");
                Check(rig.Field.Shots.Count == 0, id);
            }
        }

        // ---- tür kuralları

        [Test]
        public void SwordDeflectMakesNextAttackCheap()
        {
            var rig = new Rig("yemin-kilici");
            rig.Do(1, CombatAction.Attack, 180); rig.Step(25); rig.Do(0, CombatAction.BlockDown, 0); rig.Step(15); rig.Do(0, CombatAction.BlockUp);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            rig.Step(200);
            rig.Do(0, CombatAction.Attack); rig.Step(31);
            Assert.AreEqual(FighterPhase.Strike, rig.A.Phase);
            Assert.AreEqual(90, rig.A.Stamina, 1e-6);
        }

        [Test]
        public void GreatswordFeintIsCheapAndQuickensTheNext()
        {
            var rig = new Rig("yalanci-kilic");
            rig.Do(0, CombatAction.Attack); rig.Step(20); rig.Do(0, CombatAction.Cancel); rig.Step(2);
            Assert.AreEqual(95, rig.A.Stamina, 1e-6);
            rig.Do(0, CombatAction.Attack); rig.Step();
            Assert.AreEqual(33, rig.A.PhaseEnd - rig.A.PhaseStart);
        }

        [Test]
        public void DaggerStrikesFullAfterDodge()
        {
            var rig = new Rig("cali-bicagi", 4);
            rig.Do(0, CombatAction.Dodge); rig.Step(12); rig.Do(0, CombatAction.Attack); rig.Step(60);
            Assert.AreEqual(7, rig.Lost, 1e-6);
        }

        [Test]
        public void MaceTakesFortyFromBlocker()
        {
            var rig = new Rig("kursun-tokmak");
            rig.Do(1, CombatAction.BlockDown, 180); rig.Step(60);
            double before = rig.B.Stamina;
            rig.Do(0, CombatAction.Attack); rig.Step(37);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(40, before - rig.B.Stamina, 4); // blok tutarken azıcık dolar
        }

        [Test]
        public void SpearTipIsStrongAndBaseIsWeak()
        {
            var far = new Rig("uc-mizragi", 2.5); far.Light();
            var near = new Rig("uc-mizragi", 1.2); near.Light();
            Assert.AreEqual(16, far.Lost, 1e-6);
            Assert.AreEqual(4, near.Lost, 1e-6);
        }

        [Test]
        public void GloveWalksWhileStriking()
        {
            var rig = new Rig("kapan-eldiveni");
            rig.Do(0, CombatAction.Attack); rig.Step(5);
            Assert.AreEqual(0.7, rig.Sim.MoveScale(0), 1e-9);
            var sword = new Rig("yemin-kilici");
            sword.Do(0, CombatAction.Attack); sword.Step(5);
            Assert.AreEqual(0, sword.Sim.MoveScale(0), 0);
        }

        [Test]
        public void HalberdWaitsThenStrikesOnReleaseAndByItself()
        {
            var rig = new Rig("kapi-bekcisi", 6);
            rig.Do(0, CombatAction.AttackHold); rig.Step(42 + 24 + 30);
            Assert.IsTrue(rig.A.IsHolding);
            rig.Sim.Place(1, 0, 2, 180); rig.Step(3);
            Assert.AreEqual(32, rig.Lost, 1e-6);
            var tired = new Rig("kapi-bekcisi", 6);
            tired.Do(0, CombatAction.AttackHold); tired.Step(42 + 24 + 95);
            Assert.AreEqual(1, tired.Count(CombatEventKind.StrikeStarted));
        }

        [Test]
        public void WhipStaggersLongerInWindup()
        {
            var rig = new Rig("kirbac", 3);
            rig.Do(0, CombatAction.Attack); rig.Step(10); rig.Do(1, CombatAction.Attack, 180); rig.Step(21);
            Assert.AreEqual(FighterPhase.Staggered, rig.B.Phase);
            Assert.AreEqual(36, rig.B.PhaseEnd - rig.B.PhaseStart);
        }

        [Test]
        public void RapierLungeCostsTwenty()
        {
            var rig = new Rig("duello-meci", 3);
            rig.Do(0, CombatAction.Attack); rig.Do(0, CombatAction.Dodge); rig.Step(31);
            Assert.IsTrue(rig.A.IsDashing);
            Assert.AreEqual(80, rig.A.Stamina, 1e-6);
        }

        [Test]
        public void BowGrowsWithTension()
        {
            var quick = new Rig("seken-yay", 8); quick.Light(0, 8);
            var full = new Rig("seken-yay", 8);
            full.Do(0, CombatAction.AttackHold, 0, 8); full.Step(90); full.Do(0, CombatAction.AttackRelease); full.Step(60);
            Assert.AreEqual(10, quick.Lost, 1e-6);
            Assert.AreEqual(15, full.Lost, 1e-6);
        }

        [Test]
        public void CrossbowLoadsOnlyStandingAndHitResetsIt()
        {
            var rig = new Rig("kurmali-arbalet", 8);
            rig.Light(0, 8, 60);
            Assert.AreEqual(20, rig.Lost, 1e-6);
            Assert.AreEqual(0, rig.A.Ammo);
            rig.Walk = 0.01; rig.Step(200);
            Assert.AreEqual(0, rig.A.Ammo);
            rig.Walk = 0; rig.Step(60);
            Assert.IsTrue(rig.Sim.LoadFraction(0) > 0.5);
            rig.Sim.Place(1, rig.A.X, 1, 180); rig.Do(1, CombatAction.Attack, 180); rig.Step(32);
            Assert.AreEqual(0, rig.Sim.LoadFraction(0), 0.02);
            rig.Step(150);
            Assert.AreEqual(1, rig.A.Ammo);
        }

        [Test]
        public void MixedKnifeCutsNearAndThrowsFar()
        {
            var near = new Rig("suriken", 1.2); near.Light(0, 1.2, 40);
            Assert.AreEqual(0, near.Count(CombatEventKind.ShotFired));
            Assert.AreEqual(7, near.Lost, 1e-6);
            var far = new Rig("suriken", 6); far.Light(0, 6);
            Assert.AreEqual(4, far.Lost, 1e-6);
            var middle = new Rig("suriken", 2.2); middle.Light(0, 2.2);
            Assert.AreEqual(12, middle.Lost, 1e-6);
        }

        // ---- silahların özellikleri

        [Test]
        public void HeadsGrowDamageAndDeathResets()
        {
            var rig = new Rig("kelle-kilici");
            rig.Sim.Killed(0, 25);
            rig.Light();
            Assert.AreEqual(9 * 1.2, rig.Lost, 1e-6);
        }

        [Test]
        public void OathTargetTakesMoreOthersLess()
        {
            var rig = new Rig("yemin-kilici", 1.2, null, (1.2, 0));
            rig.Light(0);
            rig.Sim.Place(0, 0, 0, 90); rig.Light(90);
            Assert.AreEqual(9 * 1.2, rig.Lost, 1e-6);
            Assert.AreEqual(9 * 0.8, 100 - rig.C.Health, 1e-6);
        }

        [Test]
        public void TombstoneIsNotInterruptedAndCannotFeint()
        {
            var rig = new Rig("mezar-tasi");
            rig.Do(0, CombatAction.Attack); rig.Do(1, CombatAction.Attack, 180); rig.Step(35);
            Assert.AreEqual(FighterPhase.Windup, rig.A.Phase);
            rig.Do(0, CombatAction.Cancel); rig.Step(15);
            Assert.AreEqual(18, rig.Lost, 1e-6);
        }

        [Test]
        public void ExecutionerHitsWeakTargetsHarder()
        {
            var rig = new Rig("cellat-baltasi");
            rig.Light(); Assert.AreEqual(14, rig.Lost, 1e-6);
            rig.Rest();
            rig.Do(0, CombatAction.Attack); rig.Step(38);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0)); rig.Step(8);
            Assert.AreEqual(10 + 21, rig.Lost, 1e-6);
        }

        [Test]
        public void BushBladeAmbushesOnce()
        {
            var rig = new Rig("cali-bicagi");
            rig.Sim.SetCover(0, true); rig.Step(3); rig.Sim.SetCover(0, false);
            rig.Light(); Assert.AreEqual(22, rig.Lost, 1e-6);
            rig.Light(); Assert.AreEqual(29, rig.Lost, 1e-6);
        }

        [Test]
        public void PickpocketStealsOnlyFromBehind()
        {
            var rig = new Rig("yankesici");
            rig.Light(); Assert.AreEqual(0, rig.Count(CombatEventKind.Stole));
            rig.Sim.Place(1, 0, 1.2, 0); rig.Light(); Assert.AreEqual(1, rig.Count(CombatEventKind.Stole));
            rig.Sim.Place(1, 0, 1.2, 0); rig.Light(); Assert.AreEqual(1, rig.Count(CombatEventKind.Stole));
        }

        [Test]
        public void LeadMaceDrainsStamina()
        {
            var rig = new Rig("kursun-tokmak");
            rig.Do(0, CombatAction.Attack); rig.Step(37);
            Assert.AreEqual(80, rig.B.Stamina, 1e-6);
        }

        [Test]
        public void TrapGloveThrowsTheDeflectedBehind()
        {
            var rig = new Rig("kapan-eldiveni");
            rig.Do(1, CombatAction.Attack, 180); rig.Step(25); rig.Do(0, CombatAction.BlockDown, 0); rig.Step(60);
            Assert.AreEqual(-2, rig.B.Z, 0.3);
        }

        [Test]
        public void DuelRapierRewardsTheLunge()
        {
            var rig = new Rig("duello-meci", 3);
            rig.Lunge(70); double first = rig.Lost;
            Assert.AreEqual(8, first, 1e-6);
            rig.Sim.Place(1, rig.A.X, rig.A.Z + 1.5, 180);
            rig.Light(0, 0, 40);
            Assert.AreEqual(13, rig.Lost - first, 1e-6);
        }

        [Test]
        public void NeedlesPopOnLunge()
        {
            var rig = new Rig("igne");
            rig.Pushes = false;
            rig.Light(); rig.Light();
            Assert.AreEqual(2, rig.Sim.StuckIn(0, 1));
            rig.Lunge();
            Assert.AreEqual(6 + 6 + 6 + 12, rig.Lost, 1e-6);
            Assert.AreEqual(0, rig.Sim.StuckIn(0, 1));
        }

        [Test]
        public void TwinBladesHitTwiceAndDeflectStopsOnlyFirst()
        {
            var rig = new Rig("ates-ve-buz");
            rig.Light(); Assert.AreEqual(5 + 9, rig.Lost, 1e-6);
            rig.Rest();
            rig.Do(0, CombatAction.Attack); rig.Step(25); rig.Do(1, CombatAction.BlockDown, 180); rig.Step(40);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Deflected));
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
        }

        [Test]
        public void ScytheReapsAroundAndKillsGiveSpeed()
        {
            var rig = new Rig("ekin-tirpani", 3, null, (0, -3));
            rig.Light(); Assert.AreEqual(12, rig.Lost, 1e-6); Assert.AreEqual(88, rig.C.Health, 1);
            for (int i = 0; i < 5; i++) rig.Sim.Killed(0, 1);
            Assert.AreEqual(1.15, rig.A.Stats.MoveSpeed, 1e-6);
        }

        [Test]
        public void BannerHelpsUntilAnEnemyUprootsIt()
        {
            var rig = new Rig("sancak-mizragi", 6);
            rig.Heavy(0, 2, 30);
            Assert.AreEqual(1, rig.Field.Planted.Count);
            Assert.IsTrue(rig.A.IsWeaponAway);
            Assert.AreEqual(1.3, rig.A.Stats.StaminaRegen, 1e-6);
            rig.Sim.Place(1, rig.Field.Planted[0].X, rig.Field.Planted[0].Z + 0.5, 180); rig.Step(2);
            Assert.AreEqual(0, rig.Field.Planted.Count);
            Assert.IsFalse(rig.A.IsWeaponAway);
        }

        [Test]
        public void SickleHarvestsPoison()
        {
            var rig = new Rig("hasat-oragi");
            rig.Sim.SetStats(0, new FighterStats { VenomShare = 1 });
            rig.Light(); Assert.IsTrue(rig.B.Effects.Count > 0);
            rig.Do(0, CombatAction.AttackHold); rig.Step(30);
            double before = rig.Lost;
            rig.Step(37); // ağır darbe indi
            Assert.IsTrue(rig.Lost - before > 14);
            Assert.IsTrue(rig.B.Effects.Count <= 1); // yalnız yeni darbenin zehri
        }

        [Test]
        public void ChainBindsBothUntilDodge()
        {
            var rig = new Rig("zincir-orak");
            rig.Heavy(0, 0, 10);
            Assert.IsTrue(rig.Sim.TryTether(0, out _, out double z, out double length, out int other));
            Assert.AreEqual(1, other); Assert.AreEqual(5, length, 0); Assert.AreEqual(rig.B.Z, z, 0.5);
            Assert.IsTrue(rig.Sim.TryTether(1, out _, out _, out _, out _));
            rig.Step(60);
            double before = rig.B.Stamina;
            rig.Do(1, CombatAction.Dodge, 90); rig.Step();
            Assert.AreEqual(50, before - rig.B.Stamina, 1e-6);
            Assert.IsFalse(rig.Sim.TryTether(0, out _, out _, out _, out _));
        }

        [Test]
        public void SpinningChainStopsShotsForFree()
        {
            var rig = new Rig("donen-zincir", 8);
            rig.Sim.SetWeapons(1, Get("seken-yay"), null); rig.Step(40);
            rig.Do(0, CombatAction.BlockDown); rig.Step(60);
            double before = rig.A.Stamina;
            rig.Do(1, CombatAction.Attack, 180, 8); rig.Step(60);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
            Assert.AreEqual(100, rig.A.Health, 0);
            Assert.IsTrue(rig.A.Stamina >= before);
        }

        [Test]
        public void NecromancerRaisesAtMostThree()
        {
            var rig = new Rig("olu-cagiran", 20);
            for (int i = 0; i < 4; i++) rig.Field.AddCorpse(0, i * 0.5, 2);
            for (int i = 0; i < 4; i++) rig.Light(0, 2);
            Assert.AreEqual(3, rig.Field.Minions.Count);
            Assert.AreEqual(0, rig.Lost, 0);
            rig.Sim.Place(1, 0, 4, 180); rig.Step(150);
            Assert.IsTrue(rig.Lost > 0);
        }

        [Test]
        public void StaffIsPlantedAndComesBack()
        {
            var rig = new Rig("emanet-asa", 20);
            rig.Heavy(0, 6, 20);
            Assert.IsTrue(rig.A.IsPlanted);
            Assert.AreEqual(6, rig.A.PlantZ, 0.5);
            rig.Step(13 * 60);
            Assert.IsFalse(rig.A.IsPlanted || rig.A.IsWeaponAway);
        }

        [Test]
        public void HornEmpowersThreeHitsAndSurvivesSwap()
        {
            var rig = new Rig("savas-borusu", 6, "yemin-kilici");
            rig.Light(); Assert.AreEqual(1.15, rig.A.Stats.MeleeDamage, 1e-6);
            rig.Swap(20); Assert.AreEqual(1.15, rig.A.Stats.MeleeDamage, 1e-6);
            for (int i = 0; i < 3; i++) rig.Sim.CountHit(0);
            Assert.AreEqual(1, rig.A.Stats.MeleeDamage, 1e-6);
        }

        [Test]
        public void StoneDrumSoftensOneHit()
        {
            var rig = new Rig("tas-davul", 6);
            rig.Light(); rig.Sim.Place(1, 0, 1, 180);
            rig.Do(1, CombatAction.Attack, 180); rig.Step(35);
            Assert.AreEqual(12 * 0.6, 100 - rig.A.Health, 0.1);
            Assert.AreEqual(1, rig.A.Stats.DamageTaken, 1e-6);
        }

        [Test]
        public void LullabyWeakensFoes()
        {
            var rig = new Rig("ninni-flutu", 3);
            rig.Light(); Assert.AreEqual(0.8, rig.B.Stats.MeleeDamage, 1e-6);
        }

        [Test]
        public void WhipTaxesTheBlock()
        {
            var rig = new Rig("kirbac", 3);
            rig.Light(); rig.Light();
            double before = rig.B.Stamina;
            rig.Do(1, CombatAction.BlockDown, 180); rig.Step();
            rig.Do(1, CombatAction.BlockUp); rig.Step();
            Assert.AreEqual(10 + 10, before - rig.B.Stamina, 1);
        }

        [Test]
        public void ScatteredKnivesComeBackStronger()
        {
            var rig = new Rig("sacilan-bicaklar", 6);
            rig.Light(0, 6); Assert.AreEqual(7, rig.Lost, 1e-6);
            Assert.AreEqual(2, rig.A.Ammo);
            DroppedWeapon d = rig.Field.Dropped[0];
            rig.Sim.Place(0, d.X, d.Z - 0.5, 0); rig.Step(2);
            Assert.AreEqual(3, rig.A.Ammo);
            rig.Sim.Place(1, rig.A.X, rig.A.Z + 5, 180); rig.Light(0, 6);
            Assert.AreEqual(19, rig.Lost, 1e-6);
        }

        [Test]
        public void ChakramJumpsToTwoMoreAndReturns()
        {
            var rig = new Rig("cember-bicak", 5, null, (3, 5), (3, 8));
            rig.Light(0, 5, 200);
            Assert.AreEqual(9, rig.Lost, 1e-6);
            Assert.AreEqual(91, rig.C.Health, 2); Assert.AreEqual(91, rig.Sim.Fighters[3].Health, 2);
            Assert.IsFalse(rig.A.IsWeaponAway);
        }

        [Test]
        public void KunaiLeapsToTheStuckTarget()
        {
            var rig = new Rig("kunai", 7);
            rig.Light(0, 7, 70); Assert.AreEqual(8, rig.Lost, 1e-6);
            rig.Heavy(0, 7, 30);
            Assert.AreEqual(1, rig.B.Z - rig.A.Z, 0.5);
            Assert.AreEqual(8 + 14, rig.Lost, 1e-6);
        }

        /// <summary>B, A'ya vurur; A önceden blok tutar. Darbe 12.</summary>
        private static void BlockOne(Rig rig, bool lastMoment)
        {
            if (!lastMoment) { rig.Do(0, CombatAction.BlockDown); rig.Step(40); }
            rig.Do(1, CombatAction.Attack, 180);
            for (int i = 0; i < 60 && rig.B.Phase != FighterPhase.Strike; i++)
            {
                if (lastMoment && rig.B.Phase == FighterPhase.Windup && rig.B.PhaseEnd - rig.Sim.Tick == 4) rig.Do(0, CombatAction.BlockDown);
                rig.Step();
            }
            rig.Step(60);
            rig.Do(0, CombatAction.BlockUp);
            rig.Step(5);
        }

        [TestCase(false, 6)] [TestCase(true, 12)]
        public void SpikedShieldReturnsTheBlow(bool lastMoment, double back)
        {
            var rig = new Rig("dikenli-kalkan");
            BlockOne(rig, lastMoment);
            Assert.AreEqual(back, rig.Lost, 1e-6);
            Assert.AreEqual(100, rig.A.Health, 1e-6);
            Assert.AreEqual(0, rig.A.Charge, 1e-6); // dönen birikmez
            Assert.AreEqual(1, rig.Count(CombatEventKind.Reflected));
        }

        [Test]
        public void SpikedShieldStoresArrowsInsteadOfReturningThem()
        {
            var rig = new Rig("dikenli-kalkan");
            rig.Do(0, CombatAction.BlockDown); rig.Step(40);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 5)); rig.Step();
            Assert.AreEqual(0, rig.Lost, 1e-6);
            Assert.AreEqual(5, rig.A.Charge, 1e-6);
            rig.Do(0, CombatAction.BlockUp); rig.Step(5);
            rig.Light();
            Assert.AreEqual(8 + 5, rig.Lost, 1e-6);
            Assert.AreEqual(0, rig.A.Charge, 1e-6);
        }

        [Test]
        public void SpikedShieldReturnsACreatureBlow()
        {
            var rig = new Rig("dikenli-kalkan", 8);
            rig.Do(0, CombatAction.BlockDown); rig.Step(40);
            rig.Sim.Report(new RangedHit(RangedKind.Creature, 0, 0, 0, 2, 10, source: ~7)); rig.Step();
            Assert.AreEqual(1, rig.Sim.Reflections.Count);
            Assert.IsTrue(rig.Sim.Reflections[0].Defender == 0 && rig.Sim.Reflections[0].Source == ~7);
            Assert.AreEqual(5, rig.Sim.Reflections[0].Damage, 1e-6);
            rig.Step();
            Assert.AreEqual(0, rig.Sim.Reflections.Count);
        }

        [Test]
        public void ShieldStoresBlowsThenFades()
        {
            var rig = new Rig("firlatilan-kalkan");
            BlockOne(rig, false);
            Assert.AreEqual(6, rig.A.Charge, 1e-6);
            rig.Light();
            Assert.AreEqual(10 + 6, rig.Lost, 1e-6);
            rig.Do(0, CombatAction.BlockDown); rig.Step(40);
            for (int i = 0; i < 6; i++) { rig.Sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 5)); rig.Step(); }
            Assert.AreEqual(20, rig.A.Charge, 1e-6); // en çok
            rig.Step(355); Assert.AreEqual(20, rig.A.Charge, 1e-6);
            rig.Step(10); Assert.AreEqual(0, rig.A.Charge, 1e-6);
        }

        /// <summary>Kalkan havadayken de, düştükten sonra da zıplanır; kimseye değmesi gerekmez.</summary>
        [TestCase(8, 2.5)] [TestCase(90, 8)]
        public void ThrownShieldIsJumpedTo(int wait, double atLeast)
        {
            var rig = new Rig("firlatilan-kalkan", 9, null, (1.5, 8), (4, 8));
            rig.Sim.Place(3, 4, 8, 180);
            rig.Do(0, CombatAction.AttackHold);
            for (int i = 0; i < 120 && !rig.A.IsWeaponAway; i++) rig.Step();
            rig.Do(0, CombatAction.AttackRelease); rig.Step(wait);
            Assert.AreEqual(0, rig.Lost, 1e-6); // uçan kalkan vurmaz
            rig.Do(0, CombatAction.AttackHold); rig.Step(2);
            Assert.IsTrue(rig.A.IsJumping);
            rig.Step(13);
            Assert.AreEqual(0, rig.Lost, 1e-6); // zıplarken de vurmaz
            rig.Step(60);
            Assert.IsTrue(rig.A.Z >= atLeast - 0.2 && rig.A.Z < 8.3);
            Assert.IsFalse(rig.A.IsWeaponAway);
            Assert.AreEqual(0, rig.Thrown.Flying.Count);
            if (wait < 90) return;
            Assert.AreEqual(14, rig.Lost, 1e-6);
            Assert.AreEqual(86, rig.C.Health, 1e-6);
            Assert.AreEqual(100, rig.Sim.Fighters[3].Health, 1e-6); // 2 m'nin dışında
        }

        [Test]
        public void LandingSpendsTheStoredPowerOnEveryone()
        {
            var rig = new Rig("firlatilan-kalkan", 9, null, (1.5, 8));
            rig.Do(0, CombatAction.BlockDown); rig.Step(40);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 1, 0, 0, 5)); rig.Step();
            rig.Do(0, CombatAction.BlockUp); rig.Step(5);
            rig.Heavy(0, 8, 50);
            rig.Do(0, CombatAction.AttackHold); rig.Step(60);
            Assert.AreEqual(14 + 5, rig.Lost, 1e-6);
            Assert.AreEqual(100 - 19, rig.C.Health, 1e-6);
        }

        [Test]
        public void ThrownShieldLeavesItsOwnerOpenAndComesBack()
        {
            var rig = new Rig("firlatilan-kalkan", 20);
            rig.Heavy(0, 8, 60);
            Assert.IsTrue(rig.A.IsWeaponAway && rig.Thrown.Flying[0].IsResting);
            rig.Do(0, CombatAction.BlockDown); rig.Step(30);
            Assert.IsFalse(rig.A.IsBlocking);
            rig.Step(260);
            Assert.IsFalse(rig.A.IsWeaponAway);
            Assert.IsTrue(rig.A.IsBlocking); // tuş hâlâ basılı, kalkan elde
        }

        /// <summary>Saplandıktan sonra, hazırlıkta ya da atılma sürerken kaçan hedefin son yerine gidilir.</summary>
        [TestCase(0, 90)] [TestCase(0, 0)] [TestCase(40, 90)] [TestCase(40, 0)] [TestCase(-1, 90)] [TestCase(-1, 0)] [TestCase(-1, 270)]
        public void KunaiFollowsATargetThatDodges(int wait, double away)
        {
            var rig = new Rig("kunai", 7);
            rig.Light(0, 7, 70);
            if (wait == 0) { rig.Do(1, CombatAction.Dodge, away); rig.Step(35); }
            rig.Do(0, CombatAction.AttackHold, 0, 7);
            if (wait > 0) { rig.Step(wait); rig.Do(1, CombatAction.Dodge, away); }
            for (int i = 0; i < 150 && rig.A.Phase != FighterPhase.Strike; i++) rig.Step();
            Assert.IsTrue(rig.A.IsLeaping);
            if (wait < 0) { rig.Step(3); rig.Do(1, CombatAction.Dodge, away); }
            for (int i = 0; i < 60 && rig.A.Phase == FighterPhase.Strike; i++) rig.Step();
            double dx = rig.B.X - rig.A.X, dz = rig.B.Z - rig.A.Z;
            Assert.IsTrue(Math.Abs(rig.B.X) > 2.5 || rig.B.Z > 9.5); // gerçekten kaçtı
            Assert.AreEqual(1, Math.Sqrt(dx * dx + dz * dz), 0.4);
        }

        /// <summary>Misafir hedefi oda sahibinden öğrenir ve kendi ekranında da ona atılır.</summary>
        [Test]
        public void GuestLeapsToTheStuckTargetToo()
        {
            var rig = new Rig("kunai", 7);
            rig.Light(0, 7, 70);
            var guest = new CombatSim(new CombatSettings()) { IsMirror = true };
            guest.Add(0, 0, 0); guest.Add(3, 7, 180);
            guest.SetWeapons(0, Get("kunai"), null);
            var state = new FighterState();
            rig.Sim.Capture(0, state);
            guest.Restore(0, state, guest.Tick - rig.Sim.Tick, true);
            guest.Submit(new CombatCommand(guest.Tick, 0, CombatAction.AttackHold, 0, 0, 7));
            Fighter me = guest.Fighters[0];
            bool leapt = false;
            for (int i = 0; i < 160; i++)
            {
                double speed = guest.ForcedSpeed(0) / CombatSim.TicksPerSecond, angle = guest.ForcedDirection(0) * Math.PI / 180;
                guest.Place(0, me.X + Math.Sin(angle) * speed, me.Z + Math.Cos(angle) * speed, me.Facing);
                guest.StepMirror(0);
                leapt |= me.IsLeaping;
            }
            Assert.IsTrue(leapt);
            Assert.AreEqual(1, Math.Sqrt((3 - me.X) * (3 - me.X) + (7 - me.Z) * (7 - me.Z)), 0.4);
        }

        [Test]
        public void RicochetBouncesOnceAndHitsHarder()
        {
            var rig = new Rig("seken-yay", 1.2);
            rig.World.Solid = (x, z) => z > 6;
            rig.Sim.Place(1, 4, 2, 180);
            double aim = Math.Atan2(2, 5) * 180 / Math.PI; // duvara çarpıp geri döner
            rig.Light(aim, 9);
            Assert.AreEqual(1, rig.Count(FieldEventKind.Bounced));
            Assert.AreEqual(16, rig.Lost, 1e-6);
        }

        [Test]
        public void StuckArrowsPopWithTheOtherHand()
        {
            var rig = new Rig("igneli-yay", 6, "yemin-kilici");
            rig.Light(0, 6); rig.Light(0, 6);
            Assert.AreEqual(2, rig.Sim.StuckIn(0, 1));
            rig.Swap(); rig.Sim.Place(1, rig.A.X, rig.A.Z + 1.2, 180);
            double before = rig.Lost;
            rig.Light();
            Assert.AreEqual(9 * 1.2 + 12, rig.Lost - before, 1e-6);
        }

        [Test]
        public void StakePinsAgainstAWall()
        {
            var open = new Rig("kazik-arbaleti", 5); open.Light(0, 5, 50);
            Assert.IsTrue(open.B.Z > 7);
            var wall = new Rig("kazik-arbaleti", 5); wall.World.Solid = (x, z) => z > 6.5; wall.Light(0, 5, 50);
            Assert.AreEqual(FighterPhase.Staggered, wall.B.Phase);
            Assert.AreEqual(60, wall.B.PhaseEnd - wall.B.PhaseStart);
            Assert.IsTrue(wall.B.Z < 6.3);
        }

        [Test]
        public void ShieldedCrossbowTakesOneBlowWhileLoading()
        {
            var rig = new Rig("siperli-arbalet", 8);
            rig.Light(0, 8, 70); rig.Sim.Place(1, 0, 1.2, 180);
            rig.Do(1, CombatAction.Attack, 180); rig.Step(31);
            Assert.AreEqual(100, rig.A.Health, 0);
            Assert.AreEqual(1, rig.Count(CombatEventKind.Blocked));
        }

        [Test]
        public void RepeaterFiresThree()
        {
            var rig = new Rig("tekrarli-tufek", 8);
            rig.Light(0, 8, 90);
            Assert.AreEqual(3, rig.Count(CombatEventKind.ShotFired));
            Assert.AreEqual(24, rig.Lost, 1e-6);
            Assert.AreEqual(0, rig.A.Ammo);
        }

        [Test]
        public void BlunderbussThrowsItsOwnerBack()
        {
            var rig = new Rig("geri-tepen", 4);
            rig.Light(0, 4);
            Assert.AreEqual(22, rig.Lost, 1e-6);
            Assert.AreEqual(-3, rig.A.Z, 0.2);
        }

        [Test]
        public void ThirdDartSleepsAndDamageWakes()
        {
            var rig = new Rig("uyku-dikeni", 8);
            rig.Light(0, 8, 70); rig.Light(0, 8, 70);
            Assert.AreEqual(0, rig.Count(CombatEventKind.Slept));
            rig.Light(0, 8, 55);
            Assert.IsTrue(rig.B.IsAsleep);
            rig.Sim.Report(new RangedHit(RangedKind.Arrow, 0, 1, 0, 0)); rig.Step();
            Assert.IsFalse(rig.B.IsAsleep);
        }

        [Test]
        public void ThirdNumbingDartLocksTheDodge()
        {
            var rig = new Rig("felc-dikeni", 8);
            for (int i = 0; i < 3; i++) rig.Light(0, 8, 65);
            rig.Do(1, CombatAction.Dodge, 90); rig.Step(3);
            Assert.IsFalse(rig.B.Phase == FighterPhase.Dodge);
            rig.Step(90); rig.Do(1, CombatAction.Dodge, 90); rig.Step(3);
            Assert.AreEqual(FighterPhase.Dodge, rig.B.Phase);
        }

        [Test]
        public void MortarFliesOverWallsButNotClose()
        {
            var rig = new Rig("kusatma-havani", 10); rig.World.Solid = (x, z) => z > 4 && z < 6;
            rig.Light(0, 10, 110); Assert.AreEqual(30, rig.Lost, 1e-6);
            var near = new Rig("kusatma-havani", 3); near.Light(0, 3, 110); Assert.AreEqual(0, near.Lost, 0);
        }

        [Test]
        public void OilSlowsThenBurns()
        {
            var rig = new Rig("yag-tulumu", 5);
            rig.Light(0, 5, 80);
            Assert.AreEqual(0.6, rig.B.Stats.MoveSpeed, 1e-6);
            Assert.AreEqual(0, rig.Lost, 0);
            rig.Field.Ignite(0, 5, 0.5); rig.Step(60);
            Assert.IsTrue(rig.Lost >= 4);
            rig.Step(240); Assert.AreEqual(0, rig.Field.Zones.Count);
        }

        [Test]
        public void ThreePagesOnOneTarget()
        {
            var rig = new Rig("uc-sayfa", 6);
            for (int i = 0; i < 3; i++) rig.Light(0, 6, 80);
            Assert.AreEqual(24 + 14, rig.Lost, 2);
            rig.Do(0, CombatAction.Attack, 0, 6); rig.Step(10); rig.Do(0, CombatAction.Cancel); rig.Step(2);
            Assert.AreEqual(1, rig.A.Page);
        }

        [Test]
        public void JavelinsAreThrownSlowAndRunOut()
        {
            var rig = new Rig("av-ciriti", 8);
            rig.Heavy(0, 8); Assert.AreEqual(18, rig.Lost, 1e-6);
            Assert.AreEqual(0.7, rig.B.Stats.MoveSpeed, 1e-6);
            rig.Step(120); rig.Heavy(0, 8); rig.Step(120); rig.Heavy(0, 8);
            Assert.AreEqual(0, rig.A.Ammo);
            Assert.AreEqual(new CombatSettings().Fists.Range, rig.Sim.StrikeRange(0), 1e-9);
        }

        [Test]
        public void RattleStopsHiding()
        {
            var rig = new Rig("cingirakli-yay", 8);
            rig.Light(0, 8); rig.Sim.SetCover(1, true); rig.Step(5);
            Assert.IsFalse(rig.B.IsHidden);
            rig.Step(8 * 60); Assert.IsTrue(rig.B.IsHidden);
        }

        [Test]
        public void CreaturesAreHitByShotsWithTheSameRules()
        {
            var rig = new Rig("uyku-dikeni", 20);
            rig.World.List.Add(new FieldCreature(~3, 0, 8, 0.5));
            rig.Light(0, 8);
            Assert.AreEqual(1, rig.Hits.Count);
            FieldHit h = rig.Hits[0];
            Assert.AreEqual(~3, h.Target); Assert.IsTrue(h.IsShot);
            double sleep = 0;
            for (int i = 0; i < 3; i++) sleep = rig.Sim.TouchCreature(0, new HitTarget { Id = ~3, X = 0, Z = 8 }, h.Weapon, h.Damage).Sleep;
            Assert.AreEqual(1, sleep, 0);
        }
    }
}
