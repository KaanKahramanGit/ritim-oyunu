using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Seçkin yaratığın modları. Her bölge elementinin ikisi vardır.</summary>
    [Flags]
    public enum CreatureMods
    {
        None = 0,
        /// <summary>Buz: geçtiği yer üşütür ve yavaşlatır.</summary>
        FrostTrail = 1,
        /// <summary>Buz: ölünce kısa süre sonra buz patlar.</summary>
        Brittle = 2,
        /// <summary>Yıldırım: gördüğü oyuncuların olduğu yere yıldırım indirir.</summary>
        StormCaller = 4,
        /// <summary>Yıldırım: canından önce kalkanı gider, vurulmazsa dolar.</summary>
        Shielded = 8,
        /// <summary>Ateş: geçtiği yer yanar.</summary>
        FireTrail = 16,
        /// <summary>Ateş: öldükten biraz sonra patlar.</summary>
        Molten = 32,
        /// <summary>Karanlık: yakınında ölen her yaratıkla güçlenir.</summary>
        SoulEater = 64,
        /// <summary>Karanlık: oyuncuya verdiği hasarla iyileşir.</summary>
        Bloodthirsty = 128
    }

    /// <summary>Darbenin elementi; sırası dövüş kurallarındaki DamageElement ile aynıdır.</summary>
    public enum AttackElement { None, Fire, Cold, Lightning }

    /// <summary>Seçkin yaratıkların bütün sayıları; başlangıç değerleridir.</summary>
    [Serializable]
    public sealed class EliteSettings
    {
        /// <summary>Bölge zorluğu 1-5 için seçkin doğma ihtimali ve mod sayısı.</summary>
        public float[] Chance = { 0, 0, 0.05f, 0.08f, 0.12f };
        public int[] Count = { 0, 0, 1, 2, 3 };
        /// <summary>Her mod canını bu pay kadar artırır.</summary>
        public float HealthPerMod = 0.35f;

        /// <summary>İz bırakan yaratık bu kadar yürüyünce yeni leke düşer.</summary>
        public float TrailStep = 2.4f;
        public CreatureAttack FrostPatch = new CreatureAttack { Name = "Buz İzi", Shape = AttackShape.Slam, Radius = 1.8f, Windup = 0.5f, Damage = 1, Element = AttackElement.Cold, Lasts = 5, Beat = 0.5f, Chill = 1 };
        public CreatureAttack FirePatch = new CreatureAttack { Name = "Alev İzi", Shape = AttackShape.Slam, Radius = 1.8f, Windup = 0.5f, Damage = 3, Element = AttackElement.Fire, Lasts = 5, Beat = 0.5f };
        public CreatureAttack IceBurst = new CreatureAttack { Name = "Kırılgan", Shape = AttackShape.Slam, IsSkill = true, Radius = 4.5f, Windup = 1.5f, Damage = 12, Element = AttackElement.Cold, Chill = 2 };
        public CreatureAttack MoltenBurst = new CreatureAttack { Name = "Erimiş", Shape = AttackShape.Slam, IsSkill = true, Radius = 5.5f, Windup = 3, Damage = 20, Element = AttackElement.Fire };
        /// <summary>MaxRange: bu kadar yakındaki her oyuncuya; Cooldown: iki yıldırımın arası.</summary>
        public CreatureAttack Bolt = new CreatureAttack { Name = "Fırtına", Shape = AttackShape.Slam, IsSkill = true, Radius = 2.4f, Windup = 1.2f, Damage = 12, MaxRange = 24, Cooldown = 5, Element = AttackElement.Lightning };

        /// <summary>Kalkanın en çok cana oranı; son darbeden ShieldDelay sonra saniyede bu payı kadar dolar.</summary>
        public float ShieldShare = 0.5f, ShieldDelay = 4, ShieldRefill = 0.25f;
        public float SoulRange = 14, SoulMight = 0.1f, SoulHeal = 0.1f;
        public int MaxSouls = 5;
        /// <summary>Kan Emen, verdiği hasarın bu katı kadar iyileşir.</summary>
        public float LeechScale = 3;

        /// <summary>Ganimet: her mod nadirlik şansına bunu ekler; düşürme ihtimali DropScale katıdır.</summary>
        public float LuckPerMod = 0.3f, DropScale = 3;

        // Ağdaki sıraları; yenisi sona eklenir
        internal CreatureAttack[] Attacks => new[] { FrostPatch, FirePatch, IceBurst, MoltenBurst, Bolt };
    }

    /// <summary>Seçkin yaratıklar: modların çekilmesi ve etkileri. Tehlikeleri öteki saldırılar gibi önce yerde görünür.</summary>
    public sealed partial class CreatureSim
    {
        private const int EliteAttack = 100; // Ağda mod saldırılarının numarası buradan başlar

        /// <summary>Deneme alanındakilerin taşıdığı modlar.</summary>
        public CreatureMods TrialMods { get; private set; }

        public static int ModCount(CreatureMods mods)
        {
            int count = 0;
            for (int left = (int)mods; left != 0; left &= left - 1) count++;
            return count;
        }

        /// <summary>Deneme: alandaki herkese bu modları verir; canlar dolar.</summary>
        public void SetTrialMods(CreatureMods mods)
        {
            TrialMods = mods;
            foreach (Creature c in _trials) if (c.IsAlive) ResetTrial(c);
        }

        /// <summary>Kan Emen'in darbesi oyuncuya işledi.</summary>
        public void Feed(Creature c, float dealt)
        {
            if (c.IsAlive && (c.Mods & CreatureMods.Bloodthirsty) != 0) c.Health = Math.Min(c.MaxHealth, c.Health + dealt * _set.Elite.LeechScale);
        }

        private CreatureMods RollMods(Creature c)
        {
            if (c.Clan.ModPool == CreatureMods.None || c.Clan.IsBoss || IsBoss(c)) return CreatureMods.None;
            EliteSettings e = _set.Elite;
            if (Next() >= TierOf(e.Chance, c.Clan)) return CreatureMods.None;
            int count = e.Count[Math.Max(0, Math.Min(e.Count.Length - 1, c.Clan.Tier - 1))];
            CreatureMods left = c.Clan.ModPool, mods = CreatureMods.None;
            while (count-- > 0 && left != CreatureMods.None)
            {
                int pick = (int)(Next() * ModCount(left)), bits = (int)left;
                while (pick-- > 0) bits &= bits - 1;
                var mod = (CreatureMods)(bits & -bits);
                mods |= mod; left &= ~mod;
                if (mod == CreatureMods.Brittle) left &= ~CreatureMods.Molten; // iki ölüm patlaması birden olmaz
                if (mod == CreatureMods.Molten) left &= ~CreatureMods.Brittle;
            }
            return mods;
        }

        private void SetMods(Creature c, CreatureMods mods)
        {
            c.Mods = mods; c.Souls = 0; c.NextBolt = 0; c.TrailX = c.X; c.TrailY = c.Y;
            c.MaxHealth *= 1 + _set.Elite.HealthPerMod * ModCount(mods);
            c.Health = Math.Max(1, c.MaxHealth); c.Shield = ShieldOf(c);
        }

        private float ShieldOf(Creature c) => (c.Mods & CreatureMods.Shielded) != 0 ? c.MaxHealth * _set.Elite.ShieldShare : 0;

        private void StepElite(Creature c)
        {
            EliteSettings e = _set.Elite;
            if (c.Shield < ShieldOf(c) && Tick >= c.HurtAt + Ticks(e.ShieldDelay)) c.Shield = Math.Min(ShieldOf(c), c.Shield + ShieldOf(c) * e.ShieldRefill * _step);
            if (!c.IsSolid || !(c.IsFighting || c.IsTrial && TrialsFight)) { c.TrailX = c.X; c.TrailY = c.Y; return; }
            if ((c.Mods & (CreatureMods.FrostTrail | CreatureMods.FireTrail)) != 0 && Distance(c.X, c.Y, c.TrailX, c.TrailY) >= e.TrailStep)
            {
                bool both = (c.Mods & CreatureMods.FrostTrail) != 0 && (c.Mods & CreatureMods.FireTrail) != 0;
                c.TrailFlip = !c.TrailFlip;
                AddZone(c, (c.Mods & CreatureMods.FrostTrail) != 0 && (!both || c.TrailFlip) ? e.FrostPatch : e.FirePatch, c.TrailX, c.TrailY);
                c.TrailX = c.X; c.TrailY = c.Y;
            }
            if ((c.Mods & CreatureMods.StormCaller) == 0) return;
            if (c.NextBolt == 0) c.NextBolt = Tick + Ticks(e.Bolt.Cooldown * 0.4f); // dövüşün başında hemen inmez
            if (Tick < c.NextBolt) return;
            c.NextBolt = Tick + Ticks(e.Bolt.Cooldown);
            for (int i = 0; i < _targets.Count; i++)
                if (Preys(c, i) && !_targets[i].IsHidden && To(c, i) <= e.Bolt.MaxRange) AddZone(c, e.Bolt, _targets[i].X, _targets[i].Y);
        }

        private void AddZone(Creature c, CreatureAttack a, float x, float y) => AddZone(c, a, x, y, a.Radius, 0);

        /// <summary>Ölüm patlamaları ve yakındaki Ruh Yiyenlerin güçlenmesi.</summary>
        private void EliteDeath(Creature dead)
        {
            EliteSettings e = _set.Elite;
            if ((dead.Mods & CreatureMods.Brittle) != 0) AddZone(dead, e.IceBurst, dead.X, dead.Y);
            if ((dead.Mods & CreatureMods.Molten) != 0) AddZone(dead, e.MoltenBurst, dead.X, dead.Y);
            foreach (Creature c in _creatures)
            {
                if ((c.Mods & CreatureMods.SoulEater) == 0 || !c.IsAlive || c.Souls >= e.MaxSouls || Distance(c.X, c.Y, dead.X, dead.Y) > e.SoulRange) continue;
                c.Souls++; c.SoulMight = e.SoulMight;
                c.Health = Math.Min(c.MaxHealth, c.Health + c.MaxHealth * e.SoulHeal);
            }
        }

        private int AttackNumber(Creature c, CreatureAttack a)
        {
            int own = Array.IndexOf(ArmsOf(c).Attacks, a);
            return own >= 0 ? own : EliteAttack + Array.IndexOf(_set.Elite.Attacks, a);
        }

        /// <returns>Böyle bir saldırı yoksa null.</returns>
        private CreatureAttack AttackOf(Creature c, int number)
        {
            CreatureAttack[] from = number >= EliteAttack ? _set.Elite.Attacks : ArmsOf(c).Attacks;
            int i = number >= EliteAttack ? number - EliteAttack : number;
            return i >= 0 && i < from.Length ? from[i] : null;
        }
    }
}
