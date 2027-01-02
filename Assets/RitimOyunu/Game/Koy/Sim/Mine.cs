using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    public enum MineResult { Ok, NoBase, Taken, Empty, NoResources }

    /// <summary>Altın yatağının üstündeki maden binası. Çıkan altın binanın içinde birikir; oyuncu gidip alır.</summary>
    public sealed class Mine
    {
        /// <summary>Haritadaki yatağın sırası.</summary>
        public int Node { get; internal set; }
        public GoldDeposit Deposit { get; internal set; }
        public int Stored { get; internal set; }
        /// <summary>İnşaatın payı, 0-1; bittiyse 1.</summary>
        public double Progress { get; internal set; }
        public bool IsDone => Progress >= 1;
        internal double Dug;
    }

    /// <summary>
    /// Takımın maden binaları. Yatakta olandan fazlası çıkmaz ve dolu bina durur: haritadaki altın beklemekle artmaz.
    /// Dünya saatiyle işler.
    /// </summary>
    public sealed class Mines
    {
        private readonly BaseSettings _settings;
        private readonly List<Mine> _all = new List<Mine>();

        public IReadOnlyList<Mine> All => _all;

        public Mines(BaseSettings settings) { _settings = settings ?? throw new ArgumentNullException(nameof(settings)); }

        public Mine At(int node) => _all.Find(m => m.Node == node);

        /// <param name="hasBase">Takımın bitmiş bir ana binası var.</param>
        public MineResult CanBuild(int node, GoldDeposit deposit, bool hasBase)
        {
            if (deposit == null) throw new ArgumentNullException(nameof(deposit));
            return !hasBase ? MineResult.NoBase : At(node) != null ? MineResult.Taken : deposit.Left <= 0 ? MineResult.Empty : MineResult.Ok;
        }

        public MineResult TryBuild(int node, GoldDeposit deposit, bool hasBase, IBaseStore store)
        {
            MineResult can = CanBuild(node, deposit, hasBase);
            if (can != MineResult.Ok) return can;
            if (!store.TrySpend(_settings.MineWood, _settings.MineStone, 0)) return MineResult.NoResources;
            _all.Add(new Mine { Node = node, Deposit = deposit });
            return MineResult.Ok;
        }

        /// <summary>Dünya saatinin bir tiki.</summary>
        /// <param name="buildSpeed">İnşa edenin hızı.</param>
        public void Tick(double buildSpeed = 1)
        {
            foreach (Mine m in _all)
            {
                if (!m.IsDone) { m.Progress = Math.Min(1, m.Progress + buildSpeed / Math.Max(1, _settings.MineBuildSeconds * WorldClock.TicksPerSecond)); continue; }
                if (m.Stored >= _settings.MineStore || m.Deposit.Left <= 0) { m.Dug = 0; continue; }
                m.Dug += 1 / Math.Max(1.0, _settings.MineSeconds * WorldClock.TicksPerSecond);
                if (m.Dug < 1 - 1e-9) continue;
                m.Dug = 0;
                m.Stored += m.Deposit.Take(1);
            }
        }

        /// <param name="room">Alanın daha taşıyabileceği altın.</param>
        /// <returns>Alınan altın.</returns>
        public int Take(Mine mine, int room)
        {
            int got = Math.Max(0, Math.Min(room, mine.Stored));
            mine.Stored -= got;
            return got;
        }

        public void Clear() => _all.Clear();

        /// <summary>Misafir: madenler oda sahibinden gelir.</summary>
        public void Mirror(IReadOnlyList<(int Node, int Stored, float Progress)> from, Func<int, GoldDeposit> depositOf)
        {
            _all.Clear();
            foreach ((int node, int stored, float progress) in from)
                if (depositOf(node) is GoldDeposit d) _all.Add(new Mine { Node = node, Deposit = d, Stored = stored, Progress = progress });
        }
    }
}
