using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Harita ile köy ızgarası arasındaki çeviri. Haritada y güneye artar, ızgarada kuzeye (Direction.Up); x ikisinde de
    /// doğuya artar. Izgaranın orta hücresi base'in ortasındadır.
    /// </summary>
    public sealed class VillageGrid
    {
        /// <summary>Orta hücrenin x ve y'si.</summary>
        private readonly int _middle;

        public double CentreX { get; }
        public double CentreY { get; }
        public double CellSize { get; }
        /// <summary>Izgaranın kenarı, hücre. Tek sayıdır.</summary>
        public int Size { get; }

        public VillageGrid(double centreX, double centreY, VillageSettings settings)
        {
            CentreX = centreX;
            CentreY = centreY;
            CellSize = settings.CellSize;
            _middle = (int)Math.Floor(settings.BuildRadius / CellSize);
            Size = 2 * _middle + 1;
        }

        /// <summary>Haritadaki nokta, hücre biriminde. Hücrelerin ortası tam sayıdır.</summary>
        public GridPoint ToGrid(double x, double y) =>
            new GridPoint((x - CentreX) / CellSize + _middle, (CentreY - y) / CellSize + _middle);

        /// <summary>Hücre birimindeki nokta, haritada.</summary>
        public GridPoint ToMap(GridPoint point) =>
            new GridPoint(CentreX + (point.X - _middle) * CellSize, CentreY - (point.Y - _middle) * CellSize);

        public GridPoint ToMap(Cell cell) => ToMap(new GridPoint(cell));

        /// <summary>Haritadaki noktanın hücresi. Izgaranın dışında da olabilir.</summary>
        public Cell CellAt(double x, double y)
        {
            GridPoint point = ToGrid(x, y);
            return new Cell((int)Math.Floor(point.X + 0.5), (int)Math.Floor(point.Y + 0.5));
        }

        /// <summary>Ana binanın ortasına göre hücre: (0, 0) orta, x doğuya, y kuzeye.</summary>
        public Cell FromCentre(int x, int y) => new Cell(_middle + x, _middle + y);

        /// <summary>FromCentre'ın tersi.</summary>
        public Cell OffsetOf(Cell cell) => new Cell(cell.X - _middle, cell.Y - _middle);
    }
}
