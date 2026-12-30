using System;
using NUnit.Framework;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class MoveSessionTests
    {
        private static readonly BeatClock Clock = new BeatClock(150);

        private static double At(long beat, double ms) => Clock.TimeOfBeat(beat) + ms / 1000;

        private static MoveSession NewSession() =>
            new MoveSession(Clock, new GridMap(100, 3), new MoveSettings(), new Cell(0, 1), 0.1);

        // Yürürken, vuruşun her anında pencereyi değiştir: ne sıçrama ne atlanan/çift adım ne de ölen tuş olmalı.
        [TestCase(0.080, 0.140)]
        [TestCase(0.140, 0.080)]
        [TestCase(0.080, 0.040)]
        public void SettingsChangeWhileWalkingIsSeamless(double before, double after)
        {
            for (int ms = 0; ms < 400; ms += 5)
            {
                MoveSession session = NewSession();
                session.RequestSettings(new MoveSettings(before));
                session.AdvanceTo(0.5);
                session.Sim.Press(Direction.Right, At(5, 0));
                bool requested = false;
                double x = 0;
                for (double now = At(5, 0); now < At(20, 190); now += 0.016)
                {
                    if (!requested && now >= At(10, ms))
                    {
                        session.RequestSettings(new MoveSettings(after));
                        requested = true;
                    }
                    session.AdvanceTo(now);
                    double newX = session.View.PositionAt(now).X;
                    Assert.LessOrEqual(Math.Abs(newX - x), 0.016 / 0.080 + 1e-6);
                    x = newX;
                }
                Assert.IsFalse(session.IsSettingsChangePending);
                Assert.AreEqual(after, session.Sim.Settings.Window, 0.0);
                Assert.AreEqual(16, session.Sim.Cell.X); // Vuruş 5'ten 20'ye, her vuruşta bir
            }
        }

        [Test]
        public void SettingsChangeWaitsForLateVisual()
        {
            MoveSession session = NewSession();
            session.Sim.Press(Direction.Right, At(10, 80)); // Görsel 80 -> 160; karar anı 80
            session.Sim.Release(Direction.Right, At(10, 80));
            session.AdvanceTo(At(10, 100));
            session.RequestSettings(new MoveSettings(0.060));
            session.AdvanceTo(At(10, 120));
            Assert.IsTrue(session.IsSettingsChangePending);
            Assert.IsFalse(session.TryRebase(At(9, 0)));
            Assert.AreEqual(0.5, session.View.PositionAt(At(10, 120)).X, 1e-6);
            session.AdvanceTo(At(10, 165));
            Assert.IsFalse(session.IsSettingsChangePending);
        }

        [Test]
        public void SettingsChangeKeepsStepDebt()
        {
            // Uygula'ya basmak bütçeyi sıfırlasaydı 11. vuruşta fazladan adım atılabilirdi.
            foreach (double window in new[] { 0.080, 0.060 })
            {
                MoveSession session = NewSession();
                foreach (double press in new[] { At(10, -200), At(10, 0), At(11, -120) })
                {
                    session.AdvanceTo(press);
                    if (press > At(10, 90)) Assert.IsFalse(session.IsSettingsChangePending);
                    session.Sim.Press(Direction.Right, press);
                    session.Sim.Release(Direction.Right, press + 0.010);
                    session.AdvanceTo(press + 0.020);
                    if (press == At(10, 0)) session.RequestSettings(new MoveSettings(window));
                    session.AdvanceTo(press + 0.090);
                }
                session.AdvanceTo(At(11, 90));
                Assert.IsTrue(session.Sim.Log[session.Sim.Log.Count - 1].WithoutStep);
                Assert.AreEqual(2, session.Sim.Cell.X);
            }
        }

        [Test]
        public void InvalidSettingsAreRejectedAndGameContinues()
        {
            MoveSession session = NewSession();
            Assert.Throws<ArgumentException>(() => session.RequestSettings(new MoveSettings(0.140, 0.240)));
            Assert.IsFalse(session.IsSettingsChangePending);
        }

        [Test]
        public void RebaseBackwardsWaitsForStepThenAcceptsInput()
        {
            MoveSession session = NewSession();
            session.Sim.Press(Direction.Right, At(10, -100));
            session.AdvanceTo(At(10, -50));
            session.Sim.CancelAll(At(10, -50));
            Assert.IsFalse(session.TryRebase(At(9, 50))); // Adım yarım
            session.AdvanceTo(At(10, 90));
            Assert.IsTrue(session.TryRebase(At(9, 190))); // Yargı zamanı 300 ms geri gitti

            Assert.AreEqual(new Cell(1, 1), session.Sim.Cell);
            Assert.AreEqual(1.0, session.View.PositionAt(At(9, 190)).X, 0.0);
            session.Sim.Press(Direction.Right, At(10, 0));
            session.AdvanceTo(At(10, 81));
            Assert.AreEqual(0, session.Sim.LateEventCount);
            Assert.AreEqual(1, session.Sim.Stats.Correct);
            Assert.AreEqual(new Cell(2, 1), session.Sim.Cell);
        }
    }
}
