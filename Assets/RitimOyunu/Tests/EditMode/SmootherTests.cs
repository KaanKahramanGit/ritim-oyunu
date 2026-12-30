using System;
using NUnit.Framework;
using RitimOyunu.Sim;

namespace RitimOyunu.Tests
{
    [TestFixture]
    public class SmootherTests
    {
        // Sınırın gerekçesi: vuruş penceresi 80 ms, izin verilen saat hatası bunun %2,5'i. Tahmini hata payı:
        // 200 ppm * 2 sn hafıza = 0,4 ms; düzeltme gecikmesi 0,05 ms; kalan yaklaşık 1,5 ms de 2 saniyedeki
        // ~120 karenin en iyisinin bile DSP basamağının biraz sonrasına denk gelmesi içindir.
        private const double SteadyLimitMs = 2.0;
        private const double WarmUp = 2.0; // Hafızanın dolma süresi

        /// <summary>Sahte ses aygıtı ve oyun döngüsü. Gerçek şarkı zamanı bilindiği için hata doğrudan ölçülür.</summary>
        private sealed class Simulation
        {
            public readonly SongTimeSmoother Smoother = new SongTimeSmoother();
            public double Real = 1234.5;      // Bilgisayar saati
            public double True;               // Ses aygıtının gerçek (basamaksız) konumu
            public double MaxErrorMs, MaxJumpMs;
            public double Buffer { get; }

            private readonly double _rate;
            private readonly Random _random;
            private double _callbackDelay;
            private long _lastStep = -1;

            public double CallbackJitter;     // Ses iş parçacığının en büyük gecikmesi, saniye
            public double FrameJitter = 0.003;
            public double FramePeriod = 1 / 60.0;

            public Simulation(int sampleRate, int bufferSize, double ppm, int seed = 42)
            {
                _random = new Random(seed);
                Buffer = (double)bufferSize / sampleRate;
                _rate = 1 + ppm * 1e-6;
                Smoother.Reset(Real, Dsp());
            }

            public double Dsp()
            {
                long step = (long)Math.Floor(True / Buffer);
                if (step != _lastStep)
                {
                    _lastStep = step;
                    _callbackDelay = _random.NextDouble() * CallbackJitter;
                }
                bool late = True - step * Buffer < _callbackDelay;
                return (late ? step - 1 : step) * Buffer;
            }

            public void Frame(double dt, bool audioRuns = true)
            {
                Real += dt;
                if (audioRuns) True += dt * _rate;
                double before = Smoother.SongTime;
                double after = Smoother.Update(Real, Dsp());
                Assert.GreaterOrEqual(after, before, "Şarkı zamanı geri gitti");
                MaxErrorMs = Math.Max(MaxErrorMs, Math.Abs(after - True) * 1000);
                MaxJumpMs = Math.Max(MaxJumpMs, Math.Abs(after - before - dt) * 1000);
            }

            public void Run(double seconds)
            {
                double end = Real + seconds;
                while (Real < end) Frame(FramePeriod + (_random.NextDouble() * 2 - 1) * FrameJitter);
            }

            public void ClearStats() => MaxErrorMs = MaxJumpMs = 0;
        }

        [TestCase(48000, 256, 0.0)]
        [TestCase(48000, 512, 0.0)]
        [TestCase(48000, 1024, 0.0)]
        [TestCase(44100, 256, 0.0)]
        [TestCase(44100, 512, 0.0)]
        [TestCase(44100, 1024, 0.0)]
        [TestCase(48000, 1024, 200.0)]
        [TestCase(48000, 1024, -200.0)]
        [TestCase(44100, 1024, 200.0)]
        [TestCase(44100, 1024, -200.0)]
        public void TenMinutesStayAccurate(int sampleRate, int bufferSize, double ppm)
        {
            var sim = new Simulation(sampleRate, bufferSize, ppm);
            sim.Run(WarmUp);
            double warmUpError = sim.MaxErrorMs;
            sim.ClearStats();
            sim.Run(600);
            TestContext.WriteLine($"{sampleRate} Hz / {bufferSize} / {ppm} ppm: en büyük hata {sim.MaxErrorMs:F3} ms (ilk 2 sn: {warmUpError:F1} ms), sondaki hata {(sim.Smoother.SongTime - sim.True) * 1000:F3} ms");
            Assert.LessOrEqual(warmUpError, sim.Buffer * 1000 + 0.1); // Başta en çok bir tampon belirsizlik var
            Assert.LessOrEqual(sim.MaxErrorMs, SteadyLimitMs);
            // Hız en çok %5 değişir: 19,7 ms'lik en uzun karede 1 ms'den az.
            Assert.LessOrEqual(sim.MaxJumpMs, 1.0);
            Assert.AreEqual(0, sim.Smoother.ResyncCount);
        }

