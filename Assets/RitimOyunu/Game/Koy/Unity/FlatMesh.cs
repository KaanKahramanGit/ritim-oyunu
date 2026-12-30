using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Yere yatık dörtgenler; haritayla birlikte döner. Zeminin kıvrımına uysun diye yarım birimlik parçalara bölünür.
    /// Konumlar haritanındır: (x, y), y güneye artar.
    /// </summary>
    internal sealed class FlatMesh
    {
        private const float Part = 0.5f;

        public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };

        private readonly Func<float, float, float> _height;
        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        public FlatMesh(Func<float, float, float> height) => _height = height;

        public void Clear()
        {
            _positions.Clear();
            _colors.Clear();
            _uvs.Clear();
            _triangles.Clear();
        }

        /// <param name="forward">Resmin üstünün baktığı yön, haritada birim vektör.</param>
        /// <param name="above">Zeminden yükseklik.</param>
        /// <param name="mirrored">Resmin solu ile sağı yer değiştirir.</param>
        public void Add(Vector2 middle, Vector2 forward, float halfSide, float halfForward, float above, Color color, bool mirrored = false)
        {
            var side = new Vector2(-forward.y, forward.x); // İleri bakınca sağ
            int columns = Mathf.Max(1, Mathf.CeilToInt(2f * halfSide / Part)), rows = Mathf.Max(1, Mathf.CeilToInt(2f * halfForward / Part));
            int first = _positions.Count;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= columns; i++)
            {
                float u = (float)i / columns, v = (float)j / rows;
                Vector2 at = middle + side * ((2f * u - 1f) * halfSide) + forward * ((2f * v - 1f) * halfForward);
                _positions.Add(new Vector3(at.x, _height(at.x, at.y) + above, -at.y));
                _colors.Add(color);
                _uvs.Add(new Vector2(mirrored ? 1f - u : u, v));
            }
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                int a = first + j * (columns + 1) + i, b = a + 1, d = a + columns + 1, c = d + 1;
                _triangles.Add(a);
                _triangles.Add(b);
                _triangles.Add(c);
                _triangles.Add(a);
                _triangles.Add(c);
                _triangles.Add(d);
            }
        }

        public void Write()
        {
            Mesh.Clear();
            Mesh.SetVertices(_positions);
            Mesh.SetColors(_colors);
            Mesh.SetUVs(0, _uvs);
            Mesh.SetTriangles(_triangles, 0, false);
            Mesh.RecalculateBounds();
        }
    }
}
