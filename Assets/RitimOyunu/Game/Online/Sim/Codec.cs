using System;
using System.Collections.Generic;
using System.Reflection;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Online.Sim
{
    public enum PacketKind { Hello, Refused, Input, Snapshot, Bye, World }
    public enum RefuseReason { Full, OtherVersion }

    /// <summary>
    /// Kayıtları bayta çevirir. Yetenekler ve silahlar sıra numarasıyla gider; bu yüzden iki tarafın ayar dosyaları aynı olmalıdır,
    /// SettingsKey bunu bağlanırken karşılaştırır.
    /// </summary>
    public sealed partial class Codec
    {
        private const int MaxCreatures = 400, MaxNotes = 64, MaxCommands = 64, MaxFrames = 64, MaxEffects = 64, MaxOrbs = 100, MaxDangers = 100, MaxBonds = 8, MaxPoisons = 255, MaxStuck = 255;
        /// <summary>Bundan eski tikler "hiç olmadı" diye gider; hiçbir kural bu kadar geriye bakmaz.</summary>
        private const int OldestTick = 60 * 60 * 5;
        private const int Never = int.MinValue / 2;
        /// <summary>Haritadaki son karakterin sıra numarası.</summary>
        private const int LastClass = 10;

        private readonly List<AbilitySettings> _abilities = new List<AbilitySettings>();
        private readonly Dictionary<AbilitySettings, int> _numbers = new Dictionary<AbilitySettings, int>();
        private readonly Dictionary<AbilityEffect, int> _effects = new Dictionary<AbilityEffect, int>();
        private readonly List<(AbilityEffect Effect, string Name)> _effectList = new List<(AbilityEffect, string)>();
        private readonly Func<AbilityEffect> _venom, _brew;
        private readonly List<WeaponSettings> _weapons = new List<WeaponSettings>();

        public int SettingsKey { get; }

        /// <param name="world">Haritanın iki tarafta da aynı olması gereken sayıları.</param>
        /// <param name="venom">Darbelerin bıraktığı zehir; ayar oynarken değişebildiği için her seferinde sorulur.</param>
        /// <param name="brew">Simyacının düz vuruşunun zehri.</param>
        /// <param name="weapons">Ele alınabilen bütün silahlar; iki tarafta da aynı sırada.</param>
        public Codec(HeroSettings heroes, Func<AbilityEffect> venom, Func<AbilityEffect> brew, int world = 0, IEnumerable<WeaponSettings> weapons = null)
        {
            _venom = venom ?? throw new ArgumentNullException(nameof(venom));
            _brew = brew ?? throw new ArgumentNullException(nameof(brew));
            int key = 17 + world;
            foreach (HeroKit kit in heroes.Kits)
            {
                foreach (AbilitySettings a in kit.Abilities) Add(a, ref key);
                foreach (AbilitySettings a in kit.Masteries) Add(a, ref key);
                foreach (HeroForm form in kit.Forms) foreach (AbilitySettings a in form.Abilities) Add(a, ref key);
                if (kit.Trait.Kind == TraitKind.None) continue;
                AddEffect(kit.Trait.Devil, "Şeytan");
                AddEffect(kit.Trait.Angel, "Melek");
                AddEffect(kit.Trait.Splinter, CombatSim.SplinterName);
                AddFields(kit.Trait, ref key);
            }
            if (weapons != null) foreach (WeaponSettings w in weapons) Add(w, ref key);
            unchecked { SettingsKey = key * 31 + (int)Math.Round(heroes.HealthPerLevel * 1000) + heroes.MaxLevel * 7 + heroes.XpPerLevel * 101 + heroes.XpGrowth * 1009; }
        }

        private void Add(WeaponSettings w, ref int key)
        {
            _weapons.Add(w);
            _effects[w.AllyEffect] = _effectList.Count;
            _effectList.Add((w.AllyEffect, "Silah"));
            _effects[w.FoeEffect] = _effectList.Count;
            _effectList.Add((w.FoeEffect, "Silah"));
            AddFields(w, ref key);
        }

        /// <summary>Silahın bütün sayıları ada göre sırayla; yeni eklenen bir alan unutulmasın.</summary>
        private static void AddFields(object settings, ref int key)
        {
            FieldInfo[] fields = settings.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fields, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (FieldInfo field in fields)
            {
                object value = field.GetValue(settings);
                if (value is AbilityEffect effect) { AddFields(effect, ref key); continue; }
                double v = value is bool on ? on ? 1 : 0 : value is double d ? d : Convert.ToInt32(value);
                unchecked { key = key * 31 + (int)Math.Round(v * 1000); }
            }
        }

        /// <summary>Silahın paketteki numarası; boş el ve bilinmeyen silah 0.</summary>
        public int WeaponNumber(WeaponSettings weapon) => weapon == null ? 0 : _weapons.IndexOf(weapon) + 1;
        /// <summary>Numaranın silahı; 0 ve bilinmeyen numara boş el.</summary>
        public WeaponSettings Weapon(int number) => number > 0 && number <= _weapons.Count ? _weapons[number - 1] : null;

        private void AddEffect(AbilityEffect effect, string name)
        {
            _effects[effect] = _effectList.Count;
            _effectList.Add((effect, name));
        }

        private void Add(AbilitySettings a, ref int key)
        {
            _numbers[a] = _abilities.Count;
            AddEffect(a.SelfEffect, a.Name);
            AddEffect(a.TargetEffect, a.Name);
            _abilities.Add(a);
            AddFields(a.Lasting, ref key);
            AddFields(a.Summon, ref key);
            AddFields(a.Bond, ref key);
            AddFields(a.Cage, ref key);
            foreach (double v in new[] { (double)a.Shape, (double)a.Type, a.Windup, a.Strike, a.Recovery, a.Damage, a.Hits, a.Range, a.Radius, a.Cooldown, a.Dash, a.Speed, a.Push, a.MoveScale, a.SelfEffect.Duration, a.TargetEffect.Duration,
                a.TargetEffect.DamagePerSecond, a.ManaCost, a.Heal, a.AllyRadius, a.Channel ? 1 : 0, a.Pulse ? 1 : 0, (double)a.Turret,
                a.HealthCost, a.HealthShare, a.HealPerTarget, a.CalmTime, a.CharmTime, a.Shield, a.ShieldTime, a.Balance, a.BalanceOnward, a.BalanceRate, a.FormTime, (double)a.Mark, a.SealBonus,
                a.Spreads ? 1 : 0, a.BreaksBalance ? 1 : 0, a.SealRefreshes ? 1 : 0, a.BlastsAtEnd ? 1 : 0, a.Frees ? 1 : 0, a.Splinters, a.Interval, a.ManaPerSecond, a.TargetEffect.MoveSpeed })
                unchecked { key = key * 31 + (int)Math.Round(v * 1000); }
        }

        // ---- bağlanma

        public void WriteHello(PacketWriter w, int classIndex) { w.Clear(); w.Byte((int)PacketKind.Hello); w.Int(OnlineRules.Version); w.Int(SettingsKey); w.Byte(classIndex); }

        /// <summary>Sürüm ya da ayarlar farklıysa false.</summary>
        public bool ReadHello(PacketReader r, out int classIndex)
        {
            classIndex = 0;
            if (r.Int() != OnlineRules.Version || r.Int() != SettingsKey) return false;
            classIndex = r.Byte();
            if (classIndex > LastClass) throw new PacketException("Böyle bir karakter yok.");
            return true;
        }

        public static void WriteRefused(PacketWriter w, RefuseReason reason) { w.Clear(); w.Byte((int)PacketKind.Refused); w.Byte((int)reason); }
        public static void WriteBye(PacketWriter w) { w.Clear(); w.Byte((int)PacketKind.Bye); }

        // ---- misafirden oda sahibine

        /// <param name="lastNote">Aldığı son olayın numarası; oda sahibi onları bir daha yollamaz.</param>
        /// <param name="lastWorld">Aldığı son ortak dünyanın sürümü.</param>
        public static void WriteInput(PacketWriter w, int lastNote, int lastWorld, IReadOnlyList<InputFrame> frames, int count)
        {
            w.Clear();
            w.Byte((int)PacketKind.Input);
            w.Int(lastNote); w.Int(lastWorld);
            count = Math.Min(Math.Min(count, frames.Count), MaxFrames);
            w.Int(count);
            for (int i = 0; i < count; i++)
            {
                InputFrame f = frames[i];
                int commands = Math.Min(f.Commands.Count, MaxCommands);
                if (i == 0) w.Int(f.Tick); // ötekiler ardışıktır
                // A packet is self-contained. Consecutive ticks normally share the same immutable loadout.
                bool changed = i == 0 ? f.Gear.Count > 0 : !ReferenceEquals(f.Gear, frames[i - 1].Gear);
                w.Flags(f.Ran, f.IsMoving, f.IsRunning, f.IsCrouching, commands > 0, f.IsLit, changed);
                if (changed)
                {
                    w.Int(f.Gear.Count);
                    for (int slot = 0; slot < f.Gear.Count; slot++) w.Int(f.Gear[slot]);
                }
                w.Int(f.Equipment); w.Float(f.X); w.Float(f.Y); w.Angle(f.Facing);
                if (commands == 0) continue;
                w.Int(commands);
                for (int k = 0; k < commands; k++)
                {
                    InputCommand c = f.Commands[k];
                    w.Byte((int)c.Kind); w.Byte(c.Action); w.Int(c.Value);
                    if (c.Kind == InputKind.Combat) { w.Angle(c.Aim); w.Float(c.Distance); }
                    else if (c.Kind == InputKind.Room) w.Int(c.Extra);
                }
            }
        }

        public static void ReadInput(PacketReader r, out int lastNote, out int lastWorld, List<InputFrame> frames)
        {
            frames.Clear();
            lastNote = r.Int(); lastWorld = r.Int();
            int count = r.Count(MaxFrames), first = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == 0) first = r.Int();
                int flags = r.Byte();
                IReadOnlyList<int> gear = i > 0 ? frames[i - 1].Gear : Array.Empty<int>();
                if ((flags & 64) != 0)
                {
                    var codes = new int[r.Count(10)];
                    for (int slot = 0; slot < codes.Length; slot++) codes[slot] = r.Int();
                    gear = codes;
                }
                var f = new InputFrame
                {
                    Tick = first + i, Ran = (flags & 1) != 0, IsMoving = (flags & 2) != 0, IsRunning = (flags & 4) != 0, IsCrouching = (flags & 8) != 0, IsLit = (flags & 32) != 0,
                    Gear = gear, Equipment = r.Int(), X = r.Float(), Y = r.Float(), Facing = r.Angle()
                };
                frames.Add(f);
                if ((flags & 16) == 0) continue;
                int commands = r.Count(MaxCommands);
                for (int k = 0; k < commands; k++)
                {
                    int kind = r.Byte(), action = r.Byte(), value = r.Int();
                    if (kind > (int)InputKind.Hands) throw new PacketException("Bilinmeyen komut.");
                    f.Commands.Add(kind == (int)InputKind.Combat ? new InputCommand(InputKind.Combat, action, value, r.Angle(), r.Float())
                        : new InputCommand((InputKind)kind, action, value, extra: kind == (int)InputKind.Room ? r.Int() : 0));
                }
            }
        }

        // ---- oda sahibinden misafire

        public void WriteSnapshot(PacketWriter w, Snapshot s)
        {
            w.Clear();
            w.Byte((int)PacketKind.Snapshot);
            w.Int(s.Tick); w.Int(s.Ack); w.Byte(s.You); w.Flags(s.Pvp, s.TrialFight); w.Byte(s.Family); w.Int(s.Day); w.Float(s.Hour);
            for (int i = 0; i < s.Players.Length; i++)
            {
                PlayerState p = s.Players[i];
                w.Flags(p.IsPresent, p.IsMoving, p.IsRunning, p.IsCrouching, p.IsLit);
                if (!p.IsPresent) continue;
                w.Byte(p.Class); w.Int(p.Level); w.Int(p.Xp); w.Float(p.X); w.Float(p.Y); w.Angle(p.Facing);
                WriteFighter(w, s.Fighters[i], s.Tick, i == s.You);
            }
            int creatures = Math.Min(s.Creatures.Count, MaxCreatures), notes = Math.Min(s.Notes.Count, MaxNotes);
            w.Int(creatures);
            for (int i = 0; i < creatures; i++) WriteCreature(w, s.Creatures[i]);
            WriteCamp(w, s);
            int drops = Math.Min(s.Drops.Count, SharedDrops.Most);
            w.Byte(s.BossesBeaten); w.Byte(drops);
            for (int i = 0; i < drops; i++) { SharedDrop d = s.Drops[i]; w.Int(d.Id); w.Int(d.What); w.Float(d.X); w.Float(d.Y); }
            int turrets = Math.Min(s.Turrets.Count, TurretField.MaxCount);
            w.Byte(turrets);
            for (int i = 0; i < turrets; i++) WriteTurret(w, s.Turrets[i], s.Tick);
            int stuck = Math.Min(s.Stuck.Count, MaxStuck);
            w.Byte(stuck);
            for (int i = 0; i < stuck; i++) { w.Int(s.Stuck[i].Target); w.Byte(s.Stuck[i].Count); }
            w.Int(notes);
            for (int i = 0; i < notes; i++)
            {
                Note n = s.Notes[i];
                w.Int(n.Number); w.Int(s.Tick - n.Tick); w.Byte((int)n.Kind); w.Byte(n.What); w.Int(n.A); w.Int(n.B);
                if (HasPlace(n.Kind)) { w.Float(n.X); w.Float(n.Y); }
            }
        }

        public Snapshot ReadSnapshot(PacketReader r)
        {
            var s = new Snapshot { Tick = r.Int(), Ack = r.Int(), You = r.Byte() };
            int room = r.Byte();
            s.Pvp = (room & 1) != 0; s.TrialFight = (room & 2) != 0; s.Family = r.Byte(); s.Day = r.Int(); s.Hour = r.Float();
            if (s.You >= OnlineRules.MaxPlayers || s.Family > 2) throw new PacketException("Bozuk durum.");
            for (int i = 0; i < s.Players.Length; i++)
            {
                int flags = r.Byte();
                s.Fighters[i].IsPresent = (flags & 1) != 0;
                if ((flags & 1) == 0) { s.Fighters[i].Phase = FighterPhase.Dead; continue; }
                var p = new PlayerState { IsPresent = true, IsMoving = (flags & 2) != 0, IsRunning = (flags & 4) != 0, IsCrouching = (flags & 8) != 0, IsLit = (flags & 16) != 0, Class = r.Byte(), Level = r.Int(), Xp = r.Int(), X = r.Float(), Y = r.Float(), Facing = r.Angle() };
                if (p.Class > LastClass) throw new PacketException("Böyle bir karakter yok.");
                s.Players[i] = p;
                ReadFighter(r, s.Fighters[i], s.Tick, i == s.You);
            }
            for (int i = r.Count(MaxCreatures); i > 0; i--) s.Creatures.Add(ReadCreature(r));
            ReadCamp(r, s);
            s.BossesBeaten = r.Byte();
            int drops = r.Byte();
            if (drops > SharedDrops.Most) throw new PacketException("Bozuk ganimet.");
            for (; drops > 0; drops--) s.Drops.Add(new SharedDrop { Id = r.Int(), What = r.Int(), X = r.Float(), Y = r.Float() });
            for (int i = r.Byte(); i > 0; i--) s.Turrets.Add(ReadTurret(r, s.Tick));
            for (int i = r.Byte(); i > 0; i--) s.Stuck.Add((r.Int(), r.Byte()));
            for (int i = r.Count(MaxNotes); i > 0; i--)
            {
                var n = new Note { Number = r.Int(), Tick = s.Tick - r.Int(), Kind = (NoteKind)r.Byte(), What = r.Byte(), A = r.Int(), B = r.Int() };
                if (HasPlace(n.Kind)) { n.X = r.Float(); n.Y = r.Float(); }
                s.Notes.Add(n);
            }
            return s;
        }

        private static bool HasPlace(NoteKind kind) => kind == NoteKind.Creature || kind == NoteKind.Camp || kind == NoteKind.Boss || kind == NoteKind.Loot;

        private static void WriteCamp(PacketWriter w, Snapshot s)
        {
            CampState c = s.Camp;
            w.Byte(c.Number); w.Int(c.Opened); w.Byte((int)c.Stage); w.Byte(c.Wave); w.Byte(c.Left); w.Int(c.KeyHolder); w.Bool(c.KeyOnGround); w.Int(c.Broken);
            if (c.KeyOnGround) { w.Float(c.KeyX); w.Float(c.KeyY); }
            int orbs = Math.Min(c.Orbs.Count, MaxOrbs), dangers = Math.Min(s.Dangers.Count, MaxDangers);
            w.Int(orbs);
            for (int i = 0; i < orbs; i++) { XpOrb o = c.Orbs[i]; w.Int(o.Id); w.Int(o.Amount); w.Bool(o.IsGold); w.Float(o.X); w.Float(o.Y); }
            w.Int(dangers);
            for (int i = 0; i < dangers; i++)
            {
                DangerState d = s.Dangers[i];
                w.Int(d.Id); w.Int(d.Creature); w.Byte(d.Attack); w.Int(d.Start); w.Int(d.Hit); w.Float(d.X); w.Float(d.Y); w.Angle(Math.Atan2(d.DirX, d.DirY) * 180 / Math.PI); w.Float(d.Radius);
            }
        }

        private static void ReadCamp(PacketReader r, Snapshot s)
        {
            CampState c = s.Camp;
            c.Number = r.Byte(); c.Opened = r.Int(); c.Stage = (CampStage)r.Byte(); c.Wave = r.Byte(); c.Left = r.Byte(); c.KeyHolder = r.Int(); c.KeyOnGround = r.Bool(); c.Broken = r.Int();
            if (c.Number >= CampWorld.MaxCamps || c.Stage > CampStage.Open || c.KeyHolder < -1 || c.KeyHolder >= OnlineRules.MaxPlayers) throw new PacketException("Bozuk kamp.");
            if (c.KeyOnGround) { c.KeyX = r.Float(); c.KeyY = r.Float(); }
            for (int i = r.Count(MaxOrbs); i > 0; i--) c.Orbs.Add(new XpOrb { Id = r.Int(), Amount = r.Int(), IsGold = r.Bool(), X = r.Float(), Y = r.Float() });
            for (int i = r.Count(MaxDangers); i > 0; i--)
            {
                var d = new DangerState { Id = r.Int(), Creature = r.Int(), Attack = r.Byte(), Start = r.Int(), Hit = r.Int(), X = r.Float(), Y = r.Float() };
                double way = r.Angle() * Math.PI / 180;
                d.DirX = (float)Math.Sin(way); d.DirY = (float)Math.Cos(way); d.Radius = r.Float();
                s.Dangers.Add(d);
            }
        }

        private static void WriteTurret(PacketWriter w, in TurretState t, int now)
        {
            w.Byte(t.Slot); w.Byte(t.Owner); w.Int(t.Number); w.Float((float)t.X); w.Float((float)t.Z); w.Angle(t.Facing); w.Float((float)t.Health);
            WriteTick(w, t.AngerEnd, now); WriteTick(w, t.ShotTick, now); w.Float((float)t.ShotX); w.Float((float)t.ShotZ); w.Byte(t.Splinters);
        }

        private static TurretState ReadTurret(PacketReader r, int now)
        {
            var t = new TurretState
            {
                Slot = r.Byte(), Owner = r.Byte(), Number = r.Int(), X = r.Float(), Z = r.Float(), Facing = r.Angle(), Health = r.Float(),
                AngerEnd = ReadTick(r, now), ShotTick = ReadTick(r, now), ShotX = r.Float(), ShotZ = r.Float(), Splinters = r.Byte()
            };
            if (t.Slot >= TurretField.MaxCount || t.Owner >= OnlineRules.MaxPlayers) throw new PacketException("Bozuk taret.");
            return t;
        }

        private static void WriteTick(PacketWriter w, int tick, int now) => w.Int(tick < now - OldestTick ? -OldestTick - 1 : tick - now);
        private static int ReadTick(PacketReader r, int now) { int age = r.Int(); return age < -OldestTick ? Never : now + age; }

        private int Number(object ability) => ability is AbilitySettings a && _numbers.TryGetValue(a, out int n) ? n : -1;
        private AbilitySettings Ability(int number) => number < 0 ? null : number < _abilities.Count ? _abilities[number] : throw new PacketException("Böyle bir yetenek yok.");

        private void WriteFighter(PacketWriter w, FighterState f, int now, bool own)
        {
            w.Byte((int)f.Phase);
            WriteTick(w, f.PhaseStart, now); WriteTick(w, f.PhaseEnd, now);
            w.Flags(f.IsBlocking, f.IsTurningBack, f.IsHeavy, f.IsDashing, f.IsChannelling, f.InFight, f.InCover, f.IsHidden);
            w.Flags(f.IsResting, f.ShootsBare, f.AttackHeld, f.WantsLunge, f.BlockHeld, f.BlockPaid, f.BlockMet, f.FaceHeld);
            w.Flags(f.Hand == 1, f.IsWeaponAway, f.IsSwapping, f.IsDrawing, f.IsThrowing, f.IsCounterReady, f.IsBlasting, f.IsLeaping);
            w.Flags(f.IsLunging, f.IsQuick, f.IsShooting, f.IsConing, f.IsActing, f.IsHolding, f.IsAsleep, f.IsPlanted);
            w.Byte(f.Heat); w.Byte((int)Math.Ceiling(Math.Min(255, f.Charge))); w.Byte(f.ComboCount); w.Byte(f.Page); w.Byte((int)f.ShotElement); w.Float(f.ShotTension);
            foreach (int ammo in f.Ammo) w.Byte(Math.Max(0, ammo));
            if (f.IsPlanted) { w.Float(f.PlantX); w.Float(f.PlantZ); }
            foreach (WeaponSettings weapon in f.Weapons) w.Byte(WeaponNumber(weapon));
            w.Byte(f.Team); w.Angle(f.Facing); w.Angle(f.ActionDirection); w.Angle(f.Aim); w.Float(f.AimDistance);
            w.Float(f.Health); w.Float(f.Stamina); w.Float(f.Mana);
            w.Byte((int)f.Form); w.Float(f.Balance); w.Float(f.Shield);
            if (f.Form != BodyForm.Human) WriteTick(w, f.FormEnd, now);
            if (f.Shield > 0) WriteTick(w, f.ShieldEnd, now);
            w.Int(f.Equipment);
            if (own)
            {
                w.Byte(f.HealthFlask.Charge); w.Int(f.HealthFlask.Left); w.Float((float)f.HealthFlask.Rate);
                w.Byte(f.ManaFlask.Charge); w.Int(f.ManaFlask.Left); w.Float((float)f.ManaFlask.Rate);
            }
            int casting = Number(f.Casting);
            w.Int(casting);
            if (casting >= 0) { w.Byte(f.CastingSlot); w.Float(f.CastingPower); }
            int effects = 0;
            foreach (FighterState.Effect e in f.Effects) if (EffectNumber(e.Settings) >= 0) effects++;
            w.Int(Math.Min(effects, MaxEffects));
            foreach (FighterState.Effect e in f.Effects)
            {
                int number = EffectNumber(e.Settings);
                if (number < 0 || effects-- <= 0) continue;
                w.Int(number); w.Byte(e.Source); WriteTick(w, e.StartTick, now); WriteTick(w, e.EndTick, now); w.Float(e.Scale); w.Float(e.Power);
            }
            int bonds = Math.Min(f.Bonds.Count, MaxBonds), cage = Number(f.Cage);
            w.Int(bonds);
            for (int i = 0; i < bonds; i++) w.Int(f.Bonds[i]);
            w.Int(cage);
            if (cage >= 0) { w.Float(f.CageX); w.Float(f.CageZ); w.Float(f.CageRadius); WriteTick(w, f.CageStart, now); WriteTick(w, f.CageEnd, now); }
            if (!own) { w.Float(f.ExtraHealth); w.Float(f.ExtraStamina); w.Float(f.AreaSize); return; }
            WriteTick(w, f.SwapEnd, now); WriteTick(w, f.SheathReadyTick, now); WriteTick(w, f.HeatTick, now); WriteTick(w, f.LeapReadyTick, now);
            w.Flags(f.HasDiscount); w.Int(f.LoadTicks); w.Float(f.BlockTax); w.Float(f.Heads);
            WriteTick(w, f.QuickEnd, now); WriteTick(w, f.HoldTick, now); WriteTick(w, f.DashLockEnd, now); WriteTick(w, f.TaxEnd, now); WriteTick(w, f.StuckEnd, now); w.Int(f.StuckTarget); WriteTick(w, f.TetherEnd, now);
            w.Float(f.TetherX); w.Float(f.TetherZ); w.Float(f.TetherLength);
            w.Int(Number(f.CastingKey)); w.Float(f.CastingRecharge); w.Int(f.HitIndex);
            w.Byte((int)f.Pressed); w.Byte(f.PressSlot); w.Angle(f.PressAim); w.Angle(f.PushDirection); w.Float(f.PushDistance);
            WriteTick(w, f.PressTick, now); WriteTick(w, f.FaceHoldEnd, now); WriteTick(w, f.BlockPressTick, now); WriteTick(w, f.BlockReadyTick, now); WriteTick(w, f.BackTurnEnd, now);
            WriteTick(w, f.LastHarmTick, now); WriteTick(w, f.LastSpendTick, now); WriteTick(w, f.LastFightTick, now); WriteTick(w, f.RunReadyTick, now); WriteTick(w, f.RevealTick, now);
            int cooldowns = 0;
            foreach (FighterState.Cooldown c in f.Cooldowns) if (Number(c.Key) >= 0) cooldowns++;
            w.Int(Math.Min(cooldowns, MaxEffects));
            foreach (FighterState.Cooldown c in f.Cooldowns)
                if (Number(c.Key) >= 0 && cooldowns-- > 0) { w.Int(Number(c.Key)); WriteTick(w, c.StartTick, now); WriteTick(w, c.EndTick, now); }
        }

        private void ReadFighter(PacketReader r, FighterState f, int now, bool own)
        {
            int phase = r.Byte();
            if (phase > (int)FighterPhase.Dead) throw new PacketException("Bilinmeyen evre.");
            f.Phase = (FighterPhase)phase; f.PhaseStart = ReadTick(r, now); f.PhaseEnd = ReadTick(r, now);
            int a = r.Byte(), b = r.Byte();
            f.IsBlocking = (a & 1) != 0; f.IsTurningBack = (a & 2) != 0; f.IsHeavy = (a & 4) != 0; f.IsDashing = (a & 8) != 0; f.IsChannelling = (a & 16) != 0; f.InFight = (a & 32) != 0; f.InCover = (a & 64) != 0; f.IsHidden = (a & 128) != 0;
            f.IsResting = (b & 1) != 0; f.ShootsBare = (b & 2) != 0; f.AttackHeld = (b & 4) != 0; f.WantsLunge = (b & 8) != 0; f.BlockHeld = (b & 16) != 0; f.BlockPaid = (b & 32) != 0; f.BlockMet = (b & 64) != 0; f.FaceHeld = (b & 128) != 0;
            int c = r.Byte();
            f.Hand = c & 1; f.IsWeaponAway = (c & 2) != 0; f.IsSwapping = (c & 4) != 0; f.IsDrawing = (c & 8) != 0; f.IsThrowing = (c & 16) != 0; f.IsCounterReady = (c & 32) != 0; f.IsBlasting = (c & 64) != 0; f.IsLeaping = (c & 128) != 0;
            int e = r.Byte();
            f.IsLunging = (e & 1) != 0; f.IsQuick = (e & 2) != 0; f.IsShooting = (e & 4) != 0; f.IsConing = (e & 8) != 0; f.IsActing = (e & 16) != 0; f.IsHolding = (e & 32) != 0; f.IsAsleep = (e & 64) != 0; f.IsPlanted = (e & 128) != 0;
            f.Heat = r.Byte(); f.Charge = r.Byte(); f.ComboCount = r.Byte(); f.Page = r.Byte(); f.ShotElement = (DamageElement)r.Byte(); f.ShotTension = r.Float();
            if (f.Page > 2 || f.ShotElement > DamageElement.Lightning) throw new PacketException("Böyle bir element yok.");
            for (int i = 0; i < f.Ammo.Length; i++) f.Ammo[i] = r.Byte();
            if (f.IsPlanted) { f.PlantX = r.Float(); f.PlantZ = r.Float(); }
            for (int i = 0; i < f.Weapons.Length; i++)
            {
                int number = r.Byte();
                f.Weapons[i] = Weapon(number);
                if (number > 0 && f.Weapons[i] == null) throw new PacketException("Böyle bir silah yok.");
            }
            f.Team = r.Byte(); f.Facing = r.Angle(); f.ActionDirection = r.Angle(); f.Aim = r.Angle(); f.AimDistance = r.Float();
            f.Health = r.Float(); f.Stamina = r.Float(); f.Mana = r.Float();
            int form = r.Byte();
            if (form > (int)BodyForm.Angel) throw new PacketException("Böyle bir beden yok.");
            f.Form = (BodyForm)form; f.Balance = r.Float(); f.Shield = r.Float();
            f.FormEnd = f.Form != BodyForm.Human ? ReadTick(r, now) : Never;
            f.ShieldEnd = f.Shield > 0 ? ReadTick(r, now) : Never;
            f.Equipment = r.Int();
            if (own)
            {
                f.HealthFlask = new FlaskState(r.Byte(), r.Int(), r.Float());
                f.ManaFlask = new FlaskState(r.Byte(), r.Int(), r.Float());
            }
            f.Casting = Ability(r.Int());
            if (f.Casting != null) { f.CastingSlot = r.Byte(); f.CastingPower = r.Float(); if (f.CastingSlot >= HeroSettings.AbilityCount) throw new PacketException("Böyle bir tuş yok."); }
            for (int i = r.Count(MaxEffects); i > 0; i--)
            {
                int number = r.Int();
                if (number < 0 || number > _effectList.Count + 1) throw new PacketException("Böyle bir etki yok.");
                f.Effects.Add(new FighterState.Effect
                {
                    Settings = number == 0 ? _venom() : number == 1 ? _brew() : _effectList[number - 2].Effect, Name = number == 0 ? "Zehir" : number == 1 ? CombatSim.BrewName : _effectList[number - 2].Name,
                    Source = r.Byte(), StartTick = ReadTick(r, now), EndTick = ReadTick(r, now), Scale = r.Float(), Power = r.Float()
                });
                if (f.Effects[f.Effects.Count - 1].Source >= OnlineRules.MaxPlayers) throw new PacketException("Böyle bir oyuncu yok.");
            }
            for (int i = r.Count(MaxBonds); i > 0; i--)
            {
                int target = r.Int();
                if (target >= OnlineRules.MaxPlayers) throw new PacketException("Böyle bir oyuncu yok.");
                f.Bonds.Add(target);
            }
            f.Cage = Ability(r.Int());
            if (f.Cage != null) { f.CageX = r.Float(); f.CageZ = r.Float(); f.CageRadius = r.Float(); f.CageStart = ReadTick(r, now); f.CageEnd = ReadTick(r, now); }
            if (!own) { f.ExtraHealth = r.Float(); f.ExtraStamina = r.Float(); f.AreaSize = r.Float(); return; }
            f.SwapEnd = ReadTick(r, now); f.SheathReadyTick = ReadTick(r, now); f.HeatTick = ReadTick(r, now); f.LeapReadyTick = ReadTick(r, now);
            f.HasDiscount = (r.Byte() & 1) != 0; f.LoadTicks = r.Int(); f.BlockTax = r.Float(); f.Heads = r.Float();
            f.QuickEnd = ReadTick(r, now); f.HoldTick = ReadTick(r, now); f.DashLockEnd = ReadTick(r, now); f.TaxEnd = ReadTick(r, now); f.StuckEnd = ReadTick(r, now); f.StuckTarget = r.Int(); f.TetherEnd = ReadTick(r, now);
            if (f.StuckTarget >= OnlineRules.MaxPlayers) throw new PacketException("Böyle bir oyuncu yok.");
            f.TetherX = r.Float(); f.TetherZ = r.Float(); f.TetherLength = r.Float();
            f.CastingKey = Ability(r.Int()); f.CastingRecharge = r.Float(); f.HitIndex = r.Int();
            f.Pressed = (CombatAction)r.Byte(); f.PressSlot = r.Byte(); f.PressAim = r.Angle(); f.PushDirection = r.Angle(); f.PushDistance = r.Float();
            f.PressTick = ReadTick(r, now); f.FaceHoldEnd = ReadTick(r, now); f.BlockPressTick = ReadTick(r, now); f.BlockReadyTick = ReadTick(r, now); f.BackTurnEnd = ReadTick(r, now);
            f.LastHarmTick = ReadTick(r, now); f.LastSpendTick = ReadTick(r, now); f.LastFightTick = ReadTick(r, now); f.RunReadyTick = ReadTick(r, now); f.RevealTick = ReadTick(r, now);
            for (int i = r.Count(MaxEffects); i > 0; i--)
                f.Cooldowns.Add(new FighterState.Cooldown { Key = Ability(r.Int()) ?? throw new PacketException("Boş bekleme."), StartTick = ReadTick(r, now), EndTick = ReadTick(r, now) });
        }

        /// <summary>0 darbenin, 1 Simyacının düz vuruşunun zehri; sonrakiler yeteneklerin ve silahların verdiği etkiler.</summary>
        private int EffectNumber(AbilityEffect e) => e == _venom() ? 0 : e == _brew() ? 1 : _effects.TryGetValue(e, out int n) ? n + 2 : -1;

        private static void WriteCreature(PacketWriter w, CreatureState c)
        {
            bool life = c.MaxHealth > 0, alive = c.Mood != Mood.Dead;
            w.Int(c.Id); w.Byte((int)c.Mood);
            w.Flags(c.IsMoving, c.IsStirring, c.IsAfflicted, life, c.Watching >= 0, c.Poisons > 0, c.Splinters > 0);
            if (c.Poisons > 0) w.Byte(Math.Min(c.Poisons, MaxPoisons));
            if (life) { w.Float(c.Health); w.Float(c.MaxHealth); w.Float(c.Taken); }
            if (!alive) return; // ölünün yeri görünmez
            w.Float(c.X); w.Float(c.Y); w.Angle(Math.Atan2(c.FaceX, c.FaceY) * 180 / Math.PI); w.Byte((int)Math.Round(Math.Min(1, Math.Max(0, c.Sink)) * 255));
            if (c.Watching >= 0) w.Byte(c.Watching);
            if (c.Splinters > 0) w.Byte(c.Splinters);
        }

        private static CreatureState ReadCreature(PacketReader r)
        {
            var c = new CreatureState { Id = r.Int(), Mood = (Mood)r.Byte(), Health = 1, Watching = -1 };
            if (c.Mood > Mood.Dead) throw new PacketException("Bilinmeyen hâl.");
            int flags = r.Byte();
            c.IsMoving = (flags & 1) != 0; c.IsStirring = (flags & 2) != 0; c.IsAfflicted = (flags & 4) != 0;
            if ((flags & 32) != 0) c.Poisons = r.Byte();
            if ((flags & 8) != 0) { c.Health = r.Float(); c.MaxHealth = r.Float(); c.Taken = r.Float(); }
            if (c.Mood == Mood.Dead) return c;
            c.X = r.Float(); c.Y = r.Float();
            double face = r.Angle() * Math.PI / 180;
            c.FaceX = (float)Math.Sin(face); c.FaceY = (float)Math.Cos(face); c.Sink = r.Byte() / 255f;
            if ((flags & 16) != 0) c.Watching = r.Byte();
            if ((flags & 64) != 0) c.Splinters = r.Byte();
            return c;
        }
    }
}
