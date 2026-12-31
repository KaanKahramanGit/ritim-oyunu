using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using RitimOyunu.Game.Koy.Sim;

namespace RitimOyunu.Game.Koy.Tests
{
    /// <summary>
    /// Oyunun gerçek harita dosyaları, Unity'siz okunur (biçim: HaritaVeri.cs). Testler hem Unity'de hem koşucuda proje
    /// kökünden başlar.
    /// </summary>
    internal sealed class MapFile
    {
        public const int Size = 2400;
        private static MapFile _loaded;

        public readonly struct Circle
        {
            public readonly double X, Y, R;
            public Circle(double x, double y, double r) { X = x; Y = y; R = r; }
        }

        private readonly byte[] _rules;
        public readonly float[] Heights;
        /// <summary>Ağaç, kaya ve kaynaklar.</summary>
        public readonly List<Circle> Obstacles = new List<Circle>();
        public readonly List<(string kind, Circle area)> Places = new List<(string, Circle)>();
        public readonly List<string> Regions = new List<string>();
        public readonly GroundMap Ground;
        /// <summary>Karakterin çarptığı daireler: ağaç ve kayalar, kaynakların parçaları, kampların beş çadırı.</summary>
        public readonly List<Circle> Solids = new List<Circle>();
        public readonly WalkMap Walk;
        /// <summary>Saklanma çalıları.</summary>
        public readonly List<Circle> Bushes = new List<Circle>();

        public static MapFile Load() => _loaded = _loaded ?? new MapFile();

        private MapFile()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets/RitimOyunu/Harita/Resources/Harita");
            _rules = File.ReadAllBytes(Path.Combine(folder, "kurallar.bytes"));
            byte[] raw = File.ReadAllBytes(Path.Combine(folder, "yukseklik.bytes"));
            Heights = new float[raw.Length / 4];
            Buffer.BlockCopy(raw, 0, Heights, 0, raw.Length);
            raw = File.ReadAllBytes(Path.Combine(folder, "engeller.bytes"));
            for (int i = 0; i < raw.Length; i += 16)
                Obstacles.Add(new Circle(BitConverter.ToSingle(raw, i), BitConverter.ToSingle(raw, i + 4), BitConverter.ToSingle(raw, i + 8)));

            Solids.AddRange(Obstacles);
            string json = File.ReadAllText(Path.Combine(folder, "HaritaVeri.json"));
            const string number = "([\\d.]+)";
            foreach (Match m in Regex.Matches(json, $"\"t\":\\s*\"(\\w+)\",\\s*\"x\":\\s*{number},\\s*\"y\":\\s*{number},\\s*\"ad\":\\s*\"[^\"]*\",\\s*\"r\":\\s*{number}"))
                Places.Add((m.Groups[1].Value, new Circle(Number(m, 2), Number(m, 3), Number(m, 4))));
            foreach (Match m in Regex.Matches(json, $"\"x\":\\s*{number},\\s*\"y\":\\s*{number},\\s*\"r\":\\s*{number},\\s*\"mik\""))
                Obstacles.Add(new Circle(Number(m, 1), Number(m, 2), Number(m, 3)));
            foreach (Match m in Regex.Matches(Regex.Match(json, "\"sakla\":\\s*\\[(.*?)\\]", RegexOptions.Singleline).Groups[1].Value,
                $"\"x\":\\s*{number},\\s*\"y\":\\s*{number}")) Bushes.Add(new Circle(Number(m, 1), Number(m, 2), 2));
            string regions = Regex.Match(json, "\"bolge\":\\s*\\[(.*?)\\]", RegexOptions.Singleline).Groups[1].Value;
            foreach (Match m in Regex.Matches(regions, "\"ad\":\\s*\"([^\"]*)\"")) Regions.Add(m.Groups[1].Value);

            AddMovingParts(json);
            Walk = new WalkMap(Size, IsOpen, 0.6);
            foreach (Circle s in Solids) Walk.AddObstacle(s.X, s.Y, s.R);

            Ground = new GroundMap(Size, Heights, IsOpen);
            foreach (Circle b in Bushes) Ground.AddObstacle(b.X, b.Y, b.R);
            foreach (Circle o in Obstacles) Ground.AddObstacle(o.X, o.Y, o.R);
            foreach ((string kind, Circle area) in Places)
                if (kind == "baz") Ground.AddCamp(area.X, area.Y, area.R);
                else Ground.AddReserved(area.X, area.Y, area.R);
        }

        /// <summary>engeller.bytes'ta olmayan daireler; ölçüler HaritaOyun.YakinEngel'dekilerdir.</summary>
        private void AddMovingParts(string json)
        {
            const string number = "(-?[\\d.eE-]+)";
            var sizes = new Dictionary<string, double>();
            foreach (Match m in Regex.Matches(json, $"\"id\":\\s*\"(\\w+)\"[^}}]*?\"boy\":\\s*{number}"))
                sizes[m.Groups[1].Value] = Number(m, 2) * (m.Groups[1].Value == "lif" || m.Groups[1].Value == "sifali" ? 0.2 : 0.33);
            foreach (Match node in Regex.Matches(json,
                $"\"t\":\\s*\"(\\w+)\",\\s*\"x\":\\s*{number},\\s*\"y\":\\s*{number},\\s*\"r\":\\s*{number},\\s*\"mik\"[^\\[]*\\[(.*?)\\]", RegexOptions.Singleline))
                foreach (Match m in Regex.Matches(node.Groups[5].Value, $"\"a\":\\s*{number},\\s*\"b\":\\s*{number},\\s*\"s\":\\s*{number}"))
                    Solids.Add(new Circle(Number(node, 2) + Number(m, 1), Number(node, 3) + Number(m, 2) - 0.1, sizes[node.Groups[1].Value] * Number(m, 3)));
            foreach ((string kind, Circle area) in Places)
                for (int i = 0; kind == "baz" && i < 5; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Solids.Add(new Circle(area.X + Math.Cos(i * 1.257 + 0.63) * 8.6 + side * 0.9, area.Y + Math.Sin(i * 1.257 + 0.63) * 8.2 + 0.2, 1.6));
        }

        private static double Number(Match match, int group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

        public bool IsOpen(int x, int y) => _rules[(y * Size + x) * 3] > 0 && _rules[(y * Size + x) * 3 + 1] < 10;
        public int RegionAt(int x, int y) => _rules[(y * Size + x) * 3 + 2];
    }
}
