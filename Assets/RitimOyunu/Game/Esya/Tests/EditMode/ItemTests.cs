using System.Linq;
using RitimOyunu.Game.Combat.Sim;
using NUnit.Framework;
using RitimOyunu.Game.Esya.Sim;

namespace RitimOyunu.Game.Esya.Tests
{
    [TestFixture]
    public sealed class ItemTests
    {
        private sealed class Materials : IMaterials
        {
            public int Wood { get; set; }
            public int Stone { get; set; }
            public int Gold { get; set; } = 1000;
            public void Spend(int wood, int stone, int gold) { Wood -= wood; Stone -= stone; Gold -= gold; }

            // Tür 0: sınırsız, tür 1: altın gibi sınırlı
            public readonly int[] Bag = new int[2];
            public int Kinds => 2;
            public int Carried(int kind) => Bag[kind];
            public int Room(int kind) => kind == 1 ? 50 - Bag[1] : 100000;
            public void Carry(int kind, int change) => Bag[kind] += change;
        }

        private sealed class Rig
        {
            public readonly ItemsSettings Settings;
            public readonly ItemSim Sim;
            public readonly Materials Materials = new Materials();
            public readonly Inventory Player;

            public Rig(int bag = 60, int columns = 12)
            {
                Settings = new ItemsSettings { BagSize = bag, BagColumns = columns };
                Sim = new ItemSim(Settings);
                Player = Sim.AddPlayer(Materials);
            }

            public ItemSettings Item(string id) => Settings.Find(id);
            public ItemResult Do(ItemAction action, int index = 0, int hand = 0)
            {
                Assert.IsTrue(Sim.Submit(new ItemCommand(Sim.Tick, 0, action, index, hand)));
                Sim.Step();
                return Sim.Events[0].Result;
            }
            public int Recipe(string id) => System.Array.IndexOf(Settings.Items, Item(id));
        }

        [Test]
        public void TierCountsAndUniqueValuesHoldAcrossTheCatalogue()
        {
            var settings = new ItemsSettings();
            var rolls = settings.Modifiers;
            foreach (var item in settings.Items)
            {
                var unique = rolls.Create(item, Rarity.Unique, 999);
                if (!item.CanRoll)
                {
                    Assert.AreEqual(Rarity.Normal, unique.Tier);
                    Assert.AreEqual(0, unique.Mods.Count);
                    continue;
                }
                Assert.AreEqual(4, unique.Mods.Count);
                Assert.IsTrue(unique.Mods.SequenceEqual(rolls.Create(item, Rarity.Unique, 1).Mods));
                if (item.IsUnique)
                {
                    Assert.IsTrue(unique.Mods.SequenceEqual(rolls.Create(item, Rarity.Magic, 77).Mods));
                    continue;
                }
                Assert.AreEqual(0, rolls.Create(item, Rarity.Normal, 28).Mods.Count);
                Assert.AreEqual(2, rolls.Create(item, Rarity.Magic, 28).Mods.Count);
                var sizes = new System.Collections.Generic.HashSet<int>();
                for (ushort seed = 0; seed < 128; seed++)
                {
                    var rare = rolls.Create(item, Rarity.Rare, seed);
                    sizes.Add(rare.Mods.Count);
                    Assert.IsTrue(rare.ModTotals.All(t => t.Count <= rolls.MaxStack));
                    Assert.AreEqual(rare.Mods.Count, rare.ModTotals.Sum(t => t.Count));
                    Assert.AreEqual(rare.Mods.Sum(m => m.Value), rare.ModTotals.Sum(t => t.Sum.Value));
                    Assert.IsTrue(rare.Mods.All(m => !m.IsPerfect));
                    Assert.IsTrue(rare.Mods.All(m => m.Value > 0));
                    Assert.IsTrue(rare.Mods.SequenceEqual(settings.Decode(settings.Encode(rare)).Mods));
                }
                Assert.IsTrue(sizes.SetEquals(new[] { 3, 4, 5, 6 }));
                Assert.AreEqual(Rarity.Normal, item.Tier);
                Assert.AreEqual(0, item.Mods.Count);
            }
        }

