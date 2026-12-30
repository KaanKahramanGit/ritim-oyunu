using System;
using NUnit.Framework;
using RitimOyunu.Sim;

namespace RitimOyunu.Tests
{
    [TestFixture]
    public class CalibrationTests
    {
        private const double ClickPeriod = 1.6;

        /// <summary>Normal dağılımlı el titremesiyle tıklara basan sahte oyuncu.</summary>
        private static double Gauss(Random random) =>
            Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

        private static LatencyCalibration Tap(double offsetMs, double sigmaMs, int count, int seed = 1)
        {
            var random = new Random(seed);
            var calibration = new LatencyCalibration();
            for (int i = 1; i <= count; i++)
            {
                calibration.AddTap(i * ClickPeriod + (offsetMs + sigmaMs * Gauss(random)) / 1000);
            }
            return calibration;
        }

        [TestCase(-45.0)]
        [TestCase(0.0)]
        [TestCase(60.0)]
        [TestCase(150.0)]
        [TestCase(201.0)]
        [TestCase(300.0)]
        public void FindsOffset(double offsetMs)
        {
            CalibrationResult result = Tap(offsetMs, 20, 24).Compute();
            Assert.AreEqual(CalibrationStatus.Reliable, result.Status);
            Assert.AreEqual(offsetMs / 1000, result.Offset, 0.015);
        }

        [Test]
        public void IgnoresOutliers()
        {
            LatencyCalibration calibration = Tap(220, 15, 20);
            calibration.AddTap(30 * ClickPeriod - 0.5);
            calibration.AddTap(31 * ClickPeriod + 0.7);
            CalibrationResult result = calibration.Compute();
            Assert.IsTrue(result.IsReliable);
            Assert.GreaterOrEqual(result.RejectedTaps, 2);
            Assert.AreEqual(0.220, result.Offset, 0.015);
        }

        [Test]
        public void SingleOddFirstTapDoesNotDecide()
        {
            // İlk basış elenmeyecek kadar yakın ama 25 ms sapık; sonuç çoğunluktan gelmeli.
            var calibration = new LatencyCalibration();
            calibration.AddTap(ClickPeriod + 0.125);
            for (int i = 2; i <= 20; i++) calibration.AddTap(i * ClickPeriod + 0.100);
            CalibrationResult result = calibration.Compute();
            Assert.AreEqual(0, result.RejectedTaps);
            Assert.AreEqual(0.100, result.Offset, 0.001);
        }

        [Test]
        public void WildFirstTapIsRejected()
        {
            var calibration = new LatencyCalibration();
            calibration.AddTap(ClickPeriod + 0.600);
            for (int i = 2; i <= 20; i++) calibration.AddTap(i * ClickPeriod + 0.100);
            CalibrationResult result = calibration.Compute();
            Assert.IsTrue(result.IsReliable);
            Assert.AreEqual(1, result.RejectedTaps);
            Assert.AreEqual(0.100, result.Offset, 1e-9);
        }

        // Oyuncu "güvenilir" yazısını gördüğü İLK anda durur; en iyimser ana denk gelme riski burada ölçülür.
        [TestCase(20.0)]
        [TestCase(35.0)]
        [TestCase(50.0)]
        public void FirstReliableResultIsRarelyWrong(double sigmaMs)
        {
            const int players = 4000, maximumTaps = 150;
            var random = new Random(7);
            int wrong = 0, finished = 0;
            var counts = new System.Collections.Generic.List<int>();
            for (int player = 0; player < players; player++)
            {
                var calibration = new LatencyCalibration();
                for (int i = 1; i <= maximumTaps; i++)
                {
                    calibration.AddTap(i * ClickPeriod + 0.100 + sigmaMs / 1000 * Gauss(random));
                    CalibrationResult result = calibration.Compute();
                    if (!result.IsReliable) continue;
                    finished++;
                    counts.Add(i);
                    if (Math.Abs(result.Offset - 0.100) > 0.020) wrong++;
                    break;
                }
            }
            counts.Sort();
            double wrongPercent = 100.0 * wrong / finished;
            TestContext.WriteLine($"El dağılımı {sigmaMs} ms: ilk güvenilir sonuçların %{wrongPercent:F1}'i 20 ms'den fazla sapıyor; ortanca {counts[counts.Count / 2]}, %90 {counts[counts.Count * 9 / 10]} basış; bitiren {finished}/{players}");
            Assert.LessOrEqual(wrongPercent, 3.0);
            Assert.GreaterOrEqual(finished, players * 0.95);
        }

        [Test]
        public void NeedsMinimumTaps()
        {
            Assert.AreEqual(CalibrationStatus.NotEnoughTaps, new LatencyCalibration().Compute().Status);
            Assert.AreEqual(CalibrationStatus.NotEnoughTaps, Tap(50, 0, 15).Compute().Status);
            Assert.AreEqual(CalibrationStatus.Reliable, Tap(50, 0, 16).Compute().Status);
        }

        [Test]
        public void RandomTapsAreNotReliable()
        {
            var random = new Random(3);
            var calibration = new LatencyCalibration();
            for (int i = 0; i < 20; i++) calibration.AddTap(random.NextDouble() * 32);
            Assert.AreEqual(CalibrationStatus.TooScattered, calibration.Compute().Status);
        }

        [Test]
        public void TappingEveryBeatIsNotReliable()
        {
            // Oyuncu yavaş tık yerine her vuruşa basıyor.
            var calibration = new LatencyCalibration();
            for (int i = 0; i < 32; i++) calibration.AddTap(i * 0.4 + 0.05);
            Assert.IsFalse(calibration.Compute().IsReliable);
        }

        [Test]
        public void SteadyButImplausibleOffsetIsFlagged() =>
            Assert.AreEqual(CalibrationStatus.OutOfRange, Tap(650, 10, 20).Compute().Status);

        [Test]
        public void MoreTapsMakeAScatteredPlayerReliable()
        {
            Assert.AreEqual(CalibrationStatus.TooScattered, Tap(100, 60, 20, 5).Compute().Status);
            Assert.AreEqual(CalibrationStatus.Reliable, Tap(100, 60, 200, 5).Compute().Status);
        }

        [Test]
        public void ProfileSeparatesHearingAndSeeing()
        {
            // Kulaklık 180, ekran 30, tuş 10 ms.
            var profile = new LatencyProfile(heardOffset: 0.190, seenOffset: 0.040);
            // 10. vuruşa (4,0 sn) kulağıyla tam basan oyuncunun ham zamanı 4,190; değerlendirme tam vuruş olmalı.
            Assert.AreEqual(4.0, profile.JudgeTime(4.190), 1e-12);
            // Duyulan an 4,180. Görüntü 4,150'de çizilir, 30 ms sonra ekranda belirir: ikisi çakışır.
            Assert.AreEqual(4.0, profile.VisualTime(4.150), 1e-12);
        }
    }
}
