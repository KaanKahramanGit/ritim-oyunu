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
    internal sealed class MapFile : IVillageGround
    {
        private const int Size = 960;
        private static MapFile _loaded;

        private readonly byte[] _rules;
        public readonly List<GroundObstacle> Obstacles = new List<GroundObstacle>();
        public readonly List<GroundObstacle> Resources = new List<GroundObstacle>();
        /// <summary>Base ortaları, dosyadaki sırayla.</summary>
        public readonly List<(string name, double x, double y)> Bases = new List<(string, double, double)>();

        public static MapFile Load() => _loaded = _loaded ?? new MapFile();

        private MapFile()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets/RitimOyunu/Harita/Resources/Harita");
            _rules = File.ReadAllBytes(Path.Combine(folder, "kurallar.bytes"));
            byte[] raw = File.ReadAllBytes(Path.Combine(folder, "engeller.bytes"));
            for (int i = 0; i < raw.Length; i += 16)
                Obstacles.Add(new GroundObstacle(BitConverter.ToSingle(raw, i), BitConverter.ToSingle(raw, i + 4), BitConverter.ToSingle(raw, i + 8)));

            string json = File.ReadAllText(Path.Combine(folder, "HaritaVeri.json"));
            foreach (Match m in Regex.Matches(json, "\"t\":\\s*\"baz\",\\s*\"x\":\\s*([\\d.]+),\\s*\"y\":\\s*([\\d.]+),\\s*\"ad\":\\s*\"([^\"]*)\""))
                Bases.Add((m.Groups[3].Value, Number(m, 1), Number(m, 2)));
            // Kaynaklar: ortası ve yarıçapı; parçaları bu dairenin içindedir
            foreach (Match m in Regex.Matches(json, "\"x\":\\s*([\\d.]+),\\s*\"y\":\\s*([\\d.]+),\\s*\"r\":\\s*([\\d.]+),\\s*\"mik\""))
                Resources.Add(new GroundObstacle(Number(m, 1), Number(m, 2), Number(m, 3)));
        }

        private static double Number(Match match, int group) => double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

        public bool IsOpen(double x, double y)
        {
            int index = ((int)Math.Floor(y) * Size + (int)Math.Floor(x)) * 3;
            return _rules[index] > 0 && _rules[index + 1] < 10;
        }

        public IEnumerable<GroundObstacle> ObstaclesNear(double x, double y, double distance)
        {
            foreach (List<GroundObstacle> list in new[] { Obstacles, Resources })
            foreach (GroundObstacle o in list)
                if (Math.Abs(o.X - x) < distance + o.Radius && Math.Abs(o.Y - y) < distance + o.Radius) yield return o;
        }
    }
}