        [Test]
        public void RingCopiesSurviveEquippingAndTheftWithoutRerolling()
        {
            var r = new Rig();
            var ring = r.Item("yakut");
            r.Sim.GiveLoot(0, ring, Rarity.Magic);
            r.Sim.GiveLoot(0, ring, Rarity.Rare);
            var first = r.Player.Bag[0];
            var second = r.Player.Bag[1];
            Assert.AreEqual(2, first.Mods.Count);
            Assert.GreaterOrEqual(second.Mods.Count, 3);
            int slot = (int)GearSlot.RingA;
            r.Do(ItemAction.Equip, 0, slot);
            r.Do(ItemAction.Equip, 0, slot);
            Assert.AreEqual(second, r.Player.Slots[slot]);
            Assert.AreEqual(first, r.Player.Bag[0]);
            r.Do(ItemAction.Unequip, 0, slot);
            var stolen = r.Sim.Take(0, 1);
            int code = r.Settings.Encode(stolen);
            Assert.AreEqual(code, (code * 16 + 3) / 16);
            var received = r.Settings.Decode(code);
            Assert.AreEqual(Rarity.Rare, received.Tier);
            Assert.IsTrue(second.Mods.SequenceEqual(received.Mods));
            Assert.IsTrue(r.Settings.Decode(int.MaxValue) == null);
        }

        [Test]
        public void EquippedStatsIncludeOnlyTheActiveWeaponAndValidSlots()
        {
            var r = new Rig();
            var blade = r.Settings.Modifiers.Create(r.Item("kinli-kilic"), Rarity.Unique, 0);
            var boots = r.Settings.Modifiers.Create(r.Item("kaya-cizme"), Rarity.Unique, 0);
            r.Sim.GiveToHand(0, 1, blade);
            r.Sim.GiveToSlot(0, (int)GearSlot.Boots, boots);
            var gear = new GearLoadout(r.Settings, r.Player);
            var stats = new FighterStats();
            gear.Apply(stats, 0, null);
            Assert.AreEqual(1, stats.MeleeDamage, 1e-8);
            Assert.IsTrue(stats.MoveSpeed > 1);
            stats = new FighterStats();
            var other = new GearLoadout(r.Settings, gear.Codes);
            other.Apply(stats, 1, blade.Weapon);
            Assert.IsTrue(stats.MeleeDamage > 1);
            Assert.IsTrue(stats.MoveSpeed > 1);
            var bad = gear.Codes.ToArray();
            bad[(int)GearSlot.Boots] = r.Settings.Encode(blade);
            stats = new FighterStats();
            new GearLoadout(r.Settings, bad).Apply(stats, 1, null);
            Assert.AreEqual(1, stats.MeleeDamage, 1e-8);
            Assert.AreEqual(1, stats.MoveSpeed, 1e-8);
            r.Do(ItemAction.Unequip, hand: (int)GearSlot.Boots);
            stats = new FighterStats();
            new GearLoadout(r.Settings, r.Player).Apply(stats, 0, null);
            Assert.AreEqual(1, stats.MoveSpeed, 1e-8);
        }

        [Test]
        public void FoundWeaponsUseConfiguredChancesAndPreserveTheBaseWeapon()
        {
            var r = new Rig();
            r.Settings.Modifiers.MagicChance = 100;
            r.Settings.Modifiers.RareChance = r.Settings.Modifiers.UniqueChance = 0;
            Assert.IsTrue(r.Sim.GiveLoot(0, r.Item("kinli-kilic")));
            var item = r.Player.Bag.Single();
            Assert.AreEqual(Rarity.Magic, item.Tier);
            Assert.AreEqual(2, item.Mods.Count);
            Assert.AreEqual(r.Item("kinli-kilic").Weapon, item.Weapon);
        }

