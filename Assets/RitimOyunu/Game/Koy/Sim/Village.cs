using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Kurulmuş bir köy. Kurallar ve doluluk kasabanınkidir (TownSim, World); burada yalnız ana binanın inşaatı, haritadaki
    /// yeri ve haritada gezen karakterle ilişkisi vardır. Konumlar harita birimindedir.
    /// </summary>
    public sealed class Village
    {
        private readonly Func<Cell, bool> _isSolid;
        private readonly int _visitor;
        private readonly List<Cell> _touched = new List<Cell>(), _held = new List<Cell>();

        public VillageGrid Grid { get; }
        public World World { get; }
        public TownSim Town { get; }
        public MainBuilding Main { get; } = new MainBuilding(0);

        internal Village(VillageGrid grid, TownMap map, TownSettings town)
        {
            Grid = grid;
            World = new World(map.Grid);
            Town = new TownSim(World, map, town) { IsOpen = false }; // Ana bina bitince açılır
            _visitor = World.AddVisitor();
            // Yalnız binalar: haritanın ağaç ve kayalarına çarpmak haritanın işidir
            _isSolid = cell =>
            {
                TownBuilding building = Town.BuildingAt(cell);
                return building != null && building.Kind != BuildingKind.Belt;
            };
        }

        internal void Tick()
        {
            Main.Tick();
            Town.IsOpen = Main.IsDone;
            Town.Tick();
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

        /// <summary>Gövde bir binaya girdiyse en derin olandan dışarı iter.</summary>
        /// <returns>İtilen uzaklık; çakışma yoksa 0.</returns>
        public double PushOut(ref double x, ref double y, double radius)
        {
            GridPoint point = Grid.ToGrid(x, y);
            double depth = CellBody.FindDeepest(point.X, point.Y, radius / Grid.CellSize, _isSolid, out double pushX, out double pushY);
            if (depth <= 0) return 0;
            x += pushX * Grid.CellSize;
            y -= pushY * Grid.CellSize;
            return depth * Grid.CellSize;
        }

        /// <summary>Bu gövde burada bir binaya girer mi?</summary>
        public bool Hits(double x, double y, double radius)
        {
            GridPoint point = Grid.ToGrid(x, y);
            return CellBody.FindDeepest(point.X, point.Y, radius / Grid.CellSize, _isSolid, out _, out _) > 0;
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
        private readonly GroundMap _ground;
        private readonly IOreSource _ore;
        private readonly TownSettings _town;
        private readonly Action _onTick;

        public WorldClock Clock { get; } = new WorldClock();
        public VillageSettings Settings { get; }
        /// <summary>Kurulmadıysa null.</summary>
        public Village Village { get; private set; }

        public VillageWorld(GroundMap ground, VillageSettings settings, TownSettings town, IOreSource ore)
        {
            _ground = ground ?? throw new ArgumentNullException(nameof(ground));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _town = town ?? throw new ArgumentNullException(nameof(town));
            _ore = ore ?? throw new ArgumentNullException(nameof(ore));
            _onTick = () => Village?.Tick();
        }

        /// <summary>
        /// Ana binanın ortası haritada tam sayıya oturur: haritanın kuralları 1 birimlik karelerdedir, hücreler de
        /// böylece karelerle çakışır.
        /// </summary>
        public static double Snap(double value) => Math.Floor(value + 0.5);

        /// <summary>Yalnız yer uygun mu; kimin nereden kurduğuna bakmaz. x ve y en yakın tam sayıya oturtulur.</summary>
        /// <param name="map">Uygunsa kurulacak köyün haritası; değilse null.</param>
        public SiteVerdict CheckSite(double x, double y, out TownMap map) =>
            VillageSite.Check(new VillageGrid(Snap(x), Snap(y), Settings), Settings, _ground, _ore, out map);

        /// <summary>Bu karakter ana binayı şu an buraya kurabilir mi?</summary>
        public SiteVerdict Check(double x, double y, double playerX, double playerY, double playerRadius, out TownMap map)
        {
            map = null;
            if (Village != null) return SiteVerdict.AlreadyFounded;
            double dx = playerX - Snap(x), dy = playerY - Snap(y);
            if (Math.Sqrt(dx * dx + dy * dy) > Settings.Reach) return SiteVerdict.TooFar;
            double half = TownSettings.CentreSize * Settings.CellSize / 2;
            double outX = Math.Max(0, Math.Abs(dx) - half), outY = Math.Max(0, Math.Abs(dy) - half);
            if (Math.Sqrt(outX * outX + outY * outY) < playerRadius - 1e-6) return SiteVerdict.PlayerInWay;
            return CheckSite(x, y, out map);
        }

        /// <summary>Uygunsa inşaatı başlatır; değilse hiçbir şey değişmez, hak durur.</summary>
        public SiteVerdict TryFound(double x, double y, double playerX, double playerY, double playerRadius)
        {
            SiteVerdict verdict = Check(x, y, playerX, playerY, playerRadius, out TownMap map);
            if (verdict != SiteVerdict.Ok) return verdict;
            Village = new Village(new VillageGrid(Snap(x), Snap(y), Settings), map, _town);
            Village.SetVisitor(playerX, playerY, playerRadius);
            return verdict;
        }

        public void Advance(double seconds) => Clock.Advance(seconds, _onTick);
    }
}
