namespace RitimOyunu.Game.Combat.Sim
{
    public enum CombatAction
    {
        /// <summary>Kısa basış: hafif saldırı.</summary>
        Attack,
        Dodge,
        Cancel,
        BlockDown,
        BlockUp,
        Aim,
        /// <summary>Tuş basıldı ve tutuluyor. Hazırlık bitene kadar bırakılmazsa saldırı ağırlaşır.</summary>
        AttackHold,
        AttackRelease,
        /// <summary>Koşu tuşu basıldı ve tutuluyor. Saldırı da tutuluyorsa hazırlığın sonunda atılarak vurur.</summary>
        DashHold,
        DashRelease
    }

    /// <summary>Bir oyuncunun bir adımdaki girdisi. Ağdan da aynı biçimde gelecek.</summary>
    public readonly struct CombatCommand
    {
        public readonly int Tick;
        public readonly int Fighter;
        public readonly CombatAction Action;
        /// <summary>Farenin yönü; Dodge'da kaçış yönü. Derece. İptal ve blok bırakmada kullanılmaz.</summary>
        public readonly double Aim;

        public CombatCommand(int tick, int fighter, CombatAction action, double aim = 0)
        {
            Tick = tick;
            Fighter = fighter;
            Action = action;
            Aim = aim;
        }
    }

    public enum RangedKind { Arrow, Magic, Drum, Poison, HeavyArrow, HeavyMagic, HeavyDrum, HeavyPoison, FallingTree }

    /// <summary>Haritadaki bir merminin ya da alanın bir dövüşçüye değdiği. Sonucuna CombatSim karar verir.</summary>
    public readonly struct RangedHit
    {
        public readonly RangedKind Kind;
        public readonly int Attacker;
        public readonly int Target;
        /// <summary>Etkinin geldiği yer; blok buraya bakıyorsa korur.</summary>
        public readonly double FromX;
        public readonly double FromZ;
        /// <summary>Hasar her seferinde değişiyorsa (devrilen ağacın boyu) buradan gelir; 0 ise ayardaki geçerlidir.</summary>
        public readonly double Damage;

        public RangedHit(RangedKind kind, int attacker, int target, double fromX, double fromZ, double damage = 0)
        {
            Kind = kind;
            Attacker = attacker;
            Target = target;
            FromX = fromX;
            FromZ = fromZ;
            Damage = damage;
        }
    }

    public enum CombatEventKind
    {
        WindupStarted,
        /// <summary>Saldırı ağırlaştı; rakip buradan anlar.</summary>
        ChargeStarted,
        Cancelled,
        StrikeStarted,
        DodgeStarted,
        BlockRaised,
        Hit,
        /// <summary>Yerdeki zehir işledi.</summary>
        Poisoned,
        /// <summary>Kırılmış rakibe inen darbe. Hit yerine gelir.</summary>
        Finisher,
        Blocked,
        /// <summary>Target son anda blokladı. Yakın dövüşte Actor stamina kaybeder.</summary>
        Deflected,
        /// <summary>Actor iptal etti, Target blok basıp açık kaldı.</summary>
        Baited,
        Exhausted,
        Died
    }

    /// <summary>Animasyon ve ses için. Ekrana yazı olarak basılmaz.</summary>
    public readonly struct CombatEvent
    {
        public readonly int Tick;
        public readonly CombatEventKind Kind;
        public readonly int Actor;
        /// <summary>Hedef yoksa -1.</summary>
        public readonly int Target;

        public CombatEvent(int tick, CombatEventKind kind, int actor, int target = -1)
        {
            Tick = tick;
            Kind = kind;
            Actor = actor;
            Target = target;
        }
    }
}
