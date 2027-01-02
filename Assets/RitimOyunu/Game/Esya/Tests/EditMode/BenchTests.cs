using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Esya.Sim;

namespace RitimOyunu.Game.Esya.Tests
{
    /// <summary>Tezgâh, blueprint, depo ve yağma.</summary>
    [TestFixture]
    public sealed class BenchTests
    {
        private sealed class Materials : IMaterials
        {
            public int Wood { get; set; } = 1000000;
            public int Stone { get; set; } = 1000000;
            public int Gold { get; set; } = 1000000;
            public void Spend(int wood, int stone, int gold) { Wood -= wood; Stone -= stone; Gold -= gold; }
            public readonly int[] Bag = new int[2];
            public int Kinds => 2;
            public int Carried(int kind) => Bag[kind];
            public int Room(int kind) => kind == 1 ? 50 - Bag[1] : 100000; // 1: altın
            public void Carry(int kind, int change) => Bag[kind] += change;
        }

        private sealed class Rig
        {
            public readonly ItemsSettings Settings = new ItemsSettings();
            public readonly ItemSim Sim;
            public readonly Materials Materials = new Materials();
            public readonly Inventory Player;
            public readonly Stash Stash = new Stash(10, 50);

            public Rig(int level = 0, uint seed = 3)
            {
                Sim = new ItemSim(Settings, seed);
                Player = Sim.AddPlayer(Materials);
                Sim.SetState(0, false, true);
                Sim.SetBase(0, Stash, level, false);
            }

            public ItemResult Do(ItemAction action, int index = 0)
            {
                Sim.Submit(new ItemCommand(Sim.Tick, 0, action, index));
                Sim.Step();
                return Sim.Events[0].Result;
            }

            public ItemSettings Forge()
            {
                Assert.AreEqual(ItemResult.Done, Do(ItemAction.Forge));
                ItemSettings item = Player.Bag[0];
                Do(ItemAction.Drop);
                return item;
            }
        }

        private static readonly string[] Starting = { "kinli-kilic", "ucleme-hanceri", "donen-balta", "kor-cekici" };

        [Test]
        public void OnlyTheFourStartingWeaponsAreOpenAndAllOfThemComeOut()
        {
            var rig = new Rig();
            CollectionAssertSame(Starting, rig.Player.Blueprints);
            var seen = new HashSet<string>();
            for (int i = 0; i < 200; i++) seen.Add(rig.Forge().Id);
            CollectionAssertSame(Starting, seen);
        }

        /// <summary>Odada bedeli oda sahibi harcar; eşya oyuncunun kendi çantasında yapılır.</summary>
        [Test]
        public void PaidForgeSpendsNothingHere()
        {
            var rig = new Rig();
            rig.Materials.Wood = rig.Materials.Stone = 0;
            Assert.AreEqual(ItemResult.NoResources, rig.Do(ItemAction.Forge));
            rig.Sim.Submit(new ItemCommand(rig.Sim.Tick, 0, ItemAction.Forge, isPaid: true));
            rig.Sim.Step();
            Assert.IsTrue(rig.Sim.Events[0].Result == ItemResult.Done && rig.Sim.Events[0].IsPaid);
            Assert.AreEqual(0, rig.Materials.Wood);
            Assert.IsTrue(rig.Sim.GiveAway(0, 0) != null && rig.Player.Bag.Count == 0);
        }

        [TestCase(0, Rarity.Normal)]
        [TestCase(1, Rarity.Magic)]
        [TestCase(2, Rarity.Rare)]
        [TestCase(3, Rarity.Rare)]
        public void TheLevelSetsTheRarityAndTheRarityTheMods(int level, Rarity rarity)
        {
            var rig = new Rig(level);
            for (int i = 0; i < 100; i++)
            {
                ItemSettings item = rig.Forge(); // Açık unique blueprint'i yok: 3. seviyede de sıradan silah çıkar
                Assert.IsTrue(rarity == Rarity.Normal ? item.Mods.Count == 0 : rarity == Rarity.Magic ? item.Mods.Count == 2 : item.Mods.Count >= 3 && item.Mods.Count <= 6);
                Assert.AreEqual(rarity, item.Tier);
            }
        }

        [Test]
        public void UniquesComeOnlyAtTheTopLevelAboutOnceInTwenty()
        {
            for (int level = 2; level <= 3; level++)
            {
                var rig = new Rig(level);
                Assert.IsTrue(rig.Sim.OpenBlueprint(0, "kanca"));
                int uniques = 0;
                for (int i = 0; i < 4000; i++) if (rig.Forge().Tier == Rarity.Unique) uniques++;
                if (level == 2) Assert.AreEqual(0, uniques);
                else Assert.IsTrue(uniques > 140 && uniques < 260, uniques.ToString());
            }
        }

