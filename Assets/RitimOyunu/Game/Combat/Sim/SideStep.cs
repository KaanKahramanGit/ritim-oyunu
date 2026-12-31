using System;

namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>
    /// Yürüyenin önünü taş ya da gövde kesince yanından geçecek yönü seçer. Yol açıksa istenen yön hiç değişmez.
    /// Bir engeli hangi yandan dolanmaya başladıysa o yandan bitirir; yoksa tam ortadan gelince sağ sol titrer.
    /// </summary>
    public sealed class SideStep
    {
        /// <summary>Denenen sapmaların arası, derece.</summary>
        public const double Step = 7.5;
        /// <summary>En çok bu kadar sapar: yana döner, geri dönmez.</summary>
        public const double MaxTurn = 97.5;
        /// <summary>Öteki yan ancak bu kadar daha kısaysa yan değiştirir.</summary>
        private const double SwitchGain = 45;
        /// <summary>İstenen yön bu kadar değişince eski yanı unutur.</summary>
        private const double Forget = 40;

        private int _side;
        private double _wanted;

        /// <param name="wanted">Gidilmek istenen yön, derece.</param>
        /// <param name="isClear">Bu yönde birkaç adımlık yol açık mı?</param>
        /// <returns>Yürünecek yön. Açık yön yoksa istenenin kendisi: çarpışma eskisi gibi iter.</returns>
        public double Pick(double wanted, Func<double, bool> isClear)
        {
            if (_side != 0 && Math.Abs(Math.IEEERemainder(_wanted - wanted, 360)) > Forget) _side = 0;
            if (isClear(wanted)) { _side = 0; return wanted; }
            if (_side == 0) _wanted = wanted;
            double right = FirstClear(wanted, 1, isClear), left = FirstClear(wanted, -1, isClear);
            if (_side > 0) right -= SwitchGain; else if (_side < 0) left -= SwitchGain;
            if (double.IsPositiveInfinity(right) && double.IsPositiveInfinity(left)) { _side = 0; return wanted; }
            int side = right <= left ? 1 : -1;
            double turn = side > 0 ? right : left; if (side == _side) turn += SwitchGain;
            _side = side;
            return wanted + side * turn;
        }

        private static double FirstClear(double wanted, int side, Func<double, bool> isClear)
        {
            for (double turn = Step; turn <= MaxTurn; turn += Step) if (isClear(wanted + side * turn)) return turn;
            return double.PositiveInfinity;
        }
    }
}
