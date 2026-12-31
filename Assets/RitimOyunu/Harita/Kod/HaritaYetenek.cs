using System;
using System.Collections.Generic;
using System.Globalization;
using RitimOyunu.Game.Skill.Client;
using RitimOyunu.Game.Skill.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Pasif yetenek ağacını (SkillSim) oyuna bağlar ve P ile açılan ekranı çizer. Kural burada yazılmaz.
    /// Dünya ağaç açıkken durmaz; yalnız karakter yürümez ve saldırmaz.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        [SerializeField] private SkillTuning yetenekAyari;

        private SkillSim _yetenek;
        private bool _agac, _agSurukle;
        private float _agOlcek; private Vector2 _agKay, _agBas; // birim başına piksel, kaydırma, basılan yer
        private Material _agMat;
        private int _agUst = -1; private readonly HashSet<int> _agYol = new HashSet<int>();

        private SkillBuild Agacim => _yetenek.Build(Ben);
        /// <summary>Bütün ekranı kaplayan bir sayfa açık; karakter yürümez, saldırmaz, inşa etmez.</summary>
        private bool SayfaAcik => _harita || _agac;
        private float AgacEnAz => (_yuk - 70) / (2 * (float)SkillTree.Radius + 1);
        /// <summary>Atanın patlama, dalga ve gaz yarıçapının çarpanı.</summary>
        private float Alan(int kim) => (float)_sim.Fighters[kim].Stats.AreaSize;

        // ------------------------------------------------------------------ kurallarla bağ
        private void YetenekKur()
        {
            if (!yetenekAyari) { Debug.LogError("Harita: yetenek ayar dosyası bağlı değil, başlangıç değerleri kullanılıyor"); yetenekAyari = ScriptableObject.CreateInstance<SkillTuning>(); }
            _yetenek = new SkillSim(yetenekAyari.Skills); _yetenek.AddPlayer(_secili);
            BeceriKur();
        }

        private void YetenekSil() { if (_agMat) Destroy(_agMat); }

        private void AgacKomut(SkillAction ne, int deger = 0) => _yetenek?.Submit(new SkillCommand(_yetenek.Tick, Ben, ne, deger));

        /// <summary>Tikin başında: alınan ya da geri verilen node aynı tikte dövüşe işler.</summary>
        private void YetenekAdim()
        {
            _yetenek.Step();
            _kahraman.Step();
            foreach (int kim in _yetenek.Changed) GucUygula(kim);
            foreach (int kim in _kahraman.Changed) GucUygula(kim);
        }

        private void AgacAcKapa()
        {
            _agac = !_agac; _agSurukle = false; _agUst = -1; _agYol.Clear();
            if (!_agac) return;
            _harita = false; _agOlcek = 0; _agKay = Vector2.zero; // 0: açılınca ekrana sığdır
            SaldiriBirak(); BlokBirak();
        }

        // ------------------------------------------------------------------ yazılar
        // SkillStat sırasıyla
        private static readonly string[] OzellikAd =
        {
            "Güç (STR)", "Çeviklik (DEX)", "Zekâ (INT)", "Can", "Stamina", "Mana", "Stamina dolma hızı", "Saldırı hızı", "Büyü hızı",
            "Hareket hızı", "Yakın dövüş hasarı", "Ok hasarı", "Büyü ve davul hasarı", "Zehir hasarı", "Bitirici vuruş hasarı",
            "Rakibin stamina kaybı", "Etki alanı", "Zırh (hasar azaltma)", "Zehir direnci", "Ateş direnci", "Soğuk direnci", "Yıldırım direnci",
            "Blokta stamina tasarrufu", "Kaçınma mesafesi", "Can basma gücü", "Dostlara güçlendirme", "Çıkış (extraction) hızı", "Craft hızı", "Kaynak toplama hızı",
            "Yetenek gücü (1-4)", "Yetenek bekleme hızı", "Ulti gücü"
        };

        private static string Miktar(SkillStat s, double v, bool isaret = true)
        {
            string n = Math.Abs(v).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
            return (v < 0 ? "-" : isaret ? "+" : "") + (SkillRules.IsFlat(s) ? "" : "%") + n;
        }

        private static string DurumNotu(SkillUse u) => u == SkillUse.NotYet ? "  (henüz etkisiz)" : u == SkillUse.OtherStyle ? "  (bu karakterin saldırısına işlemez)" : "";

        private static string TurAd(SkillNodeKind k)
        {
            switch (k)
            {
                case SkillNodeKind.Keystone: return "Büyük pasif, bedeli var";
                case SkillNodeKind.Notable: return "Orta pasif";
                case SkillNodeKind.Gate: return "Komşu karakterin dalına geçit";
                default: return "Küçük pasif";
            }
        }

        // ------------------------------------------------------------------ renk ve simge
        private static readonly Color AgZemin = new Color32(8, 11, 14, 255), AgPano = new Color32(8, 11, 14, 225), AgHat = new Color32(58, 62, 62, 255), AgAltin = new Color32(255, 214, 132, 255), AgYetmez = new Color32(214, 84, 62, 255);

        private static Color OzellikRenk(SkillStat s)
        {
            switch (s)
            {
                case SkillStat.Strength: case SkillStat.MaxHealth: return new Color(.84f, .29f, .22f);
                case SkillStat.Dexterity: case SkillStat.DodgeDistance: case SkillStat.GatherSpeed: return new Color(.42f, .74f, .34f);
                case SkillStat.Intelligence: case SkillStat.MaxMana: case SkillStat.SpellDamage: case SkillStat.CastSpeed: return new Color(.36f, .57f, .95f);
                case SkillStat.MaxStamina: case SkillStat.StaminaRegen: case SkillStat.StaminaDamage: return new Color(.92f, .73f, .28f);
                case SkillStat.AttackSpeed: case SkillStat.MoveSpeed: case SkillStat.ExtractionSpeed: return new Color(.30f, .80f, .74f);
                case SkillStat.MeleeDamage: case SkillStat.ProjectileDamage: case SkillStat.FinisherDamage: return new Color(.94f, .53f, .24f);
                case SkillStat.PoisonDamage: case SkillStat.PoisonResist: return new Color(.68f, .76f, .18f);
                case SkillStat.Armour: case SkillStat.BlockCost: return new Color(.62f, .69f, .76f);
                case SkillStat.HealPower: case SkillStat.AllyBuff: return new Color(.93f, .53f, .72f);
                case SkillStat.CraftSpeed: return new Color(.76f, .56f, .36f);
                case SkillStat.SkillPower: case SkillStat.SkillRecharge: return new Color(.72f, .5f, 1);
                case SkillStat.UltimatePower: return new Color(1, .78f, .3f);
                default: return new Color(.66f, .49f, .88f);
            }
        }

        // Çizgi çizgi simgeler: x1, y1, x2, y2; -1 ile 1 arası, y yukarı
        private static readonly float[] Kilic = { -.6f, -.6f, .7f, .7f, -.55f, -.05f, -.05f, -.55f }, Kalkan2 = { -.6f, .6f, .6f, .6f, .6f, .6f, .5f, -.2f, .5f, -.2f, 0, -.75f, 0, -.75f, -.5f, -.2f, -.5f, -.2f, -.6f, .6f },
            Kalp = { 0, -.7f, .7f, .1f, .7f, .1f, .38f, .6f, .38f, .6f, 0, .25f, 0, .25f, -.38f, .6f, -.38f, .6f, -.7f, .1f, -.7f, .1f, 0, -.7f }, SimsekSimge = { .25f, .75f, -.35f, 0, -.35f, 0, .3f, .05f, .3f, .05f, -.25f, -.75f },
            Hiz = { -.6f, .5f, -.1f, 0, -.1f, 0, -.6f, -.5f, .05f, .5f, .55f, 0, .55f, 0, .05f, -.5f }, Damla = { 0, .75f, .5f, -.15f, .5f, -.15f, .25f, -.65f, .25f, -.65f, -.25f, -.65f, -.25f, -.65f, -.5f, -.15f, -.5f, -.15f, 0, .75f },
            Arti = { 0, .65f, 0, -.65f, -.65f, 0, .65f, 0 }, Cekic = { 0, .2f, 0, -.75f, -.55f, .45f, .55f, .45f, -.55f, .2f, .55f, .2f, -.55f, .45f, -.55f, .2f, .55f, .45f, .55f, .2f },
            Kapi = { -.6f, .65f, -.6f, -.65f, -.25f, 0, .65f, 0, .3f, .35f, .65f, 0, .3f, -.35f, .65f, 0 }, Yildiz = { 0, .75f, 0, -.75f, -.65f, .38f, .65f, -.38f, -.65f, -.38f, .65f, .38f },
            Ucgen3 = { 0, .65f, .6f, -.45f, .6f, -.45f, -.6f, -.45f, -.6f, -.45f, 0, .65f }, Baklava = { 0, .7f, .5f, 0, .5f, 0, 0, -.7f, 0, -.7f, -.5f, 0, -.5f, 0, 0, .7f }, YaprakSimge = { -.5f, -.6f, .1f, .05f, -.25f, -.3f, -.3f, .4f, -.3f, .4f, .55f, .65f, .55f, .65f, .4f, -.2f, .4f, -.2f, -.25f, -.3f };

        private static float[] Simge(SkillStat s)
        {
            switch (s)
            {
                case SkillStat.Strength: return Ucgen3;
                case SkillStat.Intelligence: return Baklava;
                case SkillStat.MaxHealth: return Kalp;
                case SkillStat.MaxStamina: case SkillStat.StaminaRegen: case SkillStat.StaminaDamage: case SkillStat.LightningResist: return SimsekSimge;
                case SkillStat.Dexterity: case SkillStat.AttackSpeed: case SkillStat.CastSpeed: case SkillStat.MoveSpeed: case SkillStat.DodgeDistance: return Hiz;
                case SkillStat.MeleeDamage: case SkillStat.ProjectileDamage: case SkillStat.FinisherDamage: return Kilic;
                case SkillStat.MaxMana: case SkillStat.PoisonDamage: case SkillStat.PoisonResist: return Damla;
                case SkillStat.Armour: case SkillStat.BlockCost: return Kalkan2;
                case SkillStat.HealPower: case SkillStat.AllyBuff: return Arti;
                case SkillStat.CraftSpeed: return Cekic;
                case SkillStat.SkillRecharge: return Hiz;
                case SkillStat.ExtractionSpeed: return Kapi;
                case SkillStat.GatherSpeed: return YaprakSimge;
                default: return Yildiz;
            }
        }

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

        private static float NodeYari(SkillNodeKind k) => k == SkillNodeKind.Keystone ? .36f : k == SkillNodeKind.Notable ? .21f : k == SkillNodeKind.Start ? .19f : k == SkillNodeKind.Gate ? .17f : .115f;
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
            _agMat.SetPass(0); GL.PushMatrix(); GL.LoadPixelMatrix(0, Screen.width, Screen.height, 0); GL.Begin(GL.TRIANGLES);
        }

        private void AgacCiz(SkillBuild b)
        {
            IReadOnlyList<SkillNode> dugum = _yetenek.Tree.Nodes; bool yeter = _agYol.Count <= b.Free;
            CizimAc();
            Vector2 orta = AgacEkran(0, 0) * _ol; float birim = _agOlcek * _ol;

            // seçili karakterin dilimi hafifçe aydınlık
            for (int i = 0; i < 12; i++)
            {
                int m = _yetenek.Tree.SectorCount; float g = 2 * Mathf.PI / m, a0 = (b.Sector - .5f + i / 12f) * g, a1 = (b.Sector - .5f + (i + 1) / 12f) * g, R = (float)(SkillTree.Radius + .4) * birim;
                GL.Color(new Color(.95f, .75f, .4f, .10f)); Nokta3(orta); GL.Color(new Color(.95f, .75f, .4f, 0));
                Nokta3(orta + new Vector2(Mathf.Sin(a0), -Mathf.Cos(a0)) * R); Nokta3(orta + new Vector2(Mathf.Sin(a1), -Mathf.Cos(a1)) * R);
            }

            foreach (SkillNode n in dugum)
                foreach (int l in n.Links)
                {
                    if (l < n.Id) continue;
                    bool nv = b.Has(n.Id), lv = b.Has(l), yol = _agYol.Contains(n.Id) && (_agYol.Contains(l) || lv) || _agYol.Contains(l) && nv;
                    GL.Color(nv && lv ? AgAltin : yol ? yeter ? Color.white : AgYetmez : AgHat);
                    Cizgi(AgacEkran(n) * _ol, AgacEkran(dugum[l]) * _ol, (nv && lv ? .07f : yol ? .055f : .032f) * birim + .6f);
                }

            var ekran = new Rect(-60, -60, Screen.width + 120, Screen.height + 120);
            foreach (SkillNode n in dugum)
            {
                Vector2 o = AgacEkran(n) * _ol; if (!ekran.Contains(o)) continue;
                bool var = b.Has(n.Id), yol = _agYol.Contains(n.Id), yakin = false; float r = NodeYari(n.Kind) * birim; int k = r > 16 ? 28 : r > 6 ? 18 : 10;
                if (!var) foreach (int l in n.Links) yakin |= b.Has(l);
                Color c = n.Kind == SkillNodeKind.Start ? AgAltin : OzellikRenk(n.Effects[0].Stat);
                if (var) { GL.Color(new Color(1, .82f, .45f, .16f)); Halka2(o, 0, r * 1.75f, k); }
                GL.Color(yol ? yeter ? Color.white : AgYetmez : var ? AgAltin : yakin ? Kagit : (Color)new Color32(92, 92, 86, 255)); Halka2(o, 0, r, k);
                GL.Color(AgZemin); Halka2(o, 0, r * .84f, k);
                float parlak = var ? 1 : yakin ? .62f : .36f;
                if (n.Kind == SkillNodeKind.Small || n.Kind == SkillNodeKind.Gate || n.Kind == SkillNodeKind.Start) { GL.Color(new Color(c.r * parlak, c.g * parlak, c.b * parlak)); Halka2(o, 0, r * .68f, k); if (n.Kind != SkillNodeKind.Gate) continue; }
                else
                {
                    GL.Color(new Color(c.r * parlak * .38f, c.g * parlak * .38f, c.b * parlak * .38f)); Halka2(o, 0, r * .78f, k);
                    if (n.Kind == SkillNodeKind.Keystone) { GL.Color(new Color(c.r * parlak, c.g * parlak, c.b * parlak)); Halka2(o, r * 1.08f, r * 1.2f, k); }
                }
                if (r < 5) continue;
                float[] s = Simge(n.Effects[0].Stat); GL.Color(n.Kind == SkillNodeKind.Gate ? AgZemin : var ? Color.Lerp(c, Color.white, .55f) : new Color(c.r * (parlak + .25f), c.g * (parlak + .25f), c.b * (parlak + .25f)));
                for (int i = 0; i < s.Length; i += 4) Cizgi(o + new Vector2(s[i], -s[i + 1]) * r * .62f, o + new Vector2(s[i + 2], -s[i + 3]) * r * .62f, Mathf.Max(1.2f, r * .11f));
            }

            // ortadaki karakterin çerçevesi
            float q0 = (float)SkillTree.CentreRadius * birim;
            GL.Color(AgAltin); Halka2(orta, 0, q0, 64); GL.Color(Murekkep); Halka2(orta, 0, q0 * .965f, 64); GL.Color(new Color32(74, 74, 54, 255)); Halka2(orta, 0, q0 * .92f, 64);
            GL.End(); GL.PopMatrix();
        }

        // ------------------------------------------------------------------ ekran
        private void AgacEkrani()
        {
            var tam = new Rect(0, 0, _gen, _yuk); _alan.Add(tam); Event e = Event.current; SkillBuild b = Agacim;
            if (_agOlcek <= 0) _agOlcek = AgacEnAz;
            Kutu(tam, AgZemin);
            if (e.type == EventType.Repaint)
            {
                AgacUstunde(b, e.mousePosition); AgacCiz(b);
                float q = (float)SkillTree.CentreRadius * _agOlcek * .64f; Vector2 o = AgacEkran(0, 0);
                GUI.DrawTextureWithTexCoords(new Rect(o.x - q, o.y - q, q * 2, q * 2), _c.Yuzler, new Rect(_secili / 8f, 0, 1 / 8f, 1));
            }

            // yazıların altı koyu: node'ların üstüne binince de okunsun
            Kutu(new Rect(8, 6, 220, 158), AgPano); Kutu(new Rect(8, _yuk - 82, 492, 76), AgPano);
            SkillTotals t = Gucum;
            Yazi(new Rect(16, 10, 500, 34), _v.Klaslar[_secili].ad, 28, Kagit, TextAnchor.UpperLeft, true);
            Yazi(new Rect(16, 46, 400, 22), "Boş puan: " + b.Free, 18, b.Free > 0 ? AgAltin : Kagit, TextAnchor.UpperLeft, true);
            Yazi(new Rect(16, 70, 400, 20), "Harcanan: " + b.Spent, 14, Kagit);
            for (int i = 0; i < 3; i++) Yazi(new Rect(16, 98 + i * 21, 300, 20), OzellikAd[i] + ": " + Miktar((SkillStat)i, t[(SkillStat)i], false), 15, Color.Lerp(OzellikRenk((SkillStat)i), Color.white, .35f), TextAnchor.UpperLeft, true);
            ToplamYaz(t);

            if (Dugme(new Rect(16, _yuk - 48, 130, 36), "Kapat (P)")) AgacAcKapa();
            if (Dugme(new Rect(154, _yuk - 48, 150, 36), "Hepsini geri al")) AgacKomut(SkillAction.RefundAll);
            if (Dugme(new Rect(312, _yuk - 48, 180, 36), "+" + yetenekAyari.Skills.TrialPoints + " puan (deneme)")) AgacKomut(SkillAction.GrantTrialPoints);
            Yazi(new Rect(16, _yuk - 76, 700, 20), "Sol tık: al (yolu da alır)   Sağ tık: geri al   Sürükle: gez   Tekerlek: yakınlaş   F1-F8: karakter", 13, Kagit);
            if (_agUst >= 0 && !_agSurukle && e.type == EventType.Repaint) AgacIpucu(b, e.mousePosition);
            AgacFare(e, b);
        }

        private void AgacUstunde(SkillBuild b, Vector2 fare)
        {
            int yeni = -1; float en = float.MaxValue;
            if (!_agSurukle && fare.y < _yuk - 80)
                foreach (SkillNode n in _yetenek.Tree.Nodes)
                {
                    float d = (AgacEkran(n) - fare).magnitude;
                    if (d < Mathf.Max(7, NodeYari(n.Kind) * _agOlcek * 1.15f) && d < en) { en = d; yeni = n.Id; }
                }
            _agUst = yeni; _agYol.Clear();
            if (yeni >= 0) foreach (int i in b.PathTo(yeni)) _agYol.Add(i);
        }

        private void AgacFare(Event e, SkillBuild b)
        {
            switch (e.type)
            {
                case EventType.ScrollWheel:
                    Vector2 o = e.mousePosition - AgacEkran(0, 0); float once = _agOlcek;
                    _agOlcek = Mathf.Clamp(_agOlcek * (e.delta.y > 0 ? .87f : 1.15f), AgacEnAz, 150);
                    _agKay += o * (1 - _agOlcek / once); AgacSinirla(); e.Use(); break; // imlecin altındaki yer yerinde kalır
                case EventType.MouseDown: _agBas = e.mousePosition; _agSurukle = false; e.Use(); break;
                case EventType.MouseDrag:
                    if (!_agSurukle && (e.mousePosition - _agBas).magnitude < 6) break;
                    if (!_agSurukle) { _agSurukle = true; _agKay += e.mousePosition - _agBas; } else _agKay += e.delta;
                    AgacSinirla(); e.Use(); break;
                case EventType.MouseUp:
                    if (_agSurukle) { _agSurukle = false; e.Use(); break; }
                    AgacUstunde(b, e.mousePosition);
                    if (_agUst >= 0) AgacKomut(e.button == 1 ? SkillAction.Refund : SkillAction.Take, _agUst);
                    e.Use(); break;
            }
        }

        private void AgacSinirla()
        {
            float r = (float)SkillTree.Radius * _agOlcek;
            _agKay.x = Mathf.Clamp(_agKay.x, -r, r); _agKay.y = Mathf.Clamp(_agKay.y, -r, r);
        }

        private void ToplamYaz(SkillTotals t)
        {
            int satir = 0; for (int i = 3; i < SkillRules.StatCount; i++) if (Math.Abs(t[(SkillStat)i]) >= .05) satir++;
            float x = _gen - 316, y = 10; Kutu(new Rect(x - 8, 6, 316, 56 + satir * 18), AgPano); Yazi(new Rect(x, y, 300, 22), "Toplam (seviye pasifi dahil)", 17, Altin, TextAnchor.UpperLeft, true); y += 26;
            for (int i = 3; i < SkillRules.StatCount; i++)
            {
                var s = (SkillStat)i; double v = t[s]; if (Math.Abs(v) < .05) continue;
                SkillUse u = SkillRules.Use(s, t.Style);
                Yazi(new Rect(x, y, 310, 18), Miktar(s, v) + "  " + OzellikAd[i] + (u == SkillUse.Active ? "" : " *"), 13, v < 0 ? AgYetmez : u == SkillUse.Active ? Kagit : new Color(.6f, .58f, .52f)); y += 18;
            }
            Yazi(new Rect(x, y + 4, 310, 18), "* şu an bu karaktere etkisi yok", 12, new Color(.6f, .58f, .52f));
        }

        private void AgacIpucu(SkillBuild b, Vector2 fare)
        {
            SkillNode n = _yetenek.Tree.Nodes[_agUst]; var satir = new List<(string, int, Color, bool)>();
            var soluk = new Color(.66f, .63f, .56f);
            if (n.Kind == SkillNodeKind.Start)
            {
                int klas = yetenekAyari.Skills.Classes[n.Sector].Class;
                satir.Add((_v.Klaslar[klas].ad, 18, AgAltin, true)); satir.Add((klas == _secili ? "Buradan başlarsın" : "Bu karakterin başlangıcı, buradan geçilmez", 13, soluk, false));
            }
            else
            {
                bool var = b.Has(n.Id); int bedel = _agYol.Count;
                satir.Add((n.Name.Length > 0 ? n.Name : OzellikAd[(int)n.Effects[0].Stat], 18, AgAltin, true)); satir.Add((TurAd(n.Kind), 13, soluk, false));
                foreach (SkillAmount a in n.Effects) satir.Add((Miktar(a.Stat, a.Value) + "  " + OzellikAd[(int)a.Stat] + (a.Value < 0 ? "" : DurumNotu(SkillRules.Use(a.Stat, b.Totals.Style))), 15, a.Value < 0 ? AgYetmez : Kagit, false));
                satir.Add(var ? (b.CanRefund(n.Id) ? "Alındı. Sağ tıkla geri al" : "Alındı. Geri almak için önce buna bağlı olanları geri al", 13, AgAltin, false)
                    : (bedel <= b.Free ? "Bedel: " + bedel + " puan" : "Bedel: " + bedel + " puan, sende " + b.Free + " var", 13, bedel <= b.Free ? Color.white : AgYetmez, false));
            }
            float w = 0, h = 14; foreach (var s in satir) { _st.fontSize = s.Item2; _st.fontStyle = s.Item4 ? FontStyle.Bold : FontStyle.Normal; w = Mathf.Max(w, _st.CalcSize(new GUIContent(s.Item1)).x); h += s.Item2 + 6; }
            var r = new Rect(Mathf.Min(fare.x + 18, _gen - w - 32), Mathf.Min(fare.y + 14, _yuk - h - 8), w + 24, h);
            Kutu(r, new Color(.07f, .06f, .05f, .96f)); Cerceve(r, n.Kind == SkillNodeKind.Keystone ? Turuncu : Kagit, 1.5f);
            float y = r.y + 7; foreach (var s in satir) { Yazi(new Rect(r.x + 12, y, w, s.Item2 + 4), s.Item1, s.Item2, s.Item3, TextAnchor.UpperLeft, s.Item4); y += s.Item2 + 6; }
        }

        // ------------------------------------------------------------------ editör denemesi: "yetenek <komut>"
        private string YetenekDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
            switch (p[1])
            {
                case "ac": AgacAcKapa(); break;
                case "puan": AgacKomut(SkillAction.GrantTrialPoints); break;
                case "al": AgacKomut(SkillAction.Take, (int)S(2)); break;
                case "geri": AgacKomut(SkillAction.Refund, (int)S(2)); break;
                case "sifirla": AgacKomut(SkillAction.RefundAll); break;
                case "bak": _agOlcek = S(2); _agKay = new Vector2(-S(3), S(4)) * _agOlcek; break; // birim başına piksel, ağaçtaki yer
                case "bul":
                    string ad = string.Join(" ", p, 2, p.Length - 2);
                    foreach (SkillNode n in _yetenek.Tree.Nodes) if (n.Name == ad) return $"{ad}: {n.Id}, yer {n.X:0.0} {n.Y:0.0}, bedel {Agacim.PathTo(n.Id).Count}";
                    return ad + " yok";
            }
            SkillTotals t = Gucum; var s = new List<string>();
            for (int i = 0; i < SkillRules.StatCount; i++) if (t[(SkillStat)i] != 0) s.Add((SkillStat)i + " " + t[(SkillStat)i].ToString("0.#", CultureInfo.InvariantCulture));
            return $"{_v.Klaslar[Agacim.Class].ad} puan {Agacim.Free}/{Agacim.Points}, can {Benim.Health:0.#}/{_sim.MaxHealth(Ben):0.#}, hız {_sim.MoveScale(Ben):0.###}: {string.Join(", ", s)}";
        }
    }
}
