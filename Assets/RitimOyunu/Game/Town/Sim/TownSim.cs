using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Kasabanın kuralları: fareyle inşa, maden, bant, altın. Unity'ye ve kare hızına bağlı değildir.
    ///
    /// Fare olayları yargı zamanıyla verilir ve bekletilir; her biri kendi vuruşunun kararında (vuruş + pencere),
    /// Build aşamasında işlenir. Doluluk World'den sorulur; burada ayrıca tutulmaz.
    ///
    /// Vuruş başına en çok bir iş yapılır (bina ya da yıkım). Geçerli ilk tık vuruşu kullanır; aynı döngüdeki
    /// sonrakiler ücretsiz yok sayılır. Konamayan tık vuruşu harcamaz.
    ///
    /// Bant basışı vuruşunda konur. Sürüklemeye dönüşürse doğru ya da yanlış sayılmaz ve iskeleyse hemen biter;
    /// kalan hücreler sıraya girer, tık yapılmayan her vuruşta biri döşenir. Sıradaki hücrede oyuncu varsa beklenir;
    /// başka bina varsa ya da altın yetmezse o yolun kalanı iptal olur.
    /// </summary>
    public sealed class TownSim
    {
        private const int LogLimit = 256;

        private enum EventKind { Press, Drag, Release, Interrupt, Clear }

        private readonly struct InputEvent
        {
            public readonly EventKind Kind;
            public readonly double Time;
            public readonly TownTool Tool;
            public readonly Cell Cell;
            public readonly Direction Direction;

            public InputEvent(EventKind kind, double time, TownTool tool, Cell cell, Direction direction)
            {
                Kind = kind;
                Time = time;
                Tool = tool;
                Cell = cell;
                Direction = direction;
            }
        }

        private sealed class Stage : IBeatSystem
        {
            private readonly Action<BeatContext> _action;
            public Stage(Action<BeatContext> action) => _action = action;
            public void OnBeat(BeatContext beat) => _action(beat);
        }

        private readonly BeatClock _clock;
        private readonly World _world;
        private readonly BeltFlow _flow;
        private readonly List<TownBuilding> _buildings = new List<TownBuilding>(); // Konma sırasıyla
        private readonly Dictionary<int, TownBuilding> _byId = new Dictionary<int, TownBuilding>();
        private readonly Queue<InputEvent> _queue = new Queue<InputEvent>();
        private readonly List<BeltStroke> _strokes = new List<BeltStroke>(); // Eskiden yeniye
        private readonly List<BuildClick> _log = new List<BuildClick>();
        private readonly List<TownItem> _arrived = new List<TownItem>();
        private BeltStroke _held; // Sol tuş hâlâ basılı
        private BeatJudge _judge;
        private bool _beatUsed;
        private int _lastItem;
        private double _lastDecision = double.NegativeInfinity;

        public TownSettings Settings { get; }
        public TownMap Map { get; }
        public BuildStats Stats { get; } = new BuildStats();
        public TownLedger Ledger { get; } = new TownLedger();
        public int Gold { get; private set; }
        public int MineCount { get; private set; }
        /// <summary>İşlenmiş son vuruş; henüz yoksa -1'den küçük olabilir.</summary>
        public long LastBeat { get; private set; } = long.MinValue;

        public IReadOnlyList<TownBuilding> Buildings => _buildings;
        /// <summary>Son vuruşta merkeze varan cevherler; görsel onları içeri kadar götürür.</summary>
        public IReadOnlyList<TownItem> Arrived => _arrived;
        /// <summary>Son tıklar, yok sayılanlar dahil.</summary>
        public IReadOnlyList<BuildClick> Log => _log;

        public event Action<BuildClick> ClickResolved;

        /// <param name="pipeline">Build ve Belt aşamalarına kendini ekler.</param>
        public TownSim(BeatClock clock, World world, BeatPipeline pipeline, TownMap map, TownSettings settings)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Gold = settings.StartGold;
            _flow = new BeltFlow(BuildingAt);

            int centre = world.TryBuild(map.CentreCorner, TownSettings.CentreSize, TownSettings.CentreSize);
            if (centre == 0) throw new ArgumentException("Merkezin yeri dolu.", nameof(map));
            Register(new TownBuilding(centre, BuildingKind.Centre, map.CentreCorner, default, 0, true, 0));

            pipeline.Add(BeatStage.Build, new Stage(OnBuild));
            pipeline.Add(BeatStage.Belt, new Stage(OnBelt));
        }

        // ---- Sorular ----

        public TownBuilding BuildingAt(Cell cell) =>
            _byId.TryGetValue(_world.BuildingAt(cell), out TownBuilding building) ? building : null;

        public int CostOf(BuildingKind kind) => kind == BuildingKind.Belt
            ? Settings.BeltCost : Settings.MineCost + Settings.MineCostStep * MineCount;

        /// <summary>Şu an konabilir mi? Kesin cevap, tıkın vuruşunda yeniden sorulur.</summary>
        public PlaceResult CanPlace(BuildingKind kind, Cell cell)
        {
            if (!_world.Contains(cell)) return PlaceResult.Outside;
            if (!_world.CanBuild(cell)) return PlaceResult.Occupied;
            if (kind == BuildingKind.Mine && !Map.IsOre(cell)) return PlaceResult.NotOre;
            return Gold >= CostOf(kind) ? PlaceResult.Ok : PlaceResult.NoGold;
        }

        public bool CanDemolish(Cell cell)
        {
            TownBuilding building = BuildingAt(cell);
            return building != null && building.Kind != BuildingKind.Centre;
        }

        /// <summary>Tek tıkla konacak bandın yönü: yanda merkez varsa ona, yoksa cevherini alacak banda, yoksa verilen yöne.</summary>
        public Direction SuggestDirection(Cell cell, Direction otherwise)
        {
            for (int d = 0; d < 4; d++)
                if (BuildingAt(cell.Neighbour((Direction)d))?.Kind == BuildingKind.Centre) return (Direction)d;
            for (int d = 0; d < 4; d++)
                if (Accepts(cell, cell.Neighbour((Direction)d))) return (Direction)d;
            return otherwise;
        }

        /// <summary>Cevherlerin son vuruştaki yollarının neresinde çizileceği, 0-1. Bir sonraki kararda tam 1 olur.</summary>
        public double ProgressAt(double time)
        {
            if (LastBeat == long.MinValue) return 1;
            return Math.Max(0, Math.Min(1, (time - _lastDecision) / _clock.PeriodAt(LastBeat)));
        }

        /// <summary>
        /// Henüz konmamış her şey, bekleyen fare olayları da işlenmiş gibi. Kuralları etkilemez.
        /// </summary>
        public void GetPlanned(List<PlannedBuilding> result)
        {
            result.Clear();
            var strokes = new List<BeltStroke>();
            foreach (BeltStroke stroke in _strokes) strokes.Add(stroke.Clone());
            BeltStroke held = _held == null ? null : strokes[_strokes.IndexOf(_held)];
            foreach (InputEvent e in _queue)
            {
                switch (e.Kind)
                {
                    case EventKind.Press:
                        held = null;
                        if (e.Tool == TownTool.Mine && CanPlace(BuildingKind.Mine, e.Cell) == PlaceResult.Ok)
                            result.Add(new PlannedBuilding(BuildingKind.Mine, e.Cell, e.Direction, false));
                        if (e.Tool != TownTool.Belt) break;
                        BeltStroke.Node first = StartNode(e.Cell, e.Direction);
                        if (first == null) break;
                        strokes.Add(held = new BeltStroke(null, first));
                        break;
                    case EventKind.Drag:
                        if (held != null) Extend(held, e.Cell, strokes);
                        break;
                    case EventKind.Clear:
                        strokes.Clear();
                        held = null;
                        break;
                    default:
                        held = null;
                        break;
                }
            }
            foreach (BeltStroke stroke in strokes)
            {
                if (!stroke.IsDragged && stroke.Click != null) continue; // Yok sayılmış basış, sürüklenmedikçe konmaz
                foreach (BeltStroke.Node node in stroke.Nodes)
                    if (node.Building == 0)
                        result.Add(new PlannedBuilding(BuildingKind.Belt, node.Cell, node.Direction, stroke.IsDragged));
            }
        }

        // ---- Fare ----

        /// <param name="direction">Bandın yönü; tek tıkta geçerlidir, sürükleyince yol belirler.</param>
        public void Press(TownTool tool, Cell cell, Direction direction, double time) =>
            Enqueue(new InputEvent(EventKind.Press, time, tool, cell, direction));

        /// <summary>Sol tuş basılıyken imleç bu hücreye geldi. Aradaki hücreler doldurulur.</summary>
        public void DragTo(Cell cell, double time) =>
            Enqueue(new InputEvent(EventKind.Drag, time, default, cell, default));

        public void Release(double time) => Enqueue(new InputEvent(EventKind.Release, time, default, default, default));

        /// <summary>Odak kaybı ya da duraklatma: basılı tuş bırakılmış sayılır, sıradaki bantlar kalır.</summary>
        public void Interrupt(double time) => Enqueue(new InputEvent(EventKind.Interrupt, time, default, default, default));

        /// <summary>Sağ tık: sıradaki bütün bantlar da iptal.</summary>
        public void Clear(double time) => Enqueue(new InputEvent(EventKind.Clear, time, default, default, default));

        private void Enqueue(InputEvent e)
        {
            if (double.IsNaN(e.Time) || double.IsInfinity(e.Time)) throw new ArgumentOutOfRangeException(nameof(e));
            _queue.Enqueue(e);
        }

        // ---- Build aşaması ----

        private void OnBuild(BeatContext beat)
        {
            if (_judge == null || _judge.Window != beat.Window) _judge = new BeatJudge(_clock, beat.Window);
            LastBeat = beat.Beat;
            _lastDecision = beat.Time + beat.Window;
            _beatUsed = false;
            foreach (TownBuilding building in _buildings)
                if (!building.IsDone && beat.Beat >= building.DoneAt) building.IsDone = true;

            while (_queue.Count > 0 && beat.Includes(_queue.Peek().Time))
            {
                InputEvent e = _queue.Dequeue();
                switch (e.Kind)
                {
                    case EventKind.Press: OnPress(e); break;
                    case EventKind.Drag: OnDrag(e.Cell); break;
                    case EventKind.Release: EndHold(false); break;
                    case EventKind.Interrupt: EndHold(true); break;
                    default:
                        EndHold(true);
                        _strokes.Clear();
                        break;
                }
            }
            if (!_beatUsed) LayNext();
            _strokes.RemoveAll(s => s.IsReleased && s.NextToLay == null);
        }

        private void OnPress(InputEvent e)
        {
            EndHold(true); // Bırakma olayı kaybolduysa
            var click = new BuildClick(e.Tool, e.Cell, e.Direction, e.Time, _judge.Judge(e.Time));
            if (_log.Count == LogLimit) _log.RemoveAt(0);
            _log.Add(click);
            if (e.Tool == TownTool.Demolish)
            {
                if (!CanDemolish(e.Cell)) Refuse(click, PlaceResult.Occupied);
                else if (_beatUsed) Resolve(click, ClickClass.Ignored);
                else
                {
                    Demolish(BuildingAt(e.Cell));
                    Resolve(click, ClickClass.Demolished);
                }
                return;
            }

            BuildingKind kind = e.Tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt;
            PlaceResult result = CanPlace(kind, e.Cell);
            // Var olan bant ya da madenden sürükleme başlatılabilir; tek başına tıklanırsa bir şey yapmaz.
            bool anchor = kind == BuildingKind.Belt && CanDemolish(e.Cell);
            if (result != PlaceResult.Ok && !anchor)
            {
                Refuse(click, result);
                return;
            }

            bool onBeat = click.Judgement.IsOnBeat;
            ClickClass outcome = anchor ? ClickClass.Refused
                : _beatUsed ? ClickClass.Ignored : onBeat ? ClickClass.Correct : ClickClass.Wrong;
            click.Refusal = result;
            BeltStroke.Node first = kind == BuildingKind.Belt ? StartNode(e.Cell, e.Direction) : null;
            if (!anchor && !_beatUsed)
            {
                TownBuilding placed = Place(kind, e.Cell, e.Direction, onBeat);
                if (first != null) first.Building = placed.Id;
            }
            if (first == null)
            {
                Resolve(click, outcome);
                return;
            }
            _held = new BeltStroke(click, first) { ClassIfClick = outcome };
            _strokes.Add(_held);
        }

        private void OnDrag(Cell cell)
        {
            if (_held == null) return;
            bool wasDragged = _held.IsDragged;
            Extend(_held, cell, _strokes);
            if (!_held.IsDragged) return;
            foreach (BeltStroke.Node node in _held.Nodes)
                if (_byId.TryGetValue(node.Building, out TownBuilding laid) && laid.Kind == BuildingKind.Belt)
                    laid.Direction = node.Direction;
            if (wasDragged) return;
            // Bu basışla konan ilk bant da sürüklemenin parçasıdır; ötekiler gibi iskelesiz olur.
            bool placedByClick = _held.ClassIfClick == ClickClass.Correct || _held.ClassIfClick == ClickClass.Wrong;
            if (placedByClick && _byId.TryGetValue(_held.Nodes[0].Building, out TownBuilding first)) first.IsDone = true;
            if (placedByClick) Stats.DragBelts++;
            Resolve(_held.Click, ClickClass.Drag);
        }

        private void EndHold(bool interrupted)
        {
            if (_held == null) return;
            if (!_held.IsDragged) Resolve(_held.Click, interrupted ? ClickClass.Cancelled : _held.ClassIfClick);
            _held.IsReleased = true;
            _held = null;
        }

        private void LayNext()
        {
            for (int i = 0; i < _strokes.Count; i++)
            {
                BeltStroke stroke = _strokes[i];
                BeltStroke.Node node = stroke.NextToLay;
                if (node == null) continue;
                PlaceResult result = CanPlace(BuildingKind.Belt, node.Cell);
                if (result == PlaceResult.Ok)
                {
                    node.Building = Place(BuildingKind.Belt, node.Cell, node.Direction, true).Id;
                    Stats.DragBelts++;
                    return;
                }
                if (result == PlaceResult.Occupied && _world.BuildingAt(node.Cell) == 0) return; // Oyuncu geçsin
                if (stroke == _held) _held = null;
                _strokes.RemoveAt(i--);
            }
        }

        /// <summary>Bant yolunun ilk hücresi; buradan yol başlayamazsa null.</summary>
        private BeltStroke.Node StartNode(Cell cell, Direction direction)
        {
            TownBuilding building = BuildingAt(cell);
            if (building == null)
                return CanPlace(BuildingKind.Belt, cell) == PlaceResult.Ok ? new BeltStroke.Node(cell, direction, 0, true) : null;
            if (building.Kind == BuildingKind.Centre) return null;
            // Hattın ortasındaki bandın yönü bozulmaz; yalnız ucu boşta olan döner.
            bool deadEnd = building.Kind == BuildingKind.Belt && !Accepts(cell, cell.Neighbour(building.Direction));
            return new BeltStroke.Node(cell, building.Direction, building.Id, deadEnd);
        }

        private void Extend(BeltStroke stroke, Cell target, List<BeltStroke> strokes)
        {
            stroke.ExtendTo(target,
                cell => _world.Contains(cell) && !_world.IsObstacle(cell) && _world.BuildingAt(cell) == 0 && Waiting(cell) == null,
                (from, to) =>
                {
                    BeltStroke.Node waiting = Waiting(to);
                    return waiting != null ? !to.Neighbour(waiting.Direction).Equals(from) : Accepts(from, to);
                });

            BeltStroke.Node Waiting(Cell cell)
            {
                foreach (BeltStroke other in strokes)
                foreach (BeltStroke.Node node in other.Nodes)
                    if (node.Building == 0 && node.Cell.Equals(cell)) return node;
                return null;
            }
        }

        /// <summary>"from" hücresindeki bir bant "to" hücresine cevher verebilir mi (iskele bitmiş sayılır)?</summary>
        private bool Accepts(Cell from, Cell to)
        {
            TownBuilding building = BuildingAt(to);
            return building != null && (building.Kind == BuildingKind.Centre ||
                building.Kind == BuildingKind.Belt && !to.Neighbour(building.Direction).Equals(from));
        }

        private TownBuilding Place(BuildingKind kind, Cell cell, Direction direction, bool done)
        {
            int cost = CostOf(kind);
            int id = _world.TryBuild(cell, 1, 1, kind == BuildingKind.Belt);
            var building = new TownBuilding(id, kind, cell, direction, cost, done,
                done ? LastBeat : LastBeat + Settings.ScaffoldBeats);
            building.ReadyAt = building.DoneAt + Settings.MineBeats;
            Register(building);
            if (kind == BuildingKind.Mine) MineCount++;
            Gold -= cost;
            Ledger.Spent += cost;
            _beatUsed = true;
            return building;
        }

        private void Demolish(TownBuilding building)
        {
            _world.RemoveBuilding(building.Id);
            _byId.Remove(building.Id);
            _buildings.Remove(building);
            if (building.Kind == BuildingKind.Mine) MineCount--;
            if (building.Item != null) Ledger.Removed++;
            Gold += building.Paid;
            Ledger.Refunded += building.Paid;
            _beatUsed = true;
        }

        private void Register(TownBuilding building)
        {
            _buildings.Add(building);
            _byId.Add(building.Id, building);
        }

        private void Refuse(BuildClick click, PlaceResult reason)
        {
            click.Refusal = reason;
            Resolve(click, ClickClass.Refused);
        }

        private void Resolve(BuildClick click, ClickClass result)
        {
            click.Class = result;
            switch (result)
            {
                case ClickClass.Correct: Stats.Correct++; break;
                case ClickClass.Wrong: Stats.Wrong++; break;
                case ClickClass.Ignored: Stats.Ignored++; break;
                case ClickClass.Refused: Stats.Refused++; break;
                case ClickClass.Demolished: Stats.Demolished++; break;
            }
            ClickResolved?.Invoke(click);
        }

        // ---- Belt aşaması ----

        private void OnBelt(BeatContext beat)
        {
            _arrived.Clear();
            foreach (TownBuilding belt in _buildings) belt.Item?.Rest();
            for (int step = 1; step <= Settings.BeltCellsPerBeat; step++) _flow.Advance(_buildings, step, Deliver);
            foreach (TownBuilding mine in _buildings)
                if (mine.Kind == BuildingKind.Mine && mine.IsDone && beat.Beat >= mine.ReadyAt) TryMine(mine, beat.Beat);
        }

        private void Deliver(TownItem item)
        {
            _arrived.Add(item);
            Ledger.Delivered++;
            Gold++;
        }

        /// <summary>Çıkışı kapalı maden bekler, üretimi birikmez.</summary>
        private void TryMine(TownBuilding mine, long beat)
        {
            for (int d = 0; d < 4; d++)
            {
                TownBuilding belt = BuildingAt(mine.Cell.Neighbour((Direction)d));
                if (belt == null || belt.Kind != BuildingKind.Belt || !belt.IsDone || belt.Item != null ||
                    !Accepts(mine.Cell, belt.Cell)) continue;
                belt.Item = new TownItem(++_lastItem, mine.Cell, belt.Cell, Settings.BeltCellsPerBeat);
                Ledger.Mined++;
                mine.ReadyAt = beat + Settings.MineBeats;
                return;
            }
        }

        /// <summary>Kasabanın ve dünyanın özeti. Aynı girdi kaydının aynı sonucu verdiğini denetlemek içindir.</summary>
        public ulong StateHash()
        {
            unchecked
            {
                ulong hash = _world.StateHash();
                void Add(long value) => hash = (hash ^ (ulong)value) * 1099511628211;
                Add(LastBeat);
                Add(Gold);
                Add(_lastItem);
                foreach (int value in new[]
                         {
                             Ledger.Mined, Ledger.Delivered, Ledger.Removed, Ledger.Spent, Ledger.Refunded, Stats.Correct,
                             Stats.Wrong, Stats.Ignored, Stats.Refused, Stats.Demolished, Stats.DragBelts
                         }) Add(value);
                foreach (TownBuilding b in _buildings)
                {
                    Add(b.Id);
                    Add((int)b.Kind);
                    Add((int)b.Direction);
                    Add(b.IsDone ? 1 : 0);
                    Add(b.DoneAt);
                    Add(b.ReadyAt);
                    Add(b.LastSide);
                    Add(b.Item?.Id ?? 0);
                }
                foreach (BeltStroke stroke in _strokes)
                foreach (BeltStroke.Node node in stroke.Nodes)
                {
                    Add(node.Cell.X * 1000 + node.Cell.Y);
                    Add((int)node.Direction);
                    Add(node.Building);
                }
                return hash;
            }
        }
    }
}
