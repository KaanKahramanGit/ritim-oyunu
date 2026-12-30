using System;
using System.Collections.Generic;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Doğru oranını tempoya göre ayırır. Tempo, basışın döngüsüne GİRERKEN duyulan aralıktan (önceki vuruştan)
    /// alınır ve en yakın 10 BPM'e yuvarlanır; böylece kademeli geçişler ayrı satır açmaz.
    /// </summary>
    public sealed class TempoStats
    {
        public readonly struct Row
        {
            public readonly int Bpm;
            public readonly int Correct;
            public readonly int Wrong;
            public double CorrectRate => (double)Correct / (Correct + Wrong);

            public Row(int bpm, int correct, int wrong)
            {
                Bpm = bpm;
                Correct = correct;
                Wrong = wrong;
            }
        }

        private readonly BeatClock _clock;
        private readonly List<Row> _rows = new List<Row>();

        /// <summary>Tempoya göre sıralı; yalnız doğru ya da yanlış basış olan tempolar.</summary>
        public IReadOnlyList<Row> Rows => _rows;

        public TempoStats(GridMoveSim sim, BeatClock clock)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            sim.PressResolved += OnPressResolved;
        }

        private void OnPressResolved(PressRecord press)
        {
            if (press.Class != PressClass.Correct && press.Class != PressClass.Wrong) return;
            int bpm = (int)Math.Floor(_clock.BpmAt(press.Judgement.Cycle - 1) / 10 + 0.5) * 10;
            int correct = press.Class == PressClass.Correct ? 1 : 0;

            int index = _rows.FindIndex(row => row.Bpm >= bpm);
            if (index < 0) index = _rows.Count;
            if (index == _rows.Count || _rows[index].Bpm != bpm) _rows.Insert(index, new Row(bpm, 0, 0));
            Row old = _rows[index];
            _rows[index] = new Row(bpm, old.Correct + correct, old.Wrong + 1 - correct);
        }
    }
}
