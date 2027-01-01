using System;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Gerçek çizimler gelene kadar kodla boyanan sade şekiller. Koordinatlar 0-1, sol alttan.</summary>
    internal static class PlaceholderArt
    {
        private static readonly Color Ink = new Color(0.10f, 0.08f, 0.07f), Stone = new Color(0.50f, 0.47f, 0.42f),
            Wall = new Color(0.66f, 0.55f, 0.39f), Roof = new Color(0.58f, 0.30f, 0.19f), Dark = new Color(0.17f, 0.15f, 0.14f),
            Pole = new Color(0.74f, 0.58f, 0.34f), Earth = new Color(0.45f, 0.34f, 0.25f), Metal = new Color(0.50f, 0.50f, 0.49f),
            Belt = new Color(0.23f, 0.23f, 0.24f), Tread = new Color(0.32f, 0.32f, 0.33f), OreColor = new Color(0.86f, 0.52f, 0.24f),
            Rust = new Color(0.55f, 0.35f, 0.20f), Cloth = new Color(0.86f, 0.52f, 0.24f);

        public static Texture2D Create(string file)
        {
            if (file.StartsWith("ana-bina-", StringComparison.Ordinal))
                return file == "ana-bina-insaat" ? Construction() : MainBuilding();
            switch (file)
            {
                case "maden": return Mine();
                case "cevher": return Ore();
                case "duman": return Smoke();
                case "bant-duz": return StraightBelt(1.1f);
                case "bant-uc": return StraightBelt(0.86f);
                case "bant-kose": return CornerBelt();
                case "cevher-yatagi": return OreBed();
                case "yuk-odun": return Log();
                case "yuk-tas": return Rock();
                case "oduncu": case "tas-ocagi": case "depo": case "silah-atolyesi": case "zirh-atolyesi": return Hut(file);
                case "sur": return Rampart(false);
                case "kapi": return Rampart(true);
                case "okcu-kulesi": case "mancinik": return Tower(file);
                default: throw new ArgumentException("Yer tutucusu olmayan çizim: " + file, nameof(file));
            }
        }

        // ---- Ayakta duranlar ----

        private static Texture2D MainBuilding()
        {
            var paint = new Canvas(512, 0.008f);
            paint.Ellipse(0.5f, 0.26f, 0.37f, 0.22f, Stone);
            paint.Polygon(Wall, 0.18f, 0.24f, 0.30f, 0.12f, 0.70f, 0.12f, 0.82f, 0.24f, 0.82f, 0.50f, 0.18f, 0.50f);
            paint.Polygon(Dark, 0.42f, 0.12f, 0.58f, 0.12f, 0.58f, 0.31f, 0.50f, 0.36f, 0.42f, 0.31f);
            paint.Polygon(Dark, 0.25f, 0.31f, 0.33f, 0.31f, 0.33f, 0.41f, 0.25f, 0.41f);
            paint.Polygon(Dark, 0.67f, 0.31f, 0.75f, 0.31f, 0.75f, 0.41f, 0.67f, 0.41f);
            paint.Polygon(Roof, 0.10f, 0.47f, 0.90f, 0.47f, 0.66f, 0.76f, 0.34f, 0.76f);
            paint.Polygon(Pole, 0.49f, 0.74f, 0.51f, 0.74f, 0.51f, 0.97f, 0.49f, 0.97f);
            paint.Polygon(Cloth, 0.51f, 0.96f, 0.68f, 0.90f, 0.51f, 0.84f);
            return paint.ToTexture("ana-bina yer tutucu");
        }

        private static Texture2D Construction()
        {
            var paint = new Canvas(512, 0.008f);
            paint.Ellipse(0.5f, 0.26f, 0.37f, 0.22f, Stone);
            paint.Polygon(Pole, 0.18f, 0.28f, 0.21f, 0.28f, 0.21f, 0.66f, 0.18f, 0.66f);
            paint.Polygon(Pole, 0.79f, 0.28f, 0.82f, 0.28f, 0.82f, 0.66f, 0.79f, 0.66f);
            paint.Polygon(Wall, 0.18f, 0.24f, 0.30f, 0.12f, 0.70f, 0.12f, 0.82f, 0.24f, 0.82f, 0.30f, 0.66f, 0.27f, 0.50f, 0.33f, 0.34f, 0.27f, 0.18f, 0.32f);
            paint.Polygon(Pole, 0.29f, 0.10f, 0.32f, 0.10f, 0.32f, 0.58f, 0.29f, 0.58f);
            paint.Polygon(Pole, 0.68f, 0.10f, 0.71f, 0.10f, 0.71f, 0.58f, 0.68f, 0.58f);
            paint.Polygon(Pole, 0.14f, 0.53f, 0.86f, 0.53f, 0.86f, 0.56f, 0.14f, 0.56f);
            paint.Polygon(Pole, 0.30f, 0.32f, 0.33f, 0.31f, 0.70f, 0.51f, 0.68f, 0.54f);
            return paint.ToTexture("ana-bina-insaat yer tutucu");
        }

        private static Texture2D Mine()
        {
            var paint = new Canvas(256, 0.018f);
            paint.Polygon(Metal, 0.63f, 0.45f, 0.77f, 0.45f, 0.77f, 0.95f, 0.63f, 0.95f);
            paint.Polygon(Earth, 0.08f, 0.16f, 0.24f, 0.05f, 0.76f, 0.05f, 0.92f, 0.16f, 0.85f, 0.48f, 0.66f, 0.68f, 0.34f, 0.72f, 0.15f, 0.50f);
            paint.Polygon(Pole, 0.27f, 0.05f, 0.73f, 0.05f, 0.68f, 0.50f, 0.32f, 0.50f);
            paint.Polygon(Dark, 0.36f, 0.05f, 0.64f, 0.05f, 0.61f, 0.42f, 0.39f, 0.42f);
            paint.Ellipse(0.50f, 0.13f, 0.09f, 0.08f, OreColor);
            return paint.ToTexture("maden yer tutucu");
        }

        private static Texture2D Ore()
        {
            var paint = new Canvas(64, 0.07f);
            paint.Polygon(OreColor, 0.10f, 0.28f, 0.34f, 0.08f, 0.72f, 0.10f, 0.92f, 0.36f, 0.78f, 0.74f, 0.42f, 0.90f, 0.14f, 0.64f);
            return paint.ToTexture("cevher yer tutucu");
        }

        private static Texture2D Log()
        {
            var paint = new Canvas(64, 0.07f);
            paint.Polygon(Earth, 0.06f, 0.30f, 0.72f, 0.14f, 0.92f, 0.40f, 0.28f, 0.66f, 0.06f, 0.56f);
            paint.Ellipse(0.18f, 0.46f, 0.15f, 0.19f, Pole);
            return paint.ToTexture("odun yer tutucu");
        }

        private static Texture2D Rock()
        {
            var paint = new Canvas(64, 0.07f);
            paint.Polygon(Stone, 0.10f, 0.28f, 0.34f, 0.08f, 0.72f, 0.10f, 0.92f, 0.36f, 0.78f, 0.74f, 0.42f, 0.90f, 0.14f, 0.64f);
            return paint.ToTexture("tas yer tutucu");
        }

        /// <summary>Türüne göre önünde farklı bir eşya duran kulübe.</summary>
        private static Texture2D Hut(string file)
        {
            var paint = new Canvas(256, 0.014f);
            paint.Polygon(Wall, 0.12f, 0.10f, 0.28f, 0.02f, 0.72f, 0.02f, 0.88f, 0.10f, 0.88f, 0.48f, 0.12f, 0.48f);
            paint.Polygon(file == "tas-ocagi" || file == "zirh-atolyesi" ? Stone : Roof, 0.03f, 0.44f, 0.97f, 0.44f, 0.72f, 0.86f, 0.28f, 0.86f);
            paint.Polygon(Dark, 0.40f, 0.02f, 0.60f, 0.02f, 0.60f, 0.30f, 0.50f, 0.36f, 0.40f, 0.30f);
            if (file == "oduncu") { paint.Ellipse(0.20f, 0.12f, 0.10f, 0.10f, Pole); paint.Ellipse(0.80f, 0.12f, 0.10f, 0.10f, Pole); }
            else if (file == "tas-ocagi") { paint.Ellipse(0.20f, 0.10f, 0.13f, 0.09f, Stone); paint.Ellipse(0.80f, 0.10f, 0.13f, 0.09f, OreColor); }
            else if (file == "depo") { paint.Polygon(Pole, 0.10f, 0.02f, 0.32f, 0.02f, 0.32f, 0.22f, 0.10f, 0.22f); paint.Polygon(Pole, 0.68f, 0.02f, 0.90f, 0.02f, 0.90f, 0.22f, 0.68f, 0.22f); }
            else if (file == "silah-atolyesi") paint.Polygon(Metal, 0.47f, 0.52f, 0.53f, 0.52f, 0.55f, 0.90f, 0.50f, 0.98f, 0.45f, 0.90f);
            else paint.Polygon(Metal, 0.38f, 0.80f, 0.50f, 0.52f, 0.62f, 0.80f, 0.62f, 0.94f, 0.38f, 0.94f);
            return paint.ToTexture(file + " yer tutucu");
        }

        private static Texture2D Rampart(bool gate)
        {
            var paint = new Canvas(256, 0.018f);
            paint.Polygon(Stone, 0.04f, 0.02f, 0.96f, 0.02f, 0.96f, 0.72f, 0.04f, 0.72f);
            for (int i = 0; i < 3; i++) paint.Polygon(Stone, 0.04f + 0.34f * i, 0.66f, 0.28f + 0.34f * i, 0.66f, 0.28f + 0.34f * i, 0.94f, 0.04f + 0.34f * i, 0.94f);
            if (gate) paint.Polygon(Earth, 0.24f, 0.02f, 0.76f, 0.02f, 0.76f, 0.46f, 0.50f, 0.58f, 0.24f, 0.46f);
            return paint.ToTexture(gate ? "kapi yer tutucu" : "sur yer tutucu");
        }

        private static Texture2D Tower(string file)
        {
            var paint = new Canvas(256, 0.014f);
            paint.Polygon(Stone, 0.22f, 0.02f, 0.78f, 0.02f, 0.70f, 0.62f, 0.30f, 0.62f);
            paint.Polygon(Wall, 0.14f, 0.58f, 0.86f, 0.58f, 0.86f, 0.74f, 0.14f, 0.74f);
            if (file == "okcu-kulesi") paint.Polygon(Roof, 0.10f, 0.78f, 0.90f, 0.78f, 0.50f, 0.99f);
            else { paint.Polygon(Pole, 0.30f, 0.74f, 0.36f, 0.70f, 0.80f, 0.92f, 0.76f, 0.97f); paint.Ellipse(0.80f, 0.92f, 0.08f, 0.07f, Stone); }
            return paint.ToTexture(file + " yer tutucu");
        }

        private static Texture2D Smoke()
        {
            var paint = new Canvas(64, 0f);
            paint.Ellipse(0.5f, 0.5f, 0.42f, 0.42f, new Color(0.64f, 0.63f, 0.60f));
            return paint.ToTexture("duman yer tutucu");
        }

        // ---- Yere yatanlar ----

        /// <param name="end">Bandın bittiği yer; 1'den büyükse kesintisiz sürer.</param>
        private static Texture2D StraightBelt(float end)
        {
            var paint = new Canvas(128, 0.025f);
            paint.Polygon(Metal, 0.08f, -0.1f, 0.92f, -0.1f, 0.92f, end, 0.08f, end);
            paint.Polygon(Belt, 0.17f, -0.1f, 0.83f, -0.1f, 0.83f, end, 0.17f, end);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.125f + 0.25f * i;
                if (y < end - 0.1f) paint.Fill((u, v) => Mathf.Max(Mathf.Abs(u - 0.5f) - 0.3f, Mathf.Abs(v - y) - 0.02f), Tread, false);
            }
            return paint.ToTexture("bant yer tutucu");
        }

        /// <summary>Soldan girer, üstten çıkar: sol üst köşenin çevresinde çeyrek halka.</summary>
        private static Texture2D CornerBelt()
        {
            var paint = new Canvas(128, 0.025f);
            float Middle(float u, float v) => Mathf.Abs(Mathf.Sqrt(u * u + (1f - v) * (1f - v)) - 0.5f);
            paint.Fill((u, v) => Middle(u, v) - 0.42f, Metal);
            paint.Fill((u, v) => Middle(u, v) - 0.33f, Belt);
            for (int i = 0; i < 3; i++)
            {
                float angle = (15f + 30f * i) * Mathf.PI / 180f, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                paint.Fill((u, v) => Mathf.Max(Middle(u, v) - 0.3f, Mathf.Abs(u * s - (1f - v) * c) - 0.02f), Tread, false);
            }
            return paint.ToTexture("bant kose yer tutucu");
        }

        private static Texture2D OreBed()
        {
            var paint = new Canvas(128, 0.02f);
            paint.Polygon(Rust, 0.06f, 0.14f, 0.30f, 0.04f, 0.72f, 0.07f, 0.95f, 0.20f, 0.94f, 0.74f, 0.76f, 0.95f, 0.28f, 0.94f, 0.05f, 0.78f);
            paint.Ellipse(0.32f, 0.66f, 0.13f, 0.11f, OreColor);
            paint.Ellipse(0.68f, 0.36f, 0.12f, 0.14f, OreColor);
            paint.Ellipse(0.66f, 0.76f, 0.07f, 0.06f, OreColor);
            paint.Ellipse(0.28f, 0.28f, 0.08f, 0.07f, OreColor);
            return paint.ToTexture("cevher yatagi yer tutucu");
        }

        /// <summary>Koyu kenarlı düz renk şekiller boyar. Uzaklık fonksiyonu içeride eksidir.</summary>
        private sealed class Canvas
        {
            private readonly int _size;
            private readonly float _line;
            private readonly Color[] _pixels;

            public Canvas(int size, float line)
            {
                _size = size;
                _line = line;
                _pixels = new Color[size * size];
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = new Color(Ink.r, Ink.g, Ink.b, 0f); // Saydam kenar açık renk sızdırmaz
            }

            public void Fill(Func<float, float, float> distance, Color color, bool outlined = true)
            {
                float soft = 1f / _size;
                for (int y = 0; y < _size; y++)
                for (int x = 0; x < _size; x++)
                {
                    float d = distance((x + 0.5f) / _size, (y + 0.5f) / _size), cover = Mathf.Clamp01(0.5f - d / soft);
                    if (cover <= 0f) continue;
                    Color top = outlined ? Color.Lerp(Ink, color, Mathf.Clamp01(0.5f - (d + _line) / soft)) : color, under = _pixels[y * _size + x];
                    Color mixed = Color.Lerp(under, top, cover);
                    mixed.a = under.a + (1f - under.a) * cover;
                    _pixels[y * _size + x] = mixed;
                }
            }

            public void Ellipse(float x, float y, float radiusX, float radiusY, Color color) => Fill((u, v) =>
            {
                float a = (u - x) / radiusX, b = (v - y) / radiusY;
                return (Mathf.Sqrt(a * a + b * b) - 1f) * Mathf.Min(radiusX, radiusY);
            }, color);

            /// <param name="points">Köşeler: x, y, x, y...</param>
            public void Polygon(Color color, params float[] points) => Fill((u, v) =>
            {
                float nearest = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = points.Length - 2; i < points.Length; j = i, i += 2)
                {
                    float ax = points[i], ay = points[i + 1], ex = points[j] - ax, ey = points[j + 1] - ay, wx = u - ax, wy = v - ay;
                    float t = Mathf.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey)), dx = wx - ex * t, dy = wy - ey * t;
                    nearest = Mathf.Min(nearest, dx * dx + dy * dy);
                    if (ay > v != ay + ey > v && u < ex * (v - ay) / ey + ax) inside = !inside;
                }
                return Mathf.Sqrt(nearest) * (inside ? -1f : 1f);
            }, color);

            public Texture2D ToTexture(string name)
            {
                var texture = new Texture2D(_size, _size, TextureFormat.RGBA32, true)
                {
                    name = name, hideFlags = HideFlags.DontSave, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixels(_pixels);
                texture.Apply(true, true);
                return texture;
            }
        }
    }
}
