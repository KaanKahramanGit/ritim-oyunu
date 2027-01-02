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
        /// <summary>Slot: yetenek tuşu, 0'dan. Distance: yere nişanın uzaklığı.</summary>
        Ability,
        /// <summary>Öteki eldeki silaha geçer.</summary>
        SwapWeapon,
        DrinkHealth, DrinkMana
    }

    /// <summary>Bir oyuncunun bir adımdaki girdisi. Ağdan da aynı biçimde gelecek.</summary>
    public readonly struct CombatCommand
    {
        public readonly int Tick;
        public readonly int Fighter;
        public readonly CombatAction Action;
        /// <summary>Farenin yönü; Dodge'da kaçış yönü. Derece. İptal ve blok bırakmada kullanılmaz.</summary>
        public readonly double Aim;
        public readonly int Slot;
        /// <summary>Farenin uzaklığı, metre. Yalnız yere nişan alan yetenekler kullanır.</summary>
        public readonly double Distance;

        public CombatCommand(int tick, int fighter, CombatAction action, double aim = 0, int slot = 0, double distance = 0)
        {
            Tick = tick;
            Fighter = fighter;
            Action = action;
            Aim = aim;
            Slot = slot;
            Distance = distance;
        }
    }

    public enum RangedKind { Arrow, Magic, Drum, Poison, HeavyArrow, HeavyMagic, HeavyDrum, HeavyPoison, FallingTree, Creature, CreatureSkill, ThrownWeapon, Magnet, Ember, Weapon, Minion, Turret, Ground }

    /// <summary>Haritadaki bir merminin ya da alanın bir dövüşçüye değdiği. Sonucuna CombatSim karar verir.</summary>
    public readonly struct RangedHit
    {
        public readonly RangedKind Kind;
        public readonly int Attacker;
        public readonly int Target;
        /// <summary>Etkinin geldiği yer; blok buraya bakıyorsa korur.</summary>
        public readonly double FromX;
        public readonly double FromZ;
        /// <summary>Hasar her seferinde değişiyorsa (devrilen ağacın boyu, yaratığın saldırısı) buradan gelir; 0 ise ayardaki geçerlidir.</summary>
        public readonly double Damage;
        /// <summary>Doluysa Kind yerine bu yeteneğin sayıları geçerlidir.</summary>
        public readonly AbilitySettings Ability;
        public readonly double Power;
        /// <summary>İsabet edince hedef PullDirection yönünde bu kadar sürüklenir, metre. Bloklanınca sürüklenmez.</summary>
        public readonly double Pull;
        public readonly double PullDirection;
        /// <summary>Kind Weapon ise mermiyi atan silah; Damage atanın gücüyle hazırdır.</summary>
        public readonly WeaponSettings Weapon;
        public readonly DamageElement Element;
        /// <summary>İtilen arkasındaki engele çivilenir; Pull o engele kadardır.</summary>
        public readonly bool IsPinned;
        /// <summary>Yakından vuran yaratık (~Id): yansıtılan hasar ona döner. Yoksa CombatSim.NoTarget.</summary>
        public readonly int Source;

        public RangedHit(RangedKind kind, int attacker, int target, double fromX, double fromZ, double damage = 0, double pull = 0, double pullDirection = 0, int source = CombatSim.NoTarget, DamageElement element = DamageElement.None)
        {
            Source = source;
            Pull = pull;
            PullDirection = pullDirection;
            Kind = kind;
            Attacker = attacker;
            Target = target;
            FromX = fromX;
            FromZ = fromZ;
            Damage = damage;
            Ability = null;
            Power = 1;
            Weapon = null;
            Element = element;
            IsPinned = false;
        }

        /// <param name="push">Atandan uzağa itme, metre.</param>
        public RangedHit(WeaponSettings weapon, int attacker, int target, double fromX, double fromZ, double damage, DamageElement element, double push, bool pinned)
            : this(RangedKind.Weapon, attacker, target, fromX, fromZ, damage, push)
        {
            Weapon = weapon;
            Element = element;
            IsPinned = pinned;
        }

        public RangedHit(AbilitySettings ability, double power, int attacker, int target, double fromX, double fromZ)
            : this(RangedKind.Arrow, attacker, target, fromX, fromZ)
        {
            Ability = ability;
            Power = power;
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
        /// <summary>Yeteneğin hazırlığı başladı.</summary>
        AbilityStarted,
        /// <summary>Yetenek çıktı. Fighter.Casting hangisi olduğunu söyler.</summary>
        AbilityCast,
        Died,
        /// <summary>Actor kınından karşılık verdi; ardından StrikeStarted gelir.</summary>
        Countered,
        /// <summary>Silah elden çıktı. Uçuşunu ThrownWeapons yürütür.</summary>
        WeaponThrown,
        WeaponSwapped,
        /// <summary>Kızgın silah patladı; Actor'ın çevresine vurur.</summary>
        Blasted,
        /// <summary>Yerdeki kor işledi.</summary>
        Burned,
        /// <summary>Actor'ın silahı Target'ı mıknatısladı. MagnetMarks'tan gelir.</summary>
        Marked,
        /// <summary>Actor işaretlilerini çekti; ardından StrikeStarted gelir.</summary>
        Pulsed,
        /// <summary>Silahtan mermi çıktı. Uçuşunu WeaponField yürütür.</summary>
        ShotFired,
        /// <summary>Aynı saldırının sonraki vuruşu.</summary>
        StrikeRepeated,
        /// <summary>Silah vurmak yerine işini yaptı: dikildi, kaldırdı ya da ağaç devirmeye yeltendi.</summary>
        Acted,
        Loaded,
        /// <summary>Actor, Target'ın çantasından aşırdı.</summary>
        Stole,
        Slept,
        /// <summary>Actor, Target'ı kendine bağladı.</summary>
        Tethered,
        /// <summary>Saplı oklar ya da iğneler söküldü.</summary>
        Popped,
        /// <summary>Actor blokladığı darbeyi Target'a geri yansıttı.</summary>
        Reflected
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
