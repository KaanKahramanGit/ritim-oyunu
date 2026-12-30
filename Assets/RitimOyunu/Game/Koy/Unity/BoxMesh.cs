using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Renkli kutulardan tek ağ. Konumlar haritanındır: (x, y, yükseklik), y güneye artar; ağda (x, yükseklik, -y) olur.
    /// Normaller harita ekseninde kalır, gölgelendirici öyle bekler.
    /// </summary>
    internal sealed class BoxMesh
    {
        public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };

        private readonly List<Vector3> _positions = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector4> _edges = new List<Vector4>(); // Yüzdeki yer ve yüzün boyu: kenar çizgisi için
        private readonly List<int> _triangles = new List<int>();

        public void Clear()
        {
            _positions.Clear();
            _normals.Clear();
            _colors.Clear();
            _edges.Clear();
            _triangles.Clear();
        }

        /// <param name="forward">Kutunun önü, haritada birim vektör.</param>
        /// <param name="halfSide">Yana ve öne yarı boyları.</param>
        public void Box(Vector2 middle, Vector2 forward, float halfSide, float halfForward, float bottom, float top, Color color)
        {
            var side = new Vector2(-forward.y, forward.x);
            Vector2 s = side * halfSide, f = forward * halfForward;
            Vector2 a = middle - s - f, b = middle + s - f, c = middle + s + f, d = middle - s + f;
            float w = halfSide * 2, l = halfForward * 2, h = top - bottom;
            Quad(Point(a, top), Point(b, top), Point(c, top), Point(d, top), new Vector3(0, 0, 1), w, l, color);
            Wall(a, b, -forward, w);
            Wall(b, c, side, l);
            Wall(c, d, forward, w);
            Wall(d, a, -side, l);

            void Wall(Vector2 from, Vector2 to, Vector2 normal, float length) =>
                Quad(Point(from, bottom), Point(to, bottom), Point(to, top), Point(from, top), new Vector3(normal.x, normal.y, 0), length, h, color);
        }

        private static Vector3 Point(Vector2 map, float height) => new Vector3(map.x, height, -map.y);

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float width, float height, Color color)
        {
            int first = _positions.Count;
            _positions.Add(a);
            _positions.Add(b);
            _positions.Add(c);
            _positions.Add(d);
            _edges.Add(new Vector4(0, 0, width, height));
            _edges.Add(new Vector4(width, 0, width, height));
            _edges.Add(new Vector4(width, height, width, height));
            _edges.Add(new Vector4(0, height, width, height));
            for (int i = 0; i < 4; i++)
            {
                _normals.Add(normal);
                _colors.Add(color);
            }
            _triangles.Add(first);
            _triangles.Add(first + 1);
            _triangles.Add(first + 2);
            _triangles.Add(first);
            _triangles.Add(first + 2);
            _triangles.Add(first + 3);
        }

        public void Write()
        {
            Mesh.Clear();
            Mesh.SetVertices(_positions);
            Mesh.SetNormals(_normals);
            Mesh.SetColors(_colors);
            Mesh.SetUVs(0, _edges);
            Mesh.SetTriangles(_triangles, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); // Yer değiştirme gölgelendiricide; elenmesin
        }
    }
}
