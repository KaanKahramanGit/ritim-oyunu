using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>Kasaba haritası: engeller, cevherli hücreler, merkezin ve oyuncunun yeri. Cevher yürümeyi engellemez.</summary>
    public sealed class TownMap
    {
        private readonly bool[] _ore;

        public GridMap Grid { get; }
        /// <summary>Merkezin en küçük x ve y'li hücresi.</summary>
        public Cell CentreCorner { get; }
        public Cell Start { get; }

        public TownMap(GridMap grid, Cell centreCorner, Cell start)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            CentreCorner = centreCorner;
            Start = start;
            _ore = new bool[grid.Width * grid.Height];
        }

        public bool IsOre(Cell cell) => Grid.Contains(cell) && _ore[cell.Y * Grid.Width + cell.X];

        public void AddOre(Cell cell)
        {
            if (!Grid.Contains(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            _ore[cell.Y * Grid.Width + cell.X] = true;
        }

        /// <summary>
        /// Elle yerleştirilmiş harita: ortada merkez, altında oyuncu, çevrede 2x2'lik altı cevher yatağı.
        /// Yatakların merkeze bağlanması 5, 6, 7, 8, 8 ve 9 bant ister.
        /// </summary>
        public static TownMap CreateDefault()
        {
            const int middle = TownSettings.MapSize / 2;
            const int half = TownSettings.CentreSize / 2;
            var map = new TownMap(new GridMap(TownSettings.MapSize, TownSettings.MapSize),
                new Cell(middle - half, middle - half), new Cell(middle, middle - half - 2));
            // Her yatağın en küçük x ve y'li hücresi, haritanın ortasına göre
            AddPatch(7, 0);
            AddPatch(-9, -1);
            AddPatch(0, 9);
            AddPatch(-1, -11);
            AddPatch(-6, -7);
            AddPatch(6, 6);
            return map;

            void AddPatch(int x, int y)
            {
                for (int i = 0; i < 4; i++) map.AddOre(new Cell(middle + x + i % 2, middle + y + i / 2));
            }
        }
    }
}
