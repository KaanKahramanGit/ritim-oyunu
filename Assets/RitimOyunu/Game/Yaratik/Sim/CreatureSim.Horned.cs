using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Boynuzlular: gündüz dolaşan, gece uyuyan, haberleşen sürü.</summary>
    public sealed partial class CreatureSim
    {
        // ---- Yavru: merakla peşine takılır, korkunca kampa kaçıp büyükleri getirir ----

        private void Scare(Creature c)
        {
            Set(c, Mood.Flee);
            int t = Nearest(c, out _);
            if (t >= 0) { c.GoalX = _targets[t].X; c.GoalY = _targets[t].Y; }
            c.HasGoal = false;
        }

        private void StepCub(Creature c)
        {
            if (StepRaidMember(c)) return;
            if (c.Mood == Mood.Flee)
            {
                if (!GoHome(c, c.SpotX, c.SpotY, _set.CubFleeSpeed, 3)) return;
                Alarm(c.Clan, c.GoalX, c.GoalY); // Oyuncuyu en son gördüğü yeri söyler
                c.Cooldown = Tick + Ticks(_set.AlarmTime);
                Set(c, Mood.Calm);
                return;
            }
            if (c.Watching >= 0 && Tick >= c.Cooldown)
            {
                float d = To(c, c.Watching);
                if (d < _set.CubScare + c.Radius) { Scare(c); return; }
                if (FromHome(c) < _set.Leash + 15)
                {
                    if (c.Mood != Mood.Curious) { Set(c, Mood.Curious); Say(CreatureEventKind.Noticed, c); }
                    if (d > _set.CubFollow + 1) MoveTo(c, _targets[c.Watching].X, _targets[c.Watching].Y, _set.WalkSpeed * 1.7f);
                    else FaceTarget(c, c.Watching);
                    return;
                }
            }
            if (c.Mood == Mood.Curious) Set(c, Mood.Calm);
            if (IsNight) { SleepAtHome(c); return; }
            if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
            Creature lead = c.Clan.List.Find(m => m.Species == Species.Cub && m.IsAlive);
            if (lead == c || Distance(c.X, c.Y, lead.X, lead.Y) > 30) RoamHome(c, _set.CubRoamMin, _set.CubRoamMax, _set.WalkSpeed);
            else Roam(c, lead.X, lead.Y, 1.5f, 5, _set.WalkSpeed * 1.15f);
        }

        // ---- Tosvuran: eşinir, düz çizgide hücum eder, dönemez ----

        /// <summary>Hücum sürüyorsa ya da başladıysa true.</summary>
        private bool StepCharge(Creature c)
        {
            switch (c.Mood)
            {
                case Mood.Stunned:
                    if (Tick >= c.MoodEnd) { Set(c, Mood.Calm); c.Cooldown = Tick + Ticks(_set.RamCooldown); }
                    return true;
                case Mood.Windup:
                    if (c.Watching >= 0 && Tick < c.MoodEnd - Ticks(_set.RamWindup * 0.4f)) FaceTarget(c, c.Watching); // Sonunda yönü kilitlenir
                    if (Tick < c.MoodEnd) return true;
                    c.DirX = c.FaceX; c.DirY = c.FaceY; c.Travelled = 0;
                    Set(c, Mood.Charge);
                    Say(CreatureEventKind.Charged, c);
                    return true;
                case Mood.Charge:
                    int near = Nearest(c, out float gap);
                    float dot = near < 0 ? 0 : (_targets[near].X - c.X) * c.DirX + (_targets[near].Y - c.Y) * c.DirY;
                    bool reached = near >= 0 && dot > 0 && gap < c.Radius + 1.5f;
                    float x = c.X + c.DirX * _set.RamSpeed * _step, y = c.Y + c.DirY * _set.RamSpeed * _step;
                    if (!reached && !_world.CanStand(x, y, Body)) { Set(c, Mood.Stunned, _set.RamStun); Say(CreatureEventKind.Stunned, c); return true; }
                    if (!reached) { c.X = x; c.Y = y; c.IsMoving = true; c.Travelled += _set.RamSpeed * _step; }
                    if (reached || c.Travelled >= _set.RamDistance) { Set(c, Mood.Calm); c.Cooldown = Tick + Ticks(_set.RamCooldown); }
                    return true;
            }
            if (c.Watching < 0 || Tick < c.Cooldown || To(c, c.Watching) > _set.RamRange || To(c, c.Watching) < c.Radius + 2) return false;
            Set(c, Mood.Windup, _set.RamWindup);
            FaceTarget(c, c.Watching);
            Say(CreatureEventKind.Noticed, c);
            return true;
        }

        private void StepRammer(Creature c)
        {
            if (FromHome(c) < _set.Leash + 10 || c.Mood == Mood.Charge || c.Mood == Mood.Stunned || c.Clan.Raid != RaidState.None)
                if (StepCharge(c)) return;
            if (StepRaidMember(c)) return;
            if (IsAlarmed(c) && FromHome(c) < _set.Leash) { AnswerAlarm(c, _set.RamRange * 0.6f); return; }
            if (c.Watching >= 0 && FromHome(c) < _set.Leash) { FaceTarget(c, c.Watching); return; }
            if (IsNight) { SleepAtHome(c); return; }
            if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
            RoamHome(c, 6, 14, _set.WalkSpeed);
        }

        private void AnswerAlarm(Creature c, float stop)
        {
            if (c.Mood != Mood.Hunt) Set(c, Mood.Hunt);
            if (Distance(c.X, c.Y, c.Clan.AlarmX, c.Clan.AlarmY) > stop) MoveTo(c, c.Clan.AlarmX, c.Clan.AlarmY, _set.RaidSpeed);
            else Face(c, c.Clan.AlarmX, c.Clan.AlarmY);
            if (Tick + 1 >= c.Clan.AlarmUntil) Set(c, Mood.Calm);
        }

        // ---- Koca Boynuz: kamptan ayrılmaz, kükreyince aile toplanır ----

        private void StepGreatHorn(Creature c)
        {
            if (c.Mood == Mood.Roar) { if (Tick >= c.MoodEnd) Set(c, Mood.Calm); return; }
            if (StepRaidMember(c)) return;
            if (c.Watching >= 0)
            {
                FaceTarget(c, c.Watching);
                Alarm(c.Clan, _targets[c.Watching].X, _targets[c.Watching].Y);
                if (Tick >= c.Cooldown) { Roar(c); Say(CreatureEventKind.Noticed, c); }
                else if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
                return;
            }
            if (IsNight && !IsAlarmed(c)) { SleepAtHome(c); return; }
            if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
            RoamHome(c, 0, 4.5f, _set.WalkSpeed * 0.7f);
        }

        private void Roar(Creature c)
        {
            Set(c, Mood.Roar, _set.RoarTime);
            c.Cooldown = Tick + Ticks(_set.RoarCooldown);
            Say(CreatureEventKind.Roared, c);
        }

        // ---- Dikenli: gözcü. Kesilmezse köyü bulur ve sürüsünü getirir ----

        private DistanceField _search; private Creature _searcher; private int _searchVillage;
        private readonly List<GridSpot> _camps = new List<GridSpot>(); private readonly List<Clan> _campClans = new List<Clan>();

        private void StepScout(Creature c)
        {
            if (c.Mood != Mood.Report && c.Mood != Mood.Found && StepRaidMember(c)) return;
            switch (c.Mood)
            {
                case Mood.Stare:
                    if (c.Watching >= 0) c.Target = c.Watching;
                    FaceTarget(c, c.Target);
                    if (Tick < c.MoodEnd) return;
                    Set(c, Mood.Track); c.LostSince = -1; c.WaitUntil = 0;
                    return;
                case Mood.Track: Track(c); return;
                case Mood.Found: Search(c); return;
                case Mood.Report: Report(c); return;
            }
            if (c.Mood == Mood.Return) { GoBack(c); return; }
            if (!c.Clan.IsBoss && Day > c.Clan.RestDay && c.Clan.Raid == RaidState.None)
            {
                if (TryFind(c)) return;
                if (c.Watching >= 0 && Tick >= c.Cooldown)
                {
                    c.Target = c.Watching; c.HasGoal = false;
                    Set(c, Mood.Stare, _set.ScoutStare);
                    Say(CreatureEventKind.Noticed, c);
                    return;
                }
            }
            if (IsNight) { SleepAtHome(c); return; }
            if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
            if (c.Clan.IsBoss) RoamHome(c, 6, 14, _set.WalkSpeed);
            else RoamHome(c, _set.ScoutRoamMin, _set.ScoutRoamMax, _set.ScoutSpeed);
        }

        /// <summary>Uzaktan izler. Üstüne gelinirse geri çekilir, ama koşandan yavaştır.</summary>
        private void Track(Creature c)
        {
            if (TryFind(c)) return;
            CreatureTarget t = _targets[c.Target];
            float d = To(c, c.Target);
            bool lost = t.IsIgnored || t.IsHidden && d > _set.SafeGap || d > _set.ScoutLoseRange;
            if (!lost) c.LostSince = -1;
            else if (c.LostSince < 0) c.LostSince = Tick;
            else if (Tick - c.LostSince > Ticks(_set.ScoutLoseTime))
            {
                Set(c, Mood.Calm); c.LostSince = -1; c.HasGoal = false; c.Chase = null; c.ChaseSince = -1; c.Cooldown = Tick + Ticks(12);
                Say(CreatureEventKind.ScoutLost, c);
                return;
            }
            if (d < _set.ScoutFollowMin)
            {
                float a = (c.X - t.X) / Math.Max(0.1f, d), b = (c.Y - t.Y) / Math.Max(0.1f, d);
                Advance(c, a, b, _set.ScoutBackSpeed);
                FaceTarget(c, c.Target);
                c.HasGoal = false;
            }
            else if (d > _set.ScoutFollowMax || c.HasGoal && d > _set.ScoutFollowMin + 5) Follow(c, t);
            else
            {
                c.HasGoal = false; c.Chase = null; c.ChaseSince = -1;
                if ((Tick + c.Id * 40) % 300 < 200) Advance(c, (t.Y - c.Y) / d * c.Side, (c.X - t.X) / d * c.Side, _set.ScoutSpeed); // Çevresinde dolanıp köyü arar
                FaceTarget(c, c.Target);
            }
        }

        // Oyuncuların ayak izi: ağaçlar araya girince gözcü geçtikleri yerden gider
        private const int TrailLength = 64;
        private readonly List<List<GridSpot>> _trails = new List<List<GridSpot>>();

        private void LeaveTrails()
        {
            while (_trails.Count < _targets.Count) _trails.Add(new List<GridSpot>());
            for (int i = 0; i < _targets.Count; i++)
            {
                List<GridSpot> trail = _trails[i];
                CreatureTarget t = _targets[i];
                if (trail.Count > 0)
                {
                    float d = Distance(trail[trail.Count - 1].X, trail[trail.Count - 1].Y, t.X, t.Y);
                    if (d < 2) continue;
                    if (d > 8) trail.Clear(); // Işınlandı
                }
                trail.Add(new GridSpot(t.X, t.Y));
                if (trail.Count > TrailLength) trail.RemoveAt(0);
            }
        }

        private void Follow(Creature c, CreatureTarget t)
        {
            if (c.ChaseSince < 0) c.ChaseSince = Tick;
            if (Tick - c.ChaseSince > Ticks(5)) // İz yetmedi: suyun ve kayaların çevresinden yol arar, arada tazeler
            {
                if (c.Chase == null || (Tick - c.ChaseSince) % Ticks(6) == 0) c.Chase = new DistanceField(_world, t.X, t.Y, _set.ScoutLoseRange + 30, 3);
                c.Chase.Step(1200);
                if (c.Chase.TryNext(c.X, c.Y, out float nx, out float ny)) { MoveTo(c, nx, ny, _set.ScoutFollowSpeed, 0.1f); return; }
            }
            if (!c.HasGoal || Tick >= c.WaitUntil || Distance(c.X, c.Y, c.GoalX, c.GoalY) < 1)
            {
                c.WaitUntil = Tick + 15; c.HasGoal = true;
                c.GoalX = t.X; c.GoalY = t.Y;
                if (Distance(c.X, c.Y, t.X, t.Y) > 40 || !IsClear(c.X, c.Y, t.X, t.Y))
                {
                    List<GridSpot> trail = _trails[c.Target];
                    float nearest = float.MaxValue;
                    for (int i = trail.Count - 1; i >= 0; i--)
                    {
                        float d = Distance(c.X, c.Y, trail[i].X, trail[i].Y);
                        if (d < 32 && d > 1 && IsClear(c.X, c.Y, trail[i].X, trail[i].Y)) { c.GoalX = trail[i].X; c.GoalY = trail[i].Y; break; }
                        if (d >= nearest) continue;
                        nearest = d;
                        GridSpot after = trail[Math.Min(trail.Count - 1, d < 2.5f ? i + 1 : i)]; // İzin üstündeyse bir sonraki adıma
                        c.GoalX = after.X; c.GoalY = after.Y;
                    }
                }
            }
            MoveTo(c, c.GoalX, c.GoalY, _set.ScoutFollowSpeed);
        }

        private bool TryFind(Creature c)
        {
            for (int i = 0; i < _villages.Count; i++)
            {
                if (Distance(c.X, c.Y, _villages[i].X, _villages[i].Y) > _set.VillageSight || _clans.Exists(k => k.RaidVillage == i)) continue;
                c.PathAt = i; // Yol bulunana kadar köyün sırası
                Set(c, Mood.Found, _set.ScoutStare);
                Say(CreatureEventKind.VillageFound, c);
                return true;
            }
            return false;
        }

        /// <summary>Köye bakarken yürüyerek en yakın Boynuzlu kampını arar. Aynı anda tek arama yapılır.</summary>
        private void Search(Creature c)
        {
            if (c.PathAt >= _villages.Count) { if (_searcher == c) { _searcher = null; _search = null; } Set(c, Mood.Calm); return; } // Köy bu arada yıkıldı
            VillageSpot v = _villages[c.PathAt];
            Face(c, v.X, v.Y);
            if (_searcher != null && (_searcher.Mood != Mood.Found || _searcher.Clan.IsShow)) { _searcher = null; _search = null; }
            if (_searcher == null)
            {
                _searcher = c; _searchVillage = c.PathAt;
                _camps.Clear(); _campClans.Clear();
                foreach (Clan k in _clans)
                    if (k.Family == Family.Horned && !k.IsBoss && k.Raid == RaidState.None) { _camps.Add(new GridSpot(k.X, k.Y)); _campClans.Add(k); }
                _search = new DistanceField(_world, v.X, v.Y, 700, 9);
            }
            if (_searcher != c) return;
            _search.Step(2500, _camps);
            if (Tick < c.MoodEnd || !_search.IsDone) return;
            _searcher = null;
            if (_search.Nearest < 0) { _search = null; Set(c, Mood.Calm); c.Cooldown = Tick + Ticks(60); return; }
            Clan camp = _campClans[_search.Nearest];
            var e = new Errand { Camp = camp, Village = _searchVillage, Path = _search.PathFromTargetTo(camp.X, camp.Y) };
            _search = null;
            _reports[c] = e;
            c.PathAt = NearestOn(e.Path, c);
            Set(c, Mood.Report);
        }

        private sealed class Errand { public Clan Camp; public int Village; public List<GridSpot> Path; }
        private readonly Dictionary<Creature, Errand> _reports = new Dictionary<Creature, Errand>();

        private void Report(Creature c)
        {
            Errand e = _reports[c];
            if (!FollowPath(c, e.Path, 1, _set.ScoutReportSpeed) && Distance(c.X, c.Y, e.Camp.X, e.Camp.Y) > 7) return;
            _reports.Remove(c);
            Set(c, Mood.Return);
            if (e.Camp.Raid == RaidState.None && !_clans.Exists(k => k.RaidVillage == e.Village)) StartRaid(e.Camp, e.Village, e.Path);
        }

        /// <summary>Yol üzerinde ilerler. dir 1: kampa, -1: köye.</summary>
        /// <returns>Yolun ucundaysa true.</returns>
        private bool FollowPath(Creature c, List<GridSpot> path, int dir, float speed)
        {
            int last = dir > 0 ? path.Count - 1 : 0;
            if (path.Count == 0) return true;
            if ((Tick + c.Id) % 10 == 0) // Kareler arasında zikzak yapmasın: görebildiği en ileri kareye yürür
                for (int k = 6; k > 0; k--)
                {
                    int to = c.PathAt + dir * k;
                    if (to < 0 || to >= path.Count || !IsClear(c.X, c.Y, path[to].X, path[to].Y)) continue;
                    c.PathAt = to;
                    break;
                }
            GridSpot s = path[c.PathAt];
            if (MoveTo(c, s.X, s.Y, speed, 1.2f) || c.Blocked > 45)
            {
                if (c.PathAt == last) return true;
                c.PathAt += dir; c.Blocked = 0;
            }
            return false;
        }

        private static int NearestOn(List<GridSpot> path, Creature c)
        {
            int at = 0;
            float best = float.MaxValue;
            for (int i = 0; i < path.Count; i++)
            {
                float d = Distance(path[i].X, path[i].Y, c.X, c.Y);
                if (d < best) { best = d; at = i; }
            }
            return at;
        }
    }
}
