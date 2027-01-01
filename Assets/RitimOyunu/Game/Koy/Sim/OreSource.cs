using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Köyün cevherinin nereden geldiği. Kurulacak yer uygun mu diye de buna sorulur.</summary>
    public interface IOreSource
    {
        /// <summary>
        /// Haritaya cevherli hücreleri ekler (TownMap.AddOre). Aynı yer hep aynı sonucu vermelidir. Bu yerde ana binaya
        /// bağlanabilecek cevher yoksa false döner; o yere ana bina kurulamaz.
        /// </summary>
        bool TryPlace(TownMap map);
    }

    /// <summary>Köyün kendi cevheri yoktur: altın haritadaki yataklardan elle taşınır (GoldDeposit).</summary>
    public sealed class NoOre : IOreSource
    {
        public bool TryPlace(TownMap map) => true;
    }

    /// <summary>
    /// Oyunda artık kullanılmıyor (2 Ocak 2027: maden ve bant kalktı); yalnız kasaba kurallarının testleri kullanır.
    /// İnşa alanının içinde 2x2'lik yataklar uydurur. Cevherin haritadaki gerçek kaynak düğümlerinden gelip
    /// gelmeyeceğine ekip karar verecek; o zaman yalnız bu sınıfın yerine başka bir IOreSource verilir.
    ///
    /// Yataklar ana binadan olabildiğince uzağa (en uzun bant), sonra birbirinden uzağa konur. Ötekiler tamamen madenle
    /// dolsa da her yataktan ana binaya yol kalır. Eşitlikte güneybatı önce gelir; rastgelelik yoktur.
    /// </summary>
    public sealed class TemporaryOre : IOreSource
    {
        private readonly int _patches;

        public TemporaryOre(int patches) => _patches = patches;

        public bool TryPlace(TownMap map)
        {
            var patches = new List<Cell>();
            while (patches.Count < _patches)
            {
                int[] belts = BeltsToCentre(map);
                Cell? best = null;
                int bestBelts = 0, bestGap = 0;
                for (int y = 0; y < map.Grid.Height - 1; y++)
                for (int x = 0; x < map.Grid.Width - 1; x++)
                {
                    var corner = new Cell(x, y);
                    int nearest = NearestOfPatch(map, belts, corner);
                    if (nearest == int.MaxValue) continue;
                    int gap = int.MaxValue;
                    foreach (Cell other in patches) gap = Math.Min(gap, Math.Abs(other.X - x) + Math.Abs(other.Y - y));
                    if (nearest < bestBelts || nearest == bestBelts && gap <= bestGap) continue;
                    if (!LeavesOthersConnected(map, patches, corner)) continue;
                    best = corner;
                    bestBelts = nearest;
                    bestGap = gap;
                }
                if (best == null) return false;
                patches.Add(best.Value);
                foreach (Cell cell in CellsOf(best.Value)) map.AddOre(cell);
            }
            return true;
        }

        private static IEnumerable<Cell> CellsOf(Cell corner)
        {
            for (int i = 0; i < 4; i++) yield return new Cell(corner.X + i % 2, corner.Y + i / 2);
        }

        /// <summary>
        /// Yatağın ana binaya en yakın hücresine konacak madenin bant sayısı; yatak buraya sığmıyorsa int.MaxValue.
        /// En az bir bant ister: ana binaya yapışık yatak olmaz.
        /// </summary>
        private static int NearestOfPatch(TownMap map, int[] belts, Cell corner)
        {
            int nearest = int.MaxValue;
            foreach (Cell cell in CellsOf(corner))
            {
                int needed = belts[cell.Y * map.Grid.Width + cell.X];
                if (needed == int.MaxValue || needed == 0 || map.IsOre(cell)) return int.MaxValue;
                nearest = Math.Min(nearest, needed);
            }
            return nearest;
        }

        private static bool LeavesOthersConnected(TownMap map, List<Cell> patches, Cell added)
        {
            if (patches.Count == 0) return true;
            int[] belts = BeltsToCentre(map, added);
            foreach (Cell other in patches)
            {
                bool connected = false;
                foreach (Cell cell in CellsOf(other)) connected |= belts[cell.Y * map.Grid.Width + cell.X] != int.MaxValue;
                if (!connected) return false;
            }
            return true;
        }

        /// <summary>
        /// Her hücreye konacak madenin ana binaya bağlanması için gereken en az bant; ulaşılamıyorsa int.MaxValue.
        /// Yol cevherli hücrelerden geçmez: oralar madenle dolabilir.
        /// </summary>
        private static int[] BeltsToCentre(TownMap map, Cell? extraPatch = null)
        {
            int width = map.Grid.Width;
            var belts = new int[width * map.Grid.Height];
            for (int i = 0; i < belts.Length; i++) belts[i] = int.MaxValue;
            var extra = new List<Cell>();
            if (extraPatch.HasValue) extra.AddRange(CellsOf(extraPatch.Value));

            var queue = new Queue<Cell>();
            for (int y = 0; y < TownSettings.CentreSize; y++)
            for (int x = 0; x < TownSettings.CentreSize; x++) queue.Enqueue(new Cell(map.CentreCorner.X + x, map.CentreCorner.Y + y));
            while (queue.Count > 0)
            {
                Cell cell = queue.Dequeue();
                bool centre = VillageSite.IsCentre(cell, map.CentreCorner);
                if (!centre && (map.IsOre(cell) || extra.Contains(cell))) continue;
                int next = centre ? 0 : belts[cell.Y * width + cell.X] + 1;
                for (int d = 0; d < 4; d++)
                {
                    Cell side = cell.Neighbour((Direction)d);
                    if (map.Grid.IsBlocked(side) || VillageSite.IsCentre(side, map.CentreCorner)) continue;
                    int index = side.Y * width + side.X;
                    if (belts[index] != int.MaxValue) continue;
                    belts[index] = next;
                    queue.Enqueue(side);
                }
            }
            return belts;
        }
    }
}