        [Test]
        public void MovesKeepHolesAndRejectOverlapsAndRowWrap()
        {
            var r = new Rig(12, 4);
            r.Sim.Give(0, r.Item("kaya-zirh"));
            r.Sim.Give(0, r.Item("yakut"));
            Assert.AreEqual(2, r.Player.Cell(1));
            ItemResult Move(int cell)
            {
                r.Sim.Submit(new ItemCommand(r.Sim.Tick, 0, ItemAction.Move, cell: cell));
                r.Sim.Step();
                return r.Sim.Events[0].Result;
            }
            Assert.AreEqual(ItemResult.BagFull, Move(1));
            Assert.AreEqual(ItemResult.BagFull, Move(3));
            Assert.AreEqual(ItemResult.BagFull, Move(4));
            Assert.AreEqual(0, r.Player.Cell(0));
            r.Do(ItemAction.Drop, 1);
            Assert.AreEqual(ItemResult.Done, Move(1));
            r.Sim.Give(0, r.Item("safir"));
            Assert.AreEqual(0, r.Player.Cell(1));
        }

        [Test]
        public void FailedSwapCannotDestroyEquipmentAndStaleInputCannotMoveAnotherItem()
        {
            var r = new Rig(6, 2);
            var axe = r.Item("donen-balta");
            r.Sim.GiveToHand(0, 0, axe);
            r.Sim.Give(0, r.Item("kinli-kilic"));
            r.Sim.Give(0, r.Item("yakut"));
            Assert.AreEqual(ItemResult.BagFull, r.Do(ItemAction.Equip));
            Assert.AreEqual(axe, r.Player.Hands[0]);
            Assert.AreEqual(2, r.Player.Bag.Count);
            r.Sim.Submit(new ItemCommand(r.Sim.Tick, 0, ItemAction.Drop, revision: r.Player.Revision));
            r.Sim.Take(0, 0);
            r.Sim.Step();
            Assert.AreEqual(ItemResult.NotAllowed, r.Sim.Events[0].Result);
            Assert.AreEqual("yakut", r.Player.Bag[0].Id);
        }

        [Test]
        public void EachRingUsesAFreeSlotAndReturnsToTheChosenCell()
        {
            var r = new Rig();
            foreach (string id in new[] { "yakut", "safir" })
            {
                ItemSettings item = r.Item(id);
                r.Sim.Give(0, item);
                Assert.AreEqual(ItemResult.NotAllowed, r.Do(ItemAction.Equip, 0, (int)GearSlot.Helmet));
                Assert.AreEqual(ItemResult.Done, r.Do(ItemAction.Equip, 0, r.Player.AutoSlot(item, 0)));
            }
            Assert.AreEqual("safir", r.Player.Slots[(int)GearSlot.RingB].Id);
            int a = (int)GearSlot.RingA;
            Assert.AreEqual(ItemResult.Done, r.Do(ItemAction.SwapSlots, (int)GearSlot.RingB, a));
            r.Sim.Submit(new ItemCommand(r.Sim.Tick, 0, ItemAction.Unequip, hand: a, cell: 59));
            r.Sim.Step();
            Assert.AreEqual("safir", r.Player.Bag[0].Id);
            Assert.AreEqual(59, r.Player.Cell(0));
        }

        [Test]
        public void PersonalFlasksStayWithTheirOwnerAndOnlyFitTheirOwnSlot()
        {
            var r = new Rig();
            var flask = r.Item("mana-iksiri");
            r.Sim.Give(0, flask);
            Assert.AreEqual(ItemResult.NotAllowed, r.Do(ItemAction.Drop));
            Assert.IsTrue(r.Sim.Take(0, .5) == null);
            Assert.AreEqual(ItemResult.NotAllowed, r.Do(ItemAction.Equip, 0, (int)GearSlot.Health));
            Assert.AreEqual(ItemResult.Done, r.Do(ItemAction.Equip, 0, (int)GearSlot.Mana));
        }

