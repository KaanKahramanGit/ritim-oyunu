using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Base koruyucularının yaratık tarafı: düşman ayrımı, yerleri ve köklü boss'un toprağın altından yer değiştirmesi. GuardSim yönetir.</summary>
    public sealed partial class CreatureSim
    {
        private const float GuardGap = 3.2f; // Çıktığı yerde rakiple arasında kalan

        /// <summary>Base koruyucuları dışındaki yaratıklar: odadaki herkeste aynı sayıdadır.</summary>
        public int WildCount { get { int n = 0; foreach (Creature c in _creatures) if (!c.IsGuard) n++; return n; } }

        internal Clan AddGuardClan(Family family, Box area, Box sight, Func<int, bool> isFoe)
        {
            Clan clan = AddClan(family, area.CentreX, area.CentreY, true);
            clan.IsShow = true; // baskına ve haberleşmeye katılmaz
            clan.Area = area; clan.Sight = sight; clan.IsFoe = isFoe;
            return clan;
        }

        internal Creature AddGuard(Clan clan, Species species, float radius)
        {
            Creature c = Add(clan, species, clan.X, clan.Y, radius);
            c.IsGuard = true;
            Remove(c);
            return c;
        }

        /// <summary>Yerini base'in çevresinde boş bir noktaya alır.</summary>
        internal void PlaceGuard(Creature c, float gap, float angle)
        {
            for (int i = 0; i < 48; i++)
            {
                float a = angle + i * 2 * MathF.PI / 16, r = gap + i / 16 * 2.5f, x = c.Clan.X + MathF.Cos(a) * r, y = c.Clan.Y + MathF.Sin(a) * r;
                if (!Fits(c, x, y)) continue;
                c.SpotX = x; c.SpotY = y;
                return;
            }
            c.SpotX = c.Clan.X; c.SpotY = c.Clan.Y + gap;
        }

        private CreatureArms ArmsOf(Creature c) => c.IsGuard && IsBoss(c) ? _set.Guard.Arms[(int)c.Family] : _set.Arms[(int)c.Species];

        /// <summary>Saldıran bu yaratık bu hedefe vurur mu?</summary>
        private bool Preys(Creature c, int target) => c.IsGuard ? (_targets[target].IsPrey || _targets[target].IsGuardPrey) && c.Clan.IsFoe(target) : _targets[target].IsPrey;

        private bool SeesFoe(Creature c, int target) => !(c.IsCamp || c.IsGuard) || c.Clan.Sight.Contains(_targets[target].X, _targets[target].Y);

        /// <summary>Toprağa girmiş boss: batar, hedefin yanında çıkar. Doğruysa başka bir şey yapmaz.</summary>
        private bool StepBurrow(Creature c)
        {
            if (c.Mood != Mood.Bury && c.Mood != Mood.Emerge) return false;
            float rate = _step / _set.Guard.BurrowTime;
            if (c.Mood == Mood.Emerge)
            {
                c.Sink = Math.Max(0, c.Sink - rate); c.IsStirring = c.Sink > 0.5f;
                if (c.Sink <= 0) Set(c, Mood.Calm);
                return true;
            }
            c.Sink = Math.Min(1, c.Sink + rate);
            if (c.Sink < 1) return true;
            c.X = c.PrevX = c.GoalX; c.Y = c.PrevY = c.GoalY;
            Set(c, Mood.Emerge);
            Say(CreatureEventKind.Emerged, c);
            return true;
        }

        /// <summary>Yürüyemeyen boss uzaktaki hedefine toprağın altından gider; hedef kalmayınca yerine döner.</summary>
        private bool TryBurrow(Creature c, int target)
        {
            if (Tick < c.NextBurrow) return false;
            if (target < 0)
            {
                if (Distance(c.X, c.Y, c.SpotX, c.SpotY) < 3) return false;
                return Dive(c, c.SpotX, c.SpotY);
            }
            if (To(c, target) - c.Radius < _set.Guard.BurrowRange) return false;
            CreatureTarget t = _targets[target];
            float home = MathF.Atan2(c.Clan.Y - t.Y, c.Clan.X - t.X), gap = c.Radius + GuardGap, now = To(c, target);
            for (int i = 0; i < 16; i++) // Önce base'in tarafında, olmazsa çevresinde
            {
                float a = home + (i + 1) / 2 * 0.39f * (i % 2 == 0 ? 1 : -1), x = t.X + MathF.Cos(a) * gap, y = t.Y + MathF.Sin(a) * gap;
                if (Fits(c, x, y)) return Dive(c, x, y);
            }
            // Hedef alanın dışında: gidebildiği en yakın yere
            for (float r = gap + 2; r < now - 3; r += 2)
            {
                float x = t.X + MathF.Cos(home) * r, y = t.Y + MathF.Sin(home) * r;
                if (Fits(c, x, y)) return Dive(c, x, y);
            }
            return false;
        }

        private bool Dive(Creature c, float x, float y)
        {
            c.GoalX = x; c.GoalY = y;
            c.NextBurrow = Tick + Ticks(_set.Guard.BurrowRest);
            Set(c, Mood.Bury);
            return true;
        }
    }
}
