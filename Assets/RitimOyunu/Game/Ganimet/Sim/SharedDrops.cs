using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Ganimet.Sim
{
    public struct SharedDrop
    {
        public int Id;
        /// <summary>Eşyanın numarası; anlamını haritaya bağlayan kod bilir.</summary>
        public int What;
        public float X, Y;
    }

    /// <summary>
    /// Yerdeki ortak ganimet: herkes görür, yalnız bir kişi alır. Kararı oda sahibi verir. Aynı tikte isteyenlerden yakın olan alır,
    /// eşitlikte zar atılır; oyuncu numarası üstünlük vermez.
    /// </summary>
    public sealed class SharedDrops
    {
        /// <summary>Ağdan en çok bu kadarı gider; maçtaki sandık ve boss sayısından fazladır.</summary>
        public const int Most = 64;
        /// <summary>Alma uzaklığı (harita birimi).</summary>
        public const float Reach = 5;
        private const float Slack = 2; // Misafirin yeri oda sahibine biraz geç gelir

        private struct Ask { public int Player, Id; public float Gap; }

        private readonly List<SharedDrop> _all = new List<SharedDrop>();
        private readonly List<Ask> _asks = new List<Ask>();
        private readonly Func<double> _random;
        private int _number;

        public IReadOnlyList<SharedDrop> All => _all;

        public SharedDrops(Func<double> random) { _random = random ?? throw new ArgumentNullException(nameof(random)); }

        public void Add(int what, float x, float y)
        {
            if (_all.Count >= Most) _all.RemoveAt(0);
            _all.Add(new SharedDrop { Id = _number++, What = what, X = x, Y = y });
        }

        /// <summary>Uzanılabilecek en yakın eşya; yoksa yanlış.</summary>
        public bool TryNearest(float x, float y, out SharedDrop drop)
        {
            drop = default; float best = Reach; bool any = false;
            foreach (SharedDrop d in _all) { float gap = Gap(d, x, y); if (gap < best) { best = gap; drop = d; any = true; } }
            return any;
        }

        /// <summary>Oyuncu almak istiyor; kimin aldığı Step'te belli olur.</summary>
        public void Want(int player, int id, float x, float y)
        {
            int at = _all.FindIndex(d => d.Id == id);
            if (at < 0) return;
            float gap = Gap(_all[at], x, y);
            if (gap < Reach + Slack) _asks.Add(new Ask { Player = player, Id = id, Gap = gap });
        }

        /// <param name="taken">(oyuncu, eşya)</param>
        public void Step(Action<int, SharedDrop> taken)
        {
            while (_asks.Count > 0)
            {
                int id = _asks[0].Id, ties = 0; Ask best = _asks[0];
                foreach (Ask a in _asks)
                {
                    if (a.Id != id) continue;
                    if (ties > 0 && a.Player == best.Player) continue;
                    if (ties == 0 || a.Gap < best.Gap) { best = a; ties = 1; }
                    else if (a.Gap == best.Gap && _random() * ++ties < 1) best = a;
                }
                _asks.RemoveAll(a => a.Id == id);
                int at = _all.FindIndex(d => d.Id == id);
                if (at < 0) continue;
                SharedDrop drop = _all[at];
                _all.RemoveAt(at);
                taken(best.Player, drop);
            }
        }

        public void Clear() { _all.Clear(); _asks.Clear(); }

        /// <summary>Misafir: yerdekiler oda sahibinden gelir.</summary>
        public void Mirror(IReadOnlyList<SharedDrop> drops) { _all.Clear(); _all.AddRange(drops); }

        private static float Gap(SharedDrop d, float x, float y) => MathF.Sqrt((d.X - x) * (d.X - x) + (d.Y - y) * (d.Y - y));
    }
}
