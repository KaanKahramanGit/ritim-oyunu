using System;
using NUnit.Framework;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class MoveRuleTests
    {
        // Sınır değerleri: basış (vuruş 10'a göre ms), tutma ms -> sınıf ve döngü farkı
        [TestCase(0.0, 50.0, PressClass.Correct, 0)]
        [TestCase(-80.0, 50.0, PressClass.Correct, 0)]
        [TestCase(80.0, 50.0, PressClass.Correct, 0)]
        [TestCase(-80.01, 50.0, PressClass.Wrong, 0)]
        [TestCase(80.01, 50.0, PressClass.Wrong, 1)]
        [TestCase(-319.99, 50.0, PressClass.Wrong, 0)]
        [TestCase(-320.0, 50.0, PressClass.Correct, -1)]
        [TestCase(-200.0, 179.99, PressClass.Wrong, 0)]
        [TestCase(-200.0, 180.0, PressClass.Walk, 0)]
        [TestCase(-200.0, 180.01, PressClass.Walk, 0)]
        [TestCase(-200.0, 0.0, PressClass.Wrong, 0)]
        [TestCase(0.0, 0.0, PressClass.Correct, 0)]
        [TestCase(0.0, 400.0, PressClass.Correct, 0)]
        public void ClassBoundaries(double ms, double heldMs, PressClass expected, int cycleShift)
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Right, 10, ms, heldMs);
            rig.Run(20);
            Assert.AreEqual(1, rig.Resolved.Count);
            Assert.AreEqual(expected, rig.Resolved[0].Class);
            Assert.AreEqual(10 + cycleShift, rig.Decided[0].Cycle);
            Assert.IsFalse(rig.Decided[0].Blocked);
        }

        [Test]
        public void EveryMillisecondOfTheCycle()
        {
            for (int ms = -319; ms <= 80; ms++)
            foreach (double held in new[] { 30, 179.4, 180.4, 199.4 }) // Küsurat: bırakma, adım başlangıcıyla tam çakışmasın
            {
                var rig = new MoveTestRig();
                rig.Tap(Direction.Up, 100, ms, held);
                rig.Run(100, 80);
                Assert.AreEqual(new Cell(20, 20), rig.Sim.Cell); // Karar anına kadar kesin durum değişmez
                rig.Run(100, 80.01);
                Assert.AreEqual(new Cell(20, 21), rig.Sim.Cell);
                rig.Run(110);

                PressClass expected = Math.Abs(ms) <= 80 ? PressClass.Correct
                    : held >= 180 ? PressClass.Walk : PressClass.Wrong;
                Assert.AreEqual(expected, rig.Resolved[0].Class);

                // Hangi sınıftan olursa olsun: basınca başlar, 80 ms sonra varır.
                double landMs = ms + 80;
                MoveStep step = rig.Started[0];
                Assert.AreEqual(100, step.Cycle);
                Assert.AreEqual(rig.At(100, ms), step.Start, 1e-9);
                Assert.AreEqual(rig.At(100, landMs), step.Land, 1e-9);
                Assert.AreEqual(1, rig.Decided.Count); // Hepsi sonraki tutma adımından (vuruş 101 - 80) önce bırakıldı
            }
        }

        [Test]
        public void ViewStartsAtPressAndLands80MsLater()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Right, 10, -200, 20);
            rig.Run(10, -200);
            rig.Run(10, -160);
            Assert.AreEqual(20.0, rig.View.PositionAt(rig.At(10, -200)).X, 1e-9);
            Assert.AreEqual(20.5, rig.View.PositionAt(rig.At(10, -160)).X, 1e-6);
            Assert.AreEqual(21.0, rig.View.PositionAt(rig.At(10, -120)).X, 1e-9);
            Assert.AreEqual(20, rig.Sim.Cell.X); // Görsel vardı, kesin durum henüz değişmedi

            rig.Tap(Direction.Right, 11, 80, 20);
            rig.Run(11, 85);
            Assert.AreEqual(21.5, rig.View.PositionAt(rig.At(11, 120)).X, 1e-6);
            Assert.AreEqual(22.0, rig.View.PositionAt(rig.At(11, 160)).X, 1e-9);
        }

        [Test]
        public void VerdictAfterDecisionDoesNotUndoStep()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Right, 10, -81, 175); // Bırakma: vuruş + 94, karar + 14
            rig.Run(10, 90);
            Assert.AreEqual(21, rig.Sim.Cell.X);
            Assert.AreEqual(0, rig.Resolved.Count);
            Assert.AreEqual(PressClass.Pending, rig.Sim.Log[0].Class);
            rig.Run(10, 95);
            Assert.AreEqual(PressClass.Wrong, rig.Resolved[0].Class);
            rig.Run(20);
            Assert.AreEqual(21, rig.Sim.Cell.X);
            Assert.AreEqual(1, rig.Decided.Count);
        }

        [Test]
        public void TwoVerdictsCanBePendingAtOnce()
        {
            var rig = new MoveTestRig();
            rig.Down(Direction.Right, 10, -81);
            rig.Down(Direction.Up, 10, 85);    // Sonraki döngü; Right'ın sonucu daha belli değil
            rig.Up(Direction.Right, 10, 90);   // 171 ms: yanlış
            rig.Up(Direction.Up, 10, 270);     // 185 ms: yürüyüş
            rig.Run(20);
            Assert.AreEqual(1, rig.Sim.Stats.Wrong);
            Assert.AreEqual(1, rig.Sim.Stats.Walk);
            Assert.AreEqual(new Cell(21, 21), rig.Sim.Cell);
        }

        [Test]
        public void HoldingTenMinutesIsOneStepPerBeat()
        {
            var rig = new MoveTestRig(new GridMap(1600, 1), new Cell(0, 0));
            rig.Down(Direction.Right, 1, 0);
            for (int beat = 1; beat <= 1500; beat++)
            {
                rig.Run(beat, 81);
                Assert.AreEqual(beat, rig.Sim.Cell.X);
                Assert.AreEqual(beat, rig.Decided[beat - 1].Cycle);
                // Tutma adımı vuruştan 80 ms önce başlar ve tam vuruşta varır.
                if (beat > 1)
                {
                    Assert.AreEqual(rig.At(beat, -80), rig.Started[beat - 1].Start, 1e-9);
                    Assert.AreEqual(rig.At(beat, 0), rig.Started[beat - 1].Land, 1e-9);
                }
            }
            Assert.AreEqual(1500, rig.Decided.Count);
            Assert.AreEqual(1499, rig.Sim.Stats.HoldSteps);
            Assert.AreEqual(1, rig.Sim.Stats.Correct);

            // Aynı 10 dakika tek karede geçse de sonuç aynıdır.
            var hitch = new MoveTestRig(new GridMap(1600, 1), new Cell(0, 0));
            hitch.Down(Direction.Right, 1, 0);
            hitch.Run(1500, 81);
            Assert.AreEqual(rig.Trace(), hitch.Trace());
        }

        [Test]
        public void HoldFromEveryMillisecondNeverSkipsABeat()
        {
            for (int ms = -319; ms <= 80; ms++)
            {
                var rig = new MoveTestRig();
                rig.Down(Direction.Up, 5, ms);
                rig.Run(15);
                for (int i = 0; i < 10; i++) Assert.AreEqual(5 + i, rig.Decided[i].Cycle);
                Assert.AreEqual(rig.At(6, -80), rig.Started[1].Start, 1e-9);
                Assert.AreEqual(rig.At(6, 0), rig.Started[1].Land, 1e-9);
            }
        }

        [Test]
        public void ReleaseBeforeHoldStepStopsReleaseAfterCompletes()
        {
            var before = new MoveTestRig();
            before.Tap(Direction.Up, 5, 0, 320); // Tam tutma adımının başlayacağı anda bırakıldı
            before.Run(10);
            Assert.AreEqual(1, before.Decided.Count);

            var after = new MoveTestRig();
            after.Tap(Direction.Up, 5, 0, 321);
            after.Run(10);
            Assert.AreEqual(2, after.Decided.Count);
        }

        [Test]
        public void SpamMovesOncePerBeatPlusOneAndIsLogged()
        {
            var rig = new MoveTestRig();
            for (int i = 0; i < 80; i++) rig.Tap((Direction)(i % 2), 10, -300 + i * 50, 20); // 10 vuruş boyunca
            rig.Run(30);
            Assert.AreEqual(11, rig.Decided.Count); // 10 vuruş + 1 borç
            Assert.AreEqual(80, rig.Sim.Log.Count);
            // İlk basış erkendi ama vuruşun doğru hakkını yakmadı: her vuruşta bir doğru var.
            Assert.AreEqual(PressClass.Wrong, rig.Sim.Log[0].Class);
            Assert.AreEqual(10, rig.Sim.Stats.Wrong); // Borçta adım yok ama her vuruşta bir yanlış var
            Assert.AreEqual(10, rig.Sim.Stats.Correct);
            Assert.AreEqual(60, rig.Sim.Stats.Ignored);
        }

        [Test]
        public void IgnoredPressStillWalksWhenHeld()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, -300, 50);
            rig.Down(Direction.Right, 10, -200); // Pencere dışı ve hak bitti
            rig.Run(12, -90);
            Assert.AreEqual(1, rig.Sim.Stats.Ignored);
            Assert.AreEqual(new Cell(21, 21), rig.Sim.Cell);
        }

        [Test]
        public void NewestDirectionWinsAndReleaseFallsBack()
        {
            var rig = new MoveTestRig();
            rig.Down(Direction.Up, 10, 0);
            rig.Down(Direction.Right, 12, 50); // Tutma adımı 12 atılmıştı: sağ, borç adımıdır
            rig.Up(Direction.Right, 14, 0);    // Sağ 14 başlamıştı, tamamlanır; sonra yukarı
            rig.Run(16, 81);
            Direction[] expected =
            {
                Direction.Up, Direction.Up, Direction.Up, Direction.Right, Direction.Right, Direction.Up, Direction.Up
            };
            long[] cycles = { 10, 11, 12, 12, 14, 15, 16 }; // 13 borcu kapatır
            Assert.AreEqual(expected.Length, rig.Decided.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], rig.Decided[i].Direction);
                Assert.AreEqual(cycles[i], rig.Decided[i].Cycle);
            }
            Assert.AreEqual(2, rig.Sim.Stats.Correct);
            Assert.AreEqual(5, rig.Sim.Stats.HoldSteps);
        }

        [Test]
        public void OverlappingStepsPlayInOrderWithoutCuttingCorner()
        {
            // İlk adım biterken, ortasındayken ve hemen başında ikinci adım gelir.
            for (int gap = 1; gap <= 90; gap++)
            {
                var rig = new MoveTestRig();
                rig.Tap(Direction.Up, 10, -81, 0.5);
                rig.Tap(Direction.Right, 10, -81 + gap, 0.5);
                for (int ms = -81; ms <= 200; ms++)
                {
                    rig.Run(10, ms);
                    GridPoint p = rig.View.PositionAt(rig.At(10, ms));
                    Assert.LessOrEqual(Math.Min(Math.Abs(p.X - Math.Round(p.X)), Math.Abs(p.Y - Math.Round(p.Y))), 1e-9);
                }
                // Önceki adım bitmemiş olsa da son basış 80 ms sonra hücresine varır.
                Assert.AreEqual(21.0, rig.View.PositionAt(rig.At(10, -1 + gap)).X, 1e-6);
                Assert.AreEqual(21.0, rig.View.PositionAt(rig.At(10, -1 + gap)).Y, 1e-6);
                Assert.IsTrue(rig.View.PositionAt(rig.At(10, -3 + gap)).X < 21);
            }
        }

        [Test]
        public void ReleasingNewestKeyFallsBackToHeldOne()
        {
            var map = new GridMap(1, 20); // Sağ kapalı: basışı hak harcamaz, bu yüzden yukarı aynı vuruşta sürer
            var rig = new MoveTestRig(map, new Cell(0, 0));
            rig.Down(Direction.Up, 10, 0);
            rig.Tap(Direction.Right, 11, -100, 70);
            rig.Run(12, 81);
            MoveStep late = rig.Decided[2];
            Assert.AreEqual(Direction.Up, late.Direction);
            Assert.AreEqual(rig.At(11, -30), late.Start, 1e-9);
            Assert.AreEqual(3, rig.Sim.Cell.Y); // 10, 11 ve 12
        }

        [Test]
        public void PressAfterHoldStepIsAnExtraStepPaidNextBeat()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, 0, 350);  // 11. adım -80'de başladı, -50'de bırakıldı
            rig.Down(Direction.Up, 11, 10);     // Doğru: hemen ikinci adım, sonra basılı kalır
            rig.Run(13, 81);
            long[] cycles = { 10, 11, 11, 13 };
            Assert.AreEqual(cycles.Length, rig.Decided.Count);
            for (int i = 0; i < cycles.Length; i++) Assert.AreEqual(cycles[i], rig.Decided[i].Cycle);
            Assert.AreEqual(2, rig.Sim.Stats.Correct);
        }

        // Oyun denemesindeki şikâyet: aynı vuruşa önce erken basılmış, sonraki basış vuruşa 33 ms uzakta.
        [TestCase(-33.0)]
        [TestCase(33.0)]
        public void EarlyPressDoesNotBurnTheBeat(double ms)
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, -200, 50);
            rig.Tap(Direction.Right, 10, ms, 50);
            rig.Run(10, ms + 1);
            Assert.AreEqual(PressClass.Correct, rig.Sim.Log[1].Class);
            Assert.IsTrue(rig.View.PositionAt(rig.At(10, ms + 1)).X > 20); // 1 ms sonra yola çıkmış
            rig.Run(11);
            Assert.AreEqual(PressClass.Wrong, rig.Sim.Log[0].Class);
            Assert.AreEqual(0, rig.Sim.Stats.Ignored);
            Assert.AreEqual(new Cell(21, 21), rig.Sim.Cell);
        }

        [Test]
        public void DebtBlocksOffBeatAndHoldUntilAnEmptyBeat()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, -200, 50);
            rig.Tap(Direction.Up, 10, 0, 50);       // Borç
            rig.Tap(Direction.Up, 11, -200, 50);    // Yanlış, ama adımsız; 11 boş geçer, borç kapanır
            rig.Tap(Direction.Up, 12, -200, 50);    // Yürütür
            rig.Run(13);
            Assert.AreEqual(0, rig.Sim.Stats.Ignored);
            Assert.AreEqual(PressClass.Wrong, rig.Sim.Log[2].Class);
            Assert.IsTrue(rig.Sim.Log[2].WithoutStep);
            Assert.IsFalse(rig.Sim.Log[3].WithoutStep);
            Assert.AreEqual(3, rig.Decided.Count);
        }

        [TestCase(179.0, PressClass.Wrong)]
        [TestCase(181.0, PressClass.Walk)]
        public void OffBeatPressInDebtIsJudgedByHoldTime(double heldMs, PressClass expected)
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, -200, 20);
            rig.Tap(Direction.Up, 10, 70, 5);
            rig.Tap(Direction.Right, 10, 81, heldMs); // Doğrudan hemen sonra, sonraki döngünün başında
            rig.Run(11, 81);
            Assert.AreEqual(expected, rig.Sim.Log[2].Class);
            Assert.AreEqual(new Cell(20, 22), rig.Sim.Cell);
        }

        [Test]
        public void OnBeatPlayerInDebtMovesImmediatelyEveryBeat()
        {
            var rig = new MoveTestRig(new GridMap(200, 1), new Cell(0, 0));
            rig.Tap(Direction.Right, 10, -200, 20); // Borca sokan fazladan adım
            for (int beat = 10; beat < 110; beat++) rig.Tap(Direction.Right, beat, beat % 7 * 20 - 60, 20);
            rig.Run(120);
            Assert.AreEqual(100, rig.Sim.Stats.Correct);
            Assert.AreEqual(0, rig.Sim.Stats.Ignored);
            Assert.AreEqual(101, rig.Sim.Cell.X);
        }

        [Test]
        public void SecondOnBeatPressOfABeatIsIgnored()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, -60, 20);
            rig.Tap(Direction.Up, 10, 20, 20);
            rig.Run(12);
            Assert.AreEqual(1, rig.Sim.Stats.Correct);
            Assert.AreEqual(1, rig.Sim.Stats.Ignored);
            Assert.AreEqual(1, rig.Decided.Count);
        }

        [Test]
        public void BlockedCellAndEdgeKeepPositionAndClass()
        {
            var map = new GridMap(3, 1);
            map.Block(new Cell(2, 0));
            var rig = new MoveTestRig(map, new Cell(1, 0));
            rig.Tap(Direction.Right, 10, 0, 50);
            rig.Tap(Direction.Up, 11, -200, 50);
            rig.Tap(Direction.Down, 12, -200, 185);
            rig.Run(12, 81);
            Assert.AreEqual(new Cell(1, 0), rig.Sim.Cell);
            Assert.AreEqual(Direction.Down, rig.Sim.Facing);
            Assert.AreEqual(1, rig.Sim.Stats.Correct);
            Assert.AreEqual(1, rig.Sim.Stats.Wrong);
            Assert.AreEqual(1, rig.Sim.Stats.Walk);
            foreach (PressRecord press in rig.Resolved) Assert.IsTrue(press.Blocked);
            Assert.AreEqual(1.0, rig.View.PositionAt(rig.At(12, 81)).X, 0.0);
        }

        [Test]
        public void BlockedPressDoesNotCancelRunningHoldStep()
        {
            var rig = new MoveTestRig(new GridMap(10, 1), new Cell(0, 0));
            rig.Down(Direction.Right, 10, 0);
            rig.Tap(Direction.Up, 11, 0, 50);
            rig.Run(11, 81);
            Assert.AreEqual(new Cell(2, 0), rig.Sim.Cell);
            Assert.AreEqual(2, rig.Sim.Stats.Correct);
            Assert.IsTrue(rig.Sim.Log[1].Blocked);
        }

        [Test]
        public void BlockedPressDoesNotDisturbRunningVisual()
        {
            var rig = new MoveTestRig(new GridMap(2, 1), new Cell(0, 0));
            rig.Tap(Direction.Right, 10, 80, 0); // Görsel 80 -> 160
            rig.Tap(Direction.Right, 10, 90, 0); // Sonraki döngü, duvar
            rig.Run(10, 120);
            Assert.AreEqual(0.5, rig.View.PositionAt(rig.At(10, 120)).X, 1e-6);
            Assert.AreEqual(1.0, rig.View.PositionAt(rig.At(10, 160)).X, 1e-9);
        }

        // Ses duraksadı: gerçek tutuş, şarkı zamanındakinden uzun. Kısa gerçek tutuş ise yanlış kalır.
        [TestCase(0.200, PressClass.Walk)]
        [TestCase(0.180, PressClass.Walk)]
        [TestCase(0.179, PressClass.Wrong)]
        public void RealHoldTimeCountsWhenSongTimeStalls(double realHeld, PressClass expected)
        {
            var rig = new MoveTestRig();
            rig.Down(Direction.Up, 10, -200);
            rig.Sim.Release(Direction.Up, rig.At(10, -80), realHeld);
            rig.Run(15);
            Assert.AreEqual(expected, rig.Resolved[0].Class);
            Assert.AreEqual(1, rig.Decided.Count); // Adım sayısı değişmez
        }

        [Test]
        public void HoldingAgainstWallResolvesOncePerBeatWithoutMoving()
        {
            var rig = new MoveTestRig(new GridMap(2, 1), new Cell(0, 0));
            rig.Down(Direction.Right, 10, 0);
            rig.Run(20, 81);
            Assert.AreEqual(new Cell(1, 0), rig.Sim.Cell);
            Assert.AreEqual(11, rig.Decided.Count);
        }

        [Test]
        public void PressAndReleaseAtSameInstantBetweenFrames()
        {
            var rig = new MoveTestRig();
            rig.Run(10, -20);
            rig.Tap(Direction.Left, 10, -10, 0);
            rig.Run(10, 13);
            Assert.AreEqual(PressClass.Correct, rig.Resolved[0].Class);
            rig.Run(15);
            Assert.AreEqual(new Cell(19, 20), rig.Sim.Cell);
        }

        [Test]
        public void FocusLossCancelsPendingAndStopsWalking()
        {
            var rig = new MoveTestRig();
            rig.Down(Direction.Up, 10, -200);
            rig.Sim.CancelAll(rig.At(10, -100));
            rig.Up(Direction.Up, 10, 300); // Odak dönünce gelen geç bırakma zararsızdır
            rig.Run(20);
            Assert.AreEqual(1, rig.Sim.Stats.Cancelled);
            Assert.AreEqual(0, rig.Sim.Stats.Wrong);
            Assert.AreEqual(1, rig.Decided.Count); // Başlamış adım tamamlandı, devamı gelmedi
            Assert.AreEqual(0.0, rig.Sim.Stats.CorrectRate, 0.0);
        }

        [Test]
        public void FrozenOrBackwardTimeChangesNothing()
        {
            var rig = new MoveTestRig();
            rig.Down(Direction.Up, 10, 0);
            rig.Run(10, 300);
            string before = rig.Trace();
            for (int i = 0; i < 100; i++) rig.Run(10, 300);
            rig.Run(9);
            Assert.AreEqual(before, rig.Trace());
            Assert.AreEqual(rig.At(10, 300), rig.Sim.Time, 0.0);
        }

        [Test]
        public void LateStampedEventIsMovedToNowAndCounted()
        {
            var rig = new MoveTestRig();
            rig.Run(10, 100);
            rig.Tap(Direction.Up, 10, 0, 50);
            rig.Run(15);
            Assert.AreEqual(2, rig.Sim.LateEventCount);
            Assert.AreEqual(11, rig.Decided[0].Cycle);
        }

        [Test]
        public void StatsRatios()
        {
            var rig = new MoveTestRig();
            rig.Tap(Direction.Up, 10, 0, 50);       // Doğru
            rig.Tap(Direction.Up, 11, 0, 50);       // Doğru
            rig.Tap(Direction.Up, 12, -150, 50);    // Yanlış
            rig.Tap(Direction.Up, 13, -150, 500);   // Yürüyüş + 14'te bir tutma adımı
            rig.Run(20);
            Assert.AreEqual(2.0 / 3, rig.Sim.Stats.CorrectRate, 1e-9);
            Assert.AreEqual(2.0 / 5, rig.Sim.Stats.HoldShare, 1e-9);
        }

        [Test]
        public void IncompatibleSettingsAreRejected()
        {
            var clock = new BeatClock(150);
            Assert.Throws<ArgumentException>(() => new MoveSettings(window: 0.15).Validate(clock));
            Assert.Throws<ArgumentException>(() => new MoveSettings(travel: 0.15).Validate(clock));
            Assert.Throws<ArgumentException>(() => new MoveSettings(holdThreshold: 0.25).Validate(clock));
            new MoveSettings().Validate(clock);
        }
    }
}
