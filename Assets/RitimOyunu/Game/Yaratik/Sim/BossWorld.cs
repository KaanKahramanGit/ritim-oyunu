using System;
using System.Collections.Generic;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Haritadaki boss'ların sayıları. Can ve hasara ayrıca bölgenin zorluk çarpanı biner.</summary>
    [Serializable]
    public sealed class BossSettings
    {
        /// <summary>Aynı türün kamptaki boss'una göre canı.</summary>
        public float HealthScale = 2;
        /// <summary>Alandaki her ek oyuncu canı bu kadar artırır.</summary>
        public float HealthPerPlayer = 0.6f;
        /// <summary>Taş halkanın bu kadar dışına kadar dövüş alanıdır (harita birimi).</summary>
        public float Margin = 4;
        /// <summary>Alanda ayakta kimse kalmazsa bu kadar saniye sonra iyileşip uyur.</summary>
        public float EmptyReset = 10;
        /// <summary>Türün tecrübesine eklenir.</summary>
        public int Xp = 200;
    }

    public readonly struct BossSite
    {
        public readonly float X, Y, Ring, Body;
        public readonly Species Species;
        /// <summary>1-5: bölgenin zorluğu.</summary>
        public readonly int Tier;
        /// <param name="ring">Taş halkanın yarıçapı; içine giren boss'u uyandırır.</param>
        /// <param name="body">Boss'un gövde yarıçapı.</param>
        public BossSite(float x, float y, float ring, Species species, int tier, float body) { X = x; Y = y; Ring = ring; Species = species; Tier = tier; Body = body; }
    }

    public enum BossEventKind
    {
        Woke,
        /// <summary>Alanda kimse kalmadı, iyileşip uyudu.</summary>
        Slept,
        Beaten
    }

    public readonly struct BossEvent
    {
        public readonly BossEventKind Kind;
        /// <summary>Boss'un BossWorld.Bosses içindeki sırası.</summary>
        public readonly int Number;
        public readonly float X, Y;
        public BossEvent(BossEventKind kind, int number, float x, float y) { Kind = kind; Number = number; X = x; Y = y; }
    }

    public sealed class BossArena
    {
        public BossSite Site { get; internal set; }
        /// <summary>Dövüş alanının yarıçapı: dışındakine saldırmaz, dışından ona vurulmaz.</summary>
        public float Radius { get; internal set; }
        public Creature Boss { get; internal set; }
        /// <summary>Yenildi; bu maçta geri gelmez.</summary>
        public bool IsBeaten { get; internal set; }
        public bool IsAwake => !IsBeaten && Boss.Mood != Mood.Sleep;
        internal int Players;
        internal long LastSeen;
        public bool Contains(float x, float y) => (x - Site.X) * (x - Site.X) + (y - Site.Y) * (y - Site.Y) < Radius * Radius;
    }

    /// <summary>
    /// Boss yerleri: halkaya giren boss'u uyandırır, dövüş alanın içinde geçer, yenilen boss o maçta geri gelmez. Ne düşürdüğüne
    /// bu sınıf karar vermez. CreatureSim'den hemen sonra ilerler.
    /// </summary>
    public sealed class BossWorld
    {
        /// <summary>Yenilenler ağdan tek baytla gider.</summary>
        public const int MaxBosses = 8;

        private readonly CreatureSim _sim;
        private readonly BossSettings _set;
        private readonly XpOrbs _orbs;
        private readonly List<BossArena> _bosses = new List<BossArena>();
        private readonly List<BossEvent> _events = new List<BossEvent>();

        public IReadOnlyList<BossArena> Bosses => _bosses;
        /// <summary>Son ClearEvents çağrısından beri olanlar.</summary>
        public IReadOnlyList<BossEvent> Events => _events;

        public BossWorld(CreatureSim sim, CreatureSettings settings, ICreatureWorld world, IReadOnlyList<BossSite> sites, XpOrbs orbs)
        {
            _sim = sim ?? throw new ArgumentNullException(nameof(sim));
            if (world == null) throw new ArgumentNullException(nameof(world));
            _set = settings.Boss; _orbs = orbs ?? throw new ArgumentNullException(nameof(orbs));
            if (sites.Count > MaxBosses) throw new ArgumentException("Boss sayısı en çok " + MaxBosses, nameof(sites));
            foreach (BossSite s in sites)
            {
                var a = new BossArena { Site = s, Radius = s.Ring + _set.Margin };
                var area = new Box(s.X - a.Radius, s.Y - a.Radius, s.X + a.Radius, s.Y + a.Radius);
                Clan clan = sim.AddCamp((Family)((int)s.Species / 4), s.Tier, area, area, (x, y, body) => a.Contains(x, y) && world.CanStand(x, y, body));
                clan.Ring = a.Radius;
                a.Boss = sim.AddCampCreature(clan, s.Species, s.X, s.Y, s.Body);
                _bosses.Add(a);
                Sleep(a);
            }
        }

        /// <summary>Dövüş alanında durulan boss'un sırası, yoksa -1.</summary>
        public int Inside(float x, float y) => _bosses.FindIndex(a => a.Contains(x, y));

        public void Step(IReadOnlyList<CreatureTarget> targets)
        {
            for (int n = 0; n < _bosses.Count; n++)
            {
                BossArena a = _bosses[n];
                if (a.IsBeaten) continue;
                if (!a.Boss.IsAlive)
                {
                    a.IsBeaten = true;
                    _orbs.Drop(_set.Xp, a.Boss.X, a.Boss.Y, a.Boss.Radius + 1);
                    Say(BossEventKind.Beaten, n, a.Boss.X, a.Boss.Y);
                    continue;
                }
                int inside = 0; bool entered = false;
                foreach (CreatureTarget t in targets)
                {
                    if (t.IsIgnored || !a.Contains(t.X, t.Y)) continue;
                    inside++;
                    entered |= (t.X - a.Site.X) * (t.X - a.Site.X) + (t.Y - a.Site.Y) * (t.Y - a.Site.Y) < a.Site.Ring * a.Site.Ring;
                }
                if (!a.IsAwake)
                {
                    if (!entered) continue;
                    a.Players = 1; a.LastSeen = _sim.Tick;
                    _sim.Wake(a.Boss);
                    Say(BossEventKind.Woke, n, a.Boss.X, a.Boss.Y);
                }
                if (inside > a.Players) // Sonradan katılan da sayılır, çıkan canı geri düşürmez
                {
                    _sim.Toughen(a.Boss, (1 + (inside - 1) * _set.HealthPerPlayer) / (1 + (a.Players - 1) * _set.HealthPerPlayer));
                    a.Players = inside;
                }
                if (inside > 0) a.LastSeen = _sim.Tick;
                else if (_sim.Tick - a.LastSeen >= _set.EmptyReset * WorldClock.TicksPerSecond) { Sleep(a); Say(BossEventKind.Slept, n, a.Site.X, a.Site.Y); }
            }
        }

        public void ClearEvents() => _events.Clear();

        /// <summary>Yeni maç: yenilenler de geri gelir.</summary>
        public void Restart()
        {
            _events.Clear();
            foreach (BossArena a in _bosses) { a.IsBeaten = false; Sleep(a); }
        }

        // ---- Ağ: boss'un kendisi öteki yaratıklarla birlikte gider ----

        /// <summary>Yenilenler, boss başına bir bit.</summary>
        public int Beaten { get { int bits = 0; for (int i = 0; i < _bosses.Count; i++) if (_bosses[i].IsBeaten) bits |= 1 << i; return bits; } }
        public void Mirror(int beaten) { for (int i = 0; i < _bosses.Count; i++) _bosses[i].IsBeaten = (beaten & 1 << i) != 0; }

        private void Sleep(BossArena a)
        {
            a.Players = 0;
            _sim.Hide(a.Boss); // hazırladığı saldırı da silinir
            _sim.Spawn(a.Boss, _set.HealthScale, true);
        }

        private void Say(BossEventKind kind, int number, float x, float y) => _events.Add(new BossEvent(kind, number, x, y));
    }
}
