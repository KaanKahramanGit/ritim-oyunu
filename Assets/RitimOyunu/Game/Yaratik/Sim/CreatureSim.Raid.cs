using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Baskın: gözcü kampa varınca sürü toplanır, köye yürür, çevresini sarar ve binaları kırar (RaidBlows). Köyün üretimini
    /// durdurmak köyün işidir (IsBesieged). Yeterince vuruş yiyince dağılır ve o gün bir daha gelmez.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private const float RaidTimeout = 240; // Yolda takılan sürü oyunu kilitlemesin
        private const float RaidReach = 1.4f;  // Gövdesinden binanın kenarına

        private readonly List<RaidBlow> _raidBlows = new List<RaidBlow>();

        /// <summary>Köylerin kırılabilecek binaları; verilmezse sürü yalnız çevreyi sarar.</summary>
        public IRaidTargets RaidTargets { get; set; }
        /// <summary>Son adımda binalara inen darbeler.</summary>
        public IReadOnlyList<RaidBlow> RaidBlows => _raidBlows;

        /// <summary>Bu köyün çevresini saran bir sürü var mı?</summary>
        public bool IsBesieged(int village) => RaidOn(village)?.Raid == RaidState.Besieging;

        /// <summary>Bu köye yönelmiş sürü, yoksa null.</summary>
        public Clan RaidOn(int village) => _clans.Find(k => k.RaidVillage == village);

        /// <summary>Deneme: bu köye en yakın Boynuzlu kampını alıp köyün güneyine, yürüyüşün sonuna koyar. Kamp yoksa null.</summary>
        public Clan StartTrialRaid(int village, float distance)
        {
            VillageSpot v = _villages[village];
            Clan best = null;
            foreach (Clan k in _clans)
                if (k.Family == Family.Horned && !k.IsBoss && !k.IsShow && k.Raid == RaidState.None && k.List.Exists(c => c.IsAlive) &&
                    (best == null || Distance(k.X, k.Y, v.X, v.Y) < Distance(best.X, best.Y, v.X, v.Y))) best = k;
            if (best == null) return null;
            StartRaid(best, village, new List<GridSpot> { new GridSpot(v.X, v.Y), new GridSpot(best.X, best.Y) });
            best.Raid = RaidState.Marching; best.RaidPhaseEnd = Tick + Ticks(RaidTimeout);
            foreach (Creature c in best.List)
            {
                if (!c.IsAlive) continue;
                if (TryAround(v.X, v.Y + distance, 0, 8, Body, out float x, out float y)) { c.X = c.PrevX = x; c.Y = c.PrevY = y; }
                c.PathAt = 0;
            }
            return best;
        }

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
            _raidBlows.Clear();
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
                        if (Distance(c.X, c.Y, _villages[k.RaidVillage].X, _villages[k.RaidVillage].Y) < _set.RaidRing + 7 || IsAtWall(c, k.RaidVillage)) here++;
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
            if (c.Mood != Mood.Raid && (c.Mood != Mood.Strike || Tick >= c.MoodEnd)) { Set(c, Mood.Raid); c.HasGoal = false; }
            VillageSpot v = _villages[k.RaidVillage];
            if (k.Raid == RaidState.Gathering) { if (GoHome(c, c.SpotX, c.SpotY, _set.RaidSpeed * 1.3f)) Face(c, v.X, v.Y); return true; }

            if (c.Mood == Mood.Strike && Tick < c.MoodEnd) return true;
            if (k.Raid == RaidState.Besieging && Break(c, k.RaidVillage)) return true;
            float d = Distance(c.X, c.Y, v.X, v.Y);
            if (d > _set.RaidRing + 5) { FollowPath(c, k.Path, -1, _set.RaidSpeed); return true; }
            float a = k.List.IndexOf(c) * 2 * MathF.PI / k.List.Count, x = v.X + MathF.Cos(a) * _set.RaidRing, y = v.Y + MathF.Sin(a) * _set.RaidRing;
            if (c.Blocked > 90 || MoveTo(c, x, y, _set.RaidSpeed * 0.7f, 1.5f)) Face(c, v.X, v.Y); // Halkadaki yeri kapalıysa olduğu yerden bakar
            return true;
        }

        /// <summary>Surun dibine dayanan sürü merkeze varamasa da kuşatmış sayılır.</summary>
        private bool IsAtWall(Creature c, int village) =>
            RaidTargets != null && RaidTargets.TryNearest(village, c.X, c.Y, out float x, out float y, out _) && Distance(c.X, c.Y, x, y) < c.Radius + RaidReach + 2;

        /// <summary>En yakın binaya yürür, yetişince vurur. Kırılacak bir şey kalmadıysa false.</summary>
        private bool Break(Creature c, int village)
        {
            if (RaidTargets == null || !RaidTargets.TryNearest(village, c.X, c.Y, out float x, out float y, out int building)) return false;
            if (Distance(c.X, c.Y, x, y) > c.Radius + RaidReach) { MoveTo(c, x, y, _set.RaidSpeed * 0.7f, 0.1f); return true; }
            Face(c, x, y);
            if (Tick < c.Cooldown) return true;
            c.Cooldown = Tick + Ticks(_set.RaidStrikeTime);
            Set(c, Mood.Strike, StrikeTime);
            _raidBlows.Add(new RaidBlow(c, village, building, _set.RaidBlows[Math.Min((int)c.Species, _set.RaidBlows.Length - 1)]));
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