        [Test]
        public void ExtractingWithAWeaponOpensItsBlueprintOnce()
        {
            var rig = new Rig();
            rig.Sim.Give(0, rig.Settings.Find("gemi-capasi"));
            rig.Sim.Give(0, rig.Settings.Find("kinli-kilic"));
            rig.Sim.Give(0, rig.Settings.Find("olta"));
            rig.Sim.GiveToHand(0, 1, rig.Settings.Find("kanca"));
            Assert.AreEqual("kanca gemi-capasi", string.Join(" ", rig.Sim.Extract(0).Select(i => i.Id)));
            Assert.AreEqual(0, rig.Sim.Extract(0).Count);
            Assert.AreEqual(6, rig.Player.Blueprints.Count);
        }

        [Test]
        public void ForgingPaysAndNeedsAFreeBase()
        {
            var rig = new Rig();
            rig.Forge();
            Assert.AreEqual(1000000 - rig.Settings.Bench.Wood, rig.Materials.Wood);
            Assert.AreEqual(1000000 - rig.Settings.Bench.Stone, rig.Materials.Stone);
            rig.Sim.SetBase(0, rig.Stash, 0, true);
            Assert.AreEqual(ItemResult.Besieged, rig.Do(ItemAction.Forge));
            rig.Sim.SetBase(0, rig.Stash, 0, false);
            rig.Materials.Stone = rig.Settings.Bench.Stone - 1;
            Assert.AreEqual(ItemResult.NoResources, rig.Do(ItemAction.Forge));
            rig.Sim.SetState(0, false, false);
            Assert.AreEqual(ItemResult.NotAtBase, rig.Do(ItemAction.Forge));
        }

