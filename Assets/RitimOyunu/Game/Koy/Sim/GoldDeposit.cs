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

        /// <param name="size">Bölgenin zorluğundan gelir (Loot.GoldSize): zengin yatak kenardadır.</param>
        public GoldDeposit(BaseSettings settings, int size)
        {
            Size = Math.Max(0, Math.Min(settings.Deposits.Length - 1, size));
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

        /// <summary>Maden binası çıkarır.</summary>
        /// <returns>Çıkan altın.</returns>
        public int Take(int count) { int got = Math.Max(0, Math.Min(count, Left)); Left -= got; return got; }

        /// <summary>Misafir: kalan altın oda sahibinden gelir.</summary>
        public void Mirror(int left) => Left = Math.Max(0, Math.Min(Max, left));

        /// <summary>Yeni maç.</summary>
        public void Refill() => Left = Max;

        /// <summary>Kaç parça taş görünsün: bitmediyse en az biri.</summary>
        public int Pieces(int most) => (int)Math.Ceiling(most * (double)Left / Max);
    }
}
