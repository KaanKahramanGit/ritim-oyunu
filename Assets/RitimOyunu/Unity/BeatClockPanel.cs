using System;
using RitimOyunu.Sim;
using UnityEngine;

namespace RitimOyunu.Client
{
    /// <summary>Vuruş saati deneme paneli: sayaçlar, basış testi, gecikme ayarı ve kayma testi.</summary>
    public sealed class BeatClockPanel : MonoBehaviour
    {
        [SerializeField] private BeatConductor conductor;
        [SerializeField] private TapInput tapInput;
        [SerializeField] private DriftTest driftTest;

        private BeatJudge _judge;
        private LatencyCalibration _calibration;
        private CalibrationResult _calibrationResult;
        private double _maxDifference;
        private string _lastTap = "Boşluk tuşuna vuruşta bas.";
        private string _warning = "";
        private Action _pendingAction; // OnGUI içinde durum değiştirmek yerleşimi bozar; sonraki Update'te yapılır.

        private bool IsCalibrating => conductor.Mode != MetronomeMode.EveryBeat;

        public void SetReferences(BeatConductor beatConductor, TapInput input, DriftTest test)
        {
            conductor = beatConductor;
            tapInput = input;
            driftTest = test;
        }

        private void Awake()
        {
            _judge = new BeatJudge(conductor.Clock);
            _calibration = new LatencyCalibration();
        }

        private void OnEnable()
        {
            tapInput.Tapped += OnTapped;
            conductor.AudioDeviceChanged += OnDeviceChanged;
        }

        private void OnDisable()
        {
            tapInput.Tapped -= OnTapped;
            conductor.AudioDeviceChanged -= OnDeviceChanged;
        }

        private void Update()
        {
            Action action = _pendingAction;
            _pendingAction = null;
            action?.Invoke();

            double difference = conductor.SongTime - conductor.DspSongTime;
            if (!conductor.IsPaused && Math.Abs(difference) > Math.Abs(_maxDifference)) _maxDifference = difference;
        }

        private void OnDeviceChanged()
        {
            _calibration.Clear();
            _calibrationResult = _calibration.Compute();
            _maxDifference = 0;
            _warning = "Ses aygıtı değişti: ses ayarını yeniden yap.";
        }

        private void OnTapped(double realTime)
        {
            if (conductor.IsPaused || conductor.HasUnconfirmedLatency) return;
            double rawTime = conductor.SongTimeAt(realTime);

            if (IsCalibrating)
            {
                _calibration.AddTap(rawTime);
                _calibrationResult = _calibration.Compute();
                return;
            }

            BeatJudgement judgement = _judge.Judge(conductor.Latency.JudgeTime(rawTime));
            double ms = judgement.Offset * 1000;
            string side = ms < 0 ? "erken" : "geç";
            _lastTap = $"{(judgement.IsOnBeat ? "VURUŞTA" : "KAÇTI")}  {Math.Abs(ms):F0} ms {side}  (vuruş {judgement.NearestBeat})";
        }

        private void BeginCalibration(MetronomeMode mode)
        {
            driftTest.Cancel("ayar başlatıldı.");
            _calibration.Clear();
            _calibrationResult = _calibration.Compute();
            conductor.SetMode(mode);
        }

        private void SaveCalibration()
        {
            if (conductor.Mode == MetronomeMode.CalibrationClick)
            {
                conductor.SaveHeardOffset(_calibrationResult.Offset);
                _warning = "";
            }
            else conductor.SaveSeenOffset(_calibrationResult.Offset);
            conductor.SetMode(MetronomeMode.EveryBeat);
        }

        private void Button(string text, Action action)
        {
            if (GUILayout.Button(text)) _pendingAction = action;
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(12, 12, 470, 690), GUI.skin.box);

            long beat = conductor.Clock.BeatAt(conductor.SongTime);
            GUILayout.Label($"Vuruş: {beat}   ({conductor.Clock.BpmAt(beat):F0} BPM)");
            double now = (conductor.SongTime - conductor.DspSongTime) * 1000;
            GUILayout.Label($"Yumuşak zaman - DSP: {now:F1} ms / en çok {_maxDifference * 1000:F1} ms  (normali 0 ile {conductor.BufferSeconds * 1000:F1} arası)");
            GUILayout.Label($"Ses: {conductor.SampleRate} Hz, tampon {conductor.BufferSize}   Sert eşitleme: {conductor.ResyncCount}   Duraksama: {conductor.StallCount}");
            GUILayout.Label("Tuş: " + TapInput.SourceName);
            GUILayout.Label($"Kullanılan ayar: ses {conductor.Latency.HeardOffset * 1000:F0} ms, görüntü {conductor.Latency.SeenOffset * 1000:F0} ms");
            if (_warning.Length > 0) GUILayout.Label("! " + _warning);

