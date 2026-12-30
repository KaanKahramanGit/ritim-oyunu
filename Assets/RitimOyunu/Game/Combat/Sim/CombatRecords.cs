namespace RitimOyunu.Game.Combat.Sim
{
    public enum CombatAction { Attack, Dodge, Cancel, BlockDown, BlockUp, Aim }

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

    public enum CombatEventKind
    {
        WindupStarted,
        Cancelled,
        StrikeStarted,
        DodgeStarted,
        BlockRaised,
        Hit,
        /// <summary>Kırılmış rakibe inen darbe. Hit yerine gelir.</summary>
        Finisher,
        Blocked,
        /// <summary>Target son anda blokladı, Actor'ün staminası kırıldı.</summary>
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
