using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Haritada içinden geçilemeyen yuvarlak: ağaç, kaya, bayrak direği, kaynak.</summary>
    public readonly struct GroundObstacle
    {
        public readonly double X, Y, Radius;

        public GroundObstacle(double x, double y, double radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }
    }

    /// <summary>Haritanın köye gereken bilgisi. Harita verisini köye bağlayan tek yer burasıdır.</summary>
    public interface IVillageGround
    {
        /// <summary>Zemin yürünür mü? Su ve dağ yürünmez.</summary>
        bool IsOpen(double x, double y);

        /// <summary>Noktanın çevresindeki engeller. Fazlası ya da tekrarı olabilir, eksiği olamaz.</summary>
        IEnumerable<GroundObstacle> ObstaclesNear(double x, double y, double distance);
    }

    /// <summary>
    /// Base'in çevresinden kasaba haritası çıkarır: inşa edilebilen hücreler, ana binanın yeri ve cevher yatakları.
    /// Rastgelelik yoktur; aynı harita hep aynı köyü verir.
    /// </summary>
    public static class VillageSite
    {
        private const double SampleGap = 0.5; // Harita kuralları 1 birimlik karelerdedir

        public static TownMap Create(VillageGrid grid, VillageSettings settings, IVillageGround ground)
        {
            var cells = new GridMap(grid.Size, grid.Size);
            Cell corner = grid.FromCentre(-(TownSettings.CentreSize / 2), -(TownSettings.CentreSize / 2));
            for (int y = 0; y < grid.Size; y++)
            for (int x = 0; x < grid.Size; x++)
            {
                var cell = new Cell(x, y);
                if (!IsCentre(cell, corner) && !IsBuildable(grid, settings, ground, cell)) cells.Block(cell);
            }
            var map = new TownMap(cells, corner, grid.FromCentre(0, 0));
            PlaceOre(map, corner, settings.OrePatches);
            return map;
        }

        private static bool IsCentre(Cell cell, Cell corner) =>
            cell.X >= corner.X && cell.Y >= corner.Y &&
            cell.X < corner.X + TownSettings.CentreSize && cell.Y < corner.Y + TownSettings.CentreSize;

        private static bool IsBuildable(VillageGrid grid, VillageSettings settings, IVillageGround ground, Cell cell)
        {
            GridPoint middle = grid.ToMap(cell);
            double half = grid.CellSize / 2;
            double dx = Math.Abs(middle.X - grid.CentreX), dy = Math.Abs(middle.Y - grid.CentreY);
            if (Length(dx + half, dy + half) > settings.BuildRadius) return false;

            bool north = middle.Y - half < grid.CentreY - settings.GateFrom;
            if (north && dx - half < settings.GateHalfWidth - 1e-9) return false;

            int samples = (int)Math.Ceiling(grid.CellSize / SampleGap);
            for (int j = 0; j <= samples; j++)
            for (int i = 0; i <= samples; i++)
            {
                // Uçlar kenarın bir adım içinden: tam sınır komşu karenin kuralını okurdu
                double sx = (2.0 * i / samples - 1) * (half - 1e-3), sy = (2.0 * j / samples - 1) * (half - 1e-3);
                if (!ground.IsOpen(middle.X + sx, middle.Y + sy)) return false;
            }
            foreach (GroundObstacle o in ground.ObstaclesNear(middle.X, middle.Y, half))
                if (Length(Math.Max(0, Math.Abs(o.X - middle.X) - half), Math.Max(0, Math.Abs(o.Y - middle.Y) - half)) < o.Radius)
                    return false;
            return true;
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        // ---- Cevher ----

        /// <summary>
        /// Yataklar ana binadan olabildiğince uzağa (en uzun bant), sonra birbirinden uzağa konur. Ötekiler tamamen
        /// madenle dolsa da her yataktan ana binaya yol kalır. Eşitlikte güneybatı önce gelir.
        /// </summary>
        private static void PlaceOre(TownMap map, Cell centreCorner, int count)
        {
            var patches = new List<Cell>();
            while (patches.Count < count)
            {
                int[] belts = BeltsToCentre(map, centreCorner);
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
                    if (!LeavesOthersConnected(map, centreCorner, patches, corner)) continue;
                    best = corner;
                    bestBelts = nearest;
                    bestGap = gap;
                }
                if (best == null) throw new InvalidOperationException($"İnşa alanına {count} cevher yatağı sığmıyor.");
                patches.Add(best.Value);
                foreach (Cell cell in CellsOf(best.Value)) map.AddOre(cell);
            }
        }

        private static IEnumerable<Cell> CellsOf(Cell corner)
        {
            for (int i = 0; i < 4; i++) yield return new Cell(corner.X + i % 2, corner.Y + i / 2);
        }

        /// <summary>Yatağın ana binaya en yakın hücresinin bant sayısı; yatak buraya sığmıyorsa int.MaxValue.</summary>
        private static int NearestOfPatch(TownMap map, int[] belts, Cell corner)
        {
            int nearest = int.MaxValue;
            foreach (Cell cell in CellsOf(corner))
            {
                int needed = belts[cell.Y * map.Grid.Width + cell.X];
                if (needed == int.MaxValue || map.IsOre(cell)) return int.MaxValue;
                nearest = Math.Min(nearest, needed);
            }
            return nearest;
        }

        private static bool LeavesOthersConnected(TownMap map, Cell centreCorner, List<Cell> patches, Cell added)
        {
            int[] belts = BeltsToCentre(map, centreCorner, added);
            foreach (Cell other in patches)
                if (NearestReachable(map, belts, other) == int.MaxValue) return false;
            return true;
        }

        private static int NearestReachable(TownMap map, int[] belts, Cell corner)
        {
            int nearest = int.MaxValue;
            foreach (Cell cell in CellsOf(corner)) nearest = Math.Min(nearest, belts[cell.Y * map.Grid.Width + cell.X]);
            return nearest;
        }

        /// <summary>
        /// Her hücreye konacak madenin ana binaya bağlanması için gereken en az bant; ulaşılamıyorsa int.MaxValue.
        /// Yol cevherli hücrelerden geçmez: oralar madenle dolabilir.
        /// </summary>
        private static int[] BeltsToCentre(TownMap map, Cell centreCorner, Cell? extraPatch = null)
        {
            int width = map.Grid.Width;
            var belts = new int[width * map.Grid.Height];
            for (int i = 0; i < belts.Length; i++) belts[i] = int.MaxValue;
            var extra = new HashSet<Cell>();
            if (extraPatch.HasValue) extra.UnionWith(CellsOf(extraPatch.Value));

            var queue = new Queue<Cell>();
            for (int y = 0; y < TownSettings.CentreSize; y++)
            for (int x = 0; x < TownSettings.CentreSize; x++) queue.Enqueue(new Cell(centreCorner.X + x, centreCorner.Y + y));
            while (queue.Count > 0)
            {
                Cell cell = queue.Dequeue();
                bool centre = IsCentre(cell, centreCorner);
                if (!centre && (map.IsOre(cell) || extra.Contains(cell))) continue;
                int next = centre ? 0 : belts[cell.Y * width + cell.X] + 1;
                for (int d = 0; d < 4; d++)
                {
                    Cell side = cell.Neighbour((Direction)d);
                    if (map.Grid.IsBlocked(side) || IsCentre(side, centreCorner)) continue;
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
