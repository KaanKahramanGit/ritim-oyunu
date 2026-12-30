using System;
using System.Collections.Generic;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Sim
{
    /// <summary>
    /// Izgara hareketinin kuralları. Unity'ye ve kare hızına bağlı değildir.
    ///
    /// Kullanım: tuş olayları zaman damgasıyla Press/Release/CancelAll ile verilir, sonra AdvanceTo çağrılır.
    /// Zaman, gecikme ayarı çıkarılmış şarkı zamanıdır (LatencyProfile.JudgeTime), saniye.
    ///
    /// Kare hızından bağımsızlık: her şey olay ve vuruş zamanlarından hesaplanır. AdvanceTo(T), T'den KESİN
    /// olarak önceki işleri yapar; böylece tam T anındaki bir tuş olayı sonradan gelse de sonuç değişmez.
    ///
    /// Adım bütçesi (credit): her döngü 1 adım hakkı verir, hak birikmez. Vuruşta basış, hak bittiyse sonraki
    /// vuruştan 1 adım borç alır; borç varken yalnız vuruşta basış yürütür. Bu yüzden N döngüde en çok N+1 adım
    /// atılır ve vuruşta basan oyuncunun basışı hiç boşa gitmez. Vuruş başına en çok bir basış DOĞRU sayılır.
    ///
    /// Hak yoksa pencere dışı basış adım attırmaz, ama yine YANLIŞ ya da YÜRÜYÜŞ olur; yoksa tuş ezen oyuncu
    /// her vuruşta cezasız doğru alırdı. Adımsız basışlardan döngüde yalnız biri değerlendirilir, gerisi yok sayılır.
    ///
    /// Kuralların boş bıraktığı yerlerde seçilen davranış:
    /// - Kapalı hücreye basış ya da duvara doğru tutma yer değiştirmez, bu yüzden adım hakkı harcamaz.
    /// - Tutma adımından sonra aynı vuruşta basılan yön, ikinci (borç) adımdır; önceki adım geri alınmaz.
    /// - Yok sayılan basış yürütmez, ama tuş tutulmaya devam ederse hak doğunca tutma adımı attırır.
    /// - En yeni tuş bırakılırsa, hâlâ tutulan eski yön bırakma anından itibaren geçerlidir.
    /// </summary>
    public sealed class GridMoveSim
    {
        private const int LogLimit = 256;

        private enum EventKind { Press, Release, CancelAll }

        private readonly struct InputEvent
        {
            public readonly EventKind Kind;
            public readonly Direction Direction;
            public readonly double Time;
            public readonly double RealHeld;

            public InputEvent(EventKind kind, Direction direction, double time, double realHeld)
            {
                RealHeld = realHeld;
                Kind = kind;
                Direction = direction;
                Time = time;
            }
        }

        private readonly BeatClock _clock;
        private readonly BeatJudge _judge;
        private readonly World _world;
        private readonly int _unit;
        private readonly BeatPipeline _pipeline;
        private readonly Queue<InputEvent> _queue = new Queue<InputEvent>();
        private readonly List<PressRecord> _held = new List<PressRecord>(); // Basılış sırasıyla; sonuncu en yeni
        private readonly List<PressRecord> _log = new List<PressRecord>();

        private double _lastQueued;
        private double _heldChangedAt; // En yeni tuşun kim olduğu en son ne zaman değişti
        private readonly List<MoveStep> _steps = new List<MoveStep>(); // Bu döngünün, henüz kesinleşmemiş adımları
        private int _credit = 1; // 1: adım hakkı var, 0: bitti, -1: sonraki vuruştan borç alındı
        private bool _correctInCycle;
        private bool _holdStepInCycle;
        private bool _offBeatInCycle;

        public MoveSettings Settings { get; }
        public MoveStats Stats { get; } = new MoveStats();

        /// <summary>Kesinleşmiş hücre ve yön. Yalnız karar anında (vuruş + pencere) değişir.</summary>
        public Cell Cell { get; private set; }
        public Direction Facing { get; private set; }
        /// <summary>Başlamış ama kesinleşmemiş adımlar da sayılınca varılacak hücre.</summary>
        public Cell Destination { get; private set; }

        public double Time { get; private set; }
        /// <summary>Henüz karara bağlanmamış döngü.</summary>
        public long Cycle { get; private set; }
        /// <summary>Zamanı geçmiş damgayla gelen ve simülasyon anına çekilen olay sayısı. Normalde 0'dır.</summary>
        public int LateEventCount { get; private set; }

        /// <summary>Son basışlar, yok sayılanlar dahil.</summary>
        public IReadOnlyList<PressRecord> Log => _log;

        /// <summary>Adım başladı (engelliyse yalnız yön değişti).</summary>
        public event Action<MoveStep> StepStarted;
        /// <summary>Karar anı: döngünün adımları sırayla kesinleşti.</summary>
        public event Action<MoveStep> StepDecided;
        /// <summary>Bir basışın sınıfı kesinleşti.</summary>
        public event Action<PressRecord> PressResolved;

        /// <summary>Tek başına hareket: haritadan kendi dünyasını kurar, vuruşta başka sistem çalışmaz.</summary>
        public GridMoveSim(BeatClock clock, GridMap map, MoveSettings settings, Cell start, double startTime)
            : this(clock, CreateWorld(map, start, out int unit), unit, settings, startTime)
        {
        }

        /// <param name="unit">Dünyaya önceden eklenmiş birim; adımlar onu taşır.</param>
        /// <param name="pipeline">
        /// Verilirse karar anı onun vuruşudur ve adımların kesinleşmesi için PlayerMove aşamasından CommitSteps çağrılmalıdır.
        /// </param>
        public GridMoveSim(BeatClock clock, World world, int unit, MoveSettings settings, double startTime,
            Direction facing = Direction.Down, BeatPipeline pipeline = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _unit = unit;
            _pipeline = pipeline;
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            settings.Validate(clock);
            CheckTime(startTime);
            _judge = new BeatJudge(clock, settings.Window);
            Cell = Destination = world.CellOf(unit);
            Facing = facing;
            Time = _lastQueued = _heldChangedAt = startTime;
            Cycle = _judge.Judge(startTime).Cycle;
        }

        /// <summary>
        /// Yarım kalan adım, sınıfı belli olmayan basış ya da işlenmemiş olay yok; kurallar değiştirilebilir.
        /// </summary>
        public bool IsSettled => _steps.Count == 0 && _queue.Count == 0 && OldestPending() == null;

        /// <summary>
        /// Aynı hücreden ve aynı andan, yeni sayılarla süren simülasyon. Basılı tuşlar korunur, sayaçlar sıfırlanır.
        /// Şu an geçilemiyorsa null döner: iş yarımdır ya da yeni pencereye göre kapanmış döngü yeniden açılır
        /// (o zaman aynı vuruşta ikinci adım atılabilirdi). Sonraki karede yeniden denenir.
        /// </summary>
        public GridMoveSim TryContinueWith(MoveSettings settings)
        {
            if (!IsSettled) return null;
            var next = new GridMoveSim(_clock, _world, _unit, settings, Time, Facing, _pipeline);
            if (next.Cycle < Cycle) return null;
            next._held.AddRange(_held);
            next._heldChangedAt = _heldChangedAt;
            // Bütçe de korunur; yoksa sayı değiştirmek borcu silerdi.
            next._credit = (int)Math.Min(1, _credit + (next.Cycle - Cycle));
            if (next.Cycle == Cycle)
            {
                next._correctInCycle = _correctInCycle;
                next._holdStepInCycle = _holdStepInCycle;
                next._offBeatInCycle = _offBeatInCycle;
            }
            return next;
        }

        public void Press(Direction direction, double time) => Enqueue(EventKind.Press, direction, time);

        /// <param name="realHeld">
        /// Tuşun gerçek saatle tutulduğu süre, saniye (bilinmiyorsa 0). Ses duraksayınca şarkı zamanı yavaşlar;
        /// 200 ms'lik tutuş şarkıda 150 ms görünüp yanlış sayılmasın diye uzun olan süre geçerlidir.
        /// Adımların zamanını etkilemez.
        /// </param>
        public void Release(Direction direction, double time, double realHeld = 0)
        {
            CheckTime(realHeld);
            Enqueue(EventKind.Release, direction, time, realHeld);
        }

        /// <summary>
        /// Odak kaybı / duraklatma: bütün tuşlar bırakılmış sayılır, sınıfı belli olmayan basış iptal edilir.
        /// Başlamış adım tamamlanır.
        /// </summary>
        public void CancelAll(double time) => Enqueue(EventKind.CancelAll, default, time);

        /// <summary>Zamanı ilerletir. Aradan kaç döngü geçtiği fark etmez. Geriye gitme isteği yok sayılır.</summary>
        public void AdvanceTo(double time)
        {
            CheckTime(time);
            while (_queue.Count > 0 && _queue.Peek().Time <= time)
            {
                InputEvent e = _queue.Dequeue();
                RunBefore(e.Time);
                if (e.Kind == EventKind.Press) OnPress(e.Direction, e.Time);
                else if (e.Kind == EventKind.Release) OnRelease(e.Direction, e.Time, e.RealHeld);
                else OnCancelAll(e.Time);
            }
            RunBefore(time);
            Time = Math.Max(Time, time);
        }

        private static World CreateWorld(GridMap map, Cell start, out int unit)
        {
            var world = new World(map);
            unit = world.AddUnit(start);
            return world;
        }

        private static void CheckTime(double time)
        {
            if (double.IsNaN(time) || double.IsInfinity(time)) throw new ArgumentOutOfRangeException(nameof(time));
        }

        private void Enqueue(EventKind kind, Direction direction, double time, double realHeld = 0)
        {
            CheckTime(time);
            if (time < Time) LateEventCount++;
            _lastQueued = Math.Max(time, Math.Max(Time, _lastQueued)); // Sıra korunur
            _queue.Enqueue(new InputEvent(kind, direction, _lastQueued, realHeld));
        }

        /// <summary>Verilen andan önce olması gereken işleri zaman sırasıyla yapar.</summary>
        private void RunBefore(double time)
        {
            long cycleAtTime = _judge.Judge(time).Cycle;
            while (true)
            {
                // Döngü sınırını yalnız BeatJudge bilir; ayrı bir karşılaştırma yuvarlamada ondan sapabilirdi.
                double decide = Cycle < cycleAtTime
                    ? _clock.TimeOfBeat(Cycle) + Settings.Window : double.PositiveInfinity;
                double hold = NextHoldStart();
                PressRecord walker = OldestPending();
                double walk = walker == null ? double.PositiveInfinity : walker.Time + Settings.HoldThreshold;

                if (walk < time && walk <= hold && walk <= decide) Resolve(walker, PressClass.Walk, walk);
                else if (hold < time && hold <= decide) StartHoldStep(hold);
                else if (!double.IsPositiveInfinity(decide)) Decide();
                else return;
            }
        }

        private PressRecord OldestPending()
        {
            foreach (PressRecord press in _held)
                if (press.Class == PressClass.Pending) return press;
            return null;
        }

        private double NextHoldStart()
        {
            if (_credit < 1 || _holdStepInCycle || _held.Count == 0) return double.PositiveInfinity;
            double lead = _clock.TimeOfBeat(Cycle) - Settings.Travel; // Tam vuruşta varsın
            double threshold = _held[_held.Count - 1].Time + Settings.HoldThreshold;
            return Math.Max(lead, Math.Max(threshold, _heldChangedAt));
        }

        private void StartHoldStep(double time)
        {
            _holdStepInCycle = true;
            StartStep(_held[_held.Count - 1].Direction, time, true);
        }

        private void StartStep(Direction direction, double time, bool fromHold)
        {
            Cell target = Destination.Neighbour(direction);
            // Hücre karar anında değil, şimdi ayrılır: görsel yola çıktı, artık başkası giremez (bkz. World).
            if (!_world.TryReserve(_unit, target)) target = Destination;
            else _credit--;
            var step = new MoveStep(Cycle, direction, Destination, target, time, time + Settings.Travel, fromHold);
            Destination = target;
            _steps.Add(step);
            StepStarted?.Invoke(step);
        }

        private void Decide()
        {
            // false: zaman ekseni geri alındı, bu vuruş zaten çalıştı. Öteki sistemler tekrarlanmaz, oyuncu yürür.
            if (_pipeline == null || !_pipeline.RunThrough(Cycle, Settings.Window)) CommitSteps();
            _credit = Math.Min(1, _credit + 1);
            _correctInCycle = _holdStepInCycle = _offBeatInCycle = false;
            Cycle++;
        }

        /// <summary>Döngünün adımlarını kesinleştirir. PlayerMove aşamasının işidir.</summary>
        internal void CommitSteps()
        {
            _world.CommitMove(_unit);
            foreach (MoveStep step in _steps)
            {
                Cell = step.To;
                Facing = step.Direction;
                if (step.FromHold) Stats.HoldSteps++;
                StepDecided?.Invoke(step);
            }
            _steps.Clear();
        }

        private void OnPress(Direction direction, double time)
        {
            if (_held.Exists(p => p.Direction == direction)) return; // Bırakılmadan ikinci kez gelen aynı tuş

            var press = new PressRecord(direction, time, _judge.Judge(time));
            _held.Add(press);
            _heldChangedAt = time;
            if (_log.Count == LogLimit) _log.RemoveAt(0);
            _log.Add(press);

            bool onBeat = press.Judgement.IsOnBeat;
            bool canStep = onBeat ? !_correctInCycle : _credit >= 1;
            press.WithoutStep = !canStep;
            if (!canStep && (onBeat || _offBeatInCycle))
            {
                Resolve(press, PressClass.Ignored, time);
                return;
            }
            if (canStep)
            {
                press.Blocked = !_world.CanWalk(_unit, Destination.Neighbour(direction));
                StartStep(direction, time, false);
            }
            if (!onBeat)
            {
                _offBeatInCycle = true;
                return; // Yanlış mı yürüyüş mü, sonra belli olur
            }
            _correctInCycle = true;
            Resolve(press, PressClass.Correct, time);
        }

        private void OnRelease(Direction direction, double time, double realHeld)
        {
            int index = _held.FindIndex(p => p.Direction == direction);
            if (index < 0) return;
            PressRecord press = _held[index];
            if (index == _held.Count - 1) _heldChangedAt = time;
            _held.RemoveAt(index);

            if (press.Class != PressClass.Pending) return;
            bool longEnough = Math.Max(time - press.Time, realHeld) >= Settings.HoldThreshold - BeatJudge.Tolerance;
            Resolve(press, longEnough ? PressClass.Walk : PressClass.Wrong, time);
        }

        private void OnCancelAll(double time)
        {
            foreach (PressRecord press in _held)
                if (press.Class == PressClass.Pending) Resolve(press, PressClass.Cancelled, time);
            _held.Clear();
        }

        private void Resolve(PressRecord press, PressClass result, double time)
        {
            press.Class = result;
            press.ResolvedAt = time;
            switch (result)
            {
                case PressClass.Correct: Stats.Correct++; break;
                case PressClass.Wrong: Stats.Wrong++; break;
                case PressClass.Walk: Stats.Walk++; break;
                case PressClass.Ignored: Stats.Ignored++; break;
                case PressClass.Cancelled: Stats.Cancelled++; break;
            }
            PressResolved?.Invoke(press);
        }
    }
}
