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
        /// <summary>Ayarlardan farkı: SetStats ile verilen ve süren etkiler birlikte.</summary>
        public FighterStats Stats { get; internal set; } = new FighterStats();
        /// <summary>Uzaktan saldıran: darbesi yakındakine değmez. Mermi dışarıda yürür.</summary>
        public bool Ranged { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        /// <summary>Yüzün yönü, derece. 0 = +Z, 90 = +X (Unity'nin Y dönüşüyle aynı).</summary>
        public double Facing { get; internal set; }
        /// <summary>Hamlenin yönü: önü ya da iki çaprazı. Dodge'da kaçış yönüdür.</summary>
        public double ActionDirection { get; internal set; }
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
        /// <summary>Koşu tuşu basılı; saldırıyla birlikte tutulunca atılarak vurur.</summary>
        public bool DashHeld { get; internal set; }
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
        public IReadOnlyList<ActiveEffect> Effects => EffectList;
        public bool IsAlive => Phase != FighterPhase.Dead;

        /// <summary>Doğruysa yüzün yönünü dövüş belirler, yürüyüş çeviremez.</summary>
        public bool CombatOwnsFacing =>
            IsBlocking || FaceHeld || Phase != FighterPhase.Free && Phase != FighterPhase.Exhausted;

        internal readonly List<ActiveEffect> EffectList = new List<ActiveEffect>();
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