        [Test]
        public void EquipSwapsWithTheHand()
        {
            var rig = new Rig();
            rig.Sim.Give(0, rig.Item("kinli-kilic"));
            rig.Sim.Give(0, rig.Item("donen-balta"));
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Equip, 0, 0));
            Assert.AreEqual(1, rig.Player.Bag.Count);
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Equip, 0, 0));
            Assert.AreEqual("donen-balta", rig.Player.Hands[0].Id);
            Assert.AreEqual("kinli-kilic", rig.Player.Bag[0].Id);
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Unequip));
            Assert.IsTrue(rig.Player.Hands[0] == null);
            Assert.AreEqual(2, rig.Player.Bag.Count);
        }

        [Test]
        public void HandsCannotChangeInFight()
        {
            var rig = new Rig();
            rig.Sim.Give(0, rig.Item("kinli-kilic"));
            rig.Sim.SetState(0, true, false);
            Assert.AreEqual(ItemResult.InFight, rig.Do(ItemAction.Equip));
            Assert.IsTrue(rig.Player.Hands[0] == null);
        }

        [Test]
        public void ToolsThatAreNotWeaponsStayInTheBagAndWorkThere()
        {
            var rig = new Rig();
            rig.Sim.Give(0, rig.Item("olta"));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Equip));
            Assert.IsTrue(rig.Player.Has(ToolKind.Rod));
            Assert.IsFalse(rig.Player.Has(ToolKind.Lantern));
        }

        [Test]
        public void CraftNeedsBaseAndMaterialsAndPaysOnce()
        {
            var rig = new Rig();
            int lantern = rig.Recipe("fener");
            Assert.AreEqual(ItemResult.NotAtBase, rig.Do(ItemAction.Craft, lantern));
            rig.Sim.SetState(0, false, true);
            Assert.AreEqual(ItemResult.NoResources, rig.Do(ItemAction.Craft, lantern));
            rig.Materials.Wood = 7;
            rig.Materials.Stone = 14;
            Assert.AreEqual(ItemResult.Done, rig.Do(ItemAction.Craft, lantern));
            Assert.AreEqual(2, rig.Materials.Wood);
            Assert.AreEqual(4, rig.Materials.Stone);
            Assert.IsTrue(rig.Player.Has(ToolKind.Lantern));
        }

        [Test]
        public void FullBagRefuses()
        {
            var rig = new Rig(3, 1);
            Assert.IsTrue(rig.Sim.Give(0, rig.Item("kinli-kilic")));
            Assert.IsFalse(rig.Sim.Give(0, rig.Item("olta")));
            rig.Sim.SetState(0, false, true);
            rig.Materials.Wood = rig.Materials.Stone = 100;
            Assert.AreEqual(ItemResult.BagFull, rig.Do(ItemAction.Craft, rig.Recipe("olta")));
            Assert.AreEqual(ItemResult.BagFull, rig.Do(ItemAction.Forge));
            Assert.AreEqual(100, rig.Materials.Wood);
            rig.Do(ItemAction.Equip);
            rig.Sim.Give(0, rig.Item("olta"));
            Assert.AreEqual(ItemResult.BagFull, rig.Do(ItemAction.Unequip));
        }

        [Test]
        public void BadCommandsAreHarmless()
        {
            var rig = new Rig();
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Equip, 5));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Unequip, 0, 7));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Craft, -1));
            Assert.AreEqual(ItemResult.NotAllowed, rig.Do(ItemAction.Drop, 0));
            Assert.IsFalse(rig.Sim.Submit(new ItemCommand(rig.Sim.Tick + 1, 0, ItemAction.Drop)));
        }

        [Test]
        public void NoWeaponIsFasterThanHalfASecond()
        {
            foreach (ItemSettings item in new ItemsSettings().Items.Where(i => i.IsWeapon))
                Assert.GreaterOrEqual(item.Weapon.Windup, 0.5, item.Id);
        }

        [Test]
        public void RodTakesBetweenItsLimitsAndIsRepeatable()
        {
            var settings = new ItemsSettings();
            RodSim a = new RodSim(settings, 7), b = new RodSim(settings, 7);
            for (int fish = 0; fish < 10; fish++)
            {
                int ticks = 0;
                bool done;
                do
                {
                    ticks++;
                    done = a.Work(0, false);
                    Assert.AreEqual(done, b.Work(0, false));
                } while (!done && ticks < 6000);
                Assert.GreaterOrEqual(ticks, settings.FishMinTime * RodSim.TicksPerSecond - 1);
                Assert.LessOrEqual(ticks, settings.FishMaxTime * RodSim.TicksPerSecond + 1);
            }
        }

        [Test]
        public void LettingGoStartsTheRodOver()
        {
            var rod = new RodSim(new ItemsSettings(), 1);
            for (int i = 0; i < 80; i++) Assert.IsFalse(rod.Work(0, true));
            rod.Stop(0);
            for (int i = 0; i < 89; i++) Assert.IsFalse(rod.Work(0, true));
            Assert.IsTrue(rod.Work(0, true));
        }

        private static readonly WeaponClass[] WeaponClasses = { WeaponClass.Melee, WeaponClass.Ranged, WeaponClass.Magic, WeaponClass.Shield };

        [Test]
        public void EveryPoolFillsAnItemAndNoReductionReachesZero()
        {
            var rolls = new ModifierSettings();
            var reductions = new[] { ModStat.Guard, ModStat.Block, ModStat.VenomWard, ModStat.Fire, ModStat.Cold, ModStat.Lightning, ModStat.Cooldown, ModStat.ManaCost, ModStat.DodgeCost, ModStat.Steady };
            foreach (ModPool pool in rolls.Pools)
            {
                Assert.AreEqual(pool.Mods.Length, pool.Mods.Select(m => m.Stat).Distinct().Count());
                Assert.GreaterOrEqual(pool.Mods.Length, 4); // unique'in modları tekrar etmez
                foreach (ModRange m in pool.Mods)
                {
                    Assert.IsTrue(m.Weight > 0 && m.Min > 0 && m.Max >= m.Min, pool.Kind + " " + m.Stat);
                    if (reductions.Contains(m.Stat)) Assert.Less(m.Max * rolls.PerfectPower / 100 * rolls.MaxStack, 100, pool.Kind + " " + m.Stat);
                }
            }
            var settings = new ItemsSettings();
            foreach (ItemSettings item in settings.Items.Where(i => i.CanRoll)) Assert.AreEqual(item.Kind, rolls.PoolFor(item).Kind);
            CollectionAssert.AreEquivalent(WeaponClasses, settings.Items.Where(i => i.IsWeapon).Select(ModifierSettings.ClassOf).Distinct());
        }

        /// <summary>En iyi eşya çok nadirdir ama vardır: iki mod üçer kez.</summary>
        [Test]
        public void TwoFullStacksAreRareButExist()
        {
            var settings = new ItemsSettings();
            foreach (ItemSettings item in settings.Items.Where(i => i.CanRoll && !i.IsUnique && !i.IsWeapon || i.Id == "kinli-kilic"))
            {
                int full = 0;
                for (int seed = 0; seed < ModifierSettings.SeedLimit; seed++)
                    if (settings.Modifiers.Create(item, Rarity.Rare, seed).ModTotals.Count(t => t.Count == 3) == 2) full++;
                TestContext.WriteLine(item.Id + " " + full);
                Assert.IsTrue(full > 20 && full < ModifierSettings.SeedLimit / 100, item.Id + " " + full);
            }
        }

        [Test]
        public void OnlyFoundItemsCanHavePerfectModsAndTheySurviveTheTrip()
        {
            var settings = new ItemsSettings();
            ItemSettings boots = settings.Find("kaya-cizme");
            int perfect = 0, all = 0;
            for (int seed = 0; seed < 4000; seed++)
            {
                Assert.IsTrue(settings.Modifiers.Create(boots, Rarity.Rare, seed).Mods.All(m => !m.IsPerfect));
                ItemSettings found = settings.Modifiers.Create(boots, Rarity.Rare, seed | ModifierSettings.FoundBit);
                all += found.Mods.Count;
                perfect += found.Mods.Count(m => m.IsPerfect);
                int code = settings.Encode(found);
                Assert.IsTrue(code * 16 + 15 > 0); // aşırma bildirimi bu sayıyla gider
                Assert.IsTrue(found.Mods.SequenceEqual(settings.Decode((code * 16 + 15) / 16).Mods));
            }
            Assert.AreEqual(0.03, perfect / (double)all, 0.006);
        }

        [Test]
        public void EveryModChangesTheFighter()
        {
            var fields = typeof(FighterStats).GetFields();
            foreach (ModStat stat in System.Enum.GetValues(typeof(ModStat)))
            {
                var stats = new FighterStats();
                var plain = new FighterStats();
                new ItemMod(stat, 10).Apply(stats);
                Assert.IsTrue(fields.Any(f => !f.GetValue(stats).Equals(f.GetValue(plain))), stat.ToString());
            }
        }
    }
}
