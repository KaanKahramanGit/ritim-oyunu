using System;

namespace RitimOyunu.Sim
{
    /// <summary>Bir basışın vuruşa göre değerlendirmesi.</summary>
    public readonly struct BeatJudgement
    {
        /// <summary>En yakın vuruş.</summary>
        public readonly long NearestBeat;
        /// <summary>En yakın vuruşa uzaklık, saniye. Negatif = erken, pozitif = geç.</summary>
        public readonly double Offset;
        public readonly bool IsOnBeat;
        /// <summary>Basışın ait olduğu döngü (tam bir tane).</summary>
        public readonly long Cycle;

        public BeatJudgement(long nearestBeat, double offset, bool isOnBeat, long cycle)
        {
            NearestBeat = nearestBeat;
            Offset = offset;
            IsOnBeat = isOnBeat;
            Cycle = cycle;
        }
    }

    /// <summary>
    /// Vuruş penceresi. Verilen zaman, gecikme ayarı ÇIKARILMIŞ şarkı zamanıdır (LatencyProfile.JudgeTime).
    ///
    /// Kurallar:
    /// - |uzaklık| en fazla 80 ms ise vuruşta sayılır; sınır dahildir.
    /// - n döngüsü = (t_(n-1) + 80 ms, t_n + 80 ms]. Tempo ne olursa olsun her an tam bir döngüye düşer.
    /// - Eşitlik: iki vuruşun tam ortası SONRAKİ vuruşa sayılır (erken basış).
    ///   Döngü kuralı da o anı sonraki vuruşa verdiği için ikisi çelişmez.
    /// - Tolerans: sınırlar 1 mikrosaniye geç yana kaydırılır; tam 80 ms'lik basış yuvarlama yüzünden
    ///   dışarı düşmez. 48 kHz'de bir örnek yaklaşık 21 mikrosaniyedir, yani duyulur bir etkisi yoktur.
    /// </summary>
    public sealed class BeatJudge
    {
        public const double DefaultWindow = 0.080;
        public const double Tolerance = 1e-6;

        private readonly BeatClock _clock;

        /// <summary>Tek yana pencere, saniye.</summary>
        public double Window { get; }

        public BeatJudge(BeatClock clock, double window = DefaultWindow)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            if (!(window > 0) || window >= clock.ShortestPeriod / 2 - Tolerance)
                throw new ArgumentOutOfRangeException(nameof(window), "Pencere, en hızlı tempoda yarım vuruştan kısa olmalı.");
            Window = window;
        }

        public BeatJudgement Judge(double songTime)
        {
            long beat = _clock.BeatAt(songTime);
            double offset = songTime - _clock.TimeOfBeat(beat);
            if (offset >= _clock.PeriodAt(beat) / 2 - Tolerance)
            {
                beat++;
                offset = songTime - _clock.TimeOfBeat(beat);
            }

            bool onBeat = Math.Abs(offset) <= Window + Tolerance;
            // Döngü aynı "offset" değerinden türetilir; böylece pencere ile döngü asla çelişmez.
            long cycle = offset > Window + Tolerance ? beat + 1 : beat;
            return new BeatJudgement(beat, offset, onBeat, cycle);
        }
    }
}
