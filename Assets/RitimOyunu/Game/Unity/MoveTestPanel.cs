using System;
using RitimOyunu.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Client
{
    /// <summary>Hareket denemesinin küçük bilgi paneli.</summary>
    [DefaultExecutionOrder(60)] // Simülasyon kurulduktan sonra
    public sealed class MoveTestPanel : MonoBehaviour
    {
        [SerializeField] private BeatConductor conductor;
        [SerializeField] private MoveTestDriver driver;

        private static readonly double[] TempoChoices = { 100, 110, 120, 130, 140, 150 };

        private float _windowMs, _holdMs;
        private string _message = "";
        private bool _deviceChanged;
        private Action _pendingAction; // OnGUI içinde durum değiştirmek yerleşimi bozar; sonraki Update'te yapılır.

        public void SetReferences(BeatConductor beatConductor, MoveTestDriver testDriver)
        {
            conductor = beatConductor;
            driver = testDriver;
        }

        private void Start() => ShowSettings(driver.Sim.Settings);

        private void OnEnable() => conductor.AudioDeviceChanged += OnDeviceChanged;
        private void OnDisable() => conductor.AudioDeviceChanged -= OnDeviceChanged;
        private void OnDeviceChanged() => _deviceChanged = true;

        private void ShowSettings(MoveSettings settings)
        {
            _windowMs = (float)(settings.Window * 1000);
            _holdMs = (float)(settings.HoldThreshold * 1000);
        }

        private Vector2 _scroll;

        private void Update()
        {
            Action action = _pendingAction;
            _pendingAction = null;
            action?.Invoke();
        }

        private void Apply(MoveSettings settings)
        {
            try
            {
                driver.RequestSettings(settings);
                ShowSettings(settings);
                _message = "Uygulandı, sayaçlar sıfırlandı.";
            }
            catch (ArgumentException e)
            {
                _message = "Uygulanmadı: " + e.Message;
                ShowSettings(driver.Sim.Settings);
            }
        }

        public static float Scale => Mathf.Max(1f, Screen.height / 720f);
        /// <summary>Panelin yeri, ölçeklenmiş GUI biriminde.</summary>
        public static Rect Area => IsOpen ? new Rect(12, 12, 360, Screen.height / Scale - 24) : new Rect(12, 12, 130, 34);
        /// <summary>Kapalıyken yalnız açma düğmesi görünür; harita örtülmez.</summary>
        public static bool IsOpen { get; set; } = true;

        private void Awake() => IsOpen = true;

        private void OnGUI()
        {
            float scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            // Küçük Game görünümünde de bütün düğmelere ulaşılsın.
            if (conductor.HasUnconfirmedLatency) IsOpen = true; // Onay beklerken soru görünmeli
            GUILayout.BeginArea(Area, GUI.skin.box);
            if (GUILayout.Button(IsOpen ? "Ritim panelini kapat" : "Ritim paneli"))
            {
                bool open = !IsOpen;
                _pendingAction = () => IsOpen = open;
            }
            if (!IsOpen)
            {
                GUILayout.EndArea();
                return;
            }
            _scroll = GUILayout.BeginScrollView(_scroll);
            DrawContent();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawContent()
        {
            DrawLatency();
            if (conductor.HasUnconfirmedLatency) return;

            DrawTempo();
            GUILayout.Space(6);
            MoveStats stats = driver.Sim.Stats;
            GUILayout.Label("WASD / ok tuşları.  " + DirectionInput.SourceName);
            GUILayout.Label("Son basış: " + LastPress());
            GUILayout.Label($"Doğru {stats.Correct}   Yanlış {stats.Wrong}   Yürüyüş {stats.Walk}   Yok sayılan {stats.Ignored}");
            GUILayout.Label(stats.Correct + stats.Wrong == 0
                ? "Doğru oranı: -" : $"Doğru oranı: %{stats.CorrectRate * 100:F0}  (yürüyüş hariç)");
            GUILayout.Label($"Tutarak yürüme payı: %{stats.HoldShare * 100:F0}   (tutma adımı {stats.HoldSteps})");
            if (driver.Sim.LateEventCount > 0) GUILayout.Label($"! Geç gelen tuş olayı: {driver.Sim.LateEventCount}");

            GUILayout.Space(6);
            GUILayout.Label($"Pencere: ±{_windowMs:F0} ms");
            _windowMs = Mathf.Round(GUILayout.HorizontalSlider(_windowMs, 40f, 140f));
            GUILayout.Label($"Tutma eşiği: {_holdMs:F0} ms");
            _holdMs = Mathf.Round(GUILayout.HorizontalSlider(_holdMs, 100f, 240f));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Uygula ve sıfırla"))
            {
                double window = _windowMs / 1000.0, hold = _holdMs / 1000.0;
                _pendingAction = () => Apply(new MoveSettings(window, hold));
            }
            if (GUILayout.Button("Varsayılan")) _pendingAction = () => Apply(new MoveSettings());
            if (GUILayout.Button(conductor.IsPaused ? "Devam et" : "Duraklat"))
                _pendingAction = () => conductor.SetPaused(!conductor.IsPaused);
            GUILayout.EndHorizontal();
            if (driver.IsSettingsChangePending) GUILayout.Label("Süren adım bitince uygulanacak...");
            else if (_message.Length > 0) GUILayout.Label(_message);
        }

        private void DrawTempo()
        {
            BeatClock clock = conductor.Clock;
            TempoDirector tempo = conductor.Tempo;
            double now = conductor.SongTime;
            string change = tempo.TryGetNextChange(now, out long beatsLeft, out double nextBpm)
                ? $"{beatsLeft} vuruş sonra → {nextBpm:F0}" : "değişim yok";
            GUILayout.Label($"Tempo: {clock.BpmAt(clock.BeatAt(now)):F0} BPM   ({change})");

            GUILayout.BeginHorizontal();
            foreach (double bpm in TempoChoices)
            {
                string text = bpm == tempo.SelectedBpm ? $"[{bpm:F0}]" : $"{bpm:F0}";
                if (GUILayout.Button(text)) _pendingAction = () => conductor.Tempo.SelectBpm(bpm);
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button(tempo.IsVariable ? "Değişken: AÇIK" : "Değişken: KAPALI"))
                _pendingAction = () => conductor.Tempo.SetVariable(!conductor.Tempo.IsVariable, conductor.SongTime);

            foreach (TempoStats.Row row in driver.TempoStats.Rows)
                GUILayout.Label($"{row.Bpm} BPM: doğru %{row.CorrectRate * 100:F0}  ({row.Correct + row.Wrong} basış)");
        }

        private void DrawLatency()
        {
            if (_deviceChanged)
            {
                GUILayout.Label("! Ses aygıtı değişti: gecikme ayarı artık yanlış olabilir. Vuruş saati sahnesinde yeniden ölç.");
                if (GUILayout.Button("Anladım")) _pendingAction = () => _deviceChanged = false;
            }

            LatencyProfile used = conductor.Latency;
            if (!conductor.HasUnconfirmedLatency)
            {
                GUILayout.Label($"Gecikme ayarı: ses {used.HeardOffset * 1000:F0} ms, görüntü {used.SeenOffset * 1000:F0} ms");
                return;
            }

            LatencyProfile saved = conductor.SavedLatency;
            GUILayout.Label($"ÖNCEKİ AYAR BULUNDU: ses {saved.HeardOffset * 1000:F0} ms, görüntü {saved.SeenOffset * 1000:F0} ms");
            GUILayout.Label("Ölçtüğün kulaklık ve ekran aynı mı? Seçim yapana kadar tuşlar çalışmaz. Emin değilsen Vuruş saati sahnesinde yeniden ölç.");
            if (GUILayout.Button("Evet, aynı: bu ayarı kullan")) _pendingAction = () => conductor.ResolveSavedLatency(true);
            if (GUILayout.Button("Hayır: ayarsız devam et (0 ms)")) _pendingAction = () => conductor.ResolveSavedLatency(false);
        }

        private string LastPress()
        {
            if (driver.Sim.Log.Count == 0) return "-";
            PressRecord press = driver.Sim.Log[driver.Sim.Log.Count - 1];
            double ms = press.Judgement.Offset * 1000;
            return $"{ClassName(press.Class)}  {Math.Abs(ms):F0} ms {(ms < 0 ? "erken" : "geç")}{(press.Blocked ? "  (engel)" : press.WithoutStep ? "  (adım yok)" : "")}";
        }

        private static string ClassName(PressClass value)
        {
            switch (value)
            {
                case PressClass.Pending: return "...";
                case PressClass.Correct: return "DOĞRU";
                case PressClass.Wrong: return "YANLIŞ";
                case PressClass.Walk: return "YÜRÜYÜŞ";
                case PressClass.Ignored: return "YOK SAYILDI";
                default: return "İPTAL";
            }
        }
    }
}