        [Test]
        public void WeaponsCannotBeChosenAtTheBench()
        {
            var rig = new Rig();
            for (int i = 0; i < rig.Settings.Items.Length; i++)
                if (rig.Settings.Items[i].IsWeapon) Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Craft, i));
        }

        [Test]
        public void TheSameSeedForgesTheSameWeapons()
        {
            Rig a = new Rig(3, 9), b = new Rig(3, 9);
            for (int i = 0; i < 50; i++) Assert.AreEqual(a.Forge().Id, b.Forge().Id);
        }

        [Test]
        public void ResourcesAndEquipmentShareTheSlots()
        {
            var stash = new Stash(3, 50);
            Assert.AreEqual(70, stash.Add(0, 70));
            Assert.AreEqual(2, stash.Slots.Count);
            Assert.AreEqual(30, stash.Add(0, 30)); // Yarım yığını doldurur
            Assert.AreEqual(2, stash.Slots.Count);
            Assert.IsTrue(stash.Add(new ItemsSettings().Find("kinli-kilic")));
            Assert.AreEqual(0, stash.Add(1, 5));
            Assert.IsFalse(stash.Add(new ItemsSettings().Find("olta")));
            stash.Capacity = 4;
            Assert.AreEqual(50, stash.Add(1, 80));
            Assert.AreEqual(60, stash.Take(0, 60));
            Assert.AreEqual(40, stash.CountOf(0));
            Assert.AreEqual(40, stash.Take(0, 500));
            Assert.AreEqual(2, stash.Slots.Count);
        }

        [Test]
        public void StoringAndFetchingKeepsTheModsAndTheGoldLimit()
        {
            var rig = new Rig();
            ItemSettings made = rig.Settings.Modifiers.Create(rig.Settings.Find("kor-cekici"), Rarity.Rare, 11);
            rig.Sim.Give(0, made);
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Store));
            Assert.AreEqual(0, rig.Player.Bag.Count);
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Fetch));
            Assert.IsTrue(rig.Player.Bag[0] == made && made.Mods.Count >= 3);

            rig.Materials.Bag[0] = 20;
            rig.Materials.Bag[1] = 50;
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.StoreMaterials));
            Assert.AreEqual(0, rig.Materials.Bag[0] + rig.Materials.Bag[1]);
            rig.Materials.Bag[1] = 30;
            Assert.AreEqual(ItemResult.BagFull, rig.Do(ItemAction.Fetch, 1)); // Yalnız 20'si sığar
            Assert.AreEqual(50, rig.Materials.Bag[1]);
            Assert.AreEqual(30, rig.Stash.CountOf(1));
        }

        [Test]
        public void StashWorksOnlyAtTheBaseAndRefusesWhenFull()
        {
            var rig = new Rig();
            rig.Stash.Capacity = 1;
            rig.Sim.Give(0, rig.Settings.Find("olta"));
            rig.Sim.Give(0, rig.Settings.Find("fener"));
            rig.Do(ItemAction.Store);
            Assert.AreEqual(ItemResult.StashFull, rig.Do(ItemAction.Store));
            Assert.AreEqual(1, rig.Player.Bag.Count);
            rig.Sim.SetState(0, false, false);
            Assert.AreEqual(ItemResult.NotAtBase, rig.Do(ItemAction.Fetch));
            Assert.AreEqual(ItemResult.NotAtBase, rig.Do(ItemAction.StoreMaterials));
            rig.Sim.SetState(0, false, true);
            rig.Sim.SetBase(0, null, 0, false);
            Assert.AreEqual(ItemResult.NotAtBase, rig.Do(ItemAction.Fetch));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Store, 9));
        }

        [Test]
        public void OnlyTheTopBenchAsksForGold()
        {
            for (int level = 0; level < 4; level++)
            {
                var rig = new Rig(level);
                rig.Forge();
                Assert.AreEqual(level == 3 ? 999990 : 1000000, rig.Materials.Gold);
                rig.Materials.Gold = 9;
                Assert.AreEqual(level == 3 ? ItemResult.NoResources : ItemResult.Done, rig.Do(ItemAction.Forge));
            }
        }

        [Test]
        public void OneResourceCanBeStoredAlone()
        {
            var rig = new Rig();
            rig.Materials.Bag[0] = 900;
            rig.Materials.Bag[1] = 30;
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.StoreKind, 1));
            Assert.AreEqual(900, rig.Materials.Bag[0]);
            Assert.AreEqual(30, rig.Stash.CountOf(1));
            Assert.AreEqual(ItemResult.StashFull, rig.Do(ItemAction.StoreKind, 0));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.StoreKind, 7));
        }

        [Test]
        public void TheScarceResourceGoesIntoTheStashFirst()
        {
            var rig = new Rig();
            rig.Materials.Bag[0] = 900;
            rig.Materials.Bag[1] = 50;
            Assert.AreEqual(ItemResult.StashFull, rig.Do(ItemAction.StoreMaterials));
            Assert.AreEqual(50, rig.Stash.CountOf(1));
            Assert.AreEqual(450, rig.Stash.CountOf(0));
            Assert.AreEqual(450, rig.Materials.Bag[0]);
        }

        [Test]
        public void LootingTakesWhatFitsAndLeavesTheRest()
        {
            var rig = new Rig();
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Loot));
            var pile = new Stash(40, 50);
            pile.Add(1, 120);
            pile.Add(0, 30);
            pile.Add(rig.Settings.Find("kanca"));
            rig.Sim.SetPile(0, pile);
            Assert.AreEqual(ItemResult.BagFull, rig.Do(ItemAction.Loot));
            Assert.AreEqual(50, rig.Materials.Bag[1]);
            Assert.AreEqual(30, rig.Materials.Bag[0]);
            Assert.AreEqual("kanca", rig.Player.Bag[0].Id);
            Assert.AreEqual(70, pile.CountOf(1));
            rig.Materials.Bag[1] = 0;
            rig.Do(ItemAction.Loot);
            rig.Materials.Bag[1] = 0;
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Loot));
            Assert.IsTrue(pile.IsEmpty);
        }

        private static void CollectionAssertSame(IEnumerable<string> expected, IEnumerable<string> actual) =>
            Assert.AreEqual(string.Join(" ", expected.OrderBy(i => i, System.StringComparer.Ordinal)), string.Join(" ", actual.OrderBy(i => i, System.StringComparer.Ordinal)));

        [Test]
        public void FoundItemsNeedNoBlueprintAndComeInEveryKind()
        {
            var set = new ItemsSettings(); var open = new System.Collections.Generic.HashSet<string>(set.Bench.OpenFromStart); bool locked = false; var kinds = new System.Collections.Generic.HashSet<GearKind>(); var random = new System.Random(5);
            for (int i = 0; i < 400; i++)
            {
                System.Func<double> at = random.NextDouble;
                ItemSettings plain = Bench.Pick(set, Rarity.Magic, at), unique = Bench.Pick(set, Rarity.Unique, at);
                kinds.Add(plain.Kind); Assert.IsTrue(Bench.Pick(set, Rarity.Normal, at).IsWeapon); Assert.AreEqual(2, plain.Mods.Count); Assert.IsTrue(plain.Tier == Rarity.Magic); Assert.IsTrue(unique.Tier == Rarity.Unique);
                locked |= plain.IsWeapon && !open.Contains(plain.Id);
            }
            Assert.IsTrue(locked);
            Assert.AreEqual(8, kinds.Count);
        }

        /// <summary>Silahın yanında zırh ve takı da çıkar; tipler eşit şanslıdır. Modsuz kademede yalnız silah vardır.</summary>
        [Test]
        public void TheBenchMakesEveryKindEqually()
        {
            var rig = new Rig(1);
            var count = new Dictionary<GearKind, int>();
            for (int i = 0; i < 4000; i++)
            {
                ItemSettings item = rig.Forge();
                count[item.Kind] = count.TryGetValue(item.Kind, out int n) ? n + 1 : 1;
                if (item.IsWeapon) Assert.IsTrue(rig.Player.Blueprints.Contains(item.Id));
                Assert.IsTrue(item.Mods.All(m => !m.IsPerfect));
            }
            Assert.AreEqual(8, count.Count);
            Assert.IsTrue(count.Values.All(n => n > 380 && n < 620), string.Join(" ", count));
        }
    }
}
