using System;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Online.Sim;

namespace RitimOyunu.Game.Online.Tests
{
    /// <summary>Odanın ortak dünyasının paketi.</summary>
    [TestFixture]
    public sealed class WorldStateTests
    {
        private static WorldState Sample()
        {
            var s = new WorldState { Revision = 9, HasBase = true, IsDone = true, IsWorking = true, IsBesieged = true, Owner = 2, X = 1384, Y = 1491, Level = 2, Capacity = 35, Progress = 412, Health = 1650 };
            s.Walls.Add((3, 14, false, 499.2f)); s.Walls.Add((4, 14, true, 250));
            s.Stash.Add(new SlotState { Kind = 1, Count = 50 }); s.Stash.Add(new SlotState { Kind = -1, Count = 50000001 });
            var p = new PileState { Id = 3, X = 5, Y = 6, IsChest = true, IsLocked = true }; p.Slots.Add(new SlotState { Kind = 0, Count = 20 }); s.Piles.Add(p);
            s.Nodes.Add((7, 2)); s.Nodes.Add((1900, 437));
            s.Mines.Add((1900, 12, 1)); s.Mines.Add((12, 0, 0.5f));
            s.Trees.Add((20000, 90)); s.Trees.Add((3, 359.9f));
            return s;
        }

        private static PacketReader Open(byte[] data, int length)
        {
            var r = new PacketReader(); r.Open(data, length);
            Assert.AreEqual((int)PacketKind.World, r.Byte());
            return r;
        }

        [Test]
        public void WorldSurvivesTheTrip()
        {
            var w = new PacketWriter();
            Codec.WriteWorld(w, Sample());
            PacketReader r = Open(w.Data, w.Length);
            WorldState s = Codec.ReadWorld(r);
            Assert.AreEqual(0, r.Left);
            Assert.IsTrue(s.Revision == 9 && s.HasBase && !s.IsLost && s.IsDone && s.IsWorking && s.IsBesieged && s.Owner == 2 && s.X == 1384 && s.Y == 1491);
            Assert.IsTrue(s.Level == 2 && s.Capacity == 35 && s.Progress == 412 && s.Health == 1650);
            Assert.AreEqual((3, 14, false, 500f), s.Walls[0]); // can yukarı yuvarlanır: yaşayan parça 0 görünmez
            Assert.AreEqual((4, 14, true, 250f), s.Walls[1]);
            Assert.IsTrue(s.Stash[0].Kind == 1 && s.Stash[0].Count == 50 && s.Stash[1].Kind == -1 && s.Stash[1].Count == 50000001);
            Assert.IsTrue(s.Piles[0].Id == 3 && s.Piles[0].IsChest && s.Piles[0].IsLocked && s.Piles[0].Slots[0].Count == 20);
            Assert.AreEqual((1900, 437), s.Nodes[1]);
            Assert.AreEqual((12, 0, 0.5f), s.Mines[1]);
            Assert.AreEqual((20000, 90f), s.Trees[0]);
            Assert.AreEqual((3, 0f), s.Trees[1]);
        }

        [Test]
        public void OnlyAChangeMakesANewRevision()
        {
            var feed = new WorldFeed();
            WorldState s = Sample();
            Assert.IsTrue(feed.Offer(s));
            Assert.AreEqual(1, feed.Revision);
            Assert.IsFalse(feed.Offer(Sample()));
            s = Sample(); s.Nodes.Clear();
            Assert.IsTrue(feed.Offer(s));
            Assert.AreEqual(2, feed.Revision);
            WorldState back = Codec.ReadWorld(Open(feed.Data, feed.Data.Length));
            Assert.IsTrue(back.Revision == 2 && back.Nodes.Count == 0);
            Assert.IsFalse(feed.Offer(s));
        }

        [Test]
        public void BrokenWorldIsRefusedQuietly()
        {
            var w = new PacketWriter();
            Codec.WriteWorld(w, Sample());
            var random = new Random(5);
            for (int i = 0; i < 4000; i++)
            {
                byte[] data = w.Data.Take(w.Length).ToArray();
                for (int k = random.Next(1, 6); k > 0; k--) data[random.Next(1, data.Length)] = (byte)random.Next(256);
                PacketReader r = Open(data, random.Next(2) == 0 ? data.Length : random.Next(1, data.Length));
                try { Codec.ReadWorld(r); } catch (PacketException) { }
            }
        }
    }
}
