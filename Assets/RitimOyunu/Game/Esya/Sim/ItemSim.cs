using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    public enum ItemAction
    {
        /// <summary>Index: çantadaki göz. Hand: hangi el. Eldeki eşya o göze döner.</summary>
        Equip,
        /// <summary>Hand: çantaya kaldırılacak el.</summary>
        Unequip,
        /// <summary>Index: Items dizisindeki tarif.</summary>
        Craft,
        /// <summary>Index: atılacak göz.</summary>
        Drop,
        /// <summary>Tezgâhta rastgele bir silah yapar.</summary>
        Forge,
        /// <summary>Index: çantadan depoya konacak göz.</summary>
        Store,
        /// <summary>Taşınan bütün kaynakları depoya bırakır.</summary>
        StoreMaterials,
        /// <summary>Index: depodan çantaya alınacak göz.</summary>
        Fetch,
        /// <summary>Yanındaki yığından sığan her şeyi alır: yıkılmış base'in deposu ya da ölenin altını.</summary>
        Loot,
        /// <summary>Index: üstündeki kaynaklardan depoya bırakılacak tür.</summary>
        StoreKind
    }

    /// <summary>Bir oyuncunun bir tikteki eşya komutu.</summary>
    public readonly struct ItemCommand
    {
        public readonly int Tick, Player, Index, Hand;
        public readonly ItemAction Action;

        public ItemCommand(int tick, int player, ItemAction action, int index = 0, int hand = 0)
        {
            Tick = tick;
            Player = player;
            Action = action;
            Index = index;
            Hand = hand;
        }
    }

    public enum ItemResult { Done, InFight, BagFull, NotAtBase, NoResources, NotAllowed, StashFull, Besieged }

    public readonly struct ItemEvent
    {
        public readonly int Player;
        public readonly ItemAction Action;
        public readonly ItemResult Result;
        public readonly Item Item;

        public ItemEvent(int player, ItemAction action, ItemResult result, Item item)
        {
            Player = player;
            Action = action;
            Result = result;
            Item = item;
        }
    }

    /// <summary>Oyuncunun kaynakları. Eşya kuralları miktarı yalnız buradan görür ve değiştirir.</summary>
    public interface IMaterials
    {
        /// <summary>Çanta ve base deposu birlikte.</summary>
        int Wood { get; }
        int Stone { get; }
        int Gold { get; }
        void Spend(int wood, int stone, int gold);

        /// <summary>Kaynak türlerinin sayısı; aşağıdaki kind 0'dan başlar.</summary>
        int Kinds { get; }
        /// <summary>Üstünde taşıdığı; depodakiler sayılmaz.</summary>
        int Carried(int kind);
        /// <summary>Daha ne kadar taşıyabilir?</summary>
        int Room(int kind);
        void Carry(int kind, int change);
    }

    /// <summary>Bir oyuncunun eşyaları: iki el ve çanta. Yalnız ItemSim değiştirir.</summary>
    public sealed class Inventory
    {
        public const int HandCount = 2;

        internal readonly Item[] HandSlots = new Item[HandCount];
        internal readonly List<Item> BagItems = new List<Item>();
        internal readonly HashSet<string> Open = new HashSet<string>();
        internal IMaterials Materials;

        public IReadOnlyList<Item> Hands => HandSlots;
        public IReadOnlyList<Item> Bag => BagItems;
        /// <summary>Blueprint'i açık silahların kimlikleri.</summary>
        public ICollection<string> Blueprints => Open;
        /// <summary>Base'inin deposu, yoksa null. Takım aynı depoyu paylaşır. Haritadan bildirilir.</summary>
        public Stash Stash { get; internal set; }
        /// <summary>Tezgâhın seviyesi: base'inki.</summary>
        public int BenchLevel { get; internal set; }
        /// <summary>Base'i kuşatma altında: tezgâh çalışmaz.</summary>
        public bool IsBesieged { get; internal set; }
        /// <summary>Yanında durduğu yığın, yoksa null. Haritadan bildirilir.</summary>
        public Stash Pile { get; internal set; }
        /// <summary>Savaşta eller çantadan değişmez; iki el arasında geçilebilir. Haritadan bildirilir.</summary>
        public bool InFight { get; internal set; }
        /// <summary>Kendi bitmiş ana binasının yanında. Haritadan bildirilir.</summary>
        public bool AtBase { get; internal set; }

        /// <summary>Bu alet yanında mı? Elde de çantada da olsa iş görür.</summary>
        public bool Has(ToolKind tool)
        {
            foreach (Item item in HandSlots) if (item != null && item.Tool == tool) return true;
            foreach (Item item in BagItems) if (item.Tool == tool) return true;
            return false;
        }
    }

    /// <summary>
    /// Envanter ve basit üretim kuralları. Dünya saatinin her tikinde bir kez Step çağrılır. Rastgelelik seed'den gelir.
    /// </summary>
    public sealed class ItemSim
    {
        private readonly ItemsSettings _settings;
        private readonly List<Inventory> _players = new List<Inventory>();
        private readonly List<ItemCommand> _commands = new List<ItemCommand>();
        private readonly List<ItemEvent> _events = new List<ItemEvent>();

        private uint _random;

        public ItemSim(ItemsSettings settings, uint seed = 1)
        {
            _random = seed == 0 ? 1 : seed; // xorshift sıfırdan çıkamaz
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            var ids = new HashSet<string>();
            foreach (ItemSettings item in settings.Items)
                if (string.IsNullOrEmpty(item.Id) || !ids.Add(item.Id)) throw new ArgumentException("Eşya kimliği boş ya da aynısı var: " + item.Id, nameof(settings));
        }

        public int Tick { get; private set; }
        public IReadOnlyList<Inventory> Players => _players;
        /// <summary>Son adımda olanlar; yapılamayanlar nedeniyle birlikte.</summary>
        public IReadOnlyList<ItemEvent> Events => _events;

        public Inventory AddPlayer(IMaterials materials)
        {
            var player = new Inventory { Materials = materials ?? throw new ArgumentNullException(nameof(materials)) };
            player.Open.UnionWith(_settings.Bench.OpenFromStart);
            _players.Add(player);
            return player;
        }

        public void SetState(int player, bool inFight, bool atBase)
        {
            _players[player].InFight = inFight;
            _players[player].AtBase = atBase;
        }

        /// <summary>Base'in bu oyuncuya açık hâli. Base yoksa stash null'dur.</summary>
        public void SetBase(int player, Stash stash, int level, bool isBesieged)
        {
            _players[player].Stash = stash;
            _players[player].BenchLevel = level;
            _players[player].IsBesieged = isBesieged;
        }

        public void SetPile(int player, Stash pile) => _players[player].Pile = pile;

        // ---- Blueprint ----

        /// <returns>Yeni açıldıysa true.</returns>
        public bool OpenBlueprint(int player, string id)
        {
            ItemSettings item = _settings.Find(id);
            return item != null && item.IsWeapon && _players[player].Open.Add(id);
        }

        /// <summary>Haritadan çıkış: yanındaki silahların blueprint'i açılır.</summary>
        /// <returns>Yeni açılanlar.</returns>
        public List<ItemSettings> Extract(int player)
        {
            var opened = new List<ItemSettings>();
            foreach (Item item in _players[player].HandSlots) if (item != null && OpenBlueprint(player, item.Id)) opened.Add(item.Base);
            foreach (Item item in _players[player].BagItems) if (OpenBlueprint(player, item.Id)) opened.Add(item.Base);
            return opened;
        }

        /// <summary>Komutu sıradaki adıma ekler. Geçmiş ya da gelecek adımın komutu kabul edilmez.</summary>
        public bool Submit(ItemCommand command)
        {
            if (command.Tick != Tick || command.Player < 0 || command.Player >= _players.Count) return false;
            _commands.Add(command);
            return true;
        }

        /// <summary>Yerden, sandıktan ya da deneme düğmesinden gelen eşya. Çanta doluysa false.</summary>
        public bool Give(int player, ItemSettings item) => Give(player, new Item(item));

        public bool Give(int player, Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (_players[player].BagItems.Count >= _settings.BagSize) return false;
            _players[player].BagItems.Add(item);
            return true;
        }

        /// <summary>Deneme: eşyayı doğrudan ele verir, eldeki çantaya dönmez. null eli boşaltır.</summary>
        public void GiveToHand(int player, int hand, ItemSettings item) => _players[player].HandSlots[hand] = item == null ? null : new Item(item);

        /// <summary>Çantadan bir göz aşırıldı; yoksa null.</summary>
        /// <param name="pick">0-1 arası rastgele sayı.</param>
        public Item Take(int player, double pick)
        {
            List<Item> bag = _players[player].BagItems;
            if (bag.Count == 0) return null;
            int at = Math.Min(bag.Count - 1, Math.Max(0, (int)(pick * bag.Count)));
            Item item = bag[at];
            bag.RemoveAt(at);
            return item;
        }

        public ItemResult CanCraft(int player, int recipe)
        {
            if (recipe < 0 || recipe >= _settings.Items.Length) return ItemResult.NotAllowed;
            Inventory p = _players[player];
            ItemSettings item = _settings.Items[recipe];
            if (!item.CanBeCrafted) return ItemResult.NotAllowed;
            if (!p.AtBase) return ItemResult.NotAtBase;
            if (p.Materials.Wood < item.Wood || p.Materials.Stone < item.Stone) return ItemResult.NoResources;
            return p.BagItems.Count >= _settings.BagSize ? ItemResult.BagFull : ItemResult.Done;
        }

        public ItemResult CanForge(int player)
        {
            Inventory p = _players[player];
            if (!p.AtBase) return ItemResult.NotAtBase;
            if (p.IsBesieged) return ItemResult.Besieged;
            if (p.Materials.Wood < _settings.Bench.Wood || p.Materials.Stone < _settings.Bench.Stone || p.Materials.Gold < Bench.At(_settings, p.BenchLevel).Gold) return ItemResult.NoResources;
            return p.BagItems.Count >= _settings.BagSize ? ItemResult.BagFull : ItemResult.Done;
        }

        /// <returns>Hepsi sığdıysa true.</returns>
        private static bool Deposit(Inventory p, int kind)
        {
            int carried = p.Materials.Carried(kind), stored = p.Stash.Add(kind, carried);
            if (stored > 0) p.Materials.Carry(kind, -stored);
            return stored >= carried;
        }

        public void Step()
        {
            _events.Clear();
            foreach (ItemCommand command in _commands)
            {
                ItemResult result = Run(command, out Item item);
                _events.Add(new ItemEvent(command.Player, command.Action, result, item));
            }
            _commands.Clear();
            Tick++;
        }

        private ItemResult Run(ItemCommand command, out Item item)
        {
            item = null;
            Inventory p = _players[command.Player];
            bool hand = command.Hand >= 0 && command.Hand < Inventory.HandCount, slot = command.Index >= 0 && command.Index < p.BagItems.Count;
            switch (command.Action)
            {
                case ItemAction.Equip:
                    if (!hand || !slot) return ItemResult.NotAllowed;
                    item = p.BagItems[command.Index];
                    if (!item.IsWeapon) return ItemResult.NotAllowed;
                    if (p.InFight) return ItemResult.InFight;
                    Item old = p.HandSlots[command.Hand];
                    p.HandSlots[command.Hand] = item;
                    if (old == null) p.BagItems.RemoveAt(command.Index);
                    else p.BagItems[command.Index] = old;
                    return ItemResult.Done;
                case ItemAction.Unequip:
                    if (!hand || p.HandSlots[command.Hand] == null) return ItemResult.NotAllowed;
                    item = p.HandSlots[command.Hand];
                    if (p.InFight) return ItemResult.InFight;
                    if (p.BagItems.Count >= _settings.BagSize) return ItemResult.BagFull;
                    p.HandSlots[command.Hand] = null;
                    p.BagItems.Add(item);
                    return ItemResult.Done;
                case ItemAction.Craft:
                    ItemResult can = CanCraft(command.Player, command.Index);
                    if (can != ItemResult.NotAllowed) item = new Item(_settings.Items[command.Index]);
                    if (can != ItemResult.Done) return can;
                    p.Materials.Spend(item.Base.Wood, item.Base.Stone, 0);
                    p.BagItems.Add(item);
                    return ItemResult.Done;
                case ItemAction.Forge:
                    can = CanForge(command.Player);
                    if (can != ItemResult.Done) return can;
                    item = Bench.Forge(_settings, p.BenchLevel, p.Open, Next);
                    if (item == null) return ItemResult.NotAllowed;
                    p.Materials.Spend(_settings.Bench.Wood, _settings.Bench.Stone, Bench.At(_settings, p.BenchLevel).Gold);
                    p.BagItems.Add(item);
                    return ItemResult.Done;
                case ItemAction.Store:
                    if (!slot) return ItemResult.NotAllowed;
                    if (!p.AtBase || p.Stash == null) return ItemResult.NotAtBase;
                    item = p.BagItems[command.Index];
                    if (!p.Stash.Add(item)) return ItemResult.StashFull;
                    p.BagItems.RemoveAt(command.Index);
                    return ItemResult.Done;
                case ItemAction.StoreMaterials:
                    if (!p.AtBase || p.Stash == null) return ItemResult.NotAtBase;
                    bool all = true;
                    // Azı önce: dolmak üzere olan depoda yeri yığınla odun değil, zor taşınan altın kapsın
                    var kinds = new List<int>();
                    for (int kind = 0; kind < p.Materials.Kinds; kind++) kinds.Add(kind);
                    kinds.Sort((x, y) => p.Materials.Carried(x) != p.Materials.Carried(y) ? p.Materials.Carried(x).CompareTo(p.Materials.Carried(y)) : x.CompareTo(y));
                    foreach (int kind in kinds)
                        all &= Deposit(p, kind);
                    return all ? ItemResult.Done : ItemResult.StashFull;
                case ItemAction.StoreKind:
                    if (!p.AtBase || p.Stash == null) return ItemResult.NotAtBase;
                    if (command.Index < 0 || command.Index >= p.Materials.Kinds) return ItemResult.NotAllowed;
                    return Deposit(p, command.Index) ? ItemResult.Done : ItemResult.StashFull;
                case ItemAction.Fetch:
                    if (!p.AtBase || p.Stash == null) return ItemResult.NotAtBase;
                    return Move(p, p.Stash, command.Index, out item);
                case ItemAction.Loot:
                    if (p.Pile == null) return ItemResult.NotAllowed;
                    bool full = false;
                    for (int i = p.Pile.Slots.Count - 1; i >= 0; i--) full |= Move(p, p.Pile, i, out item) != ItemResult.Done;
                    return full ? ItemResult.BagFull : ItemResult.Done;
                default:
                    if (!slot) return ItemResult.NotAllowed;
                    item = p.BagItems[command.Index];
                    p.BagItems.RemoveAt(command.Index);
                    return ItemResult.Done;
            }
        }

        /// <summary>Depodan ya da yığından çantaya. Kaynağın yalnız sığanı alınır.</summary>
        private ItemResult Move(Inventory p, Stash from, int index, out Item item)
        {
            item = null;
            if (index < 0 || index >= from.Slots.Count) return ItemResult.NotAllowed;
            StashSlot slot = from.Slots[index];
            if (slot.Item != null)
            {
                item = slot.Item;
                if (p.BagItems.Count >= _settings.BagSize) return ItemResult.BagFull;
                from.RemoveAt(index);
                p.BagItems.Add(item);
                return ItemResult.Done;
            }
            int kind = slot.Kind, wanted = slot.Count, taken = from.TakeAt(index, Math.Min(wanted, p.Materials.Room(kind)));
            if (taken > 0) p.Materials.Carry(kind, taken);
            return taken == wanted ? ItemResult.Done : ItemResult.BagFull;
        }

        private double Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / 4294967296.0;
        }
    }
}
