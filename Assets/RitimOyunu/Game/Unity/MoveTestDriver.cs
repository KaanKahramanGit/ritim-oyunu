using System;
using RitimOyunu.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Client
{
    /// <summary>Tuşları ve şarkı zamanını hareket simülasyonuna taşır. Kural içermez.</summary>
    public sealed class MoveTestDriver : MonoBehaviour
    {
        [SerializeField] private BeatConductor conductor;
        [SerializeField] private DirectionInput input;
        [Tooltip("Boşsa hareket deneme alanı kurulur.")]
        [SerializeField] private MapSource mapSource;

        private readonly double[] _pressedAt = new double[4]; // Gerçek zaman, yöne göre
        private MoveSession _session;
        private LatencyProfile _latency; // Simülasyonun kullandığı ayar; değişiklik adım bitince alınır
        private bool _rebasing;
        private bool _wasPaused;

        public World World => _session.World;
        /// <summary>Öteki sistemler buraya eklenir. World gibi, bu bileşenin Start'ından sonra hazırdır.</summary>
        public BeatPipeline Pipeline => _session.Pipeline;
        public GridMoveSim Sim => _session.Sim;
        public MoveView View => _session.View;
        public TempoStats TempoStats => _session.TempoStats;
        public bool IsSettingsChangePending => _session.IsSettingsChangePending;

        /// <summary>Şu anki yargı zamanı (gecikme ayarı çıkarılmış). Görsel konum bununla sorulur.</summary>
        public double Now => _latency.JudgeTime(conductor.SongTime);

        /// <summary>
        /// Girdi şu an alınıyor mu? Duraklatırken ve ayar geçişinde bütün tuşlar zaten bırakılmış sayılır.
        /// Eski gecikme ayarı onaylanmadan basışlar yanlış değerlendirilirdi; BeatClockPanel de almaz.
        /// </summary>
        public bool AcceptsInput =>
            _session != null && !conductor.IsPaused && !conductor.HasUnconfirmedLatency && !_rebasing;

        /// <summary>Girdi olayının gerçek zamanının yargı zamanı. Bütün girdiler aynı ayarı kullanır.</summary>
        public double JudgeTimeAt(double realTime) => _latency.JudgeTime(conductor.SongTimeAt(realTime));

        public void SetReferences(BeatConductor beatConductor, DirectionInput directionInput, MapSource source = null)
        {
            mapSource = source;
            conductor = beatConductor;
            input = directionInput;
        }

        // Start: BeatConductor kendi Start'ında şarkıyı sıfırın biraz gerisinden başlatır; önce o çalışmalı.
        private void Start()
        {
            _latency = conductor.Latency;
            GridMap map;
            Cell start;
            if (mapSource != null) map = mapSource.CreateMap(out start);
            else
            {
                map = CreateTestMap();
                start = new Cell(map.Width / 2, map.Height / 2);
            }
            _session = new MoveSession(conductor.Clock, map, new MoveSettings(), start, Now);
        }

        private void OnEnable() => input.Changed += OnKeyChanged;
        private void OnDisable() => input.Changed -= OnKeyChanged;

        /// <summary>Yeni sayılar süren adım bitince geçerli olur. Basılı tuş korunur, sayaçlar sıfırlanır.</summary>
        public void RequestSettings(MoveSettings settings) => _session.RequestSettings(settings);

        private void OnKeyChanged(Direction direction, bool pressed, double realTime)
        {
            if (!AcceptsInput) return;
            double time = JudgeTimeAt(realTime);
            if (pressed)
            {
                _pressedAt[(int)direction] = realTime;
                Sim.Press(direction, time);
            }
            // Odak kaybında Input System tuşu kendisi "bırakabilir"; oyuncunun kısa basışı sayılmasın.
            else if (!Application.isFocused) Sim.CancelAll(time);
            else Sim.Release(direction, time, realTime - _pressedAt[(int)direction]);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _session != null) Sim.CancelAll(Now);
        }

        private void Update()
        {
            if (conductor.IsPaused && !_wasPaused) Sim.CancelAll(Now);
            _wasPaused = conductor.IsPaused;

            bool latencyChanged = conductor.Latency.HeardOffset != _latency.HeardOffset ||
                                  conductor.Latency.SeenOffset != _latency.SeenOffset;
            if (latencyChanged && !_rebasing)
            {
                _rebasing = true;
                Sim.CancelAll(Now);
            }

            double songTime = conductor.SongTimeAt(Math.Min(input.DeliveredUntil, Time.realtimeSinceStartupAsDouble));
            _session.AdvanceTo(_latency.JudgeTime(songTime));
            if (_rebasing && _session.TryRebase(conductor.Latency.JudgeTime(songTime)))
            {
                _latency = conductor.Latency;
                _rebasing = false;
            }
        }

        /// <summary>Yalnız hareketi denemek için birkaç engel; duvar özelliği değildir.</summary>
        private static GridMap CreateTestMap()
        {
            var map = new GridMap(MoveSettings.TestMapSize, MoveSettings.TestMapSize);
            int c = MoveSettings.TestMapSize / 2;
            for (int i = 0; i < 4; i++) map.Block(new Cell(c + 3, c - 1 + i)); // Düz engel
            map.Block(new Cell(c - 3, c + 2)); // Tek blok
            map.Block(new Cell(c - 4, c - 3)); // Köşe
            map.Block(new Cell(c - 3, c - 3));
            map.Block(new Cell(c - 4, c - 2));
            map.Block(new Cell(c + 1, c - 5)); // Bir hücrelik geçit
            map.Block(new Cell(c + 3, c - 5));
            return map;
        }
    }
}
