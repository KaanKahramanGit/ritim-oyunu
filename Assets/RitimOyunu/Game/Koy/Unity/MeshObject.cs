using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Sahnede tek kutu ağı ve malzemeleri. Kapatılınca hepsini siler.</summary>
    internal sealed class MeshObject : IDisposable
    {
        private readonly GameObject _object;
        private readonly List<Object> _owned = new List<Object>();

        public BoxMesh Boxes { get; } = new BoxMesh();

        /// <param name="shaders">Resources içindeki yollar. Birden çoksa aynı ağ her biriyle çizilir.</param>
        public MeshObject(string name, Transform parent, params string[] shaders)
        {
            _object = new GameObject(name) { hideFlags = HideFlags.DontSave };
            _object.transform.SetParent(parent, false);
            _object.AddComponent<MeshFilter>().sharedMesh = Boxes.Mesh;
            var renderer = _object.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = Array.ConvertAll(shaders, NewMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _owned.Add(Boxes.Mesh);
        }

        public void SetActive(bool active)
        {
            if (_object.activeSelf != active) _object.SetActive(active);
        }

        public void Dispose()
        {
            if (_object != null) Object.Destroy(_object);
            foreach (Object owned in _owned)
                if (owned != null) Object.Destroy(owned);
        }

        private Material NewMaterial(string path)
        {
            var shader = Resources.Load<Shader>(path);
            if (shader == null || !shader.isSupported) Debug.LogError("Köy gölgelendiricisi çalışmıyor: " + path);
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            _owned.Add(material);
            return material;
        }
    }
}
