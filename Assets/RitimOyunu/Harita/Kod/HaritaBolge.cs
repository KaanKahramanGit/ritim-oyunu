using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Element bölgeleri: buz, yıldırım, ateş, karanlık ve karışımları. Bölgenin yapılarını haritaya koyar, ışığını, görüşünü ve
    /// havasını (kar, yağmur, şimşek, kor, ateş böceği) verir. Yalnız görüntüdür: hasar, direnç ve yavaşlatma içermez.
    /// Yapıların yeri YapiVeri.json'dadır, çarpışmaları engeller.bytes içindedir; ikisini de Tools/Harita/uret.py üretir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum Element { Yesil, Buz, Yildirim, Ates, Karanlik, BuzYildirim, YildirimAtes, AtesKaranlik, KaranlikBuz, DonmusYanardag, FirtinaCukuru }
        [Serializable] private sealed class Yapi { public string ad; public int hucre, el; public float x, y, boy, en; public bool ters, buyuk; }
        [Serializable] private sealed class YapiDosya { public Yapi[] yapilar; public int[] elementler; }
        private struct Simsek { public float X, Y, Bas, Vur; public int Tohum; }

        // Her elementin dört ana elementten payı: buz, yıldırım, ateş, karanlık
        private static readonly Vector4[] ElementPay =
        {
            Vector4.zero, new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(0, 0, 1, 0), new Vector4(0, 0, 0, 1),
            new Vector4(.7f, .8f, 0, 0), new Vector4(0, .7f, .8f, 0), new Vector4(0, 0, .6f, .7f), new Vector4(.7f, 0, 0, .7f), new Vector4(.75f, 0, .4f, 0), new Vector4(0, .9f, 0, .9f)
        };
        private static readonly string[] ElementYazi =
        {
            "Yeşil topraklar", "Buz bölgesi", "Yıldırım bölgesi", "Ateş bölgesi", "Karanlık bölge", "Buz ve yıldırım", "Yıldırım ve ateş",
            "Ateş ve karanlık", "Karanlık ve buz", "Özel yer: buz ve ateş", "Özel yer: karanlık ve yıldırım"
        };
        /// <summary>Yapının dibi hangi toprağa benzesin: 0 yeşil, 1 buz, 2 yıldırım, 3 ateş, 4 karanlık.</summary>
        private static readonly int[] ElementToprak = { 0, 1, 2, 3, 4, 1, 3, 3, 1, 1, 4 };

        private int[] _elementler; private int _element = -1; private Vector4 _pay;
        private readonly List<Simsek> _simsek = new List<Simsek>(); private float _sonrakiSimsek, _parlama;
        private IzAgi _hava;
        private float _kurBas, _kurSure;
        /// <summary>Denemede okunur: açılışın sürdüğü saniye.</summary>
        public float KurulumSuresi => _kurSure;

        [Serializable] private sealed class DipOlcu { public float[] nesne, agac, yapi, bolge, bolgeOn; }

        private void BolgeKur()
        {
            var d = JsonUtility.FromJson<YapiDosya>(Resources.Load<TextAsset>("Harita/YapiVeri").text); _elementler = d.elementler;
            _bolgeNesne = KampSusle(BolgeNesneOku()); if (SavasVar) d.yapilar = Array.FindAll(d.yapilar, y => SusKalir(y.x, y.y));
            YapilariKur(d.yapilar); BolgeNesneKur(); KampNesneKur(); DipleriKur(d.yapilar);
            _hava = new IzAgi(); Material m = SergiMalzeme("HaritaIz", null); m.SetFloat("_ZT", (float)UnityEngine.Rendering.CompareFunction.LessEqual); m.renderQueue = 2031;
            SergiNesne("Hava", _hava.Ag, m);
            var ek = gameObject.AddComponent<HaritaBolgeEk>(); ek.hideFlags = HideFlags.DontSave; ek.Son = HavaDiz;
            StartCoroutine(BolgeAksin()); _kurSure = Time.realtimeSinceStartup - _kurBas;
        }

        // ------------------------------------------------------------------ test: ışınlanma
        /// <summary>İstenen noktanın yakınında durulabilecek yere koyar. Orası denizse ya da dağsa söyler, yerinden oynatmaz.</summary>
        private void Isinlan(float x, float y)
        {
            if (!YerBul(Mathf.Clamp(x, 3, N - 3), Mathf.Clamp(y, 3, N - 3), out float X, out float Y)) { Mesaj("Orada durulacak yer yok (deniz, lav ya da dağ)"); return; }
            _x = X; _y = Y; _h = _v.Yukseklik(X, Y); _harita = false; GorGuncelle();
            _pay = ElementPay[_element = _elementler[_v.Bolge(X, Y)]]; Mesaj(ElementYazi[_element], 3); // yeni yerin ışığı ve havası hemen gelsin
        }

        /// <summary>Büyük haritanın iki yanında: bölgeler ve bosslar.</summary>
        private void IsinlanmaListesi(Rect r)
        {
            if (r.x < 200) return; float w = Mathf.Min(230, r.x - 40), y = 44, x = r.x - w - 16;
            Yazi(new Rect(x, 14, w, 24), "Bölgeye ışınlan", 17, Altin, TextAnchor.UpperCenter, true);
            for (int e = 0; e < ElementYazi.Length; e++)
            {
                if (Dugme(new Rect(x, y, w, 36), ElementYazi[e], e == _element, 13)) { Adli b = _v.Bolgeler[Array.IndexOf(_elementler, e)]; Isinlan(b.x, b.y); return; }
                y += 41;
            }
            y = 44; x = r.xMax + 16; Yazi(new Rect(x, 14, w, 24), "Bossa ışınlan", 17, Altin, TextAnchor.UpperCenter, true);
            foreach (Yer p in _v.Yerler)
            {
                if (p.t != "boss") continue;
                if (Dugme(new Rect(x, y, w, 36), p.ad, false, 13)) { Isinlan(p.x, p.y + p.r + 5); return; }
                y += 41;
            }
            y += 14; if (Dugme(new Rect(x, y, w, 36), "Base’ime dön", false, 13)) { _harita = false; BaseGit(); return; }
            y += 41; if (SavasVar && Dugme(new Rect(x, y, w, 36), "Kampa ışınlan", false, 13)) { _harita = false; KampGit(); }
        }

        // ------------------------------------------------------------------ yapılar
        private void YapilariKur(Yapi[] yapilar)
        {
            const float P = 96; Texture2D d = Resources.Load<Texture2D>("Harita/AtlasYapi"), n = Resources.Load<Texture2D>("Harita/AtlasNesne");
            var buyuk = new Dictionary<(int, int, int), DizAgi>(); var kucuk = new Dictionary<(int, int), DizAgi>(); var dip = new Dictionary<(int, int), DizAgi>(); var taban = new Dictionary<(int, int), TabanAgi>();
            T Al<K, T>(Dictionary<K, T> s, K k) where T : new() { if (!s.TryGetValue(k, out T v)) s[k] = v = new T(); return v; }
            var zar = new System.Random(5);
            foreach (Yapi y in yapilar)
            {
                int a = (int)(y.x / P), b = (int)(y.y / P), t = ElementToprak[y.el];
                if (!y.buyuk) { Al(kucuk, (a, b)).Ekle(y.x, y.y, Mathf.Min(_v.Yukseklik(y.x, y.y), Mathf.Min(_v.Yukseklik(y.x - y.en * .35f, y.y), _v.Yukseklik(y.x + y.en * .35f, y.y))), y.ad == "mese" || y.ad == "cam" || y.ad == "cali" ? y.boy : -y.boy, y.hucre, 8, .1202f, y.ters); continue; }
                float z = _v.Yukseklik(y.x, y.y); for (float q = -.4f; q <= .4f; q += .2f) z = Mathf.Min(z, _v.Yukseklik(y.x + y.en * q, y.y)); // hiçbir ucu havada kalmasın
                Al(buyuk, (a, b, t)).Ekle(y.x, y.y, z, -y.boy, y.hucre, 8, .1202f, y.ters);
                var bina = new Bina { X = y.x, Y = y.y, en = y.en * .9f, boy = y.boy };
                Al(taban, (a, b)).Ekle(bina, t == 2 || t == 3 ? .7f : .35f, t);
                DizAgi g = Al(dip, (a, b));
                if (t == 0 || t == 4) { DibiniDonat(g, bina, zar); continue; }
                for (float u = -.52f; u <= .52f; u += .05f + (float)zar.NextDouble() * .1f)
                {
                    if (Mathf.Abs(u) < .14f) continue;
                    float X = y.x + u * y.en, Y = y.y + .2f + (float)zar.NextDouble() * 1.4f; g.Ekle(X, Y, _v.Yukseklik(X, Y), -(.8f + (float)zar.NextDouble() * 1.3f), _v.Cizim["kaya"], 8, .1202f, zar.Next(2) == 0);
                }
            }
            Material golge = SergiMalzeme("HaritaBinaGolge", d), mKucuk = SergiMalzeme("HaritaNesne", d), gKucuk = SergiMalzeme("HaritaGolge", d), mDip = SergiMalzeme("HaritaNesne", n), mTaban = SergiMalzeme("HaritaTaban", null);
            var mBuyuk = new Material[5]; for (int i = 0; i < 5; i++) { mBuyuk[i] = SergiMalzeme("HaritaBina", d); mBuyuk[i].SetFloat("_El", i); }
            foreach (var s in buyuk) { s.Value.Yaz(true); SergiNesne("Yapilar", s.Value.Ag, mBuyuk[s.Key.Item3], golge); }
            foreach (var s in kucuk) { s.Value.Yaz(true); SergiNesne("KucukYapilar", s.Value.Ag, mKucuk, gKucuk); }
            foreach (var s in dip) { s.Value.Yaz(true); SergiNesne("YapiDip", s.Value.Ag, mDip); }
            foreach (var s in taban)
            {
                Mesh m = s.Value.Yaz(); m.bounds = new Bounds(Dunya((s.Key.Item1 + .5f) * P, (s.Key.Item2 + .5f) * P, 8), new Vector3(P + 90, 80, P + 90)); SergiNesne("YapiTaban", m, mTaban);
            }
        }

        // ------------------------------------------------------------------ bölgeye özel nesneler: zindan kapıları, kamplar, süsler
        private float[] _bolgeNesne;

        private static float[] BolgeNesneOku()
        {
            byte[] b = Resources.Load<TextAsset>("Harita/BolgeNesne").bytes; var f = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, f, 0, b.Length); return f;
        }

        /// <summary>
        /// Hücre numarası 64'e bölününce hangi AtlasBolge dosyası olduğu çıkar; çizimler Tools/Harita/isle.py'den gelir. Konum gövdenin
        /// ortasıdır. Çizimin altındaki yuvarlak toprak eteği bunun önüne taşar (bolgeOn payı) ve rengini oyunda zeminden alır (_Zem).
        /// </summary>
        private void BolgeNesneKur()
        {
            const float P = 96, V = .1202f; float[] d = _bolgeNesne, on = JsonUtility.FromJson<DipOlcu>(Resources.Load<TextAsset>("Harita/DipVeri").text).bolgeOn; int say = 1;
            var s = new Dictionary<int, (List<Vector3> p, List<Vector3> k, List<Vector3> u, List<int> i)>();
            for (int i = 0; i < d.Length; i += 6)
            {
                int c = (int)d[i + 4], a = c / 64, k = a * 1000000 + (int)(d[i + 1] / P) * 1000 + (int)(d[i] / P), h = c % 64; say = Mathf.Max(say, a + 1);
                if (!s.TryGetValue(k, out var g)) s[k] = g = (new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<int>());
                int n = g.p.Count; bool ters = d[i + 5] > .5f; float o = on[c] * Mathf.Abs(d[i + 3]);
                for (int q = 0; q < 4; q++)
                {
                    float X = q == 1 || q == 2 ? 1 : 0, Y = q >= 2 ? 1 : 0; g.p.Add(new Vector3(d[i], d[i + 2], -d[i + 1])); g.k.Add(new Vector3(X - .5f, Y, d[i + 3]));
                    g.u.Add(new Vector3((h % 8 + (ters ? 1 - X : X)) / 8f, 1 - (h / 8 / 8f + (1 - Y) * V), o));
                }
                g.i.Add(n); g.i.Add(n + 1); g.i.Add(n + 2); g.i.Add(n); g.i.Add(n + 2); g.i.Add(n + 3);
            }
            var m = new Material[say]; var gm = new Material[say];
            for (int i = 0; i < say; i++) { Texture2D t = Resources.Load<Texture2D>("Harita/AtlasBolge" + (i + 1)); m[i] = SergiMalzeme("HaritaNesne", t); m[i].SetFloat("_Zem", 1); gm[i] = SergiMalzeme("HaritaGolge", t); }
            foreach (var q in s)
            {
                var a = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave }; int k = q.Key % 1000000;
                a.SetVertices(q.Value.p); a.SetUVs(0, q.Value.k); a.SetUVs(1, q.Value.u); a.SetTriangles(q.Value.i, 0, false);
                a.bounds = new Bounds(Dunya((k % 1000 + .5f) * P, (k / 1000 + .5f) * P, 12), new Vector3(P + 50, 90, P + 50)); SergiNesne("BolgeNesneleri", a, m[q.Key / 1000000], gm[q.Key / 1000000]);
            }
        }

        /// <summary>Haritada duran her nesnenin altına, tabanının gerçek eni kadar toprak yaması koyar. Enler DipVeri.json'dadır (hücrenin payı).</summary>
        private void DipleriKur(Yapi[] yapilar)
        {
            const float P = 96; var o = JsonUtility.FromJson<DipOlcu>(Resources.Load<TextAsset>("Harita/DipVeri").text);
            var parca = new Dictionary<int, (List<Vector3> p, List<Vector4> b, List<int> i)>(); var agacK = new (int k, int bas, int son)[_v.Agaclar.Length / 6];
            void Koy(float x, float y, float boy, float[] olcu, int hucre, bool ters, bool etek = false)
            {
                float b = Mathf.Abs(boy), en = olcu[hucre * 2 + 1] * b, kay = olcu[hucre * 2] * b * (ters ? -1 : 1); if (en < .28f) return;
                int k = (int)(y / P) * 1000 + (int)(x / P); if (!parca.TryGetValue(k, out var q)) parca[k] = q = (new List<Vector3>(), new List<Vector4>(), new List<int>());
                float r = en * 1.5f + 1.8f; int g = r > 3 ? 4 : r > 1.8f ? 2 : 1, n = q.p.Count; // büyük yama zemine uysun diye bölünür
                for (int j = 0; j <= g; j++) for (int i = 0; i <= g; i++) { q.p.Add(new Vector3(x + (i * 2f / g - 1) * r, 0, y + (j * 2f / g - 1) * r)); q.b.Add(new Vector4(x, y, etek ? -en : en, kay)); }
                for (int j = 0; j < g; j++) for (int i = 0; i < g; i++) { int a = n + j * (g + 1) + i; q.i.Add(a); q.i.Add(a + 1); q.i.Add(a + g + 1); q.i.Add(a + 1); q.i.Add(a + g + 2); q.i.Add(a + g + 1); }
            }
            float[] d = _v.Nesneler; for (int i = 0; i < d.Length; i += 6) Koy(d[i], d[i + 1], d[i + 3], o.nesne, (int)d[i + 4], d[i + 5] > .5f);
            d = _v.Agaclar;
            for (int i = 0; i < d.Length; i += 6) // ağacın yaması nerede: kesilince DipSil kaldırır
            {
                int k = (int)(d[i + 1] / P) * 1000 + (int)(d[i] / P), bas = parca.TryGetValue(k, out var q) ? q.p.Count : 0;
                Koy(d[i], d[i + 1], d[i + 3], o.agac, (int)d[i + 4], d[i + 5] > .5f); agacK[i / 6] = (k, bas, parca.TryGetValue(k, out q) ? q.p.Count : 0);
            }
            foreach (Yapi y in yapilar) if (!y.buyuk) Koy(y.x, y.y, y.boy, o.yapi, y.hucre, y.ters);
            d = _bolgeNesne; for (int i = 0; i < d.Length; i += 6) Koy(d[i], d[i + 1], d[i + 3], o.bolge, (int)d[i + 4], d[i + 5] > .5f, true);
            foreach (Kaynak p in _v.Kaynaklar) foreach (KaynakParca q in p.yer) Koy(p.x + q.a, p.y + q.b, _v.Turler[p.tur].boy * q.s, o.nesne, _v.Turler[p.tur].dolu, q.f);
            foreach (Yer p in _v.Yerler)
            {
                if (p.t == "cikis") Koy(p.x, p.y - 1, 11, o.nesne, _v.Cizim["kapi"], false);
                if (p.t != "baz") continue;
                Koy(p.x, p.y - 12.6f, 8, o.nesne, _v.Cizim["kapi"], false); Koy(p.x - 6.6f, p.y + 2, 6, o.nesne, _v.Cizim["bayrak0"], false);
            }
            Material m = SergiMalzeme("HaritaDip", null); _dipAg.Clear(); var sira = new Dictionary<int, int>();
            foreach (var s in parca)
            {
                var a = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                a.SetVertices(s.Value.p); a.SetUVs(0, s.Value.b); a.SetTriangles(s.Value.i, 0, false);
                a.bounds = new Bounds(Dunya((s.Key % 1000 + .5f) * P, (s.Key / 1000 + .5f) * P, 8), new Vector3(P + 24, 80, P + 24)); SergiNesne("Dipler", a, m);
                sira[s.Key] = _dipAg.Count; _dipAg.Add(a);
            }
            _agacDip = System.Array.ConvertAll(agacK, q => q.son > q.bas ? (sira[q.k], q.bas, q.son) : default);
        }

        // ------------------------------------------------------------------ bölgenin ışığı ve görüşü (Update'ten sonra)
        private IEnumerator BolgeAksin()
        {
            while (true)
            {
                yield return null; if (!DunyaAcik) continue;
                int e = _elementler[_v.Bolge(_x, _y)];
                if (e != _element) { bool ilk = _element < 0; _element = e; if (!ilk && !BinaSergide && !YaratikSergide) Mesaj(ElementYazi[e], 3); }
                _pay = Vector4.MoveTowards(_pay, ElementPay[e], _dt * .55f);
                Vector3 a = Shader.GetGlobalVector("_HAmb"), g = Shader.GetGlobalVector("_HGunes");
                Vector3 Ton(Vector3 v, float p, float x, float y, float z) => Vector3.Scale(v, Vector3.Lerp(Vector3.one, new Vector3(x, y, z), p));
                a = Ton(a, _pay.x, .84f, 1.00f, 1.30f); g = Ton(g, _pay.x, .70f, .90f, 1.28f);
                a = Ton(a, _pay.y, .88f, .88f, 1.08f); g = Ton(g, _pay.y, .66f, .66f, .84f);
                a = Ton(a, _pay.z, 1.12f, .88f, .74f); g = Ton(g, _pay.z, 1.05f, .74f, .50f);
                a = Ton(a, _pay.w, .70f, .84f, .80f); g = Ton(g, _pay.w, .46f, .60f, .52f);
                _parlama = Mathf.Max(0, _parlama - _dt * 3.6f); a += new Vector3(.62f, .62f, .95f) * (_parlama * _parlama);
                Shader.SetGlobalVector("_HAmb", a); Shader.SetGlobalVector("_HGunes", g);
                if (_pay.w > .01f)
                {   // karanlıkta gündüz de fenerler yanar, görüş daralır
                    for (int j = 0; j < 8; j++) _lamba[j].w = Mathf.Max(_lamba[j].w, _pay.w * (j == 0 ? .55f : _lamba[j].z > 1 ? .85f : 0));
                    Shader.SetGlobalVectorArray("_HLamba", _lamba);
                    if (!_sisYok) _gorus = Mathf.Min(_gorus, Mathf.Lerp(30, 18.5f, _pay.w) * (float)Guc(Ben).Sight);
                }
                SimsekAksin();
            }
        }

        // ------------------------------------------------------------------ şimşek: yeri önce parlar, sonra düşer. Hasar vermez.
        private void SimsekAksin()
        {
            if (_pay.y > .4f && _t > _sonrakiSimsek)
            {
                _sonrakiSimsek = _t + UnityEngine.Random.Range(2.2f, 6.5f);
                float a = UnityEngine.Random.value * 6.283f, r = UnityEngine.Random.Range(7f, 26f), x = _x + Mathf.Cos(a) * r, y = _y + Mathf.Sin(a) * r;
                if (_v.ZeminUygun(x, y)) _simsek.Add(new Simsek { X = x, Y = y, Bas = _t, Vur = _t + 1.15f, Tohum = UnityEngine.Random.Range(0, 9999) });
            }
            for (int i = _simsek.Count - 1; i >= 0; i--)
            {
                Simsek s = _simsek[i]; if (_t >= s.Vur && _t - _dt < s.Vur) _parlama = 1;
                if (_t > s.Vur + 2.6f) _simsek.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ hava: kar, yağmur, kor, kül, ateş böceği, şimşek
        private static float Kar(int i, float k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.547f, 1);

        private void HavaDiz()
        {
            if (_hava == null || _c == null || !DunyaAcik) return;
            IzAgi H = _hava; H.Basla(); Vector3 sag = kamera.transform.right, ust = kamera.transform.up; const float L = 62;
            Vector3 am = Shader.GetGlobalVector("_HAmb"); float isik = Mathf.Clamp(.22f + (am.x + am.y + am.z) * .62f, .25f, 1);
            float G = Mathf.Min(_gorus * .95f, 34);
            // i. taneciğin yeri: oyuncunun çevresinde sarılan bir kutu, dünyaya göre sabit akar
            bool Yer(int i, float k, float hiz, float ruzgarX, float ruzgarY, float tavan, out Vector3 p, out float sol)
            {
                float x = _x + Mathf.Repeat(Kar(i, k) * L - _x + ruzgarX * _t, L) - L / 2, y = _y + Mathf.Repeat(Kar(i, k + 1) * L - _y + ruzgarY * _t, L) - L / 2;
                float z = hiz == 0 ? 0 : Mathf.Repeat(Kar(i, k + 2) * tavan - hiz * _t, tavan), d = Uz(x - _x, y - _y);
                sol = Mathf.Clamp01((G - d) / 7) * Mathf.Clamp01(z / 1.2f) * Mathf.Clamp01((tavan - z) / 3); p = Dunya(x, y, _v.Yukseklik(x, y) + z); return sol > .02f;
            }
            void Tane(Vector3 p, float b, Color r) => H.Daire(p, sag, ust, b, r, 6);

            for (int i = 0, n = (int)(230 * _pay.x); i < n; i++) // kar
                if (Yer(i, 1, 3.2f + Kar(i, 7) * 2, 2.2f + Mathf.Sin(i) * .8f, 1, 20, out Vector3 p, out float s)) Tane(p + sag * Mathf.Sin(_t * 1.3f + i) * .4f, .06f + Kar(i, 9) * .09f, new Color(.86f * isik, .91f * isik, .97f * isik, .8f * s));
            for (int i = 0, n = (int)(150 * _pay.y * (1 - _pay.x) * (1 - _pay.z)); i < n; i++) // yağmur
                if (Yer(i, 11, 30 + Kar(i, 17) * 8, 7, 2, 22, out Vector3 p, out float s)) { Vector3 u = new Vector3(-.22f, 1, .06f) * .95f, w = sag * .022f; H.Dortgen(p - w, p + w, p + u + w, p + u - w, new Color(.60f * isik, .64f * isik, .82f * isik, .38f * s)); }
            for (int i = 0, n = (int)(75 * _pay.z); i < n; i++) // kor
                if (Yer(i, 21, -1.6f - Kar(i, 27) * 2.2f, 1.2f, .3f, 12, out Vector3 p, out float s)) { float t = .7f + .3f * Mathf.Sin(_t * 7 + i); p += sag * Mathf.Sin(_t * 1.7f + i * 2) * .5f; Tane(p, .15f, new Color(1, .32f, .06f, .22f * s)); Tane(p, .055f, new Color(1, .62f * t, .2f * t, s)); }
            for (int i = 0, n = (int)(90 * _pay.z); i < n; i++) // kül
                if (Yer(i, 31, 1.2f + Kar(i, 37), 1.6f, .8f, 16, out Vector3 p, out float s)) Tane(p + sag * Mathf.Sin(_t + i) * .5f, .05f + Kar(i, 39) * .06f, new Color(.42f * isik, .38f * isik, .37f * isik, .7f * s));
            for (int i = 0, n = (int)(30 * _pay.w * (1 - _pay.y)); i < n; i++) // ateş böceği
                if (Yer(i, 41, 0, .15f, .1f, 1, out Vector3 p, out float s) || true)
                {
                    float d = Uz(p.x - _x, -p.z - _y), f = Mathf.Clamp01((G - d) / 7) * Mathf.Clamp01(Mathf.Sin(_t * (.7f + Kar(i, 47)) + i * 3)); if (f < .03f) continue;
                    p += sag * Mathf.Sin(_t * .8f + i) * 1.4f + Vector3.up * (1.8f + Mathf.Sin(_t * .9f + i * 2) * .8f + Kar(i, 49) * 2); Tane(p, .30f, new Color(.25f, .95f, .55f, .13f * f)); Tane(p, .07f, new Color(.62f, 1, .70f, .95f * f));
                }

            foreach (Simsek s in _simsek)
            {
                float yer = _v.Yukseklik(s.X, s.Y) + .16f; Vector3 o = Dunya(s.X, s.Y, yer), dx = new Vector3(1, 0, 0), dy = new Vector3(0, 0, .72f);
                if (_t < s.Vur)
                {   // yer parlar
                    float q = (_t - s.Bas) / (s.Vur - s.Bas), t = .75f + .25f * Mathf.Sin(_t * 40);
                    H.Daire(o, dx, dy, 3.1f, new Color(.45f, .36f, 1, .16f * q * t), 22); H.Daire(o, dx, dy, 3.1f * q, new Color(.62f, .55f, 1, .26f * q * t), 22); H.Daire(o, dx, dy, .5f, new Color(.9f, .88f, 1, .8f * q * t), 12);
                    continue;
                }
                float g = _t - s.Vur, a = Mathf.Clamp01(1 - g / .34f), iz = Mathf.Clamp01(1 - g / 2.6f);
                H.Daire(o, dx, dy, 1.7f, new Color(.05f, .04f, .07f, .55f * iz), 14);
                int Kol(Vector3 b, Vector3 son, int tohum, float kal, float sap, float alfa)
                {
                    const int n = 9; Vector3 ek = Vector3.Cross((son - b).normalized, kamera.transform.forward).normalized, onceki = b;
                    for (int i = 1; i <= n; i++)
                    {
                        Vector3 p = Vector3.Lerp(b, son, i / (float)n) + ek * (i == n ? 0 : (Kar(tohum + i, 3) - .5f) * sap);
                        H.Dortgen(onceki - ek * kal * 3, onceki + ek * kal * 3, p + ek * kal * 3, p - ek * kal * 3, new Color(.42f, .34f, 1, .26f * alfa));
                        H.Dortgen(onceki - ek * kal, onceki + ek * kal, p + ek * kal, p - ek * kal, new Color(.93f, .92f, 1, alfa)); onceki = p;
                    }
                    return n;
                }
                if (a > 0)
                {
                    float t = a * (Mathf.Sin(g * 90) > -.3f ? 1 : .35f); Vector3 gok = o + new Vector3((Kar(s.Tohum, 1) - .5f) * 12, 34, 6);
                    Kol(gok, o, s.Tohum, .15f, 4.2f, t); Vector3 orta = Vector3.Lerp(gok, o, .5f); Kol(orta, orta + new Vector3(6 * (Kar(s.Tohum, 2) - .5f) + 4, -9, 0), s.Tohum + 40, .07f, 2.4f, t * .8f);
                    H.Daire(o, dx, dy, 4.5f, new Color(.6f, .55f, 1, .35f * a), 22);
                }
                if (_pay.x > .3f) // buzda dallanarak yayılır
                    for (int k = 0; k < 7; k++) { float ac = k * .9f + s.Tohum, u = Mathf.Min(1, g * 5) * (4 + Kar(s.Tohum + k, 5) * 5); Vector3 uc = Dunya(s.X + Mathf.Cos(ac) * u, s.Y + Mathf.Sin(ac) * u, 0); uc.y = _v.Yukseklik(uc.x, -uc.z) + .18f; Kol(o, uc, s.Tohum + k * 13, .05f, 1.3f, Mathf.Clamp01(1 - g / .9f)); }
            }
            H.Bitir();
        }
    }

    /// <summary>Kamera yerine oturduktan sonra havayı çizer.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class HaritaBolgeEk : MonoBehaviour
    {
        public Action Son;
        private void LateUpdate() => Son?.Invoke();
    }
}
