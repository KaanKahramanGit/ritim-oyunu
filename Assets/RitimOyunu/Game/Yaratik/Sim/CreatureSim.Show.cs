using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Sergi: her türden bir örnek, oyundaki hareketlerini durmadan sırayla gösterir. Oyuncuya tepki vermez.</summary>
    public sealed partial class CreatureSim
    {
        private readonly struct Act
        {
            public readonly Mood Mood; public readonly float Seconds, X, Y; public readonly bool Stirs; public readonly CreatureEventKind? Event;
            /// <param name="x">Hareketin sonunda, sergideki yerine göre bulunduğu nokta.</param>
            public Act(Mood mood, float seconds, float x, float y, bool stirs = false, CreatureEventKind? e = null) { Mood = mood; Seconds = seconds; X = x; Y = y; Stirs = stirs; Event = e; }
        }

        private static readonly Act[][] Shows =
        {
            new[] { new Act(Mood.Calm, 2.2f, 5, 1), new Act(Mood.Curious, 1.2f, 5, 1, false, CreatureEventKind.Noticed), new Act(Mood.Flee, 0.9f, -5, 0), new Act(Mood.Calm, 1.2f, -5, 0) },
            new[] { new Act(Mood.Calm, 1.5f, -6, 0), new Act(Mood.Windup, 1, -6, 0), new Act(Mood.Charge, 0.5f, 6, 0, false, CreatureEventKind.Charged), new Act(Mood.Stunned, 2, 6, 0, false, CreatureEventKind.Stunned), new Act(Mood.Calm, 3, -6, 0) },
            new[] { new Act(Mood.Calm, 1.8f, 4, 2), new Act(Mood.Stare, 1.5f, 4, 2, false, CreatureEventKind.Noticed), new Act(Mood.Track, 1.6f, -1, -2), new Act(Mood.Found, 1.2f, -1, -2), new Act(Mood.Report, 0.6f, -6, 0), new Act(Mood.Calm, 1, -6, 0) },
            new[] { new Act(Mood.Calm, 2, 1.5f, 0), new Act(Mood.Roar, 1.6f, 1.5f, 0, false, CreatureEventKind.Roared), new Act(Mood.Calm, 1, 1.5f, 0), new Act(Mood.Calm, 2, -1.5f, 0) },
            new[] { new Act(Mood.Buried, 1.6f, -4, 0, true), new Act(Mood.Emerge, 0.6f, -4, 0, false, CreatureEventKind.Emerged), new Act(Mood.Hunt, 1, 4, 0), new Act(Mood.Hunt, 0.8f, 4, 0), new Act(Mood.Return, 1.4f, -4, 0), new Act(Mood.Bury, 0.8f, -4, 0) },
            new[] { new Act(Mood.Frozen, 1.8f, -4, 0), new Act(Mood.Stalk, 0.5f, -1, 0), new Act(Mood.Frozen, 1.4f, -1, 0), new Act(Mood.Stalk, 0.6f, 3, 0), new Act(Mood.Frozen, 1.8f, 3, 0), new Act(Mood.Calm, 2, -4, 0) },
            new[] { new Act(Mood.Calm, 3.5f, 5, 1), new Act(Mood.Lure, 1.5f, 5, 1), new Act(Mood.Lure, 3.5f, -5, 0), new Act(Mood.Lure, 1.5f, -5, 0) },
            new[] { new Act(Mood.Calm, 1.2f, -3, 0), new Act(Mood.Calm, 1.6f, -3, 0, true), new Act(Mood.Roar, 1.6f, -3, 0, false, CreatureEventKind.Called), new Act(Mood.Calm, 3, 3, 0), new Act(Mood.Calm, 1, 3, 0), new Act(Mood.Calm, 3, -3, 0) } /* Çağıran ve Ocakkalp oyunda yerinden ayrılmaz, yürüyüşleri yalnız burada görünür */,
            new[] { new Act(Mood.Pile, 2.2f, -4, 0), new Act(Mood.Roll, 0.8f, 5, 0, false, CreatureEventKind.Scattered), new Act(Mood.Scattered, 1.2f, 5, 0), new Act(Mood.Calm, 2.4f, -4, 0) },
            new[] { new Act(Mood.Guard, 1.4f, -4, 0), new Act(Mood.Guard, 1.5f, 4, 1), new Act(Mood.Guard, 1.4f, 4, 1), new Act(Mood.Guard, 1.5f, -4, 0) },
            new[] { new Act(Mood.Dig, 1.6f, 4, 0), new Act(Mood.Rumble, 0.9f, 4, 0, true), new Act(Mood.Guard, 2, 4, 0, false, CreatureEventKind.Erupted), new Act(Mood.Bury, 0.8f, 4, 0), new Act(Mood.Dig, 1.6f, -4, 0) },
            new[] { new Act(Mood.Calm, 1.5f, -3, 0), new Act(Mood.Calm, 3, 3, 0), new Act(Mood.Calm, 1.5f, 3, 0), new Act(Mood.Calm, 3, -3, 0) }
        };

        private void StepShow(Creature c)
        {
            if (!c.IsAlive) return;
            Act[] acts = Shows[(int)c.Species];
            float total = 0;
            foreach (Act a in acts) total += a.Seconds;
            float t = (Tick * _step + c.Id * 0.7f) % total;
            Act last = acts[acts.Length - 1], now = last;
            foreach (Act a in acts)
            {
                now = a;
                if (t < a.Seconds) break;
                t -= a.Seconds; last = a;
            }
            if (c.MoodEnd <= Tick || c.Mood != now.Mood) // Yeni hareket
            {
                Set(c, now.Mood);
                c.MoodEnd = Tick + Math.Max(1, (long)((now.Seconds - t) / _step));
                if (now.Event.HasValue) Say(now.Event.Value, c);
                if (now.Mood == Mood.Guard && c.Species == Species.Digger) c.Sink = 0.5f;
            }
            float k = Math.Min(1, t / now.Seconds), x = c.SpotX + last.X + (now.X - last.X) * k, y = c.SpotY + last.Y + (now.Y - last.Y) * k;
            c.IsMoving = Distance(last.X, last.Y, now.X, now.Y) > 0.1f;
            if (c.IsMoving && now.Mood != Mood.Scattered) Face(c, c.SpotX + now.X + (now.X - last.X), c.SpotY + now.Y);
            c.X = x; c.Y = y;
            c.IsStirring = now.Stirs;
            float sink = SinkOf(c.Mood), rate = _step / 0.5f;
            c.Sink = c.Sink < sink ? Math.Min(sink, c.Sink + rate) : Math.Max(sink, c.Sink - rate);
        }
    }
}
