using System;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Dünya saati: işleyen her şeyin (bant, maden, yürüyüş) tek zaman kaynağı. Sabit adımla ilerler ve tam sayı tik
    /// sayar; müziğe, tuşa ve kare hızına bağlı değildir. Aynı toplam süre, hangi kare süreleriyle verilirse verilsin
    /// aynı tik sayısını üretir.
    ///
    /// Takılma: tek karede en çok MaxCatchUp kadar süre işlenir, fazlası atılır. Yani uzun takılmada dünya kısa süre
    /// durmuş gibi olur; sonra yüzlerce tiki birden çalıştırıp yeni bir takılma yaratmaz. Hiçbir sistem ötekinden
    /// ileri gitmez, çünkü hepsi aynı tikle ilerler.
    /// </summary>
    public sealed class WorldClock
    {
        public const int TicksPerSecond = 60;
        /// <summary>Tek seferde işlenecek en uzun süre, saniye. Saniyede 4 karenin altında dünya yavaşlar.</summary>
        public const double MaxCatchUp = 0.25;

        // Kare süreleri toplanırken oluşan yuvarlama, tam tik sınırını bir kare geciktirmesin.
        private const double Tolerance = 1e-6;

        private double _rest; // İşlenmemiş süre, tik

        /// <summary>İşlenen tik sayısı.</summary>
        public long Tick { get; private set; }
        /// <summary>Son tikten sonrakine ne kadar yol alındı, 0-1. Yalnız görüntüyü yumuşatmak için.</summary>
        public double Blend => Math.Max(0, Math.Min(1, _rest));

        /// <param name="seconds">Geçen süre. Oyun duruyorsa 0 verilir ve hiçbir şey ilerlemez.</param>
        /// <param name="onTick">Her tik için, Tick artırıldıktan sonra bir kez çağrılır.</param>
        public void Advance(double seconds, Action onTick)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (onTick == null) throw new ArgumentNullException(nameof(onTick));
            _rest += Math.Min(seconds, MaxCatchUp) * TicksPerSecond;
            int due = (int)Math.Floor(_rest + Tolerance);
            _rest -= due;
            for (int i = 0; i < due; i++)
            {
                Tick++;
                onTick();
            }
        }
    }
}
