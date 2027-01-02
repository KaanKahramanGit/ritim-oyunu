using System;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Karakter özellikleri: canla ödenen güç, terazi ve dönüşüm, kalkan, hedefte kalan izler.</summary>
    public sealed partial class CombatSim
    {
        /// <summary>Terazinin bir ucunun ortaya uzaklığı.</summary>
        public const double BalanceEnd = 100;
        /// <summary>Savaş dışında terazi bu aralıkla kayar.</summary>
        private const int BalanceBeat = TicksPerSecond / 2;
        private static readonly TraitSettings NoTrait = new TraitSettings();

        private void SetTrait(Fighter fighter, TraitSettings trait)
        {
            trait ??= NoTrait;
            if (fighter.Trait != trait) ResetTrait(fighter);
            fighter.Trait = trait;
            fighter.Lasting = null;
            fighter.IsBroken = false;
            fighter.BalanceRate = 1;
            foreach (AbilitySlot slot in fighter.Slots)
            {
                if (!slot.Open) continue;
                if (slot.Ability.Lasting.Duration > 0) fighter.Lasting = slot.Ability;
                if (slot.Ability.BreaksBalance) fighter.IsBroken = true;
                if (slot.Ability.BalanceRate > 0) fighter.BalanceRate = slot.Ability.BalanceRate;
            }
            if (fighter.IsBroken) fighter.Balance = 0;
            Combine(fighter);
        }

        private void ResetTrait(Fighter fighter)
        {
            if (fighter.Form != BodyForm.Human) EndForm(fighter);
            fighter.Balance = fighter.Shield = 0;
            fighter.ShieldEnd = fighter.CalmEnd = fighter.FormEnd = fighter.BurstKey = fighter.BalanceKey = Fighter.Never;
            fighter.HasBurst = fighter.IsClaw = false;
            fighter.ClawCount = 0;
        }

        private void EndForm(Fighter fighter)
        {
            fighter.Form = BodyForm.Human;
            fighter.HasBurst = false;
            fighter.EffectList.RemoveAll(e => e.Effect == fighter.Trait.Devil || e.Effect == fighter.Trait.Angel);
            Combine(fighter);
        }

        private void AdvanceTrait(Fighter fighter)
        {
            if (fighter.Form != BodyForm.Human && (Tick >= fighter.FormEnd || !fighter.IsAlive)) EndForm(fighter);
            if (fighter.Shield > 0 && (Tick >= fighter.ShieldEnd || !fighter.IsAlive)) fighter.Shield = 0;
            if (fighter.Balance == 0 || fighter.InFight || fighter.Casting != null || Tick % BalanceBeat != 0 || Tick - fighter.BalanceTick < ToTicks(fighter.Trait.BalanceWait)) return;
            double step = fighter.Trait.BalanceRest * BalanceBeat / TicksPerSecond;
            fighter.Balance -= Clamp(fighter.Balance, step);
            Combine(fighter);
        }

        /// <summary>Yetenek çıktı: teraziyi kaydırır, kalkan verir, dönüştürür.</summary>
        private void CastTrait(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            if (ability.Shield > 0) AddShield(fighter, ability.Shield * fighter.CastingPower * Fervour(fighter), double.MaxValue, ability.ShieldTime);
            if (fighter.Form == BodyForm.Angel) fighter.HasBurst = true;
            if (fighter.Trait.Kind != TraitKind.Scales || fighter.IsBroken || fighter.Form != BodyForm.Human) return;
            ShiftBalance(fighter, ability.Balance + ability.BalanceOnward * Math.Sign(fighter.Balance));
        }

        /// <summary>İsabet eden düz vuruş o an daha dolu olan uca yazar; ortadaki teraziyi yetenek başlatır.</summary>
        private void StrikeBalance(Fighter fighter)
        {
            if (fighter.Trait.Kind != TraitKind.Scales || fighter.IsBroken || fighter.Form != BodyForm.Human) return;
            int key = fighter.Phase == FighterPhase.Strike ? fighter.PhaseStart : Tick;
            if (key == fighter.BalanceKey) return;
            fighter.BalanceKey = key;
            ShiftBalance(fighter, fighter.Trait.BalanceStrike * Math.Sign(fighter.Balance));
        }

        private void ShiftBalance(Fighter fighter, double gain)
        {
            if (gain == 0) return;
            fighter.Balance = Clamp(fighter.Balance + gain * fighter.BalanceRate, BalanceEnd);
            fighter.BalanceTick = Tick;
            Combine(fighter);
        }

        /// <summary>Terazisi bir uçtaysa bu yetenek kendi etkisi yerine dönüştürür.</summary>
        private bool TryTransform(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            if (ability.FormTime <= 0 || fighter.IsBroken || Math.Abs(fighter.Balance) < BalanceEnd - 1e-6) return false;
            fighter.Form = fighter.Balance < 0 ? BodyForm.Devil : BodyForm.Angel;
            fighter.FormEnd = Tick + ToTicks(ability.FormTime);
            fighter.Balance = 0;
            fighter.ClawCount = 0;
            fighter.HasBurst = fighter.IsClaw = false;
            bool devil = fighter.Form == BodyForm.Devil;
            AddEffect(fighter, devil ? fighter.Trait.Devil : fighter.Trait.Angel, devil ? "Şeytan" : "Melek", fighter.Id, 1, 1);
            return true;
        }

        /// <summary>Yeteneklerin o anki ek gücü. Ağaçtan ve etkilerden gelenin üstüne işler.</summary>
        public double Fervour(int id) => Fervour(_fighters[id]);

        private double Fervour(Fighter fighter) => fighter.Trait.Kind == TraitKind.BloodDebt
            ? 1 + fighter.Trait.PowerPerMissing * Math.Max(0, 1 - fighter.Health / MaxHealth(fighter.Id)) : 1;

        /// <summary>Deneme: teraziyi doğrudan ayarlar; kırık terazi kımıldamaz.</summary>
        public void SetBalance(int id, double value)
        {
            Fighter fighter = _fighters[id]; if (fighter.Trait.Kind != TraitKind.Scales || fighter.IsBroken) return;
            fighter.Balance = Clamp(value, BalanceEnd); fighter.BalanceTick = Tick; Combine(fighter);
        }

        /// <summary>Terazinin iki kanı: uca yaklaştıkça güç. Dönüşünce bedenin kendi etkisi geçer.</summary>
        private static void AddBalance(Fighter fighter, FighterStats stats)
        {
            if (fighter.Trait.Kind != TraitKind.Scales || fighter.IsBroken || fighter.Form != BodyForm.Human) return;
            double share = fighter.Trait.BalancePower * Math.Abs(fighter.Balance) / BalanceEnd;
            if (fighter.Balance > 0) stats.SpellDamage *= 1 + share;
            else
            {
                stats.MeleeDamage *= 1 + share;
                stats.ProjectileDamage *= 1 + share;
            }
        }

        private double HealthCostOf(Fighter fighter, AbilitySettings ability) => ability.HealthCost + ability.HealthShare * fighter.Health;

        /// <summary>Tuştaki yeteneğin şimdi basılsa alacağı can.</summary>
        public double HealthCost(int id, int slot) => HealthCostOf(_fighters[id], Ability(id, slot).Ability);

        /// <summary>Manası ve canı yetiyor mu? Can bedeli öldürmez: yetmezse çıkmaz.</summary>
        public bool CanPay(int id, int slot) => CanPay(_fighters[id], Ability(id, slot).Ability);

        private bool CanPay(Fighter fighter, AbilitySettings ability)
        {
            double health = HealthCostOf(fighter, ability);
            return (_settings.FreeMana || fighter.Mana >= ability.ManaCost) && (health <= 0 || fighter.Health > health);
        }

        // ---- kalkan

        /// <summary>Kalkan önce gider. Dönen: gerçekten işleyen hasar, kalkanın yediği dahil.</summary>
        private double Harm(Fighter target, double amount)
        {
            if (amount <= 0) return 0;
            double held = target.Shield > 0 && Tick < target.ShieldEnd ? Math.Min(target.Shield, amount) : 0;
            target.Shield -= held;
            target.Health = Math.Max(0, target.Health - (amount - held));
            return amount;
        }

        private void AddShield(Fighter fighter, double amount, double max, double seconds)
        {
            if (Tick >= fighter.ShieldEnd) fighter.Shield = 0;
            fighter.Shield = Math.Max(fighter.Shield, Math.Min(max, fighter.Shield + amount));
            fighter.ShieldEnd = Math.Max(fighter.ShieldEnd, Tick + ToTicks(seconds));
        }

        // ---- isabet

        /// <summary>Silah darbesi: şeytanın her üçüncüsü sertleşir, meleğin yetenekten sonraki ilki patlar. Aynı darbe herkese aynı vurur.</summary>
        private double Sharpen(Fighter attacker, double damage, bool shot)
        {
            if (attacker.Form == BodyForm.Human) return damage;
            int key = shot ? Tick : attacker.PhaseStart;
            TraitSettings trait = attacker.Trait;
            if (key != attacker.BurstKey)
            {
                attacker.BurstKey = key;
                attacker.IsClaw = attacker.Form == BodyForm.Devil ? trait.ClawEvery > 0 && ++attacker.ClawCount % trait.ClawEvery == 0 : attacker.HasBurst;
                attacker.HasBurst = false;
            }
            if (!attacker.IsClaw) return damage;
            return attacker.Form == BodyForm.Devil ? damage * (1 + trait.ClawBonus) : damage + trait.Burst * attacker.Stats.SpellDamage;
        }

        /// <summary>Hedefteki mührü tüketen yeteneğin ek hasarı. Yaratıklarda target eksi sayıdır.</summary>
        public double BreakSeal(int id, int target, AbilitySettings ability, double power)
        {
            if (ability == null || ability.SealBonus <= 0 && !ability.SealRefreshes) return 0;
            Fighter attacker = _fighters[id];
            Traces traces = TracesOf(id, target);
            if (Tick >= traces.SealEnd) return 0;
            traces.SealEnd = Fighter.Never;
            if (target >= 0 && _fighters[target].EffectList.RemoveAll(e => e.Source == id && e.Effect == traces.SealEffect) > 0) Combine(_fighters[target]);
            if (ability.SealRefreshes && attacker.Slots.Length > 0) attacker.Cooldowns.Remove(attacker.Slots[0].In(attacker.Form).Key);
            return ability.SealBonus * power * DamageScale(ability.Type, attacker);
        }

        /// <summary>Hasar işledi: kan izi can, melek bedeni kalkan kazandırır; yetenek izini bırakır. Yaratıklarda harita bildirir.</summary>
        /// <param name="ability">Silah vuruşunda null.</param>
        public void Dealt(int id, int target, double damage, AbilitySettings ability)
        {
            Fighter attacker = _fighters[id];
            TraitSettings trait = attacker.Trait;
            if (trait.Kind == TraitKind.None || IsMirror || !attacker.IsAlive) return;
            if (damage > 0 && trait.BloodShare > 0 && _traces.TryGetValue((id, target), out Traces marked) && Tick < marked.BloodEnd) HealBy(attacker, damage * trait.BloodShare);
            if (ability == null)
            {
                if (damage > 0) StrikeBalance(attacker);
                return;
            }
            if (ability.HealPerTarget > 0) HealBy(attacker, ability.HealPerTarget);
            AddSplinters(id, target, ability.Splinters);
            if (damage > 0 && attacker.Form == BodyForm.Angel) AddShield(attacker, damage * trait.ShieldShare, trait.ShieldMax, trait.ShieldTime);
            if (ability.Mark == AbilityMark.None) return;
            Traces traces = TracesOf(id, target);
            int end = Tick + ToTicks(ability.TargetEffect.Duration);
            if (ability.Mark == AbilityMark.Blood) traces.BloodEnd = end;
            else
            {
                traces.SealEnd = end;
                traces.SealEffect = ability.TargetEffect;
            }
        }

        /// <summary>Sersemleten ya da korkutan yetenek. Kurtulan kısa süre ikisine de dayanır.</summary>
        private void Daze(Fighter target, AbilitySettings ability)
        {
            if (ability.Stagger <= 0 || ability.CalmTime > 0 && Tick < target.CalmEnd) return;
            Stagger(target, ability.Stagger);
            if (ability.CalmTime > 0 && target.Phase == FighterPhase.Staggered && target.PhaseStart == Tick) target.CalmEnd = target.PhaseEnd + ToTicks(ability.CalmTime);
        }

        /// <summary>Kendi çağırdığının darbesi. Öldürmez.</summary>
        internal void Backlash(int id, double damage)
        {
            Fighter fighter = _fighters[id];
            if (IsMirror || !fighter.IsAlive) return;
            fighter.Health = Math.Max(1, fighter.Health - damage * fighter.Stats.DamageTaken);
            fighter.LastHarmTick = Tick;
        }

        /// <summary>Girdabın içinde durana etkisi; kısa aralıkla yenilenir.</summary>
        internal void Soak(int id, int source, AbilitySettings ability) => AddEffect(_fighters[id], ability.TargetEffect, ability.Name, source, 1, 1);
    }
}
