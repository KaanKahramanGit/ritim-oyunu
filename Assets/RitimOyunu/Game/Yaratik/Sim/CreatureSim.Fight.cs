using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Oyuncuya saldıran yaratıklar: kamptakiler, base koruyucuları, dövüşe giren gezenler ve düğmesi açıkken deneme alanındakiler. Her saldırı önce yerde uyarısını gösterir;
    /// uyarının yeri o anda kilitlenir, yani yana kaçan ya da dash atan kurtulur.
    /// </summary>
    public sealed partial class CreatureSim
    {
        private const float TargetBody = 0.6f;  // Oyuncunun gövdesi
        private const int ZoneTrace = 6;        // Vuran alan bu kadar tik daha listede kalır, misafirler de görsün
        private const float StrikeTime = 0.18f;

        private readonly List<DangerZone> _zones = new List<DangerZone>();
        private readonly List<CreatureBlow> _blows = new List<CreatureBlow>();
        private int _zoneNumber;

        /// <summary>Yerde görünen tehlikeler; başlamamış ve az önce vurmuş olanlar da içindedir.</summary>
        public IReadOnlyList<DangerZone> Zones => _zones;
        /// <summary>Son adımda oyunculara değen darbeler.</summary>
        public IReadOnlyList<CreatureBlow> Blows => _blows;
        /// <summary>Deneme alanındaki yaratıklar saldırıyor mu?</summary>
        public bool TrialsFight { get; private set; }

        public void SetTrialsFight(bool on)
        {
            if (TrialsFight == on) return;
            TrialsFight = on;
            foreach (Creature c in _trials)
            {
                if (!c.IsAlive) continue;
                Calm(c);
                c.HasGoal = !on; // Kapanınca yerine döner
            }
        }

        // ---- Kamp yaratıkları (CampSim yönetir) ----

        /// <param name="area">Dışına çıkmazlar.</param>
        /// <param name="sight">İçindeki oyuncuları görürler; dışarısı oyuncularındır.</param>
        /// <param name="free">(x, y, gövde) boş mu: çit ve eşyalar.</param>
        internal Clan AddCamp(Family family, int tier, Box area, Box sight, Func<float, float, float, bool> free)
        {
            Clan clan = AddClan(family, area.CentreX, area.CentreY, true, tier);
            clan.IsShow = true; // baskına ve haberleşmeye katılmaz
            clan.Area = area; clan.Sight = sight; clan.Free = free;
            return clan;
        }

        /// <summary>Kampın yaratığını sırasını bekler hâlde ekler: ortada görünmez.</summary>
        internal Creature AddCampCreature(Clan clan, Species species, float x, float y, float radius)
        {
            var c = new Creature { Id = _creatures.Count, Clan = clan, Species = species, X = x, Y = y, PrevX = x, PrevY = y, Radius = radius, SpotX = x, SpotY = y, IsCamp = true, Power = TierOf(_set.TierDamage, clan) };
            c.Side = c.Id % 2 == 0 ? 1 : -1;
            _creatures.Add(c);
            clan.List.Add(c);
            Remove(c);
            return c;
        }

        /// <summary>Yerinde, dolu canla ortaya çıkarır.</summary>
        internal void Spawn(Creature c, float healthScale, bool asleep = false)
        {
            Settle(c, _set.TrialHealth[(int)c.Species] * (c.IsCamp ? TierOf(_set.TierHealth, c.Clan) : 1) * healthScale);
            if (asleep) Set(c, Mood.Sleep); else Say(CreatureEventKind.Spawned, c);
        }

        /// <summary>Dövüş sürerken güçlenir: canının oranı değişmez.</summary>
        internal void Toughen(Creature c, float scale) { c.MaxHealth *= scale; c.Health *= scale; }

        internal void Wake(Creature c) { Set(c, Mood.Roar, _set.RoarTime); Say(CreatureEventKind.Roared, c); }

        /// <summary>Kamptan ya da deneme alanından kaldırır; hazırladığı saldırı da silinir.</summary>
        internal void Hide(Creature c) { Remove(c); c.AfflictionList.Clear(); DropZones(c); }

        /// <summary>Saldıran yaratığı yerinde baştan kurar.</summary>
        private void Settle(Creature c, float health)
        {
            c.X = c.PrevX = c.SpotX; c.Y = c.PrevY = c.SpotY;
            c.MaxHealth = c.Health = health; c.Mods = CreatureMods.None; c.Shield = 0; c.Souls = 0;
            c.Sink = 0; c.PushEnd = 0; c.IsMoving = false;
            c.AfflictionList.Clear();
            Calm(c);
        }

        private void Calm(Creature c)
        {
            c.Watching = -1; c.Cooldown = 0; c.Attack = null; c.HasGoal = false; c.HeldEnd = c.CharmEnd = 0;
            Array.Clear(c.Ready, 0, c.Ready.Length);
            DropZones(c);
            Set(c, Mood.Calm);
        }

        private void DropZones(Creature c) => _zones.RemoveAll(z => z.Creature == c && z.HitTick > Tick);

        // ---- Davranış ----

        private void StepFoe(Creature c)
        {
            c.Watching = -1;
            if (!c.IsAlive) return;
            if ((c.IsGuard || c.IsCamp) && StepBurrow(c)) return;
            StepPush(c);
            if (c.Mood == Mood.Sleep || StepAttack(c)) return;
            CreatureArms arms = ArmsOf(c);
            float speed = arms.Speed * Pace(c);
            int target = FoeTarget(c);
            if ((c.IsGuard || c.IsCamp) && arms.Speed <= 0 && Tick >= c.Cooldown && TryBurrow(c, target)) return;
            if (target < 0)
            {
                if (c.IsGuard && Defend(c)) return;
                if (speed > 0 && Tick >= c.PushEnd && c.Blocked < 60) MoveTo(c, c.SpotX, c.SpotY, speed * 0.6f, 1.2f);
                return;
            }
            c.Watching = target;
            FaceTarget(c, target);
            if (Tick < c.Cooldown) return;
            float gap = To(c, target) - c.Radius;
            for (int i = (c.OpenAttacks > 0 ? Math.Min(c.OpenAttacks, arms.Attacks.Length) : arms.Attacks.Length) - 1; i >= 0; i--)
            {
                CreatureAttack a = arms.Attacks[i];
                if (Tick < c.Ready[i] || gap < a.MinRange || gap > a.MaxRange) continue;
                Begin(c, a, i, target);
                return;
            }
            if (speed > 0 && Tick >= c.PushEnd && !IsTethered(c, c.X + c.FaceX, c.Y + c.FaceY) && gap > arms.Attacks[0].MaxRange * 0.7f) RunAt(c, target, speed);
        }

        /// <summary>Önü açıksa dümdüz, değilse kutuların ve çadırların çevresinden dolanarak oyuncuya koşar.</summary>
        private void RunAt(Creature c, int target, float speed)
        {
            CreatureTarget t = _targets[target];
            if (c.IsCamp)
            {
                if ((Tick + c.Id) % 10 == 0) c.ClearHome = SeesWay(c, t.X, t.Y);
                if (!c.ClearHome && PathTo(c.Clan, target).TryNext(c.X, c.Y, out float x, out float y)) { MoveTo(c, x, y, speed, 0.1f); return; }
            }
            MoveTo(c, t.X, t.Y, speed);
        }

        private bool SeesWay(Creature c, float x, float y)
        {
            int n = Math.Max(1, (int)MathF.Ceiling(Distance(c.X, c.Y, x, y) / 0.8f));
            for (int i = 1; i < n; i++) if (!Fits(c, c.X + (x - c.X) * i / n, c.Y + (y - c.Y) * i / n)) return false;
            return true;
        }

        /// <summary>Oyuncuya giden yollar. Kampın hepsi aynı aramayı kullanır; oyuncu yürüdükçe yenisi aranır, bitene kadar eskisi geçerlidir.</summary>
        private DistanceField PathTo(Clan clan, int target)
        {
            CreatureTarget t = _targets[target];
            if (!clan.Paths.TryGetValue(target, out FoePath path)) clan.Paths[target] = path = new FoePath();
            if (path.Next == null && (path.Ready == null || Tick - path.Since > 60 || Distance(t.X, t.Y, path.X, path.Y) > 2.5f))
            {
                path.Next = new DistanceField((x, y, r) => clan.Area.Contains(x, y, r) && clan.Free(x, y, r), t.X, t.Y, PathRadius, 3);
                path.Since = Tick; path.X = t.X; path.Y = t.Y;
            }
            if (path.Next != null && path.Stepped != Tick)
            {
                path.Stepped = Tick;
                path.Next.Step(150);
                if (path.Ready == null || path.Next.IsDone) path.Ready = path.Next;
                if (path.Next.IsDone) path.Next = null;
            }
            return path.Ready;
        }

        private const float PathRadius = 60; // avlunun bir ucundan ötekine

        /// <summary>Görebildiği en yakın oyuncu. Kamptakiler yalnız kampın içindekine bakar: kapının önü oyuncularındır.</summary>
        private int FoeTarget(Creature c)
        {
            int best = -1;
            float gap = c.IsCamp || c.IsGuard ? float.MaxValue : c.IsTrial ? _set.TrialSight : c.IsProvoked ? _set.ProvokedSight : _set.WildSight;
            for (int i = 0; i < _targets.Count; i++)
            {
                CreatureTarget t = _targets[i];
                if (!Preys(c, i) || t.IsHidden || !SeesFoe(c, i) || To(c, i) >= gap) continue;
                best = i; gap = To(c, i);
            }
            return best;
        }

        private void Begin(Creature c, CreatureAttack a, int number, int target)
        {
            bool angry = (c.IsCamp && (int)c.Species % 4 == 3 || c.Rages) && c.Health < c.MaxHealth * _set.AngryBelow; // Canı azalan boss hızlanır
            c.Attack = a; c.Struck = 0;
            c.Ready[number] = Tick + Ticks(a.Windup + a.Cooldown * (angry ? _set.AngryCooldown : 1));
            Set(c, a.Shape == AttackShape.Rain && a.IsSkill ? Mood.Roar : Mood.Windup, a.Windup);
            c.DirX = c.FaceX; c.DirY = c.FaceY;
            if (a.Shape != AttackShape.Rain) { AddZone(c, a, c.X, c.Y, a.Radius + (a.Shape == AttackShape.Charge ? 0 : c.Radius), 0); return; }
            int count = a.Count + (angry ? 2 : 0), seen = 0;
            for (int i = 0; i < _targets.Count && seen < count; i++) // Her oyuncunun ayağının altına bir tane
            {
                CreatureTarget t = _targets[i];
                if (!Preys(c, i) || t.IsHidden && i != target || !SeesFoe(c, i) || To(c, i) - c.Radius > a.MaxRange) continue;
                AddZone(c, a, t.X, t.Y, a.Radius, a.Gap * seen++);
            }
            for (; seen < count; seen++) // Kalanı hedefin çevresine
            {
                float q = Next() * 2 * MathF.PI, r = a.Radius + Next() * a.Spread;
                AddZone(c, a, _targets[target].X + MathF.Cos(q) * r, _targets[target].Y + MathF.Sin(q) * r, a.Radius, a.Gap * seen);
            }
        }

        private void AddZone(Creature c, CreatureAttack a, float x, float y, float radius, float delay) =>
            _zones.Add(new DangerZone { Id = _zoneNumber++, Creature = c, Attack = a, X = x, Y = y, DirX = c.DirX, DirY = c.DirY, Radius = radius, StartTick = Tick + Ticks(delay), HitTick = Tick + Ticks(delay + a.Windup) });

        /// <summary>Süren saldırı. Doğruysa başka bir şey yapmaz.</summary>
        private bool StepAttack(Creature c)
        {
            switch (c.Mood)
            {
                case Mood.Windup:
                case Mood.Roar:
                    if (c.Attack != null) { c.FaceX = c.DirX; c.FaceY = c.DirY; }
                    if (Tick < c.MoodEnd) return true;
                    if (c.Attack == null) { Set(c, Mood.Calm); return true; }
                    if (c.Attack.Shape == AttackShape.Charge) { c.Travelled = 0; Set(c, Mood.Charge); Say(CreatureEventKind.Charged, c); }
                    else Set(c, Mood.Strike, StrikeTime);
                    return true;
                case Mood.Strike:
                    if (Tick >= c.MoodEnd) Rest(c);
                    return true;
                case Mood.Charge:
                    StepRush(c);
                    return true;
                case Mood.Stunned:
                    if (Tick >= c.MoodEnd) Rest(c);
                    return true;
            }
            return false;
        }

        private void Rest(Creature c) { c.Cooldown = Tick + Ticks(c.Attack?.Rest ?? 0); c.Attack = null; Set(c, Mood.Calm); }

        /// <summary>Hücum: dümdüz gider, dönemez. Kutuya ya da çite toslarsa sersemler.</summary>
        private void StepRush(Creature c)
        {
            CreatureAttack a = c.Attack;
            float step = a.Speed * _step, x = c.X + c.DirX * step, y = c.Y + c.DirY * step;
            if (!Fits(c, x, y)) { Set(c, Mood.Stunned, _set.RamStun); Say(CreatureEventKind.Stunned, c); return; }
            if (IsTethered(c, x, y)) { Rest(c); return; }
            c.X = x; c.Y = y; c.IsMoving = true; c.Travelled += step;
            for (int i = 0; i < _targets.Count; i++)
            {
                if (!Preys(c, i) || (c.Struck & 1 << i) != 0 || To(c, i) > a.Radius + TargetBody) continue;
                c.Struck |= 1 << i;
                _blows.Add(new CreatureBlow(c, a, i, c.X - c.DirX * 2, c.Y - c.DirY * 2));
            }
            if (c.Travelled >= a.Length) Rest(c);
        }

        /// <summary>Süresi gelen alanlar içinde kalana vurur.</summary>
        private void StepZones()
        {
            _blows.Clear();
            foreach (DangerZone z in _zones)
            {
                if (!HitsNow(z) || z.Shape == AttackShape.Charge) continue; // Şeritte koşan yaratığın kendisi vurur
                for (int i = 0; i < _targets.Count; i++)
                    if (Preys(z.Creature, i) && IsInside(z, _targets[i].X, _targets[i].Y) && PatchBites(z, i)) _blows.Add(new CreatureBlow(z.Creature, z.Attack, i, z.X, z.Y));
            }
            _zones.RemoveAll(z => Tick >= z.HitTick + Math.Max(ZoneTrace, Ticks(z.Attack.Lasts)));
        }

        private bool HitsNow(DangerZone z) => z.HitTick == Tick || Tick > z.HitTick && Tick < z.HitTick + Ticks(z.Attack.Lasts);

        private readonly Dictionary<int, long> _patchNext = new Dictionary<int, long>();
        /// <summary>Yerde kalan izler içindekine aralıklarla değer; üst üste binen aynı elementten izler tek sayılır.</summary>
        private bool PatchBites(DangerZone z, int target)
        {
            if (z.Attack.Lasts <= 0) return true;
            int key = target * 4 + (int)z.Attack.Element;
            if (_patchNext.TryGetValue(key, out long next) && Tick < next) return false;
            _patchNext[key] = Tick + Ticks(z.Attack.Beat);
            return true;
        }

        private static bool IsInside(DangerZone z, float x, float y)
        {
            float d = Distance(x, y, z.X, z.Y);
            if (d > z.Radius + TargetBody) return false;
            if (z.Shape != AttackShape.Swing || d < TargetBody) return true;
            float dot = ((x - z.X) * z.DirX + (y - z.Y) * z.DirY) / d;
            return MathF.Acos(Math.Max(-1, Math.Min(1, dot))) <= z.Attack.Arc * MathF.PI / 360 + MathF.Asin(Math.Min(1, TargetBody / d));
        }
    }
}
