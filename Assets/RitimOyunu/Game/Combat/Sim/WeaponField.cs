using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Haritadaki vurulabilir yaratık; Id dövüşçülerle karışmasın diye ~Id'dir.</summary>
    public readonly struct FieldCreature
    {
        public readonly int Id;
        public readonly double X, Z, Radius;
        /// <summary>Bir oyuncunun taretiyse sahibi, değilse -1. Dost taretlere silahlar değmez.</summary>
        public readonly int Owner;
        public readonly FieldKind Kind;
        public FieldCreature(int id, double x, double z, double radius, int owner = -1, FieldKind kind = FieldKind.Creature) { Id = id; X = x; Z = z; Radius = radius; Owner = owner; Kind = kind; }
    }

    /// <summary>Structure: sur ya da bina. Kemikler tarete ve yapıya da saplanır; ikisinden de can gelmez, yıkılınca kıymık sıçramaz.</summary>
    public enum FieldKind { Creature, Turret, Structure }

    /// <summary>Silah alanının haritadan öğrendikleri. Uzunluklar metre.</summary>
    public interface IFieldWorld
    {
        /// <summary>Bu noktada mermiyi durduran bir engel var mı? Atan bir taretse owner onun TargetId'sidir.</summary>
        bool IsSolid(int owner, double x, double z);
        IReadOnlyList<FieldCreature> Creatures { get; }
    }

    /// <summary>Havadaki mermi, bıçak ya da şişe.</summary>
    public sealed class WeaponShot
    {
        public int Owner { get; internal set; }
        public WeaponSettings Weapon { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double PreviousX { get; internal set; }
        public double PreviousZ { get; internal set; }
        public double DirectionX { get; internal set; }
        public double DirectionZ { get; internal set; }
        public double Travelled { get; internal set; }
        public DamageElement Element { get; internal set; }
        public bool HasBounced { get; internal set; }
        /// <summary>Sahibine dönüyor; artık kimseye değmez.</summary>
        public bool IsReturning { get; internal set; }
        /// <summary>Lob'da düşeceği yer ve uçuşun neresinde olduğu, 0-1.</summary>
        public double TargetX { get; internal set; }
        public double TargetZ { get; internal set; }
        public double Progress { get; internal set; }

        internal double Damage, Range, StartX, StartZ;
        internal int Bounces, Jumps, Start;
        internal readonly HashSet<int> Struck = new HashSet<int>();
    }

    /// <summary>Yerdeki yağ; ateş değince yanar.</summary>
    public sealed class WeaponZone
    {
        public int Owner { get; internal set; }
        public WeaponSettings Weapon { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double Radius { get; internal set; }
        public bool IsBurning { get; internal set; }
        public int StartTick { get; internal set; }
        public int EndTick { get; internal set; }
        internal int NextBurn;
    }

    /// <summary>Yere dikili sancak ya da asa.</summary>
    public sealed class PlantedWeapon
    {
        public int Owner { get; internal set; }
        public WeaponSettings Weapon { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public int EndTick { get; internal set; }
    }

    /// <summary>Yerde duran, üstünden geçince geri alınan silah.</summary>
    public sealed class DroppedWeapon
    {
        public int Owner { get; internal set; }
        public WeaponSettings Weapon { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        internal int EndTick;
    }

    public sealed class Corpse
    {
        public int Kind { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        internal int EndTick;
    }

    /// <summary>Kaldırılmış ölü: sahibinin yanında yürür, en yakın düşmana vurur.</summary>
    public sealed class Minion
    {
        public int Owner { get; internal set; }
        public WeaponSettings Weapon { get; internal set; }
        /// <summary>Kaldırıldığı yaratığın türü; yalnız görünüşü belirler.</summary>
        public int Kind { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double PreviousX { get; internal set; }
        public double PreviousZ { get; internal set; }
        public int EndTick { get; internal set; }
        public int StrikeTick { get; internal set; } = Fighter.Never;
    }

    /// <summary>Alanın bir yaratığa değdiği; sonucunu harita uygular.</summary>
    public readonly struct FieldHit
    {
        public readonly int Owner, Target;
        public readonly WeaponSettings Weapon;
        public readonly double Damage;
        public readonly DamageElement Element;
        public readonly double DirectionX, DirectionZ;
        /// <summary>Merminin kendisi değdi: silahın isabet özellikleri de işler.</summary>
        public readonly bool IsShot;
        public readonly bool IsPinned;
        /// <summary>Yalnız yavaşlatır, vurmaz.</summary>
        public readonly bool IsSoak;

        public FieldHit(int owner, int target, WeaponSettings weapon, double damage, DamageElement element, double directionX, double directionZ, bool isShot = false, bool isPinned = false, bool isSoak = false)
        {
            Owner = owner; Target = target; Weapon = weapon; Damage = damage; Element = element;
            DirectionX = directionX; DirectionZ = directionZ; IsShot = isShot; IsPinned = isPinned; IsSoak = isSoak;
        }
    }

    public enum FieldEventKind { Burst, Bounced, Ignited, Soaked, Dropped, Raised, NothingToRaise, Uprooted, MinionStruck, MinionLost, Chained }

    public readonly struct FieldEvent
    {
        public readonly FieldEventKind Kind;
        public readonly int Owner;
        public readonly double X, Z;
        public readonly WeaponSettings Weapon;
        public FieldEvent(FieldEventKind kind, int owner, double x, double z, WeaponSettings weapon = null) { Kind = kind; Owner = owner; X = x; Z = z; Weapon = weapon; }
    }

    /// <summary>
    /// Silahlardan çıkan her şey: mermiler, yağ, dikilen sancak ve asa, yerdeki ciritler, kaldırılan ölüler. CombatSim'in Step'inden
    /// sonra, her tikte bir kez Step çağrılır. Dövüşçülere değeni CombatSim'e, yaratıklara değeni Hits ile haritaya bildirir.
    /// Misafirde aynı uçuş yalnız görüntüdür: simülasyonu darbe çözmez.
    /// </summary>
    public sealed class WeaponField
    {
        private const double Start = 0.5, CatchRange = 0.6, PickRange = 1, UprootRange = 1, Stride = 0.2;
        private const double DropTime = 25, CorpseTime = 40, ReturnSpeed = 16;
        private const double MinionSpeed = 4, MinionSight = 9, MinionLeash = 14, MinionReach = 1.3, MinionRest = 1.1;
        /// <summary>Yerdeki yağın etkisi bu aralıkla yenilenir.</summary>
        private const int SoakEvery = 12;

        private readonly CombatSim _sim;
        private readonly IFieldWorld _world;
        private readonly List<WeaponShot> _shots = new List<WeaponShot>();
        private readonly List<WeaponZone> _zones = new List<WeaponZone>();
        private readonly List<PlantedWeapon> _planted = new List<PlantedWeapon>();
        private readonly List<DroppedWeapon> _dropped = new List<DroppedWeapon>();
        private readonly List<Corpse> _corpses = new List<Corpse>();
        private readonly List<Minion> _minions = new List<Minion>();
        private readonly List<FieldHit> _hits = new List<FieldHit>();
        private readonly List<FieldEvent> _events = new List<FieldEvent>();

        public WeaponField(CombatSim sim, IFieldWorld world)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public IReadOnlyList<WeaponShot> Shots => _shots;
        public IReadOnlyList<WeaponZone> Zones => _zones;
        public IReadOnlyList<PlantedWeapon> Planted => _planted;
        public IReadOnlyList<DroppedWeapon> Dropped => _dropped;
        public IReadOnlyList<Corpse> Corpses => _corpses;
        public IReadOnlyList<Minion> Minions => _minions;
        /// <summary>Son adımda yaratıklara değenler.</summary>
        public IReadOnlyList<FieldHit> Hits => _hits;
        public IReadOnlyList<FieldEvent> Events => _events;

        private int Tick => _sim.Tick;

        public void Step()
        {
            _hits.Clear();
            _events.Clear();
            for (int i = _shots.Count - 1; i >= 0; i--) if (!Fly(_shots[i])) _shots.RemoveAt(i);
            for (int i = _zones.Count - 1; i >= 0; i--) if (!Spread(_zones[i])) _zones.RemoveAt(i);
            for (int i = _planted.Count - 1; i >= 0; i--) if (!Stand(_planted[i])) _planted.RemoveAt(i);
            for (int i = _dropped.Count - 1; i >= 0; i--) if (!Lie(_dropped[i])) _dropped.RemoveAt(i);
            for (int i = _minions.Count - 1; i >= 0; i--) if (!March(_minions[i])) _minions.RemoveAt(i);
            _corpses.RemoveAll(c => Tick >= c.EndTick);
            AutoStrike();
            foreach (CombatEvent happened in _sim.Events)
                if (happened.Kind == CombatEventKind.ShotFired) Fire(happened.Actor);
                else if (happened.Kind == CombatEventKind.Acted) Act(happened.Actor);
        }

        // ---- mermi

        /// <summary>Mermiyi çıkarır. Misafir, başkasınınkini oda sahibinin bildirmesiyle başlatır.</summary>
        public void Fire(int owner)
        {
            Fighter fighter = _sim.Fighters[owner];
            WeaponSettings weapon = fighter.Weapon;
            if (weapon == null || weapon.Shot != ShotKind.Straight && weapon.Shot != ShotKind.Lob) return;
            double damage = _sim.ShotPower(fighter, weapon);
            int count = Math.Max(1, weapon.ShotCount);
            for (int i = 0; i < count; i++)
            {
                double angle = (fighter.ActionDirection + (count > 1 ? weapon.ShotArc * (i / (count - 1.0) - 0.5) : 0)) * Math.PI / 180;
                var shot = new WeaponShot
                {
                    Owner = owner, Weapon = weapon, Damage = damage, Element = fighter.ShotElement, DirectionX = Math.Sin(angle), DirectionZ = Math.Cos(angle),
                    Range = weapon.ShotRange * (1 + (weapon.TensionRange - 1) * fighter.ShotTension), Bounces = weapon.WallBounces, Jumps = weapon.ChainTargets, Start = Tick
                };
                bool lob = weapon.Shot == ShotKind.Lob;
                shot.X = shot.PreviousX = fighter.X + (lob ? 0 : shot.DirectionX * Start);
                shot.Z = shot.PreviousZ = fighter.Z + (lob ? 0 : shot.DirectionZ * Start);
                shot.Travelled = Start;
                double far = Math.Max(weapon.ShotMinRange, Math.Min(weapon.ShotRange, fighter.AimDistance));
                shot.TargetX = fighter.X + shot.DirectionX * far;
                shot.TargetZ = fighter.Z + shot.DirectionZ * far;
                shot.StartX = fighter.X;
                shot.StartZ = fighter.Z;
                _shots.Add(shot);
            }
        }

        private bool Fly(WeaponShot shot)
        {
            shot.PreviousX = shot.X;
            shot.PreviousZ = shot.Z;
            if (shot.Weapon.Shot == ShotKind.Lob) return Arc(shot);
            if (shot.IsReturning) return ComeBack(shot);
            double left = shot.Weapon.ShotSpeed / CombatSim.TicksPerSecond;
            while (left > 1e-9)
            {
                double step = Math.Min(Stride, left);
                left -= step;
                double x = shot.X + shot.DirectionX * step, z = shot.Z + shot.DirectionZ * step;
                if (_world.IsSolid(shot.Owner, x, z))
                {
                    if (shot.Bounces > 0 && Bounce(shot, x, z)) continue;
                    return Land(shot);
                }
                shot.X = x;
                shot.Z = z;
                shot.Travelled += step;
                if (Meet(shot)) return shot.Jumps > 0 && Jump(shot) || Land(shot);
                if (shot.Travelled >= shot.Range) return Land(shot);
            }
            return true;
        }

        /// <summary>İlk değdiğine vurur.</summary>
        private bool Meet(WeaponShot shot)
        {
            WeaponSettings weapon = shot.Weapon;
            foreach (Fighter target in _sim.Fighters)
            {
                if (!_sim.CanHarm(shot.Owner, target.Id) || !_sim.CanBeHit(target.Id) || Gap(shot.X, shot.Z, target.X, target.Z) > weapon.ShotRadius || !shot.Struck.Add(target.Id)) continue;
                double push = weapon.ShotPush;
                bool pinned = weapon.PinTime > 0 && FindWall(shot, target.X, target.Z, ref push);
                // Geldiği yön bloğun baktığı yöne göre tartılır: mermi çoktan gövdenin içinde olabilir
                _sim.Report(new RangedHit(weapon, shot.Owner, target.Id, target.X - shot.DirectionX, target.Z - shot.DirectionZ, shot.Damage, shot.Element, push, pinned));
                if (shot.Element == DamageElement.Fire) Ignite(target.X, target.Z, 0.5);
                return true;
            }
            foreach (FieldCreature target in _world.Creatures)
            {
                if (!IsFoe(shot.Owner, target) || Gap(shot.X, shot.Z, target.X, target.Z) > target.Radius + weapon.ShotRadius * 0.6 || !shot.Struck.Add(target.Id)) continue;
                double push = weapon.ShotPush;
                bool pinned = weapon.PinTime > 0 && FindWall(shot, target.X, target.Z, ref push);
                _hits.Add(new FieldHit(shot.Owner, target.Id, weapon, shot.Damage, shot.Element, shot.DirectionX, shot.DirectionZ, true, pinned));
                if (shot.Element == DamageElement.Fire) Ignite(target.X, target.Z, 0.5);
                return true;
            }
            return false;
        }

        /// <summary>İtilenin arkasında engel varsa itme ona kadardır.</summary>
        private bool FindWall(WeaponShot shot, double x, double z, ref double push)
        {
            for (double way = Stride; way <= push + 0.5; way += Stride)
                if (_world.IsSolid(shot.Owner, x + shot.DirectionX * way, z + shot.DirectionZ * way))
                {
                    push = Math.Max(0.05, way - 0.6);
                    return true;
                }
            return false;
        }

        /// <summary>Çarptığı yüzeyin yönünü çevresindeki boşluktan bulur.</summary>
        private bool Bounce(WeaponShot shot, double x, double z)
        {
            double nx = 0, nz = 0;
            for (int i = 0; i < 16; i++)
            {
                double a = i * Math.PI / 8, sin = Math.Sin(a), cos = Math.Cos(a);
                if (_world.IsSolid(shot.Owner, x + sin * 0.5, z + cos * 0.5)) continue;
                nx += sin;
                nz += cos;
            }
            double length = Math.Sqrt(nx * nx + nz * nz);
            if (length < 1e-3) return false;
            nx /= length;
            nz /= length;
            double into = shot.DirectionX * nx + shot.DirectionZ * nz;
            if (into >= 0) return false;
            shot.DirectionX -= 2 * into * nx;
            shot.DirectionZ -= 2 * into * nz;
            shot.Bounces--;
            shot.HasBounced = true;
            if (shot.Weapon.BounceDamage > 0) shot.Damage *= shot.Weapon.BounceDamage / shot.Weapon.ShotDamage;
            shot.Range += 5; // seken mermi hedefini bulacak kadar daha gider
            _events.Add(new FieldEvent(FieldEventKind.Bounced, shot.Owner, shot.X, shot.Z, shot.Weapon));
            return true;
        }

        /// <summary>Sıradaki en yakın hedefe yönelir.</summary>
        private bool Jump(WeaponShot shot)
        {
            double best = shot.Weapon.ChainRange, x = 0, z = 0;
            bool found = false;
            void Try(int id, double tx, double tz)
            {
                double gap = Gap(shot.X, shot.Z, tx, tz);
                if (gap >= best || shot.Struck.Contains(id)) return;
                best = gap; x = tx; z = tz; found = true;
            }
            foreach (Fighter target in _sim.Fighters) if (_sim.CanHarm(shot.Owner, target.Id) && _sim.CanBeHit(target.Id) && !target.IsHidden) Try(target.Id, target.X, target.Z);
            foreach (FieldCreature target in _world.Creatures) if (IsFoe(shot.Owner, target)) Try(target.Id, target.X, target.Z);
            if (!found) return false;
            shot.Jumps--;
            Turn(shot, x, z);
            shot.Travelled = 0;
            shot.Range = shot.Weapon.ChainRange + 1;
            _events.Add(new FieldEvent(FieldEventKind.Chained, shot.Owner, shot.X, shot.Z, shot.Weapon));
            return true;
        }

        private static void Turn(WeaponShot shot, double x, double z)
        {
            double dx = x - shot.X, dz = z - shot.Z, d = Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz));
            shot.DirectionX = dx / d;
            shot.DirectionZ = dz / d;
        }

        /// <summary>Uçuş bitti: silahın kendisi uçtuysa döner, yere düşense orada kalır.</summary>
        private bool Land(WeaponShot shot)
        {
            if (shot.Weapon.ChainTargets > 0) return shot.IsReturning = true;
            if (shot.Weapon.AmmoDrops)
            {
                _dropped.Add(new DroppedWeapon { Owner = shot.Owner, Weapon = shot.Weapon, X = shot.X, Z = shot.Z, EndTick = Tick + CombatSim.ToTicks(DropTime) });
                _events.Add(new FieldEvent(FieldEventKind.Dropped, shot.Owner, shot.X, shot.Z, shot.Weapon));
            }
            return false;
        }

        private bool ComeBack(WeaponShot shot)
        {
            Fighter owner = _sim.Fighters[shot.Owner];
            if (!owner.IsWeaponAway || owner.Weapon != shot.Weapon) return false;
            double step = ReturnSpeed / CombatSim.TicksPerSecond;
            if (!owner.IsAlive || Gap(shot.X, shot.Z, owner.X, owner.Z) <= CatchRange + step)
            {
                _sim.ReturnWeapon(owner.Id);
                return false;
            }
            Turn(shot, owner.X, owner.Z);
            shot.X += shot.DirectionX * step;
            shot.Z += shot.DirectionZ * step;
            return true;
        }

        private bool Arc(WeaponShot shot)
        {
            shot.Progress = Math.Min(1, (Tick - shot.Start) / (double)CombatSim.ToTicks(shot.Weapon.FlightTime));
            shot.X = shot.StartX + (shot.TargetX - shot.StartX) * shot.Progress;
            shot.Z = shot.StartZ + (shot.TargetZ - shot.StartZ) * shot.Progress;
            if (shot.Progress < 1) return true;
            if (shot.Weapon.ZoneTime > 0)
            {
                _zones.Add(new WeaponZone { Owner = shot.Owner, Weapon = shot.Weapon, X = shot.X, Z = shot.Z, Radius = shot.Weapon.BlastSize, StartTick = Tick, EndTick = Tick + CombatSim.ToTicks(shot.Weapon.ZoneTime) });
                _events.Add(new FieldEvent(FieldEventKind.Soaked, shot.Owner, shot.X, shot.Z, shot.Weapon));
                return false;
            }
            double size = shot.Weapon.BlastSize;
            foreach (Fighter target in _sim.Fighters)
                if (_sim.CanHarm(shot.Owner, target.Id) && _sim.CanBeHit(target.Id) && Gap(shot.X, shot.Z, target.X, target.Z) <= size)
                    _sim.Report(new RangedHit(shot.Weapon, shot.Owner, target.Id, shot.X, shot.Z, shot.Damage, shot.Element, shot.Weapon.ShotPush, false));
            foreach (FieldCreature target in _world.Creatures)
                if (IsFoe(shot.Owner, target) && Gap(shot.X, shot.Z, target.X, target.Z) <= size + target.Radius)
                    _hits.Add(new FieldHit(shot.Owner, target.Id, shot.Weapon, shot.Damage, shot.Element, target.X - shot.X, target.Z - shot.Z, true));
            _events.Add(new FieldEvent(FieldEventKind.Burst, shot.Owner, shot.X, shot.Z, shot.Weapon));
            return false;
        }

        // ---- yağ

        private bool Spread(WeaponZone zone)
        {
            if (Tick >= zone.EndTick) return false;
            if (!zone.IsBurning)
            {
                foreach (WeaponZone other in _zones)
                    if (other.IsBurning && Gap(zone.X, zone.Z, other.X, other.Z) < zone.Radius + other.Radius) { Light(zone); break; }
            }
            if ((Tick - zone.StartTick) % SoakEvery == 0)
            {
                foreach (Fighter target in _sim.Fighters)
                    if (_sim.CanHarm(zone.Owner, target.Id) && _sim.CanBeHit(target.Id) && Gap(zone.X, zone.Z, target.X, target.Z) <= zone.Radius) _sim.Soak(target.Id, zone.Owner, zone.Weapon.FoeEffect);
                foreach (FieldCreature target in _world.Creatures)
                    if (IsFoe(zone.Owner, target) && Gap(zone.X, zone.Z, target.X, target.Z) <= zone.Radius + target.Radius * 0.5) _hits.Add(new FieldHit(zone.Owner, target.Id, zone.Weapon, 0, DamageElement.None, 0, 0, isSoak: true));
            }
            if (!zone.IsBurning || Tick < zone.NextBurn) return true;
            zone.NextBurn = Tick + 30;
            double damage = zone.Weapon.BurnDamage;
            foreach (Fighter target in _sim.Fighters)
                if (_sim.CanHarm(zone.Owner, target.Id) && _sim.CanBeHit(target.Id) && Gap(zone.X, zone.Z, target.X, target.Z) <= zone.Radius)
                    _sim.Report(new RangedHit(RangedKind.Ember, zone.Owner, target.Id, zone.X, zone.Z, damage));
            foreach (FieldCreature target in _world.Creatures)
                if (IsFoe(zone.Owner, target) && Gap(zone.X, zone.Z, target.X, target.Z) <= zone.Radius + target.Radius * 0.5)
                    _hits.Add(new FieldHit(zone.Owner, target.Id, zone.Weapon, damage * _sim.Fighters[zone.Owner].Stats.MeleeDamage, DamageElement.Fire, 0, 0));
            return true;
        }

        private void Light(WeaponZone zone)
        {
            zone.IsBurning = true;
            zone.NextBurn = Tick;
            zone.EndTick = Tick + CombatSim.ToTicks(zone.Weapon.BurnTime);
            _events.Add(new FieldEvent(FieldEventKind.Ignited, zone.Owner, zone.X, zone.Z, zone.Weapon));
        }

        /// <summary>Buraya ateş değdi: altındaki yağ tutuşur.</summary>
        public void Ignite(double x, double z, double radius)
        {
            foreach (WeaponZone zone in _zones) if (!zone.IsBurning && Gap(zone.X, zone.Z, x, z) <= zone.Radius + radius) Light(zone);
        }

        // ---- dikilenler, yerdekiler

        /// <summary>Silah işini yapar: dikilir ya da ölü kaldırır. Ağacı harita devirir.</summary>
        public void Act(int owner)
        {
            Fighter fighter = _sim.Fighters[owner];
            WeaponSettings weapon = fighter.Weapon;
            if (weapon == null) return;
            double angle = fighter.ActionDirection * Math.PI / 180, dx = Math.Sin(angle), dz = Math.Cos(angle);
            if (weapon.Act == WeaponAct.Raise) { Raise(fighter, weapon); return; }
            if (weapon.Act != WeaponAct.PlantBanner && weapon.Act != WeaponAct.PlantStaff) return;
            double far = Math.Max(0.8, Math.Min(weapon.ActRange, fighter.AimDistance)), way = 0.4;
            while (way < far && !_world.IsSolid(owner, fighter.X + dx * (way + Stride), fighter.Z + dz * (way + Stride))) way += Stride;
            _planted.RemoveAll(p => p.Owner == owner);
            var planted = new PlantedWeapon { Owner = owner, Weapon = weapon, X = fighter.X + dx * way, Z = fighter.Z + dz * way, EndTick = Tick + CombatSim.ToTicks(weapon.ActTime) };
            _planted.Add(planted);
            if (weapon.Act == WeaponAct.PlantStaff) _sim.Plant(owner, planted.X, planted.Z);
        }

        private bool Stand(PlantedWeapon planted)
        {
            Fighter owner = _sim.Fighters[planted.Owner];
            if (!owner.IsWeaponAway || owner.Weapon != planted.Weapon) return false;
            bool staff = planted.Weapon.Act == WeaponAct.PlantStaff, ends = !owner.IsAlive || Tick >= planted.EndTick && owner.Casting == null;
            if (staff && !owner.IsPlanted) ends = true;
            if (!staff)
                foreach (Fighter foe in _sim.Fighters)
                    if (foe.Phase == FighterPhase.Free && _sim.CanHarm(foe.Id, planted.Owner) && foe.IsPresent && Gap(foe.X, foe.Z, planted.X, planted.Z) <= UprootRange)
                    {
                        ends = true;
                        _events.Add(new FieldEvent(FieldEventKind.Uprooted, foe.Id, planted.X, planted.Z, planted.Weapon));
                        break;
                    }
            if (ends)
            {
                _sim.ReturnWeapon(planted.Owner);
                return false;
            }
            if (!staff && (planted.EndTick - Tick) % SoakEvery == 0) _sim.BuffAllies(owner, planted.Weapon, planted.X, planted.Z, planted.Weapon.BlastSize);
            return true;
        }

        private bool Lie(DroppedWeapon dropped)
        {
            Fighter owner = _sim.Fighters[dropped.Owner];
            if (!_sim.Holds(dropped.Owner, dropped.Weapon) || !owner.IsAlive) return false; // ölenin silahları yanında kalkar
            if (Tick < dropped.EndTick && Gap(owner.X, owner.Z, dropped.X, dropped.Z) > PickRange) return true;
            _sim.PickUp(dropped.Owner, dropped.Weapon);
            return false;
        }

        // ---- kaldırılan ölüler

        /// <summary>Bir yaratık burada öldü.</summary>
        public void AddCorpse(int kind, double x, double z)
        {
            if (_corpses.Count > 30) _corpses.RemoveAt(0);
            _corpses.Add(new Corpse { Kind = kind, X = x, Z = z, EndTick = Tick + CombatSim.ToTicks(CorpseTime) });
        }

        private void Raise(Fighter owner, WeaponSettings weapon)
        {
            Corpse best = null;
            double gap = weapon.ActRange;
            foreach (Corpse c in _corpses)
            {
                double d = Gap(c.X, c.Z, owner.X, owner.Z);
                if (d <= gap) { best = c; gap = d; }
            }
            if (best == null || _minions.FindAll(m => m.Owner == owner.Id).Count >= weapon.ActMax)
            {
                _events.Add(new FieldEvent(FieldEventKind.NothingToRaise, owner.Id, owner.X, owner.Z, weapon));
                return;
            }
            _corpses.Remove(best);
            _minions.Add(new Minion { Owner = owner.Id, Weapon = weapon, Kind = best.Kind, X = best.X, Z = best.Z, PreviousX = best.X, PreviousZ = best.Z, EndTick = Tick + CombatSim.ToTicks(weapon.ActTime) });
            _events.Add(new FieldEvent(FieldEventKind.Raised, owner.Id, best.X, best.Z, weapon));
        }

        private bool March(Minion minion)
        {
            minion.PreviousX = minion.X;
            minion.PreviousZ = minion.Z;
            Fighter owner = _sim.Fighters[minion.Owner];
            bool lost = Tick >= minion.EndTick || !owner.IsAlive || !owner.IsPresent || !_sim.Holds(minion.Owner, minion.Weapon);
            foreach (Fighter foe in _sim.Fighters) // rakibin darbesi onu dağıtır
                if (!lost && foe.Phase == FighterPhase.Strike && foe.Casting == null && !foe.IsShooting && !foe.Ranged && _sim.CanHarm(foe.Id, minion.Owner) && _sim.Covers(foe.Id, minion.X, minion.Z)) lost = true;
            if (lost)
            {
                _events.Add(new FieldEvent(FieldEventKind.MinionLost, minion.Owner, minion.X, minion.Z, minion.Weapon));
                return false;
            }
            double best = MinionSight, x = owner.X, z = owner.Z, reach = 0;
            int target = CombatSim.NoTarget;
            bool leashed = Gap(minion.X, minion.Z, owner.X, owner.Z) > MinionLeash;
            if (!leashed)
            {
                foreach (Fighter foe in _sim.Fighters)
                    if (_sim.CanHarm(minion.Owner, foe.Id) && foe.IsAlive && foe.IsPresent && !foe.IsHidden && Gap(minion.X, minion.Z, foe.X, foe.Z) < best)
                    { best = Gap(minion.X, minion.Z, foe.X, foe.Z); target = foe.Id; x = foe.X; z = foe.Z; }
                foreach (FieldCreature foe in _world.Creatures)
                    if (IsFoe(minion.Owner, foe) && Gap(minion.X, minion.Z, foe.X, foe.Z) - foe.Radius < best)
                    { best = Gap(minion.X, minion.Z, foe.X, foe.Z) - foe.Radius; target = foe.Id; x = foe.X; z = foe.Z; reach = foe.Radius; }
            }
            double far = Gap(minion.X, minion.Z, x, z), stop = target == CombatSim.NoTarget ? 2 : MinionReach + reach;
            if (far > stop) { Walk(minion, x, z, far); return true; }
            if (target == CombatSim.NoTarget || Tick - minion.StrikeTick < CombatSim.ToTicks(MinionRest)) return true;
            minion.StrikeTick = Tick;
            _events.Add(new FieldEvent(FieldEventKind.MinionStruck, minion.Owner, minion.X, minion.Z, minion.Weapon));
            if (target >= 0) { if (_sim.CanBeHit(target)) _sim.Report(new RangedHit(RangedKind.Minion, minion.Owner, target, minion.X, minion.Z, minion.Weapon.ActDamage)); }
            else _hits.Add(new FieldHit(minion.Owner, target, minion.Weapon, minion.Weapon.ActDamage * owner.Stats.SpellDamage, DamageElement.None, x - minion.X, z - minion.Z));
            return true;
        }

        private void Walk(Minion minion, double x, double z, double far)
        {
            double step = MinionSpeed / CombatSim.TicksPerSecond, angle = Math.Atan2(x - minion.X, z - minion.Z);
            foreach (double turn in new[] { 0, 0.6, -0.6, 1.2, -1.2 })
            {
                double dx = Math.Sin(angle + turn), dz = Math.Cos(angle + turn);
                if (_world.IsSolid(minion.Owner, minion.X + dx * 0.5, minion.Z + dz * 0.5)) continue;
                minion.X += dx * Math.Min(step, far);
                minion.Z += dz * Math.Min(step, far);
                return;
            }
        }

        /// <summary>Kendiliğinden vuran silah, önüne giren yaratığa da iner.</summary>
        private void AutoStrike()
        {
            foreach (Fighter fighter in _sim.Fighters)
            {
                if (!fighter.IsHolding || fighter.Weapon == null || !fighter.Weapon.AutoStrikes) continue;
                foreach (FieldCreature target in _world.Creatures)
                    if (IsFoe(fighter.Id, target) && _sim.Covers(fighter.Id, target.X, target.Z)) { _sim.ReleaseHold(fighter.Id); break; }
            }
        }

        private bool IsFoe(int owner, in FieldCreature target) => target.Owner < 0 || _sim.CanHarm(owner, target.Owner);

        private static double Gap(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
    }
}
