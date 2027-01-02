using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Silah türlerinin kuralları ve silahların özellikleri: atılarak ve dash'ten saldırı, bekletme, cephane, isabetin sonucu.
    /// Hangi silahta ne olduğu WeaponSettings'teki sayılardan okunur; burada silah adı geçmez. Mermilerin uçuşu WeaponField'dadır.
    /// </summary>
    public sealed partial class CombatSim
    {
        /// <summary>Bir saldıranın bir hedefte biriktirdikleri.</summary>
        private sealed class Traces
        {
            public int Stuck, StuckTick = Fighter.Never;
            public double StuckDamage;
            public int Elements, ElementTick = Fighter.Never;
            public int Stacks, StackTick = Fighter.Never;
            public int BloodEnd = Fighter.Never, SealEnd = Fighter.Never;
            public AbilityEffect SealEffect;
        }

        private readonly Dictionary<(int Attacker, int Target), Traces> _traces = new Dictionary<(int, int), Traces>();

        /// <summary>Yaratığın yeri (~Id ile sorulur), metre; yoksa null. Harita verir.</summary>
        public Func<int, (double X, double Z)?> Locate { get; set; }

        // ---- saldırı ve dash tuşu birlikte

        private static bool IsAttack(CombatAction action) => action == CombatAction.Attack || action == CombatAction.AttackHold;

        /// <summary>Saldırı ile dash'e TogetherTime içinde basılırsa atılarak saldırı olur. Doğruysa bu basış başka bir şey yapmaz.</summary>
        private bool PressTogether(Fighter fighter, CombatAction action)
        {
            int window = ToTicks(_settings.TogetherTime);
            bool waiting = fighter.PressTick != Fighter.Never && Tick - fighter.PressTick <= window;
            if (IsAttack(action))
            {
                fighter.WantsLunge = waiting && fighter.Pressed == CombatAction.Dodge;
                if (fighter.Phase != FighterPhase.Dodge || Tick - fighter.PhaseStart > window) return false;
                // Dash yeni başladı: geri alınır, bedeli de iade edilir
                fighter.Stamina = Math.Min(MaxStamina(fighter.Id), fighter.Stamina + _settings.DodgeCost * fighter.Stats.DodgeCost);
                Enter(fighter, FighterPhase.Free, 0);
                fighter.WantsLunge = true;
                return false;
            }
            if (action == CombatAction.Dodge)
            {
                if (waiting && IsAttack(fighter.Pressed)) return fighter.WantsLunge = true;
                if (fighter.Phase == FighterPhase.Windup && fighter.Casting == null && !fighter.IsHeavy && !fighter.IsQuick && Tick - fighter.PhaseStart <= window)
                    return fighter.IsLunging = true;
            }
            fighter.WantsLunge = false;
            return false;
        }

        /// <summary>Dash'in yolu bitince çıkan hızlı saldırı. Uzaktan vuran silahta yoktur: o, dash bitince olağan saldırır.</summary>
        private bool CanQuick(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return fighter.Phase == FighterPhase.Dodge && Tick - fighter.PhaseStart >= ToTicks(_settings.DodgeMoveTime) &&
                IsAttack(fighter.Pressed) && Tick - fighter.PressTick <= ToTicks(_settings.InputMemory) &&
                fighter.Stamina > 0 && !fighter.Ranged && !fighter.IsSwapping && (weapon == null || !weapon.ShootsLight && !weapon.ActsAlways);
        }

        private double QuickTime(Fighter fighter) => _settings.DashStrikeWindup * WindupTime(fighter) / _settings.Windup;

        // ---- hazırlık, bekletme, darbe

        private bool CanFeint(Fighter fighter) => fighter.Casting != null || !(InHand(fighter)?.NoFeint ?? false);

        private void Feint(Fighter fighter)
        {
            WeaponSettings weapon = fighter.Casting != null ? null : InHand(fighter);
            Spend(fighter, weapon != null && weapon.FeintCost > 0 ? weapon.FeintCost : _settings.CancelCost);
            if (weapon == null) return;
            if (weapon.QuickWindup > 0) fighter.QuickEnd = Tick + ToTicks(weapon.QuickTime);
            if (weapon.Elements == ElementSource.Pages) fighter.Page = (fighter.Page + 1) % 3;
        }

        private double WeaponMoveScale(Fighter fighter)
        {
            if (fighter.Casting != null || fighter.IsDashing || fighter.IsLunging) return 0;
            WeaponSettings weapon = InHand(fighter);
            return weapon == null ? 0 : fighter.Phase == FighterPhase.Windup ? weapon.WindupMoveScale : weapon.StrikeMoveScale;
        }

        private static int HitCount(WeaponSettings weapon) => weapon == null ? 1 : Math.Max(1, weapon.Hits);
        private int HitCount(Fighter fighter) => HitCount(InHand(fighter));

        /// <summary>Hazırlık bitti ama tuş basılı: saldırı ağırlaşır ya da hazır bekler.</summary>
        private bool KeepsCharging(Fighter fighter)
        {
            if (!fighter.AttackHeld || fighter.IsLunging || fighter.IsQuick || fighter.IsHolding) return false;
            WeaponSettings weapon = InHand(fighter);
            if (!fighter.IsHeavy && (weapon == null || !weapon.NoHeavy && (!weapon.LeapsToStuck || HasStuck(fighter))))
            {
                // Artık bırakmak ağır saldırıyı hafifletmez; yalnız iptal edilebilir
                fighter.IsHeavy = true;
                fighter.PhaseEnd = Tick + ToTicks(_settings.HeavyCharge);
                Emit(CombatEventKind.ChargeStarted, fighter);
                return true;
            }
            if (weapon == null || weapon.HoldTime <= 0 || weapon.HasAmmo && fighter.Ammo <= 0) return false;
            fighter.IsHolding = true;
            fighter.HoldTick = Tick;
            fighter.PhaseEnd = Tick + ToTicks(weapon.HoldTime);
            return true;
        }

        /// <summary>Bekletilen saldırı bırakılınca, stamina bitince ya da (kendiliğinden vuran silahta) önüne biri girince iner.</summary>
        private void AdvanceArsenal(Fighter fighter)
        {
            if (!IsMirror && fighter.Charge > 0 && Tick - fighter.ChargeTick > ToTicks(fighter.Weapon?.ChargeTime ?? 0)) fighter.Charge = 0; // misafire oda sahibi bildirir
            if (fighter.IsJumping) SteerJump(fighter);
            else if (CanJump(fighter)) StartJump(fighter);
            if (CanQuick(fighter)) StartPressed(fighter);
            if (fighter.Phase == FighterPhase.Strike && fighter.IsLeaping && Tick < fighter.PhaseEnd) FollowLeap(fighter);
            if (!fighter.IsHolding || fighter.Phase != FighterPhase.Windup) return;
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null) return;
            if (weapon.HoldCostPerSecond > 0) Spend(fighter, weapon.HoldCostPerSecond / TicksPerSecond);
            bool release = !fighter.AttackHeld || fighter.Stamina <= 0;
            if (weapon.AutoStrikes)
                foreach (Fighter target in _fighters)
                    if (CanHarm(fighter.Id, target.Id) && target.IsAlive && !IsSafe(target) && Reaches(fighter, target, 0)) release = true;
            if (release) fighter.PhaseEnd = Math.Min(fighter.PhaseEnd, Tick);
        }

        /// <summary>Kendiliğinden vuran silahın önüne bir yaratık girdi.</summary>
        public void ReleaseHold(int id) { if (_fighters[id].IsHolding) _fighters[id].AttackHeld = false; }

        /// <summary>Yayın gerginliği, 0-1. Gerilmeyen silahta -1.</summary>
        public double TensionFraction(int id)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || weapon.TensionTime <= 0) return -1;
            return fighter.IsHolding ? Math.Min(1, (Tick - fighter.HoldTick) / (double)ToTicks(weapon.TensionTime)) : 0;
        }

        /// <summary>Mermisi olan silahta: 1 hazır, arası kuruluyor. Kurulmayan silahta -1.</summary>
        public double LoadFraction(int id)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings weapon = fighter.Weapon;
            if (weapon == null || !weapon.HasAmmo || weapon.LoadTime <= 0) return -1;
            return fighter.Ammo > 0 ? 1 : Math.Min(1, fighter.LoadTicks / (double)ToTicks(weapon.LoadTime));
        }

        /// <summary>Silahın işi ne kadar hazır, 0-1. Beklemesi olmayan silahta -1.</summary>
        public double ActFraction(int id)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || weapon.Act == WeaponAct.None || weapon.ActCooldown <= 0) return -1;
            return Math.Max(0, Math.Min(1, 1 - (fighter.LeapReadyTick - Tick) / (double)ToTicks(weapon.ActCooldown)));
        }

        /// <summary>İş gerçekten yapıldı (ağaç devrildi): beklemesi başlar.</summary>
        public void StartActCooldown(int id)
        {
            WeaponSettings weapon = _fighters[id].Weapon;
            if (weapon != null) _fighters[id].LeapReadyTick = Tick + ToTicks(weapon.ActCooldown);
        }

        private bool Shoots(Fighter fighter, WeaponSettings weapon) =>
            weapon != null && (weapon.Shot == ShotKind.Straight || weapon.Shot == ShotKind.Lob) && (!weapon.HeavyShoots || fighter.IsHeavy) &&
            (!weapon.HasAmmo || fighter.Ammo > 0) && !(weapon.MeleeWithin > 0 && fighter.AimDistance <= weapon.MeleeWithin);

        private bool Cones(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || weapon.Shot != ShotKind.Cone) return false;
            return fighter.Phase == FighterPhase.Strike ? fighter.IsConing : !weapon.HasAmmo || fighter.Ammo > 0;
        }

        private static bool ActsNow(Fighter fighter, WeaponSettings weapon) =>
            weapon != null && weapon.Act != WeaponAct.None && weapon.Act != WeaponAct.FellTree && (fighter.IsHeavy || weapon.ActsAlways);

        private bool WeaponAimsFreely(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return weapon != null && (weapon.ShootsLight || weapon.HeavyShoots && fighter.IsHeavy || ActsNow(fighter, weapon));
        }

        /// <summary>Atış sürerken de nişan izlenir mi? Art arda ateş eden silah için.</summary>
        public bool AimsWhileStriking(int id) => _fighters[id].Phase == FighterPhase.Strike && _fighters[id].IsShooting && (InHand(_fighters[id])?.BurstCount ?? 1) > 1;

        private static bool Recoils(Fighter fighter) => fighter.IsConing && fighter.Weapon != null && fighter.Weapon.Recoil > 0;

        private double StrikeTime(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            double time = Recoils(fighter) ? Math.Max(0.2, _settings.Strike) : _settings.Strike;
            if (weapon == null) return time;
            if (fighter.IsShooting) return time + weapon.BurstGap * (Math.Max(1, weapon.BurstCount) - 1);
            return time + weapon.HitGap * (HitCount(weapon) - 1);
        }

        private void StartStrike(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            bool dash = fighter.IsLunging, quick = fighter.IsQuick, sheathed = IsSheathed(fighter), leap = CanLeap(fighter);
            bool acts = !leap && ActsNow(fighter, weapon), shoots = !leap && !acts && Shoots(fighter, weapon), cones = Cones(fighter);
            fighter.ShotTension = Math.Max(0, TensionFraction(fighter.Id));
            double cost = StrikeCost(fighter, dash);
            if (fighter.HasDiscount && weapon != null) cost = Math.Max(0, cost - weapon.DeflectDiscount);
            fighter.HasDiscount = false;
            fighter.QuickEnd = Fighter.Never;
            Spend(fighter, cost);
            fighter.Struck.Clear();
            if (leap) AimLeap(fighter);
            Enter(fighter, FighterPhase.Strike, ToTicks(dash ? _settings.DashStrike : leap ? fighter.Weapon.LeapTime : _settings.Strike));
            fighter.IsDashing = dash;
            fighter.IsQuick = quick;
            fighter.IsLeaping = leap;
            fighter.IsActing = acts;
            fighter.IsShooting = shoots;
            fighter.IsConing = cones;
            if (!dash && !leap) fighter.PhaseEnd = Tick + ToTicks(StrikeTime(fighter));
            if (leap) fighter.LeapReadyTick = Tick + ToTicks(fighter.Weapon.LeapCooldown);
            BlastOrPulse(fighter);
            DrawOrThrow(fighter, sheathed);
            Emit(CombatEventKind.StrikeStarted, fighter);
            if (shoots || cones) UseAmmo(fighter, weapon);
            if (shoots) Fire(fighter, weapon);
            if (acts && weapon.Act != WeaponAct.Raise) fighter.IsWeaponAway = true;
            if (acts || weapon != null && weapon.Act == WeaponAct.FellTree && fighter.IsHeavy && Tick >= fighter.LeapReadyTick) Emit(CombatEventKind.Acted, fighter);
            if (weapon != null && weapon.Plays) BuffAllies(fighter, weapon, fighter.X, fighter.Z, weapon.Range);
        }

        private static void UseAmmo(Fighter fighter, WeaponSettings weapon)
        {
            if (!weapon.HasAmmo) return;
            fighter.AmmoOf[fighter.Hand]--;
            fighter.LoadTicks = 0;
            fighter.GuardUsed = false;
        }

        private void Fire(Fighter fighter, WeaponSettings weapon)
        {
            fighter.BurstFired = fighter.Phase == FighterPhase.Strike && fighter.PhaseStart == Tick ? 1 : fighter.BurstFired + 1;
            fighter.ShotElement = weapon.Elements == ElementSource.Pages ? (DamageElement)(fighter.Page + 1) : DamageElement.None;
            if (weapon.Elements == ElementSource.Pages) fighter.Page = (fighter.Page + 1) % 3;
            if (weapon.ChainTargets > 0) fighter.IsWeaponAway = true;
            Emit(CombatEventKind.ShotFired, fighter);
        }

        /// <summary>Aynı saldırının sonraki vuruşu ya da atışı.</summary>
        private void RepeatStrike(Fighter fighter)
        {
            int hits = HitCount(fighter);
            if (hits < 2 || fighter.IsDashing) return;
            int index = Math.Min(hits - 1, (Tick - fighter.PhaseStart) / ToTicks(InHand(fighter).HitGap));
            if (index <= fighter.HitIndex) return;
            fighter.HitIndex = index;
            fighter.Struck.Clear();
            Emit(CombatEventKind.StrikeRepeated, fighter);
        }

        private void AdvanceBurst(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (fighter.Phase != FighterPhase.Strike || !fighter.IsShooting || fighter.IsDashing || weapon == null || weapon.BurstCount < 2) return;
            TrackAim(fighter);
            if (fighter.BurstFired < weapon.BurstCount && Tick - fighter.PhaseStart >= fighter.BurstFired * ToTicks(weapon.BurstGap)) Fire(fighter, weapon);
        }

        // ---- cephane

        private static bool IsSpent(Fighter fighter) => fighter.Weapon != null && fighter.Weapon.AmmoDrops && fighter.Ammo <= 0;

        private static void FillNew(Fighter fighter, int hand, WeaponSettings weapon)
        {
            if (fighter.Weapons[hand] != weapon) fighter.AmmoOf[hand] = weapon?.AmmoMax ?? 0;
        }

        /// <summary>Yerdeki kendi silahını aldı.</summary>
        internal void PickUp(int id, WeaponSettings weapon)
        {
            Fighter fighter = _fighters[id];
            for (int i = 0; i < HandCount; i++)
                if (fighter.Weapons[i] == weapon && fighter.AmmoOf[i] < weapon.AmmoMax)
                {
                    fighter.AmmoOf[i]++;
                    fighter.HasRetrieved = weapon.RetrievedDamage > 0;
                    return;
                }
        }

        internal bool Holds(int id, WeaponSettings weapon) => _fighters[id].Weapons[0] == weapon || _fighters[id].Weapons[1] == weapon;

        /// <summary>Bu adımda dururken kurar. Yürümek bekletir, darbe yemek sıfırlar.</summary>
        private void Load(Fighter fighter)
        {
            WeaponSettings weapon = fighter.Weapon;
            if (weapon == null || weapon.LoadTime <= 0 || fighter.IsWeaponAway || fighter.Ammo >= weapon.AmmoMax) return;
            if (fighter.Phase != FighterPhase.Free || fighter.IsSwapping || weapon.LoadsStanding && Tick - fighter.MovedTick <= 1) return;
            if (++fighter.LoadTicks < ToTicks(weapon.LoadTime)) return;
            fighter.LoadTicks = 0;
            fighter.GuardUsed = false;
            fighter.AmmoOf[fighter.Hand] = weapon.AmmoMax;
            Emit(CombatEventKind.Loaded, fighter);
        }

        /// <summary>Silahı kurarken kendini öne karşı koruyor mu?</summary>
        public bool GuardsWhileLoading(int id) => GuardsWhileLoading(_fighters[id]);
        private bool GuardsWhileLoading(Fighter fighter) =>
            fighter.Weapon != null && fighter.Weapon.LoadGuard && !fighter.IsWeaponAway && fighter.LoadTicks > 0 && !fighter.GuardUsed &&
            fighter.Phase == FighterPhase.Free && Tick - fighter.MovedTick > 1;

        /// <summary>Merminin hasarı, atanın gücüyle; hedefin zırhından önce.</summary>
        internal double ShotPower(Fighter fighter, WeaponSettings weapon)
        {
            double damage = fighter.HasRetrieved && weapon.RetrievedDamage > 0 ? weapon.RetrievedDamage : weapon.ShotDamage;
            fighter.HasRetrieved = false;
            return damage * (1 + (weapon.TensionDamage - 1) * fighter.ShotTension) *
                (weapon.Elements == ElementSource.Pages ? fighter.Stats.SpellDamage : fighter.Stats.ProjectileDamage) * (fighter.IsHeavy ? fighter.Stats.HeavyDamage : 1);
        }

        // ---- isabet

        private Traces TracesOf(int attacker, int target)
        {
            if (_traces.TryGetValue((attacker, target), out Traces traces)) return traces;
            if (_traces.Count > 200) _traces.Clear(); // uzun oyunda ölülerinki birikmesin
            return _traces[(attacker, target)] = new Traces();
        }

        /// <summary>Hedefte saplı duran ok ya da iğne sayısı.</summary>
        public int StuckIn(int attacker, int target) =>
            _traces.TryGetValue((attacker, target), out Traces t) && Tick - t.StuckTick <= ToTicks(_settings.StickTime) ? t.Stuck : 0;

        private DamageElement ElementOf(Fighter fighter)
        {
            switch (InHand(fighter)?.Elements ?? ElementSource.None)
            {
                case ElementSource.Rune: return Tick < fighter.RuneEnd ? fighter.RuneElement : DamageElement.None;
                case ElementSource.Twin: return fighter.HitIndex == 0 ? DamageElement.Cold : DamageElement.Fire;
                default: return DamageElement.None;
            }
        }

        /// <summary>Eldivenin taşıdığı element; yoksa None.</summary>
        public DamageElement CarriedElement(int id) => InHand(_fighters[id])?.Elements == ElementSource.Rune ? ElementOf(_fighters[id]) : DamageElement.None;

        private static void CarryRune(Fighter fighter, DamageElement element, int until) { fighter.RuneElement = element; fighter.RuneEnd = until; }

        private void CarryRune(Fighter fighter, DamageElement element)
        {
            foreach (WeaponSettings weapon in fighter.Weapons)
                if (element != DamageElement.None && weapon != null && weapon.RuneTime > 0) CarryRune(fighter, element, Tick + ToTicks(weapon.RuneTime));
        }

        private HitTarget View(Fighter target)
        {
            double poison = 0;
            foreach (ActiveEffect e in target.EffectList)
                if (e.Effect.DamagePerSecond > 0) poison += e.Effect.DamagePerSecond * e.Power * Math.Max(0, e.EndTick - Tick) / TicksPerSecond;
            bool slowed = target.Stats.MoveSpeed < target.BaseStats.MoveSpeed - 1e-9;
            return new HitTarget
            {
                Id = target.Id, X = target.X, Z = target.Z, Facing = target.Facing, IsSlowed = slowed, IsWindingUp = target.Phase == FighterPhase.Windup,
                IsWeak = slowed || target.Phase == FighterPhase.Staggered || target.Phase == FighterPhase.Exhausted || target.Phase == FighterPhase.Open,
                Poison = poison * _settings.PoisonOnPlayers * target.Stats.PoisonTaken
            };
        }

        /// <summary>Silah ya da mermisi bir yaratığa değdi. Sonucunu harita uygular.</summary>
        /// <param name="shot">Mermi ise atan silah, yakın darbede null.</param>
        /// <param name="damage">Merminin hasarı; yakın darbede kullanılmaz.</param>
        public WeaponTouch TouchCreature(int id, in HitTarget target, WeaponSettings shot = null, double damage = 0, DamageElement element = DamageElement.None)
        {
            Fighter attacker = _fighters[id];
            WeaponTouch touch = shot != null ? Touch(attacker, target, shot, damage, true, element)
                : Touch(attacker, target, InHand(attacker), StrikeDamage(id, target.Id), false, ElementOf(attacker));
            if (touch.Tethers) Tether(attacker, target.Id, shot ?? InHand(attacker));
            return touch;
        }

        /// <summary>Silahın bu isabete kattıkları. Saldıranın ve hedefte biriken izlerin sayaçlarını ilerletir.</summary>
        private WeaponTouch Touch(Fighter attacker, in HitTarget target, WeaponSettings weapon, double damage, bool shot, DamageElement element)
        {
            damage = Sharpen(attacker, damage, shot);
            var touch = new WeaponTouch { Damage = damage, Element = element };
            Traces traces = TracesOf(attacker.Id, target.Id);
            bool heavy = attacker.IsHeavy && !shot, popper = weapon == null || weapon.StickMax == 0;
            if (Tick - traces.StuckTick > ToTicks(_settings.StickTime)) traces.Stuck = 0;
            double popped = 0; // sökülenler öteki çarpanlarla büyümez
            // Saplı okları öteki eldeki yakın silah, iğneleri aynı silahın atılması söker
            if (!shot && traces.Stuck > 0 && (popper || weapon.PopsOnLunge && attacker.IsDashing))
            {
                popped = traces.Stuck * traces.StuckDamage;
                touch.Popped = traces.Stuck;
                traces.Stuck = 0;
                Emit(CombatEventKind.Popped, attacker);
            }
            if (weapon == null)
            {
                touch.Damage += popped;
                return touch;
            }

            double dx = target.X - attacker.X, dz = target.Z - attacker.Z;
            bool tip = weapon.TipFrom <= 0 || shot || dx * dx + dz * dz >= weapon.TipFrom * weapon.TipFrom;
            if (!tip) touch.Damage *= weapon.CloseDamage / weapon.Damage;
            if (weapon.WeakDamage > 0 && target.IsWeak) touch.Damage *= weapon.WeakDamage / weapon.Damage;
            if (weapon.SlowedBonus > 0 && attacker.HitIndex > 0 && target.IsSlowed) touch.Damage += weapon.SlowedBonus;
            if (weapon.HeadShare > 0) touch.Damage *= 1 + weapon.HeadShare * Math.Sqrt(attacker.Heads);
            if (weapon.OathShare > 0)
            {
                if (attacker.OathTarget == NoTarget) attacker.OathTarget = target.Id;
                touch.Damage *= attacker.OathTarget == target.Id ? 1 + weapon.OathShare : 1 - weapon.OathShare;
            }
            if (weapon.AmbushDamage > 0 && !attacker.AmbushUsed && Tick - attacker.CoverTick <= ToTicks(weapon.AmbushTime))
            {
                attacker.AmbushUsed = true;
                touch.Damage = Math.Max(touch.Damage, weapon.AmbushDamage * attacker.Stats.MeleeDamage);
            }
            if (weapon.LungeBonus > 0)
            {
                if (attacker.IsDashing) attacker.LungeBonusEnd = Tick + ToTicks(weapon.LungeBonusTime);
                else if (!heavy && Tick <= attacker.LungeBonusEnd)
                {
                    touch.Damage += weapon.LungeBonus;
                    attacker.LungeBonusEnd = Fighter.Never;
                }
            }
            if (weapon.StickMax > 0 && (shot || !(weapon.PopsOnLunge && attacker.IsDashing)))
            {
                traces.Stuck = Math.Min(weapon.StickMax, traces.Stuck + 1);
                traces.StuckDamage = weapon.StickDamage;
                traces.StuckTick = Tick;
            }
            if (weapon.LeapsToStuck && shot)
            {
                attacker.StuckTarget = target.Id;
                attacker.StuckEnd = Tick + ToTicks(weapon.StackTime);
            }
            if (weapon.ElementSet != 0 && element != DamageElement.None)
            {
                if (Tick - traces.ElementTick > ToTicks(_settings.ElementTime)) traces.Elements = 0;
                traces.Elements |= 1 << (int)element - 1;
                traces.ElementTick = Tick;
                if ((traces.Elements & weapon.ElementSet) == weapon.ElementSet)
                {
                    touch.Damage += weapon.ElementBonus;
                    traces.Elements = 0;
                }
            }
            if (weapon.Harvests && heavy)
            {
                touch.Damage += target.Poison;
                touch.ClearsPoison = target.Poison > 0;
            }
            if (weapon.StackHits > 0)
            {
                if (Tick - traces.StackTick > ToTicks(weapon.StackTime)) traces.Stacks = 0;
                traces.StackTick = Tick;
                if (++traces.Stacks >= weapon.StackHits)
                {
                    traces.Stacks = 0;
                    touch.Sleep = weapon.SleepTime;
                    touch.DashLock = weapon.DashLockTime;
                }
            }
            if (weapon.StealCooldown > 0 && Tick >= attacker.StealReadyTick && Math.Abs(Difference(target.Facing, Math.Atan2(-dx, -dz) * 180 / Math.PI)) > 120)
            {
                attacker.StealReadyTick = Tick + ToTicks(weapon.StealCooldown);
                touch.Steals = true;
            }
            touch.StaminaDamage = heavy ? weapon.HeavyStaminaDamage : weapon.StaminaDamage;
            if (heavy && tip) touch.Push = weapon.HeavyPush;
            if (weapon.InterruptStagger > 0 && target.IsWindingUp) touch.Stagger = weapon.InterruptStagger;
            if (weapon.FoeEffect.Duration > 0 && (shot || attacker.HitIndex == 0 && !weapon.HeavyShoots)) touch.Effect = weapon.FoeEffect;
            touch.Tethers = weapon.TetherTime > 0 && heavy;
            touch.Charm = weapon.CharmTime;
            touch.Damage += popped;
            if (weapon.Charges && !shot) touch.Damage += Release(attacker);
            return touch;
        }

        /// <summary>İsabetin dövüşçüye bıraktıkları; hasar ve sendeletme uygulandıktan sonra.</summary>
        private void AfterTouch(Fighter attacker, Fighter target, WeaponSettings weapon, in WeaponTouch touch)
        {
            if (touch.StaminaDamage > 0) Spend(target, touch.StaminaDamage * attacker.Stats.StaminaDamage);
            if (touch.Push > 0 && target.Phase == FighterPhase.Staggered && target.PhaseStart == Tick)
            {
                target.PushDistance = touch.Push;
                target.PushDirection = Normalize(Direction(attacker, target));
            }
            if (touch.Effect != null) AddEffect(target, touch.Effect, "Silah", attacker.Id, 1, 1);
            if (touch.ClearsPoison && target.EffectList.RemoveAll(e => e.Effect.DamagePerSecond > 0) > 0) Combine(target);
            if (weapon == null || target.Health <= 0) return;
            if (touch.DashLock > 0) target.DashLockEnd = Math.Max(target.DashLockEnd, Tick + ToTicks(touch.DashLock));
            if (touch.Sleep > 0) PutToSleep(target, touch.Sleep);
            if (touch.Tethers) Tether(attacker, target.Id, weapon);
            if (touch.Steals) Emit(CombatEventKind.Stole, attacker, target);
            if (weapon.RevealTime > 0) target.RevealedEnd = Tick + ToTicks(weapon.RevealTime);
            if (weapon.SilenceTime > 0) Silence(target, ToTicks(weapon.SilenceTime));
            if (weapon.BlockTax <= 0) return;
            target.TaxCount = Tick < target.TaxEnd ? Math.Min(weapon.BlockTaxMax, target.TaxCount + 1) : 1;
            target.TaxEnd = Tick + ToTicks(weapon.BlockTaxTime);
            target.BlockTax = target.TaxCount * weapon.BlockTax;
        }

        private double Tax(Fighter fighter) => Tick < fighter.TaxEnd ? fighter.BlockTax : 0;

        /// <summary>Çıkmış darbe kesilmez; durdurulamayan ve kırılan uyumaz.</summary>
        private void PutToSleep(Fighter target, double seconds)
        {
            if (IsUnstoppable(target) || target.Phase == FighterPhase.Strike || target.Phase == FighterPhase.Exhausted || target.Phase == FighterPhase.Dead) return;
            target.PressTick = Fighter.Never;
            Enter(target, FighterPhase.Staggered, ToTicks(seconds));
            target.PushDistance = 0;
            target.IsAsleep = true;
            Emit(CombatEventKind.Slept, target);
        }

        /// <summary>Yalnız süren beklemeler uzar; hazır yetenek kapanmaz.</summary>
        private void Silence(Fighter target, int ticks)
        {
            foreach (object key in new List<object>(target.Cooldowns.Keys))
            {
                (int start, int end) = target.Cooldowns[key];
                if (end > Tick) target.Cooldowns[key] = (start, end + ticks);
            }
        }

        private void ResolveShot(RangedHit hit, Outcome outcome)
        {
            Fighter attacker = _fighters[hit.Attacker], target = _fighters[hit.Target];
            WeaponSettings weapon = hit.Weapon;
            if (outcome != Outcome.Hit)
            {
                target.BlockMet = true;
                if (outcome == Outcome.Deflected) GrantDiscount(target);
                else if (!(InHand(target)?.DropsArrows ?? false))
                    Spend(target, (weapon.ShotBlockedCost > 0 ? weapon.ShotBlockedCost : _settings.WeaponShot.BlockedCost) * attacker.Stats.StaminaDamage * target.Stats.BlockedCost * BlockedScale(target));
                HeatUp(target, outcome == Outcome.Deflected);
                Absorb(target, attacker, hit.Damage, outcome == Outcome.Deflected, false);
                Emit(outcome == Outcome.Blocked ? CombatEventKind.Blocked : CombatEventKind.Deflected, attacker, target);
                return;
            }
            WeaponTouch touch = Touch(attacker, View(target), weapon, hit.Damage, true, hit.Element);
            double damage = touch.Damage;
            if (target.Phase == FighterPhase.Exhausted) damage *= attacker.Stats.ExhaustedDamage;
            AddVenom(attacker, target, damage);
            damage = Harm(target, damage * target.Stats.DamageTaken * Taken(hit.Element, target));
            CountHarm(attacker, target);
            Dealt(attacker.Id, target.Id, damage, null);
            Emit(CombatEventKind.Hit, attacker, target);
            double stagger = hit.IsPinned ? weapon.PinTime : touch.Stagger > 0 ? touch.Stagger : weapon.ShotStagger > 0 ? weapon.ShotStagger : _settings.WeaponShot.Stagger;
            Stagger(target, stagger);
            if (hit.Pull > 0) PushAway(target, hit.Pull, hit);
            AfterTouch(attacker, target, weapon, touch);
        }

        // ---- kalkan

        private readonly List<(int Defender, int Source, double Damage)> _reflections = new List<(int, int, double)>();
        /// <summary>Son adımda yaratıklara geri yansıyan hasar; Source ~Id'dir. Harita uygular.</summary>
        public IReadOnlyList<(int Defender, int Source, double Damage)> Reflections => _reflections;

        /// <summary>Birikmiş güç, 0-1. Biriktirmeyen silahta -1.</summary>
        public double ChargeFraction(int id) { WeaponSettings w = InHand(_fighters[id]); return w == null || !w.Charges ? -1 : Math.Min(1, _fighters[id].Charge / w.ChargeMax); }

        /// <summary>Blok bir darbe karşıladı: yakın darbe yansır, yansımayan kalkanda birikir.</summary>
        /// <param name="attacker">Vuran dövüşçü; yaratıkta null, yerine source gelir.</param>
        private void Absorb(Fighter defender, Fighter attacker, double damage, bool deflected, bool close, int source = NoTarget)
        {
            WeaponSettings weapon = InHand(defender);
            if (weapon == null || damage <= 0 || IsMirror) return;
            double back = close ? damage * (deflected ? weapon.DeflectReflect : weapon.BlockReflect) : 0;
            if (back > 0)
            {
                if (attacker == null) { _reflections.Add((defender.Id, source, back)); return; }
                Harm(attacker, back * attacker.Stats.DamageTaken);
                CountHarm(defender, attacker);
                Emit(CombatEventKind.Reflected, defender, attacker);
                return;
            }
            if (!weapon.Charges) return;
            defender.Charge = Math.Min(weapon.ChargeMax, defender.Charge + damage * weapon.ChargeShare);
            defender.ChargeTick = Tick;
        }

        /// <summary>Biriken gücü bu darbeye verir. Aynı darbe birkaç kişiye değerse hepsine eklenir.</summary>
        private static double Release(Fighter fighter)
        {
            if (fighter.Charge > 0)
            {
                fighter.Released = fighter.Charge;
                fighter.ReleaseStart = fighter.PhaseStart;
                fighter.Charge = 0;
            }
            return fighter.ReleaseStart == fighter.PhaseStart ? fighter.Released : 0;
        }

        /// <summary>Fırlatılan silah şimdi burada.</summary>
        internal void TrackThrown(int id, double x, double z, bool canJump)
        {
            Fighter fighter = _fighters[id];
            fighter.ThrownX = x; fighter.ThrownZ = z; fighter.CanJumpToThrown = canJump;
        }

        /// <summary>Fırlatmanın toparlanması beklenmez: kalkan daha havadayken de zıplanır.</summary>
        private bool CanJump(Fighter fighter) =>
            fighter.IsWeaponAway && fighter.CanJumpToThrown && fighter.Weapon != null && fighter.Weapon.JumpsToThrown && fighter.Stamina > 0 && !fighter.WantsLunge &&
            (fighter.Phase == FighterPhase.Free || fighter.Phase == FighterPhase.Recovery) && IsAttack(fighter.Pressed) && Tick - fighter.PressTick <= ToTicks(_settings.InputMemory);

        private void StartJump(Fighter fighter)
        {
            fighter.PressTick = Fighter.Never;
            Spend(fighter, fighter.Weapon.Cost);
            fighter.Struck.Clear();
            Enter(fighter, FighterPhase.Strike, ToTicks(fighter.Weapon.LeapTime));
            fighter.IsHeavy = false;
            fighter.Casting = null;
            fighter.IsLeaping = true;
            SteerJump(fighter);
            Emit(CombatEventKind.StrikeStarted, fighter);
        }

        /// <summary>Kalan yolu kalan süreye böler; zıplama başlayınca kalkan yerinde durur.</summary>
        private void SteerJump(Fighter fighter)
        {
            if (Tick >= fighter.PhaseEnd) return;
            double dx = fighter.ThrownX - fighter.X, dz = fighter.ThrownZ - fighter.Z, gap = Math.Sqrt(dx * dx + dz * dz);
            fighter.LeapLength = Math.Min(fighter.Weapon.JumpDistance, gap * (fighter.PhaseEnd - fighter.PhaseStart) / (fighter.PhaseEnd - Tick));
            if (gap > 0.05) fighter.ActionDirection = fighter.Facing = Normalize(Math.Atan2(dx, dz) * 180 / Math.PI);
        }

        /// <summary>Kalkan ele geçer, iniş çevresine vurur.</summary>
        private void LandJump(Fighter fighter)
        {
            ReturnWeapon(fighter.Id);
            fighter.Struck.Clear();
            Enter(fighter, FighterPhase.Strike, ToTicks(_settings.Strike));
            fighter.IsBlasting = true;
            Emit(CombatEventKind.Blasted, fighter);
            Emit(CombatEventKind.StrikeStarted, fighter);
        }

        // ---- savuşturma

        private void GrantDiscount(Fighter defender) { if ((InHand(defender)?.DeflectDiscount ?? 0) > 0) defender.HasDiscount = true; }

        private void AfterDeflect(Fighter defender, Fighter attacker)
        {
            GrantDiscount(defender);
            double behind = InHand(defender)?.ThrowBehind ?? 0;
            if (behind <= 0 || IsUnstoppable(attacker)) return;
            attacker.PressTick = Fighter.Never;
            Enter(attacker, FighterPhase.Staggered, ToTicks(_settings.ThrownStagger));
            attacker.PushDistance = Distance(attacker, defender) + behind;
            attacker.PushDirection = Normalize(Direction(attacker, defender));
        }

        private bool StaysSteady(Fighter target, double seconds) =>
            target.Phase == FighterPhase.Windup && target.Casting == null && seconds <= _settings.StaggerTime + 1e-9 && (InHand(target)?.SteadyWindup ?? false);

        // ---- saplanan bıçağa atılma

        private bool HasStuck(Fighter fighter) => Tick <= fighter.StuckEnd && PlaceOf(fighter.StuckTarget) != null;

        private (double X, double Z)? PlaceOf(int target)
        {
            if (target == NoTarget) return null;
            if (target < 0) return Locate?.Invoke(target);
            Fighter fighter = _fighters[target];
            return fighter.IsPresent && fighter.IsAlive ? (fighter.X, fighter.Z) : ((double, double)?)null;
        }

        private void AimLeap(Fighter fighter)
        {
            fighter.LeapLength = fighter.Weapon.LeapDistance;
            if (!fighter.Weapon.LeapsToStuck) return;
            SteerLeap(fighter, 1, 1);
            fighter.StuckEnd = Fighter.Never;
        }

        /// <summary>Atılma kaçan hedefe yetişmek için en çok bu kadar hızlanır.</summary>
        private const double LeapCatchUp = 1.5;

        /// <summary>Hedef atılma sürerken kaçarsa eski yerine değil, o an durduğu yere gidilir. Hedef yok olursa son yön sürer.</summary>
        private void FollowLeap(Fighter fighter)
        {
            if (fighter.Weapon == null || !fighter.Weapon.LeapsToStuck) return;
            SteerLeap(fighter, (fighter.PhaseEnd - Tick) / (double)Math.Max(1, fighter.PhaseEnd - fighter.PhaseStart), LeapCatchUp);
        }

        /// <param name="left">Atılmanın kalan payı, 0-1. Kalan yol kalan sürede alınır; hız, LeapDistance'ın hızının rush katını geçmez.</param>
        private void SteerLeap(Fighter fighter, double left, double rush)
        {
            if (!(PlaceOf(fighter.StuckTarget) is (double X, double Z) to)) return;
            double dx = to.X - fighter.X, dz = to.Z - fighter.Z, gap = Math.Sqrt(dx * dx + dz * dz);
            fighter.LeapLength = Math.Max(0, Math.Min(fighter.Weapon.LeapDistance * rush, (gap - 1) / left));
            if (gap > 1e-3) fighter.ActionDirection = fighter.Facing = Normalize(Math.Atan2(dx, dz) * 180 / Math.PI);
        }

        /// <summary>Atılmanın gideceği hedefin şu anki yeri; hedefe atılmayan silahta ya da hedef bilinmiyorsa yanlış.</summary>
        public bool TryLeapTarget(int id, out double x, out double z)
        {
            Fighter fighter = _fighters[id];
            (double X, double Z)? to = fighter.Weapon != null && fighter.Weapon.LeapsToStuck ? PlaceOf(fighter.StuckTarget) : null;
            x = to?.X ?? 0; z = to?.Z ?? 0;
            return to != null;
        }

        // ---- bağ

        private void Tether(Fighter attacker, int target, WeaponSettings weapon)
        {
            void Bind(Fighter fighter, int to)
            {
                fighter.TetherTarget = to;
                fighter.TetherEnd = Tick + ToTicks(weapon.TetherTime);
                fighter.TetherLength = weapon.TetherLength;
            }
            Bind(attacker, target);
            if (target >= 0) Bind(_fighters[target], attacker.Id);
            _events.Add(new CombatEvent(Tick, CombatEventKind.Tethered, attacker.Id, target >= 0 ? target : -1));
        }

        /// <summary>Dash bağı koparır ve iki kat stamina yer.</summary>
        private bool BreakTether(Fighter fighter)
        {
            if (Tick >= fighter.TetherEnd) return false;
            fighter.TetherEnd = Fighter.Never;
            if (fighter.TetherTarget >= 0) _fighters[fighter.TetherTarget].TetherEnd = Fighter.Never;
            return true;
        }

        /// <summary>Bağlıysa bağın öteki ucu ve boyu. Yürüyüş bundan uzağa gidemez; yaratık da bu uca çekilir.</summary>
        public bool TryTether(int id, out double x, out double z, out double length, out int target)
        {
            Fighter fighter = _fighters[id];
            x = fighter.TetherX; z = fighter.TetherZ; length = fighter.TetherLength; target = fighter.TetherTarget;
            return fighter.IsAlive && Tick < fighter.TetherEnd;
        }

        // ---- güçlendirme ve öldürme

        /// <summary>Çevredeki dostlara ve kendisine silahın AllyEffect'ini verir.</summary>
        internal void BuffAllies(Fighter fighter, WeaponSettings weapon, double x, double z, double range)
        {
            if (weapon.AllyEffect.Duration <= 0) return;
            foreach (Fighter ally in _fighters)
            {
                double dx = ally.X - x, dz = ally.Z - z;
                if (!ally.IsPresent || !ally.IsAlive || !AreFriends(ally, fighter) || dx * dx + dz * dz > range * range) continue;
                AddEffect(ally, weapon.AllyEffect, "Silah", fighter.Id, 1, 1);
                ActiveEffect active = ally.EffectList.Find(e => e.Effect == weapon.AllyEffect && e.Source == fighter.Id);
                active.HitsLeft = weapon.AllyHits;
                active.GuardsLeft = weapon.AllyGuards;
            }
        }

        /// <summary>Yerdeki bir alanın içinde durana etkisi; her tikte yenilenir.</summary>
        internal void Soak(int id, int source, AbilityEffect effect) => AddEffect(_fighters[id], effect, "Silah", source, 1, 1);

        /// <summary>Üşütür: yürüyüşü yavaşlar. Soğuk direnci süreyi kısaltır, kısa olan uzunu kesmez.</summary>
        public void ChillFor(int id, double seconds)
        {
            Fighter fighter = _fighters[id];
            double time = seconds * fighter.Stats.ColdTaken;
            ActiveEffect old = fighter.EffectList.Find(e => e.Effect == Chill && e.Source == id);
            if (time > 0 && (old == null || old.EndTick < Tick + ToTicks(time))) AddEffect(fighter, Chill, ChillName, id, 1, 1, time);
        }

        /// <summary>Bir isabet sayılı güçlendirmeyi, bir darbe yemek sayılı korumayı tüketir.</summary>
        private void CountHarm(Fighter attacker, Fighter target)
        {
            target.LastHurtBy = attacker?.Id ?? -1;
            if (attacker != null) CountHit(attacker.Id);
            for (int i = target.EffectList.Count - 1; i >= 0; i--)
                if (target.EffectList[i].GuardsLeft > 0 && --target.EffectList[i].GuardsLeft == 0) { target.EffectList.RemoveAt(i); Combine(target); }
        }

        /// <summary>Bu dövüşçünün bir darbesi değdi; yaratıklarda harita bildirir.</summary>
        public void CountHit(int id)
        {
            Fighter fighter = _fighters[id];
            for (int i = fighter.EffectList.Count - 1; i >= 0; i--)
                if (fighter.EffectList[i].HitsLeft > 0 && --fighter.EffectList[i].HitsLeft == 0) { fighter.EffectList.RemoveAt(i); Combine(fighter); }
        }

        private void CreditKill(Fighter dead)
        {
            dead.Heads = 0;
            if (dead.LastHurtBy >= 0 && CanHarm(dead.LastHurtBy, dead.Id)) Killed(dead.LastHurtBy, _settings.PlayerScore, false);
        }

        /// <summary>Bu dövüşçü bir yaratık ya da oyuncu öldürdü.</summary>
        public void Killed(int id, double score, bool creature = true)
        {
            Fighter fighter = _fighters[id];
            if (fighter.IsAlive && fighter.Stats.KillHeal > 0) HealBy(fighter, fighter.Stats.KillHeal);
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null) return;
            if (weapon.HeadShare > 0) fighter.Heads += score;
            if (weapon.KillMax <= 0 || !creature) return;
            ActiveEffect old = fighter.EffectList.Find(e => e.Effect == weapon.AllyEffect && e.Source == id);
            AddEffect(fighter, weapon.AllyEffect, "Silah", id, Math.Min(weapon.KillMax, (old?.Scale ?? 0) + 1), 1);
        }

        // ---- dikilen silah

        private static bool LeavesCaster(AbilitySettings ability) =>
            ability.Shape == AbilityShape.Cone || ability.Shape == AbilityShape.Circle || ability.Shape == AbilityShape.Projectile || ability.Shape == AbilityShape.Ground;

        private static bool CastsFromPlant(Fighter fighter) => fighter.IsPlanted && fighter.Casting != null && LeavesCaster(fighter.Casting);

        internal void Plant(int id, double x, double z)
        {
            Fighter fighter = _fighters[id];
            fighter.IsPlanted = true;
            fighter.PlantX = x;
            fighter.PlantZ = z;
        }

        private void Unplant(Fighter fighter) { fighter.IsPlanted = false; ReturnWeapon(fighter.Id); }

        /// <summary>Süren yeteneğin çıktığı yer, yönü ve yere nişanın uzaklığı. Asa dikiliyse oradan imlece doğrudur.</summary>
        public void CastPoint(int id, out double x, out double z, out double direction, out double distance)
        {
            Fighter fighter = _fighters[id];
            x = fighter.X; z = fighter.Z; direction = fighter.ActionDirection; distance = fighter.AimDistance;
            if (!CastsFromPlant(fighter)) return;
            double angle = direction * Math.PI / 180, dx = x + Math.Sin(angle) * distance - fighter.PlantX, dz = z + Math.Cos(angle) * distance - fighter.PlantZ;
            x = fighter.PlantX; z = fighter.PlantZ;
            distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance > 0.1) direction = Normalize(Math.Atan2(dx, dz) * 180 / Math.PI);
        }

        // ---- adımın sonu ve sıfırlama

        private void FinishArsenal(Fighter fighter)
        {
            if (!fighter.IsAlive) { BreakTether(fighter); return; }
            if (fighter.InCover) { fighter.CoverTick = Tick; fighter.AmbushUsed = false; }
            if (!fighter.InFight) fighter.OathTarget = NoTarget;
            Load(fighter);
            if (IsMirror || Tick >= fighter.TetherEnd) return;
            if (PlaceOf(fighter.TetherTarget) is (double X, double Z) end) { fighter.TetherX = end.X; fighter.TetherZ = end.Z; }
            else fighter.TetherEnd = Fighter.Never;
        }

        private void ResetArsenal(Fighter fighter)
        {
            for (int i = 0; i < HandCount; i++) fighter.AmmoOf[i] = fighter.Weapons[i]?.AmmoMax ?? 0;
            BreakTether(fighter);
            fighter.IsPlanted = fighter.WantsLunge = fighter.GuardUsed = fighter.HasRetrieved = fighter.AmbushUsed = false;
            fighter.LoadTicks = fighter.Page = 0;
            fighter.CanJumpToThrown = false;
            fighter.Heads = fighter.Charge = 0;
            fighter.QuickEnd = fighter.LungeBonusEnd = fighter.DashLockEnd = fighter.RevealedEnd = fighter.StealReadyTick = fighter.CoverTick = fighter.RuneEnd = fighter.StuckEnd = fighter.TaxEnd = fighter.TetherEnd = Fighter.Never;
            fighter.OathTarget = fighter.StuckTarget = fighter.TetherTarget = NoTarget;
            fighter.LastHurtBy = -1;
            foreach (KeyValuePair<(int Attacker, int Target), Traces> t in new List<KeyValuePair<(int Attacker, int Target), Traces>>(_traces))
                if (t.Key.Attacker == fighter.Id || t.Key.Target == fighter.Id) _traces.Remove(t.Key);
        }
    }
}
