using NUnit.Framework;
using RitimOyunu.Game.Esya.Sim;

namespace RitimOyunu.Game.Esya.Tests
{
    [TestFixture]
    public sealed class GroundItemTests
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

        private static ItemSim Sim(out ItemsSettings settings, int bag = 24)
        {
            settings = new ItemsSettings { BagSize = bag, BagColumns = 2 };
            var sim = new ItemSim(settings);
            sim.AddPlayer(new NoMaterials());
            return sim;
        }

        private static ItemEvent Do(ItemSim sim, ItemAction action, int index = 0, int hand = 0)
        {
            Assert.IsTrue(sim.Submit(new ItemCommand(sim.Tick, 0, action, index, hand)));
            sim.Step();
            return sim.Events[0];
        }

        [Test]
        public void HandDropLeavesTheHandEmptyAndReportsTheItem()
        {
            ItemSim sim = Sim(out ItemsSettings settings);
            sim.GiveToHand(0, 1, settings.Find("kinli-kilic"));
            ItemEvent done = Do(sim, ItemAction.DropHand, 0, 1);
            Assert.AreEqual(ItemResult.Done, done.Result);
            Assert.AreEqual("kinli-kilic", done.Item.Id);
            Assert.IsTrue(sim.Players[0].Hands[1] == null);
            Assert.AreEqual(ItemResult.NotAllowed, Do(sim, ItemAction.DropHand, 0, 1).Result);
        }

        [Test]
        public void HandCannotBeDroppedInFight()
        {
            ItemSim sim = Sim(out ItemsSettings settings);
            sim.GiveToHand(0, 0, settings.Find("kinli-kilic"));
            sim.SetState(0, true, false);
            Assert.AreEqual(ItemResult.InFight, Do(sim, ItemAction.DropHand).Result);
            Assert.AreEqual("kinli-kilic", sim.Players[0].Hands[0].Id);
        }

        [Test]
        public void PickUpFillsTheEmptyHandFirstThenTheBag()
        {
            ItemSim sim = Sim(out ItemsSettings settings, 6); // yalnız bir balta sığar
            Assert.IsTrue(sim.PickUp(0, 0, settings.Find("kinli-kilic"), out bool hand));
            Assert.IsTrue(hand);
            Assert.IsTrue(sim.PickUp(0, 0, settings.Find("donen-balta"), out hand));
            Assert.IsFalse(hand);
            Assert.IsFalse(sim.PickUp(0, 0, settings.Find("kor-cekici"), out hand));
            Assert.AreEqual("kinli-kilic", sim.Players[0].Hands[0].Id);
            Assert.AreEqual(1, sim.Players[0].Bag.Count);
        }

        [Test]
        public void PickUpInFightAndToolsGoToTheBag()
        {
            ItemSim sim = Sim(out ItemsSettings settings);
            Assert.IsTrue(sim.PickUp(0, 0, settings.Find("fener"), out bool hand));
            Assert.IsFalse(hand);
            sim.SetState(0, true, false);
            Assert.IsTrue(sim.PickUp(0, 0, settings.Find("kinli-kilic"), out hand));
            Assert.IsFalse(hand);
            Assert.AreEqual(2, sim.Players[0].Bag.Count);
        }

        [Test]
        public void DroppedGearKeepsItsModsAndFlasksStay()
        {
            ItemSim sim = Sim(out ItemsSettings settings);
            Assert.IsTrue(sim.GiveLoot(0, settings.Find("yakut"), Rarity.Rare));
            Do(sim, ItemAction.Equip, 0, (int)GearSlot.RingA);
            ItemSettings ring = Do(sim, ItemAction.DropHand, 0, (int)GearSlot.RingA).Item;
            Assert.IsTrue(sim.Players[0].Slots[(int)GearSlot.RingA] == null);
            Assert.AreEqual(0, sim.Players[0].Bag.Count);
            Assert.IsTrue(sim.PickUp(0, 0, ring, out bool hand));
            Assert.IsFalse(hand);
            Assert.IsTrue(sim.Players[0].Bag[0] == ring && ring.Tier == Rarity.Rare && ring.Mods.Count >= 3);
            Assert.IsTrue(sim.GiveToSlot(0, (int)GearSlot.Health, settings.Find("can-iksiri")));
            Assert.AreEqual(ItemResult.NotAllowed, Do(sim, ItemAction.DropHand, 0, (int)GearSlot.Health).Result);
        }

        [Test]
        public void DroppedItemsDoNotOverlapAndTheNearestIsFound()
        {
            Sim(out ItemsSettings settings);
            var ground = new GroundItems();
            for (int i = 0; i < 20; i++) ground.Drop(settings.Items[i], 10, 10, 2);
            for (int i = 0; i < 20; i++)
                for (int j = 0; j < i; j++)
                {
                    double a = ground.Items[i].X - ground.Items[j].X, b = ground.Items[i].Y - ground.Items[j].Y;
                    Assert.Greater(a * a + b * b, 3.5);
                }
            GroundItem near = ground.Nearest(10, 10, 3);
            Assert.AreEqual(settings.Items[0].Id, near.Item.Id);
            Assert.IsTrue(ground.Remove(near));
            Assert.IsFalse(ground.Remove(near));
            Assert.IsTrue(ground.Nearest(500, 500, 3) == null);
        }

        [Test]
        public void DropLooksForFreeGround()
        {
            Sim(out ItemsSettings settings);
            var ground = new GroundItems();
            ground.Drop(settings.Items[0], 0, 0, 2);
            GroundItem second = ground.Drop(settings.Items[1], 0, 0, 2, (x, y) => x < 0);
            Assert.Less(second.X, 0);
        }
    }
}
