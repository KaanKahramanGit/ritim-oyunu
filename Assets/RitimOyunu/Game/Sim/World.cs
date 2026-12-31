using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Sim
{
    public readonly struct Building
    {
        public readonly int Id;
        /// <summary>Kapladığı alanın en küçük x ve y'li hücresi.</summary>
        public readonly Cell Corner;
        public readonly int Width;
        public readonly int Height;

        public Building(int id, Cell corner, int width, int height)
        {
            Id = id;
            Corner = corner;
            Width = width;
            Height = height;
        }
    }

    /// <summary>
    /// Hangi hücrede ne olduğunun TEK kaynağı. Bütün sistemler doluluğu buradan sorar ve yalnız buradan değiştirir.
    /// Kimlikler 1'den başlar; 0 "yok" demektir.
    ///
    /// Birimin hareketi iki adımdır: TryReserve gidilecek hücreyi ayırır, CommitMove oraya taşır. Arada birim hem
    /// eski hücresini doldurur hem ayırdıklarını tutar; ikisine de başka birim giremez, bina konamaz.
    ///
    /// Bir hücreyi önce ayıran alır. Herkes niyetini kendi sırası gelince TryReserve / TryBuild ile dener, sonucu
    /// varsaymaz. Serbest yürüyen karakter (Walker) gövdesinin değdiği bütün hücreleri ayrılmış tutar.
    /// </summary>
    public sealed class World
    {
        private struct Content
        {
            public bool Obstacle;
            public int Building;
            public bool Walkable; // Binanın üstünden yürünür (bant)
            public int Unit;
            public int ReservedBy;
        }

        private sealed class Unit
        {
            public Cell? Cell; // null: ziyaretçi
            public readonly List<Cell> Reserved = new List<Cell>(); // Gidiş sırasıyla; sonuncusu varış
        }

        private readonly Content[] _cells;
        private readonly Dictionary<int, Unit> _units = new Dictionary<int, Unit>();
        private readonly Dictionary<int, Building> _buildings = new Dictionary<int, Building>();
        private int _lastUnit, _lastBuilding;

        public int Width { get; }
        public int Height { get; }
        /// <summary>Doluluğun her değişiminde artar. Görsel ya da yol bulma, değişiklik olup olmadığını bundan anlar.</summary>
        public long Version { get; private set; }

        /// <summary>Haritanın engellerini kopyalar; harita sonradan değişse de dünya değişmez.</summary>
        public World(GridMap map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            Width = map.Width;
            Height = map.Height;
            _cells = new Content[Width * Height];
            for (int i = 0; i < _cells.Length; i++) _cells[i].Obstacle = map.IsBlocked(new Cell(i % Width, i / Width));
        }

        public bool Contains(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;
        /// <summary>Haritanın dışı da engeldir.</summary>
        public bool IsObstacle(Cell cell) => !Contains(cell) || At(cell).Obstacle;
        /// <summary>Hücredeki engel kalktı (kesilen ağaç gibi).</summary>
        public void ClearObstacle(Cell cell)
        {
            if (!Contains(cell) || !At(cell).Obstacle) return;
            At(cell).Obstacle = false;
            Version++;
        }

        public int BuildingAt(Cell cell) => Contains(cell) ? At(cell).Building : 0;
        public int UnitAt(Cell cell) => Contains(cell) ? At(cell).Unit : 0;
        public int ReservedBy(Cell cell) => Contains(cell) ? At(cell).ReservedBy : 0;

        /// <summary>Bu birim bu hücreye girebilir mi? Kendi durduğu ve kendi ayırdığı hücre ona açıktır.</summary>
        public bool CanWalk(int unit, Cell cell)
        {
            if (IsObstacle(cell)) return false;
            Content content = At(cell);
            return (content.Building == 0 || content.Walkable) && (content.Unit == 0 || content.Unit == unit) &&
                   (content.ReservedBy == 0 || content.ReservedBy == unit);
        }

        /// <summary>Alanın bütün hücreleri boş mu: engel, bina, birim ve ayırma yok.</summary>
        public bool CanBuild(Cell corner, int width = 1, int height = 1)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var cell = new Cell(corner.X + x, corner.Y + y);
                if (!CanWalk(0, cell) || At(cell).Building != 0) return false; // 0: hiçbir birime ayrıcalık yok
            }
            return true;
        }

        /// <summary>Birimi koyar ve kimliğini verir. Hücre dolu ya da ayrılmışsa hata verir.</summary>
        public int AddUnit(Cell cell)
        {
            if (!CanWalk(0, cell)) throw new ArgumentException("Hücre dolu.", nameof(cell));
            int id = ++_lastUnit;
            _units.Add(id, new Unit { Cell = cell });
            At(cell).Unit = id;
            Version++;
            return id;
        }

        /// <summary>
        /// Izgarada hücresi olmayan birim: ızgaranın dışından gelip geçen karakter. Yalnız TryReserve ve
        /// CancelReservations ile değdiği hücreleri tutar; oralara bina konamaz.
        /// </summary>
        public int AddVisitor()
        {
            int id = ++_lastUnit;
            _units.Add(id, new Unit());
            return id;
        }

        public Cell CellOf(int unit) => CellOf(Find(unit));

        private static Cell CellOf(Unit unit) => unit.Cell ?? throw new InvalidOperationException("Ziyaretçinin hücresi yok.");

        public void RemoveUnit(int unit)
        {
            CancelReservations(unit);
            Cell? cell = Find(unit).Cell;
            if (cell.HasValue) At(cell.Value).Unit = 0;
            _units.Remove(unit);
            Version++;
        }

        /// <summary>
        /// Birimin gideceği hücreyi ayırır; giremiyorsa false döner. Art arda çağrılabilir:
        /// CommitMove birimi son ayrılan hücreye taşır.
        /// </summary>
        public bool TryReserve(int unit, Cell cell)
        {
            Unit mover = Find(unit);
            if (!CanWalk(unit, cell)) return false;
            mover.Reserved.Add(cell);
            At(cell).ReservedBy = unit;
            Version++;
            return true;
        }

        /// <summary>Birimi en son ayırdığı hücreye taşır, bütün ayırmalarını kaldırır. Ayırma yoksa bir şey yapmaz.</summary>
        public void CommitMove(int unit)
        {
            Unit mover = Find(unit);
            if (mover.Reserved.Count == 0) return;
            Cell from = CellOf(mover);
            Cell target = mover.Reserved[mover.Reserved.Count - 1];
            CancelReservations(unit);
            At(from).Unit = 0;
            At(target).Unit = unit;
            mover.Cell = target;
            Version++;
        }

        public void CancelReservations(int unit)
        {
            Unit mover = Find(unit);
            if (mover.Reserved.Count == 0) return;
            foreach (Cell cell in mover.Reserved) At(cell).ReservedBy = 0;
            mover.Reserved.Clear();
            Version++;
        }

        /// <summary>Alan boşsa binayı koyar ve kimliğini verir; değilse hiçbir şeyi değiştirmez ve 0 döner.</summary>
        /// <param name="walkable">Bina hücreyi doldurur (üstüne inşa edilemez) ama birimler üstünden geçebilir.</param>
        public int TryBuild(Cell corner, int width = 1, int height = 1, bool walkable = false)
        {
            if (!CanBuild(corner, width, height)) return 0;
            int id = ++_lastBuilding;
            var building = new Building(id, corner, width, height);
            _buildings.Add(id, building);
            Fill(building, id, walkable);
            return id;
        }

        public bool TryGetBuilding(int id, out Building building) => _buildings.TryGetValue(id, out building);

        public void RemoveBuilding(int id)
        {
            if (!_buildings.TryGetValue(id, out Building building))
                throw new ArgumentException("Böyle bir bina yok.", nameof(id));
            _buildings.Remove(id);
            Fill(building, 0, false);
        }

        /// <summary>Doluluğun özeti. Aynı girdi kaydının aynı sonucu verdiğini denetlemek içindir.</summary>
        public ulong StateHash()
        {
            unchecked
            {
                ulong hash = 14695981039346656037; // FNV-1a
                void Add(int value) => hash = (hash ^ (uint)value) * 1099511628211;
                Add(Width);
                foreach (Content content in _cells)
                {
                    Add((content.Obstacle ? 1 : 0) | (content.Walkable ? 2 : 0));
                    Add(content.Building);
                    Add(content.Unit);
                    Add(content.ReservedBy);
                }
                return hash;
            }
        }

        private void Fill(Building building, int id, bool walkable)
        {
            for (int y = 0; y < building.Height; y++)
            for (int x = 0; x < building.Width; x++)
            {
                ref Content content = ref At(new Cell(building.Corner.X + x, building.Corner.Y + y));
                content.Building = id;
                content.Walkable = walkable;
            }
            Version++;
        }

        private ref Content At(Cell cell) => ref _cells[cell.Y * Width + cell.X];

        private Unit Find(int unit) => _units.TryGetValue(unit, out Unit found)
            ? found : throw new ArgumentException("Böyle bir birim yok.", nameof(unit));
    }
}
