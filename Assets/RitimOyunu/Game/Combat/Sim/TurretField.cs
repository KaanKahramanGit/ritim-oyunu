using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Ustanın yere kurduğu taret. Kendisi yürümez; ancak sahibinin çekiciyle kayar.</summary>
    public sealed class Turret
    {
        /// <summary>Alandaki yeri, 0 - TurretField.MaxCount. Yaratıklar onu bu sırayla tanır.</summary>
        public int Slot { get; internal set; }
        /// <summary>Kurulan her taretin ayrı numarası.</summary>
        public int Number { get; internal set; }
        public int Owner { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        /// <summary>Namlunun yönü, derece.</summary>
        public double Facing { get; internal set; }
        public double Health { get; internal set; }
        public int AngerEnd { get; internal set; } = Fighter.Never;
        /// <summary>Son atışı ve değdiği yer.</summary>
        public int ShotTick { get; internal set; } = Fighter.Never;
        public double ShotX { get; internal set; }
        public double ShotZ { get; internal set; }

        /// <summary>Silah alanının ve mermilerin gördüğü numara; yaratıklarla ve dövüşçülerle karışmaz.</summary>
        public int TargetId => TurretField.TargetOf(Slot);

        internal double Power = 1, SlideLeft, SlideX, SlideZ;
        internal int NextShot;
    }

    /// <summary>Taretin bir yaratığa ya da rakip tarete değdiği; sonucunu harita uygular.</summary>
    public readonly struct TurretHit
    {
        public readonly int Owner, Target;
        public readonly double Damage, DirectionX, DirectionZ;
        public TurretHit(int owner, int target, double damage, double directionX, double directionZ) { Owner = owner; Target = target; Damage = damage; DirectionX = directionX; DirectionZ = directionZ; }
    }

    /// <summary>Taretin ağdan geçen hâli.</summary>
    public struct TurretState
    {
        public int Slot, Number, Owner, AngerEnd, ShotTick;
        /// <summary>Durumu alan oyuncunun saplı kıymıkları.</summary>
        public int Splinters;
        public double X, Z, Facing, Health, ShotX, ShotZ;
    }

    /// <summary>
    /// Ustanın taretleri. CombatSim'in Step'inden sonra her tikte bir kez Step çağrılır: o tikte çıkan yeteneklere bakıp taret
    /// kurar, kaydırır, onarır; sonra taretler ateş eder. Dövüşçüye değeni CombatSim'e, yaratığa değeni Hits ile haritaya bildirir.
    /// </summary>
    public sealed class TurretField
    {
        public const int MaxCount = 16;
        internal const int FirstTarget = -1000000;
        public static int TargetOf(int slot) => FirstTarget - slot;
        private const double Spacing = 1.6;

        private readonly CombatSim _sim;
        private readonly IFieldWorld _world;
        private readonly Func<double, double, bool> _canStand;
        private readonly Turret[] _slots = new Turret[MaxCount];
        private readonly List<Turret> _turrets = new List<Turret>();
        private readonly List<TurretHit> _hits = new List<TurretHit>();
        private int _number;

        /// <param name="canStand">Bu noktaya taret konabilir mi (su, kaya, duvar değil)?</param>
        public TurretField(CombatSim sim, IFieldWorld world, Func<double, double, bool> canStand)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _canStand = canStand ?? throw new ArgumentNullException(nameof(canStand));
        }

        /// <summary>Kuruluş sırasıyla.</summary>
        public IReadOnlyList<Turret> Turrets => _turrets;
        /// <summary>Son adımda yaratıklara ve rakip taretlere değen atışlar.</summary>
        public IReadOnlyList<TurretHit> Hits => _hits;
        public TurretSettings Settings => _sim.Rules.TurretRules;

        public Turret At(int slot) => slot >= 0 && slot < MaxCount ? _slots[slot] : null;
        public Turret Find(int targetId) => At(FirstTarget - targetId);
        public bool IsAngry(Turret turret) => _sim.Tick < turret.AngerEnd;

        public void Clear()
        {
            _turrets.Clear();
            _hits.Clear();
            Array.Clear(_slots, 0, _slots.Length);
        }

        /// <summary>Tarete hasar verir. Canı bitince kaldırır.</summary>
        public void Hurt(Turret turret, double damage)
        {
            if (damage <= 0 || At(turret.Slot) != turret) return;
            turret.Health -= damage;
            if (turret.Health <= 0) Remove(turret);
        }

        public void Step()
        {
            _hits.Clear();
            for (int i = _turrets.Count - 1; i >= 0; i--) if (!IsKept(_turrets[i].Owner)) Remove(_turrets[i]);
            foreach (CombatEvent e in _sim.Events)
            {
                if (e.Kind != CombatEventKind.AbilityCast) continue;
                AbilitySettings ability = _sim.Fighters[e.Actor].Casting;
                if (ability == null || ability.Turret == TurretUse.None) continue;
                _sim.CastPoint(e.Actor, out double x, out double z, out double direction, out double distance);
                switch (ability.Turret)
                {
                    case TurretUse.Place: Place(_sim.Fighters[e.Actor], x, z, direction, Math.Min(distance, ability.Range)); break;
                    case TurretUse.Anger: Anger(_sim.Fighters[e.Actor], ability, x, z, direction); break;
                    case TurretUse.Repair: Repair(_sim.Fighters[e.Actor], ability, x, z); break;
                }
            }
            foreach (Turret turret in _turrets)
            {
                Slide(turret);
                Shoot(turret);
            }
        }

        /// <summary>Sahibi odadan çıkınca ya da başka karaktere geçince taretleri gider.</summary>
        private bool IsKept(int owner)
        {
            if (!_sim.Fighters[owner].IsPresent) return false;
            for (int i = 0; i < _sim.AbilityCount(owner); i++) if (_sim.Ability(owner, i).Ability.Turret == TurretUse.Place) return true;
            return false;
        }

        private int CountOf(int owner)
        {
            int count = 0;
            foreach (Turret t in _turrets) if (t.Owner == owner) count++;
            return count;
        }

        // ---- yetenekler

        private void Place(Fighter owner, double x, double z, double direction, double distance)
        {
            while (CountOf(owner.Id) >= Math.Max(1, Settings.Max)) Remove(_turrets.Find(t => t.Owner == owner.Id));
            double angle = direction * Math.PI / 180, sin = Math.Sin(angle), cos = Math.Cos(angle);
            // Arada duvar varsa önüne kurulur
            double far = Math.Max(0.8, distance), free = 0.8;
            for (double d = 0.8; d <= far && !_world.IsSolid(owner.Id, x + sin * d, z + cos * d); d += 0.25) free = d;
            if (free + 0.25 > far) free = far;
            Add(owner, x + sin * free, z + cos * free, direction);
        }

        /// <summary>Boş bir yer bulup kurar: istenen nokta, olmazsa çevresi.</summary>
        private void Add(Fighter owner, double x, double z, double facing)
        {
            int slot = Array.IndexOf(_slots, null);
            if (slot < 0) return;
            bool found = IsFree(x, z);
            for (int ring = 1; ring <= 2 && !found; ring++)
                for (int i = 0; i < 12 && !found; i++)
                {
                    double a = facing * Math.PI / 180 + Math.PI / 2 + i * Math.PI / 6, px = x + Math.Sin(a) * Spacing * ring, pz = z + Math.Cos(a) * Spacing * ring;
                    if (!IsFree(px, pz)) continue;
                    x = px; z = pz; found = true;
                }
            if (!found) { x = owner.X; z = owner.Z; } // sıkışık yerde ayağının dibine
            var turret = new Turret
            {
                Slot = slot, Number = ++_number, Owner = owner.Id, X = x, Z = z, Facing = facing, Health = Settings.Health, Power = owner.CastingPower,
                NextShot = _sim.Tick + CombatSim.ToTicks(Settings.Interval * 0.5)
            };
            _slots[slot] = turret;
            _turrets.Add(turret);
        }

        private bool IsFree(double x, double z)
        {
            if (!_canStand(x, z)) return false;
            foreach (Turret t in _turrets) if (Gap(t.X, t.Z, x, z) < Spacing - 0.01) return false;
            return true;
        }

        private void Anger(Fighter owner, AbilitySettings ability, double x, double z, double direction)
        {
            double reach = ability.Range * owner.Stats.AreaSize + Settings.Radius, angle = direction * Math.PI / 180, sin = Math.Sin(angle), cos = Math.Cos(angle), wide = Math.Cos(Math.Min(180, ability.Arc / 2) * Math.PI / 180);
            foreach (Turret t in _turrets)
            {
                double dx = t.X - x, dz = t.Z - z, far = Math.Sqrt(dx * dx + dz * dz);
                if (t.Owner != owner.Id || far > reach || far > Settings.Radius * 2 && (dx * sin + dz * cos) / far < wide) continue;
                t.AngerEnd = _sim.Tick + CombatSim.ToTicks(Settings.AngerTime);
                t.NextShot = Math.Min(t.NextShot, _sim.Tick + CombatSim.ToTicks(Settings.Interval / Math.Max(0.1, Settings.AngerRate)));
                t.SlideLeft = Settings.Slide;
                t.SlideX = sin; t.SlideZ = cos;
                t.Facing = direction;
            }
        }

        private void Repair(Fighter owner, AbilitySettings ability, double x, double z)
        {
            double best = ability.Radius * owner.Stats.AreaSize + Settings.Radius;
            Turret nearest = null;
            foreach (Turret t in _turrets)
            {
                double gap = Gap(t.X, t.Z, x, z);
                if (t.Owner != owner.Id || gap > ability.Radius * owner.Stats.AreaSize + Settings.Radius) continue;
                t.Health = Settings.Health;
                if (gap <= best) { best = gap; nearest = t; }
            }
            if (nearest != null && CountOf(owner.Id) < Settings.Max) Add(owner, nearest.X, nearest.Z, nearest.Facing);
        }

        // ---- taretin kendisi

        private void Slide(Turret t)
        {
            if (t.SlideLeft <= 0) return;
            double step = Math.Min(t.SlideLeft, Settings.SlideSpeed / CombatSim.TicksPerSecond), x = t.X + t.SlideX * step, z = t.Z + t.SlideZ * step;
            bool blocked = !_canStand(x, z);
            foreach (Turret o in _turrets) if (o != t && Gap(o.X, o.Z, x, z) < Settings.Radius * 2 && Gap(o.X, o.Z, x, z) < Gap(o.X, o.Z, t.X, t.Z)) blocked = true;
            if (blocked) { t.SlideLeft = 0; return; }
            t.X = x; t.Z = z;
            t.SlideLeft -= step;
        }

        private void Shoot(Turret t)
        {
            if (_sim.Tick < t.NextShot) return;
            double best = Settings.Range, x = 0, z = 0;
            int target = CombatSim.NoTarget;
            foreach (Fighter foe in _sim.Fighters)
            {
                double gap = Gap(t.X, t.Z, foe.X, foe.Z);
                if (gap >= best || !foe.IsPresent || foe.IsHidden || !_sim.CanHarm(t.Owner, foe.Id) || !_sim.CanBeHit(foe.Id) || !Sees(t, foe.X, foe.Z)) continue;
                best = gap; target = foe.Id; x = foe.X; z = foe.Z;
            }
            foreach (FieldCreature foe in _world.Creatures)
            {
                double gap = Gap(t.X, t.Z, foe.X, foe.Z) - foe.Radius;
                if (gap >= best || foe.Owner >= 0 && !_sim.CanHarm(t.Owner, foe.Owner) || !Sees(t, foe.X, foe.Z)) continue;
                best = gap; target = foe.Id; x = foe.X; z = foe.Z;
            }
            if (target == CombatSim.NoTarget) return;
            bool angry = IsAngry(t);
            double damage = _sim.Rules.Turret.Damage * t.Power * (angry ? Settings.AngerDamage : 1);
            t.NextShot = _sim.Tick + CombatSim.ToTicks(Settings.Interval / (angry ? Math.Max(0.1, Settings.AngerRate) : 1));
            t.ShotTick = _sim.Tick; t.ShotX = x; t.ShotZ = z;
            t.Facing = CombatSim.Normalize(Math.Atan2(x - t.X, z - t.Z) * 180 / Math.PI);
            if (target >= 0) _sim.Report(new RangedHit(RangedKind.Turret, t.Owner, target, t.X, t.Z, damage));
            else _hits.Add(new TurretHit(t.Owner, target, damage, x - t.X, z - t.Z));
        }

        private bool Sees(Turret t, double x, double z)
        {
            double far = Gap(t.X, t.Z, x, z);
            for (double d = 0.8; d < far - 0.6; d += 0.4)
                if (_world.IsSolid(t.TargetId, t.X + (x - t.X) * d / far, t.Z + (z - t.Z) * d / far)) return false;
            return true;
        }

        private void Remove(Turret turret)
        {
            _slots[turret.Slot] = null;
            _turrets.Remove(turret);
        }

        private static double Gap(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        // ---- online

        public void Capture(List<TurretState> to)
        {
            to.Clear();
            foreach (Turret t in _turrets)
                to.Add(new TurretState { Slot = t.Slot, Number = t.Number, Owner = t.Owner, X = t.X, Z = t.Z, Facing = t.Facing, Health = t.Health, AngerEnd = t.AngerEnd, ShotTick = t.ShotTick, ShotX = t.ShotX, ShotZ = t.ShotZ });
        }

        /// <summary>Misafirde: taretleri oda sahibinden geldiği gibi koyar. shift tiklere eklenir.</summary>
        public void Mirror(IReadOnlyList<TurretState> from, int shift)
        {
            int At(int tick) => tick <= Fighter.Never / 2 ? Fighter.Never : tick + shift;
            _turrets.Clear();
            for (int i = 0; i < MaxCount; i++)
            {
                int k = -1;
                for (int j = 0; j < from.Count; j++) if (from[j].Slot == i) k = j;
                if (k < 0) { _slots[i] = null; continue; }
                TurretState s = from[k];
                if (_slots[i] == null || _slots[i].Number != s.Number) _slots[i] = new Turret { Slot = i, Number = s.Number, X = s.X, Z = s.Z };
                Turret t = _slots[i];
                t.Owner = s.Owner; t.X = s.X; t.Z = s.Z; t.Facing = s.Facing; t.Health = s.Health;
                t.AngerEnd = At(s.AngerEnd); t.ShotTick = At(s.ShotTick); t.ShotX = s.ShotX; t.ShotZ = s.ShotZ;
                _turrets.Add(t);
            }
        }

        /// <summary>Misafirde iki durumun arasındaki yer.</summary>
        public void MirrorPlace(Turret turret, double x, double z) { turret.X = x; turret.Z = z; }
    }
}
