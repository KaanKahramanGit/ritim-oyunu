using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Şarkı zamanı (saniye) ile vuruş numarası arasında çeviri yapar. Tempo haritadan gelir ve değişebilir;
    /// bu yüzden "bir vuruş kaç saniye" sorusunun tek bir cevabı yoktur, her zaman bir vuruş için sorulur.
    /// </summary>
    public sealed class BeatClock
    {
        public TempoMap Map { get; }

        /// <summary>Haritada görülebilecek en kısa vuruş aralığı. Kural sayıları buna sığmalıdır.</summary>
        public double ShortestPeriod => 60.0 / Map.MaxBpm;

        public BeatClock(TempoMap map) => Map = map ?? throw new ArgumentNullException(nameof(map));

        /// <summary>Temposu hiç değişmeyen saat.</summary>
        public BeatClock(double fixedBpm) : this(new TempoMap(fixedBpm, fixedBpm, fixedBpm)) { }

        public double TimeOfBeat(long beat) => Map.TimeOfBeat(beat);
        public long BeatAt(double songTime) => Map.BeatAt(songTime);
        public double PeriodAt(long beat) => Map.PeriodAt(beat);
        public double BpmAt(long beat) => Map.BpmAt(beat);

        /// <summary>Vuruşun neresindeyiz: 0 = tam vuruş, 1'e yaklaşırken sonraki vuruş.</summary>
        public double PhaseAt(double songTime)
        {
            long beat = BeatAt(songTime);
            double phase = (songTime - TimeOfBeat(beat)) / PeriodAt(beat);
            return phase < 1.0 ? phase : 0.0;
        }
    }
}
