using System;

namespace RitimOyunu.Game.Combat.Sim
{
    public enum BondKind
    {
        None,
        /// <summary>Darbe süresince can çeker; sonuna kadar sürerse hedefteki kıymıklar düşer.</summary>
        Drain,
        /// <summary>Kıymıkları yiyerek sürer; kıymık bitince biter.</summary>
        Feast,
        /// <summary>Bağ kurmaz: bütün kıymıkları tek darbede söker.</summary>
        Rip
    }

    /// <summary>Hedefe bağlanan yeteneğin sayıları. Kind None ise bağ yoktur. Kurulma uzaklığı ve vuruş aralığı yeteneğin Range ve Interval'idir.</summary>
    [Serializable]
    public sealed class BondSettings
    {
        public BondKind Kind;
        /// <summary>Hedef bundan uzaklaşınca bağ kopar, metre.</summary>
        public double BreakRange;
        /// <summary>Tek vuruşun hasarı ve hedefteki her kıymığın buna eklediği.</summary>
        public double Damage, DamagePerSplinter;
        /// <summary>Hasarın can olarak dönen payı ve her kıymığın buna eklediği.</summary>
        public double Heal, HealPerSplinter;
        /// <summary>Yaratıktan ve kafesteki ek hedeflerden gelen canın çarpanı.</summary>
        public double CreatureHeal = 1, ExtraHeal = 1;
        /// <summary>Yiyen bağın bir kıymığı kaç saniyede yediği.</summary>
        public double EatTime = 1;
    }

    /// <summary>Çıktığı yerde kalan kafesin sayıları. Time 0 ise kafes yoktur. Yarıçapı yeteneğin Radius'u, kenarın yavaşlatması TargetEffect'idir.</summary>
    [Serializable]
    public sealed class CageSettings
    {
        public double Time;
        public double Interval = 1;
        /// <summary>İçerideki düşmana her Interval'de işleyen hasar ve saplanan kıymık.</summary>
        public double Damage;
        public int Splinters;
        /// <summary>Kenarı geçen düşmana işleyen hasar ve saplanan kıymık. Dash'in hasarsız anı bunu engellemez.</summary>
        public double EdgeDamage;
        public int EdgeSplinters;
        /// <summary>Kenarda titreyen aynı hedefe yeniden işlemesi için geçen süre.</summary>
        public double EdgeWait;
        /// <summary>Kapanırken içeridekine, üstündeki her kıymık için işleyen hasar.</summary>
        public double CloseDamage;
        /// <summary>Sahibi içindeyken Ruh Çekimi'nin bağlandığı hedef sayısı.</summary>
        public int Links = 1;
    }

    /// <summary>
    /// Bağın ya da kafesin bir hedefe işlediği. Dövüşçüde sıradaki adımda öteki darbelerle birlikte çözülür, bloklanmaz;
    /// yaratıkta (~Id) hasarı harita uygular.
    /// </summary>
    public readonly struct BoneHit
    {
        public readonly int Owner, Target;
        public readonly AbilitySettings Ability;
        /// <summary>Atanın gücüyle hazırdır.</summary>
        public readonly double Damage;
        /// <summary>İşleyen hasarın can olarak dönen payı.</summary>
        public readonly double Heal;
        public readonly int Splinters;
        /// <summary>Yeteneğin TargetEffect'inin gücü; 0: etki yok.</summary>
        public readonly double Effect;

        public BoneHit(int owner, int target, AbilitySettings ability, double damage, double heal = 0, int splinters = 0, double effect = 0)
        {
            Owner = owner;
            Target = target;
            Ability = ability;
            Damage = damage;
            Heal = heal;
            Splinters = splinters;
            Effect = effect;
        }

        /// <summary>Yaratığın yürüyüşünün çarpanı.</summary>
        public double Pace => 1 + (Ability.TargetEffect.MoveSpeed - 1) * Effect;
    }
}
