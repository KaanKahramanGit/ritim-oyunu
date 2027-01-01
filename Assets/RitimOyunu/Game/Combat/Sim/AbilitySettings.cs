using System;

namespace RitimOyunu.Game.Combat.Sim
{
    public enum AbilityShape
    {
        /// <summary>Yalnız kendine.</summary>
        Self,
        /// <summary>Önündeki dilim.</summary>
        Cone,
        /// <summary>Çevresi.</summary>
        Circle,
        /// <summary>Kendini taşır, yanından geçtiklerine değer.</summary>
        Dash,
        /// <summary>Mermi haritada yürür.</summary>
        Projectile,
        /// <summary>Nişan alınan yerdeki alan. Haritada yaşar.</summary>
        Ground
    }

    /// <summary>Hangi hasar güçlendirmesinin işlediği.</summary>
    public enum DamageType { Melee, Projectile, Spell, Poison }

    /// <summary>Hangi direncin azalttığı.</summary>
    public enum DamageElement { None, Fire, Cold, Lightning }

    /// <summary>Yeteneğin taretle işi. Kuralları TurretField'dadır.</summary>
    public enum TurretUse
    {
        None,
        /// <summary>Nişan alınan yere taret kurar.</summary>
        Place,
        /// <summary>Değdiği kendi taretini vurduğu yöne kaydırır ve kızdırır.</summary>
        Anger,
        /// <summary>Değdiği kendi taretini onarır ve yanına bir tane daha kurar.</summary>
        Repair
    }

    /// <summary>Bir süre süren etki. Çarpanlarda 1 değişiklik yok demektir; Duration 0 ise etki yoktur.</summary>
    [Serializable]
    public sealed class AbilityEffect
    {
        public double Duration;
        public double MoveSpeed = 1;
        public double AttackRate = 1;
        public double Damage = 1;
        public double DamageTaken = 1;
        public double StaminaRegen = 1;
        public double HealPerSecond;
        public double DamagePerSecond;
        /// <summary>Darbe yer ama sendelemez, itilmez.</summary>
        public bool Unstoppable;
        /// <summary>Açıkta da görünmez. Vurunca, saldırınca ya da darbe yiyince biter; etkinin kalanı sürer.</summary>
        public bool Hidden;
    }

    /// <summary>
    /// Tuşa bağlı bir yetenek. Saldırıyla aynı evrelerden geçer: hazırlık görülür ve iptal edilebilir. Mana harcar.
    /// Süreler saniye, açılar derece, uzunluklar metre.
    /// </summary>
    [Serializable]
    public sealed class AbilitySettings
    {
        public string Name = "";
        public string Description = "";
        public AbilityShape Shape;
        public DamageType Type;
        public DamageElement Element;

        public double Windup = 0.5;
        public double Strike = 0.1;
        public double Recovery = 0.4;
        public double ManaCost = 20;
        public double HealthCost;
        public double Cooldown = 10;

        /// <summary>Tek vuruşun hasarı.</summary>
        public double Damage;
        /// <summary>Vuruş sayısı. Yakın yeteneklerde darbe süresine, yerdekilerde Interval ile zamana yayılır.</summary>
        public int Hits = 1;
        public double Interval = 0.5;
        public double Stagger;
        public double StaminaDamage;
        /// <summary>Sendeleyeni ittiği uzaklık. Eksiyse atana doğru çeker.</summary>
        public double Push;
        public bool CanBeBlocked = true;
        public double BlockedCost = 25;
        /// <summary>Uzaktan atılanlar kimseyi savaşa zorlamaz.</summary>
        public bool StartsFight = true;

        /// <summary>Dilimin boyu, merminin menzili ya da yere nişanın en uzağı.</summary>
        public double Range = 2;
        /// <summary>Dilimin açısı; birden çok merminin yayıldığı açı.</summary>
        public double Arc = 90;
        /// <summary>Çevrenin, patlamanın ya da yerdeki alanın yarıçapı. Mermide 0 ise patlamaz.</summary>
        public double Radius;
        public int Count = 1;
        /// <summary>Merminin hızı, metre/saniye.</summary>
        public double Speed = 18;
        /// <summary>Mermi değdiğinin içinden geçip gider.</summary>
        public bool Pierce;
        /// <summary>Darbe sürerken alınan yol. Eksiyse geri.</summary>
        public double Dash;
        /// <summary>Yerdeki alanın ilk vuruşuna kadar geçen süre; kaçmak için görülür.</summary>
        public double Delay;