        // Titremesiz kare hızı tamponla uyum tutarsa hep aynı birkaç basamak noktası görülür.
        // Bu durumda garanti yalnız "bir tampondan az"dır.
        [TestCase(60.0, 1024)]
        [TestCase(75.0, 512)]
        [TestCase(93.75, 512)]
        [TestCase(144.0, 1024)]
        public void PerfectlySteadyFramesStayWithinOneBuffer(double fps, int bufferSize)
        {
            var sim = new Simulation(48000, bufferSize, 200) { FramePeriod = 1 / fps, FrameJitter = 0 };
            sim.Run(WarmUp);
            sim.ClearStats();
            sim.Run(600);
            TestContext.WriteLine($"Titremesiz {fps} fps / {bufferSize}: en büyük hata {sim.MaxErrorMs:F3} ms (tampon {sim.Buffer * 1000:F2} ms)");
            Assert.LessOrEqual(sim.MaxErrorMs, sim.Buffer * 1000 + 0.5);
        }

        [Test]
        public void LateAudioCallbacksStayAccurate()
        {
            var sim = new Simulation(48000, 1024, 200) { CallbackJitter = 0.005 };
            sim.Run(WarmUp);
            sim.ClearStats();
            sim.Run(600);
            TestContext.WriteLine($"Ses iş parçacığı 0-5 ms geç: en büyük hata {sim.MaxErrorMs:F3} ms");
            // Gecikme görünen basamak noktasını seyrekleştirir; sınır iki katı.
            Assert.LessOrEqual(sim.MaxErrorMs, 2 * SteadyLimitMs);
        }

        [Test]
        public void HalfSecondHitchCausesNoError()
        {
            var sim = new Simulation(48000, 1024, 200);
            sim.Run(60);
            sim.ClearStats();
            sim.Frame(0.5); // Oyun dondu, ses çalmaya devam etti
            sim.Run(60);
            TestContext.WriteLine($"500 ms takılma: en büyük hata {sim.MaxErrorMs:F3} ms");
            Assert.LessOrEqual(sim.MaxErrorMs, SteadyLimitMs);
            Assert.AreEqual(0, sim.Smoother.ResyncCount);
        }

        [Test]
        public void PauseDoesNotAddTime()
        {
            var sim = new Simulation(48000, 1024, 200);
            sim.Run(30);
            double worst = 0;
            for (int i = 0; i < 20; i++)
            {
                sim.Smoother.Pause();
                double frozen = sim.Smoother.SongTime;
                sim.Real += i % 2 == 0 ? 7.3 : 0.05; // Uzun ve çok kısa duraklama
                Assert.AreEqual(frozen, sim.Smoother.Update(sim.Real, sim.Dsp()), 0.0);
                Assert.AreEqual(frozen, sim.Smoother.SongTimeAt(sim.Real), 0.0);
                sim.Smoother.Resume(sim.Real);

                sim.ClearStats();
                sim.Run(WarmUp);
                worst = Math.Max(worst, sim.MaxErrorMs);
                sim.ClearStats();
                sim.Run(10);
                Assert.LessOrEqual(sim.MaxErrorMs, SteadyLimitMs);
            }
            Assert.AreEqual(0, sim.Smoother.ResyncCount); // Devam etmek sert eşitlemeye bel bağlamamalı
            TestContext.WriteLine($"20 duraklama: devamdan sonraki ilk 2 sn en büyük hata {worst:F3} ms");
            Assert.LessOrEqual(worst, sim.Buffer * 1000 + 0.1);
        }

