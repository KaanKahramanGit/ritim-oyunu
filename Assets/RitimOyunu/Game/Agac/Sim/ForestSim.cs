using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Agac.Sim
{
    /// <summary>
    /// Ağaç kesme kuralları. Dünya saatinin her tikinde önce kesenler için Chop, sonra bir kez Step çağrılır.
    /// Rastgelelik yoktur. Staminayı kendisi tutmaz: vuruşun bedelini söyler, harcatan dövüş kurallarıdır.
    /// </summary>
    public sealed class ForestSim
    {
        /// <summary>WorldClock ile aynı olmalı.</summary>
        public const int TicksPerSecond = 60;
        private const int Bucket = 16;

        private sealed class Worker
        {
            public Tree Tree;
            public int SwingStart, SwingEnd;
            public bool Landed, Resting;
        }

        private readonly List<Tree> _trees = new List<Tree>();
        private readonly List<Tree> _falling = new List<Tree>();
        private readonly List<ForestEvent> _events = new List<ForestEvent>();
        private readonly Dictionary<long, List<Tree>> _buckets = new Dictionary<long, List<Tree>>();
        private readonly Dictionary<int, Worker> _workers = new Dictionary<int, Worker>();
        private readonly ForestSettings _settings;

        public int Tick { get; private set; }
        public IReadOnlyList<Tree> Trees => _trees;
        /// <summary>Son ClearEvents'ten beri olanlar.</summary>
        public IReadOnlyList<ForestEvent> Events => _events;

        public ForestSim(ForestSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.BlowTime <= 0) throw new ArgumentException("Vuruş süresi sıfırdan büyük olmalı.", nameof(settings));
            _settings = settings.Clone();
        }

        /// <summary>Numaralar ekleme sırasıyladır, sıfırdan başlar.</summary>
        public Tree Add(float x, float y, float radius, float height, TreeKind kind)
        {
            TreeKindSettings k = _settings.Of(kind);
            TreeSize size = height < k.FullHeight * _settings.YoungBelow ? TreeSize.Young
                : height > k.FullHeight * _settings.BigFrom ? TreeSize.Big : TreeSize.Medium;
            float scale = size == TreeSize.Young ? _settings.YoungScale : size == TreeSize.Big ? _settings.BigScale : 1;
            var tree = new Tree
            {
                Id = _trees.Count, X = x, Y = y, Radius = radius, Height = height, Kind = kind, Size = size,
                Wood = Math.Max(1, Round(k.Wood * scale)), Blows = Math.Max(1, Round(k.Seconds * scale / _settings.BlowTime))
            };
            _trees.Add(tree);
            long key = Key(Cell(x), Cell(y));
            if (!_buckets.TryGetValue(key, out List<Tree> bucket)) _buckets[key] = bucket = new List<Tree>();
            bucket.Add(tree);
            return tree;
        }

        /// <summary>Haritadan kaldırılan ağaç: kesilemez, devrilen ağaç çarpmaz. Numaralar değişmez.</summary>
        public void Remove(Tree tree)
        {
            if (tree.State != TreeState.Standing) return;
            tree.State = TreeState.Down;
            if (_buckets.TryGetValue(Key(Cell(tree.X), Cell(tree.Y)), out List<Tree> bucket)) bucket.Remove(tree);
        }

        /// <summary>Kesilmiş ağaç yerine döner: yeni oda herkeste aynı ormanla başlar.</summary>
        public void Restore(Tree tree)
        {
            if (tree.State == TreeState.Standing) return;
            _falling.Remove(tree);
            tree.State = TreeState.Standing;
            tree.BlowsDone = 0;
            _buckets[Key(Cell(tree.X), Cell(tree.Y))].Add(tree);
        }

        /// <summary>Buradan kesilebilecek ağaç; yoksa null. Yakınlık eşitse yüzün baktığı ağaç seçilir.</summary>
        public Tree Nearest(float x, float y, float lookX, float lookY)
        {
            Tree best = null;
            float bestScore = float.MaxValue;
            int range = Cell(_settings.Reach) + 1;
            for (int j = Cell(y) - range; j <= Cell(y) + range; j++)
            for (int i = Cell(x) - range; i <= Cell(x) + range; i++)
            {
                if (!_buckets.TryGetValue(Key(i, j), out List<Tree> bucket)) continue;
                foreach (Tree tree in bucket)
                {
                    if (!CanReach(tree, x, y)) continue;
                    float dx = tree.X - x, dy = tree.Y - y, d = MathF.Sqrt(dx * dx + dy * dy);
                    float score = d - tree.Radius - (d < 0.001f ? 0 : (dx * lookX + dy * lookY) / d);
                    if (score >= bestScore) continue;
                    best = tree;
                    bestScore = score;
                }
            }
            return best;
        }

        public bool CanReach(Tree tree, float x, float y)
        {
            if (tree.State != TreeState.Standing) return false;
            float dx = tree.X - x, dy = tree.Y - y, reach = _settings.Reach + tree.Radius;
            return dx * dx + dy * dy <= reach * reach;
        }

        /// <summary>Kesen, tuşa bastığı her tikte bir kez çağırır. Çağırmayı bırakan Stop demelidir.</summary>
        /// <param name="stamina">Şu anki staminası.</param>
        /// <param name="cost">Bu tikte harcaması gereken stamina; yeni bir vuruşa başlamadıysa 0.</param>
        public ChopState Chop(int worker, Tree tree, float x, float y, double stamina, out double cost)
        {
            cost = 0;
            if (tree == null || !CanReach(tree, x, y)) { Stop(worker); return ChopState.None; }
            if (!_workers.TryGetValue(worker, out Worker w)) _workers[worker] = w = new Worker { SwingEnd = Tick };
            if (w.Tree != tree) { w.Tree = tree; w.SwingEnd = Tick; w.Landed = true; }

            if (Tick >= w.SwingEnd)
            {
                // Vuruşun bedeli staminayı bitirmez: bitirseydi karakter dövüşteki gibi kırılırdı
                if (stamina <= _settings.BlowStamina) w.Resting = true;
                if (w.Resting && stamina < _settings.RestUntil) return ChopState.Resting;
                w.Resting = false;
                w.Landed = false;
                w.SwingStart = Tick;
                w.SwingEnd = Tick + Ticks(_settings.BlowTime);
                cost = _settings.BlowStamina;
            }
            if (!w.Landed && Tick - w.SwingStart >= (int)(Ticks(_settings.BlowTime) * _settings.HitAt))
            {
                w.Landed = true;
                tree.BlowsDone++;
                _events.Add(new ForestEvent(ForestEventKind.Blow, tree, worker));
                if (tree.BlowsDone >= tree.Blows) Fell(tree, worker, x, y);
            }
            return ChopState.Swinging;
        }

        public void Stop(int worker) => _workers.Remove(worker);

        /// <summary>Vuruşun neresinde: 0 başı, HitAt baltanın değdiği an, 1 sonu.</summary>
        public float SwingProgress(int worker) =>
            _workers.TryGetValue(worker, out Worker w) && w.SwingEnd > w.SwingStart
                ? Math.Clamp((Tick - w.SwingStart) / (float)(w.SwingEnd - w.SwingStart), 0, 1) : 0;

        private void Fell(Tree tree, int worker, float x, float y)
        {
            float dx = tree.X - x, dy = tree.Y - y, d = MathF.Sqrt(dx * dx + dy * dy);
            tree.FallX = d < 0.001f ? 1 : dx / d;
            tree.FallY = d < 0.001f ? 0 : dy / d;
            tree.State = TreeState.Falling;
            tree.Feller = worker;
            tree.FallStart = Tick;
            tree.FallEnd = Tick + Ticks(_settings.FallTime + tree.Height * _settings.FallTimePerHeight);
            _falling.Add(tree);
            _buckets[Key(Cell(tree.X), Cell(tree.Y))].Remove(tree);
            _events.Add(new ForestEvent(ForestEventKind.Felled, tree, worker));
        }

        /// <summary>Ağacı tek seferde bu yöne devirir.</summary>
        public void FellToward(Tree tree, int worker, float dirX, float dirY)
        {
            if (tree.State == TreeState.Standing) Fell(tree, worker, tree.X - dirX, tree.Y - dirY);
        }

        public void Step()
        {
            for (int i = 0; i < _falling.Count; i++)
            {
                Tree tree = _falling[i];
                if (Tick < tree.FallEnd) continue;
                tree.State = TreeState.Down;
                _falling.RemoveAt(i--);
                _events.Add(new ForestEvent(ForestEventKind.Landed, tree, tree.Feller));
            }
            Tick++;
        }

        public void ClearEvents() => _events.Clear();

        public float Damage(Tree tree) => Math.Clamp(tree.Height * _settings.DamagePerHeight, _settings.MinDamage, _settings.MaxDamage);

        public float FallenLength(Tree tree) => tree.Height * _settings.FallenLength;

        /// <summary>Devrilen ağaç bu gövdenin üstüne düşer mi? Kökün arkasında duran, yani kesen, altında kalmaz.</summary>
        public bool Crushes(Tree tree, float x, float y, float radius)
        {
            float dx = x - tree.X, dy = y - tree.Y;
            float along = dx * tree.FallX + dy * tree.FallY, side = MathF.Abs(dx * tree.FallY - dy * tree.FallX);
            return along > 0 && along < FallenLength(tree) + radius &&
                   side < _settings.FallenWidth + tree.Height * _settings.FallenWidthPerHeight + radius;
        }

        private static int Ticks(float seconds) => Math.Max(1, Round(seconds * TicksPerSecond));
        private static int Round(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);
        private static int Cell(float value) => (int)MathF.Floor(value / Bucket);
        private static long Key(int x, int y) => ((long)y << 32) ^ (uint)x;
    }
}
