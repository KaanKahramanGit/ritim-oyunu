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
        public const int Size = 960;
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

            string json = File.ReadAllText(Path.Combine(folder, "HaritaVeri.json"));
            const string number = "([\\d.]+)";
            foreach (Match m in Regex.Matches(json, $"\"t\":\\s*\"(\\w+)\",\\s*\"x\":\\s*{number},\\s*\"y\":\\s*{number},\\s*\"ad\":\\s*\"[^\"]*\",\\s*\"r\":\\s*{number}"))
                Places.Add((m.Groups[1].Value, new Circle(Number(m, 2), Number(m, 3), Number(m, 4))));
            foreach (Match m in Regex.Matches(json, $"\"x\":\\s*{number},\\s*\"y\":\\s*{number},\\s*\"r\":\\s*{number},\\s*\"mik\""))
                Obstacles.Add(new Circle(Number(m, 1), Number(m, 2), Number(m, 3)));
            string regions = Regex.Match(json, "\"bolge\":\\s*\\[(.*?)\\]", RegexOptions.Singleline).Groups[1].Value;
            foreach (Match m in Regex.Matches(regions, "\"ad\":\\s*\"([^\"]*)\"")) Regions.Add(m.Groups[1].Value);

            Ground = new GroundMap(Size, Heights, IsOpen);
            foreach (Circle o in Obstacles) Ground.AddObstacle(o.X, o.Y, o.R);
            foreach ((string kind, Circle area) in Places)
                if (kind == "baz") Ground.AddCamp(area.X, area.Y, area.R);
                else Ground.AddReserved(area.X, area.Y, area.R);
        }

        private static double Number(Match match, int group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

        public bool IsOpen(int x, int y) => _rules[(y * Size + x) * 3] > 0 && _rules[(y * Size + x) * 3 + 1] < 10;
        public int RegionAt(int x, int y) => _rules[(y * Size + x) * 3 + 2];
    }
}
