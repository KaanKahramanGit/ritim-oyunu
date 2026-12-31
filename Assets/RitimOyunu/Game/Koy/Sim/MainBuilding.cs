using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Ana binanın seviyesi ve inşaatı. Süre dünya saatiyle işler. Seviye yükseltme henüz yok; kuralı ve sonraki
    /// süreler kararlaştırılınca tabloya eklenir.
    /// </summary>
    public sealed class MainBuilding
    {
        /// <summary>Her seviyenin inşaat süresi, saniye. Sıra numarası seviyedir.</summary>
        private static readonly double[] BuildSeconds = { 10 };

        private readonly long _ticks;
        private double _done;

        public int Level { get; }
        public bool IsDone => _done >= _ticks;
        /// <summary>0-1.</summary>
        public double Progress => _done / _ticks;
        public double SecondsLeft => (_ticks - _done) / WorldClock.TicksPerSecond;

        public MainBuilding(int level)
        {
            if (level < 0 || level >= BuildSeconds.Length) throw new ArgumentOutOfRangeException(nameof(level));
            Level = level;
            _ticks = (long)Math.Round(BuildSeconds[level] * WorldClock.TicksPerSecond);
        }

        /// <summary>Dünya saatinin bir tiki.</summary>
        /// <param name="speed">İnşa edenin hızı: 1,5 ise süre üçte bir kısalır.</param>
        public void Tick(double speed = 1)
        {
            if (!IsDone) _done = Math.Min(_ticks, _done + speed);
        }
    }
}
