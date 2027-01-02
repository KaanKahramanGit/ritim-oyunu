using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Yetenekler ve süren etkiler.</summary>
    public sealed partial class CombatSim
    {
        /// <summary>Yavaşlatma ve hasar azaltma hiçbir birleşimde bunun altına inmez.</summary>
        private const double MinScale = 0.2;

        /// <summary>Dövüşçünün tuşlarındaki yetenekler. Süren hamleyi ve beklemeleri değiştirmez.</summary>
        /// <param name="trait">Karakterin hep işleyen özelliği; yoksa null.</param>
        public void SetAbilities(int id, IReadOnlyList<AbilitySlot> slots, TraitSettings trait = null)
        {
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            var copy = new AbilitySlot[slots.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = slots[i];
            _fighters[id].Slots = copy;
            SetTrait(_fighters[id], trait);
        }

        public int AbilityCount(int id) => _fighters[id].Slots.Length;
        /// <summary>Tuştaki yetenek; dönüşmüşse o bedenin yeteneği.</summary>
        public AbilitySlot Ability(int id, int slot) => _fighters[id].Slots[slot].In(_fighters[id].Form);

        /// <summary>Kalan bekleme, saniye.</summary>
        public double CooldownLeft(int id, int slot) =>
            _fighters[id].Cooldowns.TryGetValue(Ability(id, slot).Key, out (int Start, int End) c)
                ? Math.Max(0, c.End - Tick) / (double)TicksPerSecond : 0;

        /// <summary>Beklemenin kalan oranı: 1 yeni başladı, 0 hazır.</summary>
        public double CooldownFraction(int id, int slot) =>
            _fighters[id].Cooldowns.TryGetValue(Ability(id, slot).Key, out (int Start, int End) c) && c.End > Tick
                ? (c.End - Tick) / (double)Math.Max(1, c.End - c.Start) : 0;

        /// <summary>Tuş açık, beklemesi bitmiş ve manası yetiyor mu?</summary>
        public bool IsReady(int id, int slot)
        {
            Fighter fighter = _fighters[id];
            if (slot < 0 || slot >= fighter.Slots.Length || !fighter.Slots[slot].Open || CooldownLeft(id, slot) > 0) return false;
            return CanPay(fighter, Ability(id, slot).Ability);
        }

        /// <summary>Tek vuruşun, hedefin zırhından önceki hasarı.</summary>
        public double AbilityDamage(int id, int slot)
        {
            AbilitySlot s = Ability(id, slot);
            return AbilityDamage(id, s.Ability, s.Power);
        }

        /// <summary>Atanın güçlendirmeleriyle, hedefin zırhından önceki hasar. Yaratıklara da bu kadar vurur.</summary>
        public double AbilityDamage(int id, AbilitySettings ability, double power) => ability.Damage * power * DamageScale(ability.Type, _fighters[id]) * Fervour(_fighters[id]);

        /// <summary>Bir kullanışta verdiği toplam can.</summary>
        public double AbilityHeal(int id, int slot)
        {
            AbilitySlot s = Ability(id, slot);
            return (s.Ability.Heal + s.Ability.SelfEffect.HealPerSecond * s.Ability.SelfEffect.Duration) * s.Power * _fighters[id].Stats.HealPower;
        }

        private void StartAbility(Fighter fighter)
        {
            if (!IsReady(fighter.Id, fighter.PressSlot)) return;
            AbilitySlot slot = Ability(fighter.Id, fighter.PressSlot);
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

        /// <summary>
        /// Sendelerken basılan kurtuluş yeteneği hemen çıkar: hazırlığı olsaydı iptal edilip bedelsiz kurtulunurdu. Bedel ve bekleme işler.
        /// </summary>
        private void TryBreakFree(Fighter fighter)
        {
            if (fighter.Phase != FighterPhase.Staggered || fighter.IsAsleep || fighter.Stamina <= 0) return;
            if (fighter.Pressed != CombatAction.Ability || Tick - fighter.PressTick > ToTicks(_settings.InputMemory)) return;
            if (!IsReady(fighter.Id, fighter.PressSlot) || !Ability(fighter.Id, fighter.PressSlot).Ability.Frees) return;
            fighter.PressTick = Fighter.Never;
            fighter.PushDistance = 0;
            StartAbility(fighter);
            Cast(fighter);
        }

        /// <summary>Hazırlık bitti: mana ve bekleme ancak şimdi başlar, iptal edilen yetenek beklemeye girmez.</summary>
        private void Cast(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            if (!_settings.FreeMana) fighter.Mana = Math.Max(0, fighter.Mana - ability.ManaCost);
            fighter.Health = Math.Max(1, fighter.Health - HealthCostOf(fighter, ability));
            if (!ability.Channel) StartCooldown(fighter);
            fighter.Struck.Clear();
            fighter.HitIndex = 0;
            CarryRune(fighter, ability.Element);
            Enter(fighter, FighterPhase.Strike, ToTicks(ability.Strike));
            fighter.IsChannelling = ability.Channel;
            if (ability.Cleanses || ability.Frees) // içinde durulan alan etkisini kendi vuruşunda yeniden bırakır
            {
                fighter.Gas.Clear();
                if (fighter.EffectList.RemoveAll(e => e.Source != fighter.Id && (e.Name == SplinterName ? ability.Frees : IsHarmful(e.Effect))) > 0) Combine(fighter);
            }
            fighter.BondTick = ability.Bond.Kind == BondKind.None ? Fighter.Never : Tick;
            RaiseCage(fighter);
            Help(fighter, true);
            Emit(CombatEventKind.AbilityCast, fighter);
        }

        /// <summary>Dostun verdiği güç değil, rakibin bıraktığı zehir ya da yavaşlatma.</summary>
        public static bool IsHarmful(AbilityEffect e) => e.DamagePerSecond > 0 || e.MoveSpeed < 1 || e.AttackRate < 1 || e.Damage < 1 || e.DamageTaken > 1 || e.StaminaRegen < 1;

        /// <summary>Yeteneğin canını ve gücünü verir: kendine ve AllyRadius içindeki dostlara. Misafirde dostlara işlemez, onları oda sahibi bildirir.</summary>
        private void Help(Fighter fighter, bool isCast)
        {
            AbilitySettings ability = fighter.Casting;
            double heal = ability.Heal * fighter.CastingPower * fighter.Stats.HealPower, buff = fighter.Stats.BuffPower, power = fighter.CastingPower * fighter.Stats.HealPower;
            double reach = ability.AllyRadius * fighter.Stats.AreaSize;
            foreach (Fighter ally in _fighters)
            {
                if (ally != fighter)
                {
                    double dx = ally.X - fighter.X, dz = ally.Z - fighter.Z;
                    if (ability.AllyRadius <= 0 || IsMirror || !ally.IsPresent || !ally.IsAlive || !AreFriends(ally, fighter) || dx * dx + dz * dz > reach * reach) continue;
                }
                if (heal > 0) HealBy(ally, heal);
                if (ally == fighter && isCast)
                {
                    CastTrait(fighter);
                    if (TryTransform(fighter)) continue; // dönüşüm kendi etkisinin yerine geçer
                }
                AddEffect(ally, ability.SelfEffect, ability.Name, fighter.Id, buff, power);
            }
        }

        /// <summary>Üstünde birikmiş zehir sayısı: her zehirli yetenek bir kat, hepsi birlikte işler.</summary>
        public int PoisonStacks(int id)
        {
            int count = 0;
            foreach (ActiveEffect active in _fighters[id].EffectList) if (active.Effect.DamagePerSecond > 0) count++;
            return count;
        }

        private void StartCooldown(Fighter fighter) =>
            fighter.Cooldowns[fighter.CastingKey] = (Tick, Tick + ToTicks(fighter.Casting.Cooldown / fighter.CastingRecharge));

        /// <summary>Açık yeteneğin bedelini alır ve turunu yeniler. Durdurulunca ya da bedel bitince toparlanmaya geçilir.</summary>
        private void AdvanceChannel(Fighter fighter)
        {
            if (fighter.Phase != FighterPhase.Strike || fighter.Casting == null || !fighter.Casting.Channel) return;
            AbilitySettings ability = fighter.Casting;
            double mana = _settings.FreeMana ? 0 : ability.ManaPerSecond / TicksPerSecond, health = ability.HealthPerSecond / TicksPerSecond;
            bool turn = Tick >= fighter.PhaseEnd;
            if (turn && ability.Pulse && !_settings.FreeMana) mana += ability.ManaCost;
            if (fighter.Mana < mana || health > 0 && fighter.Health - health < 1) fighter.IsChannelling = false;
            if (!fighter.IsChannelling)
            {
                fighter.PhaseEnd = Tick;
                return;
            }
            fighter.Mana -= mana;
            fighter.Health -= health;
            if (!turn) return;
            fighter.PhaseStart = Tick;
            fighter.PhaseEnd = Tick + ToTicks(ability.Strike);
            fighter.Struck.Clear();
            fighter.HitIndex = 0;
            Help(fighter, false);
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
            if (!ability.StrikesNearby || ability.Pulse && Tick != attacker.PhaseStart) return;
            if (ability.Harms) attacker.RevealTick = Tick; // dönerek vuran çalıda da görünür
            int hits = Math.Max(1, ability.Hits), length = Math.Max(1, attacker.PhaseEnd - attacker.PhaseStart);
            int index = Math.Min(hits - 1, (Tick - attacker.PhaseStart) * hits / length);
            if (index != attacker.HitIndex) attacker.Struck.Clear();
            attacker.HitIndex = index;
            double reach = (ability.Shape == AbilityShape.Cone ? ability.Range : ability.Radius) * attacker.Stats.AreaSize;
            if (ability.Spreads) reach *= Math.Min(1, (Tick - attacker.PhaseStart + 1.0) / length);
            if (reach <= 0) return;
            CastPoint(attacker.Id, out double x, out double z, out double direction, out _);
            foreach (Fighter target in _fighters)
            {
                if (!CanHarm(attacker.Id, target.Id) || !target.IsAlive || attacker.Struck.Contains(target.Id) || IsSafe(target)) continue;
                double dx = target.X - x, dz = target.Z - z;
                if (dx * dx + dz * dz > reach * reach) continue;
                if (ability.Shape == AbilityShape.Cone && !Within(x, z, direction, target.X, target.Z, ability.Arc)) continue;
                attacker.Struck.Add(target.Id);
                _ranged.Add(new RangedHit(ability, attacker.CastingPower, attacker.Id, target.Id, x, z));
            }
        }

        private void ResolveAbility(RangedHit hit, Outcome outcome)
        {
            AbilitySettings ability = hit.Ability;
            Fighter attacker = _fighters[hit.Attacker], target = _fighters[hit.Target];
            if (ability.StartsFight) attacker.LastFightTick = target.LastFightTick = Tick;
            if (outcome == Outcome.Guarded)
            {
                target.GuardUsed = true;
                Emit(CombatEventKind.Blocked, attacker, target);
                return;
            }
            if (outcome == Outcome.Deflected) GrantDiscount(target);
            if (outcome != Outcome.Hit)
            {
                target.BlockMet = true;
                Absorb(target, attacker, ability.Damage * hit.Power * DamageScale(ability.Type, attacker), outcome == Outcome.Deflected, ability.Type == DamageType.Melee && ability.StrikesNearby);
                if (outcome == Outcome.Blocked) Spend(target, ability.BlockedCost * attacker.Stats.StaminaDamage * target.Stats.BlockedCost);
                else if (ability.StrikesNearby)
                {
                    if (target.IsCounterReady) _counters.Add((target, attacker));
                    Spend(attacker, _settings.DeflectDamage * target.Stats.StaminaDamage);
                }
                Emit(outcome == Outcome.Blocked ? CombatEventKind.Blocked : CombatEventKind.Deflected, attacker, target);
                return;
            }

            bool finisher = ability.Type == DamageType.Melee && ability.StrikesNearby && target.Phase == FighterPhase.Exhausted;
            double scale = hit.Power * DamageScale(ability.Type, attacker) * Fervour(attacker), damage = ability.Damage * scale + BreakSeal(attacker.Id, target.Id, ability, hit.Power);
            if (finisher) damage = Math.Max(damage, _settings.FinisherDamage * attacker.Stats.FinisherDamage);
            else if (target.Phase == FighterPhase.Exhausted) damage *= attacker.Stats.ExhaustedDamage;
            if (ability.Type != DamageType.Poison) AddVenom(attacker, target, damage);
            bool gas = ability.Type == DamageType.Poison && ability.Hits > 1; // yerde duran zehir
            if (gas) Breathe(attacker, target, ability, damage, ability.Interval);
            else
            {
                damage *= ability.Type == DamageType.Poison ? target.Stats.PoisonTaken : target.Stats.DamageTaken * Taken(ability.Element, target);
                Harm(target, damage);
                if (damage > 0) CountHarm(attacker, target);
                Dealt(attacker.Id, target.Id, damage, ability);
            }
            if (ability.StartsFight) target.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
            if (ability.StaminaDamage > 0) Spend(target, ability.StaminaDamage * attacker.Stats.StaminaDamage);
            AddEffect(target, ability.TargetEffect, ability.Name, attacker.Id, 1, hit.Power * attacker.Stats.PoisonDamage);
            if (!gas) Emit(finisher ? CombatEventKind.Finisher : ability.Type == DamageType.Poison ? CombatEventKind.Poisoned : CombatEventKind.Hit, attacker, target);
            Daze(target, ability);
            PushAway(target, ability.Push, hit);
        }

        /// <summary>Yalnız bu adımda sendeleyen itilir ya da çekilir; darbeye dayanan yerinde kalır. Çekilen, atanın arkasına geçmez.</summary>
        private void PushAway(Fighter target, double distance, RangedHit hit)
        {
            if (target.Phase != FighterPhase.Staggered || target.PhaseStart != Tick) return;
            double dx = target.X - hit.FromX, dz = target.Z - hit.FromZ, away = Math.Atan2(dx, dz) * 180 / Math.PI;
            bool pull = distance < 0;
            target.PushDistance = pull ? Math.Min(-distance, Math.Max(0, Math.Sqrt(dx * dx + dz * dz) - _settings.PullGap)) : distance;
            target.PushDirection = Normalize(pull ? away + 180 : away);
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

        /// <summary>
        /// Gaza değdi. Hasar hemen değil sıradaki zehir vuruşunda işler: aynı oyuncunun üst üste binen bulutları ve bir vuruş
        /// arasındaki dokunuşları tek sayılır, en serti geçerlidir.
        /// </summary>
        private void Breathe(Fighter attacker, Fighter target, object gas, double damage, double interval)
        {
            target.RevealTick = Tick;
            damage *= Math.Max(1, _settings.PoisonBeat / Math.Max(1.0 / TicksPerSecond, interval));
            int i = target.Gas.FindIndex(g => g.Source == attacker.Id && g.Gas == gas);
            if (i < 0) target.Gas.Add((attacker.Id, gas, damage));
            else if (damage > target.Gas[i].Damage) target.Gas[i] = (attacker.Id, gas, damage);
        }

        /// <summary>
        /// Süren etkileri yürütür. Zehirlerin hepsi dünya saatinin aynı tikinde, tek hasar olarak işler; araya düşen tiklerde can
        /// azalmaz. Misafirde zehir işlemez: canı oda sahibi bildirir.
        /// </summary>
        private void AdvanceEffects(Fighter fighter)
        {
            AdvanceTrait(fighter);
            AdvanceFlasks(fighter);
            if (fighter.EffectList.Count == 0 && fighter.Gas.Count == 0) return;
            int beat = Math.Max(1, ToTicks(_settings.PoisonBeat)), source = -1;
            bool ended = false, bites = Tick % beat == 0 && !IsMirror && fighter.IsAlive;
            double poison = 0;
            for (int i = fighter.EffectList.Count - 1; i >= 0; i--)
            {
                ActiveEffect active = fighter.EffectList[i];
                if (bites && active.Effect.DamagePerSecond > 0) // bittiği tik de sayılır; yoksa son vuruş kaybolabilir
                {
                    poison += active.Effect.DamagePerSecond * active.Power * beat / TicksPerSecond;
                    source = active.Source;
                    _fighters[source].LastHarmTick = Tick;
                }
                if (Tick >= active.EndTick || !fighter.IsAlive)
                {
                    fighter.EffectList.RemoveAt(i);
                    ended = true;
                    continue;
                }
                if (active.Effect.HealPerSecond > 0) HealBy(fighter, active.Effect.HealPerSecond * active.Power / TicksPerSecond);
            }
            if (bites)
            {
                foreach ((int Source, object Gas, double Damage) gas in fighter.Gas)
                {
                    poison += gas.Damage;
                    source = gas.Source;
                }
                fighter.Gas.Clear();
            }
            if (source >= 0)
            {
                Harm(fighter, poison * _settings.PoisonOnPlayers * fighter.Stats.PoisonTaken);
                fighter.LastHarmTick = Tick;
                fighter.LastHurtBy = source;
                if (fighter.IsAsleep) Enter(fighter, FighterPhase.Free, 0);
                _events.Add(new CombatEvent(Tick, CombatEventKind.Poisoned, source, fighter.Id));
            }
            if (ended) Combine(fighter);
        }

        /// <summary>Kalıcı güçlendirmelerle süren etkileri birleştirir.</summary>
        private static void Combine(Fighter fighter)
        {
            FighterStats stats = fighter.BaseStats.Clone();
            bool lasting = fighter.Lasting != null;
            foreach (ActiveEffect active in fighter.EffectList)
            {
                Mix(active.Effect, active.Scale);
                if (lasting && active.Effect == fighter.Lasting.SelfEffect) lasting = false; // güçlü hali sürüyor
            }
            if (lasting) Mix(fighter.Lasting.Lasting, 1);
            AddBalance(fighter, stats);

            void Mix(AbilityEffect e, double scale)
            {
                double Scaled(double multiplier) => Math.Max(MinScale, 1 + (multiplier - 1) * scale);
                stats.MoveSpeed *= Scaled(e.MoveSpeed);
                stats.AttackRate *= Scaled(e.AttackRate);
                stats.StaminaRegen *= Scaled(e.StaminaRegen);
                stats.DamageTaken *= Scaled(e.DamageTaken);
                double damage = Scaled(e.Damage);
                stats.MeleeDamage *= damage;
                stats.ProjectileDamage *= damage;
                stats.SpellDamage *= damage * (1 + e.SpellBonus * scale);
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
