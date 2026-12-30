using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Sahnede tek ağ ve malzemeleri. Kapatılınca hepsini siler; dokular ArtTextures'ındır.</summary>
    internal sealed class MeshObject : IDisposable
    {
        private readonly GameObject _object;
        private readonly Mesh _mesh;
        private readonly Material[] _materials;

        /// <param name="shaders">Resources içindeki yollar. Birden çoksa aynı ağ her biriyle çizilir.</param>
        public MeshObject(string name, Transform parent, Mesh mesh, params string[] shaders)
        {
            _mesh = mesh;
            _materials = Array.ConvertAll(shaders, NewMaterial);
            _object = new GameObject(name) { hideFlags = HideFlags.DontSave };
            _object.transform.SetParent(parent, false);
            _object.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = _object.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void SetActive(bool active)
        {
            if (_object.activeSelf != active) _object.SetActive(active);
        }

        public MeshObject With(Texture2D texture)
        {
            foreach (Material material in _materials) material.SetTexture("_Atlas", texture);
            return this;
        }

        /// <summary>Çizilme sırası ve kameraya doğru kaydırma (KoyYer).</summary>
        public MeshObject With(int renderQueue, float towardCamera)
        {
            _materials[0].renderQueue = renderQueue;
            _materials[0].SetFloat("_Ileri", towardCamera);
            return this;
        }

        public void SetFloat(string property, float value) => _materials[0].SetFloat(property, value);

        public void Dispose()
        {
            if (_object != null) Object.Destroy(_object);
            if (_mesh != null) Object.Destroy(_mesh);
            foreach (Material material in _materials)
                if (material != null) Object.Destroy(material);
        }

        private static Material NewMaterial(string path)
        {
            var shader = Resources.Load<Shader>(path);
            if (shader == null || !shader.isSupported) Debug.LogError("Köy gölgelendiricisi çalışmıyor: " + path);
            return new Material(shader) { hideFlags = HideFlags.DontSave };
        }
    }
}
