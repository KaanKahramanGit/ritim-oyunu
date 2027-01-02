using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Silahların yaratıklara yaptıkları: uyutma, çivileme, büyüleme, zincirleme. Yalnız canı olanlara işler; boss uyumaz ve büyülenmez.</summary>
    public sealed partial class CreatureSim
    {
        private const float CharmSight = 24, CharmRest = 1.2f, CharmDamage = 8;

        public static bool IsBoss(Creature c) => (int)c.Species % 4 == 3;
        public static bool IsSlowed(Creature c) => Pace(c) < 1;
        public static bool IsHeld(Creature c) => c.HeldEnd > 0;

        /// <summary>Yaratığın verdiği hasarın çarpanı.</summary>
        public static float Might(Creature c)
        {
            float might = 1;
            foreach (Affliction a in c.AfflictionList) might = Math.Min(might, a.Might);
            return might * c.Power * (1 + c.Souls * c.SoulMight);
        }

        /// <param name="lightly">Hasar uyandırır.</param>
        public void Hold(Creature c, float seconds, bool lightly)
        {
            if (!c.IsSolid || c.MaxHealth <= 0 || IsBoss(c) || c.IsCamp && c.Mood == Mood.Sleep) return;
            c.HeldEnd = Tick + Ticks(seconds); c.HeldLightly = lightly;
            c.Attack = null; DropZones(c);
            Set(c, Mood.Stunned, seconds);
            Say(CreatureEventKind.Stunned, c);
        }

        /// <summary>Bu kadar süre oyuncuyu bırakır, en yakınındaki yaratığa saldırır.</summary>
        public void Charm(Creature c, float seconds)
        {
            if (!c.IsSolid || c.MaxHealth <= 0 || IsBoss(c) || c.IsCamp && c.Mood == Mood.Sleep) return;
            if (Tick >= c.CharmEnd) { c.Attack = null; DropZones(c); Set(c, Mood.Calm); c.CharmStrike = Tick + Ticks(0.5f); }
            c.CharmEnd = Tick + Ticks(seconds);
        }

        /// <summary>Üstündeki zehrin kalan hasarı.</summary>
        public float PoisonLeft(Creature c)
        {
            float left = 0;
            foreach (Affliction a in c.AfflictionList) left += a.PerSecond * Math.Max(0, a.EndTick - Tick) * _step;
            return left;
        }

        public void ClearPoison(Creature c) => c.AfflictionList.RemoveAll(a => a.PerSecond > 0);

        /// <summary>Zincirin ucundaki yaratık bu noktadan length'ten uzağa gidemez.</summary>
        public void Drag(Creature c, float x, float y, float length)
        {
            float a = c.X - x, b = c.Y - y, d = MathF.Sqrt(a * a + b * b);
            if (d <= length || !c.IsAlive) return;
            float X = x + a / d * length, Y = y + b / d * length;
            if (Fits(c, X, Y)) { c.X = X; c.Y = Y; }
        }

        /// <returns>Doğruysa bu tikte kendi davranışı çalışmaz.</returns>
        private bool StepHeld(Creature c)
        {
            if (!c.IsAlive) { c.HeldEnd = c.CharmEnd = 0; return false; }
            if (c.HeldEnd > 0)
            {
                if (Tick < c.HeldEnd) { StepPush(c); return true; }
                c.HeldEnd = 0;
                if (c.Mood == Mood.Stunned) Set(c, Mood.Calm);
            }
            if (Tick >= c.CharmEnd) return false;
            StepPush(c);
            Creature foe = null;
            float best = CharmSight;
            foreach (Creature o in _creatures)
            {
                float gap = Distance(c.X, c.Y, o.X, o.Y);
                if (o == c || !o.IsSolid || o.IsShow || o.MaxHealth <= 0 || o.IsCamp != c.IsCamp || o.Clan == c.Clan && c.IsGuard || o.IsCamp && o.Mood == Mood.Sleep || gap >= best) continue;
                foe = o; best = gap;
            }
            if (foe == null) return true;
            float reach = c.Radius + foe.Radius + 0.8f;
            if (best > reach) { MoveTo(c, foe.X, foe.Y, Math.Max(_set.WalkSpeed * 1.6f, ArmsOf(c).Speed) * Pace(c), reach * 0.95f); return true; }
            Face(c, foe.X, foe.Y);
            if (Tick < c.CharmStrike) return true;
            c.CharmStrike = Tick + Ticks(CharmRest);
            Hit(foe, CharmDamage * Might(c), foe.X - c.X, foe.Y - c.Y, 0.1f);
            return true;
        }
    }
}
