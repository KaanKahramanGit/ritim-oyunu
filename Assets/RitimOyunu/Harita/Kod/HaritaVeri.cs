using System;
using System.Collections.Generic;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    [Serializable] public sealed class Yer { public string t, ad; public float x, y, r; public int no, sev, zor; [NonSerialized] public bool kesif, acildi, gAcik; [NonSerialized] public int gSev; }
    [Serializable] public sealed class KaynakParca { public float a, b, s; public bool f; }
    /// <summary>ver: bir parçanın verdiği miktar; 0 ise 1. Odun yığınlarının azı da var, bolu da (Tools/Harita/orman.py).</summary>
    [Serializable] public sealed class Kaynak { public string t; public float x, y, r; public int mik, max, ver; public KaynakParca[] yer; [NonSerialized] public bool kesif; [NonSerialized] public int gMik = -1, Ilk; [NonSerialized] public int tur; [NonSerialized] public RitimOyunu.Game.Koy.Sim.GoldDeposit Yatak; }
    /// <summary>Yaratığın haritadaki yüzü: tur türün sırası, b çizim hücresinin eni, (gx, gy) ekranda gösterilen yer, f sola mı bakıyor. Davranışı C'dedir.</summary>
    [Serializable] public sealed class Yaratik
    {
        public float hx, hy, x, y, b, t, a; public bool f; public int tur;
        [NonSerialized] public float gx, gy, hz, adim, Yazilan, YaziAn, SonGelen; [NonSerialized] public bool Vuruldu; [NonSerialized] public YaratikTuru Tur; [NonSerialized] public Creature C; [NonSerialized] public string Ad; // yalnız boss'ların kendi adı var
        public float Govde => b * Tur.govde;
        public float Tepe => b * 1.3f * Tur.yuk;
        /// <summary>Gömülü ya da ölü değil: vurulur ve yolu kapatır.</summary>
        public bool Var => C.IsSolid;
        public void Yerles() { x = gx = C.X; y = gy = C.Y; }
    }
    /// <summary>yuk: çizimin hücreyi doldurma payı; govde ve golge: yarıçap ve yer gölgesi, boyun payı olarak; dal: rüzgârda sallanır;
    /// yuru: yürüyüşün ilk karesi, yuruBoy: yürüyüş hücresinin duruşunkine oranı, adim: 8 karede aldığı yol (boyun payı).</summary>
    [Serializable] public sealed class YaratikTuru { public string id, ad, aile, rol; public int hucre, yuru; public float boy, yuk, govde, golge, yuruBoy, adim; public bool dal; }
    [Serializable] public sealed class Nokta { public float x, y, r; }
    [Serializable] public sealed class KaynakTuru { public string id, ad, renk; public int dolu, bos; public float boy; }
    [Serializable] public sealed class Adli { public string id, ad, rol; public float x, y; public int no; }
    [Serializable] public sealed class Hareket { public string ad; public int n, ms; public int[] yan, on, arka; public int[] Yon(int y) => y == 0 ? yan : y == 1 ? on : arka; }
    [Serializable] public sealed class KlasVeri
    {
        public string id, atlas, saldiri; public Hareket[] ani; [NonSerialized] public Color Boya = Color.white;
        /// <summary>Dokudaki satır sayısı; 0: sütun kadar.</summary>
        public int satir;
        public ElVerisi el;
        /// <summary>Kareleri silahsız çizildi, silah eline ayrıca takılır.</summary>
        public bool ElVar => el != null && el.x != null && el.x.Length > 0;
    }
    /// <summary>Her hücre için elin yeri. x, y: elin merkezi (hücrenin pikseli, 256). aci: silahın ucu, yukarıdan saat yönüne derece.
    /// kat: 1 silah gövdenin önünde, -1 arkasında. oran: kısalma. no, px, py: silahın önünde kalan yumruk parçası ve yeri, yoksa -1.
    /// yama: ilk yumruk parçası. kendi: karakterin kendi silahı, aynı dokudadır.</summary>
    [Serializable] public sealed class ElVerisi { public int yama; public KendiSilah kendi; public float[] x, y, oran; public int[] aci, kat, no, px, py; }
    [Serializable] public sealed class KendiSilah { public int hucre; public float boy, tutx, tuty; }

    /// <summary>
    /// Harita verisi: Tools/Harita/uret.py üretir. Eksen (x, y) metre, y aşağı (güney) artar;
    /// Unity'de (x, yükseklik, -y) olur.
    /// </summary>
    public sealed class HaritaVeri
    {
        public const int N = 2400, Hucre = N / 8;
        /// <summary>Savaş sisinin karesi: SisKare birim. Doku SisN x SisN.</summary>
        public const int SisKare = 2, SisN = N / SisKare;
        [Serializable] private sealed class Dosya
        {
            public Yer[] poi; public Kaynak[] dugum; public Yaratik[] mob; public Nokta[] sakla, isik;
            public KaynakTuru[] kay; public Adli[] bolge, tur, klas, sp;
        }
        [Serializable] private sealed class KlasDosya { public KlasVeri[] klaslar; }
        [Serializable] private sealed class YaratikDosya { public YaratikTuru[] turler; }

        public Yer[] Yerler; public Kaynak[] Kaynaklar; public Yaratik[] Yaratiklar; public YaratikTuru[] YaratikTurleri; public Nokta[] Calilar, Isiklar;
        public KaynakTuru[] Turler; public Adli[] Bolgeler, YerTurleri, Klaslar; public Yer[] Bazlar;
        public readonly Dictionary<string, int> Cizim = new Dictionary<string, int>();
        /// <summary>Her karakterin hareketleri: Ani[karakter][hareket adı].</summary>
        public Dictionary<string, Hareket>[] Ani; public KlasVeri[] KlasAni;
        public float[] Yuk, Nesneler, Agaclar;
        public byte[] Zemin;
        /// <summary>Haritaya sonradan konan binalar: (x, y, pay) dolu mu? Yoksa null.</summary>
        public Func<float, float, float, bool> Dolu;
        private byte[] _kural;
        private Vector4[] _engel;
        private readonly List<int>[] _engelHucre = new List<int>[Hucre * Hucre];

        /// <summary>Oyundan kalkan kaynaklar (31 Aralık 2026). Harita dosyasında duruyorlar, yüklenirken atlanırlar.</summary>
        private static readonly HashSet<string> Kalkan = new HashSet<string> { "lif", "kil", "sifali" };

        public static HaritaVeri Yukle()
        {
            var v = new HaritaVeri();
            var d = JsonUtility.FromJson<Dosya>(Resources.Load<TextAsset>("Harita/HaritaVeri").text);
            v.Yerler = d.poi; v.Kaynaklar = Array.FindAll(d.dugum, k => !Kalkan.Contains(k.t)); v.Yaratiklar = d.mob; v.Calilar = d.sakla; v.Isiklar = d.isik;
            v.YaratikTurleri = JsonUtility.FromJson<YaratikDosya>(Resources.Load<TextAsset>("Harita/YaratikVeri").text).turler;
            foreach (Yaratik m in v.Yaratiklar) m.Tur = v.YaratikTurleri[m.tur];
            v.Turler = new List<KaynakTuru>(d.kay) { // haritada düğümü yok: oltayla ve yaratıktan gelir (HaritaGanimet.cs)
                new KaynakTuru { id = "balik", ad = "Balık" }, new KaynakTuru { id = "boynuz", ad = "Boynuz" }, new KaynakTuru { id = "yanki", ad = "Yankı tozu" }, new KaynakTuru { id = "kor", ad = "Kor taşı" } }.ToArray();
            v.Bolgeler = d.bolge; v.YerTurleri = d.tur; v.Klaslar = d.klas;
            v.Bazlar = Array.FindAll(d.poi, p => p.t == "baz");
            foreach (Adli s in d.sp) v.Cizim[s.ad] = s.no;
            v.KlasAni = JsonUtility.FromJson<KlasDosya>(Resources.Load<TextAsset>("Harita/KlasVeri").text).klaslar; TemsiliKlaslar(v);
            v.Ani = Array.ConvertAll(v.KlasAni, k => { var s = new Dictionary<string, Hareket>(); foreach (Hareket h in k.ani) s[h.ad] = h; return s; });
            foreach (Kaynak k in v.Kaynaklar) { k.gMik = -1; k.tur = Array.FindIndex(v.Turler, t => t.id == k.t); }
            v.Yuk = Sayi("yukseklik"); v.Nesneler = Sayi("nesneler"); v.Agaclar = Sayi("agaclar");
            v.Zemin = Resources.Load<TextAsset>("Harita/zemin").bytes;
            v._kural = Resources.Load<TextAsset>("Harita/kurallar").bytes;
            float[] e = Sayi("engeller");
            v._engel = new Vector4[e.Length / 4];
            for (int i = 0; i < v._engelHucre.Length; i++) v._engelHucre[i] = new List<int>();
            for (int i = 0; i < v._engel.Length; i++)
            {
                Vector4 q = v._engel[i] = new Vector4(e[i * 4], e[i * 4 + 1], e[i * 4 + 2], e[i * 4 + 3]);
                float a = q.z + 1.5f;
                for (int y = Mathf.Max(0, Mathf.FloorToInt((q.y - a) / 8)); y <= Mathf.Min(Hucre - 1, Mathf.FloorToInt((q.y + a) / 8)); y++)
                    for (int x = Mathf.Max(0, Mathf.FloorToInt((q.x - a) / 8)); x <= Mathf.Min(Hucre - 1, Mathf.FloorToInt((q.x + a) / 8)); x++)
                        v._engelHucre[y * Hucre + x].Add(i);
            }
            return v;
        }

        /// <summary>
        /// Kendi çizimi hazır olmayan karakter: Koruyucu'nun çizimini boyayarak kullanır. Çizimi gelince adı HaritaVeri'ye, kareleri
        /// KlasVeri'ye yazılır ve buradan silinir. Sıra HaritaYeniKlas.cs'dekiyle aynıdır: seçilenlerin sonu, dönüşmüş bedenlerin önü.
        /// </summary>
        private static void TemsiliKlaslar(HaritaVeri v)
        {
            v.Klaslar = new List<Adli>(v.Klaslar) { new Adli { id = "olum-sovalyesi", ad = "Ölüm Şövalyesi", rol = "Zırhlı iskelet" } }.ToArray();
            var ani = new List<KlasVeri>(v.KlasAni); KlasVeri k = ani[1];
            ani.Insert(v.Klaslar.Length - 1, new KlasVeri { id = "olum-sovalyesi", atlas = k.atlas, saldiri = k.saldiri, ani = k.ani, satir = k.satir, el = k.el, Boya = new Color(.72f, .92f, .98f) });
            v.KlasAni = ani.ToArray();
        }

        private static float[] Sayi(string ad)
        {
            byte[] b = Resources.Load<TextAsset>("Harita/" + ad).bytes;
            var f = new float[b.Length / 4];
            Buffer.BlockCopy(b, 0, f, 0, b.Length);
            return f;
        }

        private static int H(float x, float y) => Mathf.Clamp(Mathf.FloorToInt(y), 0, N - 1) * N + Mathf.Clamp(Mathf.FloorToInt(x), 0, N - 1);
        public int Bolge(float x, float y) => _kural[H(x, y) * 3 + 2];
        private int Dag(float x, float y) => _kural[H(x, y) * 3 + 1]; // 4 = 1 birim

        public float Yukseklik(float x, float y)
        {
            float a = Mathf.Clamp(x - .5f, 0, N - 2), b = Mathf.Clamp(y - .5f, 0, N - 2);
            int i = Mathf.Min((int)a, N - 2), j = Mathf.Min((int)b, N - 2), k = j * N + i;
            float f = a - i, g = b - j;
            return (Yuk[k] * (1 - f) + Yuk[k + 1] * f) * (1 - g) + (Yuk[k + N] * (1 - f) + Yuk[k + N + 1] * f) * g;
        }

        public bool ZeminUygun(float x, float y) => _kural[H(x, y) * 3] > 0 && Dag(x, y) < 10;
        /// <summary>Su: yürünmez ama dağ da değildir.</summary>
        public bool Su(float x, float y) => _kural[H(x, y) * 3] == 0;
        public List<int> Engeller(float x, float y) => _engelHucre[Mathf.Clamp(Mathf.FloorToInt(y / 8), 0, Hucre - 1) * Hucre + Mathf.Clamp(Mathf.FloorToInt(x / 8), 0, Hucre - 1)];
        public Vector4 Engel(int i) => _engel[i];
        public int EngelSayisi => _engel.Length;
        /// <summary>Engel bir daha yolu ve görüşü kapatmaz (kesilen ağaç).</summary>
        public void EngelSil(int i)
        {
            Vector4 q = _engel[i]; float a = q.z + 1.5f;
            for (float y = q.y - a - 8; y <= q.y + a + 8; y += 8) for (float x = q.x - a - 8; x <= q.x + a + 8; x += 8) Engeller(x, y).Remove(i);
        }

        /// <summary>Kesilen ağaç yerine döndü; EngelSil'in tersi.</summary>
        public void EngelEkle(int i)
        {
            Vector4 q = _engel[i]; float a = q.z + 1.5f; int Hc(float d) => Mathf.Clamp(Mathf.FloorToInt(d / 8), 0, Hucre - 1);
            for (int y = Hc(q.y - a); y <= Hc(q.y + a); y++) for (int x = Hc(q.x - a); x <= Hc(q.x + a); x++) { List<int> g = _engelHucre[y * Hucre + x]; if (!g.Contains(i)) g.Add(i); }
        }

        public bool Gecer(float x, float y, float pay = .5f)
        {
            if (!ZeminUygun(x, y) || Dolu != null && Dolu(x, y, pay)) return false;
            foreach (int i in Engeller(x, y))
            {
                Vector4 e = _engel[i]; float a = x - e.x, b = y - e.y, r = e.z + pay;
                if (a * a + b * b < r * r) return false;
            }
            return true;
        }

        /// <summary>İki nokta arasında görüşü kesen gövde, kaya, çadır ya da yamaç var mı?</summary>
        public bool OnuKapali(float x, float y, float X, float Y)
        {
            int n = Mathf.CeilToInt(Mathf.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y)) / .7f);
            for (int i = 2; i < n - 1; i++)
            {
                float a = x + (X - x) * i / n, b = y + (Y - y) * i / n;
                foreach (int k in Engeller(a, b))
                {
                    Vector4 e = _engel[k];
                    if (e.w > .5f && (a - e.x) * (a - e.x) + (b - e.y) * (b - e.y) < e.z * e.z) return true;
                }
                if (Dag(a, b) > 12) return true;
            }
            return false;
        }
    }
}
