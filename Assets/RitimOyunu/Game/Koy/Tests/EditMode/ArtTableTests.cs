using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    [TestFixture]
    public class ArtTableTests
    {
        private const double Body = 0.6;

        /// <summary>
        /// Kare tabana dayanan biri, kameraya bakan yüzün önündeyse çizimin önünde, arka yüzdeyse arkasında kalır.
        /// Çizim, ayak noktasından geçen ve kameraya bakan bir düzlemdir.
        /// </summary>
        [TestCase(3.0, 2.4)]
        [TestCase(1.0, 0.8)]
        public void WhoeverTouchesTheBaseIsSortedCorrectlyAtEveryRotation(double half, double toward)
        {
            for (int turn = 0; turn < 8; turn++)
            for (int side = 0; side < 4; side++)
            {
                double yaw = turn * Math.PI / 4, normal = side * Math.PI / 2;
                double facing = Math.Cos(normal - yaw); // Yüz kameraya ne kadar bakıyor
                double near = (half + Body) * facing;   // Yüzün ortasında duranın kameraya yakınlığı
                if (facing > 0.5) Assert.IsTrue(near > toward);
                else Assert.IsTrue(near < toward);
            }
        }

        [Test]
        public void TableUsesThoseAnchorsAndStandsOutFromTheCharacter()
        {
            Assert.AreEqual(2.4, ArtTable.MainBuilding(0).Toward, 0);
            Assert.AreEqual(2.4, ArtTable.Construction.Toward, 0);
            Assert.AreEqual(0.8, ArtTable.Mine.Toward, 0);
            Assert.IsTrue(ArtTable.MainBuilding(0).Width > 1.6 * 4.71);
            Assert.AreEqual(ArtTable.MainBuilding(0).Width, ArtTable.Construction.Width, 0); // Bitince boyu sıçramaz
            StandingArt camp = ArtTable.CharacterBuilding(9.5);
            Assert.AreEqual(9.5, camp.Width, 0);
            Assert.AreEqual(ArtTable.MainBuilding(0).Toward, camp.Toward, 0);
            Assert.AreEqual("ana-bina-0", ArtTable.MainBuilding(0).File);
            Assert.AreEqual("ana-bina-3", ArtTable.MainBuilding(3).File);
        }

        /// <summary>Tabanın kamera tarafındaki kenarı ekranda, resmin ayağının en çok bu kadar altında kalır.</summary>
        [Test]
        public void ArtCoversItsBaseAtEveryRotation()
        {
            for (int turn = 0; turn < 8; turn++)
            {
                double yaw = turn * Math.PI / 4;
                foreach ((StandingArt art, double half) in new[] { (ArtTable.MainBuilding(0), 3.0), (ArtTable.Mine, 1.0) })
                {
                    double front = half * (Math.Abs(Math.Cos(yaw)) + Math.Abs(Math.Sin(yaw)));
                    double below = (front - art.Toward) * Math.Sin(ArtTable.CameraPitch);
                    Assert.LessOrEqual(below, half * 0.46);
                    Assert.LessOrEqual(2 * front, art.Width * 1.1); // Yandan da taşmaz
                }
            }
        }

        [Test]
        public void BeltShapeFollowsWhereOreComesFrom()
        {
            var map = new TownMap(new GridMap(21, 21), new Cell(9, 9), new Cell(1, 1));
            var town = new TownSim(new World(map.Grid), map, new TownSettings(startGold: 100));
            void Belt(int x, int y, Direction direction)
            {
                town.Press(TownTool.Belt, new Cell(x, y), direction);
                town.Release();
            }
            BeltShape Shape(int x, int y) => BeltShapes.Of(town, town.BuildingAt(new Cell(x, y)));

            Belt(4, 4, Direction.Right);
            Assert.AreEqual(BeltShape.End, Shape(4, 4));
            Belt(5, 4, Direction.Up);
            Assert.AreEqual(BeltShape.Straight, Shape(4, 4));
            Assert.AreEqual(BeltShape.CornerFromLeft, Shape(5, 4)); // Yukarı giderken batıdan
            Belt(5, 5, Direction.Left);
            Assert.AreEqual(BeltShape.CornerFromLeft, Shape(5, 5)); // Batıya giderken güneyden: solu
            Belt(6, 4, Direction.Left);
            Assert.AreEqual(BeltShape.Straight, Shape(5, 4));       // İki yandan
            town.Press(TownTool.Demolish, new Cell(4, 4), default);
            Assert.AreEqual(BeltShape.CornerFromRight, Shape(5, 4));
            Belt(5, 3, Direction.Up);
            Assert.AreEqual(BeltShape.Straight, Shape(5, 4));       // Arkadan da
        }

        [Test]
        public void EveryFileNameIsUnique()
        {
            var files = new List<string>
            {
                ArtTable.MainBuilding(0).File, ArtTable.MainBuilding(1).File, ArtTable.Construction.File, ArtTable.Mine.File, ArtTable.Ore.File,
                ArtTable.Smoke.File, ArtTable.BeltStraight, ArtTable.BeltCorner, ArtTable.BeltEnd, ArtTable.OreBed, ArtTable.Log.File, ArtTable.Rock.File
            };
            files.AddRange(new BuildingSettings().Buildings.Select(b => ArtTable.Building(b.Kind).File));
            Assert.AreEqual(files.Count, files.Distinct().Count());
        }
    }
}
