using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Havadaki bir silah. Uzunluklar metre.</summary>
    public sealed class ThrownWeapon
    {
        internal ThrownWeapon(int owner, WeaponSettings weapon) { Owner = owner; Weapon = weapon; }

        public int Owner { get; }
        public WeaponSettings Weapon { get; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double PreviousX { get; internal set; }
        public double PreviousZ { get; internal set; }
        public bool IsReturning { get; internal set; }

        /// <summary>Şu anki yönünde vuruyor mu? Çeken silahlar yalnız gidişte ya da yalnız dönüşte vurur.</summary>
        public bool Strikes => !Weapon.JumpsToThrown && (Weapon.ThrowPull <= 0 || Weapon.ThrowCatches != IsReturning);
        /// <summary>Düştüğü yerde sahibini bekliyor.</summary>
        public bool IsResting { get; internal set; }
        internal int RestEnd;

        private bool _hasPulled;

        /// <summary>Değdiğini kaç metre çekiyor? Yalnız ilk değdiğini çeker; yakalayan silah onunla dönmeye başlar.</summary>
        public double TakePull()
        {
            if (Weapon.ThrowPull <= 0 || _hasPulled) return 0;
            _hasPulled = true;
            if (Weapon.ThrowCatches) IsReturning = true;
            return Weapon.ThrowPull;
        }

        internal double DirectionX, DirectionZ, Travelled;
        internal readonly HashSet<int> Struck = new HashSet<int>();

        /// <summary>Dövüşçü olmayan bir hedefe (yaratık) bu yönde ilk kez mi değiyor? Dövüşçü numaralarıyla karışmasın diye eksi sayı verilir.</summary>
        public bool Touch(int target) => Struck.Add(target);
    }

    /// <summary>
    /// Fırlatılan silahların uçuşu: menziline gider ya da engele çarpar, sonra kendiliğinden sahibine döner. Herkesin içinden
    /// geçer; bir kişiye gidişte ve dönüşte birer kez değer. CombatSim'in Step'inden sonra, her tikte bir kez Step çağrılır.
    /// </summary>
    public sealed class ThrownWeapons
    {
        /// <summary>Sahibinin elinden bu kadar önde çıkar.</summary>
        private const double Start = 0.5;
        /// <summary>Bu uzaklıkta tutulur.</summary>
        private const double CatchRange = 0.5;
        /// <summary>Çekilen, sahibine en çok bu kadar yaklaşır.</summary>
        public const double PullGap = 1.2;

        private readonly CombatSim _sim;
        private readonly Func<int, double, double, bool> _isSolid;
        private readonly List<ThrownWeapon> _flying = new List<ThrownWeapon>();

        /// <param name="isSolid">Bu noktada silahı durduran bir engel var mı (atan, x, z; metre)?</param>
        public ThrownWeapons(CombatSim sim, Func<int, double, double, bool> isSolid)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _isSolid = isSolid ?? throw new ArgumentNullException(nameof(isSolid));
        }

        public IReadOnlyList<ThrownWeapon> Flying => _flying;

        public void Step()
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
                if (!Fly(_flying[i])) _flying.RemoveAt(i);
            foreach (CombatEvent happened in _sim.Events)
                if (happened.Kind == CombatEventKind.WeaponThrown) Launch(_sim.Fighters[happened.Actor]);
        }

        /// <summary>
        /// Misafir, başkasının fırlattığını oda sahibinin bildirmesiyle başlatır. Misafirde uçuş yalnız görüntüdür: simülasyonu
        /// darbe çözmez, silahın ele döndüğünü de oda sahibinin durumu söyler.
        /// </summary>
        public void Launch(int owner) => Launch(_sim.Fighters[owner]);

        private void Launch(Fighter owner)
        {
            if (!owner.IsWeaponAway || owner.Weapon == null) return;
            _flying.RemoveAll(t => t.Owner == owner.Id);
            double angle = owner.ActionDirection * Math.PI / 180;
            var thrown = new ThrownWeapon(owner.Id, owner.Weapon) { DirectionX = Math.Sin(angle), DirectionZ = Math.Cos(angle) };
            thrown.X = thrown.PreviousX = owner.X + thrown.DirectionX * Start;
            thrown.Z = thrown.PreviousZ = owner.Z + thrown.DirectionZ * Start;
            thrown.Travelled = Start;
            _flying.Add(thrown);
            _sim.TrackThrown(owner.Id, thrown.X, thrown.Z, true);
        }

        /// <returns>Hâlâ havada mı?</returns>
        private bool Fly(ThrownWeapon thrown)
        {
            Fighter owner = _sim.Fighters[thrown.Owner];
            // Sahibi öldü, dirildi ya da silahı değişti: havadaki kaybolur
            if (!owner.IsWeaponAway || owner.Weapon != thrown.Weapon) return false;
            if (!owner.IsAlive)
            {
                _sim.ReturnWeapon(owner.Id);
                return false;
            }
            thrown.PreviousX = thrown.X;
            thrown.PreviousZ = thrown.Z;
            if (owner.IsJumping) return true; // sahibi geliyor, kalkan olduğu yerde bekler
            if (thrown.IsResting)
            {
                if (_sim.Tick < thrown.RestEnd) return true;
                thrown.IsResting = false;
                thrown.IsReturning = true;
                _sim.TrackThrown(owner.Id, thrown.X, thrown.Z, false);
            }
            double step = thrown.Weapon.ThrowSpeed / CombatSim.TicksPerSecond;
            if (thrown.IsReturning)
            {
                double dx = owner.X - thrown.X, dz = owner.Z - thrown.Z, distance = Math.Sqrt(dx * dx + dz * dz);
                if (distance <= CatchRange + step)
                {
                    _sim.ReturnWeapon(owner.Id);
                    return false;
                }
                // Dönüşte engel tanımaz; yoksa sahibi silahsız kalabilirdi
                thrown.X += dx / distance * step;
                thrown.Z += dz / distance * step;
            }
            else
            {
                double x = thrown.X + thrown.DirectionX * step, z = thrown.Z + thrown.DirectionZ * step;
                thrown.Travelled += step;
                bool solid = _isSolid(thrown.Owner, x, z);
                if (!solid)
                {
                    thrown.X = x;
                    thrown.Z = z;
                }
                _sim.TrackThrown(owner.Id, thrown.X, thrown.Z, true);
                if (thrown.Weapon.JumpsToThrown && (solid || thrown.Travelled >= thrown.Weapon.ThrowDistance))
                {
                    thrown.IsResting = true;
                    thrown.RestEnd = _sim.Tick + CombatSim.ToTicks(thrown.Weapon.ThrowStay);
                    return true;
                }
                if (solid || thrown.Travelled >= thrown.Weapon.ThrowDistance)
                {
                    Strike(thrown);
                    bool struck = thrown.Strikes;
                    thrown.IsReturning = true;
                    thrown.Struck.Clear();
                    // Uçta duran, aynı anda hem gidişten hem dönüşten vurulmasın
                    if (struck) foreach (Fighter target in _sim.Fighters) if (IsTouching(thrown, target)) thrown.Struck.Add(target.Id);
                    return true;
                }
            }
            Strike(thrown);
            return true;
        }

        private void Strike(ThrownWeapon thrown)
        {
            Fighter owner = _sim.Fighters[thrown.Owner];
            foreach (Fighter target in _sim.Fighters)
            {
                if (!thrown.Strikes) return; // az önce birini yakaladı
                if (!_sim.CanHarm(thrown.Owner, target.Id) || !_sim.CanBeHit(target.Id) || !IsTouching(thrown, target) || !thrown.Struck.Add(target.Id)) continue;
                _sim.Report(new RangedHit(RangedKind.ThrownWeapon, thrown.Owner, target.Id, thrown.PreviousX, thrown.PreviousZ, thrown.Weapon.ThrowDamage,
                    Math.Max(0, Math.Min(thrown.TakePull(), CombatSim.Distance(owner, target) - PullGap)), CombatSim.Direction(target, owner)));
            }
        }

        private static bool IsTouching(ThrownWeapon thrown, Fighter target)
        {
            double dx = target.X - thrown.X, dz = target.Z - thrown.Z;
            return dx * dx + dz * dz <= thrown.Weapon.ThrowRadius * thrown.Weapon.ThrowRadius;
        }
    }
}
