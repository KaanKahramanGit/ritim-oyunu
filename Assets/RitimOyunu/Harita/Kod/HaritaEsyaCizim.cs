using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Eşyaların çizimleri: çantadaki küçük resim ve haritada uçan, yere düşen, dikilen silah. Dokuları
    /// Tools/Harita/esya_paketle.py hazırlar; hücre sırası EsyaVeri.json dosyasındadır. Oynanış kuralı içermez.
    /// </summary>
    public sealed partial class HaritaOyun
    {
#pragma warning disable 649 // JsonUtility doldurur
        [Serializable] private sealed class EsyaResmi { public string id; public float boy, tutx, tuty, aci, ek; public int tutus; public bool dik; }
        [Serializable] private sealed class EsyaDosya { public EsyaResmi[] esyalar; }
#pragma warning restore 649

        private Dictionary<string, int> _esyaHucre; private EsyaResmi[] _esyaResim;

        /// <summary>Eşyanın dokudaki hücresi, çizimi yoksa -1.</summary>
        private int EsyaHucre(string id)
        {
            if (_esyaHucre == null)
            {
                _esyaHucre = new Dictionary<string, int>(); EsyaResmi[] d = _esyaResim = JsonUtility.FromJson<EsyaDosya>(Resources.Load<TextAsset>("Harita/EsyaVeri").text).esyalar;
                for (int i = 0; i < d.Length; i++) _esyaHucre[d[i].id] = i;
            }
            return id != null && _esyaHucre.TryGetValue(id, out int h) ? h : -1;
        }

        private static Rect EsyaUv(int hucre) => new Rect(hucre % 8 / 8f, 1 - (hucre / 8 + 1) / 8f, 1 / 8f, 1 / 8f);

        /// <summary>Çantadaki küçük resim. Çizimi olmayan eşyada bir şey çizmez ve yalan döner.</summary>
        private bool EsyaSimge(Rect k, ItemSettings e, float alfa = 1)
        {
            int h = e == null ? -1 : EsyaHucre(e.Id); if (h < 0) return false;
            Color eski = GUI.color; GUI.color = new Color(1, 1, 1, alfa); GUI.DrawTextureWithTexCoords(k, _c.EsyaSimge, EsyaUv(h)); GUI.color = eski; return true;
        }

        private string SilahId(WeaponSettings w) => Array.Find(_esyaAyar.Items, e => e.Weapon == w)?.Id;

        /// <summary>Haritadaki eşya: ucu yukarı'ya bakar, ekrana dönüktür. yari: hücrenin yarım boyu, harita birimi.</summary>
        private bool EsyaCiz(string id, Vector3 o, Vector3 yukari, float yari, float isik)
        {
            int h = EsyaHucre(id); if (h < 0) return false;
            Vector3 ileri = kamera.transform.forward, u = Vector3.ProjectOnPlane(yukari, ileri); u = u.sqrMagnitude < 1e-4f ? kamera.transform.up : u.normalized;
            _c.Esyali.Kare(o, Vector3.Cross(u, ileri) * yari, u * yari, EsyaUv(h), new Color(isik, isik, isik)); return true;
        }
    }
}
