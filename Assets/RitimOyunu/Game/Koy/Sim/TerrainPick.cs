using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>İmleçten çıkan ışının yükseltili zemine değdiği yer.</summary>
    public static class TerrainPick
    {
        private const double Step = 0.5;

        /// <param name="height">Haritanın (x, y) noktasındaki yüksekliği.</param>
        /// <returns>Işın bu uzaklığa kadar zemine değmiyorsa false.</returns>
        public static bool TryHit(double x, double y, double h, double dx, double dy, double dh, double distance,
            Func<double, double, double> height, out double hitX, out double hitY)
        {
            double above = 0;
            for (double t = 0; t <= distance; t += Step)
            {
                if (h + dh * t > height(x + dx * t, y + dy * t))
                {
                    above = t;
                    continue;
                }
                double below = t;
                for (int i = 0; i < 20; i++)
                {
                    double middle = (above + below) / 2;
                    if (h + dh * middle > height(x + dx * middle, y + dy * middle)) above = middle;
                    else below = middle;
                }
                hitX = x + dx * below;
                hitY = y + dy * below;
                return true;
            }
            hitX = hitY = 0;
            return false;
        }
    }
}
