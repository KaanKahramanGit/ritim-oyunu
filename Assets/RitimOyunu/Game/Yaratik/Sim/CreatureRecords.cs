using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Sıra, YaratikVeri.json'daki türlerin sırasıdır.</summary>
    public enum Species { Cub, Rammer, Scout, GreatHorn, Crawler, Sentry, Lantern, Caller, Pebble, Carved, Digger, Hearth }
    public enum Family { Horned, Lost, Stone }

    public enum Mood
    {
        Calm, Sleep, Curious, Flee, Stare, Track, Found, Report, Windup, Charge, Stunned, Roar,
        Buried, Emerge, Hunt, Bury, Stalk, Frozen, Lure, Pile, Roll, Scattered, Guard, Dig, Rumble, Raid, Return, Strike, Dead
    }

    public enum CreatureEventKind
    {
        Noticed, ScoutLost, VillageFound, Roared, RaidGathering, RaidMarching, RaidArrived, RaidBroken,
        Emerged, Charged, Stunned, Scattered, Erupted, Called, Growled, Hit, Died, Spawned
    }

    public readonly struct CreatureEvent
    {
        public readonly int Killer;
        public readonly CreatureEventKind Kind; public readonly Creature Creature; public readonly float X, Y;
        public CreatureEvent(CreatureEventKind kind, Creature creature, float x, float y, int killer = -1) { Killer = killer; Kind = kind; Creature = creature; X = x; Y = y; }
    }

    /// <summary>Yaratıkların görebildiği oyuncu. Kurallar kaç oyuncu olduğunu varsaymaz.</summary>
    public struct CreatureTarget
    {
        /// <summary>Daha ne kadar altın taşıyabilir; null: sınırsız.</summary>
        public int? GoldRoom;
        public float X, Y;
        /// <summary>Baktığı yön, birim vektör.</summary>
        public float LookX, LookY;
        /// <summary>Çalının içinde.</summary>
        public bool IsHidden;
        public bool IsCrouching;
        /// <summary>Elinde yanan fener var: gece de gündüzki kadar uzaktan görülür.</summary>
        public bool IsLit;
        /// <summary>Ölü ya da test modunda: yaratıklar yok sayar.</summary>
        public bool IsIgnored;
        /// <summary>Yere kurulu taret: dövüşen yaratık ona da saldırır, ötekiler için yoktur. IsIgnored da doğru olmalıdır.</summary>
        public bool IsTurret;
        /// <summary>Haritadaki yaratıklar yok saysa da base koruyucusu saldırır (deneme rakibi).</summary>
        public bool IsGuardPrey;
        internal bool IsPrey => !IsIgnored || IsTurret;
    }

    public struct VillageSpot
    {
        public float X, Y;
        /// <summary>Kuşatanların vuracağı yapılar; null ise yalnız çevresini sararlar.</summary>
        public ISiegeWorks Works;
    }

    /// <summary>Yaratıkların haritadan öğrendiği her şey.</summary>
    public interface ICreatureWorld
    {
        bool CanStand(float x, float y, float radius);
        /// <summary>Su ve dağ değil. Yerin altından gidenler ağaca takılmaz.</summary>
        bool IsGround(float x, float y);
        bool IsViewBlocked(float fromX, float fromY, float toX, float toY);
    }

    public sealed class Creature
    {
        public int Id { get; internal set; }
        public Species Species { get; internal set; }
        public Family Family => (Family)((int)Species / 4);
        public Clan Clan { get; internal set; }
        /// <summary>Gövdesinin yarıçapı.</summary>
        public float Radius { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float PrevX { get; internal set; }
        public float PrevY { get; internal set; }
        public float FaceX { get; internal set; } = 1;
        public float FaceY { get; internal set; }
        public Mood Mood { get; internal set; }
        /// <summary>Bu hâlin başladığı ve biteceği tik.</summary>
        public long MoodStart { get; internal set; }
        public long MoodEnd { get; internal set; }
        public float Health { get; internal set; } = 1;
        /// <summary>0 ise canı yoktur: yalnız sergidekiler.</summary>
        public float MaxHealth { get; internal set; }
        /// <summary>Gezerken dövüşe girdi.</summary>
        public bool IsFighting { get; internal set; }
        /// <summary>Başından beri yediği hasar; sayıları ekranda göstermek için.</summary>
        public float Taken { get; internal set; }
        /// <summary>Üstünde süren zehir ve yavaşlatmalar.</summary>
        public IReadOnlyList<Affliction> Afflictions => AfflictionList;
        /// <summary>Deneme kampındaki örnek: canı vardır, yerinde durur, oyuna karışmaz.</summary>
        public bool IsTrial { get; internal set; }
        /// <summary>Kampta yaşar: oyuncuya saldırır, dalgası gelene kadar ortada yoktur.</summary>
        public bool IsCamp { get; internal set; }
        /// <summary>Bir base'i bekler: yalnız o base'in düşmanlarına saldırır.</summary>
        public bool IsGuard { get; internal set; }
        /// <summary>Saldırılarının kaçı açık; 0 ise hepsi.</summary>
        internal int OpenAttacks;
        internal bool Rages; internal long NextBurrow;
        internal long NextSiege, Detour; // Kuşatmada sıradaki darbe ve yan yola sapmanın sonu
        /// <summary>Sürdürdüğü saldırı, yoksa null.</summary>
        public CreatureAttack Attack { get; internal set; }
        /// <summary>0: yerin üstünde, 1: bütünüyle gömülü.</summary>
        public float Sink { get; internal set; }
        /// <summary>Sürprizin işareti: toprak kıpırdar ya da dallar titrer.</summary>
        public bool IsStirring { get; internal set; }
        /// <summary>Şu an gördüğü oyuncu, yoksa -1.</summary>
        public int Watching { get; internal set; } = -1;
        public bool IsMoving { get; internal set; }
        /// <summary>Sergideki örnek: hareketlerini sırayla gösterir, oyuna karışmaz.</summary>
        public bool IsShow { get; internal set; }
        /// <summary>Seçkinse modları; sıradan yaratıkta None.</summary>
        public CreatureMods Mods { get; internal set; }
        /// <summary>Canından önce giden kalkan.</summary>
        public float Shield { get; internal set; }
        /// <summary>Ruh Yiyen'in topladıkları.</summary>
        public int Souls { get; internal set; }
        public bool IsAlive => Mood != Mood.Dead;
        /// <summary>Vurulabilir ve yolu kapatır.</summary>
        public bool IsSolid => IsAlive && Sink < 0.8f;
        /// <summary>Oyuncunun peşinde olduğu ekranda gösterilebilir; pusudakiler ele verilmez.</summary>
        public bool ShowsNotice => !IsShow && !IsTrial && !IsCamp && !IsGuard && IsSolid && Watching >= 0 && Species != Species.Sentry && Mood != Mood.Pile && Mood != Mood.Sleep;

        internal readonly List<Affliction> AfflictionList = new List<Affliction>();
        internal float SpotX, SpotY;            // Kamptaki kendi yeri: nöbet yeri, yuvası, yığını
        internal float GoalX, GoalY; internal bool HasGoal;
        internal float DirX, DirY, Travelled;
        internal float PushX, PushY; internal long PushEnd;
        internal long WaitUntil, Cooldown, LostSince = -1, NextLook;
        internal int Blocked, Side = 1, Target = -1, DeadDay, PathAt;
        internal bool ClearHome;
        internal bool IsProvoked; internal long FightUntil, NextFight, HurtAt; // Gezenlerin dövüşü
        internal float Power = 1;               // Bölge zorluğunun hasar çarpanı
        internal float TrailX, TrailY, SoulMight; internal bool TrailFlip; internal long NextBolt; // Seçkinlerin izi, ruhları ve yıldırımı
        internal long HeldEnd, CharmEnd, CharmStrike; internal bool HeldLightly; // uyutan ve büyüleyen silahlar
        internal readonly long[] Ready = new long[8]; // Saldırılarının yeniden hazır olduğu tikler
        internal int Struck;                    // Süren hücumun vurduğu oyuncular, bit bit
        internal DistanceField Chase; internal long ChaseSince = -1; // Geride kalan gözcünün yolu
    }

    /// <summary>Kampın bir oyuncuya giden yolu: Next aranırken Ready kullanılır.</summary>
    internal sealed class FoePath
    {
        public DistanceField Ready, Next;
        public long Since, Stepped = -1;
        public float X, Y;
    }

    /// <summary>Yaratığın üstünde süren etki.</summary>
    public sealed class Affliction
    {
        internal int Source = -1;
        public string Name { get; internal set; }
        /// <summary>Saniyedeki hasar.</summary>
        public float PerSecond { get; internal set; }
        /// <summary>Hareket hızının çarpanı.</summary>
        public float Pace { get; internal set; } = 1;
        /// <summary>Verdiği hasarın çarpanı.</summary>
        public float Might { get; internal set; } = 1;
        public long EndTick { get; internal set; }
    }

    public enum RaidState { None, Gathering, Marching, Besieging }

    /// <summary>Bir kamp ve orada yaşayan aile.</summary>
    public sealed class Clan
    {
        public int Id { get; internal set; }
        public Family Family { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        /// <summary>Dünya bossunun yeri; baskına katılmaz.</summary>
        public bool IsBoss { get; internal set; }
        /// <summary>Bulunduğu bölgenin zorluğu, 1-5.</summary>
        public int Tier { get; internal set; } = 3;
        /// <summary>Üyelerinin seçkin doğunca taşıyabileceği modlar; bölgenin elementinden gelir.</summary>
        public CreatureMods ModPool { get; internal set; }
        public RaidState Raid { get; internal set; }
        /// <summary>Baskının hedefi, yoksa -1.</summary>
        public int RaidVillage { get; internal set; } = -1;
        /// <summary>Ayakta kalan üye.</summary>
        public int Left { get { int n = 0; foreach (Creature c in List) if (c.IsAlive) n++; return n; } }
        public long RaidPhaseEnd { get; internal set; }
        public IReadOnlyList<Creature> Members => List;

        internal readonly List<Creature> List = new List<Creature>();
        internal DistanceField HomeField;
        internal List<GridSpot> Path;   // Köyden kampa
        internal float AlarmX, AlarmY;
        internal long AlarmUntil = -1, LureUntil = -1;
        internal int RestDay = -1;
        internal bool IsShow;
        internal Box Area, Sight; internal System.Func<float, float, float, bool> Free; // Yalnız kampta
        internal float Ring;             // Yalnız boss yerlerinde: alan yuvarlaktır, yarıçapı
        internal bool Sees(float x, float y, float more = 0) => Ring > 0 ? (x - X) * (x - X) + (y - Y) * (y - Y) < (Ring + more) * (Ring + more) : Sight.Contains(x, y, -more);
        internal System.Func<int, bool> IsFoe; // Yalnız base koruyucularında
        internal readonly System.Collections.Generic.Dictionary<int, FoePath> Paths = new System.Collections.Generic.Dictionary<int, FoePath>();
    }
}
