using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Bir karakterin node'larından ve niteliklerinden gelen toplam. Sınırlar uygulanmıştır.</summary>
    public sealed class SkillTotals
    {
        private readonly double[] _values = new double[SkillRules.StatCount];

        private SkillTotals(AttackStyle style) => Style = style;

        internal SkillTotals(ClassSkills start) : this(start.Style)
        {
            this[SkillStat.Strength] = start.Strength;
            this[SkillStat.Dexterity] = start.Dexterity;
            this[SkillStat.Intelligence] = start.Intelligence;
        }

        public AttackStyle Style { get; }

        public double this[SkillStat stat]
        {
            get => _values[(int)stat];
            private set => _values[(int)stat] = value;
        }

        internal void Add(SkillNode node)
        {
            foreach (SkillAmount effect in node.Effects) this[effect.Stat] += effect.Value;
        }

        /// <summary>Ağacın toplamına başka bir kaynağı (seviye pasifi) ekler; sınırlar ikisinin toplamına uygulanır.</summary>
        public SkillTotals With(IEnumerable<SkillAmount> extra, SkillSettings settings)
        {
            var sum = new SkillTotals(Style);
            Array.Copy(_values, sum._values, _values.Length);
            foreach (SkillAmount amount in extra) sum[amount.Stat] += amount.Value;
            sum.Limit(settings);
            return sum;
        }

        internal void Finish(SkillSettings settings)
        {
            this[SkillStat.MaxHealth] += this[SkillStat.Strength] * settings.HealthPerStrength;
            this[SkillStat.MaxMana] += this[SkillStat.Intelligence] * settings.ManaPerIntelligence;
            this[SkillStat.AttackSpeed] += this[SkillStat.Dexterity] * settings.AttackSpeedPerDexterity;
            Limit(settings);
        }

        private void Limit(SkillSettings settings)
        {
            foreach (StatRule rule in settings.Stats) this[rule.Stat] = Math.Max(rule.Min, Math.Min(rule.Max, this[rule.Stat]));
        }

        /// <summary>Yüzdeyi çarpana çevirir: 20 ise 1,2.</summary>
        public double Scale(SkillStat stat) => 1 + this[stat] / 100;

        /// <summary>Dövüş kurallarına işleyen kısmı.</summary>
        public FighterStats ForFighter() => new FighterStats
        {
            ExtraHealth = this[SkillStat.MaxHealth],
            ExtraStamina = this[SkillStat.MaxStamina],
            ExtraMana = this[SkillStat.MaxMana],
            StaminaRegen = Scale(SkillStat.StaminaRegen),
            AttackRate = Scale(SkillRules.IsCaster(Style) ? SkillStat.CastSpeed : SkillStat.AttackSpeed),
            MoveSpeed = Scale(SkillStat.MoveSpeed),
            MeleeDamage = Scale(SkillStat.MeleeDamage),
            ProjectileDamage = Scale(SkillStat.ProjectileDamage),
            SpellDamage = Scale(SkillStat.SpellDamage),
            PoisonDamage = Scale(SkillStat.PoisonDamage),
            FinisherDamage = Scale(SkillStat.FinisherDamage),
            StaminaDamage = Scale(SkillStat.StaminaDamage),
            AreaSize = Scale(SkillStat.AreaSize),
            DamageTaken = 1 - this[SkillStat.Armour] / 100,
            PoisonTaken = 1 - this[SkillStat.PoisonResist] / 100,
            BlockedCost = 1 - this[SkillStat.BlockCost] / 100,
            DodgeDistance = Scale(SkillStat.DodgeDistance),
            HealPower = Scale(SkillStat.HealPower),
            BuffPower = Scale(SkillStat.AllyBuff)
        };
    }
}
