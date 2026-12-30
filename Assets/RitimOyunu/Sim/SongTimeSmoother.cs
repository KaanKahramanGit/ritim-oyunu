using System;

namespace RitimOyunu.Sim
{
    /// <summary>
    /// Ses (DSP) saati tampon tampon, basamaklı ilerler. Bu sınıf onu her karede verilen hassas gerçek
    /// zamanla birleştirip pürüzsüz ve geri gitmeyen bir şarkı zamanı üretir.
    ///
    /// Yöntem: DSP okuması gerçek ses konumunun hep gerisindedir (en çok bir tampon). Bu yüzden
    /// "DSP - gerçek zaman" farkının son 2 saniyedeki EN BÜYÜĞÜ, iki saat arasındaki farkın en iyi
    /// tahminidir. Ortalama almak yarım tampon geride kalırdı. Kısa hafıza sayesinde iki saatin hız farkı
    /// da takip edilir (200 ppm'de 2 saniyelik hafıza en çok 0,4 ms hata getirir).
    /// Çıkış bu tahmine, hızı en çok %5 değiştirerek yaklaşır; bu yüzden zıplamaz.
    ///
    /// Kısa ses duraksaması (20-100 ms): DSP kalıcı olarak geride kalır ama eski en büyük fark hafızada
    /// durur. Bunu yakalamak için DSP'nin yalnız ADIM ATTIĞI karelere bakılır; tampon basamağının kendisi
    /// bu karelerde görünmez. Son 4 adımın hepsi 20 ms'den fazla gerideyse hafıza atılır ve fark kapanana
    /// kadar hız en çok %50 değiştirilir (60 ms yaklaşık 0,12 sn'de kapanır).
    /// </summary>
    public sealed class SongTimeSmoother
    {
        /// <summary>Fark bunu aşarsa yumuşatma bırakılır, DSP'ye yeniden eşitlenir (saniye).</summary>
        public const double ResyncThreshold = 0.100;

        private const int BucketCount = 8;
        private const double BucketLength = 0.25;   // 8 * 0,25 = 2 saniyelik hafıza
        private const double CorrectionTime = 0.25; // Düzeltmenin zaman sabiti, saniye
        private const double MaxRateChange = 0.05;
        private const double RecoveryRateChange = 0.5;
        private const double RecoveryDone = 0.001;
        private const double StallThreshold = 0.020;
        private const int StallSteps = 4;

        private readonly long[] _bucketIds = new long[BucketCount];
        private readonly double[] _bucketMax = new double[BucketCount];
        private readonly double[] _stepDifferences = new double[StallSteps]; // Son DSP adımlarındaki farklar
        private int _stepCount;
        private double _lastRealTime;
        private double _lastDspTime;
        private bool _dspFrozen;   // Büyük geri kalma görüldü ve DSP hâlâ adım atmadı
        private bool _recovering;
        private bool _started;

        public double SongTime { get; private set; }
        public bool IsPaused { get; private set; }
        /// <summary>Büyük fark yüzünden kaç karede sert eşitleme yapıldı.</summary>
        public int ResyncCount { get; private set; }
        /// <summary>Kaç kısa ses duraksaması yakalanıp hızla düzeltildi.</summary>
        public int StallCount { get; private set; }

        public SongTimeSmoother() => ClearHistory();

        /// <summary>
        /// Yeni bir başlangıç noktası verir (şarkı başlangıcı, ses aygıtı değişimi).
        /// Şarkı zamanını geri götürebilen tek işlem budur.
        /// </summary>
        public void Reset(double realTime, double dspSongTime)
        {
            ClearHistory();
            SongTime = dspSongTime;
            _lastRealTime = realTime;
            _lastDspTime = dspSongTime;
            _started = true;
            ResyncCount = 0;
            StallCount = 0;
        }

