using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Yaratıkların yaşamı: üç aile, on iki tür. Boynuzlular kovalar, Kayıplar tuzak kurar, Taşkanlar yerini korur.
    /// Dünya saatinin tikinde ilerler; rastgelelik seed'den gelir. Haritada gezenler
    /// huylarına göre dövüşe girer (CreatureSim.Wild.cs); saldırılar kamptakilerle aynıdır (CreatureSim.Fight.cs).
    /// Türlerin davranışı öteki dosyalardadır; burada ortak hareket, görüş, haber ve vurulma vardır.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private const float Body = 0.7f;        // Yürürken engellere bıraktığı pay
        private const int LookEvery = 6;        // Görüş bu kadar tikte bir tazelenir
        private const float Arrive = 0.5f;

        private readonly ICreatureWorld _world;
        private readonly CreatureSettings _set; // Oynarken değiştirilebilsin diye kopyalanmaz
        private readonly List<Creature> _creatures = new List<Creature>();
        private readonly List<Clan> _clans = new List<Clan>();
        private readonly List<CreatureEvent> _events = new List<CreatureEvent>();
        private readonly List<Creature> _shown = new List<Creature>();
        private IReadOnlyList<CreatureTarget> _targets = Array.Empty<CreatureTarget>();
        private IReadOnlyList<VillageSpot> _villages = Array.Empty<VillageSpot>();
        private uint _random;
        private float _step; // Bu tikte 1 birim/saniyenin karşılığı

        public IReadOnlyList<Creature> Creatures => _creatures;
        public IReadOnlyList<Clan> Clans => _clans;
        /// <summary>Son ClearEvents çağrısından beri olanlar.</summary>
        public IReadOnlyList<CreatureEvent> Events => _events;
        public long Tick { get; private set; }
        public int Day { get; private set; }
        public bool IsNight { get; private set; }

        public CreatureSim(ICreatureWorld world, CreatureSettings settings, uint seed)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _set = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = seed == 0 ? 1 : seed; // xorshift sıfırdan çıkamaz
            _step = 1f / WorldClock.TicksPerSecond;
        }

        // ---- Kurulum ----

        /// <param name="tier">Bölgenin zorluğu, 1-5: canı ve hasarı değiştirir. 3, sayıların yazıldığı hâlidir.</param>
        public Clan AddClan(Family family, float x, float y, bool isBoss, int tier = 3, CreatureMods mods = CreatureMods.None)
        {
            var clan = new Clan { Id = _clans.Count, Family = family, X = x, Y = y, IsBoss = isBoss, Tier = tier, ModPool = mods };
            _clans.Add(clan);
            return clan;
        }

        public Creature Add(Clan clan, Species species, float x, float y, float radius)
        {
            if (clan == null) throw new ArgumentNullException(nameof(clan));
            var c = new Creature { Id = _creatures.Count, Clan = clan, Species = species, X = x, Y = y, PrevX = x, PrevY = y, Radius = radius, SpotX = x, SpotY = y };
            c.Side = c.Id % 2 == 0 ? 1 : -1;
            _creatures.Add(c);
            clan.List.Add(c);
            Settle(c);
            return c;
        }

        /// <summary>Sergi örneği: tek başına, olduğu yerde hareketlerini gösterir.</summary>
        public Creature AddShow(Species species, float x, float y, float radius)
        {
            Clan clan = AddClan((Family)((int)species / 4), x, y, true);
            clan.IsShow = true;
            var c = new Creature { Id = _creatures.Count, Clan = clan, Species = species, X = x, Y = y, PrevX = x, PrevY = y, Radius = radius, SpotX = x, SpotY = y, IsShow = true };
            _creatures.Add(c);
            clan.List.Add(c);
            _shown.Add(c);
            return c;
        }

        /// <summary>Yaratığı oyundan bütünüyle kaldırır (sergi alanı boşaltılırken).</summary>
        public void Remove(Creature c)
        {
            Set(c, Mood.Dead);
            c.DeadDay = int.MaxValue;
        }

        /// <summary>Türün başlangıç yeri ve hâli.</summary>
        private void Settle(Creature c)
        {
            Clan clan = c.Clan;
            c.MaxHealth = clan.IsShow ? 0 : (c.Species == Species.Scout ? _set.ScoutHealth : _set.TrialHealth[(int)c.Species]) * TierOf(_set.TierHealth, clan);
            c.Power = clan.IsShow ? 1 : TierOf(_set.TierDamage, clan);
            c.Health = Math.Max(1, c.MaxHealth); c.AfflictionList.Clear();
            c.Sink = 0;
            switch (c.Species)
            {
                case Species.Cub: if (!clan.IsBoss) Scatter(c, _set.CubRoamMin, _set.CubRoamMax); break;
                case Species.Scout: if (!clan.IsBoss) Scatter(c, _set.ScoutRoamMin, _set.ScoutRoamMax); break;
                case Species.Crawler: Set(c, Mood.Buried); c.Sink = 1; break;
                case Species.Digger: Set(c, Mood.Buried); c.Sink = 1; break;
                case Species.Sentry: Scatter(c, 10, 18); c.SpotX = c.X; c.SpotY = c.Y; Set(c, Mood.Frozen); break;
                case Species.Pebble:
                    Creature first = clan.List.Find(m => m.Species == Species.Pebble && m != c);
                    if (first == null) Scatter(c, 13, 24);
                    else if (TryAround(first.SpotX, first.SpotY, 1.3f, 2.2f, 0.4f, out float x, out float y)) { c.X = x; c.Y = y; }
                    else { c.X = first.SpotX; c.Y = first.SpotY; }
                    c.SpotX = c.X; c.SpotY = c.Y;
                    Set(c, Mood.Pile); c.Sink = PileSink; break;
                case Species.Carved: Set(c, Mood.Guard); break;
            }
            c.PrevX = c.X; c.PrevY = c.Y;
            SetMods(c, RollMods(c));
        }

        /// <summary>Kampından yürüyerek gidilebilen, istenen uzaklıkta bir yere koyar.</summary>
        private void Scatter(Creature c, float min, float max)
        {
            for (int i = 0; i < 60; i++)
            {
                float d = Distance(c.X, c.Y, c.Clan.X, c.Clan.Y);
                if (d >= min && d <= max) return;
                float a = Next() * 2 * MathF.PI, r = 5 + Next() * 9, x = c.X + MathF.Cos(a) * r, y = c.Y + MathF.Sin(a) * r;
                float e = Distance(x, y, c.Clan.X, c.Clan.Y);
                if (e > max || e < min && e < d || !IsClear(c.X, c.Y, x, y)) continue;
                c.X = x; c.Y = y;
            }
        }

        // ---- Tik ----

        /// <param name="hour">Oyun içi saat, 0-24.</param>
        /// <param name="day">Günün sırası; gece yarısı artar.</param>
        public void Step(IReadOnlyList<CreatureTarget> targets, IReadOnlyList<VillageSpot> villages, float hour, int day)
        {
            Tick++;
            _targets = targets; _villages = villages; Day = day; IsNight = _set.IsNight(hour);
            bool morning = hour >= _set.NightEnd;
            foreach (Creature c in _creatures) { c.PrevX = c.X; c.PrevY = c.Y; c.IsMoving = false; c.IsStirring = false; }
            _siege.Clear();
            LeaveTrails();
            StepRaids();
            StepZones();
            foreach (Creature c in _creatures)
            {
                if (c.IsShow) { StepShow(c); continue; }
                StepAfflictions(c);
                if (StepHeld(c)) continue;
                if (c.Mods != CreatureMods.None && c.IsAlive) StepElite(c);
                if (c.IsCamp || c.IsGuard || c.IsTrial && TrialsFight) { StepFoe(c); continue; }
                if (c.IsTrial) { StepTrial(c); continue; }
                if (!c.IsAlive) { if (day > c.DeadDay && morning) Revive(c); continue; }
                if (!c.IsFighting) StepPush(c);
                if (!IsActive(c)) { c.Watching = -1; if (c.IsFighting) StopFight(c, true); continue; }
                Look(c);
                if (StepWild(c)) continue;
                if (Tick % 30 == c.Id % 30) Growl(c);
                switch (c.Species)
                {
                    case Species.Cub: StepCub(c); break;
                    case Species.Rammer: StepRammer(c); break;
                    case Species.Scout: StepScout(c); break;
                    case Species.GreatHorn: StepGreatHorn(c); break;
                    case Species.Crawler: StepCrawler(c); break;
                    case Species.Sentry: StepSentry(c); break;
                    case Species.Lantern: StepLantern(c); break;
                    case Species.Caller: StepCaller(c); break;
                    case Species.Pebble: StepPebble(c); break;
                    case Species.Carved: StepCarved(c); break;
                    case Species.Digger: StepDigger(c); break;
                    default: StepHearth(c); break;
                }
                float sink = SinkOf(c.Mood), rate = _step / 0.5f;
                c.Sink = c.Sink < sink ? Math.Min(sink, c.Sink + rate) : Math.Max(sink, c.Sink - rate);
            }
        }

        /// <summary>
        /// Olaylar iki Step arasında birikir: oyuncunun vuruşu Step'ten önce gelir. Dinleyen, okuduktan sonra temizler.
        /// </summary>
        public void ClearEvents() => _events.Clear();

        private void Revive(Creature c)
        {
            c.X = c.Clan.X; c.Y = c.Clan.Y;
            if (TryAround(c.Clan.X, c.Clan.Y, 2, 9, Body, out float x, out float y)) { c.X = x; c.Y = y; }
            c.SpotX = c.PrevX = c.X; c.SpotY = c.PrevY = c.Y;
            c.Target = -1; c.HasGoal = false; c.PushEnd = 0; c.NextFight = 0; c.IsFighting = c.IsProvoked = false;
            Set(c, Mood.Calm);
            Settle(c);
        }

        private bool IsActive(Creature c)
        {
            if (c.Clan.Raid != RaidState.None || c.Mood == Mood.Track || c.Mood == Mood.Found || c.Mood == Mood.Report || c.Mood == Mood.Return) return true;
            foreach (CreatureTarget t in _targets)
                if (!t.IsTurret && Math.Abs(t.X - c.X) < _set.ActiveRange && Math.Abs(t.Y - c.Y) < _set.ActiveRange) return true;
            return false;
        }

        private const float PileSink = 0.42f;
        private static float SinkOf(Mood mood) => mood == Mood.Buried || mood == Mood.Dig || mood == Mood.Bury || mood == Mood.Rumble ? 1 : mood == Mood.Pile ? PileSink : 0;

        // ---- Görüş ----

        /// <summary>Gördüğü en yakın oyuncu. Kamp alarmdaysa gördüğünün yerini aileye bildirir.</summary>
        private void Look(Creature c)
        {
            if (Tick < c.NextLook) return;
            c.NextLook = Tick + LookEvery;
            c.Watching = -1;
            float best = (IsNight ? _set.SightNight : _set.SightDay) + c.Radius;
            if (c.Species == Species.Scout) best += _set.ScoutSightBonus;
            if (c.Species == Species.Lantern && IsNight) best = _set.LanternSight;
            float lit = Math.Max(best, _set.SightDay + c.Radius);
            if (c.Mood == Mood.Sleep) { best *= _set.SleepScale; lit *= _set.SleepScale; }
            float nearest = float.MaxValue;
            for (int i = 0; i < _targets.Count; i++)
            {
                CreatureTarget t = _targets[i];
                if (t.IsIgnored) continue;
                float d = Distance(t.X, t.Y, c.X, c.Y), seen = t.IsCrouching ? d / _set.CrouchScale : d;
                if (seen >= (t.IsLit ? lit : best) || seen >= nearest || d >= _set.SafeGap && (t.IsHidden || _world.IsViewBlocked(c.X, c.Y, t.X, t.Y))) continue;
                c.Watching = i;
                nearest = seen;
            }
            if (c.Watching >= 0 && Tick < c.Clan.AlarmUntil) { c.Clan.AlarmX = _targets[c.Watching].X; c.Clan.AlarmY = _targets[c.Watching].Y; }
        }

        /// <summary>Görüşe bakmadan en yakın oyuncu: toprağın altındakiler adımı duyar.</summary>
        private int Nearest(Creature c, out float distance)
        {
            int at = -1;
            distance = float.MaxValue;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].IsIgnored) continue;
                float d = Distance(_targets[i].X, _targets[i].Y, c.X, c.Y);
                if (d < distance) { distance = d; at = i; }
            }
            return at;
        }

        private void Alarm(Clan clan, float x, float y)
        {
            clan.AlarmX = x; clan.AlarmY = y;
            clan.AlarmUntil = Tick + Ticks(_set.AlarmTime);
        }

        private bool IsAlarmed(Creature c) => Tick < c.Clan.AlarmUntil;
        private float FromHome(Creature c) => Distance(c.X, c.Y, c.Clan.X, c.Clan.Y);
        private float To(Creature c, int target) => Distance(c.X, c.Y, _targets[target].X, _targets[target].Y);

        // ---- Hareket ----

        private void Face(Creature c, float x, float y)
        {
            float a = x - c.X, b = y - c.Y, d = MathF.Sqrt(a * a + b * b);
            if (d > 0.01f) { c.FaceX = a / d; c.FaceY = b / d; }
        }

        private void FaceTarget(Creature c, int target) => Face(c, _targets[target].X, _targets[target].Y);

        /// <summary>Engelin yanından dolanarak bir adım atar. Hiç yer yoksa false.</summary>
        private bool Advance(Creature c, float dx, float dy, float speed, bool avoid = true)
        {
            float step = speed * _step;
            bool stuck = !Fits(c, c.X, c.Y); // Üstüne bina kurulduysa dışarı çıkabilsin
            for (int k = 0; k < (avoid ? 6 : 1); k++)
            {
                float angle = (k + 1) / 2 * 0.55f * (k % 2 == 0 ? -c.Side : c.Side), cos = MathF.Cos(angle), sin = MathF.Sin(angle);
                float x = c.X + (dx * cos - dy * sin) * step, y = c.Y + (dx * sin + dy * cos) * step;
                if (!(stuck ? _world.IsGround(x, y) : Fits(c, x, y)) || Bumps(c, x, y)) continue;
                if (k > 0) c.Side = k % 2 == 0 ? -c.Side : c.Side;
                c.X = x; c.Y = y;
                c.IsMoving = true;
                c.Blocked = k < 3 ? 0 : c.Blocked + 1;
                return true;
            }
            c.Blocked++;
            if (c.Blocked % 40 == 0) c.Side = -c.Side;
            return false;
        }

        /// <summary>Oyuncunun ya da ailesinden birinin içine giriyor mu? Uzaklaşan adım serbesttir.</summary>
        private bool Bumps(Creature c, float x, float y)
        {
            foreach (CreatureTarget t in _targets)
            {
                if (t.IsIgnored) continue;
                float now = Distance(c.X, c.Y, t.X, t.Y), then = Distance(x, y, t.X, t.Y);
                if (then < c.Radius + 0.9f && then < now) return true;
            }
            foreach (Creature o in c.Clan.List)
            {
                if (o == c || !o.IsSolid) continue;
                float then = Distance(x, y, o.X, o.Y);
                if (then < (c.Radius + o.Radius) * 0.8f && then < Distance(c.X, c.Y, o.X, o.Y)) return true;
            }
            return false;
        }

        /// <returns>Vardıysa true.</returns>
        private bool MoveTo(Creature c, float x, float y, float speed, float arrive = Arrive)
        {
            float a = x - c.X, b = y - c.Y, d = MathF.Sqrt(a * a + b * b);
            if (d <= arrive) return true;
            Face(c, x, y);
            Advance(c, a / d, b / d, Math.Min(speed, d / _step));
            return false;
        }

        /// <summary>Kampındaki bir yere, gerekirse ağaçların ve suyun çevresinden döner.</summary>
        private bool GoHome(Creature c, float x, float y, float speed, float arrive = 1)
        {
            if (Distance(c.X, c.Y, x, y) <= arrive) return true;
            if ((Tick + c.Id) % 15 == 0) c.ClearHome = Distance(c.X, c.Y, x, y) < 40 && IsClear(c.X, c.Y, x, y);
            if (c.ClearHome && c.Blocked < 60) return MoveTo(c, x, y, speed, arrive);
            DistanceField field = c.Clan.HomeField ?? (c.Clan.HomeField = new DistanceField(_world, c.Clan.X, c.Clan.Y, 150, 6));
            field.Step(400);
            if (FromHome(c) > 7 && field.TryNext(c.X, c.Y, out float nx, out float ny)) { MoveTo(c, nx, ny, speed, 0.1f); return false; }
            MoveTo(c, x, y, speed, arrive);
            return FromHome(c) < 9 && c.Blocked > 90; // Kamptaki yeri kapalıysa olduğu yerde kalır
        }

        /// <summary>Bir halkanın içinde kısa yürüyüşlerle gezer.</summary>
        private void Roam(Creature c, float x, float y, float min, float max, float speed)
        {
            if (c.HasGoal)
            {
                if (!MoveTo(c, c.GoalX, c.GoalY, speed) && c.Blocked < 30) return;
                c.HasGoal = false; c.Blocked = 0;
                c.WaitUntil = Tick + Ticks(0.8f + Next() * 3);
                return;
            }
            if (Tick < c.WaitUntil) return;
            float now = Distance(c.X, c.Y, x, y);
            for (int i = 0; i < 10; i++)
            {
                float a = Next() * 2 * MathF.PI, r = 3 + Next() * Math.Min(12, max), gx = c.X + MathF.Cos(a) * r, gy = c.Y + MathF.Sin(a) * r;
                float d = Distance(gx, gy, x, y);
                if (d > max && d >= now || d < min && d <= now || !IsClear(c.X, c.Y, gx, gy)) continue;
                c.GoalX = gx; c.GoalY = gy; c.HasGoal = true;
                return;
            }
            c.WaitUntil = Tick + 20;
        }

        /// <summary>Halkadan çok uzaktaysa önce kampa döner, sonra gezer.</summary>
        private void RoamHome(Creature c, float min, float max, float speed)
        {
            if (FromHome(c) > max + 15) { c.HasGoal = false; GoHome(c, c.Clan.X, c.Clan.Y, speed * 1.4f); }
            else Roam(c, c.Clan.X, c.Clan.Y, min, max, speed);
        }

        private void SleepAtHome(Creature c)
        {
            if (GoHome(c, c.SpotX, c.SpotY, _set.WalkSpeed * 1.5f)) { if (c.Mood != Mood.Sleep) Set(c, Mood.Sleep); }
            else if (c.Mood == Mood.Sleep) Set(c, Mood.Calm);
        }

        private bool IsClear(float x, float y, float toX, float toY)
        {
            float d = Distance(x, y, toX, toY);
            int n = Math.Max(1, (int)MathF.Ceiling(d / 0.8f));
            for (int i = 1; i <= n; i++)
                if (!_world.CanStand(x + (toX - x) * i / n, y + (toY - y) * i / n, Body)) return false;
            return true;
        }

        private bool TryAround(float x, float y, float min, float max, float body, out float px, out float py)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = Next() * 2 * MathF.PI, r = min + Next() * (max - min);
                px = x + MathF.Cos(a) * r; py = y + MathF.Sin(a) * r;
                if (_world.CanStand(px, py, body)) return true;
            }
            px = x; py = y;
            return false;
        }

        // ---- Vurulma ----

        /// <summary>Oyuncunun darbesi: iter, canını düşürür; gezen yaratık karşılık verir ve ailesini çağırır. source: vuran dövüşçü.</summary>
        public void Hit(Creature c, float damage, float dirX, float dirY, float pushSeconds, int source = -1)
        {
            if (!c.IsSolid) return;
            float d = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (d < 0.001f) { dirX = 1; dirY = 0; d = 1; }
            Say(CreatureEventKind.Hit, c);
            if (c.IsShow || c.IsCamp && c.Mood == Mood.Sleep) return; // Boss sırası gelene kadar uyandırılamaz
            if (c.Species != Species.Caller && c.Species != Species.Hearth) // Köklüler yerinden oynamaz
            { c.PushX = dirX / d; c.PushY = dirY / d; c.PushEnd = Tick + Ticks(pushSeconds); }
            if (c.IsTrial || c.IsCamp || c.IsGuard) { Hurt(c, damage, source); return; }
            Hurt(c, damage, source);
            if (!c.IsAlive) return;
            if (c.Mood == Mood.Pile) Spill(c);
            Provoke(c);
        }

        private void StepPush(Creature c)
        {
            if (Tick >= c.PushEnd) return;
            float s = _set.PushSpeed * _step, x = c.X + c.PushX * s, y = c.Y + c.PushY * s;
            if (Fits(c, x, y)) { c.X = x; c.Y = y; }
        }

        // ---- Aileler karşılaşınca ----

        /// <summary>Gezen yaratık başka aileden birine rastlarsa hırlar ve kampına doğru uzaklaşır.</summary>
        private void Growl(Creature c)
        {
            if (c.Mood != Mood.Calm || Tick < c.LostSince || c.Species != Species.Cub && c.Species != Species.Scout && c.Species != Species.Lantern) return;
            foreach (Creature o in _creatures)
            {
                if (o.Family == c.Family || !o.IsSolid || o.IsShow || o.IsTrial || o.IsCamp || o.IsGuard || o.Mood == Mood.Pile || Math.Abs(o.X - c.X) > 7 || Math.Abs(o.Y - c.Y) > 7) continue;
                Face(c, o.X, o.Y);
                Say(CreatureEventKind.Growled, c);
                float a = c.X - o.X, b = c.Y - o.Y, d = Math.Max(0.1f, MathF.Sqrt(a * a + b * b));
                c.GoalX = c.X + a / d * 10; c.GoalY = c.Y + b / d * 10; c.HasGoal = true;
                c.LostSince = Tick + Ticks(6);
                return;
            }
        }

        // ---- Küçük işler ----

        private void Set(Creature c, Mood mood, float seconds = 0)
        {
            c.Mood = mood; c.MoodStart = Tick; c.MoodEnd = Tick + Ticks(seconds); c.Blocked = 0;
        }

        private void Say(CreatureEventKind kind, Creature c) => _events.Add(new CreatureEvent(kind, c, c.X, c.Y));
        private static int Ticks(float seconds) => (int)MathF.Round(seconds * WorldClock.TicksPerSecond);
        private static float Distance(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private float Next()
        {
            _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
            return (_random & 0xFFFFFF) / 16777216f;
        }
    }
}
