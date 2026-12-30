using System;
using System.Collections.Generic;
using NUnit.Framework;
using RitimOyunu.Sim;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Tests
{
    [TestFixture]
    public class BeatPipelineTests
    {
        private sealed class CallSystem : IBeatSystem
        {
            private readonly Action<BeatContext> _action;
            public CallSystem(Action<BeatContext> action) => _action = action;
            public void OnBeat(BeatContext beat) => _action(beat);
        }

        /// <summary>İnşa örneği: tıklamaları bekletir, her birini kendi vuruşunda dener.</summary>
        private sealed class TestBuilder : IBeatSystem
        {
            private readonly Queue<(double time, Cell cell, int size)> _clicks = new Queue<(double, Cell, int)>();
            public int Built, Refused;
            public void Click(double time, Cell cell, int size) => _clicks.Enqueue((time, cell, size));

            public void OnBeat(BeatContext beat)
            {
                while (_clicks.Count > 0 && beat.Includes(_clicks.Peek().time))
                {
                    var click = _clicks.Dequeue();
                    if (beat.World.TryBuild(click.cell, click.size, click.size) != 0) Built++;
                    else Refused++;
                }
            }
        }

        /// <summary>Mob örneği: niyet aşamasında sonraki hücreyi ayırır, kendi aşamasında oraya taşınır.</summary>
        private sealed class TestMobs
        {
            public readonly List<int> Units = new List<int>();
            private readonly Random _random;
            public TestMobs(int seed) => _random = new Random(seed);
            public void Move(BeatContext beat) => Units.ForEach(beat.World.CommitMove);
            public void Intend(BeatContext beat)
            {
                foreach (int unit in Units)
                    beat.World.TryReserve(unit, beat.World.CellOf(unit).Neighbour((Direction)_random.Next(4)));
            }
        }

        private static readonly BeatClock Clock = new BeatClock(150);

        private static double At(long beat, double ms) => Clock.TimeOfBeat(beat) + ms / 1000;

        private static MoveSession NewSession() =>
            new MoveSession(Clock, new GridMap(9, 9), new MoveSettings(), new Cell(4, 4), 0.1);

        [Test]
        public void StagesRunInFixedOrderWhateverTheRegistrationOrder()
        {
            string[] expected =
            {
                "Input", "MobMove", "PlayerMove", "Build", "Belt", "PlayerAttack", "Tower", "MobStrike",
                "DamageAndDeath", "Spawn", "DangerAndNoise", "Intent"
            };
            MoveSession session = NewSession();
            var log = new List<string>();
            Array stages = Enum.GetValues(typeof(BeatStage));
            Assert.AreEqual(expected.Length, stages.Length);
            for (int i = stages.Length - 1; i >= 0; i--) // Ters sırayla ekle
            {
                var stage = (BeatStage)stages.GetValue(i);
                session.Pipeline.Add(stage, new CallSystem(b => log.Add(stage.ToString())));
            }
            session.Pipeline.Add(BeatStage.Build, new CallSystem(b => log.Add("Build2")));
            session.AdvanceTo(At(session.Sim.Cycle, 81));
            var withSecond = new List<string>(expected);
            withSecond.Insert(4, "Build2");
            Assert.AreEqual(string.Join(",", withSecond), string.Join(",", log));
        }

        [Test]
        public void PlayerIsCommittedBetweenMobAndBuildStages()
        {
            MoveSession session = NewSession();
            var seen = new List<Cell>();
            foreach (BeatStage stage in new[] { BeatStage.MobMove, BeatStage.Build })
                session.Pipeline.Add(stage, new CallSystem(b => { if (b.Beat == 10) seen.Add(b.World.CellOf(1)); }));
            session.Sim.Press(Direction.Right, At(10, 0));
            session.AdvanceTo(At(10, 81));
            Assert.AreEqual(new Cell(4, 4), seen[0]);
            Assert.AreEqual(new Cell(5, 4), seen[1]);
        }

        [Test]
        public void HitchCatchesUpEveryBeatOnceAtDecisionTime()
        {
            MoveSession session = NewSession();
            var beats = new List<long>();
            session.Pipeline.Add(BeatStage.Tower, new CallSystem(b =>
            {
                beats.Add(b.Beat);
                Assert.AreEqual(Clock.TimeOfBeat(b.Beat), b.Time, 0.0);
            }));
            session.AdvanceTo(At(3, 80));
            int before = beats.Count;
            session.AdvanceTo(At(3, 80));
            Assert.AreEqual(before, beats.Count); // Tam karar anında henüz değil
            session.AdvanceTo(At(3, 80.1));
            Assert.AreEqual(before + 1, beats.Count);
            session.AdvanceTo(At(200, 81));      // 79 saniyelik tek kare
            Assert.AreEqual(200, beats[beats.Count - 1]);
            for (int i = 1; i < beats.Count; i++) Assert.AreEqual(beats[i - 1] + 1, beats[i]);
        }

        [Test]
        public void SettingsAndLatencyChangesNeitherSkipNorRepeatBeats()
        {
            MoveSession session = NewSession();
            var beats = new List<long>();
            session.Pipeline.Add(BeatStage.Tower, new CallSystem(b => beats.Add(b.Beat)));
            session.RequestSettings(new MoveSettings(0.120));
            session.AdvanceTo(At(9, 0));
            session.AdvanceTo(At(10, 100));
            Assert.AreEqual(9, beats[beats.Count - 1]);       // Yeni pencerede 10'un kararı daha gelmedi
            session.RequestSettings(new MoveSettings(0.040)); // 10'un kararı yeni pencereye göre geçti
            session.AdvanceTo(At(10, 101));
            Assert.AreEqual(10, beats[beats.Count - 1]);
            Assert.IsTrue(session.TryRebase(At(9, 200)));     // Eksen geri: 10 tekrarlanmaz
            session.Sim.Press(Direction.Right, At(10, 0));    // ama oyuncu yürüyebilir
            session.AdvanceTo(At(10, 81));
            Assert.AreEqual(10, beats[beats.Count - 1]);
            Assert.AreEqual(new Cell(5, 4), session.World.CellOf(1));
            session.Sim.CancelAll(At(10, 81));
            session.AdvanceTo(At(10, 90));
            Assert.IsTrue(session.TryRebase(At(14, 200)));    // Eksen ileri: 11-14 beklemeden işlenir
            Assert.AreEqual(14, beats[beats.Count - 1]);
            session.AdvanceTo(At(20, 200));
            Assert.AreEqual(20, beats[beats.Count - 1]);
            for (int i = 1; i < beats.Count; i++) Assert.AreEqual(beats[i - 1] + 1, beats[i]);
        }

        [Test]
        public void CannotBuildWhereThePlayerIsGoing()
        {
            for (int ms = -319; ms < 80; ms += 7)
            {
                MoveSession session = NewSession();
                var target = new Cell(5, 4);
                Assert.IsTrue(session.World.CanBuild(target));
                session.Sim.Press(Direction.Right, At(10, ms));
                session.AdvanceTo(At(10, ms) + 0.0001);
                // Karar anından önce, adım daha kesinleşmemişken de
                Assert.AreEqual(new Cell(4, 4), session.World.CellOf(1));
                Assert.IsFalse(session.World.CanBuild(target));
                Assert.AreEqual(0, session.World.TryBuild(new Cell(5, 3), 3, 3));

                // Aynı vuruşun inşa aşamasında: varılan hücre dolu, terk edilen boş
                var builder = new TestBuilder();
                session.Pipeline.Add(BeatStage.Build, builder);
                builder.Click(At(10, ms), target, 1);
                builder.Click(At(10, ms), new Cell(4, 4), 1);
                session.AdvanceTo(At(10, 81));
                Assert.AreEqual(1, builder.Refused);
                Assert.AreEqual(1, builder.Built);
                Assert.IsTrue(session.World.BuildingAt(new Cell(4, 4)) > 0);
            }
        }

        [Test]
        public void InputBelongsToTheSameBeatAsAPlayerPress()
        {
            var judge = new BeatJudge(Clock);
            for (int ms = -320; ms <= 480; ms++)
            {
                double time = At(7, ms);
                long first = 5;
                while (!new BeatContext(first, Clock.TimeOfBeat(first), judge.Window, null).Includes(time)) first++;
                Assert.AreEqual(judge.Judge(time).Cycle, first);
            }
        }

        [Test]
        public void SystemsCannotBeAddedWhileABeatRuns()
        {
            MoveSession session = NewSession();
            bool refused = false;
            session.Pipeline.Add(BeatStage.Input, new CallSystem(b =>
            {
                try { session.Pipeline.Add(BeatStage.Input, new CallSystem(c => { })); }
                catch (InvalidOperationException) { refused = true; }
            }));
            session.AdvanceTo(2);
            Assert.IsTrue(refused);
        }

        /// <summary>Oyuncu, moblar ve inşa birlikte; her vuruşun özetini döner.</summary>
        private static string Play(int seed, Func<double> frame)
        {
            var random = new Random(seed);
            MoveSession session = NewSession();
            World world = session.World;
            var mobs = new TestMobs(seed);
            for (int i = 0; i < 6; i++) mobs.Units.Add(world.AddUnit(new Cell(i, 0)));
            var builder = new TestBuilder();
            var hashes = new List<string>();
            session.Pipeline.Add(BeatStage.MobMove, new CallSystem(mobs.Move));
            session.Pipeline.Add(BeatStage.Build, builder);
            session.Pipeline.Add(BeatStage.Intent, new CallSystem(mobs.Intend));
            session.Pipeline.Add(BeatStage.Intent, new CallSystem(b =>
            {
                hashes.Add($"{b.Beat}:{world.StateHash():x}");
                AssertConsistent(world, mobs.Units);
                if (b.Beat % 40 == 39) // Alan dolup kalmasın
                    for (int x = 0; x < 9; x++)
                    for (int y = 0; y < 9; y++)
                        if (world.BuildingAt(new Cell(x, y)) != 0) world.RemoveBuilding(world.BuildingAt(new Cell(x, y)));
            }));

            List<Key> keys = Keys.Random(random, 0.2, 40);
            var clicks = new List<(double time, Cell cell, int size)>();
            for (double t = 0.3; t < 40; t += random.NextDouble() * 0.8)
                clicks.Add((t, new Cell(random.Next(9), random.Next(9)), random.Next(8) == 0 ? 3 : 1));
            int key = 0, click = 0;
            for (double now = 0.1; now < 41;)
            {
                now += frame();
                while (key < keys.Count && keys[key].Time <= now) keys[key++].Send(session.Sim);
                for (; click < clicks.Count && clicks[click].time <= now; click++)
                    builder.Click(clicks[click].time, clicks[click].cell, clicks[click].size);
                session.AdvanceTo(now);
                Assert.AreEqual(session.Sim.Cell, world.CellOf(1));
                AssertConsistent(world, mobs.Units);
            }
            session.AdvanceTo(46);
            Assert.IsTrue(builder.Built > 10 && builder.Refused > 0);
            return string.Join("\n", hashes) + $"\n{builder.Built} {builder.Refused} {session.Sim.Cell}";
        }

        private static void AssertConsistent(World world, List<int> mobs)
        {
            int units = 0;
            for (int x = 0; x < world.Width; x++)
            for (int y = 0; y < world.Height; y++)
            {
                var cell = new Cell(x, y);
                int unit = world.UnitAt(cell), reserved = world.ReservedBy(cell);
                if (unit != 0)
                {
                    units++;
                    Assert.AreEqual(cell, world.CellOf(unit)); // Birim yalnız tek hücrede
                }
                if (unit != 0 && reserved != 0) Assert.AreEqual(unit, reserved);
                if (unit != 0 || reserved != 0) Assert.AreEqual(0, world.BuildingAt(cell));
            }
            Assert.AreEqual(mobs.Count + 1, units); // Kimse kaybolmadı
        }

        [Test]
        public void SameInputGivesSameWorldAtAnyFrameRateWithoutDoubleOccupancy()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                string expected = Play(seed, () => 0.002);
                Assert.AreEqual(expected, Play(seed, () => 1 / 30.0));
                Assert.AreEqual(expected, Play(seed, () => 1 / 144.0));
                var random = new Random(seed);
                Assert.AreEqual(expected, Play(seed, () => random.NextDouble() < 0.05 ? random.NextDouble() * 3 : 0.016));
            }
            Assert.IsFalse(Play(1, () => 0.01) == Play(2, () => 0.01));
        }
    }
}
