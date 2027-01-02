using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Ölüm Şövalyesi: hedefte biriken kemik kıymıkları, can çeken bağ ve kafes. Kıymık dövüşçüde süren bir etkidir (ağdan
    /// kendiliğinden geçer), yaratıkta saldıranın izidir. Bağı ve kafesi BoneField yürütür.
    /// </summary>
    public sealed partial class CombatSim
    {
        /// <summary>Kıymık etkisinin adı; ekranda sayısıyla yazılır.</summary>
        public const string SplinterName = "Kıymık";

        private readonly List<BoneHit> _bones = new List<BoneHit>();

        // ---- kıymıklar

        /// <summary>owner'ın bu hedefteki kıymıkları. Yaratıklarda target eksi sayıdır (~Id).</summary>
        public int Splinters(int owner, int target)
        {
            if (target >= 0) return SplintersIn(owner, target)?.Count ?? 0;
            return _traces.TryGetValue((owner, target), out Traces t) && Tick < t.SplinterEnd ? t.Splinters : 0;
        }

        private ActiveEffect SplintersIn(int owner, int target)
        {
            AbilityEffect splinter = _fighters[owner].Trait.Splinter;
            foreach (ActiveEffect e in _fighters[target].EffectList) if (e.Effect == splinter && e.Source == owner && Tick < e.EndTick) return e;
            return null;
        }

        /// <summary>Kıymık saplar: süre yenilenir, sayı üst sınırı geçmez.</summary>
        internal void AddSplinters(int owner, int target, int count)
        {
            TraitSettings trait = _fighters[owner].Trait;
            if (count <= 0 || IsMirror || trait.Kind != TraitKind.Bones) return;
            count = Math.Min(trait.SplinterMax, Splinters(owner, target) + count);
            if (target >= 0)
            {
                AddEffect(_fighters[target], trait.Splinter, SplinterName, owner, 1, count);
                return;
            }
            Traces t = TracesOf(owner, target);
            t.Splinters = count;
            t.SplinterEnd = Tick + ToTicks(trait.Splinter.Duration);
        }

        /// <summary>count kadarını düşürür; kalan süre değişmez.</summary>
        internal void DropSplinters(int owner, int target, int count = int.MaxValue)
        {
            int left = Splinters(owner, target) - count;
            if (target < 0)
            {
                if (!_traces.TryGetValue((owner, target), out Traces t)) return;
                t.Splinters = Math.Max(0, left);
                return;
            }
            ActiveEffect e = SplintersIn(owner, target);
            if (e == null) return;
            if (left > 0) e.Power = left;
            else
            {
                _fighters[target].EffectList.Remove(e);
                Combine(_fighters[target]);
            }
        }

        /// <summary>Bağ sürerken kıymıkların süresi durur; her tikte bir kez çağrılır.</summary>
        internal void HoldSplinters(int owner, int target)
        {
            if (Splinters(owner, target) == 0) return;
            if (target < 0) _traces[(owner, target)].SplinterEnd++;
            else SplintersIn(owner, target).EndTick++;
        }

        /// <summary>Üstünde kıymık olan yaratıklar.</summary>
        internal void ListSplintered(List<(int Owner, int Target)> to)
        {
            to.Clear();
            foreach (KeyValuePair<(int Attacker, int Target), Traces> t in _traces)
                if (t.Key.Target < 0 && t.Value.Splinters > 0 && Tick < t.Value.SplinterEnd) to.Add(t.Key);
        }

        /// <summary>Online, misafir: kendi kıymıklarının yaratıktaki sayısını oda sahibi bildirir.</summary>
        public void MirrorSplinters(int owner, int creature, int count)
        {
            if (count == 0 && Splinters(owner, creature) == 0) return;
            Traces t = TracesOf(owner, creature);
            t.Splinters = count;
            t.SplinterEnd = Tick + TicksPerSecond; // sonraki durumlar yeniler
        }

        // ---- bağ

        /// <summary>Bu yetenek sürerken sahibi birine bağlı durur.</summary>
        private static bool Bonds(Fighter fighter) =>
            fighter.Phase == FighterPhase.Strike && fighter.Casting != null && (fighter.Casting.Bond.Kind == BondKind.Drain || fighter.Casting.Bond.Kind == BondKind.Feast);

        /// <summary>Bağın kurulması; yalnız burada bloklanır. Yaratık bloklamaz.</summary>
        internal bool Latch(int owner, int target)
        {
            Fighter attacker = _fighters[owner];
            if (target < 0) return true;
            Fighter foe = _fighters[target];
            if (!CanBeHit(target)) return false;
            attacker.LastHarmTick = foe.LastHarmTick = Tick;
            Outcome outcome = attacker.Casting.CanBeBlocked ? Judge(foe, attacker.X, attacker.Z) : Outcome.Hit;
            if (outcome != Outcome.Hit)
            {
                ResolveAbility(new RangedHit(attacker.Casting, attacker.CastingPower, owner, target, attacker.X, attacker.Z), outcome);
                return false;
            }
            if (attacker.Casting.StartsFight) attacker.LastFightTick = foe.LastFightTick = Tick;
            Emit(CombatEventKind.Tethered, attacker, foe);
            return true;
        }

        internal void SetBonds(int owner, IReadOnlyList<int> targets)
        {
            List<int> bonds = _fighters[owner].BondList;
            bonds.Clear();
            bonds.AddRange(targets);
        }

        /// <summary>Bağlı olduğuna bakar; yürürken de yüzü ondadır.</summary>
        internal void Face(int owner, double x, double z)
        {
            Fighter fighter = _fighters[owner];
            if (x == fighter.X && z == fighter.Z) return;
            fighter.Facing = fighter.ActionDirection = Normalize(Math.Atan2(x - fighter.X, z - fighter.Z) * 180 / Math.PI);
        }

        /// <summary>Bağ bitti ya da koptu: sıradaki adımda toparlanmaya geçer.</summary>
        internal void EndBond(int owner)
        {
            Fighter fighter = _fighters[owner];
            fighter.BondList.Clear();
            fighter.IsChannelling = false;
            fighter.PhaseEnd = Math.Min(fighter.PhaseEnd, Tick);
        }

        // ---- kafes

        /// <summary>Kafes, çıktığı yerde durur; sahibi ölünce kalkar.</summary>
        private void RaiseCage(Fighter fighter)
        {
            AbilitySettings ability = fighter.Casting;
            if (ability.Cage.Time <= 0) return;
            CastPoint(fighter.Id, out double x, out double z, out _, out _);
            fighter.Cage = ability;
            fighter.CageX = x;
            fighter.CageZ = z;
            fighter.CageRadius = ability.Radius * fighter.Stats.AreaSize;
            fighter.CagePower = fighter.CastingPower;
            fighter.CageStart = Tick;
            fighter.CageEnd = Tick + ToTicks(ability.Cage.Time);
        }

        /// <summary>Nokta, bu dövüşçünün ayakta duran kafesinin içinde mi?</summary>
        public bool InCage(int owner, double x, double z)
        {
            Fighter f = _fighters[owner];
            return f.HasCage(Tick) && (x - f.CageX) * (x - f.CageX) + (z - f.CageZ) * (z - f.CageZ) <= f.CageRadius * f.CageRadius;
        }

        /// <summary>Kafesinin içindeki sahibine verdiği etki; kısa aralıkla yenilenir.</summary>
        internal void Embolden(int owner)
        {
            Fighter f = _fighters[owner];
            AddEffect(f, f.Cage.SelfEffect, f.Cage.Name, owner, f.Stats.BuffPower, 1);
        }

        // ---- işleyenler

        /// <summary>Bağ ve kafes hasarı: yetenek gücüyle ve büyü hasarıyla büyür.</summary>
        public double BoneDamage(int owner, double amount, double power) => amount * power * DamageScale(DamageType.Spell, _fighters[owner]) * Fervour(_fighters[owner]);

        internal void Report(BoneHit hit) => _bones.Add(hit);

        /// <summary>Harita, yaratığa gerçekten işleyen hasarı bildirir: canı ve kıymığı verir.</summary>
        public void Sapped(BoneHit hit)
        {
            Fighter owner = _fighters[hit.Owner];
            if (IsMirror) return;
            if (owner.IsAlive && owner.Health > 0) HealBy(owner, hit.Damage * hit.Heal * owner.Stats.HealPower);
            owner.LastHarmTick = Tick;
            AddSplinters(hit.Owner, hit.Target, hit.Splinters);
        }

        /// <summary>Önce bütün hasarlar, sonra canlar: karşılıklı can çekenlerin numarası sonucu değiştirmez, ölen iyileşip kurtulamaz.</summary>
        private void ResolveBones()
        {
            if (_bones.Count == 0) return;
            var heals = new double[_fighters.Count];
            foreach (BoneHit hit in _bones)
            {
                Fighter attacker = _fighters[hit.Owner], target = _fighters[hit.Target];
                if (!target.IsAlive || !CanHarm(hit.Owner, hit.Target)) continue;
                attacker.LastHarmTick = target.LastHarmTick = Tick;
                if (hit.Ability.StartsFight) attacker.LastFightTick = target.LastFightTick = Tick;
                if (hit.Damage > 0)
                {
                    double damage = Harm(target, hit.Damage * target.Stats.DamageTaken);
                    CountHarm(attacker, target);
                    heals[hit.Owner] += damage * hit.Heal * attacker.Stats.HealPower;
                    if (target.IsAsleep) Enter(target, FighterPhase.Free, 0);
                    if (hit.Ability.StartsFight) target.RunReadyTick = Tick + ToTicks(_settings.RunBlockedTime);
                    Emit(CombatEventKind.Hit, attacker, target);
                }
                AddSplinters(hit.Owner, hit.Target, hit.Splinters);
                if (hit.Effect > 0) AddEffect(target, hit.Ability.TargetEffect, hit.Ability.Name, hit.Owner, hit.Effect, 1);
            }
            for (int i = 0; i < heals.Length; i++) if (heals[i] > 0 && _fighters[i].IsAlive && _fighters[i].Health > 0) HealBy(_fighters[i], heals[i]);
            _bones.Clear();
        }
    }
}
