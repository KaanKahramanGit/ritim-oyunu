using System;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Ganimet.Sim;

namespace RitimOyunu.Game.Ganimet.Tests
{
    [TestFixture]
    public sealed class LootTests
    {
        private const int Rolls = 200000;
        private static readonly LootSettings Settings = new LootSettings();

        private static Func<double> Dice(uint seed)
        {
            uint state = seed;
            return () => { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state / 4294967296.0; };
        }

        [Test]
        public void EveryRegionHasATierAndStartsAreEasy()
        {
            Assert.AreEqual(42, Settings.TierOfRegion.Length);
            Assert.IsTrue(Settings.TierOfRegion.All(t => t >= 1 && t <= LootSettings.MaxTier));
            for (int start = 1; start <= 6; start++) Assert.AreEqual(1, Loot.Tier(Settings, start)); // altı başlangıç kampı
        }

        [Test]
        public void UnknownRegionIsEasy()
        {
            Assert.AreEqual(1, Loot.Tier(Settings, -1));
            Assert.AreEqual(1, Loot.Tier(Settings, 255));
        }

        [Test]
        public void HarderPlacesHoldRicherGold()
        {
            for (int tier = 2; tier <= 5; tier++)
                Assert.GreaterOrEqual(Loot.GoldSize(Settings, tier), Loot.GoldSize(Settings, tier - 1));
            Assert.AreEqual(0, Loot.GoldSize(Settings, Loot.Tier(Settings, 0)));  // orta
            Assert.AreEqual(2, Loot.GoldSize(Settings, Loot.Tier(Settings, 41))); // Fırtına çukuru
        }

        [Test]
        public void EveryRarityRowAddsUpToHundred()
        {
            Assert.AreEqual(LootSettings.MaxTier, Settings.Rarity.Length);
            foreach (RarityRow r in Settings.Rarity) Assert.AreEqual(100, r.White + r.Blue + r.Rare + r.Unique, 0.001);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ChestFollowsItsTable(int tier)
        {
            Func<double> dice = Dice(7);
            int white = 0, blue = 0, rare = 0, unique = 0;
            for (int i = 0; i < Rolls; i++)
            {
                LootGrade g = Loot.Grade(Settings, tier, dice);
                if (g.IsUnique) unique++;
                else if (g.Mods == 3) rare++;
                else if (g.Mods == 2) blue++;
                else white++;
            }
            RarityRow row = Settings.Rarity[tier - 1];
            Assert.AreEqual(row.White, white * 100.0 / Rolls, 0.5);
            Assert.AreEqual(row.Blue, blue * 100.0 / Rolls, 0.5);
            Assert.AreEqual(row.Rare, rare * 100.0 / Rolls, 0.5);
            Assert.AreEqual(row.Unique, unique * 100.0 / Rolls, 0.5);
        }

        [Test]
        public void HighestRollNeverGivesAUniqueWhereThereIsNone()
        {
            Assert.IsFalse(Loot.Grade(Settings, 1, () => 0.9999999999).IsUnique);
            Assert.IsFalse(Loot.Grade(Settings, 2, () => 0.9999999999).IsUnique);
            Assert.IsTrue(Loot.Grade(Settings, 5, () => 0.9999999999).IsUnique);
        }

        [Test]
        public void TierOutsideTheTableIsClamped()
        {
            Assert.AreEqual(new LootGrade(0, false), Loot.Grade(Settings, 0, () => 0));
            Assert.AreEqual(new LootGrade(2, false), Loot.Grade(Settings, 9, () => 0));
        }

        [TestCase(LootRole.Swarm)]
        [TestCase(LootRole.Fighter)]
        [TestCase(LootRole.Special)]
        [TestCase(LootRole.Leader)]
        public void CreatureDropsFollowTheirTable(LootRole role)
        {
            Func<double> dice = Dice(11);
            int material = 0, weapon = 0;
            for (int i = 0; i < Rolls; i++)
            {
                Drop d = Loot.Roll(Settings, role, 3, dice);
                if (d.Material) material++;
                if (d.Weapon.HasValue) weapon++;
            }
            DropRow row = Settings.Drops[(int)role];
            Assert.AreEqual(row.Material, material / (double)Rolls, 0.005);
            Assert.AreEqual(row.Weapon, weapon / (double)Rolls, 0.002);
        }

        [Test]
        public void SameSeedGivesTheSameLoot()
        {
            Func<double> a = Dice(99), b = Dice(99);
            for (int i = 0; i < 1000; i++)
            {
                Drop x = Loot.Roll(Settings, LootRole.Leader, 5, a), y = Loot.Roll(Settings, LootRole.Leader, 5, b);
                Assert.IsTrue(x.Material == y.Material && Equals(x.Weapon, y.Weapon));
            }
        }
    }
}
