using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Köy çizimlerinin dokuları: Resources/Koy/Cizim içindeki PNG, yoksa yer tutucu (PlaceholderArt).</summary>
    internal sealed class ArtTextures : IDisposable
    {
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly List<Texture2D> _made = new List<Texture2D>();

        public Texture2D Get(string file)
        {
            if (_textures.TryGetValue(file, out Texture2D texture)) return texture;
            texture = Resources.Load<Texture2D>("Koy/Cizim/" + file);
            if (texture == null) _made.Add(texture = PlaceholderArt.Create(file));
            _textures.Add(file, texture);
            return texture;
        }

        /// <summary>Binanın bu karaktere özel çizimi; yoksa Savaşçı'nınki, o da yoksa yer tutucu.</summary>
        public Texture2D GetBuilding(string file, int character)
        {
            foreach (int c in new[] { character, 0 })
            {
                string name = file + "-" + c;
                if (_textures.TryGetValue(name, out Texture2D texture)) return texture;
                texture = Resources.Load<Texture2D>("Koy/Cizim/" + name);
                if (texture == null) continue;
                _textures.Add(name, texture);
                return texture;
            }
            return Get(file);
        }

        /// <summary>Resmin boyu / eni.</summary>
        public float Aspect(string file)
        {
            Texture2D texture = Get(file);
            return (float)texture.height / texture.width;
        }

        public void Dispose()
        {
            foreach (Texture2D texture in _made)
                if (texture != null) Object.Destroy(texture);
        }
    }
}
