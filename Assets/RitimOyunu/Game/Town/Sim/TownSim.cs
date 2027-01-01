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
    /// altın yetmezse o yolun kalanı iptal olur. Bekleyen yol sağ tıkla, Yık tıkıyla ya da araç değişince de iptal olur.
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
        private bool _paving;     // Sürüklenerek sur örülüyor
        private Cell _heldAt;     // İmlecin son hücresi
        private int _lastItem;
        private long _tick;
        private long _cellsMoved; // Bantların başından beri ilerlediği hücre

        public TownSettings Settings { get; }
        public TownMap Map { get; }
        public BuildStats Stats { get; } = new BuildStats();
        public TownLedger Ledger { get; } = new TownLedger();
        public int Gold { get; private set; }
        public int Wood { get; private set; }
        public int Stone { get; private set; }
        /// <summary>Odunun da taşın da ayrı ayrı sınırı. Dolunca yatak bekler.</summary>
        public int Storage
        {
            get
            {
                int space = Settings.Buildings.BaseStorage;
                foreach (TownBuilding b in _buildings)
                    if (b.Kind == BuildingKind.Store) space += Settings.Buildings.StoreSpace[b.Level - 1];
                return space;
            }
        }
        /// <summary>Build aracının kuracağı tür.</summary>
        public BuildingKind Chosen { get; set; } = BuildingKind.Wall;
        public int MineCount { get; private set; }
        /// <summary>false: ana bina henüz bitmedi; hiçbir şey konamaz, yıkılamaz. Kasaba sahnesinde hep açıktır.</summary>
        public bool IsOpen { get; set; } = true;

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
            Register(new TownBuilding(centre, BuildingKind.Centre, map.CentreCorner, default, 0, size: TownSettings.CentreSize));
            foreach ((Cell corner, OreMine ore) in map.Mines)
            {
                int mine = world.TryBuild(corner, OreMine.Size, OreMine.Size);
                if (mine == 0) throw new ArgumentException("Madenin yeri dolu.", nameof(map));
                Register(new TownBuilding(mine, BuildingKind.Mine, corner, default, 0, ore, OreMine.Size));
            }
        }

        // ---- Sorular ----

        public TownBuilding BuildingAt(Cell cell) =>
            _byId.TryGetValue(_world.BuildingAt(cell), out TownBuilding building) ? building : null;

        public int CostOf(BuildingKind kind) => kind == BuildingKind.Belt
            ? Settings.BeltCost : Settings.MineCost + Settings.MineCostStep * MineCount;

        /// <summary>Şu an konabilir mi?</summary>
        public PlaceResult CanPlace(BuildingKind kind, Cell cell)
        {
            if (!IsOpen) return PlaceResult.NotOpen;
            if (Settings.Buildings.Find(kind) is BuildingSpec spec) return CanBuild(spec, cell);
            if (!_world.Contains(cell)) return PlaceResult.Outside;
            if (!_world.CanBuild(cell)) return PlaceResult.Occupied;
            if (kind != BuildingKind.Mine && kind != BuildingKind.Belt) throw new ArgumentOutOfRangeException(nameof(kind));
            if (kind == BuildingKind.Mine && !Map.IsOre(cell)) return PlaceResult.NotOre;
            return Gold >= CostOf(kind) ? PlaceResult.Ok : PlaceResult.NoGold;
        }

        public bool CanDemolish(Cell cell)
        {
            TownBuilding building = BuildingAt(cell);
            return building != null && building.Kind != BuildingKind.Centre && !building.IsBareDeposit;
        }

        /// <summary>Oyuncunun getirdiği altın.</summary>
        public void Deposit(int gold)
        {
            if (gold < 0) throw new ArgumentOutOfRangeException(nameof(gold));
            Gold += gold;
            Ledger.Deposited += gold;
        }

        /// <summary>Oyuncunun getirdiği odun ya da taş. Yer kalmadıysa sığmayanı geri verir.</summary>
        /// <param name="force">Sınıra bakmaz: hemen harcanacak malzeme ya da ana bina kurulurken taşınan depo.</param>
        /// <returns>Kabul edilen miktar.</returns>
        public int Deposit(Resource resource, int amount, bool force = false)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (resource == Resource.Gold)
            {
                Deposit(amount);
                return amount;
            }
            int now = StockOf(resource);
            if (!force) amount = Math.Min(amount, Math.Max(0, Storage - now));
            if (resource == Resource.Wood) Wood += amount;
            else Stone += amount;
            return amount;
        }

        public int StockOf(Resource resource) => resource == Resource.Gold ? Gold : resource == Resource.Wood ? Wood : Stone;

        public bool IsFull(Resource resource) => resource != Resource.Gold && StockOf(resource) >= Storage;

        /// <summary>Eşya yapımı ve güçlendirme gibi kasabanın dışındaki işler için. Yetmiyorsa hiçbir şey harcanmaz.</summary>
        public bool TrySpend(int gold, int wood, int stone)
        {
            if (gold < 0 || wood < 0 || stone < 0) throw new ArgumentOutOfRangeException();
            if (Gold < gold || Wood < wood || Stone < stone) return false;
            Gold -= gold;
            Ledger.Spent += gold;
            Wood -= wood;
            Stone -= stone;
            return true;
        }

        /// <summary>İmleç binanın ortasındayken en küçük hücresi. Çift kenarlıda imleç sol altta kalır.</summary>
        public static Cell CornerAt(Cell pointed, int size) => new Cell(pointed.X - (size - 1) / 2, pointed.Y - (size - 1) / 2);

        private PlaceResult CanBuild(BuildingSpec spec, Cell cell)
        {
            if (!_world.Contains(cell)) return PlaceResult.Outside;
            if (spec.Kind == BuildingKind.LumberCamp || spec.Kind == BuildingKind.Quarry)
            {
                PlaceResult wrong = spec.Kind == BuildingKind.LumberCamp ? PlaceResult.NotWood : PlaceResult.NotStone;
                TownBuilding under = BuildingAt(cell);
                if (under?.Ore == null || under.Ore.Resource == Resource.Wood != (spec.Kind == BuildingKind.LumberCamp)) return wrong;
                if (!under.IsBareDeposit) return PlaceResult.Occupied;
            }
            else
            {
                Cell corner = CornerAt(cell, spec.Size);
                if (!_world.Contains(corner) || !_world.Contains(new Cell(corner.X + spec.Size - 1, corner.Y + spec.Size - 1))) return PlaceResult.Outside;
                if (!_world.CanBuild(corner, spec.Size, spec.Size)) return PlaceResult.Occupied;
            }
            return Wood >= spec.Wood && Stone >= spec.Stone ? PlaceResult.Ok : PlaceResult.NoMaterial;
        }

        private void Construct(BuildingSpec spec, Cell cell)
        {
            TownBuilding building = BuildingAt(cell);
            if (building != null) building.Kind = spec.Kind; // Yatağın üstüne kurulur
            else
            {
                Cell corner = CornerAt(cell, spec.Size);
                int id = _world.TryBuild(corner, spec.Size, spec.Size, spec.Kind == BuildingKind.Gate);
                Register(building = new TownBuilding(id, spec.Kind, corner, default, 0, size: spec.Size));
            }
            building.PaidWood = spec.Wood;
            building.PaidStone = spec.Stone;
            building.Blows = building.MaxBlows = spec.Blows;
            building.ReadyAt = _tick;
            Wood -= spec.Wood;
            Stone -= spec.Stone;
            Stats.Placed++;
            Happened?.Invoke(new TownEvent(TownEventKind.Placed, TownTool.Build, cell, building: building));
        }

        /// <summary>Sürüklenen surda dolu hücre atlanır; malzeme bitince durur.</summary>
        private void Pave(Cell cell)
        {
            PlaceResult can = CanPlace(Chosen, cell);
            if (can == PlaceResult.Ok) Construct(Settings.Buildings.Find(Chosen), cell);
            else if (can == PlaceResult.NoMaterial)
            {
                _paving = false;
                Refuse(TownTool.Build, cell, can);
            }
        }

        // ---- Yükseltme, onarım, hasar ----

        /// <summary>Hasarın hepsini onarmanın odunu ve taşı; sağlamsa ikisi de 0.</summary>
        public (int wood, int stone) RepairCost(TownBuilding building)
        {
            double share = (1 - building.Health) * Settings.Buildings.RepairShare;
            return ((int)Math.Ceiling(building.PaidWood * share - 1e-9), (int)Math.Ceiling(building.PaidStone * share - 1e-9));
        }

        /// <summary>Sonraki seviyenin altını; yükseltilemiyorsa -1.</summary>
        public int UpgradeCost(TownBuilding building)
        {
            BuildingSpec spec = Settings.Buildings.Find(building.Kind);
            return spec == null || building.Level >= spec.MaxLevel ? -1 : spec.UpgradeGold[building.Level - 1];
        }

        private void Improve(TownBuilding building, Cell cell)
        {
            if (building == null || building.Kind == BuildingKind.Centre || building.IsBareDeposit || building.Kind == BuildingKind.Mine)
            {
                Refuse(TownTool.Upgrade, cell, PlaceResult.Occupied);
                return;
            }
            if (building.Blows < building.MaxBlows)
            {
                (int wood, int stone) = RepairCost(building);
                if (!TrySpend(0, wood, stone))
                {
                    Refuse(TownTool.Upgrade, cell, PlaceResult.NoMaterial);
                    return;
                }
                building.Blows = building.MaxBlows;
                Happened?.Invoke(new TownEvent(TownEventKind.Repaired, TownTool.Upgrade, cell, building: building));
                return;
            }
            int gold = UpgradeCost(building);
            if (gold < 0) Refuse(TownTool.Upgrade, cell, PlaceResult.MaxLevel);
            else if (!TrySpend(gold, 0, 0)) Refuse(TownTool.Upgrade, cell, PlaceResult.NoGold);
            else
            {
                building.Level++;
                building.Paid += gold;
                building.Blows = building.MaxBlows = Settings.Buildings.Find(building.Kind).Blows * building.Level;
                Happened?.Invoke(new TownEvent(TownEventKind.Upgraded, TownTool.Upgrade, cell, building: building));
            }
        }

        /// <summary>Canavarın darbesi. Ana bina ve çıplak yatak yıkılmaz.</summary>
        /// <returns>Bina vurulabiliyorsa true.</returns>
        public bool Strike(int id, int blows)
        {
            if (!_byId.TryGetValue(id, out TownBuilding building) || building.MaxBlows == 0 || blows <= 0) return false;
            building.Blows = Math.Max(0, building.Blows - blows);
            bool destroyed = building.Blows == 0;
            if (destroyed) TakeDown(building);
            Happened?.Invoke(new TownEvent(destroyed ? TownEventKind.Destroyed : TownEventKind.Damaged, TownTool.Demolish, building.Cell, building: building));
            return true;
        }

        // ---- Hat ----

        /// <summary>Yatağın yanındaki bir conveyor ana binaya kadar kesintisiz gidiyor mu?</summary>
        public bool IsConnected(TownBuilding deposit)
        {
            for (int i = 0; i < deposit.Size * deposit.Size * 4; i++)
            {
                var from = new Cell(deposit.Cell.X + i / 4 % deposit.Size, deposit.Cell.Y + i / 4 / deposit.Size);
                TownBuilding belt = BuildingAt(from.Neighbour((Direction)(i % 4)));
                if (belt != null && belt.Kind == BuildingKind.Belt && Accepts(from, belt.Cell) && ReachesCentre(belt)) return true;
            }
            return false;
        }

        private bool ReachesCentre(TownBuilding belt)
        {
            for (int i = 0; i < _buildings.Count; i++) // Halkada dönüp durmasın
            {
                Cell next = belt.Cell.Neighbour(belt.Direction);
                if (!Accepts(belt.Cell, next)) return false;
                belt = BuildingAt(next);
                if (belt.Kind == BuildingKind.Centre) return true;
            }
            return false;
        }

        public bool IsBelt(Cell cell) => BuildingAt(cell)?.Kind == BuildingKind.Belt;

        /// <summary>Banttaki cevheri biri alıp götürür: kasabaya ulaşmaz, altın olmaz. Bant boşsa false.</summary>
        public bool TryTake(Cell cell) => TryTake(cell, out _);

        /// <param name="taken">Alınan kaynak.</param>
        public bool TryTake(Cell cell, out Resource taken)
        {
            taken = default;
            TownBuilding belt = BuildingAt(cell);
            if (belt == null || belt.Kind != BuildingKind.Belt || belt.Item == null) return false;
            taken = belt.Item.Resource;
            belt.Item = null;
            Ledger.Removed++;
            return true;
        }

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

        /// <summary>
        /// Banttaki cevherler From ile Cell arasının neresinde çizilir. Karakter gibi bir tik geriden gelir: hücre sınırı
        /// iki tikin arasına düşse de o tikin sonucu bilinir, bu yüzden her hızda akış kesintisizdir. Sınır henüz
        /// geçilmediyse eksidir (en çok bir tiklik yol).
        /// </summary>
        /// <param name="blend">WorldClock.Blend; 1 verilirse simülasyonun şu anı.</param>
        public double BeltProgress(double blend) => (_tick - 1 + blend) * _cellsPerTick - _cellsMoved;

        /// <summary>Bu hücrede karakterin çekilmesini bekleyen bant var mı?</summary>
        public bool IsWaiting(Cell cell) => _waiting.Exists(n => n.Cell.Equals(cell));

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
            if (!IsOpen)
            {
                Refuse(tool, cell, PlaceResult.NotOpen);
                return;
            }
            TownBuilding there = BuildingAt(cell);
            if (tool == TownTool.Demolish)
            {
                BeltStroke.Node waiting = _waiting.Find(n => n.Cell.Equals(cell));
                if (CanDemolish(cell)) Demolish(there);
                else if (waiting != null)
                {
                    CancelWaiting(waiting.Stroke);
                    Happened?.Invoke(new TownEvent(TownEventKind.Cancelled, tool, cell));
                }
                else Refuse(tool, cell, PlaceResult.Occupied);
                return;
            }
            if (tool == TownTool.Upgrade)
            {
                Improve(there, cell);
                return;
            }
            if (tool == TownTool.Build)
            {
                _paving = Chosen == BuildingKind.Wall;
                PlaceResult can = CanPlace(Chosen, cell);
                if (can == PlaceResult.Ok) Construct(Settings.Buildings.Find(Chosen), cell);
                else Refuse(tool, cell, can);
                return;
            }
            if (tool == TownTool.Belt && there?.Ore != null)
            {
                _held = new BeltStroke(new BeltStroke.Node(there, cell));
                return;
            }
            if (tool == TownTool.Belt && there != null && (there.Kind == BuildingKind.Belt || there.Kind == BuildingKind.Mine))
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
            for (int x = 0, y = 0; (_held != null || _paving) && (x < dx || y < dy);)
            {
                bool sidewaysNext = (2 * x + 1) * dy < (2 * y + 1) * dx; // Çizgiye en yakın kalan adım
                if (sidewaysNext) x++;
                else y++;
                _heldAt = _heldAt.Neighbour(sidewaysNext ? sideways : upright);
                if (_paving) Pave(_heldAt);
                else ExtendHeld(_heldAt);
            }
        }

        private void ExtendHeld(Cell cell)
        {
            // Yol madenin içinden başladıysa, imlecin madenden çıktığı hücreden sürer.
            TownBuilding under = BuildingAt(cell);
            if (under?.Ore != null && !_held.IsDragged && _held.Last.Building == under.Id)
            {
                _held = new BeltStroke(new BeltStroke.Node(under, cell));
                return;
            }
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
            // Yeni yol, eskisinin bekleyen hücresini devralır
            foreach (BeltStroke.Node node in _held.Nodes) _waiting.RemoveAll(w => w.Cell.Equals(node.Cell));
            LayHeld();
        }

        public void Release()
        {
            BeltStroke stroke = _held;
            EndHold();
            if (stroke == null || stroke.IsDragged || !stroke.Last.Existing || BuildingAt(stroke.Last.Cell)?.Ore != null) return;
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
            _paving = false;
            if (_held == null) return;
            for (int i = 0; i < _held.Nodes.Count; i++)
            {
                BeltStroke.Node node = _held.Nodes[i];
                if (node.Building != 0) continue;
                node.Stroke = _held;
                node.Feeder = i > 0 && _held.Nodes[i - 1].Existing ? _held.Nodes[i - 1] : null;
                _waiting.Add(node);
            }
            _held = null;
        }

        /// <summary>Yolda konabilecek her bandı koyar, sonra yoldaki bantları çevirir.</summary>
        private void LayHeld()
        {
            BeltStroke stroke = _held;
            BeltStroke.Node unpaid = null;
            foreach (BeltStroke.Node node in stroke.Nodes)
            {
                if (node.Building != 0) continue;
                PlaceResult result = CanPlace(BuildingKind.Belt, node.Cell);
                if (result == PlaceResult.Ok) node.Building = Place(BuildingKind.Belt, node.Cell, node.Direction).Id;
                else if (result == PlaceResult.NoGold)
                {
                    unpaid = node;
                    break;
                }
            }
            for (int i = 0; i < stroke.Nodes.Count; i++)
            {
                BeltStroke.Node node = stroke.Nodes[i];
                bool leadsNowhere = i + 1 < stroke.Nodes.Count && stroke.Nodes[i + 1].Building == 0;
                SetDirection(node.Building, node.Existing && leadsNowhere ? node.Original : node.Direction);
            }
            if (unpaid == null) return;
            _held = null;
            Refuse(TownTool.Belt, unpaid.Cell, PlaceResult.NoGold);
        }

        private void LayWaiting()
        {
            foreach (BeltStroke.Node node in _waiting.ToArray())
            {
                if (!_waiting.Contains(node)) continue; // Yolu bu tikte iptal oldu
                PlaceResult result = CanPlace(BuildingKind.Belt, node.Cell);
                if (result == PlaceResult.Occupied && _world.BuildingAt(node.Cell) == 0) continue; // Karakter hâlâ orada
                _waiting.Remove(node);
                if (result == PlaceResult.Ok)
                {
                    Place(BuildingKind.Belt, node.Cell, node.Direction);
                    // Oyuncu bu arada bandı kendisi çevirdiyse ona dokunulmaz.
                    if (node.Feeder != null && _byId.TryGetValue(node.Feeder.Building, out TownBuilding feeder) &&
                        feeder.Direction == node.Feeder.Original) SetDirection(feeder.Id, node.Feeder.Direction);
                }
                else if (result == PlaceResult.NoGold)
                {
                    CancelWaiting(node.Stroke);
                    Refuse(TownTool.Belt, node.Cell, result);
                }
            }
        }

        private void CancelWaiting(BeltStroke stroke) => _waiting.RemoveAll(n => n.Stroke == stroke);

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
            if (kind == BuildingKind.Belt) building.Blows = building.MaxBlows = Settings.Buildings.BeltBlows;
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
            double share = building.Health; // Kırılan payı geri gelmez
            int gold = (int)(building.Paid * share + 1e-9);
            Gold += gold;
            Ledger.Refunded += gold;
            Wood += (int)(building.PaidWood * share + 1e-9);
            Stone += (int)(building.PaidStone * share + 1e-9);
            Stats.Demolished++;
            TakeDown(building);
            Happened?.Invoke(new TownEvent(TownEventKind.Demolished, TownTool.Demolish, building.Cell, building: building));
        }

        /// <summary>Yatağın üstündeki bina kalkınca yatak yerinde kalır.</summary>
        private void TakeDown(TownBuilding building)
        {
            if (building.Ore != null)
            {
                building.Kind = BuildingKind.Mine;
                building.Level = 1;
                building.Blows = building.MaxBlows = building.Paid = building.PaidWood = building.PaidStone = 0;
                return;
            }
            _world.RemoveBuilding(building.Id);
            _byId.Remove(building.Id);
            _buildings.Remove(building);
            if (building.Kind == BuildingKind.Mine) MineCount--;
            if (building.Item != null) Ledger.Removed++;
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
            if (_held != null && _held.Nodes.Exists(n => n.Building == 0)) LayHeld();
            if (_waiting.Count > 0) LayWaiting();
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
                if ((mine.Ore == null ? mine.Kind == BuildingKind.Mine : !mine.IsBareDeposit) && _tick >= mine.ReadyAt) TryMine(mine);
        }

        private void Deliver(TownItem item)
        {
            _arrived.Add(item);
            Ledger.Delivered++;
            if (item.Resource == Resource.Wood) Wood++;
            else if (item.Resource == Resource.Stone) Stone++;
            else
            {
                Gold++;
                Ledger.DeliveredGold++;
            }
        }

        /// <summary>
        /// Çıkışı kapalı maden bekler, üretimi birikmez. Haritadaki yatak ancak conveyor'ı ana binaya kadar ulaşınca çalışır.
        /// </summary>
        private void TryMine(TownBuilding mine)
        {
            if (mine.Ore != null && (mine.Ore.Left == 0 || IsFull(mine.Ore.Resource))) return;
            int size = mine.Size;
            long ticks = mine.Ore == null ? _mineTicks : (long)Math.Round(Settings.Buildings.WorkSeconds[mine.Level - 1] * WorldClock.TicksPerSecond);
            for (int i = 0; i < size * size * 4; i++)
            {
                var from = new Cell(mine.Cell.X + i / 4 % size, mine.Cell.Y + i / 4 / size);
                TownBuilding belt = BuildingAt(from.Neighbour((Direction)(i % 4)));
                if (belt == null || belt.Kind != BuildingKind.Belt || belt.Item != null || !Accepts(from, belt.Cell)) continue;
                if (mine.Ore != null && !ReachesCentre(belt)) continue;
                belt.Item = new TownItem(++_lastItem, from, belt.Cell, mine.Ore?.Resource ?? Resource.Gold);
                Ledger.Mined++;
                if (mine.Ore != null && --mine.Ore.Left == 0) Happened?.Invoke(new TownEvent(TownEventKind.MineEmptied, TownTool.Mine, mine.Cell, building: mine));
                // Yalnız bant adımını beklediyse süre kaymaz; çıkışı kapalı kaldıysa yeniden sayar.
                bool onTime = (_tick - mine.ReadyAt) * _cellsPerTick < 1 - 1e-9;
                mine.ReadyAt = (onTime ? mine.ReadyAt : _tick) + ticks;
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
                    Add(node.Feeder?.Building ?? 0);
                }
                foreach (long value in new[]
                         {
                             _tick, _cellsMoved, Gold, Wood, Stone, _lastItem, Ledger.Mined, Ledger.Delivered, Ledger.Removed, Ledger.Spent,
                             Ledger.Refunded, Ledger.Deposited, Stats.Placed, Stats.Refused, Stats.Demolished, Stats.Rotated
                         }) Add(value);
                foreach (TownBuilding b in _buildings)
                {
                    Add(b.Id);
                    Add((int)b.Kind);
                    Add((int)b.Direction);
                    Add(b.ReadyAt);
                    Add(b.Ore?.Left ?? -1);
                    Add(b.Level);
                    Add(b.Blows);
                    Add(b.LastSide);
                    if (b.Item == null) continue;
                    Add(b.Item.Id);
                    AddCell(b.Item.From);
                }
                foreach (BeltStroke.Node node in _waiting) AddNode(node);
                Add(_held == null ? _paving ? 3 : 0 : _held.IsDragged ? 2 : 1);
                if (_held != null) _held.Nodes.ForEach(AddNode);
                return hash;
            }
        }
    }
}