        /// <summary>
        /// Aynı tuşa yeniden basılana ya da bedeli bitene kadar sürer; Strike bir turun süresidir.
        /// Bekleme bitince başlar.
        /// </summary>
        public bool Channel;
        public double ManaPerSecond;
        /// <summary>
        /// Açık yetenek her turun başında bir kez vurur, can verir ve ManaCost'u yeniden öder; mana yetmeyince durur.
        /// Başka bir yetenek ya da dash de onu keser.
        /// </summary>
        public bool Pulse;
        /// <summary>Öldürmez: can bitmeden kendiliğinden durur.</summary>
        public double HealthPerSecond;

        /// <summary>Darbe sürerken yürüme çarpanı.</summary>
        public double MoveScale;
        public bool Unstoppable;
        /// <summary>Darbe sürerken hasar almaz.</summary>
        public bool Safe;
        /// <summary>Çıktığı anda kendine verdiği can.</summary>
        public double Heal;
        /// <summary>Heal ve SelfEffect bu uzaklıktaki dostlara da işler; 0 ise yalnız kendine.</summary>
        public double AllyRadius;
        public TurretUse Turret;
        /// <summary>Çıktığı anda başkasının verdiği zehir ve yavaşlatmaları siler.</summary>
        public bool Cleanses;
        public AbilityEffect SelfEffect = new AbilityEffect();
        public AbilityEffect TargetEffect = new AbilityEffect();

        /// <summary>Nişan alınır; ötekiler farenin nerede olduğuna bakmaz ya da her yöne hemen çıkar.</summary>
        public bool IsAimed => Shape == AbilityShape.Cone || Shape == AbilityShape.Projectile || Shape == AbilityShape.Ground;
        /// <summary>Değdiğine dövüş kuralları karar verir; mermi ve yerdeki alan haritadan bildirilir.</summary>
        public bool StrikesNearby => Shape == AbilityShape.Cone || Shape == AbilityShape.Circle || Shape == AbilityShape.Dash;
        public bool Heals => Heal > 0 || SelfEffect.Duration > 0 && SelfEffect.HealPerSecond > 0;
    }

    /// <summary>Dövüşçünün bir yetenek tuşu.</summary>
    public readonly struct AbilitySlot
    {
        public readonly AbilitySettings Ability;
        public readonly bool Open;
        /// <summary>Hasar ve iyileştirme çarpanı.</summary>
        public readonly double Power;
        /// <summary>Bekleme süresinin bölündüğü sayı.</summary>
        public readonly double Recharge;

        /// <summary>Beklemenin sahibi. Bir yeteneğin farklı halleri aynı beklemeyi paylaşır.</summary>
        internal readonly object Key;

        public AbilitySlot(AbilitySettings ability, bool open = true, double power = 1, double recharge = 1, object key = null)
        {
            Ability = ability ?? throw new ArgumentNullException(nameof(ability));
            Open = open;
            Power = power;
            Recharge = recharge;
            Key = key ?? ability;
        }
    }

    /// <summary>Dövüşçünün üstünde süren bir etki.</summary>
    public sealed class ActiveEffect
    {
        internal ActiveEffect(AbilityEffect effect, string name, int source) { Effect = effect; Name = name; Source = source; }

        public AbilityEffect Effect { get; }
        /// <summary>Etkiyi veren yetenek.</summary>
        public string Name { get; }
        public int Source { get; }
        public int StartTick { get; internal set; }
        public int EndTick { get; internal set; }
        /// <summary>Çarpanların gücü.</summary>
        internal double Scale;
        /// <summary>Zamanla işleyen hasar ve iyileştirmenin gücü.</summary>
        internal double Power;
        /// <summary>Bu kadar isabet ya da yenen darbe sonra biter; 0: saymaz.</summary>
        internal int HitsLeft, GuardsLeft;
    }
}
