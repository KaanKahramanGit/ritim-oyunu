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

        public ItemCommand(int tick, int player, ItemAction action, int index = 0, int hand = 0, int cell = -1, int revision = -1)
        {
            Tick = tick;
            Player = player;
            Action = action;
            Index = index;
            Hand = hand;
            Cell = cell;
            Revision = revision;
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
            return _players[player].Add(Resolve(item));
        }

        private ItemSettings Resolve(ItemSettings item) =>
            item != null && item.IsUnique && item.Mods.Count == 0
                ? _settings.Modifiers.Create(item, Rarity.Unique, 0) : item;

        private ItemSettings Roll(ItemSettings item, Rarity? tier = null)
        {
            if (!item.CanRoll || item.IsUnique || item.Template != item) return Resolve(item);
            var rarity = tier ?? _settings.Modifiers.Choose(ref _random);
            return _settings.Modifiers.Create(item, rarity, (ushort)_random.Next(65536));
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
            if (command.Revision >= 0 && p.Revision != command.Revision) return ItemResult.NotAllowed;
            if (command.Action != ItemAction.Craft) return p.Transfer(command, out item);
            ItemResult can = CanCraft(command.Player, command.Index);
            if (can != ItemResult.Done) return can;
            item = Roll(_settings.Items[command.Index]);
            if (!p.Add(item)) return ItemResult.BagFull;
            p.Materials.Spend(item.Wood, item.Stone);
            return ItemResult.Done;
        }
    }
}
