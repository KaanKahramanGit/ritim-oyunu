using System;

namespace RitimOyunu.Sim
{
    /// <summary>Metronomun tek bir tıkını üretir (tek kanal).</summary>
    public static class MetronomePattern
    {
        /// <summary>
        /// Sesin tamamı, saniye. Tık 30 ms'dir, gerisi sessizliktir: kayma testi çalma konumunu bu süre boyunca okur.
        /// En kısa vuruştan (0,375) kısa olduğu için tıklar üst üste binmez.
        /// </summary>
        public const double Length = 0.3;

        private const double AudibleLength = 0.030;

        /// <param name="accent">Ölçünün ilk vuruşu; daha tiz.</param>
        public static float[] Click(int sampleRate, bool accent)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            var samples = new float[(int)(Length * sampleRate)];
            double frequency = accent ? 1760 : 1175;
            int audible = (int)(AudibleLength * sampleRate);
            for (int i = 0; i < audible; i++)
            {
                double t = (double)i / sampleRate;
                // Kosinüs: ses ilk örnekte tam güçle başlar, vuruş anı nettir.
                samples[i] = (float)(0.5 * Math.Cos(2 * Math.PI * frequency * t) * Math.Exp(-t * 150));
            }
            return samples;
        }
    }
}
