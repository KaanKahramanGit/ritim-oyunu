using System;
using System.Collections.Generic;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    /// <summary>Bir vuruşta işlerin sırası. Buradaki sıra çalışma sırasıdır.</summary>
    public enum BeatStage
    {
        Input,
        MobMove,
        PlayerMove,
        Build,
        Belt,
        PlayerAttack,
        Tower,
        MobStrike,
        DamageAndDeath,
        Spawn,
        DangerAndNoise,
        Intent
    }

    /// <summary>Çalıştırılan vuruş.</summary>
    public readonly struct BeatContext
    {
        public readonly long Beat;
        /// <summary>Vuruşun kendi anı (t_n), yargı zamanıyla. Karar anı bundan pencere kadar sonradır.</summary>
        public readonly double Time;
        public readonly World World;
        /// <summary>Tek yana yargı penceresi, saniye. Hareketle aynıdır; panelden değişirse ikisi birden değişir.</summary>
        public readonly double Window;

        public BeatContext(long beat, double time, double window, World world)
        {
            Beat = beat;
            Time = time;
            World = world;
            Window = window;
        }

        /// <summary>
        /// Verilen anda gelen girdi bu vuruşa yetişti mi? Yetişmeyen, sırada bekletilip sonraki vuruşta sorulur;
        /// böylece takılmada birkaç vuruş birden çalışırken de her girdi kendi vuruşuna düşer. Sınır BeatJudge ile aynıdır.
        /// </summary>
        public bool Includes(double inputTime) => inputTime - Time <= Window + BeatJudge.Tolerance;
    }

    /// <summary>Vuruşta iş yapan oyun sistemi. Rastgelelik ve gerçek zaman kullanmamalı; tohumlu üreteç olur.</summary>
    public interface IBeatSystem
    {
        void OnBeat(BeatContext beat);
    }

    /// <summary>
    /// Her vuruşu, karar anında, bir kez ve hep aynı aşama sırasıyla çalıştırır. Vuruş atlanmaz: geride kalındıysa
    /// eksik vuruşlar sırayla işlenir. Aynı aşamadaki sistemler eklenme sırasıyla çalışır.
    /// </summary>
    public sealed class BeatPipeline
    {
        private readonly BeatClock _clock;
        private readonly World _world;
        private readonly List<IBeatSystem>[] _stages = new List<IBeatSystem>[Enum.GetValues(typeof(BeatStage)).Length];
        private bool _running;

        /// <summary>Çalıştırılacak sıradaki vuruş.</summary>
        public long NextBeat { get; private set; }

        public BeatPipeline(BeatClock clock, World world, long firstBeat)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            NextBeat = firstBeat;
            for (int i = 0; i < _stages.Length; i++) _stages[i] = new List<IBeatSystem>();
        }

        public void Add(BeatStage stage, IBeatSystem system)
        {
            if (system == null) throw new ArgumentNullException(nameof(system));
            if (_running) throw new InvalidOperationException("Vuruş işlenirken sistem eklenemez.");
            _stages[(int)stage].Add(system);
        }

        /// <summary>Verilen vuruşa kadar (o dahil) çalışmamış vuruşları çalıştırır. Hepsi çalışmışsa false döner.</summary>
        internal bool RunThrough(long beat, double window)
        {
            if (_running) throw new InvalidOperationException("Vuruş işlenirken yeni vuruş çalıştırılamaz.");
            if (beat < NextBeat) return false;
            _running = true;
            try
            {
                while (NextBeat <= beat)
                {
                    var context = new BeatContext(NextBeat, _clock.TimeOfBeat(NextBeat), window, _world);
                    NextBeat++;
                    foreach (List<IBeatSystem> stage in _stages)
                    foreach (IBeatSystem system in stage)
                        system.OnBeat(context);
                }
            }
            finally
            {
                _running = false;
            }
            return true;
        }
    }
}
