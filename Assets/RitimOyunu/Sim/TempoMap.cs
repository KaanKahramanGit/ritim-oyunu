using System;
using System.Collections.Generic;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Şarkının tempo haritası: art arda sabit tempolu bölümler. Vuruş 0, şarkı zamanı 0'dadır; vuruş numarası
    /// hiç sıfırlanmaz.
    ///
    /// Vuruş zamanı "bölüm başı + kaçıncı vuruş * periyot" ile hesaplanır; vuruş vuruş toplanmaz. Yalnız bölüm
    /// başları birbirinden türer, yani yuvarlama vuruş sayısıyla değil bölüm sayısıyla ve en çok son bit kadar artar.
    ///
    /// Yeni bölüm yalnız sona ve yalnız ölçü başına eklenir. Bir değişiklik, başladığı vuruşun KENDİ zamanını
    /// değiştirmez; yalnız sonrakileri değiştirir.
    /// </summary>
    public sealed class TempoMap
    {
        public const double SlowestBpm = 80;
        public const double FastestBpm = 160;
        /// <summary>Oyunun açılış temposu. GEÇİCİDİR: ekip oynayarak seçecek.</summary>
        public const double DefaultBpm = 120;
        public const int BeatsPerBar = 4;

        private readonly struct Segment
        {
            public readonly long Beat;
            public readonly double Time;
            public readonly double Bpm;
            public readonly double Period;

            public Segment(long beat, double time, double bpm)
            {
                Beat = beat;
                Time = time;
                Bpm = bpm;
                Period = 60.0 / bpm;
            }

            public double TimeOf(long beat) => Time + (beat - Beat) * Period;
        }

        private readonly List<Segment> _segments = new List<Segment>();
        private double _lockedUntil = double.NegativeInfinity;

        public double MinBpm { get; }
        public double MaxBpm { get; }
        /// <summary>Son bölümün ilk vuruşu ve temposu. Geçiş sürüyorsa bunlar geçişin sonudur.</summary>
        public long LastChangeBeat => _segments[_segments.Count - 1].Beat;
        public double LastBpm => _segments[_segments.Count - 1].Bpm;

        /// <param name="minBpm">Bu haritanın hiç altına inmeyeceği tempo; üst sınırla birlikte kural sayılarını denetler.</param>
        public TempoMap(double startBpm = DefaultBpm, double minBpm = SlowestBpm, double maxBpm = FastestBpm)
        {
            if (!(minBpm >= SlowestBpm && maxBpm <= FastestBpm && minBpm <= maxBpm))
                throw new ArgumentOutOfRangeException(nameof(minBpm), $"Desteklenen tempo {SlowestBpm}-{FastestBpm} BPM.");
            MinBpm = minBpm;
            MaxBpm = maxBpm;
            CheckBpm(startBpm);
            _segments.Add(new Segment(0, 0, startBpm));
        }

        /// <summary>Bu ana kadar olan vuruşlar çalındı; artık bu andan önce başlayan değişiklik eklenemez.</summary>
        public void LockUntil(double songTime) => _lockedUntil = Math.Max(_lockedUntil, songTime);

        /// <summary>
        /// Sona tempo değişikliği ekler. Son bölüm henüz başlamadıysa ve aynı vuruşa ekleniyorsa onun yerine geçer.
        /// </summary>
        /// <param name="rampBeats">
        /// 0: ani geçiş. Aksi halde bu kadar vuruş boyunca tempo eşit basamaklarla değişir (her vuruş kendi içinde
        /// sabittir); yeni tempo beat + rampBeats vuruşunda tam olarak başlar.
        /// </param>
        public void AddChange(long beat, double bpm, int rampBeats = 0)
        {
            CheckBpm(bpm);
            if (rampBeats < 0) throw new ArgumentOutOfRangeException(nameof(rampBeats));
            if (beat % BeatsPerBar != 0) throw new ArgumentException("Tempo yalnız ölçü başında değişebilir.", nameof(beat));
            if (beat <= 0 || beat < LastChangeBeat)
                throw new ArgumentException("Tempo değişikliği yalnız sona eklenebilir.", nameof(beat));
            double time = TimeOfBeat(beat);
            if (time <= _lockedUntil) throw new ArgumentException("Bu vuruş çoktan başladı.", nameof(beat));

            if (beat == LastChangeBeat) _segments.RemoveAt(_segments.Count - 1);
            double from = LastBpm;
            for (int i = 0; i <= rampBeats; i++)
            {
                double value = i == rampBeats ? bpm : from + (bpm - from) * (i + 1) / (rampBeats + 1);
                _segments.Add(new Segment(beat + i, time, value));
                time = _segments[_segments.Count - 1].TimeOf(beat + i + 1);
            }
        }

        public double TimeOfBeat(long beat) => SegmentOfBeat(beat).TimeOf(beat);

        /// <summary>Verilen vuruş ile sonraki arasındaki süre ve tempo.</summary>
        public double PeriodAt(long beat) => SegmentOfBeat(beat).Period;
        public double BpmAt(long beat) => SegmentOfBeat(beat).Bpm;

        /// <summary>Verilen vuruştan sonraki ilk değişikliğin vuruşu; yoksa null.</summary>
        public long? NextChangeAfter(long beat)
        {
            int next = IndexOfBeat(beat) + 1;
            return next < _segments.Count && _segments[next].Beat > beat ? _segments[next].Beat : (long?)null;
        }

        /// <summary>Verilen anda başlamış olan son vuruş. Şarkı başlamadan önce negatiftir.</summary>
        public long BeatAt(double songTime)
        {
            int low = 0, high = _segments.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (_segments[middle].Time <= songTime) low = middle;
                else high = middle - 1;
            }
            Segment segment = _segments[low];
            long beat = segment.Beat + (long)Math.Floor((songTime - segment.Time) / segment.Period);
            // Bölmedeki yuvarlama tam vuruş anında bir yana kaydırabilir; TimeOfBeat ile tutarlı hale getir.
            if (TimeOfBeat(beat + 1) <= songTime) beat++;
            else if (TimeOfBeat(beat) > songTime) beat--;
            return beat;
        }

        private Segment SegmentOfBeat(long beat) => _segments[IndexOfBeat(beat)];

        private int IndexOfBeat(long beat)
        {
            int low = 0, high = _segments.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (_segments[middle].Beat <= beat) low = middle;
                else high = middle - 1;
            }
            return low;
        }

        private void CheckBpm(double bpm)
        {
            if (!(bpm >= MinBpm && bpm <= MaxBpm))
                throw new ArgumentOutOfRangeException(nameof(bpm), $"Tempo {bpm} olamaz; izin verilen aralık {MinBpm}-{MaxBpm} BPM.");
        }
    }
}
