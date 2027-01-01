using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Esya.Sim;

namespace RitimOyunu.Game.Esya.Tests
{
    [TestFixture]
    public sealed class VaultTests
    {
        private sealed class NoMaterials : IMaterials
        {
            public int Wood => 0;
            public int Stone => 0;
            public int Gold => 0;
            public void Spend(int wood, int stone, int gold) { }
            public int Kinds => 0;
            public int Carried(int kind) => 0;
            public int Room(int kind) => 0;
            public void Carry(int kind, int change) { }
        }

        private static string Names(System.Collections.Generic.IEnumerable<ItemSettings> items) => string.Join(" ", items.Select(i => i.Id + ":" + (int)i.Tier + ":" + i.RollSeed).OrderBy(n => n, System.StringComparer.Ordinal));

        private static Inventory Player(ItemsSettings set, out ItemSim sim)
        {
            sim = new ItemSim(set, 7);
            return sim.AddPlayer(new NoMaterials());
        }

        private static Vault Filled(ItemsSettings set)
        {
            Inventory from = Player(set, out ItemSim sim);
            ItemSettings[] weapons = set.Items.Where(i => i.IsWeapon).Take(3).ToArray();
            sim.GiveToHand(0, 0, set.Modifiers.Create(weapons[0], Rarity.Rare, 1234));
            Assert.IsTrue(sim.Give(0, set.Modifiers.Create(weapons[1], Rarity.Magic, 9)));
            Assert.IsTrue(sim.Give(0, weapons[2]));
            var vault = new Vault(set);
            Assert.AreEqual(3, vault.Extract(from).Count);
            return vault;
        }

        [Test]
        public void SavedItemsComeBackTheSameWithTheirMods()
        {
            var set = new ItemsSettings();
            Vault vault = Filled(set);
            vault.AddResource("odun", 40);
            vault.AddResource("odun", 2);
            Assert.IsTrue(vault.Pack(0));
            Vault back = Vault.Load(set, vault.Save());
            Assert.AreEqual(Names(vault.Items), Names(back.Items));
            Assert.AreEqual(Names(vault.Packed), Names(back.Packed));
            Assert.AreEqual(42, back.Resources["odun"]);
            string Mods(ItemSettings i) => string.Join(",", i.Mods.Select(m => m.Stat + "" + m.Value));
            Assert.AreEqual(Mods(vault.Packed[0]), Mods(back.Packed[0]));
            Assert.IsTrue(back.Packed[0].Mods.Count >= 3);
        }

        [Test]
        public void TakenItemsReturnOnlyWithTheSurvivor()
        {
            var set = new ItemsSettings();
            Vault vault = Filled(set);
            string all = Names(vault.Items);
            vault.Pack(0);
            vault.Pack(0);
            Inventory player = Player(set, out _);
            vault.Depart(player);
            Assert.AreEqual(1, vault.Items.Count);
            Assert.AreEqual(2, vault.Away.Count);
            Assert.AreEqual(2, Vault.Carried(player).Count);
            Assert.IsTrue(player.Hands[0] != null && player.Hands[1] != null); // İkisi de ele geldi
            vault.Extract(player);
            Assert.AreEqual(all, Names(vault.Items));
            Assert.AreEqual(0, vault.Away.Count);

            vault.Pack(0);
            vault.Pack(0);
            vault.Depart(Player(set, out _));
            vault.Lose();
            Assert.AreEqual(1, vault.Items.Count);
            Assert.AreEqual(1, Vault.Load(set, vault.Save()).Items.Count);
        }

        [Test]
        public void AnInterruptedMatchGivesTheItemsBack()
        {
            var set = new ItemsSettings();
            Vault vault = Filled(set);
            string all = Names(vault.Items);
            vault.Pack(1);
            vault.Depart(Player(set, out _));
            Assert.AreEqual(all, Names(Vault.Load(set, vault.Save()).Items));
        }

        [Test]
        public void OnlyWhatFitsCanBePackedAndBrokenLinesAreSkipped()
        {
            var set = new ItemsSettings();
            var vault = new Vault(set);
            string id = set.Items.First(i => i.IsWeapon).Id;
            string text = string.Concat(Enumerable.Repeat("e " + id + " 0 0\n", 200));
            vault = Vault.Load(set, "sandik 1\n" + text + "e yok-boyle 0 0\ne " + id + " 9 0\nbozuk\nk odun eksi\n");
            Assert.AreEqual(200, vault.Items.Count);
            int packed = 0;
            while (vault.Pack(0)) packed++;
            Assert.IsTrue(packed >= 2 && packed < 200);
            Assert.AreEqual(200, vault.Items.Count + vault.Packed.Count);
            vault.Depart(Player(set, out _)); // Sığdığı için fırlatmaz
            Assert.AreEqual(packed, vault.Away.Count);
            Assert.AreEqual(0, Vault.Load(set, null).Items.Count);
        }
    }
}
