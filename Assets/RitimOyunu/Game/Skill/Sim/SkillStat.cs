using System;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Ağacın verebildiği özellikler. Sıra ayar dosyasında sayı olarak durur: yenisi sona eklenir.</summary>
    public enum SkillStat
    {
        Strength,
        Dexterity,
        Intelligence,
        /// <summary>Can, puan.</summary>
        MaxHealth,
        /// <summary>Stamina, puan.</summary>
        MaxStamina,
        /// <summary>Mana, puan. Yetenekler harcar.</summary>
        MaxMana,
        StaminaRegen,
        AttackSpeed,
        CastSpeed,
        MoveSpeed,
        MeleeDamage,
        ProjectileDamage,
        SpellDamage,
        PoisonDamage,
        FinisherDamage,
        StaminaDamage,
        AreaSize,
        /// <summary>Alınan hasarı azaltan yüzde. Eksiyse artırır.</summary>
        Armour,
        PoisonResist,
        FireResist,
        ColdResist,
        LightningResist,
        /// <summary>Blokta harcanan staminayı azaltan yüzde.</summary>
        BlockCost,
        DodgeDistance,
        HealPower,
        AllyBuff,
        ExtractionSpeed,
        CraftSpeed,
        GatherSpeed,
        /// <summary>Tuşlardaki yeteneklerin hasarı ve can basması, ulti dahil.</summary>
        SkillPower,
        /// <summary>Yeteneklerin bekleme süresini kısaltır: %20 ise 10 saniye 8,3 olur.</summary>
        SkillRecharge,
        /// <summary>Yalnız ultinin gücü.</summary>
        UltimatePower
    }

    /// <summary>Karakterin temel saldırısının türü. Hangi hasar ve hız güçlendirmesinin işlediğini belirler.</summary>
    public enum AttackStyle { Melee, Projectile, Spell, Poison }

    public enum SkillUse
    {
        Active,
        /// <summary>Bağlı olduğu sistem oyunda henüz yok; değer hesaplanır ama bir şeyi değiştirmez.</summary>
        NotYet,
        /// <summary>Çalışıyor ama bu karakterin saldırısına işlemiyor.</summary>
        OtherStyle
    }

    [Serializable]
    public struct SkillAmount
    {
        public SkillStat Stat;
        public double Value;

        public SkillAmount(SkillStat stat, double value)
        {
            Stat = stat;
            Value = value;
        }
    }

    public static class SkillRules
    {
        public static readonly int StatCount = Enum.GetValues(typeof(SkillStat)).Length;

        public static bool IsAttribute(SkillStat stat) => stat <= SkillStat.Intelligence;

        /// <summary>Puan olarak eklenenler; ötekiler yüzdedir.</summary>
        public static bool IsFlat(SkillStat stat) => stat <= SkillStat.MaxMana;

        /// <summary>Büyü ve iksir atanlar saldırı hızından değil, büyü hızından yararlanır.</summary>
        public static bool IsCaster(AttackStyle style) => style == AttackStyle.Spell || style == AttackStyle.Poison;

        public static SkillUse Use(SkillStat stat, AttackStyle style)
        {
            bool works;
            switch (stat)
            {
                case SkillStat.FireResist:
                case SkillStat.ColdResist:
                case SkillStat.LightningResist:
                case SkillStat.CraftSpeed: return SkillUse.NotYet;
                case SkillStat.AttackSpeed: works = !IsCaster(style); break;
                case SkillStat.CastSpeed: works = IsCaster(style); break;
                case SkillStat.MeleeDamage:
                case SkillStat.FinisherDamage: works = style == AttackStyle.Melee; break;
                case SkillStat.ProjectileDamage: works = style == AttackStyle.Projectile; break;
                case SkillStat.SpellDamage: works = style == AttackStyle.Spell; break;
                case SkillStat.PoisonDamage: works = style == AttackStyle.Poison; break;
                default: works = true; break;
            }
            return works ? SkillUse.Active : SkillUse.OtherStyle;
        }
    }
}
