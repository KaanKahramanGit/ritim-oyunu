using NUnit.Framework;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Town.Tests
{
    [TestFixture]
    public class WheelCounterTests
    {
        [TestCase(1.0)]
        [TestCase(120.0)]
        public void FastNotchesAreNeverLost(double notch)
        {
            var wheel = new WheelCounter();
            int turns = 0;
            for (int i = 0; i < 12; i++) turns += wheel.Add(notch, i * 0.016); // Her karede bir çentik
            Assert.AreEqual(12, turns);
            Assert.AreEqual(3, wheel.Add(3 * notch, 0.2)); // Bir karede üç çentik
            Assert.AreEqual(-1, wheel.Add(-notch, 0.21));
            Assert.AreEqual(-2, wheel.Add(-2 * notch, 0.22));
        }

        [Test]
        public void SmoothScrollTurnsAtOnceThenOncePerWholeNotch()
        {
            var wheel = new WheelCounter();
            Assert.AreEqual(1, wheel.Add(0.1, 0));
            int turns = 1;
            for (int i = 1; i < 30; i++) turns += wheel.Add(0.1, i * 0.016);
            Assert.AreEqual(3, turns); // Toplam üç çentik
            Assert.AreEqual(1, wheel.Add(0.1, 5));
            Assert.AreEqual(-1, wheel.Add(-0.1, 5.01));
            Assert.AreEqual(0, wheel.Add(0, 5.02));
        }
    }
}
