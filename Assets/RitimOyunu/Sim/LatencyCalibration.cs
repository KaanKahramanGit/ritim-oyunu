using System;
using System.Collections.Generic;

namespace RitimOyunu.Sim
{
    public enum CalibrationStatus
    {
        Reliable,
        /// <summary>Yeterli basış yok.</summary>
        NotEnoughTaps,
        /// <summary>Basışlar dağınık; daha çok ya da daha düzenli basış gerekli.</summary>
        TooScattered,
        /// <summary>Düzenli ama inandırıcı aralığın dışında; oyuncu büyük olasılıkla yanlış yere basıyor.</summary>
        OutOfRange
    }

    public readonly struct CalibrationResult
    {
        public readonly CalibrationStatus Status;
        /// <summary>Ortanca sapma, saniye. Pozitif = geç.</summary>
        public readonly double Offset;
        /// <summary>Ortancanın tahmini hata payı (standart hata), saniye.</summary>
        public readonly double Uncertainty;
        public readonly int UsedTaps;
        public readonly int RejectedTaps;
        public bool IsReliable => Status == CalibrationStatus.Reliable;

        public CalibrationResult(CalibrationStatus status, double offset, double uncertainty, int used, int rejected)
        {
            Status = status;
            Offset = offset;
            Uncertainty = uncertainty;
            UsedTaps = used;
            RejectedTaps = rejected;
        }
    }

    /// <summary>
    /// Bilinen tıklara göre basışlardan gecikme bulur. Ses ve görüntü için ayrı ayrı çalıştırılır.
    ///
    /// Neden yavaş tık: 400 ms arayla +300 ms geç basış, sonraki vuruşa 100 ms erken basışla aynı görünür;
    /// yalnız -200..+200 ms ayırt edilir. Tık 4 vuruşta bir (1,6 sn) olunca aralık -800..+800 ms olur ve
    /// 300 ms'lik Bluetooth gecikmesi tek anlamlı ölçülür.
    /// </summary>
    public sealed class LatencyCalibration
    {
        public const int BeatsPerClick = 4;
        /// <summary>Ayarın kendi saati: oyunun temposu değişse de tık hep 1,6 saniyede birdir.</summary>
        public static readonly BeatClock Clock = new BeatClock(150);
        private static readonly double ClickPeriod = Clock.TimeOfBeat(BeatsPerClick);
        public const int MinimumTaps = 16;
        public const double MinimumPlausible = -0.200;
        public const double MaximumPlausible = 0.500;
        /// <summary>
        /// Ortancanın izin verilen standart hatası. Oyuncu "güvenilir" yazısını gördüğü ilk anda durduğu için
        /// sıkı tutulur: 35 ms el dağılımında sonuçların yaklaşık %2'si 20 ms'den fazla sapar (ortanca 28 basış).
        /// </summary>
        public const double MaximumUncertainty = 0.008;

        private const double MinimumKeptRatio = 0.7;
        private const double MinimumOutlierDistance = 0.030;

        private readonly List<double> _offsets = new List<double>();

        public int TapCount => _offsets.Count;

        /// <summary>Basışı ekler. Verilen zaman HAM şarkı zamanıdır; eski ayar çıkarılmamış olmalıdır.</summary>
        public void AddTap(double songTime)
        {
            double click = Math.Floor(songTime / ClickPeriod + 0.5);
            _offsets.Add(songTime - click * ClickPeriod);
        }

        public void Clear() => _offsets.Clear();

        public CalibrationResult Compute()
        {
            if (_offsets.Count == 0)
                return new CalibrationResult(CalibrationStatus.NotEnoughTaps, 0, 0, 0, 0);

            double median = Median(_offsets);
            // 1,4826 * ortanca mutlak sapma, birkaç hatalı basıştan etkilenmeyen bir standart sapmadır.
            double sigma = 1.4826 * MedianDistance(_offsets, median);
            double limit = Math.Max(3 * sigma, MinimumOutlierDistance);
            List<double> kept = _offsets.FindAll(x => Math.Abs(x - median) <= limit);
            int rejected = _offsets.Count - kept.Count;

            double offset = Median(kept);
            // İki dağılım ölçüsünün büyüğü alınır; az basışta biri tesadüfen küçük çıkabilir.
            double keptSigma = Math.Max(1.4826 * MedianDistance(kept, offset), StandardDeviation(kept));
            double uncertainty = 1.2533 * keptSigma / Math.Sqrt(kept.Count); // Ortancanın standart hatası

            CalibrationStatus status;
            if (kept.Count < MinimumTaps) status = CalibrationStatus.NotEnoughTaps;
            else if (kept.Count < MinimumKeptRatio * _offsets.Count || uncertainty > MaximumUncertainty)
                status = CalibrationStatus.TooScattered;
            else if (offset < MinimumPlausible || offset > MaximumPlausible) status = CalibrationStatus.OutOfRange;
            else status = CalibrationStatus.Reliable;

            return new CalibrationResult(status, offset, uncertainty, kept.Count, rejected);
        }

        private static double MedianDistance(List<double> values, double center) =>
            Median(values.ConvertAll(x => Math.Abs(x - center)));

        private static double StandardDeviation(List<double> values)
        {
            if (values.Count < 2) return 0;
            double sum = 0, squares = 0;
            foreach (double value in values) sum += value;
            double mean = sum / values.Count;
            foreach (double value in values) squares += (value - mean) * (value - mean);
            return Math.Sqrt(squares / (values.Count - 1));
        }

        private static double Median(List<double> values)
        {
            var sorted = new List<double>(values);
            sorted.Sort();
            int middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
        }
    }
}
