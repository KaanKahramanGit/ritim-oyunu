using System;
using System.Collections.Generic;
using RitimOyunu.Game.Skill.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Pasif ağacın resmi: yollar, çerçeveler, madalyonlar ve ortadaki portre. Dokuları Tools/Harita/yetenek_paketle.ps1
    /// hazırlar; buradaki sıra oradakiyle aynı olmalı. Kural içermez.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>AgacGorsel.png'deki madalyonlar, soldan sağa ve yukarıdan aşağıya.</summary>
        private static readonly string[] Madalyon =
        {
            "Yaşayan Kale", "Dev Kanı", "Demir İrade", "Altın Burç", "Yıkılmaz", "Kan Öfkesi", "Bıçak Fırtınası", "Savaş Lordu",
            "Cam Hançer", "Gölge Adım", "Hayalet Avcı", "Yılan Dişi", "Rüzgârın Oğlu", "Kartal Gözü", "Zehirli Uç", "Orman Ruhu",
            "Filozof Taşı", "Veba Ustası", "Yasak Bilgi", "Bitmeyen Kazan", "Sınırsız Güç", "Zaman Bükümü", "Kadim Ses", "Üç Element",
            "Savaşın Kalbi", "Hayat Çemberi", "Ortak Emek", "Aslan Gürlemesi", "Seri Üretim", "Yürüyen Örs", "Taş Ocağı", "Demir Dev"
        };

        private const float Delik = .48f; // çerçevenin deliği, resmin yarısına göre (paketleyicideki sayı)
        private Material _agMat, _agResim, _agPortre, _agPortreEk; private int[] _agMadalyon;

        private void AgacGorselSil() { if (_agMat) Destroy(_agMat); if (_agResim) Destroy(_agResim); if (_agPortre) Destroy(_agPortre); if (_agPortreEk) Destroy(_agPortreEk); }

        private static Rect AgUv(float x, float y, float s) => new Rect(x / 2048, 1 - (y + s) / 2048, s / 2048, s / 2048);
        private static Rect OzellikUv(SkillStat s) { int n = (int)s; return AgUv(n % 16 * 128, 1024 + n / 16 * 128, 128); }
        /// <param name="tur">0 büyük, 1 orta, 2 küçük, 3 geçit.</param>
        private static Rect CerceveUv(int tur, bool altin) => tur == 0 ? AgUv(altin ? 512 : 0, 1536, 512) : AgUv((altin ? 4 + tur : tur) * 256, 1280, 256);
        private int DilimKlas(int dilim) => yetenekAyari.Skills.Classes[dilim].Class;
        private static Rect PortreUv(int klas) => new Rect(klas % 4 / 4f, klas < 4 ? .5f : 0, .25f, .5f);

        /// <summary>Resmin göründüğü yuvarlağın yarıçapı, ağaç birimiyle.</summary>
        private static float NodeYari(SkillNodeKind k) => k == SkillNodeKind.Keystone ? .42f : k == SkillNodeKind.Notable ? .225f : k == SkillNodeKind.Start ? .33f : k == SkillNodeKind.Gate ? .18f : .135f;

        // ------------------------------------------------------------------ çizim (tek seferde, piksel olarak)
        private static void Nokta3(Vector2 p) => GL.Vertex3(p.x, p.y, 0);
        private static void Cizgi(Vector2 a, Vector2 b, float w)
        {
            Vector2 d = (b - a).normalized * (w / 2), y = new Vector2(-d.y, d.x);
            Nokta3(a + y); Nokta3(b + y); Nokta3(b - y); Nokta3(a + y); Nokta3(b - y); Nokta3(a - y);
        }

        private static void Halka2(Vector2 o, float ic, float dis, int n)
        {
            var once = new Vector2(0, -1);
            for (int i = 1; i <= n; i++)
            {
                float q = i * Mathf.PI * 2 / n; var u = new Vector2(Mathf.Sin(q), -Mathf.Cos(q));
                Nokta3(o + once * dis); Nokta3(o + u * dis); Nokta3(o + u * ic);
                if (ic > 0) { Nokta3(o + once * dis); Nokta3(o + u * ic); Nokta3(o + once * ic); }
                once = u;
            }
        }

        /// <summary>Ortası renkli, kenarı saydam yuvarlak.</summary>
        private static void Hale(Vector2 o, float r, Color c, int n = 28)
        {
            var once = new Vector2(0, -r); Color b = Alfa(c, 0);
            for (int i = 1; i <= n; i++) { float q = i * Mathf.PI * 2 / n; var u = new Vector2(Mathf.Sin(q), -Mathf.Cos(q)) * r; GL.Color(c); Nokta3(o); GL.Color(b); Nokta3(o + once); Nokta3(o + u); once = u; }
        }

        private static void Uv3(Vector2 p, float u, float v) { GL.TexCoord2(u, v); GL.Vertex3(p.x, p.y, 0); }
        private static void ResimKare(Vector2 o, float r, Rect uv, Color c)
        {
            GL.Color(c); Vector2 a = o + new Vector2(-r, -r), b = o + new Vector2(r, -r), d = o + new Vector2(r, r), e = o + new Vector2(-r, r);
            Uv3(a, uv.xMin, uv.yMax); Uv3(b, uv.xMax, uv.yMax); Uv3(d, uv.xMax, uv.yMin); Uv3(a, uv.xMin, uv.yMax); Uv3(d, uv.xMax, uv.yMin); Uv3(e, uv.xMin, uv.yMin);
        }

        private static void ResimDaire(Vector2 o, float r, Rect uv, Color c, int n)
        {
            GL.Color(c); Vector2 m = uv.center, y = uv.size * .5f; var once = new Vector2(0, -1);
            for (int i = 1; i <= n; i++)
            {
                float q = i * Mathf.PI * 2 / n; var u = new Vector2(Mathf.Sin(q), -Mathf.Cos(q));
                Uv3(o, m.x, m.y); Uv3(o + once * r, m.x + once.x * y.x, m.y - once.y * y.y); Uv3(o + u * r, m.x + u.x * y.x, m.y - u.y * y.y); once = u;
            }
        }

        private Vector2 AgacEkran(double x, double y) => new Vector2(_gen / 2 + _agKay.x + (float)x * _agOlcek, _yuk / 2 + 14 + _agKay.y - (float)y * _agOlcek);
        private Vector2 AgacEkran(SkillNode n) => AgacEkran(n.X, n.Y);

        /// <summary>Piksel çizimini açar; GL.End ve GL.PopMatrix ile kapanır.</summary>
        private void CizimAc()
        {
            if (!_agMat)
            {
                _agMat = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _agMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); _agMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _agMat.SetInt("_Cull", 0); _agMat.SetInt("_ZWrite", 0); _agMat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            Ac(_agMat);
        }

        private static void Ac(Material m) { m.SetPass(0); GL.PushMatrix(); GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0); GL.Begin(GL.TRIANGLES); }
        private static void Kapat() { GL.End(); GL.PopMatrix(); }

        private void AgacGorselHazirla()
        {
            if (_agResim) return;
            Material M(Texture t) { var m = new Material(Resources.Load<Shader>("Harita/HaritaResim")) { hideFlags = HideFlags.HideAndDontSave }; m.SetTexture("_Atlas", t); return m; }
            _agResim = M(_c.AgacGorsel); _agPortre = M(_c.Portreler); _agPortreEk = M(_c.PortreEk);
            IReadOnlyList<SkillNode> d = _yetenek.Tree.Nodes; _agMadalyon = new int[d.Count];
            foreach (SkillNode n in d)
            {
                _agMadalyon[n.Id] = n.Kind == SkillNodeKind.Keystone ? Array.IndexOf(Madalyon, n.Name) : -1;
                if (n.Kind == SkillNodeKind.Keystone && _agMadalyon[n.Id] < 0) Debug.LogWarning("Yetenek ağacı: \"" + n.Name + "\" için madalyon resmi yok, özelliğin simgesi kullanılıyor");
            }
        }

        /// <summary>Aynı halkadaki iki node'un yolu yay, ötekilerinki düz çizilir.</summary>
        private void Yol(SkillNode a, SkillNode b, float w)
        {
            float ra = Uz((float)a.X, (float)a.Y), rb = Uz((float)b.X, (float)b.Y), boy = Uz((float)(a.X - b.X), (float)(a.Y - b.Y));
            if (Mathf.Abs(ra - rb) > .3f || boy < .8f || a.Sector == b.Sector && a.Name.Length > 0 && b.Name.Length > 0) { Cizgi(AgacEkran(a) * _ol, AgacEkran(b) * _ol, w); return; }
            float qa = Mathf.Atan2((float)a.X, (float)a.Y), f = Mathf.DeltaAngle(qa * Mathf.Rad2Deg, Mathf.Atan2((float)b.X, (float)b.Y) * Mathf.Rad2Deg) * Mathf.Deg2Rad; int n = Mathf.Clamp((int)(boy * 4), 3, 14);
            Vector2 once = AgacEkran(a) * _ol;
            for (int i = 1; i <= n; i++) { float t = i / (float)n, q = qa + f * t, r = Mathf.Lerp(ra, rb, t); Vector2 u = AgacEkran(Mathf.Sin(q) * r, Mathf.Cos(q) * r) * _ol; Cizgi(once, u, w); once = u; }
        }

        /// <summary>Uzaktan bakınca küçük pasifin simgesi seçilmez; yerine rengi çizilir.</summary>
        private static bool Uzaktan(SkillNode n, float r) => n.Kind == SkillNodeKind.Small && r < 7.5f;

        private void AgacCiz(SkillBuild b)
        {
            AgacGorselHazirla();
            IReadOnlyList<SkillNode> dugum = _yetenek.Tree.Nodes; bool yeter = _agYol.Count <= b.Free; float birim = _agOlcek * _ol;
            Vector2 orta = AgacEkran(0, 0) * _ol; int dilim = _yetenek.Tree.SectorCount; float aci = 2 * Mathf.PI / dilim, R = (float)SkillTree.Radius * birim;
            var ekran = new Rect(-birim, -birim, Screen.width + 2 * birim, Screen.height + 2 * birim);

            CizimAc();
            // her karakterin dilimi kendi rengiyle hafifçe aydınlık, seçili olanınki daha çok
            for (int s = 0; s < dilim; s++)
            {
                Color c = KlasIsik[DilimKlas(s)]; bool benim = s == b.Sector; c = Color.Lerp(c, new Color(1, .7f, .3f), .25f);
                for (int i = 0; i < 10; i++)
                {
                    float a0 = (s - .5f + i / 10f) * aci, a1 = (s - .5f + (i + 1) / 10f) * aci, kenar = Mathf.Sin((i + .5f) / 10 * Mathf.PI); // dilimin ortası parlak
                    GL.Color(Alfa(c, (benim ? .2f : .05f) * kenar)); Nokta3(orta); GL.Color(Alfa(c, benim ? .035f * kenar : 0));
                    Nokta3(orta + new Vector2(Mathf.Sin(a0), -Mathf.Cos(a0)) * (R * 1.08f)); Nokta3(orta + new Vector2(Mathf.Sin(a1), -Mathf.Cos(a1)) * (R * 1.08f));
                }
            }

            // yollar: önce koyu altlık, sonra renk; alınan yol ışıldar
            for (int kat = 0; kat < 2; kat++)
                foreach (SkillNode n in dugum)
                    foreach (int l in n.Links)
                    {
                        if (l < n.Id) continue;
                        Vector2 p = AgacEkran(n) * _ol, q = AgacEkran(dugum[l]) * _ol; if (!ekran.Contains(p) && !ekran.Contains(q)) continue;
                        bool nv = b.Has(n.Id), lv = b.Has(l), al = nv && lv, yol = _agYol.Contains(n.Id) && (_agYol.Contains(l) || lv) || _agYol.Contains(l) && nv;
                        float w = (al ? .075f : yol ? .06f : .04f) * birim + .6f;
                        if (kat == 0) { if (al) { GL.Color(new Color(1, .7f, .25f, .16f)); Yol(n, dugum[l], w * 3.2f); } GL.Color(new Color(.03f, .035f, .04f, .85f)); Yol(n, dugum[l], w + .045f * birim + 1); }
                        else { GL.Color(al ? AgAltin : yol ? yeter ? Color.white : AgYetmez : AgHat); Yol(n, dugum[l], w); }
                    }

            foreach (SkillNode n in dugum)
            {
                Vector2 o = AgacEkran(n) * _ol; if (!ekran.Contains(o)) continue;
                bool var = b.Has(n.Id), yol = _agYol.Contains(n.Id), buyuk = n.Kind == SkillNodeKind.Keystone; float r = NodeYari(n.Kind) * birim;
                if (var || buyuk || n.Id == _agUst) Hale(o, r * (buyuk ? 2.7f : 2.3f), n.Id == _agUst ? new Color(1, 1, 1, .3f) : var ? new Color(1, .76f, .32f, buyuk ? .5f : .36f) : Alfa(OzellikRenk(n.Effects[0].Stat), .13f));
                if (yol) { GL.Color(Alfa(yeter ? Color.white : AgYetmez, .9f)); Halka2(o, 0, r * 1.42f, r > 9 ? 28 : 14); }
                GL.Color(AgZemin); Halka2(o, 0, r * 1.16f, r > 9 ? 28 : 14);
                if (!Uzaktan(n, r)) continue;
                float parlak = var ? 1 : .55f; GL.Color(var ? AgAltin : (Color)new Color32(96, 94, 86, 255)); Halka2(o, 0, r * 1.2f, 14); GL.Color(AgZemin); Halka2(o, 0, r * .95f, 14);
                Color c = OzellikRenk(n.Effects[0].Stat); GL.Color(new Color(c.r * parlak, c.g * parlak, c.b * parlak)); Halka2(o, 0, r * .8f, 14);
            }
            GL.Color(AgZemin); Halka2(orta, 0, (float)SkillTree.CentreRadius * birim * .7f, 64);
            Kapat();

            Ac(_agResim);
            foreach (SkillNode n in dugum)
            {
                Vector2 o = AgacEkran(n) * _ol; float r = NodeYari(n.Kind) * birim; if (!ekran.Contains(o) || Uzaktan(n, r)) continue;
                bool var = b.Has(n.Id), yakin = _agYol.Contains(n.Id) || n.Id == _agUst;
                if (!var) foreach (int l in n.Links) yakin |= b.Has(l);
                int m = _agMadalyon[n.Id], tur = n.Kind == SkillNodeKind.Keystone ? 0 : n.Kind == SkillNodeKind.Notable ? 1 : n.Kind == SkillNodeKind.Small ? 2 : 3; float k = var ? 1 : yakin ? .82f : tur == 0 ? .66f : .5f; var c = new Color(k, k, k);
                if (n.Kind != SkillNodeKind.Start) ResimKare(o, r * (tur == 0 ? 1.1f : 1.08f), m >= 0 ? AgUv(m % 8 * 256, m / 8 * 256, 256) : OzellikUv(n.Effects[0].Stat), c);
                if (n.Kind != SkillNodeKind.Start) ResimKare(o, r / Delik, CerceveUv(tur, var), var || yakin ? Color.white : new Color(.8f, .8f, .8f));
            }
            Kapat();

            Ac(_agPortre);
            foreach (SkillNode n in dugum) // her dilimin girişinde o karakterin yüzü
            {
                if (n.Kind != SkillNodeKind.Start) continue;
                Rect uv = PortreUv(DilimKlas(n.Sector)); float k = n.Sector == b.Sector ? 1 : .6f;
                ResimDaire(AgacEkran(n) * _ol, NodeYari(n.Kind) * birim * 1.06f, new Rect(uv.x + uv.width * .22f, uv.y + uv.height * .4f, uv.width * .56f, uv.height * .56f), new Color(k, k, k), 32);
            }
            float q0 = (float)SkillTree.CentreRadius * birim * Delik; if (EkPortre(_secili)) { Kapat(); Ac(_agPortreEk); }
            ResimDaire(orta, q0 * 1.06f, EkPortre(_secili) ? PortreEkUv(_secili) : PortreUv(Benzer(_secili)), PortreBoya(_secili), 72);
            Kapat();

            Ac(_agResim);
            foreach (SkillNode n in dugum) if (n.Kind == SkillNodeKind.Start) ResimKare(AgacEkran(n) * _ol, NodeYari(n.Kind) * birim / Delik, CerceveUv(1, n.Sector == b.Sector), Color.white);
            ResimKare(orta, q0 / Delik, CerceveUv(0, true), Color.white);
            Kapat();
        }

        /// <summary>Yakınlaşınca büyük ve orta pasiflerin adı altında yazar.</summary>
        private void AgacAdlari(SkillBuild b)
        {
            if (_agOlcek < 44) return;
            foreach (SkillNode n in _yetenek.Tree.Nodes)
            {
                bool buyuk = n.Kind == SkillNodeKind.Keystone; if (!buyuk && (n.Kind != SkillNodeKind.Notable || _agOlcek < 95)) continue;
                Vector2 o = AgacEkran(n); if (o.x < -80 || o.y < -40 || o.x > _gen + 80 || o.y > _yuk + 40) continue;
                Yazi(new Rect(o.x - 100, o.y + (buyuk ? .8f : .36f) * _agOlcek, 200, 20), n.Name, buyuk ? 15 : 12, b.Has(n.Id) ? AgAltin : buyuk ? Kagit : new Color(.72f, .68f, .6f), TextAnchor.UpperCenter, true);
            }
        }
    }
}
