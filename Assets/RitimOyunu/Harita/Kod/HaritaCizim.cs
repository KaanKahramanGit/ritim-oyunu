using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Harita
{
    /// <summary>Kameraya dönük çizimleri (ağaç, nesne, karakter) tek ağda toplar.</summary>
    public sealed class DizAgi
    {
        private readonly List<Vector3> _p = new List<Vector3>(), _k = new List<Vector3>();
        private readonly List<Vector3> _u = new List<Vector3>(); // z: katman, yalnız EkleEl doldurur
        private readonly List<Vector4> _s = new List<Vector4>(); // yalnız EkleDevrik doldurur: görünürlük, gövdedeki yükseklik, kökün yeri
        private readonly List<int> _i = new List<int>();
        public readonly Mesh Ag = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };

        public void Temizle() { _p.Clear(); _k.Clear(); _u.Clear(); _i.Clear(); _s.Clear(); }

        /// <param name="boy">Eksi ise rüzgârda sallanmaz.</param>
        public void Ekle(float x, float y, float z, float boy, int hucre, int sutun, float pay, bool ters, float egim = 0, int satir = 0)
        {
            int n = _p.Count; var p = new Vector3(x, z, -y); if (satir == 0) satir = sutun; pay *= sutun / (float)satir;
            float s = 1f / sutun, u = hucre % sutun * s, v = hucre / sutun / (float)satir, c = Mathf.Cos(egim), e = Mathf.Sin(egim);
            for (int q = 0; q < 4; q++)
            {
                float a = q == 1 || q == 2 ? 1 : 0, g = q >= 2 ? 1 : 0, X = a - .5f, Y = g - .3f;
                _p.Add(p);
                _k.Add(egim == 0 ? new Vector3(X, g, boy) : new Vector3(X * c - Y * e, .3f + X * e + Y * c, boy));
                _u.Add(new Vector2(u + (ters ? 1 - a : a) * s, 1 - (v + (1 - g) * pay)));
            }
            _i.Add(n); _i.Add(n + 1); _i.Add(n + 2); _i.Add(n); _i.Add(n + 2); _i.Add(n + 3);
        }

        /// <summary>Karakterin üstüne takılan parça (eldeki silah, yumruk). Ölçüler 256 piksellik karakter hücresindendir, y aşağı artar.</summary>
        /// <param name="orta">Parçanın ortası.</param><param name="sag">Yarım eni.</param><param name="ust">Yarım boyu.</param>
        /// <param name="uv">Dokudaki sol alt ve sağ üst köşe; aynalı resimde x'ler yer değiştirir.</param>
        /// <param name="kat">1 silah, 2 yumruk; eksi: gövdenin arkasında.</param>
        public void EkleEl(float x, float y, float z, float boy, Vector2 orta, Vector2 sag, Vector2 ust, Vector4 uv, float kat, bool ters, float egim)
        {
            int n = _p.Count; var p = new Vector3(x, z, -y); float c = Mathf.Cos(egim), e = Mathf.Sin(egim);
            for (int q = 0; q < 4; q++)
            {
                bool a = q == 1 || q == 2, g = q >= 2; Vector2 k = orta + (a ? sag : -sag) + (g ? ust : -ust);
                float X = k.x / 256 - .5f, Y = 1 - k.y / 247.8f - .3f; if (ters) X = -X; // 247.8: hücrenin görünen yüksekliği (.0605 / .0625)
                _p.Add(p); _k.Add(new Vector3(X * c - Y * e, .3f + X * e + Y * c, boy)); _u.Add(new Vector3(a ? uv.z : uv.x, g ? uv.w : uv.y, kat));
            }
            _i.Add(n); _i.Add(n + 1); _i.Add(n + 2); _i.Add(n); _i.Add(n + 2); _i.Add(n + 3);
        }

        /// <summary>Kesilen ağaç. Devrilirken gövdesi KirikYeri'nden ikiye kırılır; iki parça ayrı ayrı yatar ve zeminin üstünde yürür, toprağa batmaz.</summary>
        /// <param name="yon">Haritada devrildiği yön.</param>
        /// <param name="aci">Yatış: 0 ayakta, pi/2 yerde.</param>
        /// <param name="sars">Ayaktayken yana sallanma, boyun payı.</param>
        /// <param name="kirik">0-1: üst parça alttan ne kadar önde düşüyor.</param>
        /// <param name="ayrik">0-1: yerde parçaların arası ne kadar açıldı.</param>
        /// <param name="gorunur">1 dolu, 0 silinmiş. Yalnız HaritaDevrik gölgelendiricileri okur.</param>
        /// <param name="sag">Ekranın sağı, haritada.</param>
        /// <param name="ileri">Ekranın içi (kameradan uzağa), haritada.</param>
        public void EkleDevrik(float x, float y, float z, float boy, int hucre, int sutun, float pay, bool ters, Vector2 yon, float aci, float sars, float kirik, float ayrik, float gorunur, Vector2 sag, Vector2 ileri, System.Func<float, float, float> yukseklik)
        {
            const float Dik = .867f, Yer = .745f; // gölgelendiricide boyun ve yerdeki ilerinin ekrandaki payı
            const int A = 36, B = 6; float s = 1f / sutun, u = hucre % sutun * s, v = hucre / sutun * s;
            float don = ayrik * (ters ? .2f : -.2f), dc = Mathf.Cos(don), ds = Mathf.Sin(don);
            Vector2 dip = Vector2.zero; float dipH = 0;
            for (int ust = 0; ust < 2; ust++)
            {
                if (ust == 1)
                {
                    dip = yon * (KirikYeri * Mathf.Sin(aci)); dipH = KirikYeri * Mathf.Cos(aci); aci = Mathf.Min(Mathf.PI / 2, aci + kirik * .5f);
                    yon = new Vector2(yon.x * dc - yon.y * ds, yon.x * ds + yon.y * dc); dip += yon * (ayrik * .07f);
                }
                float yat = Mathf.Sin(aci), dik = Mathf.Cos(aci), yan = Vector2.Dot(yon, sag), uzak = Vector2.Dot(yon, ileri); int n = _p.Count;
                var eks = new Vector2(Dik * yan * yat, Dik * (dik + Yer * uzak * yat)); // parçanın ekrandaki uzanışı
                Vector2 en = eks.sqrMagnitude < 1e-4f ? new Vector2(1, 0) : new Vector2(eks.y, -eks.x).normalized;
                for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++)
                {
                    float a = i / (float)A, X = a - .5f, kir = KirikYeri + (i % 2 * 2 - 1) * (.012f + .014f * Mathf.Abs(Mathf.Sin(i * 2.7f))); // iki parça aynı kıymıklı çizgiden ayrılır
                    float g = ust == 0 ? kir * j / B : Mathf.Lerp(kir, 1, j / (float)B), G = ust == 0 ? g : g - KirikYeri;
                    Vector2 yer = (dip + yon * (yat * G)) * (Dik * boy) + ileri * (X * en.y * yat / Yer * boy); float wx = x + yer.x, wy = y + yer.y;
                    _p.Add(new Vector3(wx, Mathf.Lerp(z, yukseklik(wx, wy), Mathf.Clamp01(yat * 3)) + 1.1f * yat, -wy));
                    _k.Add(new Vector3(X * en.x + sars * g * g, dipH + dik * G + X * en.y * (1 - yat) / Dik, yat > 0 ? -boy : boy));
                    _u.Add(new Vector2(u + (ters ? 1 - a : a) * s, 1 - (v + (1 - g) * pay))); _s.Add(new Vector4(gorunur, g, x, y));
                }
                for (int j = 0; j < B; j++) for (int i = 0; i < A; i++)
                {
                    int k = n + j * (A + 1) + i; _i.Add(k); _i.Add(k + 1); _i.Add(k + A + 2); _i.Add(k); _i.Add(k + A + 2); _i.Add(k + A + 1);
                }
            }
        }
        /// <summary>Gövdenin kırıldığı yer, boyun payı.</summary>
        public const float KirikYeri = .36f;

        public void Yaz(bool sabit = false)
        {
            Ag.Clear();
            Ag.SetVertices(_p); Ag.SetUVs(0, _k); Ag.SetUVs(1, _u); if (_s.Count > 0) Ag.SetUVs(2, _s); Ag.SetTriangles(_i, 0, false);
            if (sabit) { Ag.RecalculateBounds(); Bounds b = Ag.bounds; b.Expand(90); Ag.bounds = b; }
            else Ag.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        }
    }

    /// <summary>Düz renkli şeritlerden kurulan izler ve efektler (kılıç izi, ok, büyü, halka, bulut).</summary>
    public sealed class IzAgi
    {
        public readonly Mesh Ag = new Mesh { hideFlags = HideFlags.DontSave };
        private readonly List<Vector3> _p = new List<Vector3>(); private readonly List<Color> _r = new List<Color>(); private readonly List<int> _i = new List<int>();
        public void Basla() { _p.Clear(); _r.Clear(); _i.Clear(); }
        public void Serit(IList<Vector3> a, IList<Vector3> b, Color r)
        {
            int n = _p.Count;
            for (int i = 0; i < a.Count; i++) { _p.Add(a[i]); _p.Add(b[i]); _r.Add(r); _r.Add(r); }
            for (int i = 0; i < a.Count - 1; i++) { int k = n + i * 2; _i.Add(k); _i.Add(k + 1); _i.Add(k + 2); _i.Add(k + 1); _i.Add(k + 3); _i.Add(k + 2); }
        }
        public void Dortgen(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color r)
        {
            int n = _p.Count; _p.Add(a); _p.Add(b); _p.Add(c); _p.Add(d); for (int i = 0; i < 4; i++) _r.Add(r);
            _i.Add(n); _i.Add(n + 1); _i.Add(n + 2); _i.Add(n); _i.Add(n + 2); _i.Add(n + 3);
        }
        public void Daire(Vector3 o, Vector3 sag, Vector3 ust, float r, Color renk, int n = 18)
        {
            int k = _p.Count; _p.Add(o); _r.Add(renk);
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; _p.Add(o + (sag * Mathf.Cos(a) + ust * Mathf.Sin(a)) * r); _r.Add(renk); }
            for (int i = 1; i <= n; i++) { _i.Add(k); _i.Add(k + i); _i.Add(k + i + 1); }
        }
        public void Bitir()
        {
            Ag.Clear(); Ag.SetVertices(_p); Ag.SetColors(_r); Ag.SetTriangles(_i, 0, false);
            Ag.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
        }
    }

    public sealed class HaritaCizim
    {
        private const int Parca = 48, ParcaN = HaritaVeri.N / Parca, Yari = 95;
        public readonly DizAgi Canli = new DizAgi(), Yaratik = new DizAgi(), YaratikYuru = new DizAgi(), Gomulu = new DizAgi(), Oyuncu = new DizAgi(), Elde = new DizAgi(), EldeBen = new DizAgi(), Leke = new DizAgi(), AgacCanli = new DizAgi(), AgacDevrik = new DizAgi(), Taret = new DizAgi();
        public readonly DizAgi[] Dizili; public readonly IzAgi Iz = new IzAgi(), Efekt = new IzAgi();
        /// <summary>Karakterlerin yetenek kareleri (karakter başına bir ağ) ve resimli efektler.</summary>
        public readonly DizAgi[] Yetenek; public readonly DizAgi Kopya = new DizAgi(); private readonly Material _matKopya; private readonly Texture2D[] _beceriDoku; public readonly EfektAgi Resimli = new EfektAgi(), ResimliEk = new EfektAgi(), Kollar = new EfektAgi(), Esyali = new EfektAgi(); private readonly Material[] _matYetenek;
        public readonly Material MatOyuncu; private readonly Material _golgeOyuncu, _matElde, _matEldeBen; private readonly Material[] _matDizili; private readonly Texture2D[] _klas;
        public readonly Texture2D KucukHarita, Simgeler, Yuzler, BeceriSimge, EsyaSimge, AgacGorsel, AgacZemin, Portreler, PortreEk, SimgeEk; private readonly Color[] _boya;
        private readonly Texture2D _zemin, _yuk, _kesif;
        private readonly Transform _kok;
        private readonly List<Object> _sil = new List<Object>();
        private readonly float[] _nesneler, _agaclar; private readonly DizAgi[] _nesneAg, _agacAg;
        private readonly bool[] _agacYok; private readonly List<int>[] _agacParca = new List<int>[ParcaN * ParcaN];

        public HaritaCizim(HaritaVeri v, Transform kok)
        {
            _kok = kok;
            Texture2D nesne = Doku("AtlasNesne"), agac = Doku("AtlasAgac"); int kn = v.KlasAni.Length;
            _klas = new Texture2D[kn]; for (int i = 0; i < kn; i++) _klas[i] = Doku(v.KlasAni[i].atlas);
            KucukHarita = Doku("KucukHarita"); Simgeler = Doku("Simgeler"); Yuzler = Doku("Yuzler"); BeceriSimge = Doku("BeceriSimge"); EsyaSimge = Doku("EsyaSimge"); AgacGorsel = Doku("AgacGorsel"); AgacZemin = Doku("AgacZemin"); Portreler = Doku("Portreler"); PortreEk = Doku("PortreEk"); SimgeEk = Doku("BeceriSimgeEk"); _boya = System.Array.ConvertAll(v.KlasAni, k => k.Boya.a > 0 ? k.Boya : Color.white);

            _zemin = new Texture2D(HaritaVeri.N, HaritaVeri.N, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point };
            _zemin.LoadRawTextureData(v.Zemin); _zemin.Apply(false, true);
            _yuk = new Texture2D(HaritaVeri.N, HaritaVeri.N, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point };
            _yuk.SetPixelData(v.Yuk, 0); _yuk.Apply(false, true);
            _kesif = new Texture2D(HaritaVeri.SisN, HaritaVeri.SisN, TextureFormat.R8, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _sil.Add(_zemin); _sil.Add(_yuk); _sil.Add(_kesif);
            Shader.SetGlobalTexture("_HMap", _zemin); Shader.SetGlobalTexture("_HYuk", _yuk); Shader.SetGlobalTexture("_HKesif", _kesif);

            Material mZemin = Malzeme("HaritaZemin", null), mNesne = Malzeme("HaritaNesne", nesne), mAgac = Malzeme("HaritaNesne", agac);
            Material gNesne = Malzeme("HaritaGolge", nesne), gAgac = Malzeme("HaritaGolge", agac);
            Material leke = Malzeme("HaritaGolge", nesne);
            leke.SetFloat("_Yumu", 1); leke.SetFloat("_Karsi", (float)CompareFunction.Always); leke.SetFloat("_Islem", (float)StencilOp.Keep);
            leke.renderQueue = 2010;
            MatOyuncu = Karakter(_klas[0]); _golgeOyuncu = Malzeme("HaritaGolge", _klas[0]);

            Nesne("Zemin", ZeminAgi(), mZemin);
            _nesneler = v.Nesneler; _nesneAg = Parcala(v.Nesneler, 8, .1202f, "Nesneler", mNesne, gNesne);
            _agaclar = v.Agaclar; _agacAg = Parcala(v.Agaclar, 4, .2402f, "Agaclar", mAgac, gAgac); _agacYok = new bool[v.Agaclar.Length / 6];
            for (int i = 0; i < _agacYok.Length; i++) (_agacParca[AgacParca(i)] ??= new List<int>()).Add(i);
            Nesne("AgacCanli", AgacCanli.Ag, mAgac, gAgac);
            Nesne("AgacDevrik", AgacDevrik.Ag, Malzeme("HaritaDevrik", agac), Malzeme("HaritaDevrikGolge", agac)); // karakterin önünde saydamlaşmaz, sonunda yavaşça silinir
            Nesne("Canli", Canli.Ag, mNesne, gNesne);
            Texture2D yaratik = Doku("AtlasYaratik"); Material mYaratik = Malzeme("HaritaNesne", yaratik); mYaratik.SetFloat("_Ton", 1);
            Nesne("Yaratiklar", Yaratik.Ag, mYaratik, Malzeme("HaritaGolge", yaratik));
            Texture2D yuru = Doku("AtlasYaratikYuru"); Material mYuru = Malzeme("HaritaNesne", yuru); mYuru.SetFloat("_Ton", 1);
            Nesne("YuruyenYaratiklar", YaratikYuru.Ag, mYuru, Malzeme("HaritaGolge", yuru));
            Nesne("GomuluYaratiklar", Gomulu.Ag, mYaratik); // toprağa batanın gölgesi düşmez
            Dizili = new DizAgi[kn]; _matDizili = new Material[kn];
            for (int i = 0; i < kn; i++)
            {
                Dizili[i] = new DizAgi(); _sil.Add(Dizili[i].Ag); _matDizili[i] = Karakter(_klas[i]); _matDizili[i].SetVector("_Boya", _boya[i]);
                Nesne("Dizili " + v.KlasAni[i].id, Dizili[i].Ag, _matDizili[i], Malzeme("HaritaGolge", _klas[i]));
            }
            Nesne("Oyuncu", Oyuncu.Ag, MatOyuncu, _golgeOyuncu);
            Texture2D esya = Doku("AtlasEsya"); _matElde = Karakter(esya); _matEldeBen = Karakter(esya); _matElde.renderQueue = _matEldeBen.renderQueue = 2026; // ellerdeki silahlar; seninki gizlenince seninle saydamlaşır
            Nesne("Eldeki silahlar", Elde.Ag, _matElde, Malzeme("HaritaGolge", esya)); Nesne("Eldeki silahin", EldeBen.Ag, _matEldeBen, Malzeme("HaritaGolge", esya));
            Yetenek = new DizAgi[kn]; _matYetenek = new Material[kn]; _beceriDoku = new Texture2D[kn];
            for (int i = 0; i < kn; i++)
            {
                Texture2D t = Doku(v.KlasAni[i].atlas.Replace("Atlas", "AtlasBeceri"));
                _beceriDoku[i] = t; Yetenek[i] = new DizAgi(); _sil.Add(Yetenek[i].Ag); _matYetenek[i] = Karakter(t); _matYetenek[i].SetVector("_Boya", _boya[i]);
                Nesne("Yetenek " + v.KlasAni[i].id, Yetenek[i].Ag, _matYetenek[i], Malzeme("HaritaGolge", t));
            }
            _matKopya = Karakter(_beceriDoku[0]); _matKopya.SetFloat("_Kop", 1); _matKopya.SetFloat("_GizU", .45f); _sil.Add(Kopya.Ag); Nesne("Golge kopyalar", Kopya.Ag, _matKopya);
            Texture2D taret = Doku("AtlasTaret"); Nesne("Taretler", Taret.Ag, Karakter(taret), Malzeme("HaritaGolge", taret));
            Nesne("TemasGolgesi", Leke.Ag, leke);
            Material mIz = Malzeme("HaritaIz", null), mEfekt = Malzeme("HaritaIz", null);
            mEfekt.SetFloat("_ZT", (float)CompareFunction.LessEqual); mEfekt.renderQueue = 2030; // efektler ağaçların arkasında kalabilir
            Nesne("Iz", Iz.Ag, mIz); Nesne("Efekt", Efekt.Ag, mEfekt);
            Material mResim = Malzeme("HaritaEfekt", Doku("AtlasEfekt")); mResim.renderQueue = 2031; Nesne("ResimliEfekt", Resimli.Ag, mResim); _sil.Add(Resimli.Ag);
            Material mEk = Malzeme("HaritaEfekt", Doku("AtlasEfektEk")), mKol = Malzeme("HaritaEfekt", Doku("AtlasKol")); mEk.renderQueue = 2032; mKol.renderQueue = 2033; // kol, yerdeki yarığın ve girdabın üstünde kalır
            Nesne("ResimliEfektEk", ResimliEk.Ag, mEk); Nesne("Kollar", Kollar.Ag, mKol); _sil.Add(ResimliEk.Ag); _sil.Add(Kollar.Ag);
            Material mEsya = Malzeme("HaritaEfekt", esya); mEsya.renderQueue = 2031; Nesne("Esyalar", Esyali.Ag, mEsya); _sil.Add(Esyali.Ag); // uçan, yere düşen, dikilen silahlar
            foreach (DizAgi a in new[] { Canli, Yaratik, YaratikYuru, Gomulu, Oyuncu, Elde, EldeBen, Leke, AgacCanli, AgacDevrik, Taret }) _sil.Add(a.Ag);
            _sil.Add(Iz.Ag); _sil.Add(Efekt.Ag);
        }

        private Material Karakter(Texture2D t) { Material m = Malzeme("HaritaNesne", t); m.SetFloat("_Krk", 1); m.renderQueue = 2025; return m; }
        private static Texture2D Doku(string ad)
        {
            var t = Resources.Load<Texture2D>("Harita/" + ad);
            if (!t) Debug.LogError("Harita dokusu bulunamadı: " + ad);
            return t;
        }

        private Material Malzeme(string ad, Texture t)
        {
            var g = Resources.Load<Shader>("Harita/" + ad);
            if (!g || !g.isSupported) Debug.LogError("Harita gölgelendiricisi çalışmıyor: " + ad);
            var m = new Material(g) { name = ad, hideFlags = HideFlags.DontSave };
            if (t) m.SetTexture("_Atlas", t);
            _sil.Add(m);
            return m;
        }

        private GameObject Nesne(string ad, Mesh ag, params Material[] m)
        {
            var g = new GameObject(ad) { hideFlags = HideFlags.DontSave };
            g.transform.SetParent(_kok, false);
            g.AddComponent<MeshFilter>().sharedMesh = ag;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = m; // aynı ağ iki malzemeyle: çizim ve yere düşen gölgesi
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return g;
        }

        private Mesh ZeminAgi()
        {
            const int G = Yari * 2 + 1;
            var p = new Vector3[G * G]; var t = new int[(G - 1) * (G - 1) * 6]; int n = 0;
            for (int y = 0; y < G; y++) for (int x = 0; x < G; x++) p[y * G + x] = new Vector3(x - Yari, 0, y - Yari);
            for (int y = 0; y < G - 1; y++)
                for (int x = 0; x < G - 1; x++)
                {
                    int k = y * G + x;
                    t[n++] = k; t[n++] = k + 1; t[n++] = k + G; t[n++] = k + 1; t[n++] = k + G + 1; t[n++] = k + G;
                }
            var m = new Mesh { vertices = p, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f), hideFlags = HideFlags.DontSave };
            _sil.Add(m);
            return m;
        }

        private DizAgi[] Parcala(float[] d, int sutun, float pay, string ad, params Material[] m)
        {
            var ag = new DizAgi[ParcaN * ParcaN];
            for (int i = 0; i < d.Length; i += 6)
            {
                int k = ParcaNo(d[i + 1]) * ParcaN + ParcaNo(d[i]);
                (ag[k] ??= new DizAgi()).Ekle(d[i], d[i + 1], d[i + 2], d[i + 3], (int)d[i + 4], sutun, pay, d[i + 5] > .5f);
            }
            foreach (DizAgi a in ag)
            {
                if (a == null) continue;
                a.Yaz(true); _sil.Add(a.Ag); Nesne(ad, a.Ag, m);
            }
            return ag;
        }

        private static int ParcaNo(float v) => Mathf.Clamp((int)(v / Parca), 0, ParcaN - 1);

        private int AgacParca(int i) => ParcaNo(_agaclar[i * 6 + 1]) * ParcaN + ParcaNo(_agaclar[i * 6]);

        /// <summary>Kesilen ya da vuruşla sallanan ağaç durağan ağdan çıkar; onu AgacCanli çizer. Yalnız ağacın 48 birimlik parçası yeniden kurulur.</summary>
        public void AgacGizle(int agac, bool gizle)
        {
            if (_agacYok[agac] == gizle) return;
            _agacYok[agac] = gizle; int k = AgacParca(agac); DizAgi g = _agacAg[k]; float[] d = _agaclar; g.Temizle();
            foreach (int n in _agacParca[k]) { int i = n * 6; if (!_agacYok[n]) g.Ekle(d[i], d[i + 1], d[i + 2], d[i + 3], (int)d[i + 4], 4, .2402f, d[i + 5] > .5f); }
            g.Yaz(true);
        }

        /// <summary>Bu dikdörtgene değen parçaları yeniden kurar; dibi dolu yerde olan ot, saz, çiçek çizilmez.</summary>
        public void SusGizle(float x0, float y0, float x1, float y1, System.Func<float, float, bool> dolu)
        {
            float[] d = _nesneler; int a0 = ParcaNo(x0), a1 = ParcaNo(x1), b0 = ParcaNo(y0), b1 = ParcaNo(y1);
            for (int b = b0; b <= b1; b++) for (int a = a0; a <= a1; a++) _nesneAg[b * ParcaN + a]?.Temizle();
            for (int i = 0; i < d.Length; i += 6)
            {
                float x = d[i], y = d[i + 1]; int a = ParcaNo(x), b = ParcaNo(y); if (a < a0 || a > a1 || b < b0 || b > b1) continue;
                if (x < x0 || x > x1 || y < y0 || y > y1 || !dolu(x, y))
                    _nesneAg[b * ParcaN + a].Ekle(x, y, d[i + 2], d[i + 3], (int)d[i + 4], 8, .1202f, d[i + 5] > .5f);
            }
            for (int b = b0; b <= b1; b++) for (int a = a0; a <= a1; a++) _nesneAg[b * ParcaN + a]?.Yaz(true);
        }

        public void KesifYaz(byte[] f) { _kesif.LoadRawTextureData(f); _kesif.Apply(false); }
        private int _gorunus = -1;
        /// <summary>Oyuncunun bedeni; dönüşünce değişir.</summary>
        public void KlasSec(int i) { if (i == _gorunus) return; _gorunus = i; MatOyuncu.SetTexture("_Atlas", _klas[i]); _golgeOyuncu.SetTexture("_Atlas", _klas[i]); MatOyuncu.SetVector("_Boya", _boya[i]); }
        public void KenarIsigi(bool a) { foreach (Material m in new[] { MatOyuncu, _matElde, _matEldeBen }) m.SetFloat("_RimU", a ? 1 : 0); foreach (Material m in _matDizili) m.SetFloat("_RimU", a ? 1 : 0); foreach (Material m in _matYetenek) m.SetFloat("_RimU", a ? 1 : 0); }
        /// <summary>Gölge kopyalar hangi karakterin yetenek çizimlerinden çıksın.</summary>
        public void KopyaSec(int klas) => _matKopya.SetTexture("_Atlas", _beceriDoku[klas]);
        public Texture2D HeroAtlas(int index) => _klas[index];

        public void Gizlilik(int klas, float g) { MatOyuncu.SetFloat("_GizU", g); _matEldeBen.SetFloat("_GizU", g); for (int i = 0; i < _matYetenek.Length; i++) _matYetenek[i].SetFloat("_GizU", i == klas ? g : 0); }

        public void Sil() { foreach (Object o in _sil) if (o) Object.Destroy(o); }
    }
}
