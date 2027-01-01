using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Haritadaki altın yatağı. Aynı yatağı herkes kazabilir; biten yatak o maçta geri dolmaz.</summary>
    public sealed class GoldDeposit
    {
        /// <summary>0 küçük, 1 orta, 2 zengin.</summary>
        public int Size { get; }
        public int Max { get; }
        public int Left { get; private set; }

        /// <param name="fromCentre">Haritanın ortasına uzaklığı.</param>
        public GoldDeposit(BaseSettings settings, double fromCentre)
        {
            for (int i = 0; i < settings.Deposits.Length; i++)
                if (settings.Deposits[i].Within <= 0 || fromCentre < settings.Deposits[i].Within) Size = i;
            Left = Max = settings.Deposits[Size].Gold;
        }

        /// <param name="room">Kazanın daha taşıyabileceği altın.</param>
        /// <returns>Çıkan altın.</returns>
        public int Dig(BaseSettings settings, int room)
        {
            int got = Math.Max(0, Math.Min(Math.Min(settings.Deposits[Size].PerDig, room), Left));
            Left -= got;
            return got;
        }

        /// <summary>Yeni maç.</summary>
        public void Refill() => Left = Max;

        /// <summary>Kaç parça taş görünsün: bitmediyse en az biri.</summary>
        public int Pieces(int most) => (int)Math.Ceiling(most * (double)Left / Max);
    }
}
