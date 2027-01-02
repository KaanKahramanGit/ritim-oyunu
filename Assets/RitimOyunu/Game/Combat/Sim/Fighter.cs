using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    public enum FighterPhase
    {
        Free,
        Windup,
        Strike,
        Recovery,
        Dodge,
        /// <summary>Darbe yedi.</summary>
        Staggered,
        /// <summary>Feint'e kandı; hiçbir şey yapamaz.</summary>
        Open,
        /// <summary>Staminası bitti, kırıldı.</summary>
        Exhausted,
        Dead
    }

    /// <summary>Bir dövüşçünün durumu. Yalnız CombatSim değiştirir; konum ve yürüyüş yönü dışarıdan gelir.</summary>
    public sealed class Fighter
    {
        internal const int Never = int.MinValue / 2;

        internal Fighter(int id) { Id = id; }

        public int Id { get; }
        /// <summary>Odadan çıkanın yeri boş kalır: kimse ona vuramaz, o da kimseye.</summary>
        public bool IsPresent { get; internal set; } = true;
        /// <summary>Aynı takımdakiler birbirine zarar veremez. Baştan herkes kendi takımındadır.</summary>
        public int Team { get; internal set; }
        /// <summary>İçinde durduğu PvP alanı, 0 hiçbiri. Aynı alandakiler takım arkadaşı da olsa birbirine zarar verir.</summary>
        public int Arena { get; internal set; }
        /// <summary>Ayarlardan farkı: SetStats ile verilen ve süren etkiler birlikte.</summary>
        public FighterStats Stats { get; internal set; } = new FighterStats();
        /// <summary>Uzaktan saldıran: darbesi yakındakine değmez. Mermi dışarıda yürür. Eline silah alınca onunla vurur.</summary>
        public bool Ranged => ShootsBare && Weapon == null;
        /// <summary>Seçili eldeki silah; uçuyor olabilir. El boşsa null: karakter kendi saldırısıyla dövüşür.</summary>
        public WeaponSettings Weapon => Weapons[Hand];
        /// <summary>Seçili el, 0 ya da 1.</summary>
        public int Hand { get; internal set; }
        /// <summary>Silah fırlatıldı, henüz dönmedi; bu arada yumrukla dövüşür.</summary>
        public bool IsWeaponAway { get; internal set; }
        /// <summary>Öteki ele geçiyor; saldırı bitince çıkar.</summary>
        public bool IsSwapping { get; internal set; }
        /// <summary>Süren darbe kından çıkıyor.</summary>
        public bool IsDrawing { get; internal set; }
        /// <summary>Süren darbe silahı fırlatıyor; yakındakine değmez.</summary>
        public bool IsThrowing { get; internal set; }
        /// <summary>Süren darbe kızgın silahın patlaması.</summary>
        public bool IsBlasting { get; internal set; }
        /// <summary>Süren darbe sahibini ileri çekiyor.</summary>
        public bool IsLeaping { get; internal set; }
        /// <summary>Süren darbe işaretlileri çekiyor; silah savrulmaz.</summary>
        public bool IsPulsing { get; internal set; }
        /// <summary>Üst üste isabet sayısı.</summary>
        public int ComboCount { get; internal set; }
        /// <summary>Eldeki silahın biriken ısısı.</summary>
        public int Heat { get; internal set; }
        /// <summary>Kını doluyken blok kaldırdı: son anda savuşturursa karşılık verir.</summary>
        public bool IsCounterReady { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        /// <summary>Yüzün yönü, derece. 0 = +Z, 90 = +X (Unity'nin Y dönüşüyle aynı).</summary>
        public double Facing { get; internal set; }
        /// <summary>Hamlenin yönü: önü ya da iki çaprazı. Dodge'da kaçış yönüdür.</summary>
        public double ActionDirection { get; internal set; }
        public int Equipment { get; internal set; }
        internal int HeroLevel = 1;
        public FlaskState HealthFlask { get; internal set; } = new FlaskState(100);
        public FlaskState ManaFlask { get; internal set; } = new FlaskState(100);
        public double Health { get; internal set; }
        public double Stamina { get; internal set; }
        public FighterPhase Phase { get; internal set; }
        public int PhaseStart { get; internal set; }
        public int PhaseEnd { get; internal set; }
        /// <summary>Kalkan kalkık. Arkaya dönerken henüz korumaz.</summary>
        public bool IsBlocking { get; internal set; }
        /// <summary>Blok ya da saldırı gövdeyi arkaya döndürüyor. Dönüş basıldığı adımda başlar.</summary>
        public bool IsTurningBack { get; internal set; }
        /// <summary>Süren saldırı ağır.</summary>
        public bool IsHeavy { get; internal set; }
        /// <summary>Süren darbe atılarak yapılıyor.</summary>
        public bool IsDashing { get; internal set; }
        /// <summary>Hazırlanan saldırı atılarak çıkacak: dash ve saldırıya birlikte basıldı.</summary>
        public bool IsLunging { get; internal set; }
        /// <summary>Dash'in ardından gelen hızlı saldırı.</summary>
        public bool IsQuick { get; internal set; }
        /// <summary>Süren darbe mermi atıyor; yakındakine değmez.</summary>
        public bool IsShooting { get; internal set; }
        /// <summary>Süren darbe silahın kısa menzilli ateşi.</summary>
        public bool IsConing { get; internal set; }
        /// <summary>Süren darbe vurmuyor, silahın işini yapıyor.</summary>
        public bool IsActing { get; internal set; }
        /// <summary>Saldırı hazır, tuş bırakılana kadar bekliyor.</summary>
        public bool IsHolding { get; internal set; }
        /// <summary>Uyuyor; hasar uyandırır.</summary>
        public bool IsAsleep { get; internal set; }
        /// <summary>Silahı PlantX, PlantZ'de dikili; sıradaki yetenek oradan çıkar.</summary>
        public bool IsPlanted { get; internal set; }
        public double PlantX { get; internal set; }
        public double PlantZ { get; internal set; }
        /// <summary>Kitabın açık sayfası: 0 ateş, 1 buz, 2 yıldırım.</summary>
        public int Page { get; internal set; }
        /// <summary>Son merminin elementi ve yayın gerginliği, 0-1.</summary>
        public DamageElement ShotElement { get; internal set; }
        public double ShotTension { get; internal set; }
        /// <summary>Eldeki silahın atılmaya hazır mermisi.</summary>
        public int Ammo => AmmoOf[Hand];
        /// <summary>Öldürdüklerinin puanı; ölünce sıfırlanır.</summary>
        public double Heads { get; internal set; }
        /// <summary>Son temasın üstünden henüz FightTime geçmedi.</summary>
        public bool InFight { get; internal set; }
        /// <summary>Çalının içinde. Haritadan bildirilir.</summary>
        public bool InCover { get; internal set; }
        /// <summary>Çalıda ve kimse göremiyor. Savaştayken, saldırınca ve darbe alınca görünür olur.</summary>
        public bool IsHidden { get; internal set; }
        /// <summary>Yalnız yetenekler harcar.</summary>
        public double Mana { get; internal set; }
        /// <summary>Can ve mana doluyor mu? Bir süre kimseyle hasar alışverişi olmayınca başlar.</summary>
        public bool IsResting { get; internal set; }
        /// <summary>Süren hamle bir yetenekse o, değilse null.</summary>
        public AbilitySettings Casting { get; internal set; }
        public int CastingSlot { get; internal set; }
        public double CastingPower { get; internal set; }
        /// <summary>Durdurulana kadar süren bir yetenek açık.</summary>
        public bool IsChannelling { get; internal set; }
        /// <summary>Yere nişanın uzaklığı, metre.</summary>
        public double AimDistance { get; internal set; }
        /// <summary>Karakterin hep işleyen özelliği.</summary>
        public TraitSettings Trait { get; internal set; } = new TraitSettings();
        /// <summary>Terazi: -100 şeytan, 0 insan, +100 melek.</summary>
        public double Balance { get; internal set; }
        /// <summary>Terazisi kırık; hep insan kalır.</summary>
        public bool IsBroken { get; internal set; }
        public BodyForm Form { get; internal set; }
        public int FormEnd { get; internal set; } = Never;
        /// <summary>Candan önce giden koruma.</summary>
        public double Shield { get; internal set; }
        /// <summary>Ruh Çekimi'nin bağlı olduğu hedefler: oyuncu numarası ya da eksi yaratık numarası (~Id).</summary>
        public IReadOnlyList<int> Bonds => BondList;
        /// <summary>Kurduğu kafesin yeteneği, yeri ve süresi; ayakta olup olmadığını HasCage söyler.</summary>
        public AbilitySettings Cage { get; internal set; }
        public double CageX { get; internal set; }
        public double CageZ { get; internal set; }
        public double CageRadius { get; internal set; }
        public int CageStart { get; internal set; } = Never;
        public int CageEnd { get; internal set; } = Never;
        public bool HasCage(int tick) => Cage != null && IsAlive && tick < CageEnd;
        public IReadOnlyList<ActiveEffect> Effects => EffectList;
        public bool IsAlive => Phase != FighterPhase.Dead;

        /// <summary>Doğruysa yüzün yönünü dövüş belirler, yürüyüş çeviremez.</summary>
        public bool CombatOwnsFacing =>
            IsBlocking || FaceHeld || Phase != FighterPhase.Free && Phase != FighterPhase.Exhausted;

        /// <summary>Elinde silah yokken uzaktan mı saldırır?</summary>
        internal bool ShootsBare;
        internal readonly WeaponSettings[] Weapons = new WeaponSettings[CombatSim.HandCount];
        internal int SwapEnd;
        internal int SheathReadyTick = Never;
        internal int HeatTick = Never;
        /// <summary>Serinin hedefi ve son isabetin anı; bu darbede değilen hedef.</summary>
        internal int ComboTarget, ComboNext, ComboTick = Never;
        internal bool ComboLanded;
        internal int LeapReadyTick = Never;
        internal readonly int[] AmmoOf = new int[CombatSim.HandCount];
        internal int LoadTicks;
        internal bool GuardUsed;
        /// <summary>Yerinin son değiştiği an.</summary>
        internal int MovedTick = Never;
        internal bool WantsLunge;
        internal int HoldTick, BurstFired;
        internal int QuickEnd = Never, LungeBonusEnd = Never, DashLockEnd = Never, RevealedEnd = Never, StealReadyTick = Never;
        internal bool HasDiscount, HasRetrieved, AmbushUsed;
        /// <summary>Çalıda olduğu son an.</summary>
        internal int CoverTick = Never;
        internal int OathTarget = CombatSim.NoTarget;
        internal DamageElement RuneElement;
        internal int RuneEnd = Never;
        /// <summary>Bıçağının saplandığı hedef; ağır saldırı yanına atar.</summary>
        internal int StuckTarget = CombatSim.NoTarget, StuckEnd = Never;
        internal double LeapLength;
        /// <summary>Fırlattığı silahına zıplıyor; inince vurur.</summary>
        public bool IsJumping => IsLeaping && Weapon != null && Weapon.JumpsToThrown;
        /// <summary>Kalkanda biriken güç, hasar olarak.</summary>
        public double Charge { get; internal set; }
        internal int ChargeTick = Never;
        /// <summary>Süren darbenin harcadığı güç: aynı darbede değen herkese eklenir.</summary>
        internal double Released;
        internal int ReleaseStart = Never;
        /// <summary>Fırlattığı silahın yeri; dönüşe geçince oraya zıplanamaz. ThrownWeapons bildirir.</summary>
        internal double ThrownX, ThrownZ;
        internal bool CanJumpToThrown;
        internal double BlockTax;
        internal int TaxCount, TaxEnd = Never;
        internal int TetherTarget = CombatSim.NoTarget, TetherEnd = Never;
        internal double TetherLength, TetherX, TetherZ;
        internal int LastHurtBy = -1;
        internal int ShieldEnd = Never;
        /// <summary>Bu ana kadar yeteneklerle sersemlemez ve korkmaz.</summary>
        internal int CalmEnd = Never;
        internal double BalanceRate = 1;
        /// <summary>Terazinin son kaydığı an.</summary>
        internal int BalanceTick = Never;
        /// <summary>Teraziye son puan veren silah darbesi; birkaç hedefe değen bir darbe bir kez sayılır.</summary>
        internal int BalanceKey = Never;
        /// <summary>Tuştayken hep işleyen etkisi olan yetenek.</summary>
        internal AbilitySettings Lasting;
        /// <summary>Dönüşmüşken silah vuruşlarının sayısı; sayılan son darbe ve onun güçlü olup olmadığı.</summary>
        internal int ClawCount, BurstKey = Never;
        internal bool IsClaw, HasBurst;
        /// <summary>Çekebileceği uzaklıkta bir işaretlisi var. MagnetMarks bildirir.</summary>
        internal bool HasMarks;

        internal readonly List<ActiveEffect> EffectList = new List<ActiveEffect>();
        internal readonly List<int> BondList = new List<int>();
        /// <summary>Süren bağ yeteneğinin çıktığı an.</summary>
        internal int BondTick = Never;
        internal double CagePower = 1;
        /// <summary>İçinde durduğu gazlar: sıradaki zehir vuruşunda her birinden bir kez hasar alır.</summary>
        internal readonly List<(int Source, object Gas, double Damage)> Gas = new List<(int, object, double)>();
        internal FighterStats BaseStats = new FighterStats();
        internal AbilitySlot[] Slots = System.Array.Empty<AbilitySlot>();
        /// <summary>Bekleyen yeteneklerin süresi. Tuşa değil yeteneğe bağlıdır; karakter değiştirip dönmek sıfırlamaz.</summary>
        internal readonly Dictionary<object, (int Start, int End)> Cooldowns = new Dictionary<object, (int, int)>();
        internal object CastingKey;
        internal double CastingRecharge = 1;
        /// <summary>Çok vuruşlu yeteneğin kaçıncı vuruşu.</summary>
        internal int HitIndex;

        internal double Aim;
        /// <summary>Son hasar alışverişi; uzaktan olan da sayılır.</summary>
        internal int LastHarmTick;
        internal bool FaceHeld;
        internal int FaceHoldEnd = Never;

        internal bool AttackHeld;
        /// <summary>Darbe yerken itildiği yön ve uzaklık.</summary>
        internal double PushDirection;
        internal double PushDistance;

        internal bool BlockHeld;
        internal bool BlockPaid;
        /// <summary>Bu blok bir darbe karşıladı.</summary>
        internal bool BlockMet;
        internal int BlockPressTick = Never;
        internal int BlockReadyTick = Never;
        internal int BackTurnEnd;

        /// <summary>Hatırlanan tek basış: saldırı, yetenek ya da dodge.</summary>
        internal CombatAction Pressed;
        internal int PressTick = Never;
        internal double PressAim;
        internal int PressSlot;

        internal int LastSpendTick = Never;
        internal int LastFightTick = Never;
        internal int RunReadyTick = Never;
        /// <summary>Son saldırdığı ya da vurulduğu an; çalıda da görünür.</summary>
        internal int RevealTick = Never;
        /// <summary>Bu darbede sonucu belli olanlar; aynı darbe bir kişiyi bir kez etkiler.</summary>
        internal readonly HashSet<int> Struck = new HashSet<int>();
    }
}
