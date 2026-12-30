using System;
using RitimOyunu.Client;
using RitimOyunu.Game.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>
    /// İnşa sesleri; koddan üretilir. Karar vuruştan 80 ms sonra geldiği için ses onu beklemez: vuruşta tık tam
    /// vuruş anına kurulur (geç kaldıysa hemen çalar), vuruş dışı tık hemen boğuk çalar.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class TownFeedback : MonoBehaviour
    {
        private const int SourceCount = 3;
        private const double ScheduleAhead = 0.06;

        [SerializeField] private BeatConductor conductor;
        [SerializeField] private MoveTestDriver driver;
        [SerializeField] private TownDriver town;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private readonly AudioSource[] _sources = new AudioSource[SourceCount];
        private int _nextSource;
        private AudioClip _placed, _dull;
        private long _lastBeat = long.MinValue; // Vuruş başına bir ses

        public void SetReferences(BeatConductor beatConductor, MoveTestDriver moveDriver, TownDriver townDriver)
        {
            conductor = beatConductor;
            driver = moveDriver;
            town = townDriver;
        }

        private void Awake()
        {
            var holder = new GameObject("InsaSesleri"); // Metronomun kaynaklarına karışmasın
            holder.transform.SetParent(transform, false);
            for (int i = 0; i < SourceCount; i++)
            {
                _sources[i] = holder.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
                _sources[i].spatialBlend = 0f;
            }
            CreateClips();
        }

        private void OnEnable()
        {
            conductor.AudioDeviceChanged += CreateClips;
            town.Clicked += OnClicked;
        }

        private void OnDisable()
        {
            conductor.AudioDeviceChanged -= CreateClips;
            town.Clicked -= OnClicked;
        }

        private void OnDestroy() => DestroyClips();

        private void OnClicked(TownTool tool, Cell cell, double time)
        {
            bool works = tool == TownTool.Demolish ? town.Town.CanDemolish(cell)
                : town.Town.CanPlace(tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt, cell) == PlaceResult.Ok;
            BeatJudgement judgement = new BeatJudge(conductor.Clock, driver.Sim.Settings.Window).Judge(time);
            if (!works || judgement.Cycle == _lastBeat) return;
            _lastBeat = judgement.Cycle;
            if (judgement.IsOnBeat) PlayOnBeat(judgement.NearestBeat);
            else Next(_dull).Play();
        }

        /// <summary>Sürüklenen bantlar: o vuruşta döşenecek hücre varsa ses önceden kurulur.</summary>
        private void Update()
        {
            if (conductor.IsPaused) return;
            double now = conductor.DspSongTime;
            long beat = conductor.Clock.BeatAt(now) + 1;
            if (beat <= _lastBeat || conductor.Clock.TimeOfBeat(beat) - now > ScheduleAhead) return;
            foreach (PlannedBuilding planned in town.Planned)
            {
                if (!planned.FromDrag) continue;
                if (town.Town.CanPlace(BuildingKind.Belt, planned.Cell) != PlaceResult.Ok) return; // Sıra bekliyor
                _lastBeat = beat;
                PlayOnBeat(beat);
                return;
            }
        }

        private void PlayOnBeat(long beat) =>
            Next(_placed).PlayScheduled(AudioSettings.dspTime + conductor.Clock.TimeOfBeat(beat) - conductor.DspSongTime);

        private AudioSource Next(AudioClip clip)
        {
            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % SourceCount;
            source.clip = clip;
            source.volume = volume;
            return source;
        }

        private void CreateClips()
        {
            foreach (AudioSource source in _sources) source.Stop();
            DestroyClips();
            _placed = Thud("InsaTok", 0.12f, 170f, 70f, 0.5f);
            _dull = Thud("InsaBoguk", 0.16f, 95f, 55f, 0.12f);
        }

        private void DestroyClips()
        {
            if (_placed != null) Destroy(_placed);
            if (_dull != null) Destroy(_dull);
        }

        /// <summary>Kalından inen kısa sinüs ve başında tok bir tıkırtı.</summary>
        private static AudioClip Thud(string clipName, float seconds, float fromHz, float toHz, float click)
        {
            int rate = AudioSettings.outputSampleRate;
            var samples = new float[(int)(rate * seconds)];
            var noise = new System.Random(1);
            double phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / rate, part = (double)i / samples.Length;
                phase += 2 * Math.PI * (fromHz + (toHz - fromHz) * part) / rate;
                double body = Math.Sin(phase) * Math.Exp(-5 * part);
                double tick = (noise.NextDouble() * 2 - 1) * Math.Exp(-t / 0.004) * click;
                samples[i] = (float)((body * 0.7 + tick * 0.5) * Math.Min(1, (1 - part) * 10)); // Sonu çıtlamasın
            }
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
