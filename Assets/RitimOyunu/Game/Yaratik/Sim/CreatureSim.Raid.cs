using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Baskın: gözcü kampa varınca sürü toplanır, köye yürür ve çevresini sarar. Hasar vermez; köyün üretimini durdurmak
    /// köyün işidir (IsBesieged). Yeterince vuruş yiyince dağılır ve o gün bir daha gelmez.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private const float RaidTimeout = 240; // Yolda takılan sürü oyunu kilitlemesin

        /// <summary>Bu köyün çevresini saran bir sürü var mı?</summary>
        public bool IsBesieged(int village) => RaidOn(village)?.Raid == RaidState.Besieging;

        /// <summary>Bu köye yönelmiş sürü, yoksa null.</summary>
        public Clan RaidOn(int village) => _clans.Find(k => k.RaidVillage == village);

        private void StartRaid(Clan camp, int village, List<GridSpot> path)
        {
            camp.Raid = RaidState.Gathering; camp.RaidVillage = village; camp.Path = path;
            camp.RaidHits = camp.RaidThirds = 0;
            camp.RaidPhaseEnd = Tick + Ticks(_set.RaidGather);
            Creature loudest = null;
            foreach (Creature c in camp.List)
            {
                if (!c.IsAlive || c.Mood == Mood.Report) continue;
                c.HasGoal = false;
                if (loudest == null || c.Radius > loudest.Radius) loudest = c;
            }
            if (loudest == null) { EndRaid(camp); return; }
            Roar(loudest);
            Say(CreatureEventKind.RaidGathering, loudest);
        }

        private void StepRaids()
        {
            foreach (Clan k in _clans)
            {
                if (k.Raid == RaidState.None) continue;
                if (k.RaidVillage >= _villages.Count) { EndRaid(k); continue; }
                Creature first = k.List.Find(m => m.IsAlive);
                if (first == null) { EndRaid(k); continue; }
                if (k.Raid == RaidState.Gathering && Tick >= k.RaidPhaseEnd)
                {
                    k.Raid = RaidState.Marching; k.RaidPhaseEnd = Tick + Ticks(RaidTimeout);
                    foreach (Creature c in k.List) c.PathAt = NearestOn(k.Path, c);
                    Say(CreatureEventKind.RaidMarching, first);
                }
                else if (k.Raid == RaidState.Marching)
                {
                    int here = 0, all = 0;
                    foreach (Creature c in k.List)
                    {
                        if (!c.IsAlive) continue;
                        all++;
                        if (Distance(c.X, c.Y, _villages[k.RaidVillage].X, _villages[k.RaidVillage].Y) < _set.RaidRing + 7) here++;
                    }
                    if (here * 2 >= all) { k.Raid = RaidState.Besieging; Say(CreatureEventKind.RaidArrived, first); }
                    else if (Tick >= k.RaidPhaseEnd) EndRaid(k);
                }
            }
        }

        private void EndRaid(Clan k)
        {
            k.Raid = RaidState.None; k.RaidVillage = -1; k.RestDay = Day; k.AlarmUntil = -1;
            foreach (Creature c in k.List)
            {
                if (!c.IsAlive || c.Mood == Mood.Report || c.Mood == Mood.Found) continue;
                Set(c, Mood.Return);
                if (k.Path != null) c.PathAt = NearestOn(k.Path, c);
            }
        }

        private void RaidHit(Creature c, float damage)
        {
            Clan k = c.Clan;
            if (k.Raid != RaidState.Marching && k.Raid != RaidState.Besieging || Tick < k.NextRaidHit) return;
            bool full = damage >= 8; // Yerdeki zehrin üç dokunuşu bir vuruş eder
            if (full) k.NextRaidHit = Tick + Ticks(_set.RaidHitGap);
            k.RaidThirds += full ? 3 : 1;
            k.RaidHits = k.RaidThirds / 3;
            if (k.RaidHits < _set.RaidHits) return;
            Say(CreatureEventKind.RaidBroken, c);
            EndRaid(k);
        }

        /// <summary>Baskındaki ya da baskından dönen Boynuzlu. Doğruysa olağan davranış bu tikte çalışmaz.</summary>
        private bool StepRaidMember(Creature c)
        {
            Clan k = c.Clan;
            if (c.Mood == Mood.Roar) { if (Tick >= c.MoodEnd) Set(c, Mood.Calm); return true; }
            if (k.Raid == RaidState.None)
            {
                if (c.Mood != Mood.Return) { if (c.Mood == Mood.Raid) Set(c, Mood.Return); return c.Mood == Mood.Return; }
                GoBack(c);
                return true;
            }
            if (StepSiege(c)) return true;
            if (c.Mood != Mood.Raid) { Set(c, Mood.Raid); c.HasGoal = false; }
            VillageSpot v = _villages[k.RaidVillage];
            if (k.Raid == RaidState.Gathering) { if (GoHome(c, c.SpotX, c.SpotY, _set.RaidSpeed * 1.3f)) Face(c, v.X, v.Y); return true; }

            float d = Distance(c.X, c.Y, v.X, v.Y);
            if (d > _set.RaidRing + 5) { FollowPath(c, k.Path, -1, _set.RaidSpeed); return true; }
            float a = k.List.IndexOf(c) * 2 * MathF.PI / k.List.Count, x = v.X + MathF.Cos(a) * _set.RaidRing, y = v.Y + MathF.Sin(a) * _set.RaidRing;
            if (c.Blocked > 90 || MoveTo(c, x, y, _set.RaidSpeed * 0.7f, 1.5f)) Face(c, v.X, v.Y); // Halkadaki yeri kapalıysa olduğu yerden bakar
            return true;
        }

        private void GoBack(Creature c)
        {
            if (Nearest(c, out float seen) < 0 || seen > _set.ActiveRange) // Kimse görmüyorsa yolu yürümez
            {
                c.X = c.PrevX = c.Clan.X; c.Y = c.PrevY = c.Clan.Y;
                if (TryAround(c.Clan.X, c.Clan.Y, 2, 9, Body, out float x, out float y)) { c.X = c.PrevX = x; c.Y = c.PrevY = y; }
                Set(c, Mood.Calm);
                return;
            }
            List<GridSpot> path = c.Clan.Path;
            if (path != null && FromHome(c) > 40 && c.PathAt < path.Count - 1 && Distance(path[c.PathAt].X, path[c.PathAt].Y, c.X, c.Y) < 30)
            { FollowPath(c, path, 1, _set.RaidSpeed * 1.3f); return; }
            if (GoHome(c, c.SpotX, c.SpotY, _set.RaidSpeed)) Set(c, Mood.Calm);
        }
    }
}
