using System;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;

namespace RitimOyunu.Game.Combat.Tests
{
    [TestFixture]
    public sealed class SideStepTests
    {
        private const double Body = 0.6, Ahead = 2.6;

        /// <summary>Doğuya yürür; engeller haritadaki gibi daire, değen dışarı itilir.</summary>
        private static double Walk(double startY, int ticks, bool steer, out int flips, params (double X, double Y, double R)[] rocks)
        {
            double x = 0, y = startY; int last = 0, f = 0; var step = new SideStep();
            bool Clear(double angle)
            {
                double dx = Math.Sin(angle * Math.PI / 180), dy = -Math.Cos(angle * Math.PI / 180);
                for (double u = 0.4; u <= Ahead; u += 0.4)
                    foreach ((double rx, double ry, double r) in rocks)
                    {
                        double a = x + dx * u - rx, b = y + dy * u - ry;
                        if (a * a + b * b < (r + Body - 0.05) * (r + Body - 0.05) && dx * a + dy * b < 0) return false;
                    }
                return true;
            }
            for (int i = 0; i < ticks; i++)
            {
                double angle = steer ? step.Pick(90, Clear) : 90;
                int side = Math.Sign(Math.Round(angle - 90, 6)); if (side != 0) { if (last != 0 && side != last) f++; last = side; }
                x += Math.Sin(angle * Math.PI / 180) * 0.13; y -= Math.Cos(angle * Math.PI / 180) * 0.13;
                foreach ((double rx, double ry, double r) in rocks)
                {
                    double a = x - rx, b = y - ry, d = Math.Sqrt(a * a + b * b), push = r + Body - d;
                    if (push > 0) { x += a / d * push; y += b / d * push; }
                }
            }
            flips = f; return x;
        }

        [Test]
        public void HeadOnRockNoLongerStopsTheWalker()
        {
            Assert.IsTrue(Walk(0, 120, false, out _, (6, 0, 1.2)) < 5); // eski hâli: taşa yapışır
            Assert.IsTrue(Walk(0, 120, true, out int flips, (6, 0, 1.2)) > 12);
            Assert.AreEqual(0, flips);
        }

        [Test]
        public void EveryOffsetPassesAlmostAtFullPace()
        {
            for (double y = -1.8; y <= 1.8; y += 0.15)
                Assert.IsTrue(Walk(y, 120, true, out _, (6, 0, 1.2)) > 12);
        }

        [Test]
        public void PairOfTouchingRocksIsWalkedAround()
        {
            Assert.IsTrue(Walk(0, 200, false, out _, (6, 1.1, 1.2), (6, -1.1, 1.2)) < 6);
            Assert.IsTrue(Walk(0, 200, true, out _, (6, 1.1, 1.2), (6, -1.1, 1.2)) > 15);
        }

        [Test]
        public void OpenPathIsNotBent() => Assert.AreEqual(33.3, new SideStep().Pick(33.3, a => true), 0);

        [Test]
        public void NoWayOutKeepsTheWantedDirection() => Assert.AreEqual(33.3, new SideStep().Pick(33.3, a => false), 0);
    }
}
