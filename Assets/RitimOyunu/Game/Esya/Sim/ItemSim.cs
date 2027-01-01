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
        /// <summary>Hand: yere bırakılacak el. Çantadan almak gibi, savaşta olmaz.</summary>
        DropHand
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

    public enum ItemResult { Done, InFight, BagFull, NotAtBase, NoResources, NotAllowed }

    public readonly struct ItemEvent
    {
        public readonly int Player;
        public readonly ItemAction Action;
        public readonly ItemResult Result;
        public readonly ItemSettings Item;

        public ItemEvent(int player, ItemAction action, ItemResult result, ItemSettings item)
        {
            Player = player;
            Action = action;
            Result = result;
            Item = item;
        }
    }

    /// <summary>Oyuncunun odun ve taşı. Eşya kuralları miktarı yalnız buradan görür ve harcar.</summary>
    public interface IMaterials
    {
        int Wood { get; }
        int Stone { get; }
        void Spend(int wood, int stone);
    }

    /// <summary>Bir oyuncunun eşyaları: iki el ve çanta. Yalnız ItemSim değiştirir.</summary>
    public sealed class Inventory
    {
        public const int HandCount = 2;

        internal readonly ItemSettings[] HandSlots = new ItemSettings[HandCount];
        internal readonly List<ItemSettings> BagItems = new List<ItemSettings>();
        internal IMaterials Materials;

        public IReadOnlyList<ItemSettings> Hands => HandSlots;
        public IReadOnlyList<ItemSettings> Bag => BagItems;
        /// <summary>Savaşta eller çantadan değişmez; iki el arasında geçilebilir. Haritadan bildirilir.</summary>
        public bool InFight { get; internal set; }
        /// <summary>Kendi bitmiş ana binasının yanında. Haritadan bildirilir.</summary>
        public bool AtBase { get; internal set; }

        /// <summary>Bu alet yanında mı? Elde de çantada da olsa iş görür.</summary>
        public bool Has(ToolKind tool)
        {
            foreach (ItemSettings item in HandSlots) if (item != null && item.Tool == tool) return true;
            foreach (ItemSettings item in BagItems) if (item.Tool == tool) return true;
            return false;
        }
    }

    /// <summary>
    /// Envanter ve basit üretim kuralları. Dünya saatinin her tikinde bir kez Step çağrılır. Rastgelelik yoktur.
    /// </summary>
    public sealed class ItemSim
    {
        private readonly ItemsSettings _settings;
        private readonly List<Inventory> _players = new List<Inventory>();
        private readonly List<ItemCommand> _commands = new List<ItemCommand>();
        private readonly List<ItemEvent> _events = new List<ItemEvent>();

        public ItemSim(ItemsSettings settings)
        {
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
            _players.Add(player);
            return player;
        }

        public void SetState(int player, bool inFight, bool atBase)
        {
            _players[player].InFight = inFight;
            _players[player].AtBase = atBase;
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
            if (_players[player].BagItems.Count >= _settings.BagSize) return false;
            _players[player].BagItems.Add(item);
            return true;
        }

        /// <summary>Yerden alınan eşya: savaş dışında boş ele, yoksa çantaya girer. Yer yoksa false ve eşya yerde kalır.</summary>
        /// <param name="toHand">Ele girdiyse true.</param>
        public bool PickUp(int player, int hand, ItemSettings item, out bool toHand)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            Inventory p = _players[player];
            toHand = item.IsWeapon && !p.InFight && hand >= 0 && hand < Inventory.HandCount && p.HandSlots[hand] == null;
            if (!toHand) return Give(player, item);
            p.HandSlots[hand] = item;
            return true;
        }

        /// <summary>Deneme: eşyayı doğrudan ele verir, eldeki çantaya dönmez. null eli boşaltır.</summary>
        public void GiveToHand(int player, int hand, ItemSettings item) => _players[player].HandSlots[hand] = item;

        /// <summary>Çantadan bir göz aşırıldı; yoksa null.</summary>
        /// <param name="pick">0-1 arası rastgele sayı.</param>
        public ItemSettings Take(int player, double pick)
        {
            List<ItemSettings> bag = _players[player].BagItems;
            if (bag.Count == 0) return null;
            int at = Math.Min(bag.Count - 1, Math.Max(0, (int)(pick * bag.Count)));
            ItemSettings item = bag[at];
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

        public void Step()
        {
            _events.Clear();
            foreach (ItemCommand command in _commands)
            {
                ItemResult result = Run(command, out ItemSettings item);
                _events.Add(new ItemEvent(command.Player, command.Action, result, item));
            }
            _commands.Clear();
            Tick++;
        }

        private ItemResult Run(ItemCommand command, out ItemSettings item)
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
                    ItemSettings old = p.HandSlots[command.Hand];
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
                case ItemAction.DropHand:
                    if (!hand || p.HandSlots[command.Hand] == null) return ItemResult.NotAllowed;
                    item = p.HandSlots[command.Hand];
                    if (p.InFight) return ItemResult.InFight;
                    p.HandSlots[command.Hand] = null;
                    return ItemResult.Done;
                case ItemAction.Craft:
                    ItemResult can = CanCraft(command.Player, command.Index);
                    if (can != ItemResult.NotAllowed) item = _settings.Items[command.Index];
                    if (can != ItemResult.Done) return can;
                    p.Materials.Spend(item.Wood, item.Stone);
                    p.BagItems.Add(item);
                    return ItemResult.Done;
                default:
                    if (!slot) return ItemResult.NotAllowed;
                    item = p.BagItems[command.Index];
                    p.BagItems.RemoveAt(command.Index);
                    return ItemResult.Done;
            }
        }
    }
}
