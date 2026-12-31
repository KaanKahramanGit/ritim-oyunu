using System.Collections.Generic;
using RitimOyunu.Game.Koy.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Kameraya dönük çizimler. Haritanın ağaçlarıyla (DizAgi) aynı yöntem ve aynı köşe biçimi: ağda yalnız durduğu yer ve
    /// köşenin payı yazar, kameraya çevirmeyi gölgelendirici yapar. Bu yüzden harita dönerken ağ değişmez ve gölgesini
    /// haritanın gölgelendiricisi (HaritaGolge) çizebilir.
    /// </summary>
    internal sealed class SpriteMesh
    {
        private const double MapStretch = 1.3; // HaritaGolge ve HaritaNesne'nin dikey çarpanı

        public readonly Mesh Mesh = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };

        private readonly List<Vector3> _positions = new List<Vector3>(), _corners = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Vector4> _extras = new List<Vector4>(); // Öne kayma, yerden yükseklik, görünürlük, ekrandaki boy
        private readonly List<int> _triangles = new List<int>();

        public void Clear()
        {
            _positions.Clear();
            _corners.Clear();
            _uvs.Clear();
            _extras.Clear();
            _triangles.Clear();
        }

        /// <param name="at">Kapladığı alanın ortası, haritada.</param>
        /// <param name="aspect">Resmin boyu / eni.</param>
        /// <param name="lift">Ayağının yerden yüksekliği.</param>
        /// <param name="area">Resmin dokudaki yeri, 0-1. Verilmezse bütün doku.</param>
        public void Add(Vector2 at, StandingArt art, float aspect, float lift = 0f, float scale = 1f, float alpha = 1f, Rect? area = null)
        {
            float width = (float)art.Width * scale, footX = (float)art.FootX, footY = (float)art.FootY;
            var tall = (float)(aspect * ArtTable.UprightStretch / MapStretch);
            var extra = new Vector4((float)art.Toward, lift, alpha, (1f - footY) * aspect * width);
            Rect uv = area ?? new Rect(0f, 0f, 1f, 1f);
            int first = _positions.Count;
            for (int i = 0; i < 4; i++)
            {
                float u = i == 1 || i == 2 ? 1f : 0f, v = i >= 2 ? 1f : 0f;
                _positions.Add(new Vector3(at.x, 0f, -at.y));
                _corners.Add(new Vector3(u - footX, (v - footY) * tall, -width)); // Eksi: rüzgârda sallanmaz
                _uvs.Add(new Vector2(uv.x + u * uv.width, uv.y + v * uv.height));
                _extras.Add(extra);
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
            Mesh.SetUVs(0, _corners);
            Mesh.SetUVs(1, _uvs);
            Mesh.SetUVs(2, _extras);
            Mesh.SetTriangles(_triangles, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); // Yerini gölgelendirici belirler; elenmesin
        }
    }
}
