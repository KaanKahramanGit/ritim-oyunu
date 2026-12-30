using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Kayma testinde metronomun çaldığı konumu DSP'nin öngördüğüyle karşılaştırır. İki ayrı hatayı arar:
    /// baştan beri yanlış yerde çalmak (mutlak hata) ve zamanla kaymak. Ölçtüğü şey Unity'nin çalma
    /// konumudur; sesin kulağa varış anını bilemez.
    /// </summary>
    public sealed class MetronomeCheck
    {
        public const double DriftLimit = 0.005;

        private const double EdgeLength = 10.0; // Baştaki ve sondaki ortalamanın süresi, saniye

        private readonly double _firstEnd, _lastStart;
        private double _firstSum, _lastSum;
        private int _firstCount, _lastCount;

        /// <summary>İki okuma arasında bir tampon girebildiği için mutlak sınıra bir tampon eklenir.</summary>
        public double AbsoluteLimit { get; }

        public MetronomeCheck(double startSeconds, double duration, double bufferSeconds)
        {
            _firstEnd = startSeconds + EdgeLength;
            _lastStart = duration - EdgeLength;
            AbsoluteLimit = DriftLimit + bufferSeconds;
        }

        public void Add(double elapsed, double error)
        {
            if (elapsed < _firstEnd) { _firstSum += error; _firstCount++; }
            else if (elapsed > _lastStart) { _lastSum += error; _lastCount++; }
        }

        public bool IsMeasured => _firstCount > 0 && _lastCount > 0;
        public double FirstError => _firstCount > 0 ? _firstSum / _firstCount : 0;
        public double LastError => _lastCount > 0 ? _lastSum / _lastCount : 0;
        public double Drift => LastError - FirstError;

        public bool Passed => IsMeasured && Math.Abs(Drift) <= DriftLimit &&
                              Math.Abs(FirstError) <= AbsoluteLimit && Math.Abs(LastError) <= AbsoluteLimit;
    }
}