            Button(conductor.IsPaused ? "Devam et" : "Duraklat", () => conductor.SetPaused(!conductor.IsPaused));
            GUILayout.Space(8);

            if (conductor.HasUnconfirmedLatency) DrawSavedLatencyQuestion();
            else if (IsCalibrating) DrawCalibration();
            else DrawTests();

            GUILayout.EndArea();
        }

        private void DrawSavedLatencyQuestion()
        {
            LatencyProfile saved = conductor.SavedLatency;
            GUILayout.Label($"ÖNCEKİ AYAR BULUNDU: ses {saved.HeardOffset * 1000:F0} ms, görüntü {saved.SeenOffset * 1000:F0} ms");
            GUILayout.Label("Bu ayar ölçüldüğündeki kulaklığı ve ekranı mı kullanıyorsun? Emin değilsen yeniden ölç.");
            Button("Evet, aynı: bu ayarı kullan", () => conductor.ResolveSavedLatency(true));
            Button("Hayır, yeniden ölç", () =>
            {
                conductor.ResolveSavedLatency(false);
                BeginCalibration(MetronomeMode.CalibrationClick);
            });
            Button("Ayarsız devam et (0 ms)", () => conductor.ResolveSavedLatency(false));
        }

        private void DrawTests()
        {
            GUILayout.Label("Basış testi: " + _lastTap);
            Button("Ses ayarını başlat (kulaklık)", () => BeginCalibration(MetronomeMode.CalibrationClick));
            Button("Görüntü ayarını başlat (ekran)", () => BeginCalibration(MetronomeMode.Silent));
            GUILayout.Space(8);

            if (driftTest.IsRunning)
            {
                GUILayout.Label($"Kayma testi sürüyor: {driftTest.Elapsed:F0} / 600 sn. Dokunma, duraklatma.");
                Button("Testi iptal et", () => driftTest.Cancel("elle iptal edildi."));
            }
            else if (!conductor.IsPaused) Button("10 dakikalık kayma testini başlat", driftTest.Begin);
            if (driftTest.Result.Length > 0) GUILayout.Label(driftTest.Result);
        }

        private void DrawCalibration()
        {
            bool hearing = conductor.Mode == MetronomeMode.CalibrationClick;
            GUILayout.Label(hearing
                ? "SES AYARI: Gözünü kapat. Tık 1,6 saniyede bir gelir. Yalnız duyduğun tıkla birlikte boşluğa bas."
                : "GÖRÜNTÜ AYARI: Ses kapalı. Küp 1,6 saniyede bir büyür. Tam büyüdüğü anda boşluğa bas.");
            GUILayout.Label($"Basış: {_calibration.TapCount} (en az {LatencyCalibration.MinimumTaps}), elenen {_calibrationResult.RejectedTaps}");
            GUILayout.Label($"Ölçülen: {_calibrationResult.Offset * 1000:F0} ms, hata payı ±{_calibrationResult.Uncertainty * 1000:F0} ms");
            GUILayout.Label(StatusText(_calibrationResult.Status));

            GUI.enabled = _calibrationResult.IsReliable;
            Button("Kaydet ve bitir", SaveCalibration);
            GUI.enabled = true;
            Button("Baştan ölç", () => BeginCalibration(conductor.Mode));
            Button("Vazgeç", () => conductor.SetMode(MetronomeMode.EveryBeat));
        }

        private static string StatusText(CalibrationStatus status)
        {
            switch (status)
            {
                case CalibrationStatus.Reliable: return "Sonuç güvenilir.";
                case CalibrationStatus.NotEnoughTaps: return "Daha çok basış gerekli.";
                case CalibrationStatus.TooScattered: return "Basışlar dağınık; basmaya devam et ya da baştan ölç.";
                default: return "Sonuç inandırıcı aralığın (-200 ile 500 ms) dışında; baştan ölç.";
            }
        }
    }
}
