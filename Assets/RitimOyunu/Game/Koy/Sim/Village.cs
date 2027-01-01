using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Base'in bedelleri buradan ödenir: çanta ve depo birlikte.</summary>
    public interface IBaseStore
    {
        /// <summary>Hepsi yetiyorsa harcar; yetmiyorsa hiçbirine dokunmaz.</summary>
        bool TrySpend(int wood, int stone, int gold);
        void ReturnWood(int wood);
    }

    public enum BaseResult { Ok, NotOpen, MaxLevel, Busy, NoResources, Occupied }

    /// <summary>
    /// Kurulmuş bir köy. Kurallar ve doluluk kasabanınkidir (TownSim, World); burada yalnız ana binanın inşaatı, haritadaki
    /// yeri ve haritada gezen karakterle ilişkisi vardır. Konumlar harita birimindedir.
    /// </summary>
    public sealed class Village
    {
        private readonly Func<Cell, bool> _isSolid, _isSolidToFriend;
        private readonly BaseSettings _settings;
        private readonly int _visitor;
        private readonly List<Cell> _touched = new List<Cell>(), _held = new List<Cell>();

        public VillageGrid Grid { get; }
        public World World { get; }
        public TownSim Town { get; }
        public MainBuilding Main { get; }
        public Walls Walls { get; }
        /// <summary>Kasabanın kuleleri. Haritadaki oyunda kurulmaz, base'i boss'u savunur; yalnız testler kullanır.</summary>
        public Towers Towers { get; }
        /// <summary>Kulelerin görebileceği canavarlar. Haritanın kuralları her tik söyler.</summary>
        public IReadOnlyList<TowerTarget> Threats { get; set; } = Array.Empty<TowerTarget>();
        /// <summary>Çevresini yaratık sürüsü sardı: tezgâh durur, inşaat sürer. Haritanın kuralları her tik söyler.</summary>
        public bool IsBesieged { get; set; }
        /// <summary>Köyün sahibinin inşa hızı (pasif ağaçtaki craft hızı). Haritanın kuralları söyler.</summary>
        public double BuildSpeed { get; set; } = 1;

        internal Village(VillageGrid grid, TownMap map, TownSettings town, BaseSettings settings)
        {
            Grid = grid;
            World = new World(map.Grid);
            Town = new TownSim(World, map, town) { IsOpen = false }; // Ana bina bitince açılır
            _settings = settings;
            Main = new MainBuilding(settings);
            Walls = new Walls(World, settings);
            _visitor = World.AddVisitor();
            // Yalnız binalar: haritanın ağaç ve kayalarına çarpmak haritanın işidir
            _isSolid = cell =>
            {
                TownBuilding building = Town.BuildingAt(cell);
                return building != null ? building.Kind != BuildingKind.Belt && !building.IsBareDeposit : Walls.At(cell) != null; // Çıplak yatağa harita çarptırır
            };
            _isSolidToFriend = cell => _isSolid(cell) && Town.BuildingAt(cell)?.Kind != BuildingKind.Gate && !(Walls.At(cell)?.IsGate ?? false);
            Towers = new Towers(this);
        }

        internal void Tick()
        {
            if (Main.Tick(BuildSpeed)) Walls.SetLevel(Main.Level);
            Walls.Tick();
            Town.IsOpen = Main.IsDone;
            if (!IsBesieged) Town.Tick();
            Towers.Step(Threats);
        }

        // ---- Online, misafir tarafı: köy burada işlemez, oda sahibininki gösterilir ----

        public void Mirror(bool done, int level, bool working, double progress, double health, bool besieged, IReadOnlyList<(int X, int Y, bool IsGate, float Health)> walls)
        {
            Main.Mirror(done, level, working, progress, health);
            Walls.Mirror(Main.Level, walls);
            IsBesieged = besieged;
        }

        // ---- Base ----

        /// <summary>Sıradaki seviye; en üstteyse null.</summary>
        public BaseLevel NextLevel => Main.Level < Main.MaxLevel ? _settings.Levels[Main.Level + 1] : null;

        /// <summary>Base'i paylaşan grubun oyuncu sayısı; bedeli ve depoyu büyütür. Haritanın kuralları söyler.</summary>
        public int Players { get; set; } = 1;
        public int StashSlots => _settings.SlotsOf(Main.Level, Players);
        public BaseCost NextCost => NextLevel == null ? default : _settings.CostOf(Main.Level + 1, Players);
        /// <summary>Yükseltmelere bugüne kadar harcanan.</summary>
        public BaseCost Spent { get; private set; }

        /// <summary>Bedeli ödeyip yükseltmeyi başlatır: tezgâh, sur, depo ve boss birlikte yükselir.</summary>
        public BaseResult TryUpgrade(IBaseStore store)
        {
            if (!Main.IsDone) return BaseResult.NotOpen;
            if (NextLevel == null) return BaseResult.MaxLevel;
            if (Main.IsUpgrading) return BaseResult.Busy;
            BaseCost cost = NextCost;
            if (!store.TrySpend(cost.Wood, cost.Stone, cost.Gold)) return BaseResult.NoResources;
            Spent = new BaseCost { Wood = Spent.Wood + cost.Wood, Stone = Spent.Stone + cost.Stone, Gold = Spent.Gold + cost.Gold };
            Main.StartUpgrade();
            return BaseResult.Ok;
        }

        public BaseResult TryBuildWall(Cell cell, bool gate, IBaseStore store)
        {
            if (!Main.IsDone) return BaseResult.NotOpen;
            if (!Walls.CanBuild(cell, gate)) return BaseResult.Occupied;
            if (!store.TrySpend(Walls.CostOf(cell), 0, 0)) return BaseResult.NoResources;
            Walls.Build(cell, gate);
            return BaseResult.Ok;
        }

        public bool DemolishWall(Cell cell, IBaseStore store)
        {
            if (Walls.At(cell) == null) return false;
            store.ReturnWood(Walls.Demolish(cell));
            return true;
        }

        /// <returns>Ana bina bu darbeyle yıkıldıysa true; köyü haritadan VillageWorld.Lose kaldırır.</returns>
        public bool HurtMain(double damage)
        {
            if (Main.Body.IsBroken) return false;
            Main.Body.Hurt(damage);
            return Main.Body.IsBroken;
        }

        /// <summary>Karakter burada: gövdesinin değdiği hücrelere bina konamaz. Uzaktaysa hiçbir hücreyi tutmaz.</summary>
        public void SetVisitor(double x, double y, double radius)
        {
            GridPoint point = Grid.ToGrid(x, y);
            CellBody.GetTouched(point.X, point.Y, radius / Grid.CellSize, _touched);
            _touched.RemoveAll(cell => !World.CanWalk(_visitor, cell));
            if (Same(_touched, _held)) return;
            World.CancelReservations(_visitor);
            _held.Clear();
            foreach (Cell cell in _touched)
                if (World.TryReserve(_visitor, cell)) _held.Add(cell);
        }

        /// <summary>Binanın ortası, haritada.</summary>
        public GridPoint MiddleOf(TownBuilding building) =>
            Grid.ToMap(new GridPoint(building.Cell.X + (building.Size - 1) / 2.0, building.Cell.Y + (building.Size - 1) / 2.0));

        /// <summary>Canavarın vurabileceği en yakın bina ve ona en yakın noktası.</summary>
        public TownBuilding NearestTarget(double x, double y, out double atX, out double atY)
        {
            TownBuilding best = null;
            double near = double.MaxValue;
            atX = atY = 0;
            foreach (TownBuilding building in Town.Buildings)
            {
                if (building.MaxBlows == 0) continue;
                GridPoint middle = MiddleOf(building);
                double half = building.Size * Grid.CellSize / 2;
                double px = Math.Max(middle.X - half, Math.Min(middle.X + half, x)), py = Math.Max(middle.Y - half, Math.Min(middle.Y + half, y));
                double d = (px - x) * (px - x) + (py - y) * (py - y);
                if (d >= near) continue;
                near = d;
                best = building;
                atX = px;
                atY = py;
            }
            return best;
        }

        /// <summary>Sahibin gövdesi bir binaya girdiyse en derin olandan dışarı iter. Kendi kapısından geçer.</summary>
        /// <returns>İtilen uzaklık; çakışma yoksa 0.</returns>
        /// <param name="isFriend">Sahibi ya da takımı: kapıdan geçer.</param>
        public double PushOut(ref double x, ref double y, double radius, bool isFriend = false)
        {
            GridPoint point = Grid.ToGrid(x, y);
            double depth = CellBody.FindDeepest(point.X, point.Y, radius / Grid.CellSize, isFriend ? _isSolidToFriend : _isSolid, out double pushX, out double pushY);
            if (depth <= 0) return 0;
            x += pushX * Grid.CellSize;
            y -= pushY * Grid.CellSize;
            return depth * Grid.CellSize;
        }

        /// <summary>Bu gövde burada bir binaya girer mi? Kapı da kapalı sayılır: canavar ve mermi geçemez.</summary>
        public bool Hits(double x, double y, double radius)
        {
            GridPoint point = Grid.ToGrid(x, y);
            return CellBody.FindDeepest(point.X, point.Y, radius / Grid.CellSize, _isSolid, out _, out _) > 0;
        }

        /// <summary>Buradan ana binaya dümdüz yürüyenin önünü kesen ilk sur parçası; yol açıksa null.</summary>
        public WallPiece Blocking(double x, double y, double radius)
        {
            double dx = Grid.CentreX - x, dy = Grid.CentreY - y, length = Math.Sqrt(dx * dx + dy * dy);
            if (length < 1e-6 || Walls.Pieces.Count == 0) return null;
            dx /= length; dy /= length;
            for (double at = 0; at < length; at += Grid.CellSize / 4)
                for (int side = 0; side < 3; side++) // Ortası, sonra gövdesinin iki yanı
                {
                    double off = side == 0 ? 0 : side == 1 ? radius : -radius;
                    WallPiece piece = Walls.At(Grid.CellAt(x + dx * at - dy * off, y + dy * at + dx * off));
                    if (piece != null) return piece;
                }
            return null;
        }

        /// <summary>Bu gövde bu hücreye değiyor mu?</summary>
        public bool Touches(Cell cell, double x, double y, double radius)
        {
            GridPoint point = Grid.ToGrid(x, y);
            return CellBody.FindDeepest(point.X, point.Y, radius / Grid.CellSize, c => c.Equals(cell), out _, out _) > 0;
        }

        private static bool Same(List<Cell> a, List<Cell> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!a[i].Equals(b[i])) return false;
            return true;
        }
    }

    /// <summary>
    /// Haritadaki köy ve onu kurma hakkı. Hak oyun başına birdir: ana bina taşınmaz, yıkılmaz, ikinci kez kurulmaz.
    /// Köy dünya saatiyle işler; oyuncunun nerede olduğu fark etmez.
    /// </summary>
    public sealed class VillageWorld
    {
        /// <summary>Çıkış yolu, karakter bundan az oynadıysa yeniden aranmaz; kurarken her zaman aranır.</summary>
        private const double SameSpot = 0.5;

        private readonly GroundMap _ground;
        private readonly WalkMap _walk;
        private readonly IOreSource _ore;
        private readonly TownSettings _town;
        private readonly BaseSettings _base;
        private bool _isLost;
        private readonly Action _onTick;
        // Son bakılan yer ve son aranan çıkış; önizleme her karede aynı şeyi sorar
        private VillageGrid _site;
        private SiteVerdict _siteVerdict;
        private TownMap _siteMap;
        private VillageGrid _exitSite;
        private double _exitX, _exitY;
        private bool _canLeave;

        public WorldClock Clock { get; }
        public VillageSettings Settings { get; }
        /// <summary>Kurulmadıysa ya da yıkıldıysa null.</summary>
        public Village Village { get; private set; }

        /// <summary>Base'in yıkıldı; bu maçta yenisi kurulamaz.</summary>
        public bool IsLost => _isLost;

        public VillageWorld(GroundMap ground, WalkMap walk, VillageSettings settings, TownSettings town, IOreSource ore, WorldClock clock = null, BaseSettings bases = null)
        {
            _base = bases ?? new BaseSettings();
            Clock = clock ?? new WorldClock();
            _ground = ground ?? throw new ArgumentNullException(nameof(ground));
            _walk = walk ?? throw new ArgumentNullException(nameof(walk));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _town = town ?? throw new ArgumentNullException(nameof(town));
            _ore = ore ?? throw new ArgumentNullException(nameof(ore));
            _onTick = Tick;
        }

        /// <summary>
        /// Ana binanın ortası haritada tam sayıya oturur: haritanın kuralları 1 birimlik karelerdedir, hücreler de
        /// böylece karelerle çakışır.
        /// </summary>
        public static double Snap(double value) => Math.Floor(value + 0.5);

        /// <summary>Yalnız yer uygun mu; kimin nereden kurduğuna bakmaz. x ve y en yakın tam sayıya oturtulur.</summary>
        /// <param name="map">Uygunsa kurulacak köyün haritası; değilse null.</param>
        public SiteVerdict CheckSite(double x, double y, out TownMap map)
        {
            if (_site == null || _site.CentreX != Snap(x) || _site.CentreY != Snap(y))
            {
                _site = new VillageGrid(Snap(x), Snap(y), Settings);
                _siteVerdict = VillageSite.Check(_site, Settings, _ground, _ore, out _siteMap);
            }
            map = _siteMap;
            return _siteVerdict;
        }

        /// <summary>Bu karakter ana binayı şu an buraya kurabilir mi?</summary>
        public SiteVerdict Check(double x, double y, double playerX, double playerY, double playerRadius, out TownMap map)
        {
            map = null;
            if (Village != null || _isLost) return SiteVerdict.AlreadyFounded;
            double dx = playerX - Snap(x), dy = playerY - Snap(y);
            if (Math.Sqrt(dx * dx + dy * dy) > Settings.Reach) return SiteVerdict.TooFar;
            double half = TownSettings.CentreSize * Settings.CellSize / 2;
            double outX = Math.Max(0, Math.Abs(dx) - half), outY = Math.Max(0, Math.Abs(dy) - half);
            if (Math.Sqrt(outX * outX + outY * outY) < playerRadius - 1e-6) return SiteVerdict.PlayerInWay;
            SiteVerdict verdict = CheckSite(x, y, out map);
            if (verdict != SiteVerdict.Ok || CanLeave(playerX, playerY, half)) return verdict;
            map = null;
            return SiteVerdict.BlocksExit;
        }

        private bool CanLeave(double playerX, double playerY, double half)
        {
            if (_exitSite == _site && Math.Abs(playerX - _exitX) < SameSpot && Math.Abs(playerY - _exitY) < SameSpot) return _canLeave;
            _exitSite = _site;
            _exitX = playerX;
            _exitY = playerY;
            _canLeave = _walk.CanLeave(playerX, playerY, _site.CentreX - half, _site.CentreY - half, _site.CentreX + half, _site.CentreY + half);
            return _canLeave;
        }

        /// <summary>Uygunsa inşaatı başlatır; değilse hiçbir şey değişmez, hak durur.</summary>
        public SiteVerdict TryFound(double x, double y, double playerX, double playerY, double playerRadius)
        {
            _exitSite = null;
            SiteVerdict verdict = Check(x, y, playerX, playerY, playerRadius, out TownMap map);
            if (verdict != SiteVerdict.Ok) return verdict;
            Village = new Village(new VillageGrid(Snap(x), Snap(y), Settings), map, _town, _base);
            Village.SetVisitor(playerX, playerY, playerRadius);
            _site = _exitSite = null; // Harita artık köyündür
            _siteMap = null;
            return verdict;
        }

        /// <summary>Misafir: oda sahibinin kurduğu köy. Yerin uygunluğuna o baktı.</summary>
        public void MirrorFound(double x, double y)
        {
            var grid = new VillageGrid(Snap(x), Snap(y), Settings);
            Village = new Village(grid, VillageSite.MapOf(grid, Settings, _ground), _town, _base);
            _site = _exitSite = null;
            _siteMap = null;
        }

        /// <summary>Ana bina yıkıldı: köy haritadan kalkar, kurma hakkı geri gelmez.</summary>
        public void Lose() { Restart(); _isLost = true; }

        /// <summary>Yeni maç: köy kalkar, kurma hakkı geri gelir.</summary>
        public void Restart()
        {
            Village = null;
            _isLost = false;
            _site = _exitSite = null;
            _siteMap = null;
        }

        /// <summary>Kesilmiş ağaç yerine döner (yeni oda). Köy kuruluyken çağrılmaz.</summary>
        public void AddObstacle(double x, double y, double radius)
        {
            _ground.AddObstacle(x, y, radius);
            _walk.AddObstacle(x, y, radius);
            _site = _exitSite = null;
        }

        /// <summary>
        /// Kesilen ağacın engeli haritadan kalkar; değerler haritaya eklenirkenkilerle aynı olmalıdır. Köy kurulduysa
        /// boşalan hücrelere de artık bina konabilir.
        /// </summary>
        public void RemoveObstacle(double x, double y, double radius)
        {
            _ground.RemoveObstacle(x, y, radius);
            _walk.RemoveObstacle(x, y, radius);
            _site = _exitSite = null;
            if (Village == null) return;
            VillageGrid grid = Village.Grid;
            Cell low = grid.CellAt(x - radius - 1, y + radius + 1), high = grid.CellAt(x + radius + 1, y - radius - 1);
            for (int j = Math.Max(0, low.Y); j <= Math.Min(grid.Size - 1, high.Y); j++)
            for (int i = Math.Max(0, low.X); i <= Math.Min(grid.Size - 1, high.X); i++)
                if (VillageSite.IsBuildable(grid, Settings, _ground, new Cell(i, j))) Village.World.ClearObstacle(new Cell(i, j));
        }

        public void Advance(double seconds) => Clock.Advance(seconds, _onTick);

        /// <summary>Tek tik. Saati başka sistemlerle paylaşan taraf, saati kendi ilerletir ve Advance yerine bunu çağırır.</summary>
        public void Tick() => Village?.Tick();
    }
}
