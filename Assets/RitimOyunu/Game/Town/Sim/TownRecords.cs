using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// LumberCamp ve Quarry haritadaki yatağın üstüne kurulur; yıkılınca yerinde yeniden çıplak yatak (Mine) kalır.
    /// </summary>
    public enum BuildingKind { Centre, Mine, Belt, LumberCamp, Quarry, Store, Wall, Gate, ArcherTower, Catapult, WeaponSmith, Armoury }

    /// <summary>Upgrade: hasarlı binayı onarır, sağlamsa yükseltir. Build: TownSim.Chosen türünü kurar.</summary>
    public enum TownTool { Mine, Belt, Demolish, Build, Upgrade }

    public enum PlaceResult { Ok, Outside, NotOre, Occupied, NoGold, NotOpen, NoMaterial, NotWood, NotStone, MaxLevel }

    public enum TownEventKind
    {
        Placed,
        Demolished,
        /// <summary>Konmuş bant tıkla ya da tekerlekle çevrildi.</summary>
        Rotated,
        /// <summary>Karakterin çekilmesini bekleyen yol iptal edildi.</summary>
        Cancelled,
        /// <summary>İstenen yapılamadı (bkz. Refusal).</summary>
        Refused,
        /// <summary>Haritadaki madenin son cevheri çıktı.</summary>
        MineEmptied,
        Upgraded,
        Repaired,
        /// <summary>Darbe yedi ama ayakta.</summary>
        Damaged,
        /// <summary>Darbelerle yıkıldı; bedeli geri gelmez.</summary>
        Destroyed
    }

    /// <summary>Oyuncunun yaptığı işin sonucu; ekrandaki yazı ve ses içindir.</summary>
    public readonly struct TownEvent
    {
        public readonly TownEventKind Kind;
        public readonly TownTool Tool;
        public readonly Cell Cell;
        public readonly PlaceResult Refusal;
        /// <summary>Olayın binası; yoksa null.</summary>
        public readonly TownBuilding Building;

        internal TownEvent(TownEventKind kind, TownTool tool, Cell cell, PlaceResult refusal = PlaceResult.Ok, TownBuilding building = null)
        {
            Building = building;
            Kind = kind;
            Tool = tool;
            Cell = cell;
            Refusal = refusal;
        }
    }

    /// <summary>Banttaki bir cevher. Bir hücreden sonrakine sabit hızla, durmadan kayar.</summary>
    public sealed class TownItem
    {
        private Cell _before; // From'a geldiği hücre

        public int Id { get; }
        /// <summary>Kaymaya başladığı hücre. Bekliyorsa Cell ile aynıdır.</summary>
        public Cell From { get; private set; }
        /// <summary>Vardığı ve doldurduğu hücre.</summary>
        public Cell Cell { get; private set; }

        public Resource Resource { get; }

        internal TownItem(int id, Cell mine, Cell belt, Resource resource = Resource.Gold)
        {
            Resource = resource;
            Id = id;
            _before = From = mine;
            Cell = belt;
        }

        /// <summary>Bandın yeni adımı başladı; önü açıksa ardından Enter çağrılır.</summary>
        internal void Rest()
        {
            _before = From;
            From = Cell;
        }

        internal void Enter(Cell cell) => Cell = cell;

        /// <summary>Çizileceği nokta. progress: TownSim.BeltProgress; eksiyken önceki hücre geçişinin sonundadır.</summary>
        public GridPoint PositionAt(double progress) => progress < 0
            ? GridPoint.Lerp(new GridPoint(_before), new GridPoint(From), 1 + progress)
            : GridPoint.Lerp(new GridPoint(From), new GridPoint(Cell), progress);
    }

    public sealed class TownBuilding
    {
        /// <summary>World'deki kimliği.</summary>
        public int Id { get; }
        public BuildingKind Kind { get; internal set; }
        /// <summary>Kapladığı alanın en küçük x ve y'li hücresi.</summary>
        public Cell Cell { get; }
        /// <summary>Kapladığı karenin kenarı, hücre.</summary>
        public int Size { get; }
        /// <summary>Bandın akış yönü. Öteki binalarda anlamsızdır.</summary>
        public Direction Direction { get; internal set; }
        /// <summary>Ödenen altın; yıkınca sağlam kalan payı geri verilir.</summary>
        public int Paid { get; internal set; }
        public int PaidWood { get; internal set; }
        public int PaidStone { get; internal set; }
        /// <summary>1'den başlar.</summary>
        public int Level { get; internal set; } = 1;
        /// <summary>Kaldırabileceği darbe. MaxBlows 0 ise bina yıkılmaz.</summary>
        public int Blows { get; internal set; }
        public int MaxBlows { get; internal set; }
        /// <summary>0-1.</summary>
        public double Health => MaxBlows == 0 ? 1 : (double)Blows / MaxBlows;
        /// <summary>Banttaki cevher; yoksa null.</summary>
        public TownItem Item { get; internal set; }

        /// <summary>Haritadan gelen madenin içi; oyuncunun kurduğu binada null.</summary>
        public OreMine Ore { get; }
        /// <summary>Üstüne henüz bina kurulmamış yatak.</summary>
        public bool IsBareDeposit => Ore != null && Kind == BuildingKind.Mine;

        /// <summary>Madenin sonraki cevheri çıkaracağı tik.</summary>
        internal long ReadyAt;
        /// <summary>Banda en son hangi yandan girildi; birleşmede yanlar sırayla geçer.</summary>
        internal int LastSide;

        internal TownBuilding(int id, BuildingKind kind, Cell cell, Direction direction, int paid, OreMine ore = null, int size = 1)
        {
            Size = size;
            Ore = ore;
            Id = id;
            Kind = kind;
            Cell = cell;
            Direction = direction;
            Paid = paid;
            LastSide = (int)direction;
        }
    }

    /// <summary>Sürüklenen yolda, karakter üstünde durduğu için henüz konamamış bant.</summary>
    public readonly struct PlannedBelt
    {
        public readonly Cell Cell;
        public readonly Direction Direction;

        internal PlannedBelt(Cell cell, Direction direction)
        {
            Cell = cell;
            Direction = direction;
        }
    }

    public sealed class BuildStats
    {
        /// <summary>Konan bütün binalar, sürükleyerek döşenen bantlar dahil.</summary>
        public int Placed { get; internal set; }
        public int Refused { get; internal set; }
        public int Demolished { get; internal set; }
        /// <summary>Tıkla ya da tekerlekle çevrilen bantlar.</summary>
        public int Rotated { get; internal set; }
    }

    /// <summary>
    /// Cevher ve altın defteri; Mined, Delivered ve Removed bütün kaynakları sayar. Her zaman: Mined = bantlardaki +
    /// Delivered + Removed ve altın = başlangıç + DeliveredGold + Deposited - Spent + Refunded.
    /// </summary>
    public sealed class TownLedger
    {
        public int Mined { get; internal set; }
        public int Delivered { get; internal set; }
        public int DeliveredGold { get; internal set; }
        /// <summary>Oyuncunun elle getirip bıraktığı altın.</summary>
        public int Deposited { get; internal set; }
        /// <summary>Üstünde durduğu bant yıkıldığı için kaybolan cevher.</summary>
        public int Removed { get; internal set; }
        public int Spent { get; internal set; }
        public int Refunded { get; internal set; }
    }
}
