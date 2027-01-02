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
        /// <summary>Index: yere bırakılacak göz.</summary>
        Drop,
        /// <summary>Tezgâhta rastgele bir eşya yapar.</summary>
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
        StoreKind,
        /// <summary>Hand: yere bırakılacak el. Çantadan almak gibi, savaşta olmaz.</summary>
        DropHand,
        /// <summary>Index: çantadaki göz, Cell: yeni yeri.</summary>
        Move,
        /// <summary>Hand ile Index yuvalarındaki eşyalar yer değiştirir.</summary>
        SwapSlots
    }

    /// <summary>Bir oyuncunun bir tikteki eşya komutu.</summary>
    public readonly struct ItemCommand
    {
        public readonly int Tick, Player, Index, Hand, Cell, Revision;
        public readonly ItemAction Action;
        /// <summary>Bedeli ödendi: odada depo oda sahibindedir, kaynağı o harcar.</summary>
        public readonly bool IsPaid;

        public ItemCommand(int tick, int player, ItemAction action, int index = 0, int hand = 0, int cell = -1, int revision = -1, bool isPaid = false)
        {
            IsPaid = isPaid;
            Tick = tick;
            Player = player;
            Action = action;
            Index = index;
            Hand = hand;
            Cell = cell;
            Revision = revision;
        }
    }

    public enum ItemResult { Done, InFight, BagFull, NotAtBase, NoResources, NotAllowed, StashFull, Besieged }

    public readonly struct ItemEvent
    {
        public readonly int Player;
        public readonly ItemAction Action;
        public readonly ItemResult Result;
        public readonly ItemSettings Item;
        public readonly bool IsPaid;
        /// <summary>Komuttaki göz ya da tarif.</summary>
        public readonly int Index;

        public ItemEvent(int player, ItemAction action, ItemResult result, ItemSettings item, bool isPaid = false, int index = 0)
        {
            IsPaid = isPaid;
            Index = index;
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

    /// <summary>
    /// Envanter ve basit üretim kuralları. Dünya saatinin her tikinde bir kez Step çağrılır. Eşya çekilişleri başlangıç tohumundan ilerler.
    /// </summary>
    public sealed class ItemSim
    {
        private readonly ItemsSettings _settings;
        private readonly List<Inventory> _players = new List<Inventory>();
        private readonly List<ItemCommand> _commands = new List<ItemCommand>();
        private readonly List<ItemEvent> _events = new List<ItemEvent>();

        private ItemRandom _random;

        public ItemSim(ItemsSettings settings, uint seed = 1)
        {
            _random = new ItemRandom(seed);
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (settings.BagColumns <= 0 || settings.BagSize <= 0) throw new ArgumentOutOfRangeException(nameof(settings));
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
            var player = new Inventory(_settings, materials);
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
            foreach (ItemSettings item in _players[player].Hands) if (item != null && OpenBlueprint(player, item.Id)) opened.Add(item.Template);
            foreach (ItemSettings item in _players[player].Bag) if (OpenBlueprint(player, item.Id)) opened.Add(item.Template);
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
        public bool Give(int player, ItemSettings item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return _players[player].Add(Resolve(item));
        }

        private ItemSettings Resolve(ItemSettings item) =>
            item != null && item.IsUnique && item.Mods.Count == 0
                ? _settings.Modifiers.Create(item, Rarity.Unique, 0) : item;

        private ItemSettings Roll(ItemSettings item, Rarity? tier = null)
        {
            if (!item.CanRoll || item.IsUnique || item.Template != item) return Resolve(item);
            var rarity = tier ?? _settings.Modifiers.Choose(ref _random);
            return _settings.Modifiers.Create(item, rarity, _random.Next(ModifierSettings.FoundBit));
        }

        public bool GiveLoot(int player, ItemSettings item, Rarity? tier = null)
        {
            if (item == null || _players[player].Free(item) < 0) return false;
            return _players[player].Add(Roll(item, tier));
        }

        public bool GiveToSlot(int player, int slot, ItemSettings item)
        {
            var p = _players[player];
            if (!Inventory.Accepts(slot, item) || p.Slots[slot] != null) return false;
            p.SetSlot(slot, Resolve(item));
            return true;
        }

        /// <summary>Yerden alınan eşya: savaş dışında boş ele, yoksa çantaya girer. Yer yoksa false ve eşya yerde kalır.</summary>
        /// <param name="toHand">Ele girdiyse true.</param>
        public bool PickUp(int player, int hand, ItemSettings item, out bool toHand)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            Inventory p = _players[player];
            toHand = item.IsWeapon && !p.InFight && hand >= 0 && hand < Inventory.HandCount && p.Hands[hand] == null;
            if (!toHand) return Give(player, item);
            p.SetSlot(hand, Resolve(item));
            return true;
        }

        /// <summary>Deneme: eşyayı doğrudan ele verir, eldeki çantaya dönmez. null eli boşaltır.</summary>
        public void GiveToHand(int player, int hand, ItemSettings item)
        {
            if ((uint)hand < Inventory.HandCount && (item == null || item.IsWeapon)) _players[player].SetSlot(hand, Resolve(item));
        }

        /// <summary>Çantadan bir göz aşırıldı; yoksa null.</summary>
        /// <param name="pick">0-1 arası rastgele sayı.</param>
        public ItemSettings Take(int player, double pick)
        {
            var bag = _players[player].Bag;
            if (bag.Count == 0) return null;
            int eligible = 0;
            foreach (var entry in bag) if (!entry.IsFlask) eligible++;
            if (eligible == 0) return null;
            int rank = Math.Min(eligible - 1, Math.Max(0, (int)(pick * eligible)));
            int at = 0;
            while (bag[at].IsFlask || rank-- > 0) at++;
            ItemSettings item = bag[at];
            _players[player].Remove(at);
            return item;
        }

        /// <summary>Çantadan bir göz odadaki ortak depoya gitti. İksir verilmez.</summary>
        /// <returns>Verilen eşya; yoksa null.</returns>
        public ItemSettings GiveAway(int player, int index)
        {
            IReadOnlyList<ItemSettings> bag = _players[player].Bag;
            if (index < 0 || index >= bag.Count || bag[index].IsFlask) return null;
            ItemSettings item = bag[index];
            _players[player].Remove(index);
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
            return p.Free(item) < 0 ? ItemResult.BagFull : ItemResult.Done;
        }

        public ItemResult CanForge(int player)
        {
            Inventory p = _players[player];
            if (!p.AtBase) return ItemResult.NotAtBase;
            if (p.IsBesieged) return ItemResult.Besieged;
            if (p.Materials.Wood < _settings.Bench.Wood || p.Materials.Stone < _settings.Bench.Stone || p.Materials.Gold < Bench.At(_settings, p.BenchLevel).Gold) return ItemResult.NoResources;
            return ItemResult.Done; // çıkan eşyanın boyu belli değil; sığmazsa Step geri çevirir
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
                ItemResult result = Run(command, out ItemSettings item);
                _events.Add(new ItemEvent(command.Player, command.Action, result, item, command.IsPaid, command.Index));
            }
            _commands.Clear();
            Tick++;
        }

        private ItemResult Run(ItemCommand command, out ItemSettings item)
        {
            item = null;
            Inventory p = _players[command.Player];
            if (command.Revision >= 0 && p.Revision != command.Revision) return ItemResult.NotAllowed;
            bool slot = command.Index >= 0 && command.Index < p.Bag.Count;
            ItemResult can;
            switch (command.Action)
            {
                case ItemAction.Craft:
                    can = CanCraft(command.Player, command.Index);
                    if (can != ItemResult.Done && !(command.IsPaid && can == ItemResult.NoResources)) return can;
                    item = Roll(_settings.Items[command.Index]);
                    if (!p.Add(item)) return ItemResult.BagFull;
                    if (!command.IsPaid) p.Materials.Spend(item.Wood, item.Stone, 0);
                    return ItemResult.Done;
                case ItemAction.Forge:
                    can = CanForge(command.Player);
                    if (can != ItemResult.Done && !(command.IsPaid && can == ItemResult.NoResources)) return can;
                    item = Bench.Forge(_settings, p.BenchLevel, p.Open, Next);
                    if (item == null) return ItemResult.NotAllowed;
                    if (!p.Add(item)) return ItemResult.BagFull;
                    if (!command.IsPaid) p.Materials.Spend(_settings.Bench.Wood, _settings.Bench.Stone, Bench.At(_settings, p.BenchLevel).Gold);
                    return ItemResult.Done;
                case ItemAction.Store:
                    if (!slot) return ItemResult.NotAllowed;
                    if (!p.AtBase || p.Stash == null) return ItemResult.NotAtBase;
                    item = p.Bag[command.Index];
                    if (item.IsFlask) return ItemResult.NotAllowed; // İksir kişiseldir, yere de bırakılmaz
                    if (!p.Stash.Add(item)) return ItemResult.StashFull;
                    p.Remove(command.Index);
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
                    return Fetch(p, p.Stash, command.Index, out item);
                case ItemAction.Loot:
                    if (p.Pile == null) return ItemResult.NotAllowed;
                    bool full = false;
                    for (int i = p.Pile.Slots.Count - 1; i >= 0; i--) full |= Fetch(p, p.Pile, i, out item) != ItemResult.Done;
                    return full ? ItemResult.BagFull : ItemResult.Done;
                default: return p.Transfer(command, out item);
            }
        }

        /// <summary>Depodan ya da yığından çantaya. Kaynağın yalnız sığanı alınır.</summary>
        private static ItemResult Fetch(Inventory p, Stash from, int index, out ItemSettings item)
        {
            item = null;
            if (index < 0 || index >= from.Slots.Count) return ItemResult.NotAllowed;
            StashSlot slot = from.Slots[index];
            if (slot.Item != null)
            {
                item = slot.Item;
                if (!p.Add(item)) return ItemResult.BagFull;
                from.RemoveAt(index);
                return ItemResult.Done;
            }
            int kind = slot.Kind, wanted = slot.Count, taken = from.TakeAt(index, Math.Min(wanted, p.Materials.Room(kind)));
            if (taken > 0) p.Materials.Carry(kind, taken);
            return taken == wanted ? ItemResult.Done : ItemResult.BagFull;
        }

        private double Next() => _random.Next(1 << 30) / (double)(1 << 30);

    }
}
