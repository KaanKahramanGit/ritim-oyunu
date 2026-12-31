using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using RitimOyunu.Game.Yaratik.Sim;

namespace RitimOyunu.Game.Yaratik.Tests
{
    /// <summary>Boş bir ova; istenen yere ağaç ve su konur.</summary>
    internal sealed class Plain : ICreatureWorld
    {
        public readonly List<(float x, float y, float r)> Trees = new List<(float, float, float)>();
        public Func<float, float, bool> Water = (x, y) => false;
        public bool IsGround(float x, float y) => !Water(x, y);
        public bool CanStand(float x, float y, float radius)
        {
            if (Water(x, y)) return false;
            foreach ((float a, float b, float r) in Trees) if ((a - x) * (a - x) + (b - y) * (b - y) < (r + radius) * (r + radius)) return false;
            return true;
        }
        public bool IsViewBlocked(float x, float y, float toX, float toY) => false;
    }

    /// <summary>Oyunun gerçek haritası: su, dağ, ağaç ve kayalar.</summary>
    internal sealed class RealMap : ICreatureWorld
    {
        private const int Size = 2400, Cells = Size / 8;
        private readonly byte[] _rules;
        private readonly List<(float x, float y, float r)>[] _grid = new List<(float, float, float)>[Cells * Cells];
        public readonly List<(int species, float homeX, float homeY, float x, float y, float size)> Mobs = new List<(int, float, float, float, float, float)>();

        public RealMap()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets/RitimOyunu/Harita/Resources/Harita");
            _rules = File.ReadAllBytes(Path.Combine(folder, "kurallar.bytes"));
            byte[] raw = File.ReadAllBytes(Path.Combine(folder, "engeller.bytes"));
            for (int i = 0; i < _grid.Length; i++) _grid[i] = new List<(float, float, float)>();
            for (int i = 0; i < raw.Length; i += 16)
            {
                float x = BitConverter.ToSingle(raw, i), y = BitConverter.ToSingle(raw, i + 4), r = BitConverter.ToSingle(raw, i + 8), a = r + 1.5f;
                for (int v = Math.Max(0, (int)((y - a) / 8)); v <= Math.Min(Cells - 1, (int)((y + a) / 8)); v++)
                    for (int u = Math.Max(0, (int)((x - a) / 8)); u <= Math.Min(Cells - 1, (int)((x + a) / 8)); u++) _grid[v * Cells + u].Add((x, y, r));
            }
            string json = File.ReadAllText(Path.Combine(folder, "HaritaVeri.json"));
            foreach (Match m in Regex.Matches(json, "\\{[^{}]*\"hx\"[^{}]*\\}"))
            {
                float F(string key) => float.Parse(Regex.Match(m.Value, "\"" + key + "\":\\s*(-?[\\d.eE-]+)").Groups[1].Value, CultureInfo.InvariantCulture);
                Mobs.Add(((int)F("tur"), F("hx"), F("hy"), F("x"), F("y"), F("b")));
            }
        }

        public bool IsGround(float x, float y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return false;
            int k = ((int)y * Size + (int)x) * 3;
            return _rules[k] > 0 && _rules[k + 1] < 10;
        }

        public bool CanStand(float x, float y, float radius)
        {
            if (!IsGround(x, y)) return false;
            foreach ((float a, float b, float r) in _grid[(int)(y / 8) * Cells + (int)(x / 8)])
                if ((a - x) * (a - x) + (b - y) * (b - y) < (r + radius) * (r + radius)) return false;
            return true;
        }

        public bool IsViewBlocked(float x, float y, float toX, float toY)
        {
            float d = MathF.Sqrt((toX - x) * (toX - x) + (toY - y) * (toY - y)); int n = (int)(d / 0.7f);
            for (int i = 2; i < n - 1; i++) if (!CanStand(x + (toX - x) * i / n, y + (toY - y) * i / n, 0)) return true;
            return false;
        }

        public CreatureSim Fill(CreatureSettings settings, uint seed)
        {
            var sim = new CreatureSim(this, settings, seed);
            var clans = new Dictionary<(float, float), (Clan clan, int family)>();
            foreach (var m in Mobs)
            {
                if (!clans.TryGetValue((m.homeX, m.homeY), out var k))
                    clans[(m.homeX, m.homeY)] = k = (sim.AddClan((Family)(m.species / 4), m.homeX, m.homeY, m.size > 10), m.species / 4);
                sim.Add(k.clan, (Species)m.species, m.x, m.y, m.size * 0.2f);
            }
            return sim;
        }
    }

    internal sealed class CreatureRig
    {
        public readonly Plain Land = new Plain();
        public readonly CreatureSettings Set = new CreatureSettings();
        public readonly CreatureSim Sim;
        public readonly List<CreatureEvent> Seen = new List<CreatureEvent>();
        public readonly CreatureTarget[] Players = { new CreatureTarget { X = 500, Y = 500, LookY = 1 } };
        public readonly List<VillageSpot> Villages = new List<VillageSpot>();
        public float Hour = 12;
        public int Day = 1;

        public CreatureRig(ICreatureWorld world = null, uint seed = 7) => Sim = new CreatureSim(world ?? Land, Set, seed);

        public Clan Camp(Family family, float x, float y, params Species[] members)
        {
            Clan k = Sim.AddClan(family, x, y, false);
            foreach (Species s in members) Sim.Add(k, s, x + k.Members.Count * 2 - 3, y + 3, 0.7f);
            return k;
        }

        public void Player(float x, float y) { Players[0].X = x; Players[0].Y = y; }

        public void Run(float seconds, Action each = null)
        {
            int ticks = (int)Math.Round(seconds * 60.0); // yuvarlanmazsa Unity'de 1/60 saniye iki adım sayılır
            for (int i = 0; i < ticks; i++)
            {
                each?.Invoke();
                Sim.Step(Players, Villages, Hour, Day);
                Seen.AddRange(Sim.Events);
                Sim.ClearEvents();
            }
        }

        /// <returns>Geçen süre; olmadıysa -1.</returns>
        public float Until(Func<bool> done, float limit, Action each = null)
        {
            for (int i = 0; i < limit * 60; i++) { if (done()) return i / 60f; Run(1 / 60f, each); }
            return done() ? limit : -1;
        }

        public bool Saw(CreatureEventKind kind) => Seen.Exists(e => e.Kind == kind);
        public float Gap(Creature c) => MathF.Sqrt((c.X - Players[0].X) * (c.X - Players[0].X) + (c.Y - Players[0].Y) * (c.Y - Players[0].Y));
        public static float Home(Creature c) => MathF.Sqrt((c.X - c.Clan.X) * (c.X - c.Clan.X) + (c.Y - c.Clan.Y) * (c.Y - c.Clan.Y));
    }
}
