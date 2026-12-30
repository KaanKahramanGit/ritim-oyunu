using System;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>İnşa ve yıkım sesi; koddan üretilir, bina konduğu anda çalar.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class TownFeedback : MonoBehaviour
    {
        private const float MinGap = 0.06f; // Hızlı sürüklemede sesler üst üste yığılmasın

        [SerializeField] private TownDriver town;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private AudioSource _source;
        private AudioClip _clip;
        private float _readyAt;

        public void SetReferences(TownDriver townDriver) => town = townDriver;

        private void Awake()
        {
            var holder = new GameObject("InsaSesi");
            holder.transform.SetParent(transform, false);
            _source = holder.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            CreateClip();
        }

        private void Start() => town.Town.Happened += OnHappened;

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += OnAudioChanged;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= OnAudioChanged;

        private void OnDestroy()
        {
            if (town != null && town.Game != null) town.Town.Happened -= OnHappened;
            if (_clip != null) Destroy(_clip);
        }

        private void OnHappened(TownEvent happened)
        {
            bool heard = happened.Kind == TownEventKind.Placed || happened.Kind == TownEventKind.Demolished;
            if (!heard || Time.unscaledTime < _readyAt) return;
            _readyAt = Time.unscaledTime + MinGap;
            _source.PlayOneShot(_clip, volume);
        }

        // Aygıt değişince koddan üretilmiş ses kaybolabilir.
        private void OnAudioChanged(bool deviceWasChanged) => CreateClip();

        private void CreateClip()
        {
            if (_clip != null) Destroy(_clip);
            _clip = Thud("InsaTok", 0.12f, 170f, 70f, 0.5f);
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
