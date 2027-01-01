using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Yerdeki tecrübe topları: ölen yaratıktan, kutudan ve sandıktan düşer, üstüne basanındır.</summary>
    public sealed class XpOrbs
    {
        private const int Most = 400;    // Bütün haritada
        private const int MostSent = 80; // Bir misafire giden

        private readonly CreatureSim _sim;
        private readonly CampSettings _set;
        private readonly Func<float, float, float, bool> _isFree;
        private readonly List<XpOrb> _orbs = new List<XpOrb>();
        private int _number;
        private uint _random;

        public IReadOnlyList<XpOrb> All => _orbs;

        /// <param name="isFree">(x, y, gövde) boş mu.</param>
        public XpOrbs(CreatureSim sim, CampSettings settings, Func<float, float, float, bool> isFree, uint seed)
        {
            _sim = sim; _set = settings; _isFree = isFree;
            _random = seed == 0 ? 1 : seed;
        }

        /// <summary>Tecrübeyi toplara bölüp çevreye saçar. Yer kalmadıysa sonuncusu büyür.</summary>
        public void Drop(int amount, float x, float y, float spread)
        {
            if (amount <= 0) return;
            int count = Math.Max(1, (int)Math.Ceiling(amount / (double)Math.Max(1, _set.OrbSize)));
            float turn = Next() * 2 * MathF.PI;
            for (int i = 0; i < count; i++)
            {
                int part = amount / count + (i < amount % count ? 1 : 0);
                if (_orbs.Count >= Most) { XpOrb last = _orbs[Most - 1]; last.Amount += part; _orbs[Most - 1] = last; continue; }
                float q = turn + i * 2 * MathF.PI / count, r = count == 1 ? 0 : spread + 0.8f + Next() * 1.2f, ox = x + MathF.Cos(q) * r, oy = y + MathF.Sin(q) * r;
                if (!_isFree(ox, oy, 0.5f)) { ox = x; oy = y; }
                _orbs.Add(new XpOrb { Id = _number++, X = ox, Y = oy, Amount = part, ReadyTick = _sim.Tick + (int)MathF.Round(_set.OrbDelay * WorldClock.TicksPerSecond) });
            }
        }

        /// <param name="taken">(oyuncu, top)</param>
        public void Step(IReadOnlyList<CreatureTarget> targets, Action<int, XpOrb> taken)
        {
            for (int k = _orbs.Count - 1; k >= 0; k--)
            {
                XpOrb o = _orbs[k];
                if (_sim.Tick < o.ReadyTick) continue;
                int who = -1; float best = _set.OrbReach;
                for (int i = 0; i < targets.Count; i++)
                {
                    float a = targets[i].X - o.X, b = targets[i].Y - o.Y, d = MathF.Sqrt(a * a + b * b);
                    if (!targets[i].IsIgnored && d < best) { who = i; best = d; }
                }
                if (who < 0) continue;
                _orbs.RemoveAt(k);
                taken(who, o);
            }
        }

        /// <summary>Misafire bu noktaya en yakın toplar gider.</summary>
        internal void Capture(List<XpOrb> to, float x, float y)
        {
            to.Clear(); to.AddRange(_orbs);
            if (to.Count <= MostSent) return;
            float Gap(XpOrb o) => (o.X - x) * (o.X - x) + (o.Y - y) * (o.Y - y);
            to.Sort((a, b) => Gap(a).CompareTo(Gap(b)));
            to.RemoveRange(MostSent, to.Count - MostSent);
        }

        public void Clear() => _orbs.Clear();
        internal void Mirror(List<XpOrb> orbs) { _orbs.Clear(); _orbs.AddRange(orbs); }

        private float Next()
        {
            _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
            return (_random & 0xFFFFFF) / 16777216f;
        }
    }
}
