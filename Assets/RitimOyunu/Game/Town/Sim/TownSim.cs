using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Kasabanın kuralları: fareyle inşa, maden, bant, altın. Unity'ye ve kare hızına bağlı değildir.
    ///
    /// Fare işleri hemen uygulanır; konan bina anında hazırdır. Bantlar ve madenler dünya saatinin tikleriyle işler.
    /// Doluluk World'den sorulur; burada ayrıca tutulmaz.
    ///
    /// Sürüklenen yoldaki her hücreye bant hemen konur. Karakterin durduğu hücre beklenir, o çekilince tamamlanır;
    /// altın yetmezse o yolun kalanı iptal olur.
    ///
    /// Konmuş bant ücretsiz çevrilir: üstüne kısa tık, tekerlek ya da üstünden sürükleme. Üstündeki cevher kaybolmaz,
    /// yeni yöne gider.
    ///
    /// Bütün bantlar birlikte ilerler: cevher her BeltSpeed'de bir hücre geçer ve arada BeltProgress ile kesintisiz kayar.
    /// </summary>
    public sealed class TownSim
    {
        private readonly World _world;
        private readonly BeltFlow _flow;
        private readonly List<TownBuilding> _buildings = new List<TownBuilding>(); // Konma sırasıyla
        private readonly Dictionary<int, TownBuilding> _byId = new Dictionary<int, TownBuilding>();
        private readonly List<BeltStroke.Node> _waiting = new List<BeltStroke.Node>(); // Bitmiş yollardan kalanlar
        private readonly List<TownItem> _arrived = new List<TownItem>();
        private readonly double _cellsPerTick;
        private readonly long _mineTicks;
        private BeltStroke _held; // Sol tuş hâlâ basılı
        private Cell _heldAt;     // İmlecin son hücresi
        private int _lastItem;
        private long _tick;
        private long _cellsMoved; // Bantların başından beri ilerlediği hücre

        public TownSettings Settings { get; }
        public TownMap Map { get; }
        public BuildStats Stats { get; } = new BuildStats();
        public TownLedger Ledger { get; } = new TownLedger();
        public int Gold { get; private set; }
        public int MineCount { get; private set; }

        public IReadOnlyList<TownBuilding> Buildings => _buildings;
        /// <summary>Şu an merkeze girmekte olan cevherler; görsel onları içeri kadar götürür.</summary>
        public IReadOnlyList<TownItem> Arrived => _arrived;

        public event Action<TownEvent> Happened;

        public TownSim(World world, TownMap map, TownSettings settings)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Gold = settings.StartGold;
            _cellsPerTick = settings.BeltSpeed / WorldClock.TicksPerSecond;
            _mineTicks = (long)Math.Round(settings.MineSeconds * WorldClock.TicksPerSecond);
            _flow = new BeltFlow(BuildingAt);

            int centre = world.TryBuild(map.CentreCorner, TownSettings.CentreSize, TownSettings.CentreSize);
            if (centre == 0) throw new ArgumentException("Merkezin yeri dolu.", nameof(map));
            Register(new TownBuilding(centre, BuildingKind.Centre, map.CentreCorner, default, 0));
        }

        // ---- Sorular ----

        public TownBuilding BuildingAt(Cell cell) =>
            _byId.TryGetValue(_world.BuildingAt(cell), out TownBuilding building) ? building : null;

        public int CostOf(BuildingKind kind) => kind == BuildingKind.Belt
            ? Settings.BeltCost : Settings.MineCost + Settings.MineCostStep * MineCount;

        /// <summary>Şu an konabilir mi?</summary>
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

        public bool IsBelt(Cell cell) => BuildingAt(cell)?.Kind == BuildingKind.Belt;

        /// <summary>Bu hücreden bu yöne akan bandın cevheri bir yere girebilir mi? Giremiyorsa hattın ucu açıktadır.</summary>
        public bool HasOutlet(Cell cell, Direction direction) => Accepts(cell, cell.Neighbour(direction));

        /// <summary>
        /// Tek tıkla konacak bandın yönü. Sıra: yandaki merkeze; bu hücreye akan bandın yönünde sürdür; cevherini
        /// alacak yandaki banda katıl; verilen yön.
        /// </summary>
        public Direction SuggestDirection(Cell cell, Direction otherwise)
        {
            for (int d = 0; d < 4; d++)
                if (BuildingAt(cell.Neighbour((Direction)d))?.Kind == BuildingKind.Centre) return (Direction)d;
            for (int d = 0; d < 4; d++)
            {
                TownBuilding feeder = BuildingAt(cell.Neighbour((Direction)d));
                if (feeder == null || feeder.Kind != BuildingKind.Belt ||
                    !feeder.Cell.Neighbour(feeder.Direction).Equals(cell)) continue;
                TownBuilding ahead = BuildingAt(cell.Neighbour(feeder.Direction));
                if (ahead == null || Accepts(cell, ahead.Cell)) return feeder.Direction; // Önü kapalıysa sürdürülemez
            }
            for (int d = 0; d < 4; d++)
                if (Accepts(cell, cell.Neighbour((Direction)d))) return (Direction)d;
            return otherwise;
        }

        /// <summary>Banttaki cevherler From ile Cell arasının neresinde, 0-1.</summary>
        /// <param name="blend">WorldClock.Blend</param>
        public double BeltProgress(double blend) =>
            Math.Max(0, Math.Min(1, (_tick + blend) * _cellsPerTick - _cellsMoved));

        /// <summary>Sürüklenmiş ama karakter yüzünden henüz konamamış bantlar.</summary>
        public void GetPlanned(List<PlannedBelt> result)
        {
            result.Clear();
            foreach (BeltStroke.Node node in _waiting) result.Add(new PlannedBelt(node.Cell, node.Direction));
            if (_held == null) return;
            foreach (BeltStroke.Node node in _held.Nodes)
                if (node.Building == 0) result.Add(new PlannedBelt(node.Cell, node.Direction));
        }

        // ---- Fare ----

        /// <param name="direction">Bandın yönü; tek tıkta geçerlidir, sürükleyince yol belirler.</param>
        public void Press(TownTool tool, Cell cell, Direction direction)
        {
            EndHold(); // Bırakma olayı kaybolduysa
            _heldAt = cell;
            TownBuilding there = BuildingAt(cell);
            if (tool == TownTool.Demolish)
            {
                if (CanDemolish(cell)) Demolish(there);
                else Refuse(tool, cell, PlaceResult.Occupied);
                return;
            }
            if (tool == TownTool.Belt && CanDemolish(cell))
            {
                // Var olan bant ya da madenden yol başlar; sürüklenmeden bırakılırsa bant döner.
                _held = new BeltStroke(new BeltStroke.Node(there));
                return;
            }

            BuildingKind kind = tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt;
            PlaceResult result = CanPlace(kind, cell);
            if (result != PlaceResult.Ok)
            {
                Refuse(tool, cell, result);
                return;
            }
            TownBuilding placed = Place(kind, cell, direction);
            if (kind == BuildingKind.Belt)
                _held = new BeltStroke(new BeltStroke.Node(cell, direction) { Building = placed.Id });
        }

        /// <summary>
        /// Sol tuş basılıyken imleç bu hücreye geldi. Fare bir karede birçok hücre geçmiş olabilir: iki konum arasındaki
        /// düz çizginin üstündeki hücrelerden sırayla geçilir, hiçbiri atlanmaz.
        /// </summary>
        public void DragTo(Cell cell)
        {
            int dx = Math.Abs(cell.X - _heldAt.X), dy = Math.Abs(cell.Y - _heldAt.Y);
            Direction sideways = cell.X > _heldAt.X ? Direction.Right : Direction.Left;
            Direction upright = cell.Y > _heldAt.Y ? Direction.Up : Direction.Down;
            for (int x = 0, y = 0; _held != null && (x < dx || y < dy);)
            {
                bool sidewaysNext = (2 * x + 1) * dy < (2 * y + 1) * dx; // Çizgiye en yakın kalan adım
                if (sidewaysNext) x++;
                else y++;
                _heldAt = _heldAt.Neighbour(sidewaysNext ? sideways : upright);
                ExtendHeld(_heldAt);
            }
        }

        private void ExtendHeld(Cell cell)
        {
            // Merkeze bağlanmış yol, imleç merkezin içinde gezinirken duvar boyunca uzamasın.
            TownBuilding goal = BuildingAt(cell);
            if (goal != null && goal.Kind == BuildingKind.Centre &&
                BuildingAt(_held.Last.Cell.Neighbour(_held.Last.Direction)) == goal) return;

            _held.ExtendTo(cell,
                c => !_world.IsObstacle(c) && _world.BuildingAt(c) == 0, Accepts,
                c => IsBelt(c) ? new BeltStroke.Node(BuildingAt(c)) : null);
            if (!_held.IsDragged) return;
            foreach (BeltStroke.Node node in _held.Dropped) SetDirection(node.Building, node.Original);
            _held.Dropped.Clear();
            foreach (BeltStroke.Node node in _held.Nodes)
            {
                SetDirection(node.Building, node.Direction);
                _waiting.RemoveAll(w => w.Cell.Equals(node.Cell)); // Yeni yol, eskisinin bekleyen hücresini devralır
            }
            LayHeld();
        }

        public void Release()
        {
            BeltStroke stroke = _held;
            EndHold();
            if (stroke == null || stroke.IsDragged || !stroke.Last.Existing) return;
            if (!Rotate(stroke.Last.Cell, 1)) Refuse(TownTool.Belt, stroke.Last.Cell, PlaceResult.Occupied);
        }

        /// <summary>Odak kaybı ya da duraklatma: basılı tuş bırakılmış sayılır ama bandı çevirmez.</summary>
        public void Interrupt() => EndHold();

        /// <summary>Sağ tık: bekleyen bantlar da iptal.</summary>
        public void Clear()
        {
            EndHold();
            _waiting.Clear();
        }

        /// <summary>Bu hücredeki konmuş bandı çevirir; bant yoksa false.</summary>
        /// <param name="quarterTurns">Artı: saat yönü.</param>
        public bool Rotate(Cell cell, int quarterTurns)
        {
            if (!IsBelt(cell)) return false;
            TownBuilding belt = BuildingAt(cell);
            belt.Direction = (Direction)((((int)belt.Direction + quarterTurns) % 4 + 4) % 4);
            Stats.Rotated++;
            Happened?.Invoke(new TownEvent(TownEventKind.Rotated, TownTool.Belt, cell));
            return true;
        }

        private void EndHold()
        {
            if (_held == null) return;
            foreach (BeltStroke.Node node in _held.Nodes)
                if (node.Building == 0) _waiting.Add(node);
            _held = null;
        }

        private void LayHeld()
        {
            if (_held == null) return;
            foreach (BeltStroke.Node node in _held.Nodes)
            {
                if (node.Building != 0) continue;
                PlaceResult result = CanPlace(BuildingKind.Belt, node.Cell);
                if (result == PlaceResult.Ok) node.Building = Place(BuildingKind.Belt, node.Cell, node.Direction).Id;
                else if (result == PlaceResult.NoGold)
                {
                    _held = null;
                    Refuse(TownTool.Belt, node.Cell, result);
                    return;
                }
            }
        }

        private void LayWaiting()
        {
            for (int i = 0; i < _waiting.Count; i++)
            {
                BeltStroke.Node node = _waiting[i];
                PlaceResult result = CanPlace(BuildingKind.Belt, node.Cell);
                if (result == PlaceResult.Occupied && _world.BuildingAt(node.Cell) == 0) continue; // Karakter hâlâ orada
                _waiting.RemoveAt(i--);
                if (result == PlaceResult.Ok) Place(BuildingKind.Belt, node.Cell, node.Direction);
            }
        }

        private void SetDirection(int id, Direction direction)
        {
            if (_byId.TryGetValue(id, out TownBuilding belt) && belt.Kind == BuildingKind.Belt) belt.Direction = direction;
        }

        /// <summary>"from" hücresindeki bir bant "to" hücresine cevher verebilir mi?</summary>
        private bool Accepts(Cell from, Cell to)
        {
            TownBuilding building = BuildingAt(to);
            return building != null && (building.Kind == BuildingKind.Centre ||
                building.Kind == BuildingKind.Belt && !to.Neighbour(building.Direction).Equals(from));
        }

        private TownBuilding Place(BuildingKind kind, Cell cell, Direction direction)
        {
            int cost = CostOf(kind);
            int id = _world.TryBuild(cell, 1, 1, kind == BuildingKind.Belt);
            var building = new TownBuilding(id, kind, cell, direction, cost) { ReadyAt = _tick + _mineTicks };
            Register(building);
            if (kind == BuildingKind.Mine) MineCount++;
            Gold -= cost;
            Ledger.Spent += cost;
            Stats.Placed++;
            Happened?.Invoke(new TownEvent(TownEventKind.Placed, kind == BuildingKind.Mine ? TownTool.Mine : TownTool.Belt, cell));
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
            Stats.Demolished++;
            Happened?.Invoke(new TownEvent(TownEventKind.Demolished, TownTool.Demolish, building.Cell));
        }

        private void Register(TownBuilding building)
        {
            _buildings.Add(building);
            _byId.Add(building.Id, building);
        }

        private void Refuse(TownTool tool, Cell cell, PlaceResult reason)
        {
            Stats.Refused++;
            Happened?.Invoke(new TownEvent(TownEventKind.Refused, tool, cell, reason));
        }

        // ---- Dünya saati ----

        /// <summary>Dünya saatinin bir tiki.</summary>
        public void Tick()
        {
            _tick++;
            LayHeld();
            LayWaiting();
            long due = (long)Math.Floor(_tick * _cellsPerTick + 1e-9);
            for (; _cellsMoved < due; _cellsMoved++) MoveOneCell();
        }

        private void MoveOneCell()
        {
            _arrived.Clear();
            foreach (TownBuilding belt in _buildings) belt.Item?.Rest();
            _flow.Advance(_buildings, Deliver);
            // Maden de bandın adımında çıkarır; böylece yük hep eşit aralıklıdır.
            foreach (TownBuilding mine in _buildings)
                if (mine.Kind == BuildingKind.Mine && _tick >= mine.ReadyAt) TryMine(mine);
        }

        private void Deliver(TownItem item)
        {
            _arrived.Add(item);
            Ledger.Delivered++;
            Gold++;
        }

        /// <summary>Çıkışı kapalı maden bekler, üretimi birikmez.</summary>
        private void TryMine(TownBuilding mine)
        {
            for (int d = 0; d < 4; d++)
            {
                TownBuilding belt = BuildingAt(mine.Cell.Neighbour((Direction)d));
                if (belt == null || belt.Kind != BuildingKind.Belt || belt.Item != null || !Accepts(mine.Cell, belt.Cell)) continue;
                belt.Item = new TownItem(++_lastItem, mine.Cell, belt.Cell);
                Ledger.Mined++;
                // Yalnız bant adımını beklediyse süre kaymaz; çıkışı kapalı kaldıysa yeniden sayar.
                bool onTime = (_tick - mine.ReadyAt) * _cellsPerTick < 1 - 1e-9;
                mine.ReadyAt = (onTime ? mine.ReadyAt : _tick) + _mineTicks;
                return;
            }
        }

        /// <summary>Kasabanın ve dünyanın özeti. Aynı girdilerin aynı sonucu verdiğini denetlemek içindir.</summary>
        public ulong StateHash()
        {
            unchecked
            {
                ulong hash = _world.StateHash();
                void Add(long value) => hash = (hash ^ (ulong)value) * 1099511628211;
                void AddCell(Cell cell) => Add(cell.X * 1000 + cell.Y);
                void AddNode(BeltStroke.Node node)
                {
                    AddCell(node.Cell);
                    Add((int)node.Direction);
                    Add(node.Building);
                }
                foreach (long value in new[]
                         {
                             _tick, _cellsMoved, Gold, _lastItem, Ledger.Mined, Ledger.Delivered, Ledger.Removed, Ledger.Spent,
                             Ledger.Refunded, Stats.Placed, Stats.Refused, Stats.Demolished, Stats.Rotated
                         }) Add(value);
                foreach (TownBuilding b in _buildings)
                {
                    Add(b.Id);
                    Add((int)b.Kind);
                    Add((int)b.Direction);
                    Add(b.ReadyAt);
                    Add(b.LastSide);
                    if (b.Item == null) continue;
                    Add(b.Item.Id);
                    AddCell(b.Item.From);
                }
                foreach (BeltStroke.Node node in _waiting) AddNode(node);
                Add(_held == null ? 0 : _held.IsDragged ? 2 : 1);
                if (_held != null) _held.Nodes.ForEach(AddNode);
                return hash;
            }
        }
    }
}
