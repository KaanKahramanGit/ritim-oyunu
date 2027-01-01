using System.Linq;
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

            public Rig(int bag = 24)
            {
                Settings = new ItemsSettings { BagSize = bag };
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
            var rig = new Rig(1);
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
    }
}
