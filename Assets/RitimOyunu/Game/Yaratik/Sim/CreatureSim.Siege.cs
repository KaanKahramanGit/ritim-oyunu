using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Kuşatanın önündeki yapı: sur parçası, kapı ya da ana bina.</summary>
    public struct SiegeSpot { public int Id; public float X, Y, Radius; }

    /// <summary>Kuşatılan base'in yapıları. Haritanın kuralları verir.</summary>
    public interface ISiegeWorks
    {
        /// <summary>Buradan base'in ortasına dümdüz giderken yolu kesen ilk yapı; yol açıksa ana bina.</summary>
        SiegeSpot Toward(float x, float y);
    }

    /// <summary>Kuşatanın bir yapıya indirdiği darbe.</summary>
    public readonly struct SiegeBlow
    {
        public readonly Creature Creature;
        public readonly int Village, Structure;
        public readonly float Damage;
        public SiegeBlow(Creature creature, int village, int structure, float damage) { Creature = creature; Village = village; Structure = structure; Damage = damage; }
    }

    /// <summary>
    /// Kuşatma: sürü yolunu kesen suru, ardından ana binayı döver. Base'in koruyucuları yakında rakip oyuncu yoksa kuşatanlara vurur;
    /// baskın sürünün hepsi ölünce biter.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private readonly List<SiegeBlow> _siege = new List<SiegeBlow>();

        /// <summary>Son adımda yapılara inen darbeler; canlarını haritanın kuralları düşürür.</summary>
        public IReadOnlyList<SiegeBlow> SiegeBlows => _siege;

        /// <summary>Deneme: en yakın Boynuzlu kampını beklemeden bu base'in çevresine getirir.</summary>
        /// <returns>Gelecek kamp yoksa ya da zaten baskın varsa false.</returns>
        public bool BringSiege(int village)
        {
            if (village >= _villages.Count || RaidOn(village) != null) return false;
            VillageSpot v = _villages[village];
            Clan best = null;
            float gap = float.MaxValue;
            foreach (Clan k in _clans)
            {
                if (k.Family != Family.Horned || k.IsBoss || k.IsShow || k.Raid != RaidState.None || !k.List.Exists(c => c.IsAlive)) continue;
                float d = Distance(k.X, k.Y, v.X, v.Y);
                if (d < gap) { gap = d; best = k; }
            }
            if (best == null) return false;
            best.Path = new List<GridSpot>(); best.RaidVillage = village; best.Raid = RaidState.Besieging; best.RaidPhaseEnd = Tick + Ticks(_set.RaidEmpty);
            Creature first = null;
            foreach (Creature c in best.List)
            {
                if (!c.IsAlive) continue;
                _reports.Remove(c);
                TryAround(v.X, v.Y, _set.RaidRing + 2, _set.RaidRing + 8, Body, out float x, out float y);
                c.X = c.PrevX = x; c.Y = c.PrevY = y;
                Set(c, Mood.Raid);
                first ??= c;
            }
            Say(CreatureEventKind.RaidArrived, first);
            return true;
        }

        /// <returns>Kuşatıyorsa doğru: çevresinde dizilmez.</returns>
        private bool StepSiege(Creature c)
        {
            Clan k = c.Clan;
            if (k.Raid != RaidState.Besieging || _villages[k.RaidVillage].Works == null) return false;
            if (c.Mood == Mood.Strike && Tick < c.MoodEnd) return true;
            if (c.Mood != Mood.Raid) { Set(c, Mood.Raid); c.HasGoal = false; }
            VillageSpot v = _villages[k.RaidVillage];
            SiegeSpot s = v.Works.Toward(c.X, c.Y);
            if (Distance(c.X, c.Y, s.X, s.Y) - s.Radius - c.Radius <= _set.SiegeReach)
            {
                Face(c, s.X, s.Y);
                c.Blocked = 0;
                if (Tick < c.NextSiege) return true;
                c.NextSiege = Tick + Ticks(_set.SiegeRest);
                Set(c, Mood.Strike, StrikeTime);
                _siege.Add(new SiegeBlow(c, k.RaidVillage, s.Id, _set.SiegeDamage[(int)c.Species]));
                return true;
            }
            if (c.Blocked > 90) // Ağaca ya da suya takıldı: halka üstünde yana kayıp başka yönden dener
            {
                float a = MathF.Atan2(c.Y - v.Y, c.X - v.X) + 0.8f * c.Side;
                c.GoalX = v.X + MathF.Cos(a) * _set.RaidRing; c.GoalY = v.Y + MathF.Sin(a) * _set.RaidRing;
                c.Detour = Tick + Ticks(2.5f); c.Blocked = 0;
            }
            if (Tick < c.Detour) { if (MoveTo(c, c.GoalX, c.GoalY, _set.RaidSpeed, 1.5f)) c.Detour = 0; }
            else MoveTo(c, s.X, s.Y, _set.RaidSpeed * 0.7f);
            return true;
        }

        /// <summary>Koruyucunun rakip oyuncusu yokken: base'i kuşatan sürüye vurur. Yürüyemeyen ya da yolu kapalı olan uzaktan vurur.</summary>
        private bool Defend(Creature c)
        {
            Clan raid = null;
            foreach (Clan k in _clans)
                if (k.Raid == RaidState.Besieging && Distance(_villages[k.RaidVillage].X, _villages[k.RaidVillage].Y, c.Clan.X, c.Clan.Y) < 4) { raid = k; break; }
            if (raid == null) return false;
            Creature foe = null;
            float gap = float.MaxValue;
            foreach (Creature o in raid.List)
            {
                if (!o.IsSolid) continue;
                float d = Distance(o.X, o.Y, c.X, c.Y) - o.Radius - c.Radius;
                if (d < gap) { gap = d; foe = o; }
            }
            GuardSettings g = _set.Guard;
            if (foe == null || gap > g.Sight) return false;
            Face(c, foe.X, foe.Y);
            bool far = ArmsOf(c).Speed <= 0 || c.Blocked > 45;
            if (gap > (far ? g.DefendRange : g.DefendReach))
            {
                if (far) return false;
                MoveTo(c, foe.X, foe.Y, ArmsOf(c).Speed * Pace(c));
                return true;
            }
            if (Tick < c.NextSiege) return true;
            c.NextSiege = Tick + Ticks(IsBoss(c) ? g.DefendRest : g.DefendRest * 2);
            Set(c, Mood.Strike, StrikeTime);
            Hit(foe, g.DefendShare * foe.MaxHealth, foe.X - c.X, foe.Y - c.Y, 0.2f);
            return true;
        }
    }
}
