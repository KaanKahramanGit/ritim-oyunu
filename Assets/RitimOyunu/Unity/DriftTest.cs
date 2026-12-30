using System;
using System.Globalization;
using System.IO;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Client
{
    /// <summary>10 dakikalık kayma testi. Sonucu ekrana ve persistentDataPath içindeki metin dosyasına yazar.</summary>
    public sealed class DriftTest : MonoBehaviour
    {
        private const double Duration = 600.0;
        private const double WarmUp = 3.0;    // Yumuşatıcının hafızası dolsun
        private const double LimitMs = 5.0;

        [SerializeField] private BeatConductor conductor;

        private DriftMonitor _monitor;
        private MetronomeCheck _metronome;
        private double _startReal, _startSong;
        private int _startResyncs, _startStalls, _startMissed;

        public bool IsRunning { get; private set; }
        public double Elapsed => IsRunning ? Time.realtimeSinceStartupAsDouble - _startReal : 0;
        public string Result { get; private set; } = "";

        public void SetConductor(BeatConductor value) => conductor = value;

        private void OnEnable() => conductor.AudioDeviceChanged += OnDeviceChanged;
        private void OnDisable() => conductor.AudioDeviceChanged -= OnDeviceChanged;

        public void Begin()
        {
            _monitor = null;
            _startReal = Time.realtimeSinceStartupAsDouble;
            Result = "";
            IsRunning = true;
        }

        public void Cancel(string reason)
        {
            if (!IsRunning) return;
            IsRunning = false;
            Result = "Kayma testi GEÇERSİZ: " + reason;
        }

        private void OnDeviceChanged() => Cancel("ses aygıtı değişti.");

        private void Update()
        {
            if (!IsRunning) return;
            if (conductor.IsPaused) { Cancel("oyun duraklatıldı."); return; }

            double elapsed = Elapsed;
            if (elapsed < WarmUp) return;
            if (_monitor == null)
            {
                _monitor = new DriftMonitor(conductor.BufferSeconds);
                _metronome = new MetronomeCheck(WarmUp, Duration, conductor.BufferSeconds);
                // Basamaklı DSP yerine yumuşak zaman: 21 ms'lik bir basamak 600 sn'de 36 ppm yanıltırdı.
                _startSong = conductor.SongTime - elapsed;
                _startResyncs = conductor.ResyncCount;
                _startStalls = conductor.StallCount;
                _startMissed = conductor.MissedClicks;
            }

            _monitor.Add(conductor.SongTime, conductor.DspSongTime);
            if (conductor.TryGetMetronomeError(out double error)) _metronome.Add(elapsed, error);
            if (elapsed >= Duration) Finish(elapsed);
        }

        private void Finish(double elapsed)
        {
            IsRunning = false;
            double outside = _monitor.MaxOutsideBand * 1000;
            int resyncs = conductor.ResyncCount - _startResyncs;
            // Bilgisayar saati ile ses kartı saatinin hız farkı (milyonda). Yumuşatıcının düzelttiği şey budur.
            double ppm = ((conductor.SongTime - _startSong) / elapsed - 1) * 1e6;
            int missed = conductor.MissedClicks - _startMissed;
            bool passed = _metronome.Passed && missed == 0 && resyncs == 0 && outside <= LimitMs;

            string metronomeText = _metronome.IsMeasured
                ? string.Format(CultureInfo.InvariantCulture,
                    "başta {0:F2} ms, sonda {1:F2} ms (sınır ±{2:F1}); kayma {3:F2} ms (sınır ±{4:F0})",
                    _metronome.FirstError * 1000, _metronome.LastError * 1000, _metronome.AbsoluteLimit * 1000,
                    _metronome.Drift * 1000, MetronomeCheck.DriftLimit * 1000)
                : "ölçülemedi";

            Result = string.Format(CultureInfo.InvariantCulture,
                "Kayma testi: {0}\n" +
                "Süre: {1:F0} sn, {2} kare, {3} Hz, tampon {4} örnek ({5:F1} ms)\n" +
                "Yumuşak zaman - DSP: en az {6:F2} / en çok {7:F2} ms\n" +
                "Beklenen aralığın dışına taşma: {8:F2} ms (sınır {9:F0})\n" +
                "Metronomun DSP'ye göre yeri: {10}; atlanan tık: {14}\n" +
                "Saat hız farkı: {11:F0} ppm, sert eşitleme: {12}, kısa duraksama: {13}\n" +
                "NOT: Yalnız Unity'nin kendi ses saati ölçüldü. Kulağa ulaşan ses (sürücü, kulaklık, Bluetooth " +
                "gecikmesi) ÖLÇÜLMEDİ; onu yalnız ses ayarı ya da mikrofonla kayıt gösterir.",
                passed ? "GEÇTİ" : "KALDI", elapsed, _monitor.Count, conductor.SampleRate, conductor.BufferSize,
                conductor.BufferSeconds * 1000, _monitor.Min * 1000, _monitor.Max * 1000, outside, LimitMs,
                metronomeText, ppm, resyncs, conductor.StallCount - _startStalls, missed);

            string path = Path.Combine(Application.persistentDataPath,
                "kayma-testi-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
            try
            {
                File.WriteAllText(path, Result);
                Result += "\nDosya: " + path;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Result += "\nDosya yazılamadı: " + e.Message;
            }
        }
    }
}