        [Test]
        public void StalledAudioHoldsSongTime()
        {
            var sim = new Simulation(48000, 1024, 0);
            sim.Run(30);
            for (int i = 0; i < 180; i++) sim.Frame(1 / 60.0, audioRuns: false); // Ses 3 sn dondu, oyun sürdü
            Assert.GreaterOrEqual(sim.Smoother.ResyncCount, 1);
            Assert.LessOrEqual(sim.Smoother.SongTime - sim.True, 0.100 + sim.Buffer);
            sim.Run(5);
            sim.ClearStats();
            sim.Run(60);
            Assert.LessOrEqual(sim.MaxErrorMs, SteadyLimitMs);
        }

        // Kısa ses duraksaması: DSP kalıcı olarak geride kalır, şarkı zamanı da hızla ona uymalıdır.
        [TestCase(30.0, 1024)]
        [TestCase(60.0, 256)]
        [TestCase(60.0, 1024)]
        [TestCase(60.0, 2048)]
        [TestCase(95.0, 1024)]
        [TestCase(95.0, 2048)]
        public void ShortAudioStallRecoversQuickly(double stallMs, int bufferSize)
        {
            double worstOver40 = 0, worstOver5 = 0;
            for (int run = 0; run < 50; run++) // Duraksama, tamponun farklı noktalarına denk gelsin
            {
                var sim = new Simulation(48000, bufferSize, 200, seed: run);
                sim.Run(5 + run * 0.0137);
                for (int i = 0; i < 10; i++) sim.Frame(stallMs / 10000, audioRuns: false);

                double start = sim.Real, over40 = 0, over5 = 0;
                while (sim.Real < start + 4)
                {
                    sim.Run(0.001); // Bir kare
                    double error = Math.Abs(sim.Smoother.SongTime - sim.True) * 1000;
                    if (error > 40) over40 = sim.Real - start;
                    if (error > 5) over5 = sim.Real - start;
                }
                worstOver40 = Math.Max(worstOver40, over40);
                worstOver5 = Math.Max(worstOver5, over5);
            }
            TestContext.WriteLine($"{stallMs} ms duraksama / {bufferSize}: hata 40 ms altına {worstOver40:F2} sn'de, 5 ms altına {worstOver5:F2} sn'de indi (en kötü)");
            Assert.LessOrEqual(worstOver40, 0.4); // Bir vuruş
            Assert.LessOrEqual(worstOver5, 0.8);  // İki vuruş
        }

        // Büyük tampon ve düşük kare hızında DSP basamağı, duraksama sanılmamalı.
        [TestCase(48000, 2048, 60.0, 0.0)]
        [TestCase(44100, 2048, 60.0, 0.005)]
        [TestCase(44100, 2048, 30.0, 0.005)]
        [TestCase(44100, 2048, 144.0, 0.005)]
        [TestCase(48000, 1024, 30.0, 0.005)]
        public void BufferStepsAreNotMistakenForStalls(int sampleRate, int bufferSize, double fps, double callbackJitter)
        {
            var sim = new Simulation(sampleRate, bufferSize, 200) { FramePeriod = 1 / fps, CallbackJitter = callbackJitter };
            sim.Run(WarmUp);
            sim.ClearStats();
            sim.Run(600);
            TestContext.WriteLine($"{sampleRate} Hz / {bufferSize} / {fps} fps / ses {callbackJitter * 1000} ms geç: en büyük hata {sim.MaxErrorMs:F3} ms");
            Assert.AreEqual(0, sim.Smoother.StallCount);
            Assert.AreEqual(0, sim.Smoother.ResyncCount);
            // Seyrek örnekleme (30 fps, 46 ms tampon) en zor durumdur; yine de pencerenin onda biri.
            Assert.LessOrEqual(sim.MaxErrorMs, 8.0);
        }

