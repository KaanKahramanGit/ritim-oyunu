using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Eldeki silah: iki el, kın, karşı vuruş ve fırlatma. Eli boş dövüşçü CombatSettings'teki sayılarla,
    /// yani karakterinin kendi saldırısıyla dövüşür.
    /// </summary>
    public sealed partial class CombatSim
    {
        public const int HandCount = 2;

        private readonly List<(Fighter Defender, Fighter Attacker)> _counters = new List<(Fighter, Fighter)>();

        /// <summary>İki eldeki silahlar; boş el null. Eldeki silah aynı kalıyorsa kını ve uçuşu sürer.</summary>
        public void SetWeapons(int id, WeaponSettings first, WeaponSettings second)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings before = fighter.Weapons[fighter.Hand];
            FillNew(fighter, 0, first);
            FillNew(fighter, 1, second);
            fighter.Weapons[0] = first;
            fighter.Weapons[1] = second;
            if (before == fighter.Weapons[fighter.Hand]) return;
            fighter.IsWeaponAway = fighter.IsPlanted = false;
            TakeInHand(fighter);
        }

        /// <summary>Fırlatılan ya da dikilen silah sahibine döndü.</summary>
        public void ReturnWeapon(int id)
        {
            Fighter fighter = _fighters[id];
            if (!fighter.IsWeaponAway) return;
            fighter.IsWeaponAway = fighter.IsPlanted = false;
            Unsheathe(fighter);
        }

        /// <summary>Kın ne kadar dolu, 0-1. Kınsız silahta ve boş elde -1.</summary>
        public double SheathFraction(int id)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || !weapon.HasSheath) return -1;
            return Math.Max(0, Math.Min(1, 1 - (fighter.SheathReadyTick - Tick) / (double)ToTicks(weapon.SheathTime)));
        }

        /// <summary>Silah ne kadar kızgın, 0-1. Isınmayan silahta ve boş elde -1.</summary>
        public double HeatFraction(int id)
        {
            WeaponSettings weapon = InHand(_fighters[id]);
            return weapon == null || !weapon.Heats ? -1 : Math.Min(1, _fighters[id].Heat / (double)weapon.HeatMax);
        }

        /// <summary>Atılmanın beklemesi ne kadar doldu, 0-1. Atılmayan silahta -1.</summary>
        public double LeapFraction(int id)
        {
            WeaponSettings weapon = InHand(_fighters[id]);
            return weapon == null || !weapon.Leaps ? -1 : Math.Max(0, Math.Min(1, 1 - (_fighters[id].LeapReadyTick - Tick) / (double)ToTicks(weapon.LeapCooldown)));
        }

        /// <summary>Sıradaki isabet serinin ağır vuruşu olmaya ne kadar yakın, 0-1. Serisi olmayan silahta -1.</summary>
        public double ComboFraction(int id)
        {
            WeaponSettings weapon = InHand(_fighters[id]);
            return weapon == null || !weapon.HasCombo ? -1 : IsComboAlive(_fighters[id], weapon) ? _fighters[id].ComboCount / (weapon.ComboHits - 1.0) : 0;
        }

        /// <summary>Süren yakın darbe birine değdi; seri için sayılır. Yaratıkları harita bildirir.</summary>
        public void Landed(int id, int target)
        {
            Fighter fighter = _fighters[id];
            if (fighter.Phase != FighterPhase.Strike || fighter.Casting != null) return;
            // Aynı darbede birkaç kişiye değerse serinin hedefi öne geçer
            if (!fighter.ComboLanded || target == fighter.ComboTarget) fighter.ComboNext = target;
            fighter.ComboLanded = true;
        }

        /// <summary>Hazırlanan ağır saldırı atılarak mı çıkacak? Yolu önceden göstermek için.</summary>
        public bool WillLeap(int id) => _fighters[id].Phase == FighterPhase.Windup && CanLeap(_fighters[id]);

        /// <summary>Bu dövüşçünün şu an elindekiyle hafif saldırı hazırlığı.</summary>
        public int WindupTicksOf(int id) => ToTicks(WindupTime(_fighters[id]));

        /// <summary>Süren yakın darbenin hasarı, hedefin zırhından önce. Yaratıklara da bu kadar vurur.</summary>
        /// <param name="target">Vurulan; serisi olan silahta kime vurulduğu önemlidir. Yaratıklarda eksi sayı.</param>
        public double StrikeDamage(int id, int target = NoTarget)
        {
            Fighter fighter = _fighters[id];
            WeaponSettings weapon = InHand(fighter);
            double damage = weapon == null
                ? fighter.IsHeavy ? _settings.HeavyDamage : _settings.AttackDamage
                : fighter.IsHeavy ? weapon.HeavyDamage : weapon.Damage;
            if (fighter.IsConing && weapon != null) damage = weapon.ShotDamage;
            if (weapon != null && fighter.IsDrawing) damage = Math.Max(damage, weapon.DrawDamage);
            if (weapon != null && IsComboHit(fighter, weapon, target)) damage = Math.Max(damage, weapon.ComboDamage);
            if (weapon != null && fighter.IsBlasting) damage = weapon.BlastDamage;
            if (weapon != null && fighter.IsLeaping) damage = weapon.LeapDamage;
            if (fighter.IsQuick && (weapon == null || !weapon.FullDashStrike)) damage *= _settings.DashStrikeScale;
            return damage * fighter.Stats.MeleeDamage * (fighter.IsHeavy ? fighter.Stats.HeavyDamage : 1);
        }

        /// <summary>Süren ya da şimdi çıkacak darbenin menzili, metre.</summary>
        public double StrikeRange(int id) => StrikeRange(_fighters[id]);
        /// <summary>Süren ya da şimdi çıkacak darbenin toplam açısı.</summary>
        public double StrikeArc(int id) => StrikeArc(_fighters[id]);

        /// <summary>Eldeki silah; silah uçuyorsa, dikiliyse ya da hepsi yerdeyse yumruk, el boşsa null.</summary>
        private WeaponSettings InHand(Fighter fighter) => fighter.IsWeaponAway || IsSpent(fighter) ? _settings.Fists : fighter.Weapon;

        private double WindupTime(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return weapon == null ? _settings.Windup : Math.Max(_settings.Windup, weapon.QuickWindup > 0 && Tick <= fighter.QuickEnd ? weapon.QuickWindup : weapon.Windup);
        }

        private double RecoveryTime(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null) return fighter.IsHeavy ? _settings.HeavyRecovery : _settings.Recovery;
            return fighter.IsHeavy ? weapon.HeavyRecovery : weapon.Recovery;
        }

        private double StrikeCost(Fighter fighter, bool dash)
        {
            WeaponSettings weapon = InHand(fighter);
            if (dash) return weapon != null && weapon.LungeCost > 0 ? weapon.LungeCost : _settings.DashCost;
            if (fighter.IsQuick) return _settings.DashStrikeCost;
            if (weapon == null) return fighter.IsHeavy ? _settings.HeavyCost : _settings.AttackCost;
            return fighter.IsHeavy ? weapon.HeavyCost : weapon.Cost;
        }

        /// <summary>Atılarak vuran zaten yol alır; kının uzun menzili ona eklenmez.</summary>
        private bool DrawsLong(Fighter fighter) =>
            fighter.Phase == FighterPhase.Strike ? fighter.IsDrawing && !fighter.IsDashing : IsSheathed(fighter) && !fighter.IsLunging;

        private double StrikeRange(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return weapon == null ? _settings.AttackRange : fighter.IsBlasting ? weapon.BlastRadius : fighter.IsLeaping ? weapon.LeapRange : Cones(fighter) ? weapon.ShotRange : DrawsLong(fighter) ? weapon.DrawRange : weapon.Range;
        }

        private double StrikeArc(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return weapon == null ? _settings.AttackArc : fighter.IsBlasting ? 360 : fighter.IsLeaping ? 180 : Cones(fighter) ? weapon.ShotArc : DrawsLong(fighter) ? weapon.DrawArc : weapon.Arc;
        }

        private bool IsSheathed(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            return weapon != null && weapon.HasSheath && Tick >= fighter.SheathReadyTick;
        }

        /// <summary>Kın boşaldı ya da silah yeni ele geldi: dolması baştan başlar.</summary>
        private void Unsheathe(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            fighter.SheathReadyTick = weapon != null && weapon.HasSheath ? Tick + ToTicks(weapon.SheathTime) : Fighter.Never;
        }

        /// <summary>Silah yeni ele geldi: kını boş, kendisi soğuktur. Atılmanın beklemesi el değiştirince sıfırlanmaz.</summary>
        private void TakeInHand(Fighter fighter)
        {
            fighter.Heat = fighter.ComboCount = 0;
            fighter.Charge = 0;
            fighter.ComboLanded = false;
            fighter.HeatTick = Fighter.Never;
            fighter.HasMarks = fighter.HasDiscount = false;
            fighter.LoadTicks = 0;
            Unsheathe(fighter);
        }

        internal static double Distance(Fighter a, Fighter b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
        internal static double Direction(Fighter from, Fighter to) => Math.Atan2(to.X - from.X, to.Z - from.Z) * 180 / Math.PI;

        public const int NoTarget = int.MinValue;

        private bool IsComboAlive(Fighter fighter, WeaponSettings weapon) =>
            fighter.ComboCount > 0 && (IsMirror || Tick - fighter.ComboTick <= ToTicks(weapon.ComboTime));

        private bool IsComboHit(Fighter fighter, WeaponSettings weapon, int target) =>
            weapon.HasCombo && fighter.ComboCount >= weapon.ComboHits - 1 && IsComboAlive(fighter, weapon) && (weapon.ComboAnyTarget || target == fighter.ComboTarget);

        /// <summary>Darbe bitti: isabet seriyi büyütür, boşa giden ve bloklanan siler. Seri dolduktan sonra baştan başlar.</summary>
        private void CountCombo(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || !weapon.HasCombo || IsMirror) return; // misafire sayıyı oda sahibi bildirir
            bool goesOn = IsComboAlive(fighter, weapon) && (weapon.ComboAnyTarget || fighter.ComboNext == fighter.ComboTarget);
            fighter.ComboCount = !fighter.ComboLanded ? 0 : !goesOn ? 1 : fighter.ComboCount >= weapon.ComboHits - 1 ? 0 : fighter.ComboCount + 1;
            fighter.ComboTarget = fighter.ComboNext;
            fighter.ComboTick = Tick;
            fighter.ComboLanded = false;
        }

        private double BlockedScale(Fighter fighter) => InHand(fighter)?.BlockedScale ?? 1;

        private void HeatUp(Fighter fighter, bool deflected)
        {
            WeaponSettings weapon = InHand(fighter);
            if (weapon == null || !weapon.Heats) return;
            fighter.Heat = Math.Min(weapon.HeatMax, fighter.Heat + (deflected ? weapon.HeatPerDeflect : weapon.HeatPerBlock));
            fighter.HeatTick = Tick;
        }

        /// <summary>Temas kesilince ısı birer birer söner.</summary>
        private void CoolDown(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (fighter.Heat == 0 || weapon == null || !weapon.Heats) return;
            if (Tick - Math.Max(fighter.HeatTick, fighter.LastFightTick) < ToTicks(weapon.HeatCoolTime)) return;
            fighter.Heat--;
            fighter.HeatTick = Tick;
            // Son temas eskidiği için sıradaki de tam süre bekler
        }

        private bool CanLeap(Fighter fighter) => fighter.IsHeavy && !fighter.IsWeaponAway && fighter.Weapon != null && fighter.Weapon.Leaps && Tick >= fighter.LeapReadyTick && (!fighter.Weapon.LeapsToStuck || HasStuck(fighter));

        /// <summary>Ağır saldırı çıkıyor: silah kızgınsa patlar, işaretlisi varsa savurmak yerine çeker.</summary>
        private void BlastOrPulse(Fighter fighter)
        {
            WeaponSettings weapon = InHand(fighter);
            if (!fighter.IsHeavy || weapon == null) return;
            if (weapon.Heats && fighter.Heat >= weapon.HeatMax)
            {
                fighter.IsBlasting = true;
                fighter.Heat = 0;
                Emit(CombatEventKind.Blasted, fighter);
            }
            else if (weapon.Marks && fighter.HasMarks)
            {
                fighter.IsPulsing = true;
                Emit(CombatEventKind.Pulsed, fighter);
            }
        }

        /// <summary>Sürükleme sendeleyeni de çeker; çıkmış darbeyi ve durdurulamayanı çekemez.</summary>
        private void Drag(Fighter target, double seconds, double distance, double direction)
        {
            if (IsUnstoppable(target) || target.Phase != FighterPhase.Staggered) return;
            if (target.PhaseStart != Tick) Enter(target, FighterPhase.Staggered, ToTicks(seconds));
            target.PushDistance = distance;
            target.PushDirection = Normalize(direction);
        }

        /// <summary>Hazırlık bitti: bu darbe kından mı çıkıyor, silah elden mi fırlıyor?</summary>
        private void DrawOrThrow(Fighter fighter, bool sheathed)
        {
            fighter.IsDrawing = sheathed;
            Unsheathe(fighter);
            if (!fighter.IsHeavy || !CanThrow(fighter)) return;
            fighter.IsThrowing = true;
            fighter.IsWeaponAway = true;
            Emit(CombatEventKind.WeaponThrown, fighter);
        }

        private bool CanThrow(Fighter fighter) => !fighter.IsWeaponAway && fighter.Weapon != null && fighter.Weapon.IsThrown;

        /// <summary>El değiştirme dövüş boştayken başlar. Silah havadayken eller değişmez.</summary>
        private void StartSwap(Fighter fighter)
        {
            if (fighter.Phase != FighterPhase.Free || fighter.IsSwapping || fighter.IsWeaponAway) return;
            if (fighter.Weapons[0] == fighter.Weapons[1]) return;
            fighter.IsSwapping = true;
            fighter.SwapEnd = Tick + ToTicks(_settings.SwapTime);
        }

        /// <summary>Değiştirirken basılan saldırı bekler. Kaçınma ve yetenek beklemez.</summary>
        private static bool WaitsForSwap(Fighter fighter) =>
            fighter.IsSwapping && (fighter.Pressed == CombatAction.Attack || fighter.Pressed == CombatAction.AttackHold);

        private void AdvanceSwap(Fighter fighter)
        {
            if (!fighter.IsSwapping) return;
            // Bekleyen basış unutulmaz, yeni silahla çıkar
            if (fighter.PressTick != Fighter.Never && fighter.Phase == FighterPhase.Free && WaitsForSwap(fighter)) fighter.PressTick = Tick;
            if (Tick < fighter.SwapEnd || fighter.Phase != FighterPhase.Free) return;
            fighter.IsSwapping = false;
            fighter.Hand = (fighter.Hand + 1) % HandCount;
            TakeInHand(fighter);
            Emit(CombatEventKind.WeaponSwapped, fighter);
        }

        /// <summary>Kını doluyken son anda savuşturan, saldırana kından karşılık verir. Blok kalkınca karar verilir.</summary>
        private void PrepareCounter(Fighter fighter)
        {
            fighter.IsCounterReady = IsSheathed(fighter);
            Unsheathe(fighter); // Blok kını her durumda bozar
        }

        private void ResolveCounters()
        {
            foreach ((Fighter defender, Fighter attacker) in _counters)
            {
                // Aynı tikte başka bir darbe yediyse karşılık veremez
                if (defender.Phase != FighterPhase.Free || defender.Health <= 0) continue;
                double direction = Normalize(Math.Atan2(attacker.X - defender.X, attacker.Z - defender.Z) * 180 / Math.PI);
                defender.Struck.Clear();
                Enter(defender, FighterPhase.Strike, ToTicks(_settings.Strike));
                defender.Facing = defender.ActionDirection = defender.Aim = direction;
                defender.IsDrawing = true;
                Unsheathe(defender);
                defender.PressTick = Fighter.Never;
                Emit(CombatEventKind.Countered, defender, attacker);
                Emit(CombatEventKind.StrikeStarted, defender);
            }
            _counters.Clear();
        }
    }
}
