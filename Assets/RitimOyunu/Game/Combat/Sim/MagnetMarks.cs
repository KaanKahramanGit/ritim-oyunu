using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Mıknatıslanmış bir hedef. Uzunluklar metre.</summary>
    public sealed class MagnetMark
    {
        public int Owner { get; internal set; }
        /// <summary>Dövüşçünün numarası; dövüşçü olmayanlarda eksi.</summary>
        public int Target { get; internal set; }
        /// <summary>Ağaç, kaya ya da bina: yerinden oynamaz.</summary>
        public bool IsFixed { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public int EndTick { get; internal set; }
    }

    /// <summary>Dövüşçü olmayan bir işaretlinin (yaratık) çekilişi; haritada uygulanır.</summary>
    public readonly struct MagnetPull
    {
        public readonly int Owner, Target;
        public readonly double DirectionX, DirectionZ, Distance, Damage;

        public MagnetPull(int owner, int target, double directionX, double directionZ, double distance, double damage)
        {
            Owner = owner;
            Target = target;
            DirectionX = directionX;
            DirectionZ = directionZ;
            Distance = distance;
            Damage = damage;
        }
    }

    /// <summary>
    /// Mıknatıslı silahın işaretleri: her isabet hedefi işaretler, bir oyuncunun en çok iki işaretlisi olur. Ağır saldırı iki
    /// işaretliyi birbirine çarptırır; biri sabitse öteki ona çarpar, tek işaretli sahibine çekilir. CombatSim'in Step'inden
    /// sonra, her tikte bir kez Step çağrılır. Misafirde yalnız görüntüdür.
    /// </summary>
    public sealed class MagnetMarks
    {
        public const int MaxMarks = 2;
        /// <summary>Çarpışanlar arasında kalan pay.</summary>
        private const double CrashGap = 0.4, FixedGap = 0.9;

        private readonly CombatSim _sim;
        private readonly Func<int, (double X, double Z)?> _locate;
        private readonly List<MagnetMark> _marks = new List<MagnetMark>();
        private readonly List<MagnetPull> _pulls = new List<MagnetPull>();
        private readonly List<(int Owner, int Target)> _fresh = new List<(int, int)>();

        /// <param name="locate">Eksi numaralı, oynayan hedefin yeri; öldüyse ya da gittiyse null.</param>
        public MagnetMarks(CombatSim sim, Func<int, (double X, double Z)?> locate)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _locate = locate ?? throw new ArgumentNullException(nameof(locate));
        }

        public IReadOnlyList<MagnetMark> Marks => _marks;
        /// <summary>Son adımda çekilen, dövüşçü olmayanlar.</summary>
        public IReadOnlyList<MagnetPull> Pulls => _pulls;
        /// <summary>Son adımda işaretlenen dövüşçüler.</summary>
        public IReadOnlyList<(int Owner, int Target)> Fresh => _fresh;

        public void Step()
        {
            _pulls.Clear();
            _fresh.Clear();
            _marks.RemoveAll(IsGone);
            foreach (CombatEvent happened in _sim.Events)
            {
                if (happened.Kind == CombatEventKind.Pulsed) Pulse(_sim.Fighters[happened.Actor]);
                else if (happened.Kind == CombatEventKind.Hit || happened.Kind == CombatEventKind.Finisher) MarkStruck(_sim.Fighters[happened.Actor], happened.Target);
            }
            foreach (Fighter owner in _sim.Fighters) owner.HasMarks = owner.Weapon != null && owner.Weapon.Marks && InRange(owner).Exists(m => !m.IsFixed);
        }

        /// <summary>İşaretler ya da işareti tazeler. Üçüncü işaret en eskisini siler.</summary>
        public void Mark(int owner, int target, double x, double z, bool isFixed = false)
        {
            WeaponSettings weapon = _sim.Fighters[owner].Weapon;
            if (weapon == null || !weapon.Marks) return;
            _marks.RemoveAll(m => m.Owner == owner && m.Target == target);
            _marks.Add(new MagnetMark { Owner = owner, Target = target, X = x, Z = z, IsFixed = isFixed, EndTick = _sim.Tick + CombatSim.ToTicks(weapon.MarkTime) });
            if (_marks.FindAll(m => m.Owner == owner).Count > MaxMarks) _marks.Remove(_marks.Find(m => m.Owner == owner));
        }

        /// <summary>Misafir: oda sahibinin bildirdiği işaret.</summary>
        public void Mark(int owner, int target) => Mark(owner, target, _sim.Fighters[target].X, _sim.Fighters[target].Z);

        /// <summary>Misafir: sahibi işaretlilerini çekti.</summary>
        public void Release(int owner) => _marks.RemoveAll(m => m.Owner == owner);

        private bool IsGone(MagnetMark mark)
        {
            Fighter owner = _sim.Fighters[mark.Owner];
            if (_sim.Tick >= mark.EndTick || !owner.IsAlive || owner.Weapon == null || !owner.Weapon.Marks) return true;
            if (mark.IsFixed) return false;
            if (mark.Target >= 0)
            {
                Fighter target = _sim.Fighters[mark.Target];
                mark.X = target.X;
                mark.Z = target.Z;
                return !target.IsAlive;
            }
            (double X, double Z)? place = _locate(mark.Target);
            if (place == null) return true;
            mark.X = place.Value.X;
            mark.Z = place.Value.Z;
            return false;
        }

        private void MarkStruck(Fighter owner, int target)
        {
            // Yalnız silahın kendi darbesi; yetenek ve mermi işaretlemez
            if (target < 0 || owner.Phase != FighterPhase.Strike || owner.Casting != null || !owner.Struck.Contains(target)) return;
            if (owner.Weapon == null || !owner.Weapon.Marks) return;
            Mark(owner.Id, target);
            _fresh.Add((owner.Id, target));
        }

        private List<MagnetMark> InRange(Fighter owner)
        {
            double range = owner.Weapon.PulseRange;
            return _marks.FindAll(m => m.Owner == owner.Id && (m.X - owner.X) * (m.X - owner.X) + (m.Z - owner.Z) * (m.Z - owner.Z) <= range * range);
        }

        private void Pulse(Fighter owner)
        {
            if (owner.Weapon == null || !owner.Weapon.Marks) return;
            List<MagnetMark> marks = InRange(owner);
            _marks.RemoveAll(m => m.Owner == owner.Id);
            if (marks.Count >= MaxMarks)
            {
                MagnetMark a = marks[0], b = marks[1];
                double x = a.IsFixed ? a.X : b.IsFixed ? b.X : (a.X + b.X) / 2, z = a.IsFixed ? a.Z : b.IsFixed ? b.Z : (a.Z + b.Z) / 2;
                double gap = a.IsFixed || b.IsFixed ? FixedGap : CrashGap;
                foreach (MagnetMark mark in marks) Pull(owner, mark, x, z, gap, double.MaxValue, owner.Weapon.PulseDamage);
            }
            else foreach (MagnetMark mark in marks) Pull(owner, mark, owner.X, owner.Z, ThrownWeapons.PullGap, owner.Weapon.PulsePull, 0);
        }

        private void Pull(Fighter owner, MagnetMark mark, double x, double z, double gap, double limit, double damage)
        {
            if (mark.IsFixed) return;
            double dx = x - mark.X, dz = z - mark.Z, length = Math.Sqrt(dx * dx + dz * dz), distance = Math.Max(0, Math.Min(limit, length - gap));
            if (length < 1e-6) { dx = 0; dz = length = 1; }
            if (mark.Target < 0) _pulls.Add(new MagnetPull(owner.Id, mark.Target, dx / length, dz / length, distance, damage));
            else if (_sim.CanHarm(owner.Id, mark.Target) && _sim.CanBeHit(mark.Target))
                _sim.Report(new RangedHit(RangedKind.Magnet, owner.Id, mark.Target, owner.X, owner.Z, damage, distance, Math.Atan2(dx, dz) * 180 / Math.PI));
        }
    }
}
