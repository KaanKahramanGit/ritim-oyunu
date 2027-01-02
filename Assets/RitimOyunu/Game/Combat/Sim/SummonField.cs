using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Bir yeteneğin çağırdığı yaratık.</summary>
    public sealed class Summon
    {
        public int Owner { get; internal set; }
        public AbilitySettings Ability { get; internal set; }
        public SummonKind Kind => Ability.Summon.Kind;
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double PreviousX { get; internal set; }
        public double PreviousZ { get; internal set; }
        /// <summary>Son darbesinin yönü, derece; çizim için.</summary>
        public double Facing { get; internal set; }
        public int StartTick { get; internal set; }
        public int EndTick { get; internal set; }
        public int StrikeTick { get; internal set; }
        internal double Power, Health;
        internal int NextTick, StruckBy = -1, StruckAt;
        internal bool Landed, Freed, HasHit;
    }

    /// <summary>Çağrılanın bir yaratığa vurduğu; sonucunu harita uygular.</summary>
    public readonly struct SummonHit
    {
        public readonly Summon Summon;
        public readonly int Target;
        public readonly double Damage, DirectionX, DirectionZ;
        public SummonHit(Summon summon, int target, double damage, double directionX, double directionZ) { Summon = summon; Target = target; Damage = damage; DirectionX = directionX; DirectionZ = directionZ; }
    }

    /// <summary>
    /// Yerdeki yeteneklerden doğan kollar, sürüler ve girdaplar. CombatSim'in Step'inden sonra her tikte bir kez Step çağrılır.
    /// Dövüşçülere değeni CombatSim'e, yaratıklara değeni Hits ile haritaya bildirir. Misafirde yalnız görüntüdür.
    /// </summary>
    public sealed class SummonField
    {
        /// <summary>Yerden çıkışın sersemletip sersemletmediği bu kadar tik sonra belli olmuştur.</summary>
        private const int LandingTicks = 3;
        /// <summary>Girdabın yavaşlatması bu aralıkla yenilenir.</summary>
        private const int SoakEvery = 12;
        private const double Ring = 0.9, Core = 0.3;

        private readonly CombatSim _sim;
        private readonly IFieldWorld _world;
        private readonly List<Summon> _summons = new List<Summon>();
        private readonly List<SummonHit> _hits = new List<SummonHit>();
        private readonly List<Summon> _struck = new List<Summon>();

        public SummonField(CombatSim sim, IFieldWorld world)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public IReadOnlyList<Summon> Summons => _summons;
        /// <summary>Son adımda yaratıklara değenler.</summary>
        public IReadOnlyList<SummonHit> Hits => _hits;
        /// <summary>Son adımda vuranlar; ses ve görüntü için.</summary>
        public IReadOnlyList<Summon> Struck => _struck;

        /// <param name="landed">Çıkarken bir yaratığı sersemletti; dövüşçülere kendisi bakar.</param>
        public void Call(int owner, AbilitySettings ability, double power, double x, double z, bool landed = false)
        {
            SummonSettings s = ability.Summon;
            if (s.Kind == SummonKind.None) return;
            int count = Math.Max(1, s.Count);
            for (int i = 0; i < count; i++)
            {
                double angle = i * 2 * Math.PI / count, r = count > 1 ? Ring : 0, X = x + Math.Sin(angle) * r, Z = z + Math.Cos(angle) * r;
                _summons.Add(new Summon
                {
                    Owner = owner, Ability = ability, Power = power, Health = s.Health, Landed = landed, X = X, Z = Z, PreviousX = X, PreviousZ = Z,
                    StartTick = _sim.Tick, StrikeTick = Fighter.Never, EndTick = _sim.Tick + CombatSim.ToTicks(s.Time), NextTick = _sim.Tick + CombatSim.ToTicks(s.Interval)
                });
            }
        }

        public void Clear() => _summons.Clear();

        public void Step()
        {
            _hits.Clear();
            _struck.Clear();
            for (int i = _summons.Count - 1; i >= 0; i--) if (!Live(_summons[i])) _summons.RemoveAt(i);
        }

        /// <summary>Girdapların bu dövüşçüyü çekişi, metre/saniye. Dash ve atılma çekilmez.</summary>
        public (double X, double Z) PullOn(int id)
        {
            Fighter f = _sim.Fighters[id];
            double px = 0, pz = 0;
            if (!f.IsAlive || f.Phase == FighterPhase.Dodge || f.Phase == FighterPhase.Strike && (f.Casting == null ? f.IsDashing || f.IsLeaping : f.Casting.Dash != 0)) return (0, 0);
            foreach (Summon s in _summons)
            {
                if (s.Kind != SummonKind.Sleeper || !_sim.CanHarm(s.Owner, id)) continue;
                double dx = s.X - f.X, dz = s.Z - f.Z, d = Math.Sqrt(dx * dx + dz * dz);
                if (d > s.Ability.Summon.Sight || d < Core) continue;
                px += dx / d * s.Ability.Summon.Speed;
                pz += dz / d * s.Ability.Summon.Speed;
            }
            return (px, pz);
        }

        private bool Live(Summon s)
        {
            SummonSettings set = s.Ability.Summon;
            Fighter owner = _sim.Fighters[s.Owner];
            s.PreviousX = s.X;
            s.PreviousZ = s.Z;
            if (!owner.IsAlive || !owner.IsPresent || Wounded(s)) return false;
            switch (s.Kind)
            {
                case SummonKind.Sleeper:
                    Churn(s);
                    if (_sim.Tick < s.NextTick) break;
                    s.NextTick += CombatSim.ToTicks(set.Interval);
                    s.StrikeTick = _sim.Tick;
                    _struck.Add(s);
                    StrikeAll(s);
                    break;
                case SummonKind.Swarm:
                case SummonKind.Walker:
                    Chase(s);
                    break;
                default:
                    if (_sim.Tick >= s.NextTick && StrikeNearest(s)) s.NextTick = _sim.Tick + CombatSim.ToTicks(set.Interval);
                    break;
            }
            FreeStrike(s);
            if (_sim.Tick < s.EndTick) return true;
            if (s.Kind == SummonKind.Sleeper && !s.HasHit) _sim.Backlash(s.Owner, DamageOf(s) * owner.Stats.SpellDamage);
            return false;
        }

        /// <summary>Çıkarken birini sersemlettiyse hemen bir kez daha vurur; düzenli vuruşunun sırası bozulmaz.</summary>
        private void FreeStrike(Summon s)
        {
            if (s.Freed || s.Kind == SummonKind.Sleeper || _sim.Tick < s.StartTick + LandingTicks) return;
            s.Freed = true;
            foreach (Fighter foe in _sim.Fighters)
                if (_sim.CanHarm(s.Owner, foe.Id) && foe.Phase == FighterPhase.Staggered && foe.PhaseStart >= s.StartTick && Gap(s, foe.X, foe.Z) <= Math.Max(s.Ability.Radius, s.Ability.Summon.Reach)) s.Landed = true;
            if (s.Landed) StrikeNearest(s, s.Ability.Radius + Ring);
        }

        /// <summary>Küçüklere rakibin yakın darbesi işler; aynı darbe bir kez.</summary>
        private bool Wounded(Summon s)
        {
            if (s.Ability.Summon.Health <= 0) return false;
            foreach (Fighter foe in _sim.Fighters)
            {
                if (foe.Phase != FighterPhase.Strike || foe.Casting != null || foe.IsShooting || foe.Ranged || !_sim.CanHarm(foe.Id, s.Owner)) continue;
                if (s.StruckBy == foe.Id && s.StruckAt == foe.PhaseStart || !_sim.Covers(foe.Id, s.X, s.Z)) continue;
                s.StruckBy = foe.Id;
                s.StruckAt = foe.PhaseStart;
                s.Health -= _sim.StrikeDamage(foe.Id);
            }
            return s.Health <= 0;
        }

        private double DamageOf(Summon s) => s.Ability.Summon.Damage * s.Power * _sim.Fervour(s.Owner);

        private bool Nearest(Summon s, double sight, out int target, out double x, out double z, out double gap)
        {
            target = CombatSim.NoTarget;
            x = z = 0;
            gap = sight;
            foreach (Fighter foe in _sim.Fighters)
            {
                if (!_sim.CanHarm(s.Owner, foe.Id) || !foe.IsAlive || !foe.IsPresent || foe.IsHidden) continue;
                double d = Gap(s, foe.X, foe.Z);
                if (d <= gap) { gap = d; target = foe.Id; x = foe.X; z = foe.Z; }
            }
            foreach (FieldCreature foe in _world.Creatures)
            {
                if (!IsFoe(s, foe)) continue;
                double d = Math.Max(0, Gap(s, foe.X, foe.Z) - foe.Radius);
                if (d <= gap) { gap = d; target = foe.Id; x = foe.X; z = foe.Z; }
            }
            return target != CombatSim.NoTarget;
        }

        private void Chase(Summon s)
        {
            SummonSettings set = s.Ability.Summon;
            if (!Nearest(s, set.Sight, out int target, out double x, out double z, out double gap)) return;
            if (gap > set.Reach * 0.8) Walk(s, x, z, set.Speed / CombatSim.TicksPerSecond);
            if (gap > set.Reach || _sim.Tick < s.NextTick) return;
            s.NextTick = _sim.Tick + CombatSim.ToTicks(set.Interval);
            Strike(s, target, x, z);
        }

        private void Walk(Summon s, double x, double z, double step)
        {
            double angle = Math.Atan2(x - s.X, z - s.Z);
            s.Facing = angle * 180 / Math.PI;
            foreach (double turn in new[] { 0, 0.6, -0.6, 1.2, -1.2 })
            {
                double dx = Math.Sin(angle + turn), dz = Math.Cos(angle + turn);
                if (_world.IsSolid(s.Owner, s.X + dx * 0.5, s.Z + dz * 0.5)) continue;
                s.X += dx * step;
                s.Z += dz * step;
                return;
            }
        }

        private bool StrikeNearest(Summon s, double reach = 0)
        {
            if (!Nearest(s, Math.Max(reach, s.Ability.Summon.Reach), out int target, out double x, out double z, out _)) return false;
            Strike(s, target, x, z);
            return true;
        }

        private void Strike(Summon s, int target, double x, double z)
        {
            s.StrikeTick = _sim.Tick;
            s.Facing = Math.Atan2(x - s.X, z - s.Z) * 180 / Math.PI;
            _struck.Add(s);
            Hit(s, target, x, z);
        }

        private void Hit(Summon s, int target, double x, double z)
        {
            s.HasHit = true;
            if (target < 0) { _hits.Add(new SummonHit(s, target, DamageOf(s) * _sim.Fighters[s.Owner].Stats.SpellDamage, x - s.X, z - s.Z)); return; }
            if (_sim.CanBeHit(target)) _sim.Report(new RangedHit(RangedKind.Minion, s.Owner, target, s.X, s.Z, DamageOf(s)));
        }

        private void StrikeAll(Summon s)
        {
            double reach = s.Ability.Summon.Reach;
            foreach (Fighter foe in _sim.Fighters)
                if (_sim.CanHarm(s.Owner, foe.Id) && foe.IsPresent && _sim.CanBeHit(foe.Id) && Gap(s, foe.X, foe.Z) <= reach) Hit(s, foe.Id, foe.X, foe.Z);
            foreach (FieldCreature foe in _world.Creatures)
                if (IsFoe(s, foe) && Gap(s, foe.X, foe.Z) - foe.Radius <= reach) Hit(s, foe.Id, foe.X, foe.Z);
        }

        private void Churn(Summon s)
        {
            if ((_sim.Tick - s.StartTick) % SoakEvery != 0) return;
            foreach (Fighter foe in _sim.Fighters)
                if (_sim.CanHarm(s.Owner, foe.Id) && foe.IsPresent && _sim.CanBeHit(foe.Id) && Gap(s, foe.X, foe.Z) <= s.Ability.Summon.Sight) _sim.Soak(foe.Id, s.Owner, s.Ability);
        }

        /// <summary>Kendinin ve dostunun tareti hedef değildir.</summary>
        private bool IsFoe(Summon s, in FieldCreature target) => target.Owner < 0 || _sim.CanHarm(s.Owner, target.Owner);

        private static double Gap(Summon s, double x, double z) => Math.Sqrt((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z));
    }
}
