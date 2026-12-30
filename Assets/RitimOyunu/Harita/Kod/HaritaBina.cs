using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Ana bina sergisi (ön izleme): sekiz karakterin dört seviyelik ana binası haritada sıra sıra durur.
    /// Yalnız B tuşu ya da düğmeyle açılır; açılmadıkça haritayı, köyü ve dövüşü etkilemez. İnşa kuralı içermez.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        [Serializable] private sealed class Bina { public int klas, seviye, atlas, hucre; public string ad; public float boy, en, yuk; [NonSerialized] public float X, Y; }
        [Serializable] private sealed class BinaDosya { public Bina[] binalar; }

        // Haritanın düz ve boş yeri; sıralar güneyden kuzeye
        private const float SergiX0 = 438, SergiX1 = 530, SergiY0 = 406, SergiY1 = 636, SergiSira = 28;
        private Bina[] _bina; private bool _sergide;

        private bool SergiIci(float x, float y, float pay = 0) => x > SergiX0 - pay && x < SergiX1 + pay && y > SergiY0 - pay && y < SergiY1 + pay;

        private void Start()
        {
            var ek = gameObject.AddComponent<HaritaBinaEk>(); ek.hideFlags = HideFlags.DontSave; ek.Ciz = SergiArayuz;
            StartCoroutine(SergiAksin());
        }

        private IEnumerator SergiAksin()
        {
            while (true)
            {
                yield return null; // Update'ten sonra, LateUpdate'ten önce çalışır
                Keyboard k = Keyboard.current;
                if (k != null && k.bKey.wasPressedThisFrame && !SayfaAcik) SergiGit();
                if (_bina == null || !SergiIci(_x, _y, 25)) continue;
                _gorus = Mathf.Max(_gorus, Mathf.Lerp(80, 60, _gece)); // sergide bütün sıra görünsün
                for (int tur = 0; tur < 3; tur++)
                    foreach (Bina b in _bina)
                    {
                        if (Mathf.Abs(b.X - _x) > 20 || Mathf.Abs(b.Y - _y) > 12) continue;
                        float r = Mathf.Min(2.4f, b.en * .16f), yari = b.en * .42f - r; int n = Mathf.Max(2, Mathf.CeilToInt(yari * 2 / (r * 1.1f)) + 1);
                        for (int i = 0; i < n; i++) Ittir(ref _x, ref _y, b.X - yari + yari * 2 * i / (n - 1), b.Y - r * .75f, r);
                    }
            }
        }

        /// <summary>Sergiyi açar; zaten oradaysa yerinde kalır.</summary>
        public void SergiAc() { if (_bina == null || !SergiIci(_x, _y, 25)) SergiGit(); }

        private void SergiGit()
        {
            if (_bina == null) SergiKur();
            if (_sergide && SergiIci(_x, _y, 25)) { _sergide = false; _hUz = 100; Basla(); return; }
            _sergide = true; _hUz = 150; Git((SergiX0 + SergiX1) / 2, _bina[0].Y + 6);
            Mesaj("Ana binalar: yukarı yürü, her sırada bir karakter. Geri dön: B", 7);
        }

        private void SergiKur()
        {
            _bina = JsonUtility.FromJson<BinaDosya>(Resources.Load<TextAsset>("Harita/BinaVeri").text).binalar;
            AlaniBosalt();
            var agac = new[] { new DizAgi(), new DizAgi() }; var leke = new DizAgi();
            var isik = new List<Nokta>(_v.Isiklar);
            for (int k = 0; k < 8; k++)
            {
                float top = 0; for (int s = 0; s < 4; s++) top += _bina[k * 4 + s].en;
                float ara = Mathf.Min(8, (SergiX1 - SergiX0 - top) / 4), x = (SergiX0 + SergiX1 - top - ara * 3) / 2;
                for (int s = 0; s < 4; s++)
                {
                    Bina b = _bina[k * 4 + s]; b.X = x + b.en / 2; b.Y = SergiY1 - 8 - k * SergiSira; x += b.en + ara;
                    float z = _v.Yukseklik(b.X, b.Y);
                    for (float q = -.4f; q <= .4f; q += .2f) z = Mathf.Min(z, _v.Yukseklik(b.X + b.en * q, b.Y)); // hiçbir ucu havada kalmasın
                    agac[b.atlas].Ekle(b.X, b.Y, z, -b.boy, b.hucre, 4, 1008f / 4096, false);
                    float g = b.en * 1.12f, Y = b.Y + g * .17f;
                    leke.Ekle(b.X, Y, _v.Yukseklik(b.X, Y), -g, _v.Cizim["leke"], 8, .1202f, false);
                    if (k != 2 && k != 4) isik.Add(new Nokta { x = b.X, y = b.Y + 1.2f, r = 8 + s * 1.6f }); // mavi ve turkuaz ateşliler turuncu yanmasın
                }
            }
            _v.Isiklar = isik.ToArray();
            for (int t = 0; t < 2; t++)
            {
                agac[t].Yaz(true); var d = Resources.Load<Texture2D>("Harita/AtlasBina" + (t + 1));
                SergiNesne("AnaBinalar", agac[t].Ag, SergiMalzeme("HaritaNesne", d), SergiMalzeme("HaritaGolge", d));
            }
            leke.Yaz(true); Material m = SergiMalzeme("HaritaGolge", Resources.Load<Texture2D>("Harita/AtlasNesne"));
            m.SetFloat("_Yumu", 1); m.SetFloat("_Karsi", 8); m.SetFloat("_Islem", 0); m.renderQueue = 2010;
            SergiNesne("AnaBinaGolge", leke.Ag, m);
            for (float y = SergiY0; y <= SergiY1; y += 20) Isaretle((SergiX0 + SergiX1) / 2, y, 78);
            SisIsle();
        }

        private static Material SergiMalzeme(string ad, Texture t)
        {
            var m = new Material(Resources.Load<Shader>("Harita/" + ad)) { hideFlags = HideFlags.DontSave };
            m.SetTexture("_Atlas", t); return m;
        }

        private void SergiNesne(string ad, Mesh ag, params Material[] m)
        {
            var g = new GameObject(ad) { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = ag; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>Sergi alanındaki ağaç, kaya, kaynak, kapı ve yaratıkları bu oturum için kaldırır. Harita verisi değişmez.</summary>
        private void AlaniBosalt()
        {
            var p = new List<Vector3>(); var kose = new List<Vector3>();
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>())
            {
                if (f.name != "Nesneler" && f.name != "Agaclar") continue;
                f.sharedMesh.GetVertices(p); f.sharedMesh.GetUVs(0, kose); bool degisti = false;
                for (int i = 0; i < p.Count; i++) if (SergiIci(p[i].x, -p[i].z, 3)) { kose[i] = Vector3.zero; degisti = true; }
                if (degisti) f.sharedMesh.SetUVs(0, kose);
            }
            for (float y = SergiY0 - 8; y < SergiY1 + 16; y += 8)
                for (float x = SergiX0 - 8; x < SergiX1 + 16; x += 8)
                    _v.Engeller(x, y).RemoveAll(i => { Vector4 e = _v.Engel(i); return SergiIci(e.x, e.y, 3); });
            _v.Kaynaklar = Array.FindAll(_v.Kaynaklar, k => !SergiIci(k.x, k.y, 3));
            _v.Yaratiklar = Array.FindAll(_v.Yaratiklar, m => !SergiIci(m.hx, m.hy, 10));
            _v.Yerler = Array.FindAll(_v.Yerler, q => !SergiIci(q.x, q.y, 3));
            _v.Calilar = Array.FindAll(_v.Calilar, c => !SergiIci(c.x, c.y, 3));
        }

        private void SergiArayuz()
        {
            if (_v == null || _st == null || SayfaAcik) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_ol, _ol, 1));
            bool icinde = _bina != null && SergiIci(_x, _y, 25);
            if (icinde)
                foreach (Bina b in _bina)
                {
                    if (Mathf.Abs(b.Y - _y) > 45) continue;
                    Vector2 e = Ekran(b.X, b.Y + 1.6f, _v.Yukseklik(b.X, b.Y + 1.6f)); if (e.y < 0 || e.y > _yuk) continue;
                    Yazi(new Rect(e.x - 120, e.y, 240, 22), b.ad, 16, Altin, TextAnchor.UpperCenter, true);
                    Yazi(new Rect(e.x - 120, e.y + 19, 240, 18), _v.Klaslar[b.klas].ad + ", seviye " + b.seviye, 13, Kagit, TextAnchor.UpperCenter);
                }
            if (!_panel && Dugme(new Rect(66, _yuk - 52, 190, 44), icinde ? "Base'e dön (B)" : "Ana binalar (B)", icinde)) SergiGit();
        }
    }

    /// <summary>HaritaOyun'un kendi OnGUI'sine dokunmadan sergi yazılarını çizer.</summary>
    public sealed class HaritaBinaEk : MonoBehaviour
    {
        public Action Ciz;
        private void OnGUI() => Ciz?.Invoke();
    }
}
