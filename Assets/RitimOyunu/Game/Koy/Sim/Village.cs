using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Bir base'in köyü. Kurallar ve doluluk kasabanınkidir (TownSim, World); burada yalnız haritadaki yeri ve
    /// haritada gezen karakterle ilişkisi vardır. Konumlar harita birimindedir.
    /// </summary>
    public sealed class Village
    {
        private readonly Func<Cell, bool> _isSolid;
        private readonly int _visitor;
        private readonly List<Cell> _touched = new List<Cell>(), _held = new List<Cell>();

        public VillageGrid Grid { get; }
        public World World { get; }
        public TownSim Town { get; }

        public Village(double centreX, double centreY, VillageSettings settings, TownSettings town, IVillageGround ground)
        {
            Grid = new VillageGrid(centreX, centreY, settings);
            TownMap map = VillageSite.Create(Grid, settings, ground);
            World = new World(map.Grid);
            Town = new TownSim(World, map, town);
            _visitor = World.AddVisitor();
            // Yalnız binalar: haritanın ağaç ve kayalarına çarpmak haritanın işidir
            _isSolid = cell =>
            {
                TownBuilding building = Town.BuildingAt(cell);
                return building != null && building.Kind != BuildingKind.Belt;
            };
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

    /// <summary>Haritadaki bütün köyler. Hepsi aynı dünya saatiyle işler; oyuncunun nerede olduğu fark etmez.</summary>
    public sealed class VillageWorld
    {
        private readonly List<Village> _villages = new List<Village>();
        private readonly Action _onTick;

        public WorldClock Clock { get; } = new WorldClock();
        public IReadOnlyList<Village> Villages => _villages;

        public VillageWorld() => _onTick = () =>
        {
            foreach (Village village in _villages) village.Town.Tick();
        };

        public Village Add(double centreX, double centreY, VillageSettings settings, TownSettings town, IVillageGround ground)
        {
            var village = new Village(centreX, centreY, settings, town, ground);
            _villages.Add(village);
            return village;
        }

        public void Advance(double seconds) => Clock.Advance(seconds, _onTick);
    }
}
