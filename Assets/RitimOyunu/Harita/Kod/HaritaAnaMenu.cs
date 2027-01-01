using System;
using System.Collections;
using System.Collections.Generic;
using RitimOyunu.Game.Skill.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Yükleme ekranı, ana menü, karakter seçme, tuş listesi ve Esc menüsü. Ayarlar HaritaAyar.cs dosyasında. Ana menüde dünya henüz
    /// başlamamıştır; Esc menüsünde ise durmaz, çünkü oyun çevrim içi olacak.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum Ekranlar { Yukleme, Film, AnaMenu, Oyun, EscMenu, Sonuc }
        private enum Sayfalar { Kok, Lobi, Karakter, Ayarlar, Nasil, Online, AnaMenuOnay, CikisOnay }

        // Oyunun adı seçilince yalnız burası değişecek.
        private const string OyunAdi = "Adsız Oyun", OyunAlti = "Köyünü kur, avlan, canlı çık";
        private const string KarakterKaydi = AyarOn + "Karakter";

        private Ekranlar _ekran; private Sayfalar _sayfa;
        private bool _hazir, _sergiIste; private Coroutine _acilis;
        private Texture2D _yukResim, _menuResim;
        private float _yukOran; private string _yukYazi = "", _yukHata = ""; private int _yukIpucu;
        private int _menuSec, _menuSay, _menuSayi; private bool _menuBas; private Vector2 _menuFare;

        /// <summary>Dünya yüklendi; deneme komutları çalışabilir.</summary>
        public bool Hazir => _hazir;
        private bool DunyaAcik => _hazir && (_ekran == Ekranlar.Oyun || _ekran == Ekranlar.EscMenu);

        private static readonly string[] YukIpuclari =
        {
            "Çalıya giren görünmez olur. Saldırınca, vurulunca ya da savaştayken görünür.",
            "Saldırının hazırlığında sağ tık vuruşu iptal eder. Karşındaki bunu bilmez.",
            "Ağır saldırı için sol tıkı basılı tut. Daralan halka kapanınca vurur.",
            "Başka karakterin dalına geçebilirsin: zehir alan Suikastçı'nın her vuruşu zehirler.",
            "Deneme alanında vurduğun yaratıklar R ile baştan kurulur.",
            "Yerdeki kızıl alan dolunca vurur: alandan çık ya da tam o anda dash at.",
            "Yaratıkların bıraktığı sarı ışık toplarının üstünden geç: seviye onlarla atlanır.",
            "Dikenli seni görüp kaçarsa sürüsünü köyüne getirir. Kaçmadan kes.",
            "Ağacı kesince yeri boşalır, oraya bina kurabilirsin. Devrilen ağacın altında durma.",
            "Aldığın her yetenek puanını istediğin zaman bedava geri verebilirsin."
        };

        // ------------------------------------------------------------------ yükleme
        // Büyük dokular arka planda okunur; oyunun geri kalanı bunları hazır bulur.
        private static readonly string[] OnYuk =
        {
            "AtlasNesne", "AtlasAgac", "AtlasYaratik", "AtlasYaratikYuru", "AtlasEfekt", "AtlasYapi", "AtlasBolge1", "AtlasBolge2", "AtlasBolge3", "AtlasBolge4",
            "AtlasSavasci", "AtlasKoruyucu", "AtlasSuikastci", "AtlasAvci", "AtlasBuyucu", "AtlasDavulcu", "AtlasSimyaci", "AtlasUsta", "AtlasKahin", "AtlasAraf", "AtlasArafSeytan", "AtlasArafMelek",
            "AtlasBeceriSavasci", "AtlasBeceriKoruyucu", "AtlasBeceriSuikastci", "AtlasBeceriAvci", "AtlasBeceriBuyucu", "AtlasBeceriDavulcu", "AtlasBeceriSimyaci", "AtlasBeceriUsta", "AtlasBeceriKahin", "AtlasBeceriAraf", "AtlasBeceriArafSeytan", "AtlasBeceriArafMelek", "AtlasEfektEk", "AtlasKol",
            "AgacGorsel", "KucukHarita", "BeceriSimge", "Portreler", "PortreEk", "BeceriSimgeEk", "AgacZemin", "Simgeler", "Yuzler", "Inventory", "Arsenal", "Equipment", "MenuResim"
        };

        private IEnumerator Acilis()
        {
            _yukResim = Resources.Load<Texture2D>("Harita/YukleResim"); _yukIpucu = UnityEngine.Random.Range(0, YukIpuclari.Length);
            _yukOran = 0; _yukYazi = "Çizimler açılıyor"; _yukHata = "";
            yield return null; yield return null; // ekran önce görünsün
            var istek = new ResourceRequest[OnYuk.Length]; for (int i = 0; i < istek.Length; i++) istek[i] = Resources.LoadAsync<Texture2D>("Harita/" + OnYuk[i]);
            while (true)
            {
                float t = 0; bool bitti = true; foreach (ResourceRequest r in istek) { t += r.progress; bitti &= r.isDone; }
                _yukOran = .55f * t / istek.Length; if (bitti) break; yield return null;
            }
            (string yazi, Action ne)[] asama =
            {
                ("Harita okunuyor", () => { _v = HaritaVeri.Yukle(); KoyKur(); }),
                ("Arazi çiziliyor", () => { _c = new HaritaCizim(_v, transform); _c.KlasSec(_secili); Basla(); SisIsle(); GorGuncelle(); }),
                ("Dövüş ve yaratıklar hazırlanıyor", () => { DovusKur(); EsyaKur(); YaratikKur(); KampKur(); }),
                ("Orman dikiliyor", AgacKur),
                ("Yetenek ağacı kuruluyor", YetenekKur),
                ("Bölgeler ve yapılar yerleşiyor", SergiVeBolgeKur)
            };
            for (int i = 0; i < asama.Length; i++)
            {
                _yukYazi = asama[i].yazi; _yukOran = .55f + .45f * i / asama.Length; yield return null; yield return null;
                try { asama[i].ne(); }
                catch (Exception e) { Debug.LogException(e); _yukHata = "Yükleme durdu: " + asama[i].yazi.ToLower(new System.Globalization.CultureInfo("tr-TR")); yield break; }
            }
            _yukOran = 1; yield return null;
            _menuResim = Resources.Load<Texture2D>("Harita/MenuResim"); _hazir = true; _acilis = null; if (_sergiIste) _filmOynadi = true; FilmYaDaMenu();
            if (_yukResim) { Resources.UnloadAsset(_yukResim); _yukResim = null; }
            if (_sergiIste) { _sergiIste = false; OyunaGir(false); SergiGit(); }
        }

        // ------------------------------------------------------------------ ekranlar arası geçiş
        private void OyunaGir(bool kamp)
        {
            _ekran = Ekranlar.Oyun; _sayfa = Sayfalar.Kok; kamera.cullingMask = ~0; _sonMini = -1;
            FilmSil(); if (_menuResim) { Resources.UnloadAsset(_menuResim); _menuResim = null; }
            if (kamp) KampGit();
            else if (_mac) Mesaj("Maç başladı: base’ini kur, güçlen ve canlı çık. Ölürsen üstündekiler kaybolur", 9);
            else Mesaj((_sisYok ? "Test modu: bütün harita açık. M haritadan ışınlar, " : "Etrafı gez, sis açılsın. ") + "N kampa götürür, Esc menüyü açar", 9);
        }

        private void EscMenuAc()
        {
            SaldiriBirak(); BlokBirak(); AracBirak(); _fTus = _kosTus = false;
            _ekran = Ekranlar.EscMenu; _sayfa = Sayfalar.Kok; _menuSec = 0; _menuBas = false; Cal(_sesTik, .5f);
        }

        private void EscMenuKapat() { _ekran = Ekranlar.Oyun; _sayfa = Sayfalar.Kok; Cal(_sesTik, .5f); }

        /// <summary>Koşu biter: sahne baştan kurulur, böylece hiçbir şey eski koşudan kalmaz.</summary>
        private void AnaMenuyeDon()
        {
            Scene s = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(s.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(s.buildIndex);
#endif
        }

        private static void OyundanCik()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SayfaSec(Sayfalar s) { if (_sayfa == Sayfalar.Online && s != Sayfalar.Online) OnlineVazgec(); _menuNot = ""; _sayfa = s; _menuSec = 0; _menuBas = false; if (s == Sayfalar.Ayarlar) CozunurlukOku(); }
        private void Geri()
        {
            Cal(_sesTik, .5f);
            if (_sayfa != Sayfalar.Kok) SayfaSec(Sayfalar.Kok); else if (_ekran == Ekranlar.EscMenu) EscMenuKapat();
        }

        /// <summary>Menü açıkken tuşlar oyuna değil menüye gider.</summary>
        private void MenuGirdi()
        {
            Keyboard k = Keyboard.current; if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { Geri(); return; }
            bool yazi = _yaziyor && _sayfa == Sayfalar.Online; // oda kodu yazılırken harfler menüyü gezdirmesin
            int d = (k.downArrowKey.wasPressedThisFrame || !yazi && k.sKey.wasPressedThisFrame ? 1 : 0) - (k.upArrowKey.wasPressedThisFrame || !yazi && k.wKey.wasPressedThisFrame ? 1 : 0);
            if (d != 0 && _menuSayi > 0) { _menuSec = (_menuSec + d + _menuSayi) % _menuSayi; Cal(_sesTik, .25f); }
            if (!k.enterKey.wasPressedThisFrame && !k.numpadEnterKey.wasPressedThisFrame) return;
            if (yazi) OdayaKatil(); else _menuBas = true;
        }

        // ------------------------------------------------------------------ parçalar
        private static readonly Color MenuZemin = new Color(.045f, .043f, .05f, 1);

        private void Resim(Texture t) { if (t) GUI.DrawTexture(new Rect(0, 0, _gen, _yuk), t, ScaleMode.ScaleAndCrop); }

        /// <summary>Soldan sağa eriyen karartı: üstündeki yazılar resmin önünde okunur.</summary>
        private void SolKaranlik(float en, float guc) => Eriyen(new Rect(0, 0, en, _yuk), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, guc));
        private void Eriyen(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, _eriyen); GUI.color = Color.white; }

        /// <summary>Satıra sığmayan yazı alta geçer. Kapladığı yüksekliği döndürür.</summary>
        private float Paragraf(float x, float y, float en, string m, int boy, Color renk)
        {
            _st.wordWrap = true; _st.fontSize = boy; _st.fontStyle = FontStyle.Normal; float h = _st.CalcHeight(new GUIContent(m), en);
            Yazi(new Rect(x, y, en, h), m, boy, renk); _st.wordWrap = false; return h;
        }

        /// <summary>Fareyle, ok tuşlarıyla ve Enter ile seçilen menü satırı.</summary>
        private bool MenuSatiri(ref float y, string m, float x = 70, float en = 360, int boy = 27, Color? renk = null)
        {
            int no = _menuSay++; var r = new Rect(x, y, en, boy + 20); y += r.height + 4; Event e = Event.current;
            if (e.type == EventType.Repaint && r.Contains(e.mousePosition) && (e.mousePosition - _menuFare).sqrMagnitude > .5f && _menuSec != no) { _menuSec = no; Cal(_sesTik, .25f); }
            bool sec = _menuSec == no;
            if (sec) { Eriyen(new Rect(r.x - 14, r.y, en, r.height), new Color(Turuncu.r, Turuncu.g, Turuncu.b, .42f)); Kutu(new Rect(r.x - 14, r.y, 5, r.height), Turuncu); }
            Yazi(new Rect(r.x + (sec ? 8 : 0), r.y, en, r.height), m, boy, sec ? Color.white : renk ?? Kagit, TextAnchor.MiddleLeft, true);
            bool bas = sec && _menuBas && e.type == EventType.Repaint;
            if (bas) _menuBas = false;
            if (!GUI.Button(new Rect(r.x - 14, r.y, en + 14, r.height), GUIContent.none, GUIStyle.none) && !bas) return false;
            Cal(_sesTik, .6f); return true;
        }

        private void SayfaBasi(string baslik, string alt)
        {
            Kutu(new Rect(0, 0, _gen, _yuk), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, _ekran == Ekranlar.AnaMenu ? .86f : .9f));
            Yazi(new Rect(70, 44, _gen - 140, 48), baslik, 38, Altin, TextAnchor.UpperLeft, true); if (alt.Length > 0) Yazi(new Rect(70, 92, _gen - 140, 24), alt, 16, Kagit);
            Kutu(new Rect(70, 124, _gen - 140, 2), new Color(Kagit.r, Kagit.g, Kagit.b, .35f));
        }

        // ------------------------------------------------------------------ çizim
        private void YuklemeEkrani()
        {
            Kutu(new Rect(0, 0, _gen, _yuk), MenuZemin); Resim(_yukResim);
            Kutu(new Rect(0, _yuk - 170, _gen, 170), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, .55f));
            Yazi(new Rect(70, _yuk - 156, _gen - 140, 34), _yukHata.Length > 0 ? _yukHata : YukIpuclari[_yukIpucu], 19, _yukHata.Length > 0 ? AgYetmez : Kagit, TextAnchor.UpperLeft);
            var r = new Rect(70, _yuk - 84, _gen - 140, 12); Kutu(r, Murekkep); Kutu(new Rect(r.x + 2, r.y + 2, (r.width - 4) * _yukOran, r.height - 4), Turuncu);
            Yazi(new Rect(70, _yuk - 64, 500, 24), _yukYazi, 16, Altin); Yazi(new Rect(r.xMax - 100, _yuk - 64, 100, 24), "%" + Mathf.RoundToInt(_yukOran * 100), 16, Altin, TextAnchor.UpperRight);
            if (_yukHata.Length > 0 && Dugme(new Rect(_gen - 230, _yuk - 160, 160, 38), "Çıkış")) OyundanCik();
        }

        /// <summary>Ana menü ve Esc menüsü.</summary>
        private void MenuEkrani()
        {
            bool ana = _ekran == Ekranlar.AnaMenu; _menuSay = 0;
            if (ana) { Kutu(new Rect(0, 0, _gen, _yuk), MenuZemin); MenuArkasi(); }
            switch (_sayfa)
            {
                case Sayfalar.Lobi: LobiSayfasi(); break;
                case Sayfalar.Karakter: KarakterSayfasi(); break;
                case Sayfalar.Ayarlar: AyarSayfasi(); break;
                case Sayfalar.Nasil: NasilSayfasi(); break;
                case Sayfalar.Online: OnlineSayfasi(); break;
                case Sayfalar.AnaMenuOnay: OnaySayfasi("Ana menüye dönülsün mü?", Online && !Misafir ? "Oda kapanır, arkadaşların da çıkar." : Online ? "Odadan çıkarsın. Aynı kodla yeniden girebilirsin." : _mac ? "Maçı bırakmış olursun: üstündeki her şey kaybolur, sandığın kalır." : "Bu koşu biter: seviyen, yetenek puanların, çantan ve köyün silinir.", "Ana menüye dön", () => MacBirak(AnaMenuyeDon)); break;
                case Sayfalar.CikisOnay: OnaySayfasi("Oyundan çıkılsın mı?", ana ? "" : _mac ? "Maçı bırakmış olursun: üstündeki her şey kaybolur, sandığın kalır." : "Bu koşu biter. İlerleme henüz kaydedilmiyor.", "Çık", () => MacBirak(OyundanCik)); break;
                default: KokSayfa(ana); break;
            }
            if (Event.current.type != EventType.Repaint) return;
            _menuSayi = _menuSay; _menuFare = Event.current.mousePosition; _menuBas = false;
        }

        private void KokSayfa(bool ana)
        {
            float y;
            if (ana)
            {
                SolKaranlik(Mathf.Min(620, _gen * .5f), .8f);
                Yazi(new Rect(68, 96, 600, 80), OyunAdi, 62, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(72, 172, 600, 30), OyunAlti, 20, Kagit);
                y = 262;
                if (MenuSatiri(ref y, "Oyna")) SayfaSec(Sayfalar.Lobi);
                if (MenuSatiri(ref y, "Deneme modu")) OyunaGir(false);
                if (SavasVar && MenuSatiri(ref y, "Arkadaşınla oyna")) SayfaSec(Sayfalar.Online);
                if (_menuNot.Length > 0) Yazi(new Rect(72, 212, 900, 26), _menuNot, 18, AgYetmez, TextAnchor.UpperLeft, true);
            }
            else
            {
                Kutu(new Rect(0, 0, _gen, _yuk), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, .5f)); SolKaranlik(Mathf.Min(620, _gen * .5f), .85f);
                Yazi(new Rect(68, 106, 600, 60), "Menü", 50, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(72, 166, 600, 30), "Dünya durmaz, karakterin hâlâ orada", 17, Kagit);
                y = 238;
                if (MenuSatiri(ref y, "Devam et")) EscMenuKapat();
                if (!_mac && SavasVar && MenuSatiri(ref y, "Kampa ışınlan")) { EscMenuKapat(); KampGit(); }
                if (!_mac && KampVar && MenuSatiri(ref y, "Deneme alanına git")) { EscMenuKapat(); AlanGit(); }
            }
            if (!_mac && MenuSatiri(ref y, "Karakter")) SayfaSec(Sayfalar.Karakter);
            if (MenuSatiri(ref y, "Ayarlar")) SayfaSec(Sayfalar.Ayarlar);
            if (MenuSatiri(ref y, "Nasıl oynanır")) SayfaSec(Sayfalar.Nasil);
            if (!ana && MenuSatiri(ref y, "Ana menüye dön")) SayfaSec(Sayfalar.AnaMenuOnay);
            if (MenuSatiri(ref y, "Oyundan çık")) SayfaSec(Sayfalar.CikisOnay);
            // seçili karakter
            var p = new Rect(70, _yuk - 128, 78, 78); Kutu(new Rect(p.x - 3, p.y - 3, 84, 84), Turuncu); PortreCiz(p, _secili);
            Yazi(new Rect(164, _yuk - 118, 300, 24), _v.Klaslar[_secili].ad, 21, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(164, _yuk - 90, 300, 22), _v.Klaslar[_secili].rol, 16, Kagit);
            Yazi(new Rect(_gen - 420, _yuk - 34, 400, 22), "Deneme sürümü", 14, new Color(Kagit.r, Kagit.g, Kagit.b, .75f), TextAnchor.UpperRight);
        }

        private void OnaySayfasi(string soru, string aciklama, string evet, Action ne)
        {
            Kutu(new Rect(0, 0, _gen, _yuk), new Color(MenuZemin.r, MenuZemin.g, MenuZemin.b, .8f)); float y = 330;
            Yazi(new Rect(70, 236, 900, 48), soru, 36, Altin, TextAnchor.UpperLeft, true); if (aciklama.Length > 0) Yazi(new Rect(72, 286, 900, 24), aciklama, 17, Kagit);
            if (MenuSatiri(ref y, "Vazgeç")) { SayfaSec(Sayfalar.Kok); return; }
            if (MenuSatiri(ref y, evet, renk: AgYetmez)) ne();
        }

        private void KarakterSayfasi()
        {
            SayfaBasi("Karakter", "Tıklayınca seçilir. Her karakterin yetenek ağacı ve puanı ayrıdır.");
            const float k = 112, ara = 12; const int sutun = 5; float x0 = 70, y0 = 148;
            for (int i = 0; i < KlasSayi; i++)
            {
                var r = new Rect(x0 + i % sutun * (k + ara), y0 + i / sutun * (k + 42), k, k); bool uz = r.Contains(Event.current.mousePosition);
                Kutu(new Rect(r.x - 4, r.y - 4, k + 8, k + 8), i == _secili ? Turuncu : uz ? Kagit : Murekkep);
                GUI.color = i == _secili || uz ? Color.white : new Color(.72f, .72f, .74f); PortreCiz(r, i); GUI.color = Color.white;
                Yazi(new Rect(r.x - 10, r.yMax + 6, k + 20, 20), _v.Klaslar[i].ad, 15, i == _secili ? Altin : Kagit, TextAnchor.UpperCenter, true);
                if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) continue;
                KarakterSec(i); PlayerPrefs.SetInt(KarakterKaydi, i); PlayerPrefs.Save(); Cal(_sesTik, .6f);
            }
            float y = y0 + 2 * (k + 42) + 16;
            if (_ekran == Ekranlar.AnaMenu) { if (MenuSatiri(ref y, "Bu karakterle lobiye git")) { SayfaSec(Sayfalar.Lobi); return; } }
            if (MenuSatiri(ref y, "Geri")) { SayfaSec(Sayfalar.Kok); return; }

            // sağda seçilenin tanıtımı; ana menüde kurallar henüz işlemediği için doğrudan ayarlardan okunur
            HeroKit kit = Array.Find(Kahramanlar.Kits, q => q.Class == _secili); if (kit == null || !yetenekAyari.Skills.TryStartOf(_secili, out GuestClass nit)) return;
            float x = x0 + sutun * (k + ara) + 30, en = _gen - x - 70; y = y0 - 4;
            Yazi(new Rect(x, y, en, 34), _v.Klaslar[_secili].ad, 28, Altin, TextAnchor.UpperLeft, true); y += 36;
            Yazi(new Rect(x, y, en, 22), _v.Klaslar[_secili].rol + "     STR " + nit.Strength + "   DEX " + nit.Dexterity + "   INT " + nit.Intelligence, 16, Kagit); y += 34;
            for (int i = 0; i <= HeroSettings.AbilityCount; i++)
            {
                bool pasif = i == 0; var s = new Rect(x, y, 50, 50); Color c = pasif ? Altin : BeceriRenkleri[_secili][i - 1];
                Kutu(new Rect(s.x - 2, s.y - 2, 54, 54), i == HeroSettings.AbilityCount ? AgAltin : Kagit); Kutu(s, new Color(c.r * .35f, c.g * .35f, c.b * .35f)); SimgeKoy(s, i, -1, Color.white);
                string ad = pasif ? "Pasif: " + kit.PassiveName : kit.Abilities[i - 1].Name, nerede = pasif ? "1. seviyeden beri açık" : i + " tuşu, " + Kahramanlar.UnlockLevels[i - 1] + ". seviye" + (i == HeroSettings.AbilityCount ? ", ulti" : "");
                Yazi(new Rect(x + 64, y - 3, en - 64, 22), ad, 18, AgAltin, TextAnchor.UpperLeft, true); _st.fontSize = 18; _st.fontStyle = FontStyle.Bold; float w = _st.CalcSize(new GUIContent(ad)).x;
                Yazi(new Rect(x + 64 + w + 12, y + 1, 260, 20), nerede, 13, new Color(.72f, .68f, .6f));
                string acik = pasif ? kit.PassiveDescription : kit.Abilities[i - 1].Description;
                if (pasif) foreach (SkillAmount a in kit.PassivePerLevel) acik += (acik.Length > 0 ? ", " : "Her seviyede ") + Miktar(a.Stat, a.Value) + " " + OzellikAd[(int)a.Stat];
                y += Mathf.Max(66, 34 + Paragraf(x + 64, y + 21, en - 64, acik, 15, Kagit));
            }
        }

        private static readonly (string tus, string ne)[] Tuslar =
        {
            ("WASD, Shift", "yürü, koş"), ("Sol tık", "saldır; basılı tutunca ağır saldırı"), ("Boşluk + sol tık", "atılarak saldır; dash'in ardından basılan hızlı vurur"), ("Sağ tık", "blok; hazırlıkta saldırıyı iptal eder"),
            ("Boşluk", "dash"), ("1, 2, 3", "yetenekler"), ("4", "ulti"), ("F", "topla, çıkış yap; ağacın yanında basılı tutunca keser"), ("I", "envanter ve yapım"), ("5, 6", "can ve mana iksirleri"), ("Tab", "bilgi paneli"), ("X", "öteki eldeki silah"), ("L", "fener"), ("G", "silah deneme paneli"), ("P", "yetenek ağacı"), ("M", "harita"), ("Q, E, tekerlek", "kamerayı döndür, yakınlaş"), ("Esc", "geri, menü")
        };
        private static readonly (string tus, string ne)[] DenemeTuslari =
        {
            ("N, R", "kampın kapısına git, yenile"), ("F1 - F10", "karakter değiştir"), ("T", "farenin olduğu yere ışınlan"), ("B, Y", "ana bina ve yaratık sergisi"), ("I", "deneme düğmeleri"), ("K", "öl, kalk")
        };

        private void NasilSayfasi()
        {
            SayfaBasi("Nasıl oynanır", "Oyun deneme sürümünde: seviye ve yetenek puanı şimdilik düğmeden alınır.");
            float yari = (_gen - 140) / 2, y = 146;
            void Liste((string tus, string ne)[] l, float x) { foreach (var t in l) { Yazi(new Rect(x, y, 150, 24), t.tus, 17, Altin, TextAnchor.UpperLeft, true); y += Mathf.Max(30, 8 + Paragraf(x + 152, y, yari - 190, t.ne, 17, Kagit)); } }
            Yazi(new Rect(70, y, 400, 26), "Tuşlar", 21, Color.white, TextAnchor.UpperLeft, true); y += 34; Liste(Tuslar, 70); float alt = y;
            y = 146; float sag = 70 + yari + 10;
            Yazi(new Rect(sag, y, 400, 26), "Ne yaparsın?", 21, Color.white, TextAnchor.UpperLeft, true); y += 34;
            foreach (string s in new[] { "Haritada gez, kaynak topla ve ağaç kes.", "Altını haritadan ve öldürdüklerinden topla; ölünce üstündeki düşer. Ana binanı yatakların yakınına kur, üstlerine oduncu kampı ya da taş ocağı koy, conveyor ile bağla.", "Çantandakileri kurtarmak için base'inin kuzeyindeki kapıdan ya da açık bir çıkıştan çık." })
                y += 8 + Paragraf(sag, y, yari - 20, s, 17, Kagit);
            y += 14; Yazi(new Rect(sag, y, 400, 26), "Yalnız denemede", 21, Color.white, TextAnchor.UpperLeft, true); y += 34; Liste(DenemeTuslari, sag);
            y = Mathf.Max(Mathf.Max(alt, y) + 10, _yuk - 92); if (MenuSatiri(ref y, "Geri")) SayfaSec(Sayfalar.Kok);
        }

        // ------------------------------------------------------------------ editör denemesi: "menu <komut>"
        private string MenuDene(string[] p)
        {
            switch (p[1])
            {
                case "oyna": OyunaGir(false); break;
                case "kamp": OyunaGir(true); break;
                case "film": return FilmDene(p);
                case "esc": if (_ekran == Ekranlar.Oyun) EscMenuAc(); else Geri(); break;
                case "ana": AnaMenuyeDon(); break;
                case "yukleme": _yukResim = Resources.Load<Texture2D>("Harita/YukleResim"); _yukOran = .62f; _yukYazi = "Orman dikiliyor"; _ekran = Ekranlar.Yukleme; break; // yalnız görüntü almak için
                case "sayfa": SayfaSec((Sayfalar)Enum.Parse(typeof(Sayfalar), p[2])); break;
            }
            return _ekran + " / " + _sayfa + ", satır " + _menuSec + " / " + _menuSayi + ", ses " + AudioListener.volume.ToString("0.00") + ", msaa " + (_hat ? _hat.msaaSampleCount : 0) + ", kare sınırı " + Application.targetFrameRate + ", vsync " + QualitySettings.vSyncCount;
        }
    }
}
