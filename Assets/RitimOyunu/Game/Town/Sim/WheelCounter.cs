using System;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Fare tekerleğinin kaydırma miktarını çentiğe çevirir. Hızlı çevirmede çentik kaybolmaz; küçük parçalarla sürekli
    /// kaydıran dokunmatik yüzey de her karede değil, toplamı bir çentiği buldukça döndürür.
    /// </summary>
    public sealed class WheelCounter
    {
        /// <summary>Bu kadar aradan sonraki kaydırma yeni bir harekettir; küçük olsa da hemen bir çentik sayılır.</summary>
        public const double Pause = 0.25;

        private const double WindowsNotch = 120; // Bazı ayarlarda bir çentik 1 değil 120 gelir
        private const double Tolerance = 1e-4;

        private double _rest;
        private double _lastTime = double.NegativeInfinity;
        private int _lastSign;

        /// <param name="scroll">O karedeki kaydırma.</param>
        /// <param name="time">Saniye.</param>
        /// <returns>Dönülecek çentik; yönü işaretindedir.</returns>
        public int Add(double scroll, double time)
        {
            if (scroll == 0 || double.IsNaN(scroll) || double.IsInfinity(scroll)) return 0;
            double notches = Math.Abs(scroll) >= WindowsNotch / 4 ? scroll / WindowsNotch : scroll;
            int sign = Math.Sign(notches);
            bool starts = time - _lastTime > Pause || sign != _lastSign;
            _lastTime = time;
            _lastSign = sign;

            _rest = starts ? notches : _rest + notches;
            int whole = (int)(_rest + sign * Tolerance);
            if (starts && whole == 0) whole = sign; // Borç sonraki parçalardan düşülür
            _rest -= whole;
            return whole;
        }
    }
}
