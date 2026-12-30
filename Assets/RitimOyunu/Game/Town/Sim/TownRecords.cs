using RitimOyunu.Game.Sim;
using RitimOyunu.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    public enum BuildingKind { Centre, Mine, Belt }

    public enum TownTool { Mine, Belt, Demolish }

    public enum PlaceResult { Ok, Outside, NotOre, Occupied, NoGold }

    public enum ClickClass
    {
        /// <summary>Bant basışı: tek tık mı sürükleme mi, bırakınca ya da sürükleyince belli olur.</summary>
        Pending,
        /// <summary>Vuruşta tıklandı; bina hemen hazır.</summary>
        Correct,
        /// <summary>Vuruş dışında tıklandı; bina iskele olarak başladı.</summary>
        Wrong,
        /// <summary>Bant sürüklemesinin başlangıcı. Doğru ya da yanlış sayılmaz.</summary>
        Drag,
        Demolished,
        /// <summary>Konmuş banda kısa tık: bant saat yönünde döndü. Ücretsizdir, vuruşun hakkını harcamaz.</summary>
        Rotated,
        /// <summary>Aynı vuruşta zaten bir iş yapıldı.</summary>
        Ignored,
        /// <summary>Oraya konamaz (bkz. Refusal). Doğru ya da yanlış sayılmaz.</summary>
        Refused,
        /// <summary>Odak kaybı, duraklatma ya da sağ tık.</summary>
        Cancelled
    }

    /// <summary>Tek bir sol tıkın kaydı.</summary>
    public sealed class BuildClick
    {
        public TownTool Tool { get; }
        public Cell Cell { get; }
        public Direction Direction { get; }
        public double Time { get; }
        public BeatJudgement Judgement { get; }
        public ClickClass Class { get; internal set; }
        public PlaceResult Refusal { get; internal set; }

        internal BuildClick(TownTool tool, Cell cell, Direction direction, double time, BeatJudgement judgement)
        {
            Tool = tool;
            Cell = cell;
            Direction = direction;
            Time = time;
            Judgement = judgement;
        }
    }

    /// <summary>Banttaki bir cevher.</summary>
    public sealed class TownItem
    {
        internal readonly Cell[] Trail; // Son vuruştaki yolu: ilki çıkış, sonuncusu bulunduğu hücre

        public int Id { get; }
        public Cell Cell => Trail[Trail.Length - 1];

        internal TownItem(int id, Cell mine, Cell belt, int cellsPerBeat)
        {
            Id = id;
            Trail = new Cell[cellsPerBeat + 1];
            Trail[0] = mine;
            Enter(belt, 1);
        }

        internal void Rest() => Trail[0] = SetFrom(1, Cell);
        internal void Enter(Cell cell, int step) => SetFrom(step, cell);

        private Cell SetFrom(int index, Cell cell)
        {
            for (int i = index; i < Trail.Length; i++) Trail[i] = cell;
            return cell;
        }

        /// <summary>Son vuruşta gittiği yolun görsel noktası. progress 0: vuruş başı, 1: sonu.</summary>
        public GridPoint PositionAt(double progress)
        {
            double at = progress * (Trail.Length - 1);
            int index = at <= 0 ? 0 : at >= Trail.Length - 1 ? Trail.Length - 2 : (int)at;
            double part = at - index;
            return GridPoint.Lerp(new GridPoint(Trail[index]), new GridPoint(Trail[index + 1]),
                part < 0 ? 0 : part > 1 ? 1 : part);
        }
    }

    public sealed class TownBuilding
    {
        /// <summary>World'deki kimliği.</summary>
        public int Id { get; }
        public BuildingKind Kind { get; }
        public Cell Cell { get; }
        /// <summary>Bandın akış yönü. Öteki binalarda anlamsızdır.</summary>
        public Direction Direction { get; internal set; }
        /// <summary>Ödenen altın; yıkınca tamamı geri verilir.</summary>
        public int Paid { get; }
        /// <summary>false: iskele; çalışmaz.</summary>
        public bool IsDone { get; internal set; }
        /// <summary>İskelenin biteceği vuruş.</summary>
        public long DoneAt { get; internal set; }
        /// <summary>Bantta duran cevher; yoksa null.</summary>
        public TownItem Item { get; internal set; }

        /// <summary>Madenin sonraki cevheri çıkarabileceği en erken vuruş.</summary>
        internal long ReadyAt;
        /// <summary>Banda en son hangi yandan girildi; birleşmede yanlar sırayla geçer.</summary>
        internal int LastSide;

        internal TownBuilding(int id, BuildingKind kind, Cell cell, Direction direction, int paid, bool isDone, long doneAt)
        {
            Id = id;
            Kind = kind;
            Cell = cell;
            Direction = direction;
            Paid = paid;
            IsDone = isDone;
            DoneAt = doneAt;
            LastSide = (int)direction;
        }
    }

    /// <summary>Oyuncunun istediği, henüz konmamış bina. Yalnız görüntü içindir.</summary>
    public readonly struct PlannedBuilding
    {
        public readonly BuildingKind Kind;
        public readonly Cell Cell;
        public readonly Direction Direction;
        /// <summary>Sürüklenen bant kuyruğundadır.</summary>
        public readonly bool FromDrag;

        public PlannedBuilding(BuildingKind kind, Cell cell, Direction direction, bool fromDrag)
        {
            Kind = kind;
            Cell = cell;
            Direction = direction;
            FromDrag = fromDrag;
        }
    }

    /// <summary>İnşa yargısının kendi sayaçları; hareketinkilere karışmaz.</summary>
    public sealed class BuildStats
    {
        public int Correct { get; internal set; }
        public int Wrong { get; internal set; }
        public int Ignored { get; internal set; }
        public int Refused { get; internal set; }
        public int Demolished { get; internal set; }
        /// <summary>Tıkla ya da tekerlekle çevrilen bantlar.</summary>
        public int Rotated { get; internal set; }
        /// <summary>Sürükleyerek döşenen bantlar.</summary>
        public int DragBelts { get; internal set; }
    }

    /// <summary>
    /// Cevher ve altın defteri. Her zaman: Mined = bantlardaki + Delivered + Removed ve
    /// altın = başlangıç + Delivered - Spent + Refunded.
    /// </summary>
    public sealed class TownLedger
    {
        public int Mined { get; internal set; }
        public int Delivered { get; internal set; }
        /// <summary>Üstünde durduğu bant yıkıldığı için kaybolan cevher.</summary>
        public int Removed { get; internal set; }
        public int Spent { get; internal set; }
        public int Refunded { get; internal set; }
    }
}
