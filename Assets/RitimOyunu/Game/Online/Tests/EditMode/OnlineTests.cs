using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Online.Tests
{
    [TestFixture]
    public sealed class OnlineTests
    {
        private static readonly WeaponSettings Sword = new WeaponSettings { SheathTime = 2 }, Axe = new WeaponSettings { ThrowDistance = 8 };
        private static readonly WeaponSettings[] Weapons = { Sword, Axe };

        private static PacketReader Read(PacketWriter w)
        {
            var r = new PacketReader();
            r.Open(w.Data, w.Length);
            return r;
        }

        private static readonly AbilityEffect brew = new AbilityEffect { DamagePerSecond = 4, Duration = 6 };

        [Test]
        public void NumbersSurviveTheTrip()
        {
            var w = new PacketWriter();
            int[] numbers = { 0, 1, -1, 63, 64, -64, -65, 300, -70000, int.MaxValue, int.MinValue };
            foreach (int n in numbers) w.Int(n);
            w.Float(12.5); w.Angle(-90); w.Angle(359.999);
            PacketReader r = Read(w);
            foreach (int n in numbers) Assert.AreEqual(n, r.Int());
            Assert.AreEqual(12.5, r.Float(), 1e-9);
            Assert.AreEqual(270, r.Angle(), 0.01);
            Assert.AreEqual(0, Math.Min(r.Angle(), 0.0), 0.01);
            Assert.AreEqual(0, r.Left);
            Assert.Throws<PacketException>(() => r.Byte());
        }

        [Test]
        public void InputSurvivesTheTrip()
        {
            var frames = new List<InputFrame>();
            for (int i = 0; i < 5; i++) frames.Add(new InputFrame { Tick = 700 + i, X = i, Y = -i, Facing = 10 * i, Ran = i == 2, IsMoving = true });
            frames[1].Commands.Add(new InputCommand(InputKind.Combat, (int)CombatAction.Ability, 2, 45, 6.5));
            frames[1].Commands.Add(new InputCommand(InputKind.Room, (int)RoomAction.BuildWall, 1, extra: -4));
            frames[3].Commands.Add(new InputCommand(InputKind.Hands, 2, 1));
            frames[0].Gear = frames[1].Gear = new[] { 5001234, 125, 0, 0, 401, 0, 0, 0, 0, 0 };
            frames[2].Gear = frames[3].Gear = new[] { 5001234, 125, 0, 0, 401, 0, 215, 0, 0, 0 };
            frames[3].IsLit = true; frames[3].Equipment = 2047;
            var w = new PacketWriter();
            Codec.WriteInput(w, 33, 7, frames, frames.Count);
            PacketReader r = Read(w);
            Assert.AreEqual((int)PacketKind.Input, r.Byte());
            var back = new List<InputFrame>();
            Codec.ReadInput(r, out int note, out int world, back);
            Assert.AreEqual(33, note);
            Assert.AreEqual(7, world);
            Assert.AreEqual(5, back.Count);
            Assert.AreEqual(2047, back[3].Equipment);
            Assert.AreEqual(5001234, back[1].Gear[0]);
            Assert.AreEqual(0, back[1].Gear[6]);
            Assert.AreEqual(215, back[3].Gear[6]);
            Assert.AreEqual(0, back[4].Gear.Count);
            var history = new InputHistory();
            foreach (var frame in back) history.Add(frame);
            history.Confirm(702);
            Assert.AreEqual(215, history.ConfirmedGear[6]);
            Assert.IsTrue(back[4].Tick == 704 && back[2].Ran && !back[3].Ran && back[3].X == 3 && back[3].Y == -3);
            Assert.AreEqual(2, back[1].Commands.Count);
            Assert.AreEqual(45, back[1].Commands[0].Aim, 0.01);
            Assert.AreEqual(6.5, back[1].Commands[0].Distance, 1e-6);
            Assert.IsTrue(back[1].Commands[1].Kind == InputKind.Room && back[1].Commands[1].Value == 1 && back[1].Commands[1].Extra == -4);
            Assert.IsTrue(back[3].Commands[0].Kind == InputKind.Hands && back[3].Commands[0].Action == 2 && back[3].Commands[0].Value == 1);
            Assert.IsTrue(back[3].IsLit && !back[2].IsLit);
        }

        private static Snapshot Sample(HeroSettings heroes, AbilityEffect venom)
        {
            var s = new Snapshot { Tick = 5000, Ack = 4321, You = 1, Pvp = true, TrialFight = true, Family = 1, Day = 2, Hour = 13.5f };
            for (int i = 0; i < 2; i++)
            {
                s.Players[i] = new PlayerState { IsPresent = true, Class = 3 * i, Level = 7, Xp = 33 + i, X = 10 + i, Y = 20, Facing = 90, IsMoving = i == 0, IsLit = i == 1 };
                FighterState f = s.Fighters[i];
                f.Equipment = 530; f.HealthFlask = new FlaskState(80, 261, .1); f.ManaFlask = new FlaskState(67);
                f.IsPresent = true; f.Health = 80 - i; f.Stamina = 50; f.Mana = 30; f.Phase = FighterPhase.Windup; f.PhaseStart = 4990; f.PhaseEnd = 5010; f.Team = i;
                f.Casting = heroes.Kits[i].Abilities[2]; f.CastingSlot = 2; f.CastingPower = 1.25; f.CastingKey = f.Casting;
                f.Effects.Add(new FighterState.Effect { Settings = venom, Name = "Zehir", Source = 0, StartTick = 4900, EndTick = 5100, Scale = 1, Power = 0.5 });
                f.Effects.Add(new FighterState.Effect { Settings = heroes.Kits[0].Abilities[0].TargetEffect, Name = heroes.Kits[0].Abilities[0].Name, Source = 1, StartTick = 4950, EndTick = 5200, Scale = 1, Power = 1 });
                f.Weapons[i] = Sword; f.Weapons[1 - i] = Axe; f.Hand = i; f.IsWeaponAway = i == 1; f.IsDrawing = i == 0; f.IsThrowing = i == 1; f.IsSwapping = true; f.IsCounterReady = true;
                f.SwapEnd = 5020; f.SheathReadyTick = 5100; f.StuckEnd = 5050; f.StuckTarget = 0; f.Charge = 12;
                f.PressTick = int.MinValue / 2; f.LastHarmTick = 4999; f.BlockHeld = true;
                f.Form = BodyForm.Angel; f.FormEnd = 5400; f.Balance = -40; f.Shield = 12.5; f.ShieldEnd = 5100;
                f.Cooldowns.Add(new FighterState.Cooldown { Key = heroes.Kits[i].Abilities[1], StartTick = 4800, EndTick = 5300 });
            }
            s.Creatures.Add(new CreatureState { Id = 12, X = 5, Y = 6, FaceX = 0.6f, FaceY = 0.8f, Mood = Mood.Charge, Health = 40, MaxHealth = 60, Taken = 20, IsMoving = true, Watching = 1, IsAfflicted = true, Poisons = 3, Splinters = 6 });
            s.Creatures.Add(new CreatureState { Id = 13, Mood = Mood.Dead, MaxHealth = 60, Taken = 60, Watching = -1 });
            s.Creatures.Add(new CreatureState { Id = 14, X = 1, Y = 2, Mood = Mood.Calm, Health = 60, MaxHealth = 60, Watching = OnlineRules.MaxPlayers + 2 }); // tarete bakıyor
            s.Stuck.Add((-5000012, 7));
            s.Turrets.Add(new TurretState { Slot = 2, Number = 40, Owner = 1, X = 3.5, Z = -4.5, Facing = 90, Health = 31.5, AngerEnd = 5100, ShotTick = 4990, ShotX = 7, ShotZ = -4, Splinters = 5 });
            s.BossesBeaten = 129; s.Drops.Add(new SharedDrop { Id = 4, What = 99, X = 5, Y = 6 });
            s.Notes.Add(new Note { Number = 88, Tick = 5000, Kind = NoteKind.Boss, What = (int)BossEventKind.Beaten, A = 0, B = 99, X = 5, Y = 6 });
            s.Notes.Add(new Note { Number = 89, Tick = 5000, Kind = NoteKind.Loot, A = 0, B = 99, X = 5, Y = 6 });
            s.Camp.Number = 22; s.Camp.Opened = 1 << 31 | 5; s.Camp.Stage = CampStage.Key; s.Camp.Wave = 4; s.Camp.KeyHolder = 1; s.Camp.Broken = 5;
            s.Camp.Orbs.Add(new XpOrb { Id = 7, Amount = 20, IsGold = true, X = 3, Y = 4 });
            s.Dangers.Add(new DangerState { Id = 3, Creature = 12, Attack = 1, Start = -10, Hit = 25, X = 8, Y = 9, DirX = 0.6f, DirY = 0.8f, Radius = 4.5f });
            s.Notes.Add(new Note { Number = 92, Tick = 5000, Kind = NoteKind.Camp, What = (int)CampEventKind.OrbTaken, A = 1, B = 20, X = 3, Y = 4 });
            s.Notes.Add(new Note { Number = 90, Tick = 4998, Kind = NoteKind.Combat, What = (int)CombatEventKind.Hit, A = 0, B = 1 });
            s.Notes.Add(new Note { Number = 91, Tick = 4999, Kind = NoteKind.Creature, What = 1, A = 12, X = 3, Y = 4 });
            return s;
        }

        [Test]
        public void SnapshotSurvivesTheTrip()
        {
            var heroes = new HeroSettings();
            var venom = new AbilityEffect { DamagePerSecond = 3, Duration = 2 };
            var codec = new Codec(heroes, () => venom, () => brew, 0, Weapons);
            var w = new PacketWriter();
            Snapshot sent = Sample(heroes, venom);
            HeroKit knight = heroes.KitOf(10);
            sent.Fighters[0].Bonds.AddRange(new[] { 1, ~12 });
            sent.Fighters[0].Cage = knight.Abilities[3];
            sent.Fighters[0].CageX = 7; sent.Fighters[0].CageZ = -8; sent.Fighters[0].CageRadius = 6; sent.Fighters[0].CageStart = 4900; sent.Fighters[0].CageEnd = 5260;
            sent.Fighters[0].Effects.Add(new FighterState.Effect { Settings = knight.Trait.Splinter, Source = 1, StartTick = 4990, EndTick = 5470, Scale = 1, Power = 5 });
            codec.WriteSnapshot(w, sent);
            PacketReader r = Read(w);
            Assert.AreEqual((int)PacketKind.Snapshot, r.Byte());
            Snapshot s = codec.ReadSnapshot(r);
            Assert.AreEqual(0, r.Left);
            Assert.IsTrue(s.Tick == 5000 && s.Ack == 4321 && s.You == 1 && s.Pvp && s.Family == 1 && s.Day == 2);
            Assert.IsTrue(s.Players[0].IsMoving && !s.Players[1].IsMoving && s.Players[1].Class == 3 && !s.Players[2].IsPresent && s.Fighters[2].Phase == FighterPhase.Dead);
            FighterState other = s.Fighters[0], own = s.Fighters[1];
            Assert.AreEqual(530, other.Equipment);
            Assert.AreEqual(80, own.HealthFlask.Charge);
            Assert.AreEqual(261, own.HealthFlask.Left);
            Assert.AreEqual(.1, own.HealthFlask.Rate, 1e-6);
            Assert.AreEqual(67, own.ManaFlask.Charge);
            Assert.IsTrue(other.Casting == heroes.Kits[0].Abilities[2] && own.CastingKey == heroes.Kits[1].Abilities[2]);
            Assert.IsTrue(own.PhaseStart == 4990 && own.PhaseEnd == 5010 && own.PressTick < -1000000 && own.LastHarmTick == 4999 && own.BlockHeld);
            Assert.IsTrue(s.Players[1].IsLit && !s.Players[0].IsLit);
            Assert.IsTrue(own.Weapons[1] == Sword && own.Weapons[0] == Axe && own.Hand == 1 && own.IsWeaponAway && own.IsThrowing && !own.IsDrawing && own.IsSwapping && own.IsCounterReady);
            Assert.IsTrue(own.SwapEnd == 5020 && own.SheathReadyTick == 5100 && own.StuckEnd == 5050 && own.StuckTarget == 0 && own.Charge == 12 && other.Charge == 12);
            FighterState.Effect splinter = other.Effects[other.Effects.Count - 1];
            Assert.IsTrue(splinter.Settings == knight.Trait.Splinter && splinter.Name == CombatSim.SplinterName && splinter.Power == 5 && splinter.EndTick == 5470);
            Assert.IsTrue(other.Cage == knight.Abilities[3] && other.CageX == 7 && other.CageZ == -8 && other.CageRadius == 6 && other.CageStart == 4900 && other.CageEnd == 5260 && own.Cage == null && own.Bonds.Count == 0);
            Assert.IsTrue(other.Bonds.Count == 2 && other.Bonds[0] == 1 && other.Bonds[1] == ~12 && s.Creatures[0].Splinters == 6);
            s.MakeLocal();
            Assert.IsTrue(other.Bonds[0] == 0 && other.Bonds[1] == ~12); // bağ misafirin kendisinde
            Assert.AreEqual(1, s.Fighters[0].StuckTarget); // oda sahibi misafirde 1 numaradır
            s.MakeLocal();
            Assert.IsTrue(other.Weapons[0] == Sword && other.Hand == 0 && other.IsDrawing && !other.IsWeaponAway);
            Assert.AreEqual(79, own.Health, 1e-4);
            Assert.IsTrue(own.Effects.Count == 2 && own.Effects[0].Settings == venom && own.Effects[1].Settings == heroes.Kits[0].Abilities[0].TargetEffect && own.Effects[1].Source == 1);
            Assert.IsTrue(other.Form == BodyForm.Angel && other.FormEnd == 5400 && other.Balance == -40 && own.Shield == 12.5 && own.ShieldEnd == 5100);
            Assert.IsTrue(own.Cooldowns.Count == 1 && own.Cooldowns[0].Key == heroes.Kits[1].Abilities[1] && own.Cooldowns[0].EndTick == 5300);
            Assert.AreEqual(0, other.Cooldowns.Count); // başkasının beklemesi gitmez
            Assert.IsTrue(s.Creatures[0].Id == 12 && s.Creatures[0].Mood == Mood.Charge && s.Creatures[0].Watching == 1 && s.Creatures[1].Mood == Mood.Dead);
            Assert.AreEqual(0.6, s.Creatures[0].FaceX, 0.001);
            Assert.IsTrue(s.Notes.Count == 5 && s.Notes[3].Tick == 4998 && s.Notes[4].Y == 4 && s.Notes[2].X == 3 && s.Notes[2].B == 20);
            Assert.IsTrue(s.TrialFight && s.Players[1].Xp == 34);
            Assert.IsTrue(s.BossesBeaten == 129 && s.Drops.Count == 1 && s.Drops[0].Id == 4 && s.Drops[0].What == 99 && s.Drops[0].Y == 6);
            Assert.IsTrue(s.Notes[0].A == 0 && s.Notes[0].Y == 6 && s.Notes[1].A == 0 && s.Notes[1].B == 99); // iki kez çevrildi; boss sırası hiç çevrilmez
            Assert.IsTrue(s.Camp.Number == 22 && s.Camp.Opened == (1 << 31 | 5) && s.Camp.Stage == CampStage.Key && s.Camp.Wave == 4 && s.Camp.KeyHolder == 1 && !s.Camp.KeyOnGround && s.Camp.Broken == 5);
            Assert.IsTrue(s.Camp.Orbs.Count == 1 && s.Camp.Orbs[0].Id == 7 && s.Camp.Orbs[0].Amount == 20 && s.Camp.Orbs[0].IsGold && s.Camp.Orbs[0].Y == 4);
            Assert.IsTrue(s.Dangers.Count == 1 && s.Dangers[0].Creature == 12 && s.Dangers[0].Attack == 1 && s.Dangers[0].Start == -10 && s.Dangers[0].Hit == 25 && s.Dangers[0].Radius == 4.5f);
            Assert.AreEqual(0.8, s.Dangers[0].DirY, 0.001);
            Assert.IsTrue(s.Creatures[0].Poisons == 3 && s.Creatures[0].IsAfflicted && s.Creatures[0].Health == 40 && s.Creatures[2].Poisons == 0 && s.Creatures[2].Watching == OnlineRules.MaxPlayers + 2);
            Assert.AreEqual((-5000012, 7), s.Stuck.Single());
            TurretState t = s.Turrets.Single();
            Assert.IsTrue(t.Slot == 2 && t.Number == 40 && t.Owner == 1 && t.X == 3.5 && t.Z == -4.5 && t.Health == 31.5 && t.AngerEnd == 5100 && t.ShotTick == 4990 && t.ShotX == 7 && t.ShotZ == -4 && t.Splinters == 5);
            Assert.AreEqual(90, t.Facing, 0.01);
        }

        /// <summary>Misafir kendini 0, oda sahibini kendi numarasında görür; vuran ve hedef de buna göre döner.</summary>
        [Test]
        public void GuestSeesItselfAsPlayerZero()
        {
            var venom = new AbilityEffect { DamagePerSecond = 3, Duration = 2 };
            Snapshot s = Sample(new HeroSettings(), venom);
            s.MakeLocal();
            Assert.IsTrue(s.Players[0].X == 11 && s.Players[1].X == 10 && s.Fighters[0].Cooldowns[0].EndTick == 5300);
            Assert.IsTrue(s.Notes[3].A == 1 && s.Notes[3].B == 0 && s.Notes[4].A == 12 && s.Notes[2].A == 0 && s.Notes[0].A == 0 && s.Notes[1].A == 1 && s.Camp.KeyHolder == 0);
            Assert.IsTrue(s.Turrets[0].Owner == 0 && s.Creatures[2].Watching == OnlineRules.MaxPlayers + 2);
            Assert.IsTrue(s.Creatures[0].Watching == 0 && s.Fighters[0].Effects[0].Source == 1);
            Assert.IsTrue(Snapshot.Local(2, 1) == 2 && Snapshot.Local(0, 3) == 3 && Snapshot.Local(3, 3) == 0);
        }

        [Test]
        public void BothPoisonsOutsideAbilitiesKeepTheirIdentity()
        {
            var heroes = new HeroSettings();
            var venom = new AbilityEffect { DamagePerSecond = 3, Duration = 2 };
            var codec = new Codec(heroes, () => venom, () => brew, 0, Weapons);
            Snapshot sent = Sample(heroes, venom);
            sent.Fighters[0].Effects.Add(new FighterState.Effect { Settings = brew, Source = 1, EndTick = 5300, Scale = 1, Power = 1 });
            var w = new PacketWriter();
            codec.WriteSnapshot(w, sent);
            PacketReader r = Read(w);
            r.Byte();
            List<FighterState.Effect> back = codec.ReadSnapshot(r).Fighters[0].Effects;
            Assert.IsTrue(back.Count == 3 && back[0].Settings == venom && back[2].Settings == brew && back[2].Name == CombatSim.BrewName && back[2].EndTick == 5300);
        }

        /// <summary>Kopmuş ya da kurcalanmış paket yalnız PacketException atmalı; başka hata oyunu durdurur.</summary>
        [Test]
        public void BrokenPacketsAreRefusedQuietly()
        {
            var heroes = new HeroSettings();
            var venom = new AbilityEffect();
            var codec = new Codec(heroes, () => venom, () => brew, 0, Weapons);
            var w = new PacketWriter();
            codec.WriteSnapshot(w, Sample(heroes, venom));
            var random = new Random(3);
            var frames = new List<InputFrame>();
            for (int i = 0; i < 4000; i++)
            {
                byte[] data = w.Data.Take(w.Length).ToArray();
                for (int k = random.Next(1, 6); k > 0; k--) data[random.Next(1, data.Length)] = (byte)random.Next(256);
                var r = new PacketReader();
                r.Open(data, random.Next(2) == 0 ? data.Length : random.Next(1, data.Length));
                r.Byte();
                try { if (i % 2 == 0) codec.ReadSnapshot(r); else Codec.ReadInput(r, out _, out _, frames); }
                catch (PacketException) { }
            }
        }

        [Test]
        public void OtherVersionOrSettingsAreRefused()
        {
            var venom = new AbilityEffect();
            var changed = new HeroSettings();
            changed.Kits[0].Abilities[0].Damage += 1;
            var a = new Codec(new HeroSettings(), () => venom, () => brew);
            var b = new Codec(changed, () => venom, () => brew);
            var w = new PacketWriter();
            a.WriteHello(w, 5);
            PacketReader r = Read(w);
            r.Byte();
            Assert.IsTrue(new Codec(new HeroSettings(), () => venom, () => brew).ReadHello(r, out int c) && c == 5);
            r = Read(w);
            r.Byte();
            Assert.IsFalse(b.ReadHello(r, out _));
            r = Read(w);
            r.Byte();
            Assert.IsFalse(new Codec(new HeroSettings(), () => venom, () => brew, 0, Weapons).ReadHello(r, out _)); // silahları farklı
            Assert.IsTrue(new Codec(new HeroSettings(), () => venom, () => brew, 0, Weapons).Weapon(3) == null);
        }

        /// <summary>Paketlerin üçte biri kaybolsa ve sırası bozulsa da her tik bir kez, sırayla işlenir.</summary>
        [Test]
        public void NoInputIsLostOrRepeated()
        {
            var random = new Random(11);
            var history = new InputHistory();
            var queue = new InputQueue();
            var taken = new List<int>();
            var air = new List<(int At, InputFrame[] Frames)>();
            var acks = new List<(int At, int Ack)>();
            var now = new List<InputFrame>();
            for (int t = 0; t < 3000; t++)
            {
                history.Add(new InputFrame { Tick = 100 + t });
                if (random.Next(3) > 0) air.Add((t + 3 + random.Next(6), history.Pending.Take(64).ToArray()));
                foreach (var p in air.Where(p => p.At <= t).ToList()) { queue.Add(p.Frames); air.Remove(p); }
                queue.Take(now);
                taken.AddRange(now.Select(f => f.Tick));
                if (random.Next(3) > 0) acks.Add((t + 4, queue.Ack));
                foreach (var p in acks.Where(p => p.At <= t).ToList()) { history.Confirm(p.Ack); acks.Remove(p); }
                Assert.LessOrEqual(queue.Waiting, 40);
            }
            Assert.IsTrue(taken.SequenceEqual(Enumerable.Range(100, taken.Count)));
            Assert.GreaterOrEqual(taken.Count, 2950);
        }

        [Test]
        public void ViewFlowsEvenlyOverUnevenPackets()
        {
            var random = new Random(4);
            var buffer = new SnapshotBuffer();
            var air = new List<(int At, Snapshot S)>();
            var passed = new List<Snapshot>();
            int last = -1, stuck = 0;
            double view = -1;
            for (int t = 0; t < 2000; t++)
            {
                if (t % 2 == 0 && random.Next(20) > 0) air.Add((t + 6 + random.Next(3), new Snapshot { Tick = 9000 + t }));
                foreach (var p in air.Where(p => p.At <= t).ToList()) { buffer.Add(p.S); air.Remove(p); }
                buffer.Advance(passed);
                foreach (Snapshot s in passed) { Assert.IsTrue(s.Tick > last); last = s.Tick; }
                if (t > 100)
                {
                    Assert.IsTrue(buffer.View > view + 0.9 && buffer.View < view + 1.1);
                    if (buffer.Next == null) stuck++;
                }
                view = buffer.View;
            }
            Assert.LessOrEqual(stuck, 40); // 1900 tikte en çok kırk kez sıradakini bekler
        }

        [Test]
        public void NotesRepeatUntilTaken()
        {
            var log = new NoteLog();
            var seen = new List<Note>();
            for (int i = 0; i < 5; i++) log.Add(i, NoteKind.Combat, i, 0);
            log.CopyAfter(2, seen, 64);
            Assert.IsTrue(seen.Count == 3 && seen[0].Number == 3);
            log.Forget(4);
            log.CopyAfter(0, seen, 64);
            Assert.IsTrue(seen.Count == 1 && seen[0].Number == 5);
        }
    }
}
