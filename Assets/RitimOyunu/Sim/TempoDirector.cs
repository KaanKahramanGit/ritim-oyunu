using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Çalarken tempo değişikliklerini haritaya zamanında ekler. Seçilen tempo sonraki ölçü başında ani geçer.
    /// "Değişken" kipte tempo her 8 ölçüde bir, 1 ölçülük kademeyle şöyle gezer: +%15, seçili, -%15, seçili.
    ///
    /// Değişiklik haritaya, başlamasına CommitAhead kala yazılır: o ana kadar vazgeçilebilir, o andan sonra ise
    /// metronom ve kurallar yeterince önceden haberdar olur.
    /// </summary>
    public sealed class TempoDirector
    {
        /// <summary>En geç bu kadar önce yazılır; yetişmezse bir sonraki ölçüye kalır (saniye).</summary>
        public const double MinimumAhead = 0.3;
        private const double CommitAhead = 0.6;
        public const int BarsPerChange = 8;
        public const double Swing = 0.15;

        private static readonly double[] Pattern = { 1 + Swing, 1, 1 - Swing, 1 };

        private readonly TempoMap _map;
        private bool _requested;    // Seçim değişti, henüz haritaya yazılmadı
        private int _requestRamp;
        private long _patternBeat;  // Değişken kipte sıradaki değişikliğin en erken vuruşu
        private int _patternStep;

        public double SelectedBpm { get; private set; }
        public bool IsVariable { get; private set; }

        public TempoDirector(TempoMap map)
        {
            _map = map ?? throw new ArgumentNullException(nameof(map));
            SelectedBpm = map.LastBpm;
        }

        public void SelectBpm(double bpm)
        {
            if (!(bpm >= _map.MinBpm && bpm <= _map.MaxBpm)) throw new ArgumentOutOfRangeException(nameof(bpm));
            SelectedBpm = bpm;
            _requested = true;
            _requestRamp = 0;
        }

        public void SetVariable(bool variable, double songTime)
        {
            if (variable == IsVariable) return;
            IsVariable = variable;
            if (variable)
            {
                StartPattern(NextBar(songTime));
            }
            else if (!_requested && _map.LastBpm != SelectedBpm)
            {
                _requested = true; // Seçili tempoya kademeli dön
                _requestRamp = TempoMap.BeatsPerBar;
            }
        }

        /// <summary>Her karede, metronom kurulmadan önce çağrılır.</summary>
        public void Update(double songTime)
        {
            _map.LockUntil(songTime);
            if (!TryPlan(songTime, out long beat, out double bpm)) return;
            if (_map.TimeOfBeat(beat) - songTime > CommitAhead) return;

            _map.AddChange(beat, bpm, _requested ? _requestRamp : TempoMap.BeatsPerBar);
            if (_requested)
            {
                _requested = false;
                StartPattern(beat);
            }
            else
            {
                _patternStep++;
                _patternBeat = beat + BarsPerChange * TempoMap.BeatsPerBar;
            }
        }

        /// <summary>Bilinen ilk değişiklik: yazılmış ama başlamamış olan, yoksa planlanan.</summary>
        public bool TryGetNextChange(double songTime, out long beatsLeft, out double bpm)
        {
            long now = _map.BeatAt(songTime);
            long? written = _map.NextChangeAfter(now);
            bool any = TryPlan(songTime, out long beat, out bpm);
            if (written.HasValue)
            {
                beat = written.Value;
                bpm = _map.LastBpm;
                any = true;
            }
            beatsLeft = any ? beat - now : 0;
            return any;
        }

        private bool TryPlan(double songTime, out long beat, out double bpm)
        {
            beat = 0;
            bpm = SelectedBpm;
            if (!_requested && !IsVariable) return false;
            beat = NextBar(songTime);
            if (_requested) return true;
            beat = Math.Max(beat, _patternBeat);
            // Seçili tempo uçtaysa salınım desteklenen aralığa kırpılır.
            bpm = Math.Max(_map.MinBpm, Math.Min(_map.MaxBpm, SelectedBpm * Pattern[_patternStep % Pattern.Length]));
            return true;
        }

        private void StartPattern(long beat)
        {
            _patternStep = 0;
            _patternBeat = beat + BarsPerChange * TempoMap.BeatsPerBar;
        }

        /// <summary>Değişikliğin yetişebileceği ilk ölçü başı; süren bir geçişin bitmesini bekler.</summary>
        private long NextBar(double songTime)
        {
            const int bar = TempoMap.BeatsPerBar;
            long after = Math.Max(1, _map.LastChangeBeat);
            after = Math.Max(after, _map.BeatAt(songTime + MinimumAhead) + 1);
            return (after + bar - 1) / bar * bar;
        }
    }
}