        /// <summary>Her karede bir kez çağrılır. İki değer art arda, aynı anda okunmuş olmalıdır.</summary>
        public double Update(double realTime, double dspSongTime)
        {
            if (IsPaused) return SongTime;
            if (!_started) Reset(realTime, dspSongTime);

            double elapsed = Math.Max(0, realTime - _lastRealTime);
            _lastRealTime = Math.Max(_lastRealTime, realTime);

            UpdateHistory(realTime, dspSongTime);

            double target = realTime + BestDifference(realTime);
            double previous = SongTime;
            double predicted = SongTime + elapsed;
            double error = target - predicted;

            if (Math.Abs(error) > ResyncThreshold)
            {
                SongTime = target; // İleriyse atlar; gerideyse aşağıdaki kural bekletir.
                ResyncCount++;
            }
            else if (_recovering)
            {
                double limit = RecoveryRateChange * elapsed;
                SongTime = predicted + Math.Max(-limit, Math.Min(limit, error));
                if (Math.Abs(error) <= limit + RecoveryDone) _recovering = false;
            }
            else
            {
                double limit = MaxRateChange * elapsed;
                double correction = error * (1 - Math.Exp(-elapsed / CorrectionTime));
                SongTime = predicted + Math.Max(-limit, Math.Min(limit, correction));
            }

            // Ses donarsa şarkı zamanı DSP'nin en çok eşik kadar önüne geçip orada bekler; geri gitmez.
            SongTime = Math.Max(previous, Math.Min(SongTime, dspSongTime + ResyncThreshold));
            return SongTime;
        }

        /// <summary>
        /// Gerçek zaman damgası olan bir olayın (tuş basışı) şarkı zamanı. Son kareye yakın anlar içindir.
        /// </summary>
        public double SongTimeAt(double realTime) => IsPaused ? SongTime : SongTime + (realTime - _lastRealTime);

        public void Pause() => IsPaused = true;

        /// <summary>DSP saatinin de durduğu bir duraklamadan sonra devam eder.</summary>
        public void Resume(double realTime)
        {
            if (!IsPaused) return;
            IsPaused = false;
            ClearHistory();
            _lastRealTime = realTime; // Duraklama süresi şarkıya eklenmesin.
        }

        private void UpdateHistory(double realTime, double dspSongTime)
        {
            double difference = dspSongTime - realTime;
            double best = BestDifference(realTime);
            bool stepped = dspSongTime != _lastDspTime;
            _lastDspTime = dspSongTime;

            if (double.IsNegativeInfinity(best))
            {
                Remember(realTime, difference);
            }
            else if (_dspFrozen || Math.Abs(difference - best) > ResyncThreshold)
            {
                // DSP durdu ya da sıçradı: eski ölçümler geçersiz. Adım atana kadar yalnız son okuma geçerlidir.
                ClearHistory();
                Remember(realTime, difference);
                _dspFrozen = !stepped;
                _recovering = true;
            }
            else if (stepped)
            {
                // Adım atılmayan karelerin farkı zaten daha küçüktür; hafızaya katkısı olmaz.
                Remember(realTime, difference);
                _stepDifferences[_stepCount++ % StallSteps] = difference;
                if (_stepCount < StallSteps) return;

                double recentBest = double.NegativeInfinity;
                foreach (double value in _stepDifferences) recentBest = Math.Max(recentBest, value);
                if (best - recentBest <= StallThreshold) return;

                ClearHistory();
                Remember(realTime, recentBest);
                _recovering = true;
                StallCount++;
            }
        }

        private void ClearHistory()
        {
            _stepCount = 0;
            _dspFrozen = false;
            _recovering = false;
            for (int i = 0; i < BucketCount; i++)
            {
                _bucketIds[i] = long.MinValue;
                _bucketMax[i] = double.NegativeInfinity;
            }
        }

        private static long BucketId(double realTime) => (long)Math.Floor(realTime / BucketLength);

        private void Remember(double realTime, double difference)
        {
            long id = BucketId(realTime);
            int slot = (int)(((id % BucketCount) + BucketCount) % BucketCount);
            if (_bucketIds[slot] != id)
            {
                _bucketIds[slot] = id;
                _bucketMax[slot] = difference;
            }
            else _bucketMax[slot] = Math.Max(_bucketMax[slot], difference);
        }

        private double BestDifference(double realTime)
        {
            long oldest = BucketId(realTime) - BucketCount + 1;
            double best = double.NegativeInfinity;
            for (int i = 0; i < BucketCount; i++)
                if (_bucketIds[i] >= oldest) best = Math.Max(best, _bucketMax[i]);
            return best;
        }
    }
}
