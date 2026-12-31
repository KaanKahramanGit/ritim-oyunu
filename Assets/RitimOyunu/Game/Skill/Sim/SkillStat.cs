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

    /// <summary>
    /// Karakterin temel saldırısının türü. Kendi türünün hasar ve hız güçlendirmesi tam işler, ötekilerinki bir payıyla:
    /// hiçbir node hiçbir karaktere boş değildir.
    /// </summary>
    public enum AttackStyle { Melee, Projectile, Spell, Poison }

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

        /// <summary>Büyü ve iksir atanlara büyü hızı tam, saldırı hızı payıyla işler; ötekilerde tersi.</summary>
        public static bool IsCaster(AttackStyle style) => style == AttackStyle.Spell || style == AttackStyle.Poison;

        /// <summary>Bu türde saldıranın hasarını doğrudan artıran özellik.</summary>
        public static SkillStat DamageOf(AttackStyle style)
        {
            switch (style)
            {
                case AttackStyle.Projectile: return SkillStat.ProjectileDamage;
                case AttackStyle.Spell: return SkillStat.SpellDamage;
                case AttackStyle.Poison: return SkillStat.PoisonDamage;
                default: return SkillStat.MeleeDamage;
            }
        }

        /// <summary>Özellik bu karaktere payıyla mı işliyor? Zehir ayrıdır: başkasının darbesini zehirli yapar.</summary>
        public static bool IsShared(SkillStat stat, AttackStyle style)
        {
            switch (stat)
            {
                case SkillStat.AttackSpeed: return IsCaster(style);
                case SkillStat.CastSpeed: return !IsCaster(style);
                case SkillStat.MeleeDamage:
                case SkillStat.ProjectileDamage:
                case SkillStat.SpellDamage: return stat != DamageOf(style);
                default: return false;
            }
        }
    }
}
