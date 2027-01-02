using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>
    /// Oyuncunun maçlar arası sandığı. Maça giderken ayrılan eşyalar yola çıkar: canlı çıkınca üstündekilerle birlikte döner,
    /// ölünce kaybolur. Oyun maçın ortasında kapanırsa yola çıkanlar sandığa geri gelir. Base'in deposu bu değildir (Stash).
    /// </summary>
    public sealed class Vault
    {
        private readonly ItemsSettings _settings;
        private readonly List<ItemSettings> _items = new List<ItemSettings>(), _packed = new List<ItemSettings>(), _away = new List<ItemSettings>();
        private readonly SortedDictionary<string, int> _resources = new SortedDictionary<string, int>(StringComparer.Ordinal);

        public Vault(ItemsSettings settings) => _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public IReadOnlyList<ItemSettings> Items => _items;
        /// <summary>Sıradaki maça götürülecekler.</summary>
        public IReadOnlyList<ItemSettings> Packed => _packed;
        /// <summary>Süren maça götürülenler.</summary>
        public IReadOnlyList<ItemSettings> Away => _away;
        /// <summary>Haritadan çıkarılan kaynaklar; maçta harcanamaz.</summary>
        public IReadOnlyDictionary<string, int> Resources => _resources;

        /// <summary>Eşyayı sıradaki maç için ayırır. Çantaya sığmayacak kadar çok şey ayrılamaz.</summary>
        public bool Pack(int index)
        {
            if (index < 0 || index >= _items.Count) return false;
            _packed.Add(_items[index]);
            if (!PackedFits()) { _packed.RemoveAt(_packed.Count - 1); return false; }
            _items.RemoveAt(index);
            return true;
        }

        public bool Unpack(int index)
        {
            if (index < 0 || index >= _packed.Count) return false;
            _items.Add(_packed[index]);
            _packed.RemoveAt(index);
            return true;
        }

        private bool PackedFits()
        {
            var bag = new Inventory(_settings, NoMaterials.Instance);
            foreach (ItemSettings item in _packed) if (!Give(bag, item)) return false;
            return true;
        }

        /// <summary>Boş yuvası varsa takar, yoksa çantaya koyar.</summary>
        private static bool Give(Inventory to, ItemSettings item)
        {
            int slot = to.AutoSlot(item, 0);
            if (slot < 0 || to.Slots[slot] != null) return to.Add(item);
            to.SetSlot(slot, item);
            return true;
        }

        /// <summary>Maç başladı: oyuncunun üstünde yalnız iksirleri ve ayrılanlar olur.</summary>
        public void Depart(Inventory to)
        {
            for (int i = to.Bag.Count - 1; i >= 0; i--) if (!to.Bag[i].IsFlask) to.Remove(i);
            for (int i = 0; i < to.Slots.Count; i++) if (to.Slots[i] != null && !to.Slots[i].IsFlask) to.SetSlot(i, null);
            foreach (ItemSettings item in _packed) if (!Give(to, item)) throw new InvalidOperationException("Ayrılan eşya çantaya sığmadı: " + item.Id);
            _away.AddRange(_packed);
            _packed.Clear();
        }

        /// <summary>Canlı çıktı: üstündeki her şey sandığa girer. İksirler her maçta yenidir, saklanmaz.</summary>
        /// <returns>Çıkarılan eşyalar.</returns>
        public List<ItemSettings> Extract(Inventory from)
        {
            List<ItemSettings> found = Carried(from);
            _items.AddRange(found);
            _away.Clear();
            return found;
        }

        /// <summary>Öldü ya da maçı bıraktı: götürdükleri de kaybolur.</summary>
        public void Lose() => _away.Clear();

        public void AddResource(string id, int count)
        {
            if (count <= 0) return;
            _resources.TryGetValue(id, out int now);
            _resources[id] = now + count;
        }

        public static List<ItemSettings> Carried(Inventory from)
        {
            var all = new List<ItemSettings>();
            foreach (ItemSettings item in from.Slots) if (item != null && !item.IsFlask) all.Add(item);
            foreach (ItemSettings item in from.Bag) if (!item.IsFlask) all.Add(item);
            return all;
        }

        // ---- Kayıt ----
        // Eşya sıra numarasıyla değil kimliğiyle yazılır: kataloğa yeni eşya eklenince eski kayıt bozulmaz.

        public string Save()
        {
            var text = new StringBuilder("sandik 1\n");
            foreach (ItemSettings item in _items) Write(text, 'e', item);
            foreach (ItemSettings item in _packed) Write(text, 'a', item);
            foreach (ItemSettings item in _away) Write(text, 'y', item);
            foreach (KeyValuePair<string, int> r in _resources) text.Append("k ").Append(r.Key).Append(' ').Append(r.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
            return text.ToString();
        }

        private static void Write(StringBuilder text, char what, ItemSettings item) =>
            text.Append(what).Append(' ').Append(item.Template.Id).Append(' ').Append(((int)item.Tier).ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(item.RollSeed.ToString(CultureInfo.InvariantCulture)).Append('\n');

        /// <summary>Kaydı okur. Artık var olmayan eşya ve bozuk satır atlanır. Yarım kalan maçın eşyaları sandığa döner.</summary>
        public static Vault Load(ItemsSettings settings, string text)
        {
            var vault = new Vault(settings);
            foreach (string line in (text ?? "").Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length == 3 && p[0] == "k")
                {
                    if (int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out int count)) vault.AddResource(p[1], count);
                    continue;
                }
                if (p.Length != 4 || p[0] != "e" && p[0] != "a" && p[0] != "y") continue;
                ItemSettings item = settings.Find(p[1]);
                if (item == null || item.IsFlask || !int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out int tier) || tier > (int)Rarity.Unique
                    || !int.TryParse(p[3], NumberStyles.None, CultureInfo.InvariantCulture, out int seed) || seed >= ModifierSettings.SeedLimit) continue;
                item = settings.Modifiers.Create(item, (Rarity)tier, seed);
                vault._items.Add(item);
                if (p[0] == "a") vault.Pack(vault._items.Count - 1);
            }
            return vault;
        }

        private sealed class NoMaterials : IMaterials
        {
            public static readonly NoMaterials Instance = new NoMaterials();
            public int Wood => 0;
            public int Stone => 0;
            public int Gold => 0;
            public void Spend(int wood, int stone, int gold) { }
            public int Kinds => 0;
            public int Carried(int kind) => 0;
            public int Room(int kind) => 0;
            public void Carry(int kind, int change) { }
        }
    }
}
