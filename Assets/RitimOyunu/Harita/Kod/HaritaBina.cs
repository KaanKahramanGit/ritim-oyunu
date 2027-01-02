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
        private const float SergiX0 = 1140, SergiX1 = 1232, SergiY0 = 1325, SergiY1 = 1555, SergiSira = 28;
        private Bina[] _bina;

        private static readonly Rect BinaSergi = Rect.MinMaxRect(SergiX0, SergiY0, SergiX1, SergiY1);

        private static bool Icinde(Rect r, float x, float y, float pay) => x > r.xMin - pay && x < r.xMax + pay && y > r.yMin - pay && y < r.yMax + pay;
        private static bool SergiIci(float x, float y, float pay = 0) => Icinde(BinaSergi, x, y, pay);
        private bool BinaSergide => _bina != null && SergiIci(_x, _y, 25);

        private void SergiVeBolgeKur()
        {
            var ek = gameObject.AddComponent<HaritaBinaEk>(); ek.hideFlags = HideFlags.DontSave; ek.Ciz = SergiArayuz;
            StartCoroutine(SergiAksin()); BolgeKur();
        }

        private IEnumerator SergiAksin()
        {
            while (true)
            {
                yield return null; // Update'ten sonra, LateUpdate'ten önce çalışır
                if (!DunyaAcik) continue;
                Keyboard k = Keyboard.current;
                if (k != null && !SayfaAcik)
                {
                    if (!_mac && k.bKey.wasPressedThisFrame) { if (BinaSergide) BaseGit(); else SergiGit(); }
                    if (!_mac && k.yKey.wasPressedThisFrame) { if (YaratikSergide) BaseGit(); else YaratikSergiGit(); }
                }
                if (YaratikSergide) _gorus = Mathf.Max(_gorus, Mathf.Lerp(75, 60, _gece));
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
        public void SergiAc() { if (!_hazir) { _sergiIste = true; return; } if (_ekran == Ekranlar.AnaMenu || _ekran == Ekranlar.Film) OyunaGir(false); if (_bina == null || !SergiIci(_x, _y, 25)) SergiGit(); }

        private void SergiGit()
        {
            if (_bina == null) SergiKur();
            _hUz = 150; Git((SergiX0 + SergiX1) / 2, _bina[0].Y + 6);
            Mesaj("Ana binalar: yukarı yürü, her sırada bir karakter", 7);
        }

        private void BaseGit() { _hUz = 100; Basla(); GorGuncelle(); Mesaj("Base'desin", 2); }

        private void SergiKur()
        {
            _bina = JsonUtility.FromJson<BinaDosya>(Resources.Load<TextAsset>("Harita/BinaVeri").text).binalar;
            var agac = new[] { new DizAgi(), new DizAgi() }; var dip = new DizAgi(); var taban = new TabanAgi(); var zar = new System.Random(7);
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
                    taban.Ekle(b, s >= 2 && k != 2 && k != 3 ? 1 : s >= 2 ? .45f : 0);
                    DibiniDonat(dip, b, zar);
                    if (k != 2 && k != 4) isik.Add(new Nokta { x = b.X, y = b.Y + 1.2f, r = 8 + s * 1.6f }); // mavi ve turkuaz ateşliler turuncu yanmasın
                }
            }
            _v.Isiklar = isik.ToArray();
            for (int t = 0; t < 2; t++)
            {
                agac[t].Yaz(true); var d = Resources.Load<Texture2D>("Harita/AtlasBina" + (t + 1));
                SergiNesne("AnaBinalar", agac[t].Ag, SergiMalzeme("HaritaBina", d), SergiMalzeme("HaritaBinaGolge", d));
            }
            dip.Yaz(true); SergiNesne("AnaBinaDip", dip.Ag, SergiMalzeme("HaritaNesne", Resources.Load<Texture2D>("Harita/AtlasNesne")));
            SergiNesne("AnaBinaTaban", taban.Yaz(), SergiMalzeme("HaritaTaban", null));
            AlaniBosalt(BinaSergi, SergidenKalkar);
            for (float y = SergiY0; y <= SergiY1; y += 20) Isaretle((SergiX0 + SergiX1) / 2, y, 78);
            SisIsle();
        }

        /// <summary>Duvar dibine ot, taş ve çalı serper; kapı önü açık kalır.</summary>
        private void DibiniDonat(DizAgi a, Bina b, System.Random zar)
        {
            float R(float x, float y) => x + (y - x) * (float)zar.NextDouble();
            void Koy(string ad, float dx, float dy, float boy) => a.Ekle(b.X + dx, b.Y + dy, _v.Yukseklik(b.X + dx, b.Y + dy), boy, _v.Cizim[ad], 8, .1202f, zar.Next(2) == 0);
            float y2 = b.en * .47f;
            for (float t = -y2; t <= y2; t += R(.4f, 2.1f))
            {
                if (Mathf.Abs(t) < b.en * .13f) continue;
                double q = zar.NextDouble();
                if (q < .62) Koy("ot", t, R(.1f, 1.3f), R(1.1f, 2.3f)); else if (q < .7) Koy("kuruot", t, R(.1f, .9f), R(.9f, 1.4f)); else Koy("kaya", t, R(.2f, 1.2f), -R(.7f, 1.6f));
            }
            foreach (int yan in new[] { -1, 1 })
            {
                Koy("saklan", yan * (y2 + R(-.2f, .7f)), R(-.6f, .1f), R(2.6f, 3.4f) + b.en * .05f);
                Koy("kaya", yan * (y2 + R(.6f, 1.6f)), R(.5f, 1.3f), -R(1.3f, 2.2f));
                for (int i = 0; i < 4; i++) Koy(i > 0 ? "ot" : "kuruot", yan * (y2 + R(-.6f, 1.8f)), R(.2f, 2), R(1.4f, 2.4f));
            }
            for (int i = 0; i < 6 + b.en * .5f; i++)
            {   // toprağın kenar çizgisi
                float u = R(.15f, .85f) * Mathf.PI, rx = b.en * .5f + 1.9f, ry = b.en * .13f + 2;
                if (Mathf.Abs(Mathf.Cos(u)) > .22f) Koy(zar.Next(5) == 0 ? "kaya" : "ot", Mathf.Cos(u) * rx, Mathf.Sin(u) * ry, zar.Next(2) == 0 ? 1.1f : 1.6f);
            }
        }

        /// <summary>Zemin ağının köşelerine birebir oturan bina tabanı yaması.</summary>
        private sealed class TabanAgi
        {
            private readonly List<Vector3> _p = new List<Vector3>(); private readonly List<Vector4> _b = new List<Vector4>(); private readonly List<Vector2> _t = new List<Vector2>(); private readonly List<int> _i = new List<int>();
            public void Ekle(Bina b, float tas, float el = 0)
            {
                int yx = Mathf.CeilToInt(b.en * .5f + 6), arka = Mathf.CeilToInt(b.en * .35f + 7), on = Mathf.CeilToInt(b.en * .32f + 9);
                int x0 = Mathf.FloorToInt(b.X) - yx, y0 = Mathf.FloorToInt(b.Y) - arka, w = yx * 2 + 1, h = arka + on + 1, n = _p.Count;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        _p.Add(new Vector3(x0 + x, 0, y0 + y)); _b.Add(new Vector4(b.X, b.Y, b.en, b.X * .37f + b.Y * .11f)); _t.Add(new Vector2(tas, el));
                        if (x == w - 1 || y == h - 1) continue;
                        int q = n + y * w + x; _i.Add(q); _i.Add(q + 1); _i.Add(q + w); _i.Add(q + 1); _i.Add(q + w + 1); _i.Add(q + w);
                    }
            }
            public Mesh Yaz()
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                m.SetVertices(_p); m.SetUVs(0, _b); m.SetUVs(1, _t); m.SetTriangles(_i, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f); return m;
            }
        }

        /// <summary>Küçük ot ve taşlar kalır; büyükler ve binanın içine denk gelenler kalkar.</summary>
        private bool SergidenKalkar(Vector3 p, Vector3 kose)
        {
            float x = p.x, y = -p.z; if (!SergiIci(x, y, 3)) return false;
            if (Mathf.Abs(kose.z) > 2.6f) return true;
            foreach (Bina b in _bina) if (Mathf.Abs(x - b.X) < b.en * .5f + 1 && y > b.Y - 5 && y < b.Y + 3) return true;
            return false;
        }

        private static Material SergiMalzeme(string ad, Texture t)
        {
            var m = new Material(Resources.Load<Shader>("Harita/" + ad)) { hideFlags = HideFlags.DontSave };
            if (t) m.SetTexture("_Atlas", t); return m;
        }

        private GameObject SergiNesne(string ad, Mesh ag, params Material[] m)
        {
            var g = new GameObject(ad) { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = ag; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
        }

        /// <summary>Sergi alanındaki ağaç, kaya, kaynak, kapı ve yaratıkları bu oturum için kaldırır. Harita verisi değişmez.</summary>
        private void AlaniBosalt(Rect r, Func<Vector3, Vector3, bool> kalkar = null) => AlaniBosalt(new List<Rect> { r }, kalkar);

        /// <summary>Çok alan için çizimlerin üstünden bir kez geçer.</summary>
        private void AlaniBosalt(List<Rect> alan, Func<Vector3, Vector3, bool> kalkar = null)
        {
            bool Birinde(float x, float y, float pay) { foreach (Rect a in alan) if (Icinde(a, x, y, pay)) return true; return false; }
            var p = new List<Vector3>(); var kose = new List<Vector3>();
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>())
            {
                if (f.name != "Nesneler" && f.name != "Agaclar") continue;
                f.sharedMesh.GetVertices(p); f.sharedMesh.GetUVs(0, kose); bool degisti = false;
                for (int i = 0; i < p.Count; i++) if (Birinde(p[i].x, -p[i].z, 3) && (kalkar == null || kalkar(p[i], kose[i]))) { kose[i] = Vector3.zero; degisti = true; }
                if (degisti) f.sharedMesh.SetUVs(0, kose);
            }
            foreach (Rect r in alan)
            for (float y = r.yMin - 8; y < r.yMax + 16; y += 8)
                for (float x = r.xMin - 8; x < r.xMax + 16; x += 8)
                    _v.Engeller(x, y).RemoveAll(i => { Vector4 e = _v.Engel(i); return Icinde(r, e.x, e.y, 3); });
            _v.Kaynaklar = Array.FindAll(_v.Kaynaklar, k => !Birinde(k.x, k.y, 3));
            foreach (Yaratik m in _v.Yaratiklar) if (!m.C.IsShow && Birinde(m.hx, m.hy, 10)) _yar.Remove(m.C);
            _v.Yaratiklar = Array.FindAll(_v.Yaratiklar, m => m.C.IsShow || !Birinde(m.hx, m.hy, 10));
            foreach (Rect r in alan) _yarDunya.Kapali.Add(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6)); // dışarıda gezen yaratık içeri girmesin
            _v.Yerler = Array.FindAll(_v.Yerler, q => !Birinde(q.x, q.y, 3));
            _v.Calilar = Array.FindAll(_v.Calilar, c => !Birinde(c.x, c.y, 3));
        }

        private void SergiArayuz()
        {
            if (_v == null || _st == null || SayfaAcik) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(_ol, _ol, 1));
            bool icinde = BinaSergide, yaratikta = YaratikSergide;
            if (icinde)
                foreach (Bina b in _bina)
                {
                    if (Mathf.Abs(b.Y - _y) > 45) continue;
                    Vector2 e = Ekran(b.X, b.Y + 1.6f, _v.Yukseklik(b.X, b.Y + 1.6f)); if (e.y < 0 || e.y > _yuk) continue;
                    Yazi(new Rect(e.x - 120, e.y, 240, 22), b.ad, 16, Altin, TextAnchor.UpperCenter, true);
                    Yazi(new Rect(e.x - 120, e.y + 19, 240, 18), _v.Klaslar[b.klas].ad + ", seviye " + b.seviye, 13, Kagit, TextAnchor.UpperCenter);
                }
            if (yaratikta) YaratikSergiYazi();
            if (_panel || _mac) return;
            // üç yere ışınlanma: base, binalar, yaratıklar
            if (Dugme(new Rect(66, _yuk - 52, 72, 44), "Base", !icinde && !yaratikta)) BaseGit();
            if (Dugme(new Rect(142, _yuk - 52, 110, 44), "Binalar (B)", icinde)) SergiGit();
            if (Dugme(new Rect(256, _yuk - 52, 130, 44), "Yaratıklar (Y)", yaratikta)) YaratikSergiGit();
        }
    }

    /// <summary>HaritaOyun'un kendi OnGUI'sine dokunmadan sergi yazılarını çizer.</summary>
    public sealed class HaritaBinaEk : MonoBehaviour
    {
        public Action Ciz;
        private void OnGUI() => Ciz?.Invoke();
    }
}
