using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Skill.Sim
{
    /// <summary>Bir karakterin puanları ve aldığı node'lar. Alınanlar her zaman başlangıca bağlıdır.</summary>
    public sealed class SkillBuild
    {
        private readonly SkillTree _tree;
        private readonly SkillSettings _settings;
        private readonly bool[] _taken;
        private readonly int _start;

        public SkillBuild(SkillTree tree, SkillSettings settings, int classIndex)
        {
            _tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Class = classIndex;
            Sector = settings.SectorOf(classIndex);
            _start = tree.StartOf(Sector);
            _taken = new bool[tree.Nodes.Count];
            _taken[_start] = true;
            Points = Math.Max(0, settings.StartPoints);
            Refresh();
        }

        public int Class { get; }
        public int Sector { get; }
        /// <summary>Kazanılan bütün puan.</summary>
        public int Points { get; private set; }
        public int Spent { get; private set; }
        public int Free => Points - Spent;
        public SkillTotals Totals { get; private set; }

        public bool Has(int node) => _taken[node];

        /// <summary>
        /// Node'u almak için sırayla alınması gerekenler, kendisi en sonda. Alınmışsa ya da gidilemiyorsa boştur.
        /// Başka karakterlerin başlangıcından geçilmez.
        /// </summary>
        public List<int> PathTo(int node)
        {
            var path = new List<int>();
            if (node < 0 || node >= _taken.Length || _taken[node] || _tree.Nodes[node].Kind == SkillNodeKind.Start) return path;
            int[] previous = Search(_taken, node);
            if (previous[node] < 0) return path;
            for (int at = node; !_taken[at]; at = previous[at]) path.Add(at);
            path.Reverse();
            return path;
        }

        /// <summary>Node'u ve ona giden en kısa yolu alır. Puan yetmezse hiçbirini almaz.</summary>
        public bool Take(int node)
        {
            List<int> path = PathTo(node);
            if (path.Count == 0 || path.Count > Free) return false;
            foreach (int step in path) _taken[step] = true;
            Refresh();
            return true;
        }

        /// <summary>Geri alınınca başka alınan node'lar başlangıçtan kopmuyorsa olur.</summary>
        public bool CanRefund(int node)
        {
            if (node < 0 || node >= _taken.Length || node == _start || !_taken[node]) return false;
            var seen = new bool[_taken.Length];
            var queue = new Queue<int>();
            seen[_start] = true;
            queue.Enqueue(_start);
            int count = 0;
            while (queue.Count > 0)
            {
                foreach (int next in _tree.Nodes[queue.Dequeue()].Links)
                {
                    if (seen[next] || !_taken[next] || next == node) continue;
                    seen[next] = true;
                    count++;
                    queue.Enqueue(next);
                }
            }
            return count == Spent - 1;
        }

        public bool Refund(int node)
        {
            if (!CanRefund(node)) return false;
            _taken[node] = false;
            Refresh();
            return true;
        }

        public void RefundAll()
        {
            Array.Clear(_taken, 0, _taken.Length);
            _taken[_start] = true;
            Refresh();
        }

        internal void Grant(int points)
        {
            if (points > 0) Points += points;
        }

        /// <summary>Alınanlardan dışarı doğru arar; bir node'a hangisinden gelindiğini yazar, gidilemeyene -1.</summary>
        private int[] Search(bool[] from, int target)
        {
            var previous = new int[from.Length];
            var queue = new Queue<int>();
            for (int i = 0; i < from.Length; i++)
            {
                previous[i] = from[i] ? i : -1;
                if (from[i]) queue.Enqueue(i);
            }
            while (queue.Count > 0 && previous[target] < 0)
            {
                int at = queue.Dequeue();
                foreach (int next in _tree.Nodes[at].Links)
                {
                    if (previous[next] >= 0 || _tree.Nodes[next].Kind == SkillNodeKind.Start) continue;
                    previous[next] = at;
                    queue.Enqueue(next);
                }
            }
            return previous;
        }

        private void Refresh()
        {
            _settings.TryStartOf(Class, out GuestClass start);
            var totals = new SkillTotals(start);
            Spent = 0;
            for (int i = 0; i < _taken.Length; i++)
            {
                if (!_taken[i] || i == _start) continue;
                Spent++;
                totals.Add(_tree.Nodes[i]);
            }
            totals.Finish(_settings);
            Totals = totals;
        }
    }
}
