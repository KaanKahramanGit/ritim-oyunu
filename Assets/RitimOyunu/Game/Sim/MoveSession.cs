using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Simülasyon ile görselini birlikte tutar ve oyun sürerken güvenle yeniden kurar. Yeniden kurma, adımın ve
    /// görselin bittiği ana ertelenir (en çok birkaç vuruş); böylece karakter sıçramaz.
    ///
    /// Dünya ve vuruş hattı yeniden kurmadan etkilenmez; öteki sistemler Pipeline.Add ile bir kez eklenir.
    /// </summary>
    public sealed class MoveSession : IBeatSystem
    {
        private readonly BeatClock _clock;
        private readonly int _player;
        private MoveSettings _requested;

        public World World { get; }
        public BeatPipeline Pipeline { get; }
        public GridMoveSim Sim { get; private set; }
        public MoveView View { get; private set; }
        /// <summary>Sim.Stats ile birlikte sıfırlanır.</summary>
        public TempoStats TempoStats { get; private set; }
        public bool IsSettingsChangePending => _requested != null;

        public MoveSession(BeatClock clock, GridMap map, MoveSettings settings, Cell start, double startTime)
        {
            _clock = clock;
            World = new World(map);
            _player = World.AddUnit(start);
            Pipeline = new BeatPipeline(clock, World, new BeatJudge(clock, settings.Window).Judge(startTime).Cycle);
            Pipeline.Add(BeatStage.PlayerMove, this);
            Use(new GridMoveSim(clock, World, _player, settings, startTime, pipeline: Pipeline));
        }

        void IBeatSystem.OnBeat(BeatContext beat) => Sim.CommitSteps();

        /// <summary>Sayıları değiştirmek ister. Birlikte çalışamayan sayılarda hemen hata verir.</summary>
        public void RequestSettings(MoveSettings settings)
        {
            settings.Validate(_clock);
            _requested = settings;
        }

        public void AdvanceTo(double time)
        {
            Sim.AdvanceTo(time);
            if (_requested == null || !View.IsIdleAt(Sim.Time)) return;
            GridMoveSim next = Sim.TryContinueWith(_requested);
            if (next == null) return;
            _requested = null;
            Use(next);
        }

        /// <summary>
        /// Zaman ekseni değişti (gecikme ayarı): bulunulan hücrede, yeni eksendeki anla temiz başlar. Basılı tuşlar
        /// bırakılmış sayılır. Adım yarımsa hiçbir şey yapmaz ve false döner.
        /// </summary>
        public bool TryRebase(double newTime)
        {
            if (!Sim.IsSettled || !View.IsIdleAt(Sim.Time)) return false;
            MoveSettings settings = _requested ?? Sim.Settings;
            _requested = null;
            Use(new GridMoveSim(_clock, World, _player, settings, newTime, Sim.Facing, Pipeline));
            return true;
        }

        private void Use(GridMoveSim sim)
        {
            Sim = sim;
            View = new MoveView(sim);
            TempoStats = new TempoStats(sim, _clock);
            // Yeni pencere ya da eksen ileri sıçradıysa, kararı geçmiş vuruşlar şimdi işlenir; hiçbiri atlanmaz.
            Pipeline.RunThrough(sim.Cycle - 1, sim.Settings.Window);
        }
    }
}