        [Test]
        public void SmallCorrectionsNeverChangeSpeedMoreThanFivePercent()
        {
            var sim = new Simulation(48000, 256, 0) { FrameJitter = 0 };
            sim.Run(10);
            sim.True += 0.015;
            sim.ClearStats();
            sim.Run(3);
            Assert.GreaterOrEqual(sim.MaxJumpMs, 0.5); // Gerçekten düzeltme yapıldı
            Assert.LessOrEqual(sim.MaxJumpMs, 0.05 * 1000 / 60 + 1e-6);
        }

        [Test]
        public void SmallAudioLossIsForgottenWithMemory()
        {
            // 15 ms duraksama sayılmayacak kadar küçüktür; 2 saniyelik hafıza dolunca kendiliğinden düzelmelidir.
            var sim = new Simulation(48000, 256, 0);
            sim.Run(10);
            sim.True -= 0.015;
            sim.Run(3.5);
            sim.ClearStats();
            sim.Run(2);
            Assert.LessOrEqual(sim.MaxErrorMs, SteadyLimitMs);
        }

        [TestCase(0.15)]
        [TestCase(0.5)]
        public void BackwardDspJumpHoldsThenRecovers(double jump)
        {
            var sim = new Simulation(48000, 1024, 0);
            sim.Run(30);
            sim.True -= jump;
            sim.Run(jump + 0.5); // Frame, zamanın geri gitmediğini de denetler
            sim.ClearStats();
            sim.Run(5);
            TestContext.WriteLine($"DSP {jump * 1000} ms geri: 0,5 sn sonra en büyük hata {sim.MaxErrorMs:F3} ms");
            Assert.LessOrEqual(sim.MaxErrorMs, 5.0);
        }

        [TestCase(0.15)]
        [TestCase(1.0)]
        public void ForwardJumpResyncsAtOnce(double jump)
        {
            var sim = new Simulation(48000, 1024, 0);
            sim.Run(30);
            sim.True += jump;
            sim.ClearStats();
            sim.Frame(1 / 60.0);
            Assert.AreEqual(1, sim.Smoother.ResyncCount);
            Assert.LessOrEqual(sim.MaxErrorMs, sim.Buffer * 1000);
        }

        [Test]
        public void TapTimestampBetweenFramesIsMapped()
        {
            var sim = new Simulation(48000, 256, 0);
            sim.Run(30);
            double songAtTap = sim.True - 0.007;
            Assert.AreEqual(songAtTap, sim.Smoother.SongTimeAt(sim.Real - 0.007), SteadyLimitMs / 1000);
        }

        [Test]
        public void DriftMonitorIgnoresNormalSteps()
        {
            var monitor = new DriftMonitor(0.020);
            monitor.Add(1.000, 1.000);
            monitor.Add(1.020, 1.000);
            Assert.AreEqual(0.0, monitor.MaxOutsideBand, 1e-9);
            monitor.Add(1.025, 1.000);
            Assert.AreEqual(0.005, monitor.MaxOutsideBand, 1e-9);
            monitor.Add(0.993, 1.000);
            Assert.AreEqual(0.007, monitor.MaxOutsideBand, 1e-9);
        }

        [TestCase(0.0, 0.0, true)]
        [TestCase(-20.0, 0.0, true)]    // Bir tampon içinde: okuma belirsizliği
        [TestCase(-150.0, 0.0, false)]  // Baştan beri geç, ama kaymıyor
        [TestCase(150.0, 0.0, false)]
        [TestCase(0.0, 12.0, false)]    // Doğru başladı, sonra kaydı
        public void MetronomeCheckCatchesLateStartAndDrift(double startMs, double driftMs, bool passes)
        {
            var check = new MetronomeCheck(startSeconds: 3, duration: 600, bufferSeconds: 0.0213);
            for (double t = 3; t < 600; t += 0.1) check.Add(t, (startMs + driftMs * t / 600) / 1000);
            Assert.IsTrue(check.IsMeasured);
            Assert.AreEqual(passes, check.Passed);
        }

        [Test]
        public void SilentMetronomeDoesNotPass()
        {
            var check = new MetronomeCheck(3, 600, 0.0213);
            for (double t = 3; t < 300; t += 0.1) check.Add(t, 0); // Yarıda sustu
            Assert.IsFalse(check.Passed);
        }
    }
}
