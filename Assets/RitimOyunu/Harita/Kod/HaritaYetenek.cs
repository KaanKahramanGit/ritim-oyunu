using System;
using System.Collections.Generic;
using System.Globalization;
using RitimOyunu.Game.Online.Sim;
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
        private int _agUst = -1, _agDilim; private readonly HashSet<int> _agYol = new HashSet<int>();

        private SkillBuild Agacim => _yetenek.Build(Ben);
        /// <summary>Bütün ekranı kaplayan bir sayfa açık; karakter yürümez, saldırmaz, inşa etmez.</summary>
        private bool SayfaAcik => _harita || _agac || _cantaAcik || _ekran != Ekranlar.Oyun;
        private float AgacEnAz => (_yuk - 70) / (2 * (float)SkillTree.Radius + 1);
        /// <summary>Atanın patlama, dalga ve gaz yarıçapının çarpanı.</summary>
        private float Alan(int kim) => (float)_sim.Fighters[kim].Stats.AreaSize;

        // ------------------------------------------------------------------ kurallarla bağ
        private void YetenekKur()
        {
            if (!yetenekAyari) { Debug.LogError("Harita: yetenek ayar dosyası bağlı değil, başlangıç değerleri kullanılıyor"); yetenekAyari = ScriptableObject.CreateInstance<SkillTuning>(); }
            _yetenek = new SkillSim(yetenekAyari.Skills); _yetenek.AddPlayer(_secili); foreach (Rakip r in _otekiler) _yetenek.AddPlayer(r.Klas);
            BeceriKur();
        }

        private void YetenekSil() => AgacGorselSil();

        private void AgacKomut(SkillAction ne, int deger = 0) { if (_yetenek != null && _yetenek.Submit(new SkillCommand(_yetenek.Tick, Ben, ne, deger))) KareYaz(InputKind.Skill, (int)ne, deger); }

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
            _harita = false; _agOlcek = 0; _agKay = Vector2.zero; // 0: açılınca kendi dalını göster
            SaldiriBirak(); BlokBirak();
        }

        // ------------------------------------------------------------------ yazılar
        // SkillStat sırasıyla
        private static readonly string[] OzellikAd =
        {
            "Güç (STR)", "Çeviklik (DEX)", "Zekâ (INT)", "Can", "Stamina", "Mana", "Stamina dolma hızı", "Saldırı hızı", "Büyü hızı",
            "Hareket hızı", "Yakın dövüş hasarı", "Ok hasarı", "Büyü ve davul hasarı", "Zehir hasarı", "Bitirici vuruş hasarı",
            "Rakibin stamina kaybı", "Etki alanı", "Zırh (hasar azaltma)", "Zehir direnci", "Ateş direnci", "Soğuk direnci", "Yıldırım direnci",
            "Blokta stamina tasarrufu", "Kaçınma mesafesi", "Can basma gücü", "Dostlara güçlendirme", "Çıkış (extraction) hızı", "Craft ve inşa hızı", "Kaynak toplama hızı",
            "Yetenek gücü (1-4)", "Yetenek bekleme hızı", "Ulti gücü"
        };

        private static string Miktar(SkillStat s, double v, bool isaret = true)
        {
            string n = Math.Abs(v).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
            return (v < 0 ? "-" : isaret ? "+" : "") + (SkillRules.IsFlat(s) ? "" : "%") + n;
        }

        /// <summary>Özelliğin bu karaktere nasıl işlediği. Hiçbiri boşa gitmez: başka türün hasarı payıyla, zehir darbeye bulaşarak.</summary>
        private string IsleyisNotu(SkillStat s, AttackStyle tur)
        {
            string pay = Miktar(SkillStat.Armour, yetenekAyari.Skills.OtherStyleShare, false);
            if (s == SkillStat.PoisonDamage) return tur == AttackStyle.Poison ? "" : "Her vuruşun ayrıca zehirler: hasarının bu kadarı " + Say(dovusAyari.Combat.VenomTime) + " sn'de işler";
            if (s == SkillStat.CastSpeed && !SkillRules.IsCaster(tur) || s == SkillStat.AttackSpeed && SkillRules.IsCaster(tur)) return "Saldırı hızına " + pay + " payla işler";
            if (SkillRules.IsShared(s, tur)) return "Vuruşlarına " + pay + " payla işler";
            return s == SkillStat.FinisherDamage ? "Kırılmış rakibe her türlü hasarın artar" : "";
        }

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

        // ------------------------------------------------------------------ ekran
        private void AgacEkrani()
        {
            var tam = new Rect(0, 0, _gen, _yuk); _alan.Add(tam); Event e = Event.current; SkillBuild b = Agacim;
            if (_agOlcek <= 0 || _agDilim != b.Sector) AgacDilime(b.Sector); // karakter değişince onun dalına döner
            Kutu(tam, AgZemin);
            if (e.type == EventType.Repaint)
            {
                float oran = Mathf.Max(_gen / 1920, _yuk / 1080) * 1.3f, w = 1920 * oran, h = 1080 * oran, sinir = (float)SkillTree.Radius * _agOlcek; // arka plan ağaçtan yavaş kayar: derinlik
                GUI.DrawTexture(new Rect((_gen - w) / 2 + _agKay.x / sinir * (w - _gen) * .5f, (_yuk - h) / 2 + _agKay.y / sinir * (h - _yuk) * .5f, w, h), _c.AgacZemin);
                Kutu(tam, new Color(.02f, .03f, .04f, .35f));
                AgacUstunde(b, e.mousePosition); AgacCiz(b); AgacAdlari(b);
            }

            // yazıların altı koyu: node'ların üstüne binince de okunsun
            Kutu(new Rect(8, 6, 232, 158), AgPano); Cerceve(new Rect(8, 6, 232, 158), Alfa(Altin, .35f), 1); Kutu(new Rect(8, _yuk - 82, 620, 76), AgPano); Cerceve(new Rect(8, _yuk - 82, 620, 76), Alfa(Altin, .35f), 1);
            SkillTotals t = Gucum;
            Yazi(new Rect(16, 10, 500, 34), _v.Klaslar[_secili].ad, 28, Kagit, TextAnchor.UpperLeft, true);
            Yazi(new Rect(16, 46, 400, 22), "Boş puan: " + b.Free, 18, b.Free > 0 ? AgAltin : Kagit, TextAnchor.UpperLeft, true);
            Yazi(new Rect(16, 70, 400, 20), "Harcanan: " + b.Spent, 14, Kagit);
            for (int i = 0; i < 3; i++) { OzellikSimge(new Rect(16, 97 + i * 21, 20, 20), (SkillStat)i); Yazi(new Rect(42, 98 + i * 21, 300, 20), OzellikAd[i] + ": " + Miktar((SkillStat)i, t[(SkillStat)i], false), 15, Color.Lerp(OzellikRenk((SkillStat)i), Color.white, .35f), TextAnchor.UpperLeft, true); }
            ToplamYaz(t);

            bool butun = _agOlcek < AgacEnAz * 1.2f;
            if (Dugme(new Rect(16, _yuk - 48, 110, 36), "Kapat (P)")) AgacAcKapa();
            if (Dugme(new Rect(132, _yuk - 48, 140, 36), butun ? "Kendi dalım" : "Bütün ağaç")) { if (butun) AgacDilime(b.Sector); else { _agOlcek = AgacEnAz; _agKay = Vector2.zero; } }
            if (Dugme(new Rect(278, _yuk - 48, 140, 36), "Hepsini geri al")) AgacKomut(SkillAction.RefundAll);
            if (Dugme(new Rect(424, _yuk - 48, 180, 36), "+" + yetenekAyari.Skills.TrialPoints + " puan (deneme)")) AgacKomut(SkillAction.GrantTrialPoints);
            Yazi(new Rect(16, _yuk - 76, 700, 20), "Sol tık: al (yolu da alır)   Sağ tık: geri al   Sürükle: gez   Tekerlek: yakınlaş   F1-F11: karakter", 13, Kagit);
            if (_agUst >= 0 && !_agSurukle && e.type == EventType.Repaint) AgacIpucu(b, e.mousePosition);
            AgacFare(e, b);
        }

        /// <summary>Ortadaki portre ile karakterin kendi dalı birlikte görünsün.</summary>
        private void AgacDilime(int dilim)
        {
            _agDilim = dilim; float a = dilim * 2 * Mathf.PI / _yetenek.Tree.SectorCount; _agOlcek = Mathf.Max(AgacEnAz, _yuk / 13);
            _agKay = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (5.2f * _agOlcek);
        }

        private void OzellikSimge(Rect r, SkillStat s) { if (Event.current.type == EventType.Repaint) GUI.DrawTextureWithTexCoords(r, _c.AgacGorsel, OzellikUv(s)); }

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
                    _agOlcek = Mathf.Clamp(_agOlcek * (e.delta.y > 0 ? .87f : 1.15f), AgacEnAz, 190);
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
            float x = _gen - 316, y = 10; var r = new Rect(x - 8, 6, 316, 104 + satir * 20); Kutu(r, AgPano); Cerceve(r, Alfa(Altin, .35f), 1);
            // vuruşların bütün paylar eklendikten sonraki hâli
            Yazi(new Rect(x, y, 300, 22), "Vuruşların", 17, Altin, TextAnchor.UpperLeft, true); y += 24;
            string zehir = t.VenomBonus >= .05 ? ", ayrıca " + Miktar(SkillStat.PoisonDamage, t.VenomBonus, false) + " zehir" : "";
            Yazi(new Rect(x, y, 310, 18), "Hasar " + Miktar(SkillStat.MeleeDamage, t.DamageBonus(Benim.Weapon != null ? AttackStyle.Melee : t.Style)) + zehir, 14, zehir.Length > 0 ? new Color(.8f, .9f, .4f) : Color.white); y += 19;
            Yazi(new Rect(x, y, 310, 18), "Hız " + Miktar(SkillStat.AttackSpeed, t.SpeedBonus), 14, Color.white); y += 24;
            Yazi(new Rect(x, y, 300, 22), "Toplam (seviye pasifi dahil)", 15, Altin, TextAnchor.UpperLeft, true); y += 22;
            for (int i = 3; i < SkillRules.StatCount; i++)
            {
                var s = (SkillStat)i; double v = t[s]; if (Math.Abs(v) < .05) continue;
                OzellikSimge(new Rect(x, y, 18, 18), s); Yazi(new Rect(x + 24, y, 290, 18), Miktar(s, v) + "  " + OzellikAd[i], 13, v < 0 ? AgYetmez : Kagit); y += 20;
            }
        }

        private void AgacIpucu(SkillBuild b, Vector2 fare)
        {
            SkillNode n = _yetenek.Tree.Nodes[_agUst]; var satir = new List<(string, int, Color, bool)>();
            var soluk = new Color(.66f, .63f, .56f);
            if (n.Kind == SkillNodeKind.Start)
            {
                int klas = yetenekAyari.Skills.Classes[n.Sector].Class;
                bool konuk = n.Sector == b.Sector && klas != _secili; // kendi dalı henüz tasarlanmadı
                satir.Add((_v.Klaslar[konuk ? _secili : klas].ad, 18, AgAltin, true)); satir.Add((konuk ? "Şimdilik " + _v.Klaslar[klas].ad + " ile aynı daldan başlarsın" : klas == _secili ? "Buradan başlarsın" : "Bu karakterin başlangıcı, buradan geçilmez", 13, soluk, false));
            }
            else
            {
                bool var = b.Has(n.Id); int bedel = _agYol.Count;
                satir.Add((n.Name.Length > 0 ? n.Name : OzellikAd[(int)n.Effects[0].Stat], 18, AgAltin, true)); satir.Add((TurAd(n.Kind), 13, soluk, false));
                foreach (SkillAmount a in n.Effects) satir.Add((Miktar(a.Stat, a.Value) + "  " + OzellikAd[(int)a.Stat], 15, a.Value < 0 ? AgYetmez : Kagit, false));
                foreach (SkillAmount a in n.Effects) { string not = IsleyisNotu(a.Stat, b.Totals.Style); if (not.Length > 0) satir.Add((not, 12, new Color(.72f, .8f, .55f), false)); }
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
