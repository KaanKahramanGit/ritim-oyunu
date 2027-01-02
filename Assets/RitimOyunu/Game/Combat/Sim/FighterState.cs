using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Bir dövüşçünün, ağdan taşınabilen tam durumu. Tikler onu alan simülasyonun saatindedir; CombatSim.Restore başka bir
    /// saate kaydırabilir. Yetenekler ve etkiler ayar nesnelerinin kendisidir; numaraya çevirmek paketleyenin işidir.
    /// </summary>
    public sealed class FighterState
    {
        public struct Effect
        {
            public AbilityEffect Settings;
            public string Name;
            public int Source, StartTick, EndTick;
            public double Scale, Power;
        }

        public struct Cooldown
        {
            public object Key;
            public int StartTick, EndTick;
        }

        public bool IsPresent;
        /// <summary>Eli boşken uzaktan mı saldırır?</summary>
        public bool ShootsBare;
        public int Team;
        public double X, Z, Facing, ActionDirection, Aim, AimDistance;
        public int Equipment;
        public FlaskState HealthFlask, ManaFlask;
        public double Health, Stamina, Mana;
        /// <summary>Başkasının çubuklarını ve alanlarını doğru çizmek için; kendi güçlendirmesini herkes kendi hesaplar.</summary>
        public double ExtraHealth, ExtraStamina, AreaSize = 1;

        public FighterPhase Phase;
        public int PhaseStart, PhaseEnd;
        public bool IsBlocking, IsTurningBack, IsHeavy, IsDashing, IsChannelling;
        public bool InFight, InCover, IsHidden, IsResting;

        /// <summary>İki eldekiler; boş el null. Numaraya çevirmek paketleyenin işidir.</summary>
        public readonly WeaponSettings[] Weapons = new WeaponSettings[CombatSim.HandCount];
        public int Hand;
        public bool IsWeaponAway, IsSwapping, IsDrawing, IsThrowing, IsBlasting, IsLeaping;
        public bool IsLunging, IsQuick, IsShooting, IsConing, IsActing, IsHolding, IsAsleep, IsPlanted;
        public int Heat, ComboCount, Page;
        public double Charge;
        public readonly int[] Ammo = new int[CombatSim.HandCount];
        public double PlantX, PlantZ, ShotTension;
        public DamageElement ShotElement;

        public AbilitySettings Casting;
        public int CastingSlot;
        public double CastingPower;
        public readonly List<Effect> Effects = new List<Effect>();
        public BodyForm Form;
        public int FormEnd, ShieldEnd;
        public double Balance, Shield;
        /// <summary>Bağlı olduğu hedefler: oyuncu numarası ya da eksi yaratık numarası.</summary>
        public readonly List<int> Bonds = new List<int>();
        /// <summary>Ayaktaki kafesi; yoksa null.</summary>
        public AbilitySettings Cage;
        public double CageX, CageZ, CageRadius;
        public int CageStart, CageEnd;

        // Buradan sonrası yalnız dövüşçünün kendi bilgisayarına gider: hamlelerini beklemeden göstermesi için
        public bool IsCounterReady;
        public int SwapEnd, SheathReadyTick, HeatTick, LeapReadyTick;
        public object CastingKey;
        public double CastingRecharge = 1;
        public int HitIndex;
        public bool WantsLunge, HasDiscount;
        public int LoadTicks, QuickEnd, HoldTick, DashLockEnd, TaxEnd, TetherEnd, StuckEnd;
        /// <summary>Atılmanın gideceği hedef: oyuncu numarası ya da eksi yaratık numarası.</summary>
        public int StuckTarget = CombatSim.NoTarget;
        public double BlockTax, TetherX, TetherZ, TetherLength, Heads;
        public bool AttackHeld, BlockHeld, BlockPaid, BlockMet, FaceHeld;
        public CombatAction Pressed;
        public int PressSlot;
        public double PressAim, PushDirection, PushDistance;
        public int PressTick, FaceHoldEnd, BlockPressTick, BlockReadyTick, BackTurnEnd;
        public int LastHarmTick, LastSpendTick, LastFightTick, RunReadyTick, RevealTick;
        public readonly List<Cooldown> Cooldowns = new List<Cooldown>();
    }
}
