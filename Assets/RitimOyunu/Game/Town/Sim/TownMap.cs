using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Haritada duran, içindeki kadar kaynak veren yatak: altın madeni, odunluk, taş yatağı. Bitince biter, yenilenmez.
    /// </summary>
    public sealed class OreMine
    {
        /// <summary>Madenin kapladığı karenin kenarı, hücre.</summary>
        public const int Size = 3;

        public Resource Resource { get; }
        public int Total { get; }
        public int Left { get; internal set; }

        public OreMine(int total, Resource resource = Resource.Gold)
        {
            Total = Left = total > 0 ? total : throw new ArgumentOutOfRangeException(nameof(total));
            Resource = resource;
        }

        /// <summary>Elle kazma: en çok bu kadar alır, aldığını verir.</summary>
        public int Take(int amount)
        {
            int taken = Math.Min(Left, Math.Max(0, amount));
            Left -= taken;
            return taken;
        }
    }

    /// <summary>Kasaba haritası: engeller, cevherli hücreler, merkezin ve oyuncunun yeri. Cevher yürümeyi engellemez.</summary>
    public sealed class TownMap
    {
        private readonly bool[] _ore;
        private readonly List<(Cell corner, OreMine ore)> _mines = new List<(Cell, OreMine)>();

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

        /// <summary>Haritadan gelen madenler ve en küçük x ve y'li hücreleri.</summary>
        public IReadOnlyList<(Cell corner, OreMine ore)> Mines => _mines;

        /// <summary>Yeri engel de olsa madene ayrılır; oraya başka bir şey konamaz.</summary>
        public void AddMine(Cell corner, OreMine ore)
        {
            _mines.Add((corner, ore ?? throw new ArgumentNullException(nameof(ore))));
            for (int i = 0; i < OreMine.Size * OreMine.Size; i++) Grid.Unblock(new Cell(corner.X + i % OreMine.Size, corner.Y + i / OreMine.Size));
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
