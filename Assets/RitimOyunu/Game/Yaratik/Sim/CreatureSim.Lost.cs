using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Kayıplar: gece canlanan tuzakçılar. Her tuzağın önceden görülen bir işareti vardır.</summary>
    public sealed partial class CreatureSim
    {
        // ---- Sürünen: toprağın altında bekler, birkaçı birden çıkar ----

        private void StepCrawler(Creature c)
        {
            int t = Nearest(c, out float d);
            switch (c.Mood)
            {
                case Mood.Buried:
                    if (t < 0) return;
                    c.IsStirring = d < _set.CrawlerStir;
                    float range = Tick < c.Clan.LureUntil ? _set.CrawlerLured : IsNight ? _set.CrawlerNight : _set.CrawlerDay;
                    if (d >= range || d < _set.SafeGap || Tick < c.Cooldown) return;
                    foreach (Creature o in c.Clan.List)
                        if (o.Species == Species.Crawler && o.Mood == Mood.Buried && Distance(o.X, o.Y, c.X, c.Y) < _set.CrawlerGroup) Emerge(o);
                    return;
                case Mood.Emerge:
                    c.IsStirring = Tick < c.MoodStart; // Sırası gelene kadar toprak kıpırdar
                    if (Tick < c.MoodStart) { c.Sink = 1; return; }
                    if (Tick == c.MoodStart) Say(CreatureEventKind.Emerged, c);
                    if (Tick >= c.MoodEnd) { Set(c, Mood.Hunt); c.LostSince = Tick; }
                    return;
                case Mood.Hunt:
                    if (c.Watching >= 0) { c.LostSince = Tick; c.Target = c.Watching; }
                    bool over = c.Target < 0 || Tick - c.LostSince > Ticks(_set.CrawlerLose) || To(c, c.Target) > _set.CrawlerGiveUp || FromHome(c) > _set.Leash;
                    if (over) { c.Target = -1; Set(c, Mood.Return); return; }
                    Surround(c, c.Target, _set.CrawlerSpeed);
                    return;
                case Mood.Return:
                    if (!GoHome(c, c.SpotX, c.SpotY, _set.CrawlerSpeed * 0.7f)) return;
                    Set(c, Mood.Bury, 0.8f);
                    return;
                case Mood.Bury:
                    if (Tick >= c.MoodEnd) { Set(c, Mood.Buried); c.Cooldown = Tick + Ticks(3); }
                    return;
                default: Set(c, Mood.Return); return;
            }
        }

        /// <summary>Oyuncunun dibinde duran bekler; altından geçilen yuva patlamaz.</summary>
        private void Emerge(Creature c)
        {
            Nearest(c, out float d);
            if (d < _set.SafeGap || !_world.CanStand(c.X, c.Y, Body)) return;
            Set(c, Mood.Emerge);
            c.MoodStart = Tick + 1 + (int)(Next() * 30);
            c.MoodEnd = c.MoodStart + Ticks(_set.CrawlerEmerge);
            c.Target = Nearest(c, out _);
        }

        /// <summary>Ailesiyle birlikte oyuncunun çevresini sarar, dibine girmez.</summary>
        private void Surround(Creature c, int target, float speed)
        {
            float a = c.Id * 2.4f, r = c.Radius + 2.4f;
            CreatureTarget t = _targets[target];
            float d = To(c, target);
            if (d > r + 4) MoveTo(c, t.X, t.Y, speed);
            else if (MoveTo(c, t.X + MathF.Cos(a) * r, t.Y + MathF.Sin(a) * r, speed * 0.7f, 0.8f) || c.Blocked > 0) FaceTarget(c, target);
        }

        // ---- Nöbetçi: bakınca donar, arkanı dönünce yaklaşır ----

        private void StepSentry(Creature c)
        {
            int t = Nearest(c, out float d);
            bool near = t >= 0 && d < (IsNight ? _set.SentryRange : _set.SentryDayRange) && !_targets[t].IsHidden && FromHome(c) < _set.Leash;
            if (near)
            {
                c.LostSince = Tick;
                foreach (CreatureTarget w in _targets) // Bir oyuncunun bakması herkese yeter
                {
                    float e = Distance(w.X, w.Y, c.X, c.Y);
                    if (w.IsIgnored || e > _set.SentryRange || (c.X - w.X) * w.LookX + (c.Y - w.Y) * w.LookY < _set.SentryLook * e) continue;
                    if (c.Mood != Mood.Frozen) Set(c, Mood.Frozen);
                    return;
                }
                FaceTarget(c, t);
                if (c.Mood != Mood.Stalk) Set(c, Mood.Stalk);
                if (d <= _set.SentryStop + c.Radius) return;
                MoveTo(c, _targets[t].X, _targets[t].Y, _set.SentrySpeed);
                return;
            }
            if (Tick - c.LostSince < Ticks(6)) return;
            if (c.Mood == Mood.Frozen && Distance(c.X, c.Y, c.SpotX, c.SpotY) < 1.5f) return;
            if (GoHome(c, c.SpotX, c.SpotY, _set.WalkSpeed)) Set(c, Mood.Frozen);
        }

        // ---- Fenerci: gece feneriyle dolaşır, yaklaşanı Sürünenlerin üstüne çeker ----

        public bool IsLampOn(Creature c) => c.Species == Species.Lantern && c.IsAlive && (IsNight || c.IsShow);

        private void StepLantern(Creature c)
        {
            if (!IsNight)
            {
                if (c.Mood != Mood.Calm) Set(c, Mood.Calm);
                if (c.Watching >= 0) FaceTarget(c, c.Watching);
                else RoamHome(c, 2, 9, _set.WalkSpeed * 0.7f);
                return;
            }
            if (c.Watching < 0)
            {
                if (c.Mood != Mood.Calm) { Set(c, Mood.Calm); c.HasGoal = false; }
                RoamHome(c, _set.LanternRoamMin, _set.LanternRoamMax, _set.WalkSpeed);
                return;
            }
            if (c.Mood != Mood.Lure) { Set(c, Mood.Lure); c.HasGoal = false; }
            float x = c.Clan.X, y = c.Clan.Y, d = To(c, c.Watching);
            Creature nest = c.Clan.List.Find(m => m.Species == Species.Crawler && m.Mood == Mood.Buried);
            if (nest != null) { x = nest.SpotX; y = nest.SpotY; }
            float left = Distance(c.X, c.Y, x, y);
            if (left < 7) { c.Clan.LureUntil = Tick + Ticks(2); FaceTarget(c, c.Watching); return; }
            if (d > _set.LanternFar) { FaceTarget(c, c.Watching); return; } // Geride kalanı bekler
            GoHome(c, x, y, d < _set.LanternNear ? _set.LanternSpeed : _set.LanternDrift);
        }

        // ---- Çağıran: köklü, uyanınca bütün Sürünenleri çıkarır ----

        private void StepCaller(Creature c)
        {
            int t = Nearest(c, out float d);
            if (c.Mood == Mood.Roar) { if (Tick >= c.MoodEnd) Set(c, Mood.Calm); return; }
            c.IsStirring = t >= 0 && d < _set.CallerStir + c.Radius;
            if (c.Watching < 0 || To(c, c.Watching) > _set.CallerWake + c.Radius || Tick < c.Cooldown) return;
            FaceTarget(c, c.Watching);
            Set(c, Mood.Roar, _set.RoarTime);
            c.Cooldown = Tick + Ticks(_set.CallerCooldown);
            Say(CreatureEventKind.Called, c);
            foreach (Creature o in c.Clan.List) if (o.Species == Species.Crawler && o.Mood == Mood.Buried) Emerge(o);
        }
    }
}
