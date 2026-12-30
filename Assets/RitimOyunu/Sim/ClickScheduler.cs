using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Metronomun hangi vuruşları ne zaman kuracağına karar verir. Her vuruş tam bir kez, kendi zamanıyla verilir;
    /// tempo haritası değişse de bekleyen iki tık arasında birikme olmaz.
    /// </summary>
    public sealed class ClickScheduler
    {
        /// <summary>
        /// Tıklar bu kadar önceden kurulur (saniye). Bir tempo değişikliği en geç TempoDirector.MinimumAhead kala
        /// yazıldığından, değişiklikten sonraki ilk vuruş yazılmadan önce kurulmuş olamaz:
        /// 0,6 &lt; 0,3 + en kısa vuruş (0,375).
        /// </summary>
        public const double Ahead = 0.6;
        /// <summary>Bundan az kaldıysa ses sistemi yetişemez; tık atlanır.</summary>
        public const double MinimumLead = 0.05;

        private readonly BeatClock _clock;
        private readonly int _beatsPerClick;
        private long _next;

        /// <summary>Oyun donduğu için kurulamayan tık sayısı.</summary>
        public int MissedClicks { get; private set; }

        public ClickScheduler(BeatClock clock, int beatsPerClick, double songTime)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            if (beatsPerClick < 1) throw new ArgumentOutOfRangeException(nameof(beatsPerClick));
            _beatsPerClick = beatsPerClick;
            long first = Math.Max(0, clock.BeatAt(songTime + MinimumLead) + 1);
            _next = (first + beatsPerClick - 1) / beatsPerClick * beatsPerClick;
        }

        /// <summary>Kurulma vakti gelmiş sıradaki tık. false dönene kadar çağrılır.</summary>
        public bool TryTakeNext(double songTime, out long beat, out double clickTime)
        {
            while (true)
            {
                beat = _next;
                clickTime = _clock.TimeOfBeat(beat);
                if (clickTime > songTime + Ahead) return false;
                _next += _beatsPerClick;
                if (clickTime >= songTime + MinimumLead) return true;
                MissedClicks++;
            }
        }
    }
}
