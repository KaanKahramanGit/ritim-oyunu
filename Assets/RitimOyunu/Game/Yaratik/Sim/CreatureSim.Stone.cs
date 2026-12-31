using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Taşkanlar: kovalamaz, yerini korur. Gece Ocakkalp'in çevresinde ısınır.</summary>
    public sealed partial class CreatureSim
    {
        /// <summary>Gece ocağın çevresindeki yer. Ocakkalp yoksa kampın ortası.</summary>
        private bool GoToHearth(Creature c)
        {
            Creature h = c.Clan.List.Find(m => m.Species == Species.Hearth);
            float x = h == null ? c.Clan.X : h.X, y = h == null ? c.Clan.Y : h.Y, r = (h == null ? 2.5f : h.Radius + 1.8f) + c.Radius;
            float a = c.Clan.List.IndexOf(c) * 2 * MathF.PI / c.Clan.List.Count;
            if (!GoHome(c, x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, _set.WalkSpeed, 1.2f) && !(c.Blocked > 60 && Distance(c.X, c.Y, x, y) < 12)) return false;
            Face(c, x, y);
            return true;
        }

        // ---- Çakıl: taş yığını sanılır, basınca dağılıp yuvarlanır ----

        /// <summary>Yığının hepsi birden dağılır.</summary>
        private void Spill(Creature from)
        {
            foreach (Creature o in from.Clan.List)
            {
                if (o.Species != Species.Pebble || o != from && Distance(o.X, o.Y, from.X, from.Y) > 5) continue;
                int t = Nearest(o, out _);
                float a = t < 0 ? 0 : MathF.Atan2(o.Y - _targets[t].Y, o.X - _targets[t].X);
                a += (Next() - 0.5f) * 1.8f;
                o.DirX = MathF.Cos(a); o.DirY = MathF.Sin(a);
                Set(o, Mood.Roll, _set.PebbleRollTime * (0.8f + Next() * 0.4f));
                Say(CreatureEventKind.Scattered, o);
            }
        }

        private void StepPebble(Creature c)
        {
            int t = Nearest(c, out float d);
            if (c.Mood == Mood.Roll)
            {
                c.FaceX = c.DirX; c.FaceY = c.DirY;
                if (!Advance(c, c.DirX, c.DirY, _set.PebbleRollSpeed, false)) { float x = c.DirX; c.DirX = -c.DirY; c.DirY = x; } // Çarpınca yana seker
                if (Tick >= c.MoodEnd) Set(c, Mood.Scattered, _set.PebbleWait);
                return;
            }
            if (t >= 0 && d < _set.PebbleStep && c.Mood != Mood.Scattered) { Spill(c); return; }
            if (c.Mood == Mood.Scattered && (Tick < c.MoodEnd || t >= 0 && d < _set.PebbleReturn))
            {
                if (t >= 0) FaceTarget(c, t);
                if (t >= 0 && d < _set.PebbleStep && Tick - c.MoodStart > Ticks(1)) Spill(c);
                return;
            }
            if (IsNight && (t < 0 || d > 12))
            {
                if (c.Mood != Mood.Calm) Set(c, Mood.Calm);
                GoToHearth(c);
                return;
            }
            if (c.Mood == Mood.Pile) return;
            if (GoHome(c, c.SpotX, c.SpotY, _set.WalkSpeed, 0.6f)) Set(c, Mood.Pile);
        }

        // ---- Yontuk: yuvayla oyuncunun arasına girer, yüzünü ondan ayırmaz ----

        private void StepCarved(Creature c)
        {
            if (c.Watching >= 0 && Distance(_targets[c.Watching].X, _targets[c.Watching].Y, c.Clan.X, c.Clan.Y) < _set.CarvedSight)
            {
                CreatureTarget t = _targets[c.Watching];
                float a = t.X - c.Clan.X, b = t.Y - c.Clan.Y, d = MathF.Sqrt(a * a + b * b);
                if (d > _set.CarvedRing + c.Radius) MoveTo(c, c.Clan.X + a / d * _set.CarvedRing, c.Clan.Y + b / d * _set.CarvedRing, _set.CarvedSpeed, 0.8f);
                FaceTarget(c, c.Watching);
                return;
            }
            if (IsNight) { GoToHearth(c); return; }
            GoHome(c, c.SpotX, c.SpotY, _set.WalkSpeed);
        }

        // ---- Oyucu: yerin altından gelir, yakında durup gürler, sonra fırlar ----

        private void StepDigger(Creature c)
        {
            int t = Nearest(c, out float d);
            bool wanted = t >= 0 && d < _set.DiggerSense && Distance(_targets[t].X, _targets[t].Y, c.Clan.X, c.Clan.Y) < _set.Leash && Tick >= c.Cooldown;
            switch (c.Mood)
            {
                case Mood.Buried:
                    if (wanted) { Set(c, Mood.Dig); return; }
                    if (Distance(c.X, c.Y, c.SpotX, c.SpotY) > 2) { Tunnel(c, c.SpotX, c.SpotY); return; }
                    if (IsNight && (t < 0 || d > 20) && _world.CanStand(c.X, c.Y, Body)) Set(c, Mood.Calm);
                    return;
                case Mood.Dig:
                    if (!wanted) { Set(c, Mood.Buried); return; }
                    if (d > _set.DiggerGap) Tunnel(c, _targets[t].X, _targets[t].Y);
                    else if (_world.CanStand(c.X, c.Y, Body)) Set(c, Mood.Rumble, _set.DiggerRumble);
                    else Tunnel(c, c.Clan.X, c.Clan.Y); // Ağacın altındaysa açığa çekilir
                    return;
                case Mood.Rumble:
                    c.IsStirring = true;
                    if (Tick < c.MoodEnd) return;
                    if (t < 0 || d > _set.DiggerGap * 2) { Set(c, Mood.Dig); return; }
                    if (d < _set.SafeGap + c.Radius) return; // Üstünde durulursa bekler
                    Set(c, Mood.Guard, _set.DiggerUp);
                    c.Sink = 0.5f; // Fırlar
                    Say(CreatureEventKind.Erupted, c);
                    return;
                case Mood.Guard:
                    if (t >= 0) FaceTarget(c, t);
                    if (Tick < c.MoodEnd) return;
                    c.Cooldown = Tick + Ticks(_set.DiggerCooldown);
                    Set(c, Mood.Bury, 0.8f);
                    return;
                case Mood.Bury:
                    if (Tick >= c.MoodEnd) Set(c, Mood.Buried);
                    return;
                default: // Gece ocağın başında
                    if (IsNight && (t < 0 || d > 14)) GoToHearth(c);
                    else Set(c, Mood.Bury, 0.8f);
                    return;
            }
        }

        private void Tunnel(Creature c, float x, float y)
        {
            float a = x - c.X, b = y - c.Y, d = MathF.Sqrt(a * a + b * b), s = _set.DiggerSpeed * _step;
            if (d < 0.1f) return;
            c.FaceX = a / d; c.FaceY = b / d;
            if (!_world.IsGround(c.X + a / d * s, c.Y + b / d * s)) { if (++c.Blocked > 60) { c.Cooldown = Tick + Ticks(_set.DiggerCooldown); Set(c, Mood.Buried); } return; }
            c.X += a / d * s; c.Y += b / d * s;
            c.IsMoving = true;
        }

        // ---- Ocakkalp: yuvanın ortasında, hiç ayrılmaz ----

        private void StepHearth(Creature c) { if (c.Watching >= 0) FaceTarget(c, c.Watching); }
    }
}
