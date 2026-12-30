using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Kayma testi için ölçüm toplar. Yumuşatılmış zaman ile DSP arasındaki fark, DSP basamaklı olduğu için
    /// sağlıklı durumda da 0 ile bir tampon arasında oynar. Asıl hata bu bandın DIŞINA taşmadır.
    /// </summary>
    public sealed class DriftMonitor
    {
        private readonly double _bufferSeconds;

        public double Current { get; private set; }
        public double Min { get; private set; } = double.PositiveInfinity;
        public double Max { get; private set; } = double.NegativeInfinity;
        /// <summary>[0, tampon] bandının dışına en büyük taşma, saniye.</summary>
        public double MaxOutsideBand { get; private set; }
        public int Count { get; private set; }

        public DriftMonitor(double bufferSeconds) => _bufferSeconds = bufferSeconds;

        public void Add(double smoothedTime, double dspTime)
        {
            Current = smoothedTime - dspTime;
            Min = Math.Min(Min, Current);
            Max = Math.Max(Max, Current);
            MaxOutsideBand = Math.Max(MaxOutsideBand, Math.Max(-Current, Current - _bufferSeconds));
            Count++;
        }
    }
}
