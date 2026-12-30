using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Izgarada serbest gezen dairesel gövdenin hücrelerle ilişkisi. Konumlar hücre birimindedir; hücrenin ortası tam
    /// sayıdır. Yarıçap en çok 1 olabilir.
    /// </summary>
    public static class CellBody
    {
        private const double TouchTolerance = 1e-6; // Kenara yaslanmak, yandaki hücreye değmek sayılmaz
        private const double SolveTolerance = 1e-9;

        /// <summary>Gövdenin en çok girdiği dolu hücrenin derinliği ve ondan kurtaran itme. Çakışma yoksa 0.</summary>
        public static double FindDeepest(double x, double y, double radius, Func<Cell, bool> isSolid, out double pushX, out double pushY)
        {
            pushX = pushY = 0;
            double deepest = 0;
            int centreX = Nearest(x), centreY = Nearest(y);
            for (int cellY = centreY - 1; cellY <= centreY + 1; cellY++)
            for (int cellX = centreX - 1; cellX <= centreX + 1; cellX++)
            {
                double depth = Depth(x, y, radius, cellX, cellY, out double awayX, out double awayY);
                if (depth <= Math.Max(deepest, SolveTolerance) || !isSolid(new Cell(cellX, cellY))) continue;
                if (awayX == 0 && awayY == 0) ExitSide(x, y, radius, cellX, cellY, isSolid, out awayX, out awayY, out depth);
                deepest = depth;
                pushX = awayX * depth;
                pushY = awayY * depth;
            }
            return deepest;
        }

        /// <summary>Gövdenin değdiği hücreler; ilki merkezinin hücresidir.</summary>
        public static void GetTouched(double x, double y, double radius, List<Cell> result)
        {
            int centreX = Nearest(x), centreY = Nearest(y);
            result.Clear();
            result.Add(new Cell(centreX, centreY));
            for (int cellY = centreY - 1; cellY <= centreY + 1; cellY++)
            for (int cellX = centreX - 1; cellX <= centreX + 1; cellX++)
                if ((cellX != centreX || cellY != centreY) &&
                    Depth(x, y, radius, cellX, cellY, out _, out _) > TouchTolerance) result.Add(new Cell(cellX, cellY));
        }

        private static int Nearest(double value) => (int)Math.Floor(value + 0.5);

        /// <summary>Gövde hücreye ne kadar giriyor? away: hücreden uzağa birim vektör, merkez hücrenin içindeyse sıfır.</summary>
        private static double Depth(double x, double y, double radius, int cellX, int cellY, out double awayX, out double awayY)
        {
            awayX = x - Math.Max(cellX - 0.5, Math.Min(cellX + 0.5, x));
            awayY = y - Math.Max(cellY - 0.5, Math.Min(cellY + 0.5, y));
            double distance = Math.Sqrt(awayX * awayX + awayY * awayY);
            if (distance > 0)
            {
                awayX /= distance;
                awayY /= distance;
            }
            return radius - distance;
        }

        /// <summary>Merkez dolu hücrenin içindeyken: en yakın kenar, açık bir hücreye çıkanlar önce.</summary>
        private static void ExitSide(double x, double y, double radius, int cellX, int cellY, Func<Cell, bool> isSolid,
            out double awayX, out double awayY, out double depth)
        {
            awayX = awayY = depth = 0;
            double best = double.PositiveInfinity;
            var cell = new Cell(cellX, cellY);
            for (int d = 0; d < 4; d++)
            {
                Cell next = cell.Neighbour((Direction)d);
                int sideX = next.X - cellX, sideY = next.Y - cellY;
                double exit = 0.5 + radius - (x - cellX) * sideX - (y - cellY) * sideY;
                double cost = isSolid(next) ? exit + 10 : exit;
                if (cost >= best) continue;
                best = cost;
                awayX = sideX;
                awayY = sideY;
                depth = exit;
            }
        }
    }
}
