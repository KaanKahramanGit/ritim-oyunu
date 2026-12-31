using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Bir karakterin node'larından ve niteliklerinden gelen toplam. Sınırlar uygulanmıştır.</summary>
    public sealed class SkillTotals
    {
        private readonly double[] _values = new double[SkillRules.StatCount];
        private double _share, _maxDamage;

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
            _share = settings.OtherStyleShare / 100;
            _maxDamage = settings.MaxDamageBonus;
            foreach (StatRule rule in settings.Stats) this[rule.Stat] = Math.Max(rule.Min, Math.Min(rule.Max, this[rule.Stat]));
        }

        /// <summary>Yüzdeyi çarpana çevirir: 20 ise 1,2.</summary>
        public double Scale(SkillStat stat) => 1 + this[stat] / 100;

        /// <summary>Bu türden bir darbenin aldığı artış, yüzde: kendi güçlendirmesi tam, ötekilerinki payıyla.</summary>
        public double DamageBonus(AttackStyle style)
        {
            SkillStat own = SkillRules.DamageOf(style);
            double sum = this[own];
            foreach (SkillStat stat in new[] { SkillStat.MeleeDamage, SkillStat.ProjectileDamage, SkillStat.SpellDamage })
                if (stat != own) sum += this[stat] * _share;
            return Math.Max(-90, Math.Min(_maxDamage, sum));
        }

        /// <summary>Karakterin kendi saldırısının hız artışı, yüzde.</summary>
        public double SpeedBonus => SkillRules.IsCaster(Style)
            ? this[SkillStat.CastSpeed] + this[SkillStat.AttackSpeed] * _share
            : this[SkillStat.AttackSpeed] + this[SkillStat.CastSpeed] * _share;

        /// <summary>Darbelerinin yüzde kaçı ayrıca zehir olarak işler. Saldırısı zaten zehir olanda 0: onunki doğrudan artar.</summary>
        public double VenomBonus => Style == AttackStyle.Poison ? 0 : Math.Max(0, this[SkillStat.PoisonDamage]);

        /// <summary>Dövüş kurallarına işleyen kısmı.</summary>
        public FighterStats ForFighter() => new FighterStats
        {
            ExtraHealth = this[SkillStat.MaxHealth],
            ExtraStamina = this[SkillStat.MaxStamina],
            ExtraMana = this[SkillStat.MaxMana],
            StaminaRegen = Scale(SkillStat.StaminaRegen),
            AttackRate = 1 + SpeedBonus / 100,
            MoveSpeed = Scale(SkillStat.MoveSpeed),
            MeleeDamage = 1 + DamageBonus(AttackStyle.Melee) / 100,
            ProjectileDamage = 1 + DamageBonus(AttackStyle.Projectile) / 100,
            SpellDamage = 1 + DamageBonus(AttackStyle.Spell) / 100,
            PoisonDamage = 1 + DamageBonus(AttackStyle.Poison) / 100,
            VenomShare = VenomBonus / 100,
            FinisherDamage = Scale(SkillStat.FinisherDamage),
            ExhaustedDamage = Scale(SkillStat.FinisherDamage),
            StaminaDamage = Scale(SkillStat.StaminaDamage),
            AreaSize = Scale(SkillStat.AreaSize),
            DamageTaken = 1 - this[SkillStat.Armour] / 100,
            PoisonTaken = 1 - this[SkillStat.PoisonResist] / 100,
            FireTaken = 1 - this[SkillStat.FireResist] / 100,
            ColdTaken = 1 - this[SkillStat.ColdResist] / 100,
            LightningTaken = 1 - this[SkillStat.LightningResist] / 100,
            BlockedCost = 1 - this[SkillStat.BlockCost] / 100,
            DodgeDistance = Scale(SkillStat.DodgeDistance),
            HealPower = Scale(SkillStat.HealPower),
            BuffPower = Scale(SkillStat.AllyBuff)
        };
    }
}
