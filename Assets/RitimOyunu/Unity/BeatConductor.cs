using System;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Client
{
    public enum MetronomeMode { EveryBeat, CalibrationClick, Silent }

    /// <summary>
    /// Metronomu DSP saatine göre çalar ve oyunun geri kalanına şarkı zamanını verir.
    /// Her tık kendi vuruşunun DSP zamanına ayrı ayrı kurulur; tempo değişse de tıklar birikerek kayamaz.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Şarkı zamanı, onu okuyan bileşenlerden önce güncellensin.
    [RequireComponent(typeof(AudioSource))]
    public sealed class BeatConductor : MonoBehaviour
    {
        private const double StartLead = 0.2; // Şarkı, sıfırdan bu kadar geride başlar (saniye)
        // Aynı anda en çok üç tık yaşar: (0,6 önceden kurma + 0,3 ses) / 0,375 en kısa vuruş. Biri yedek.
        private const int SourceCount = 4;
        private const string HeardKey = "RitimOyunu.HeardOffset";
        private const string SeenKey = "RitimOyunu.SeenOffset";

        private readonly SongTimeSmoother _smoother = new SongTimeSmoother();
        private readonly AudioSource[] _sources = new AudioSource[SourceCount];
        private readonly double[] _clickTimes = new double[SourceCount]; // Kaynağın çalacağı tıkın şarkı zamanı
        private int _nextSource;
        private AudioClip _accentClip, _normalClip;
        private ClickScheduler _scheduler;
        private double _songStartDsp;     // Şarkı zamanı 0'ın DSP karşılığı

        public BeatClock Clock { get; } = new BeatClock(new TempoMap());
        public TempoDirector Tempo { get; private set; }
        /// <summary>Oyun donduğu için çalınamayan tıklar.</summary>
        public int MissedClicks => _scheduler?.MissedClicks ?? 0;
        /// <summary>Kullanılan ayar. Oturum başında sıfırdır; eski ayar onaylanmadan devreye girmez.</summary>
        public LatencyProfile Latency { get; private set; }
        /// <summary>Önceki oturumdan kalan, henüz onaylanmamış ayar.</summary>
        public LatencyProfile SavedLatency { get; private set; }
        public bool HasUnconfirmedLatency { get; private set; }
        public MetronomeMode Mode { get; private set; }
        public bool IsPaused => _smoother.IsPaused;
        public double SongTime => _smoother.SongTime;
        public double DspSongTime => AudioSettings.dspTime - _songStartDsp;
        public int ResyncCount => _smoother.ResyncCount;
        public int StallCount => _smoother.StallCount;
        public double BufferSeconds { get; private set; }
        public int BufferSize { get; private set; }
        public int SampleRate { get; private set; }

        /// <summary>Ses aygıtı ya da ayarı değişti; ölçülmüş gecikme artık geçerli olmayabilir.</summary>
        public event Action AudioDeviceChanged;

        private void Awake()
        {
            // Pencere arka plana geçince ses ve ölçüm durmasın.
            Application.runInBackground = true;
            Tempo = new TempoDirector(Clock.Map);
            for (int i = 0; i < SourceCount; i++)
            {
                AudioSource source = i == 0 ? GetComponent<AudioSource>() : gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                source.priority = 0;
                _sources[i] = source;
            }
            // Kulaklık o zamandan beri değişmiş olabilir; bu yüzden yalnız okunur, uygulanmaz.
            HasUnconfirmedLatency = PlayerPrefs.HasKey(HeardKey);
            SavedLatency = new LatencyProfile(PlayerPrefs.GetFloat(HeardKey, 0f), PlayerPrefs.GetFloat(SeenKey, 0f));
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            if (IsPaused) AudioListener.pause = false; // Genel bir ayardır; başka sahneye sızmasın.
        }

        private void OnDestroy()
        {
            DestroyClips();
        }

        private void Start() => StartAudio(-StartLead);

        private void Update()
        {
            _smoother.Update(Time.realtimeSinceStartupAsDouble, DspSongTime);
            if (IsPaused) return;
            Tempo.Update(AudioTime);
            ScheduleClicks();
        }

        /// <summary>Tempo kararı ile tık kurma aynı saati kullanmalı; iki okumanın ileride olanı güvenli taraftır.</summary>
        private double AudioTime => Math.Max(SongTime, DspSongTime);

        /// <summary>Tuş olayının gerçek zaman damgasını ham (ayar çıkarılmamış) şarkı zamanına çevirir.</summary>
        public double SongTimeAt(double realTime) => _smoother.SongTimeAt(realTime);

        public void SetPaused(bool paused)
        {
            if (paused == IsPaused) return;
            // AudioListener.pause, dspTime'ı da dondurur; şarkı kaldığı yerden sürer.
            AudioListener.pause = paused;
            if (paused) _smoother.Pause();
            else _smoother.Resume(Time.realtimeSinceStartupAsDouble);
        }

        public void SetMode(MetronomeMode mode)
        {
            if (mode == Mode) return;
            Mode = mode;
            RestartClicks();
        }

        /// <summary>Oyuncu eski ayar için karar verdi: kullan ya da sıfırla başla. Kayıt silinmez.</summary>
        public void ResolveSavedLatency(bool use)
        {
            if (use && HasUnconfirmedLatency) Latency = SavedLatency;
            HasUnconfirmedLatency = false;
        }

        public void SaveHeardOffset(double seconds) => SaveLatency(new LatencyProfile(seconds, Latency.SeenOffset));
        public void SaveSeenOffset(double seconds) => SaveLatency(new LatencyProfile(Latency.HeardOffset, seconds));

        /// <summary>
        /// Çalan tıkın gerçek örnek konumu ile DSP'nin öngördüğü konum arasındaki fark (saniye).
        /// O anda ölçülebilir bir tık yoksa false döner.
        /// </summary>
        public bool TryGetMetronomeError(out double seconds)
        {
            seconds = 0;
            for (int i = 0; i < SourceCount; i++)
            {
                double played = DspSongTime - _clickTimes[i];
                // Sesin başında ve sonunda iki okuma farklı tamponlara düşebilir; ortası ölçülür.
                if (played < 0.05 || played > MetronomePattern.Length - 0.05 || !_sources[i].isPlaying) continue;
                seconds = (double)_sources[i].timeSamples / SampleRate - played;
                return true;
            }
            return false;
        }

        private void SaveLatency(LatencyProfile profile)
        {
            Latency = profile;
            PlayerPrefs.SetFloat(HeardKey, (float)profile.HeardOffset);
            PlayerPrefs.SetFloat(SeenKey, (float)profile.SeenOffset);
            PlayerPrefs.Save();
        }

        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            // Unity sesleri durdurmuş, DSP saatini sıfırlamış olabilir. Vuruş numarası korunarak yeniden başlanır.
            StartAudio(SongTime);
            AudioDeviceChanged?.Invoke();
        }

        private void StartAudio(double songTime)
        {
            AudioSettings.GetDSPBufferSize(out int bufferLength, out _);
            BufferSize = bufferLength;
            SampleRate = AudioSettings.outputSampleRate;
            BufferSeconds = (double)bufferLength / SampleRate;

            _songStartDsp = AudioSettings.dspTime - songTime;
            _smoother.Reset(Time.realtimeSinceStartupAsDouble, songTime);

            // Aygıt değişince koddan üretilmiş sesler kaybolabilir; her seferinde yeniden üretilir.
            foreach (AudioSource source in _sources) source.Stop();
            DestroyClips();
            _accentClip = CreateClip("Tik-1", true);
            _normalClip = CreateClip("Tik", false);
            RestartClicks();
        }

        private AudioClip CreateClip(string clipName, bool accent)
        {
            float[] samples = MetronomePattern.Click(SampleRate, accent);
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void DestroyClips()
        {
            if (_accentClip != null) Destroy(_accentClip);
            if (_normalClip != null) Destroy(_normalClip);
        }

        /// <summary>Kurulmuş bütün tıkları iptal eder ve kipe uygun tıkları şu andan itibaren kurar.</summary>
        private void RestartClicks()
        {
            for (int i = 0; i < SourceCount; i++)
            {
                _sources[i].Stop();
                _clickTimes[i] = double.NegativeInfinity;
            }
            // Gecikme ayarı oyunun temposundan bağımsız, kendi yavaş tıkını kullanır.
            _scheduler = Mode == MetronomeMode.CalibrationClick
                ? new ClickScheduler(LatencyCalibration.Clock, LatencyCalibration.BeatsPerClick, AudioTime)
                : new ClickScheduler(Clock, 1, AudioTime);
            if (!IsPaused) ScheduleClicks();
        }

        private void ScheduleClicks()
        {
            if (Mode == MetronomeMode.Silent) return;
            while (_scheduler.TryTakeNext(AudioTime, out long beat, out double clickTime))
            {
                AudioSource source = _sources[_nextSource];
                source.clip = beat % TempoMap.BeatsPerBar == 0 ? _accentClip : _normalClip;
                source.PlayScheduled(_songStartDsp + clickTime);
                _clickTimes[_nextSource] = clickTime;
                _nextSource = (_nextSource + 1) % SourceCount;
            }
        }
    }
}
