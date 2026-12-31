using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Yetenekler ve süren etkiler.</summary>
    public sealed partial class CombatSim
    {
        /// <summary>Yavaşlatma ve hasar azaltma hiçbir birleşimde bunun altına inmez.</summary>
        private const double MinScale = 0.2;
        /// <summary>Zamanla işleyen hasarın görünme aralığı, tik.</summary>
        private const int DamageBeat = TicksPerSecond / 2;

        /// <summary>Dövüşçünün tuşlarındaki yetenekler. Süren hamleyi ve beklemeleri değiştirmez.</summary>
        public void SetAbilities(int id, IReadOnlyList<AbilitySlot> slots)
        {
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            var copy = new AbilitySlot[slots.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = slots[i];
            _fighters[id].Slots = copy;
        }

        public int AbilityCount(int id) => _fighters[id].Slots.Length;
        public AbilitySlot Ability(int id, int slot) => _fighters[id].Slots[slot];

        /// <summary>Kalan bekleme, saniye.</summary>
        public double CooldownLeft(int id, int slot) =>
            _fighters[id].Cooldowns.TryGetValue(_fighters[id].Slots[slot].Key, out (int Start, int End) c)
                ? Math.Max(0, c.End - Tick) / (double)TicksPerSecond : 0;

        /// <summary>Beklemenin kalan oranı: 1 yeni başladı, 0 hazır.</summary>
        public double CooldownFraction(int id, int slot) =>
            _fighters[id].Cooldowns.TryGetValue(_fighters[id].Slots[slot].Key, out (int Start, int End) c) && c.End > Tick
                ? (c.End - Tick) / (double)Math.Max(1, c.End - c.Start) : 0;

        /// <summary>Tuş açık, beklemesi bitmiş ve manası yetiyor mu?</summary>
        public bool IsReady(int id, int slot)
        {
            Fighter fighter = _fighters[id];
            if (slot < 0 || slot >= fighter.Slots.Length || !fighter.Slots[slot].Open || CooldownLeft(id, slot) > 0) return false;
            AbilitySettings ability = fighter.Slots[slot].Ability;
            return (_settings.FreeMana || fighter.Mana >= ability.ManaCost) && (ability.HealthCost <= 0 || fighter.Health > ability.HealthCost);
        }

        /// <summary>Tek vuruşun, hedefin zırhından önceki hasarı.</summary>
        public double AbilityDamage(int id, int slot)
        {
            AbilitySlot s = _fighters[id].Slots[slot];
            return AbilityDamage(id, s.Ability, s.Power);
        }

        /// <summary>Atanın güçlendirmeleriyle, hedefin zırhından önceki hasar. Yaratıklara da bu kadar vurur.</summary>
        public double AbilityDamage(int id, AbilitySettings ability, double power) => ability.Damage * power * DamageScale(ability.Type, _fighters[id]);

        /// <summary>Bir kullanışta verdiği toplam can.</summary>
        public double AbilityHeal(int id, int slot)
        {
            AbilitySlot s = _fighters[id].Slots[slot];
            return (s.Ability.Heal + s.Ability.SelfEffect.HealPerSecond * s.Ability.SelfEffect.Duration) * s.Power * _fighters[id].Stats.HealPower;
        }

        private void StartAbility(Fighter fighter)
        {
            if (!IsReady(fighter.Id, fighter.PressSlot)) return;
            AbilitySlot slot = fighter.Slots[fighter.PressSlot];
            AbilitySettings ability = slot.Ability;
            fighter.Aim = fighter.PressAim;
            fighter.CastingPower = slot.Power;
            fighter.CastingSlot = fighter.PressSlot;
            fighter.CastingKey = slot.Key;
            fighter.CastingRecharge = Math.Max(0.1, slot.Recharge);
            Enter(fighter, FighterPhase.Windup, ToTicks(ability.Windup));
            fighter.Casting = ability;
            if (ability.IsAimed)
            {
                fighter.ActionDirection = ChooseDirection(fighter);
                if (IsBehind(fighter, 0)) // yetenek tam imlece gider; çaprazların dışındaysa önce gövde döner
                {
                    fighter.PhaseEnd += ToTicks(_settings.BackTurnTime);
                    StartTurningBack(fighter);
                }
            }
            else if (ability.Shape == AbilityShape.Dash) fighter.Facing = fighter.ActionDirection = fighter.Aim;
            else fighter.ActionDirection = fighter.Facing;
            Emit(CombatEventKind.AbilityStarted, fighter);
        }

        /// <summary>Hazırlık bitti: mana ve bekleme ancak şimdi başlar, iptal edilen yetenek beklemeye girmez.</summary>
        private void Cast(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            if (!_settings.FreeMana) fighter.Mana = Math.Max(0, fighter.Mana - ability.ManaCost);
            fighter.Health = Math.Max(1, fighter.Health - ability.HealthCost);
            if (!ability.Channel) StartCooldown(fighter);
            fighter.Struck.Clear();
            fighter.HitIndex = 0;
            Enter(fighter, FighterPhase.Strike, ToTicks(ability.Strike));
            fighter.IsChannelling = ability.Channel;
            if (ability.Cleanses && fighter.EffectList.RemoveAll(e => e.Source != fighter.Id) > 0) Combine(fighter);
            if (ability.Heal > 0) HealBy(fighter, ability.Heal * fighter.CastingPower * fighter.Stats.HealPower);
            AddSelfEffect(fighter);
            Emit(CombatEventKind.AbilityCast, fighter);
        }

        private void AddSelfEffect(Fighter fighter) =>
            AddEffect(fighter, fighter.Casting.SelfEffect, fighter.Casting.Name, fighter.Id, fighter.Stats.BuffPower, fighter.CastingPower * fighter.Stats.HealPower);

        private void StartCooldown(Fighter fighter) =>
            fighter.Cooldowns[fighter.CastingKey] = (Tick, Tick + ToTicks(fighter.Casting.Cooldown / fighter.CastingRecharge));

        /// <summary>Açık yeteneğin bedelini alır ve turunu yeniler. Durdurulunca ya da bedel bitince toparlanmaya geçilir.</summary>
        private void AdvanceChannel(Fighter fighter)
        {
            if (fighter.Phase != FighterPhase.Strike || fighter.Casting == null || !fighter.Casting.Channel) return;
            AbilitySettings ability = fighter.Casting;
            double mana = _settings.FreeMana ? 0 : ability.ManaPerSecond / TicksPerSecond, health = ability.HealthPerSecond / TicksPerSecond;
            if (fighter.Mana < mana || health > 0 && fighter.Health - health < 1) fighter.IsChannelling = false;
            if (!fighter.IsChannelling)
            {
                fighter.PhaseEnd = Tick;
                return;
            }
            fighter.Mana -= mana;
            fighter.Health -= health;
            if (Tick < fighter.PhaseEnd) return;
            fighter.PhaseStart = Tick;
            fighter.PhaseEnd = Tick + ToTicks(ability.Strike);
            fighter.Struck.Clear();
            fighter.HitIndex = 0;
            AddSelfEffect(fighter);
        }

        /// <summary>Savaş dışında can ve mana yavaşça dolar. Uzaktan vurulmak ve vurmak da savaş sayılır.</summary>
        private void Rest(Fighter fighter)
        {
            fighter.IsResting = !fighter.InFight && Tick - fighter.LastHarmTick >= ToTicks(_settings.FightTime);
            if (!fighter.IsResting) return;
            HealBy(fighter, _settings.HealthRegenPerSecond / TicksPerSecond);
            fighter.Mana = Math.Min(MaxMana(fighter.Id), fighter.Mana + _settings.ManaRegenPerSecond / TicksPerSecond);
        }

        private void HealBy(Fighter fighter, double amount) =>
            fighter.Health = Math.Min(MaxHealth(fighter.Id), fighter.Health + amount);

        /// <summary>Yakındaki hedefleri uzak darbelerle aynı listeye ekler; hepsi birlikte çözülür.</summary>
        private void StrikeAbility(Fighter attacker)
        {
            AbilitySettings ability = attacker.Casting;
            if (!ability.StrikesNearby) return;
            if (ability.Damage > 0) attacker.RevealTick = Tick; // dönerek vuran çalıda da görünür
            int hits = Math.Max(1, ability.Hits), length = Math.Max(1, attacker.PhaseEnd - attacker.PhaseStart);
            int index = Math.Min(hits - 1, (Tick - attacker.PhaseStart) * hits / length);
            if (index != attacker.HitIndex) attacker.Struck.Clear();
            attacker.HitIndex = index;
            double reach = (ability.Shape == AbilityShape.Cone ? ability.Range : ability.Radius) * attacker.Stats.AreaSize;
            if (reach <= 0) return;
            foreach (Fighter target in _fighters)
            {
                if (!CanHarm(attacker.Id, target.Id) || !target.IsAlive || attacker.Struck.Contains(target.Id) || IsSafe(target)) continue;
                double dx = target.X - attacker.X, dz = target.Z - attacker.Z;
                if (dx * dx + dz * dz > reach * reach) continue;
                if (ability.Shape == AbilityShape.Cone && !Within(attacker, target.X, target.Z, ability.Arc)) continue;
                attacker.Struck.Add(target.Id);
                _ranged.Add(new RangedHit(ability, attacker.CastingPower, attacker.Id, target.Id, attacker.X, attacker.Z));
            }
        }

        private void ResolveAbility(RangedHit hit, Outcome outcome)
        {
            AbilitySettings ability = hit.Ability;
            Fighter attacker = _fighters[hit.Attacker], target = _fighters[hit.Target];
            if (ability.StartsFight) attacker.LastFightTick = target.LastFightTick = Tick;
            if (outcome != Outcome.Hit)
            {
                target.BlockMet = true;
                if (outcome == Outcome.Blocked) Spend(target, ability.BlockedCost * attacker.Stats.StaminaDamage * target.Stats.BlockedCost);
                else if (ability.StrikesNearby) Spend(attacker, _settings.DeflectDamage * target.Stats.StaminaDamage);
                Emit(outcome == Outcome.Blocked ? CombatEventKind.Blocked : CombatEventKind.Deflected, attacker, target);
                return;
            }

            bool finisher = ability.Type == DamageType.Melee && ability.StrikesNearby && target.Phase == FighterPhase.Exhausted;
            double scale = hit.Power * DamageScale(ability.Type, attacker), damage = ability.Damage * scale;
            if (finisher) damage = Math.Max(damage, _settings.FinisherDamage * attacker.Stats.FinisherDamage);
            else if (target.Phase == FighterPhase.Exhausted) damage *= attacker.Stats.ExhaustedDamage;
            if (ability.Type != DamageType.Poison) AddVenom(attacker, target, damage);
            damage *= ability.Type == DamageType.Poison ? target.Stats.PoisonTaken : target.Stats.DamageTaken * Taken(ability.Element, target);
            target.Health = Math.Max(0, target.Health - damage);
            if (ability.StartsFight) target.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
            if (ability.StaminaDamage > 0) Spend(target, ability.StaminaDamage * attacker.Stats.StaminaDamage);
            AddEffect(target, ability.TargetEffect, ability.Name, attacker.Id, 1, hit.Power * attacker.Stats.PoisonDamage);
            Emit(finisher ? CombatEventKind.Finisher : ability.Type == DamageType.Poison ? CombatEventKind.Poisoned : CombatEventKind.Hit, attacker, target);
            if (ability.Stagger > 0) Stagger(target, ability.Stagger);
            PushAway(target, ability.Push, hit);
        }

        /// <summary>Yalnız bu adımda sendeleyen itilir; darbeye dayanan yerinde kalır.</summary>
        private void PushAway(Fighter target, double distance, RangedHit hit)
        {
            if (target.Phase != FighterPhase.Staggered || target.PhaseStart != Tick) return;
            target.PushDistance = distance;
            target.PushDirection = Normalize(Math.Atan2(target.X - hit.FromX, target.Z - hit.FromZ) * 180 / Math.PI);
        }

        private static double DamageScale(DamageType type, Fighter attacker)
        {
            switch (type)
            {
                case DamageType.Projectile: return attacker.Stats.ProjectileDamage;
                case DamageType.Spell: return attacker.Stats.SpellDamage;
                case DamageType.Poison: return attacker.Stats.PoisonDamage;
                default: return attacker.Stats.MeleeDamage;
            }
        }

        private static bool IsUnstoppable(Fighter fighter)
        {
            if (fighter.Casting != null && fighter.Casting.Unstoppable) return true;
            foreach (ActiveEffect active in fighter.EffectList) if (active.Effect.Unstoppable) return true;
            return false;
        }

        private static double Taken(DamageElement element, Fighter target)
        {
            switch (element)
            {
                case DamageElement.Fire: return target.Stats.FireTaken;
                case DamageElement.Cold: return target.Stats.ColdTaken;
                case DamageElement.Lightning: return target.Stats.LightningTaken;
                default: return 1;
            }
        }

        // ---- süren etkiler

        /// <summary>Darbenin bıraktığı zehir. Üst üste biner ama tek darbeninkinin VenomStacks katını geçmez.</summary>
        private void AddVenom(Fighter attacker, Fighter target, double damage)
        {
            double add = damage * attacker.Stats.VenomShare / _settings.VenomTime;
            if (add <= 0) return;
            ActiveEffect old = target.EffectList.Find(e => e.Effect == _venom && e.Source == attacker.Id);
            double now = old == null ? 0 : old.Power;
            AddEffect(target, _venom, "Zehir", attacker.Id, 1, Math.Min(now + add, Math.Max(now, add * _settings.VenomStacks)));
        }

        /// <summary>Aynı etki üst üste binmez, süresi yenilenir.</summary>
        private void AddEffect(Fighter fighter, AbilityEffect effect, string name, int source, double scale, double power)
        {
            if (effect == null || effect.Duration <= 0 || !fighter.IsAlive) return;
            ActiveEffect active = fighter.EffectList.Find(e => e.Effect == effect && e.Source == source);
            if (active == null) fighter.EffectList.Add(active = new ActiveEffect(effect, name, source));
            active.Scale = scale;
            active.Power = power;
            active.StartTick = Tick;
            active.EndTick = Tick + ToTicks(effect.Duration);
            Combine(fighter);
        }

        private void AdvanceEffects(Fighter fighter)
        {
            if (fighter.EffectList.Count == 0) return;
            bool ended = false;
            for (int i = fighter.EffectList.Count - 1; i >= 0; i--)
            {
                ActiveEffect active = fighter.EffectList[i];
                if (Tick >= active.EndTick || !fighter.IsAlive)
                {
                    fighter.EffectList.RemoveAt(i);
                    ended = true;
                    continue;
                }
                if (active.Effect.HealPerSecond > 0) HealBy(fighter, active.Effect.HealPerSecond * active.Power / TicksPerSecond);
                if (active.Effect.DamagePerSecond <= 0) continue;
                fighter.Health = Math.Max(0, fighter.Health - active.Effect.DamagePerSecond * active.Power * fighter.Stats.PoisonTaken / TicksPerSecond);
                fighter.LastHarmTick = _fighters[active.Source].LastHarmTick = Tick;
                if ((Tick - active.StartTick) % DamageBeat == DamageBeat - 1)
                    _events.Add(new CombatEvent(Tick, CombatEventKind.Poisoned, active.Source, fighter.Id));
            }
            if (ended) Combine(fighter);
        }

        /// <summary>Kalıcı güçlendirmelerle süren etkileri birleştirir.</summary>
        private static void Combine(Fighter fighter)
        {
            FighterStats stats = fighter.BaseStats.Clone();
            foreach (ActiveEffect active in fighter.EffectList)
            {
                AbilityEffect e = active.Effect;
                double Scaled(double multiplier) => Math.Max(MinScale, 1 + (multiplier - 1) * active.Scale);
                stats.MoveSpeed *= Scaled(e.MoveSpeed);
                stats.AttackRate *= Scaled(e.AttackRate);
                stats.StaminaRegen *= Scaled(e.StaminaRegen);
                stats.DamageTaken *= Scaled(e.DamageTaken);
                double damage = Scaled(e.Damage);
                stats.MeleeDamage *= damage;
                stats.ProjectileDamage *= damage;
                stats.SpellDamage *= damage;
                stats.PoisonDamage *= damage;
                stats.FinisherDamage *= damage;
            }
            if (fighter.EffectList.Count > 0)
            {
                stats.MoveSpeed = Math.Max(MinScale, stats.MoveSpeed);
                stats.DamageTaken = Math.Max(MinScale, stats.DamageTaken);
            }
            fighter.Stats = stats;
        }
    }
}
