using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Kamp: kapıyı bir oyuncu açar, yaratıklar dalga dalga gelir, son dalgadan sonra iç kapı açılıp boss uyanır; boss'un düşürdüğü
    /// anahtar arkasındaki sandığı açar. Ölen her yaratığın tecrübesi de burada yere düşer ve üstüne basanındır.
    /// CreatureSim'den hemen sonra, onun olayları silinmeden ilerler.
    /// </summary>
    public sealed class CampSim
    {
        private const float Wall = 0.7f; // Çitin yarı kalınlığı
        private const int MaxOrbs = 80;

        private readonly CreatureSim _sim;
        private readonly CreatureSettings _set;
        private readonly ICreatureWorld _world;
        private readonly List<Creature> _pack = new List<Creature>();   // Bütün dalgalara yeten, tekrar tekrar kullanılan yaratıklar
        private readonly List<Creature> _wave = new List<Creature>();
        private readonly List<Crate> _crates = new List<Crate>();
        private readonly List<XpOrb> _orbs = new List<XpOrb>();
        private readonly List<CampEvent> _events = new List<CampEvent>();
        private long _nextWave, _lastSeen;
        private int _orbNumber;
        private float _health = 1;
        private uint _random;

        private CampSettings Set => _set.Camp;
        private static int Ticks(float seconds) => (int)MathF.Round(seconds * WorldClock.TicksPerSecond);

        /// <summary>Kampın yeri; harita uygun yer bulamadıysa null ve yalnız tecrübe topları işler.</summary>
        public CampPlan Plan { get; }
        public Creature Boss { get; }
        public IReadOnlyList<Creature> Pack => _pack;
        public IReadOnlyList<Crate> Crates => _crates;
        public IReadOnlyList<XpOrb> Orbs => _orbs;
        /// <summary>Son ClearEvents çağrısından beri olanlar.</summary>
        public IReadOnlyList<CampEvent> Events => _events;
        public CampStage Stage { get; private set; }
        /// <summary>Süren dalga, 1'den başlar; daha gelmediyse 0.</summary>
        public int Wave { get; private set; }
        public int WaveCount => Set.Waves.Length;
        /// <summary>Dalgada ayakta kalan.</summary>
        public int Left { get; private set; }
        public int KeyHolder { get; private set; } = -1;
        public bool KeyOnGround { get; private set; }
        public float KeyX { get; private set; }
        public float KeyY { get; private set; }
        public bool IsGateOpen => Stage != CampStage.Closed;
        public bool IsInnerOpen => Stage >= CampStage.Boss;

        /// <param name="size">Türün gövde yarıçapı.</param>
        public CampSim(CreatureSim sim, CreatureSettings settings, ICreatureWorld world, CampPlan plan, Func<Species, float> size, uint seed)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            _set = settings ?? throw new ArgumentNullException(nameof(settings));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _random = seed == 0 ? 1 : seed;
            Plan = plan;
            if (plan == null) return;
            Clan yard = sim.AddCamp((Family)((int)Set.Boss / 4), plan.Yard, plan.All, IsFree), arena = sim.AddCamp((Family)((int)Set.Boss / 4), plan.Arena, plan.All, IsFree);
            foreach (Species s in (Species[])Enum.GetValues(typeof(Species)))
            {
                int most = 0;
                foreach (CampWave w in Set.Waves) { int n = 0; foreach (Species c in w.Creatures) if (c == s) n++; most = Math.Max(most, n); }
                for (int i = 0; i < most; i++) _pack.Add(sim.AddCampCreature(yard, s, plan.GateX, plan.InnerY + 6, size(s)));
            }
            Boss = sim.AddCampCreature(arena, Set.Boss, plan.BossX, plan.BossY, size(Set.Boss) * BossSize);
            foreach (var spot in CampPlan.CrateSpots) { var c = plan.At(spot); _crates.Add(new Crate { X = c.X, Y = c.Y, Radius = c.R }); }
            Clear();
        }

        /// <summary>Kampın boss'u türdeşlerinden iridir.</summary>
        public const float BossSize = 1.35f;

        // ---- Komutlar ----

        /// <summary>Kapıyı açar ve savaşı başlatır. Kapının iki yanından da açılır.</summary>
        public bool OpenGate(int player, IReadOnlyList<CreatureTarget> targets)
        {
            if (!CanOpenGate(player, targets)) return false;
            int near = 0;
            foreach (CreatureTarget t in targets) if (!t.IsIgnored && Distance(t.X, t.Y, Plan.GateX, Plan.GateY) < 45) near++;
            _health = 1 + Math.Max(0, near - 1) * Set.HealthPerPlayer;
            Stage = CampStage.Waves; Wave = 0;
            _nextWave = _sim.Tick + Ticks(1); _lastSeen = _sim.Tick;
            Say(CampEventKind.GateOpened, player, 0, Plan.GateX, Plan.GateY);
            return true;
        }

        public bool CanOpenGate(int player, IReadOnlyList<CreatureTarget> targets) =>
            Plan != null && Stage == CampStage.Closed && Stands(player, targets, Plan.GateX, Plan.GateY, Set.UseReach + 1);

        /// <summary>Sandığı yalnız anahtarı taşıyan açar.</summary>
        public bool OpenChest(int player, IReadOnlyList<CreatureTarget> targets)
        {
            if (!IsAtChest(player, targets) || Stage != CampStage.Key || KeyHolder != player) return false;
            Stage = CampStage.Open; KeyHolder = -1;
            Say(CampEventKind.ChestOpened, player, 0, Plan.ChestX, Plan.ChestY);
            Drop(Set.ChestXp, Plan.ChestX, Plan.ChestY + 3.6f, 1.6f);
            DropGold(Set.ChestGold, Plan.ChestX, Plan.ChestY + 3.6f, 0.6f);
            return true;
        }

        public bool IsAtChest(int player, IReadOnlyList<CreatureTarget> targets) => Plan != null && Stands(player, targets, Plan.ChestX, Plan.ChestY, Set.UseReach);

        /// <summary>Kapı kapanır, herkes baştan. Yerdeki tecrübe ve altın kalır.</summary>
        public void Reset(int player = -1)
        {
            if (Plan == null) return;
            Clear();
            Say(CampEventKind.Reset, player, 0, Plan.GateX, Plan.GateY);
        }

        /// <summary>Oda başlarken: yerde önceki oyundan bir şey kalmaz.</summary>
        public void Restart()
        {
            _orbs.Clear(); _events.Clear();
            if (Plan != null) Clear();
        }

        public bool Break(int number, int player)
        {
            Crate c = _crates[number];
            if (c.IsBroken) return false;
            c.IsBroken = true;
            Say(CampEventKind.CrateBroken, player, number, c.X, c.Y);
            Drop(Set.CrateXp, c.X, c.Y, 0);
            return true;
        }

        /// <summary>Kampın yaratığına yalnız kampın içinden vurulur: çitin dışından güvenle avlanılmaz.</summary>
        public bool CanHurt(Creature c, float x, float y) => !c.IsCamp || Plan.All.Contains(x, y, -1);

        // ---- Tik ----

        public void Step(IReadOnlyList<CreatureTarget> targets)
        {
            foreach (CreatureEvent e in _sim.Events)
            {
                if (e.Creature.IsShow) continue;
                if (e.Kind == CreatureEventKind.Died)
                {
                    Drop(Set.Xp[(int)e.Creature.Species], e.X, e.Y, e.Creature.Radius);
                    DropGold(Set.Gold[(int)e.Creature.Species], e.X, e.Y, e.Creature.Radius * 0.5f);
                }
                else if (e.Kind == CreatureEventKind.Stunned && e.Creature.IsCamp) // Kutuya toslayan onu kırar
                    for (int i = 0; i < _crates.Count; i++) if (Distance(e.X, e.Y, _crates[i].X, _crates[i].Y) < _crates[i].Radius + 2.4f) Break(i, -1);
            }
            StepOrbs(targets);
            if (Plan == null || Stage == CampStage.Closed) return;
            StepKey(targets);
            foreach (CreatureTarget t in targets) if (!t.IsIgnored && Plan.All.Contains(t.X, t.Y)) _lastSeen = _sim.Tick;
            if (_sim.Tick - _lastSeen > Ticks(Set.EmptyReset)) { Reset(); return; }
            switch (Stage)
            {
                case CampStage.Waves: StepWaves(targets); break;
                case CampStage.Boss: if (!Boss.IsAlive) DropKey(Boss.X, Boss.Y); break;
            }
        }

        public void ClearEvents() => _events.Clear();

        private void StepWaves(IReadOnlyList<CreatureTarget> targets)
        {
            int left = 0;
            foreach (Creature c in _wave) if (c.IsAlive) left++;
            if (Left > 0 && left == 0) _nextWave = _sim.Tick + Ticks(Set.WaveDelay);
            Left = left;
            if (left > 0 || _sim.Tick < _nextWave) return;
            if (Wave >= Set.Waves.Length)
            {
                Stage = CampStage.Boss; Left = 1;
                _sim.Wake(Boss);
                Say(CampEventKind.BossWoke, -1, 0, Boss.X, Boss.Y);
                return;
            }
            CampWave wave = Set.Waves[Wave++];
            _wave.Clear();
            // Oyuncunun üstüne doğmasın diye uzak yerlerden başlanır
            var spots = new List<(float X, float Y)>();
            foreach (var s in CampPlan.SpawnSpots) spots.Add(Plan.At(s));
            spots.Sort((a, b) => Gap(b, targets).CompareTo(Gap(a, targets)));
            for (int i = 0; i < wave.Creatures.Length; i++)
            {
                Creature c = _pack.Find(p => p.Species == wave.Creatures[i] && !_wave.Contains(p));
                (float x, float y) = spots[i % spots.Count];
                c.SpotX = x; c.SpotY = y;
                _sim.Spawn(c, _health);
                _wave.Add(c);
            }
            Left = _wave.Count;
            Say(CampEventKind.WaveCame, -1, Wave, Plan.Yard.CentreX, Plan.Yard.CentreY);
        }

        private static float Gap((float X, float Y) spot, IReadOnlyList<CreatureTarget> targets)
        {
            float best = 1000;
            foreach (CreatureTarget t in targets) if (!t.IsIgnored) best = Math.Min(best, Distance(t.X, t.Y, spot.X, spot.Y));
            return best;
        }

        private void DropKey(float x, float y)
        {
            Left = 0; Stage = CampStage.Key;
            PutKey(x, y);
            Say(CampEventKind.KeyDropped, -1, 0, KeyX, KeyY);
        }

        private void PutKey(float x, float y)
        {
            KeyHolder = -1; KeyOnGround = true;
            if (!Plan.All.Contains(x, y, 1.5f)) { x = Plan.BossX; y = Plan.BossY; }
            KeyX = x; KeyY = y;
        }

        /// <summary>Anahtarı üstüne basan alır; ölürse ya da odadan çıkarsa olduğu yere düşer.</summary>
        private void StepKey(IReadOnlyList<CreatureTarget> targets)
        {
            if (Stage != CampStage.Key) return;
            if (KeyHolder >= 0)
            {
                CreatureTarget t = targets[KeyHolder];
                if (!t.IsIgnored) return;
                int who = KeyHolder;
                PutKey(t.X, t.Y);
                Say(CampEventKind.KeyLost, who, 0, KeyX, KeyY);
                return;
            }
            for (int i = 0; i < targets.Count; i++)
            {
                if (!Stands(i, targets, KeyX, KeyY, Set.KeyReach)) continue;
                KeyHolder = i; KeyOnGround = false;
                Say(CampEventKind.KeyTaken, i, 0, KeyX, KeyY);
                return;
            }
        }

        private void Clear()
        {
            Stage = CampStage.Closed; Wave = 0; Left = 0; KeyHolder = -1; KeyOnGround = false; _wave.Clear();
            foreach (Creature c in _pack) _sim.Hide(c);
            foreach (Crate c in _crates) c.IsBroken = false;
            _sim.Hide(Boss);
            _sim.Spawn(Boss, 1, true);
        }

        // ---- Tecrübe topları ve düşen altın ----

        /// <summary>Altını yere bırakır: ölen oyuncunun üstündeki de böyle düşer. Miktarın tamamı yere iner.</summary>
        public void DropGold(int amount, float x, float y, float spread = 0) =>
            Drop(amount, x, y, spread, Math.Max(Set.GoldPile, (amount + Set.GoldPiles - 1) / Math.Max(1, Set.GoldPiles)), true);

        /// <summary>Tecrübeyi toplara bölüp çevreye saçar. Yer kalmadıysa sonuncusu büyür.</summary>
        private void Drop(int amount, float x, float y, float spread) => Drop(amount, x, y, spread, Set.OrbSize, false);

        private void Drop(int amount, float x, float y, float spread, int size, bool gold)
        {
            if (amount <= 0) return;
            int count = Math.Max(1, (int)Math.Ceiling(amount / (double)Math.Max(1, size)));
            float turn = Next() * 2 * MathF.PI;
            for (int i = 0; i < count; i++)
            {
                int part = amount / count + (i < amount % count ? 1 : 0);
                int same = _orbs.Count >= MaxOrbs ? _orbs.FindLastIndex(o => o.IsGold == gold) : -1;
                if (same >= 0) { XpOrb last = _orbs[same]; last.Amount += part; _orbs[same] = last; continue; }
                float q = turn + i * 2 * MathF.PI / count, r = count == 1 ? 0 : spread + 0.8f + Next() * 1.2f, ox = x + MathF.Cos(q) * r, oy = y + MathF.Sin(q) * r;
                if (!_world.IsGround(ox, oy) || IsBlocked(ox, oy, 0.5f)) { ox = x; oy = y; }
                _orbs.Add(new XpOrb { Id = _orbNumber++, X = ox, Y = oy, Amount = part, IsGold = gold, ReadyTick = _sim.Tick + Ticks(Set.OrbDelay) });
            }
        }

        private void StepOrbs(IReadOnlyList<CreatureTarget> targets)
        {
            for (int k = _orbs.Count - 1; k >= 0; k--)
            {
                XpOrb o = _orbs[k];
                if (_sim.Tick < o.ReadyTick) continue;
                int who = -1; float best = Set.OrbReach;
                for (int i = 0; i < targets.Count; i++)
                    if (!targets[i].IsIgnored && Distance(targets[i].X, targets[i].Y, o.X, o.Y) < best) { who = i; best = Distance(targets[i].X, targets[i].Y, o.X, o.Y); }
                if (who < 0) continue;
                _orbs.RemoveAt(k);
                Say(o.IsGold ? CampEventKind.GoldTaken : CampEventKind.OrbTaken, who, o.Amount, o.X, o.Y);
            }
        }

        // ---- Çit, kapılar ve eşyalar ----

        /// <summary>Çitin içinden geçen gövdeyi dışarı iter. İtilen uzaklığı verir.</summary>
        public float Push(ref float x, ref float y, float body)
        {
            if (Plan == null || !Plan.All.Contains(x, y, -4)) return 0;
            float most = 0;
            for (int i = 0; i < Fences; i++)
                if (TryFence(i, out float ax, out float ay, out float bx, out float by)) most = Math.Max(most, PushFrom(ref x, ref y, Clamp(x, ax, bx), Clamp(y, ay, by), Wall + body));
            foreach (Crate c in _crates) if (!c.IsBroken) most = Math.Max(most, PushFrom(ref x, ref y, c.X, c.Y, c.Radius + body));
            foreach (var s in CampPlan.SolidSpots) { var p = Plan.At(s); most = Math.Max(most, PushFrom(ref x, ref y, p.X, p.Y, p.R + body)); }
            return Math.Max(most, PushFrom(ref x, ref y, Plan.ChestX, Plan.ChestY, ChestBody + body));
        }

        private const float ChestBody = 1.6f;

        public bool IsBlocked(float x, float y, float body)
        {
            float a = x, b = y;
            return Push(ref a, ref b, body) > 0;
        }

        private bool IsFree(float x, float y, float body) => _world.IsGround(x, y) && !IsBlocked(x, y, body);

        private const int Fences = 9;

        /// <summary>Çitin parçaları; açık kapı yoktur. İlk uç küçük olandır.</summary>
        private bool TryFence(int i, out float ax, out float ay, out float bx, out float by)
        {
            Box b = Plan.All;
            float g = CampPlan.GateWidth / 2, left = Plan.GateX - g, right = Plan.GateX + g, inner = Plan.InnerY;
            switch (i)
            {
                case 0: ax = bx = b.MinX; ay = b.MinY; by = b.MaxY; return true;
                case 1: ax = bx = b.MaxX; ay = b.MinY; by = b.MaxY; return true;
                case 2: ax = b.MinX; bx = b.MaxX; ay = by = b.MinY; return true;
                case 3: ax = b.MinX; bx = left; ay = by = b.MaxY; return true;
                case 4: ax = right; bx = b.MaxX; ay = by = b.MaxY; return true;
                case 5: ax = b.MinX; bx = left; ay = by = inner; return true;
                case 6: ax = right; bx = b.MaxX; ay = by = inner; return true;
                case 7: ax = left; bx = right; ay = by = b.MaxY; return !IsGateOpen;
                default: ax = left; bx = right; ay = by = inner; return !IsInnerOpen;
            }
        }

        private static float PushFrom(ref float x, ref float y, float ox, float oy, float r)
        {
            float a = x - ox, b = y - oy, d = MathF.Sqrt(a * a + b * b);
            if (d >= r) return 0;
            if (d < 0.001f) { y = oy + r; return r; }
            float g = r - d;
            x += a / d * g; y += b / d * g;
            return g;
        }

        // ---- Ağ ----

        public void Capture(CampState s)
        {
            s.Stage = Stage; s.Wave = Wave; s.Left = Left; s.KeyHolder = KeyHolder; s.KeyOnGround = KeyOnGround; s.KeyX = KeyX; s.KeyY = KeyY; s.Broken = 0;
            for (int i = 0; i < _crates.Count; i++) if (_crates[i].IsBroken) s.Broken |= 1 << i;
            s.Orbs.Clear(); s.Orbs.AddRange(_orbs);
        }

        /// <summary>Misafir: oda sahibinden gelen hâl gösterilir.</summary>
        public void Mirror(CampState s)
        {
            Stage = s.Stage; Wave = s.Wave; Left = s.Left; KeyHolder = s.KeyHolder; KeyOnGround = s.KeyOnGround; KeyX = s.KeyX; KeyY = s.KeyY;
            for (int i = 0; i < _crates.Count; i++) _crates[i].IsBroken = (s.Broken & 1 << i) != 0;
            _orbs.Clear(); _orbs.AddRange(s.Orbs);
        }

        public void MirrorEvent(CampEvent e) => _events.Add(e);

        // ---- Küçük işler ----

        private static bool Stands(int player, IReadOnlyList<CreatureTarget> targets, float x, float y, float reach) =>
            player >= 0 && player < targets.Count && !targets[player].IsIgnored && Distance(targets[player].X, targets[player].Y, x, y) < reach;

        private void Say(CampEventKind kind, int player, int value, float x, float y) => _events.Add(new CampEvent(kind, player, value, x, y));
        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
        private static float Distance(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private float Next()
        {
            _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5;
            return (_random & 0xFFFFFF) / 16777216f;
        }
    }
}
