using System.Collections.Generic;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Oyuncunun köyü: haritada seçtiği yere bir kez ana bina kurar, sonra çevresinde inşa eder. Kurallar Game/Town ve
    /// Game/Koy'dadır; burada yalnız fare, menü, çarpışma ve görüntü haritaya bağlanır. Sur hasarı, boss ve depo HaritaBase.cs'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float Govde = .6f;        // Karakterin yarıçapı; Ittir de bunu kullanır
        private const float KoyMenuUzak = 30;   // Köyüne bu kadar yakınken inşa menüsü görünür
        private const float KoySurukleEsik = 8; // Ekran noktası; bundan az oynayan fare tıktır
        private const float YaratikPay = .7f;   // Yaratığın yürürken binaya bıraktığı pay; bundan yakını onu kilitler
        private const float OnayBekle = .3f;    // Onay kutusu açılınca bu kadar saniye tık almaz: çift tık yanlışlıkla kurmasın

        private VillageWorld _koyler; private VillageView _koyCiz; private SitePreview _yerCiz;
        private bool _kurSec; private Vector2? _kurYer; private float _kurAn; // Ana bina aracı, onay bekleyen yer ve onayın açıldığı an
        private BaseArac? _arac;
        private bool _koyBasili, _koySurukle; private Vector2 _koyBasis; private Cell _koySon;
        private readonly List<Cell> _koyCizgi = new List<Cell>();
        private System.Func<double, double, double> _yukseklik; private System.Func<float, float, bool> _gorur, _binali;
        private double _yerX, _yerY; private TownMap _yerHarita; private bool _yerCizili, _susDegisti, _koyAcildi; // Çizilmiş önizleme; gizlenecek süs

        private Bina[] _kamplar; private int _kampKlas = -1, _kampSv = -1; private Nokta _kampAtes; // Çizimler (BinaVeri.json), çizili olanın karakteri, ocağın ışığı

        /// <summary>Kurulmadıysa null.</summary>
        private Village Koyum => _koyler.Village;
        private bool Olu => !Benim.IsAlive || _ad == "olme";
        private bool AracVar => _kurSec || _arac != null;
        /// <summary>Karakterin mantıktaki yeri: ekrandaki yer iki tik arasında yumuşatılır, inşa kuralları gerçeğine bakar.</summary>
        private Vector2 KoyBen => _x != _gorX || _y != _gorY ? new Vector2(_x, _y) : new Vector2(_mx, _my);
        private bool KoyYakin => Koyum != null && KoyUzak(_x, _y) < KoyMenuUzak;
        private float KoyUzak(float x, float y) => Uz((float)Koyum.Grid.CentreX - x, (float)Koyum.Grid.CentreY - y);

        // ------------------------------------------------------------------ kurulum
        private void KoyKur()
        {
            var zemin = new GroundMap(N, _v.Yuk, (x, y) => _v.ZeminUygun(x + .5f, y + .5f));
            var yol = new WalkMap(N, (x, y) => _v.ZeminUygun(x + .5f, y + .5f), Govde); // Yuru'nun çarptığı her şey, yaratıklar dışında
            for (int i = 0; i < _v.EngelSayisi; i++) { Vector4 e = _v.Engel(i); zemin.AddObstacle(e.x, e.y, e.z); yol.AddObstacle(e.x, e.y, e.z); }
            foreach (Kaynak p in _v.Kaynaklar)
            {
                zemin.AddObstacle(p.x, p.y, p.r);
                for (int i = 0; i < p.yer.Length; i++) { Vector3 e = KaynakEngel(p, i); yol.AddObstacle(e.x, e.y, e.z); } // Toplanan geri gelir
            }
            foreach (Nokta p in _v.Calilar) zemin.AddObstacle(p.x, p.y, 2); // Saklanma çalısı binanın altında kalmasın
            foreach (Yer p in _v.Yerler) if (p.t == "baz") zemin.AddCamp(p.x, p.y, p.r); else zemin.AddReserved(p.x, p.y, p.r);
            foreach (Yer p in _v.Bazlar)
                for (int i = 0; i < 5; i++) { Vector2 c = CadirYer(p, i); yol.AddObstacle(c.x - .9f, c.y, 1.6f); yol.AddObstacle(c.x + .9f, c.y, 1.6f); }
            BaseKur(); var ayar = new VillageSettings(buildRadius: _baseAyar.BuildRadius);
            _koyler = new VillageWorld(zemin, yol, ayar, new TownSettings(), new NoOre(), _dunyaSaati, _baseAyar);
            _yerCiz = new SitePreview(transform, _v.Yukseklik);
            _yukseklik = (a, b) => _v.Yukseklik((float)a, (float)b); _gorur = (x, y) => Gorur(x, y);
            _binali = (x, y) => Koyum.World.BuildingAt(Koyum.Grid.CellAt(x, y)) != 0; _yerCizili = _susDegisti = _koyAcildi = false;
            _savaslar = null; _savasKamp.Clear(); _v.Dolu = (a, b, pay) => KoyDolu(a, b, pay) || _savaslar != null && _savaslar.IsBlocked(a, b, pay); _arac = null; _koyBasili = _kurSec = false; _kurYer = null;
            _kamplar = JsonUtility.FromJson<BinaDosya>(Resources.Load<TextAsset>("Harita/BinaVeri").text).binalar; _kampKlas = _kampSv = -1; _kampAtes = null;
        }

        private void KoySil() { _koyCiz?.Dispose(); _yerCiz?.Dispose(); _koyCiz = null; _yerCiz = null; }

        private SiteVerdict KurUygun(float x, float y, out TownMap harita) => KurUygun(Ben, x, y, out harita);
        private SiteVerdict KurUygun(int kim, float x, float y, out TownMap harita)
        {
            Vector2 ben = kim == Ben ? KoyBen : RakipYer(kim); SiteVerdict s = _koyler.Check(x, y, ben.x, ben.y, Govde, out harita);
            if (s != SiteVerdict.Ok) return s;
            float X = (float)VillageWorld.Snap(x), Y = (float)VillageWorld.Snap(y);
            bool bos = (kim != Ben || Gorur(X, Y)) && !(KampVar && Icinde(_kampYeri, X, Y, 6)) && !KampAlani(X, Y, 6);
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && Mathf.Abs(m.x - X) < 4 && Mathf.Abs(m.y - Y) < 4) bos = false; // Binanın içinde kalırdı
            foreach (Rakip r in _otekiler) if (r.Id != kim && _sim.Fighters[r.Id].IsAlive && Mathf.Abs(r.X - X) < 4 && Mathf.Abs(r.Y - Y) < 4) bos = false;
            if (kim != Ben && !Olu && Mathf.Abs(_x - X) < 4 && Mathf.Abs(_y - Y) < 4) bos = false;
            if (bos) return s;
            harita = null; return SiteVerdict.Reserved;
        }

        private string Neden(SiteVerdict s)
        {
            switch (s)
            {
                case SiteVerdict.Ok: return "Uygun";
                case SiteVerdict.AlreadyFounded: return _koyler.IsLost ? "Base’in yıkıldı, bu maçta yenisi kurulamaz" : "Ana binanı zaten kurdun";
                case SiteVerdict.TooFar: return "Çok uzak, yaklaş";
                case SiteVerdict.PlayerInWay: return "Üstünde duruyorsun, kenara çekil";
                case SiteVerdict.Closed: return "Su, dağ ya da harita kenarı";
                case SiteVerdict.Reserved: return "Burası dolu: kamp, çıkış, yaratık ya da özel yer";
                case SiteVerdict.Obstacle: return "Ağaç, kaya ya da kaynak var";
                case SiteVerdict.BlocksExit: return "Çıkışını kapatır";
                case SiteVerdict.Steep: return "Zemin düz değil";
                default: return "Çevrede yer yok";
            }
        }

        /// <returns>Kurulduysa "Uygun", kurulmadıysa nedeni.</returns>
        private string Kur(float x, float y)
        {
            if (Olu) { AracBirak(); return OluNeden; }
            if (Misafir)
            {
                SiteVerdict u = KurUygun(x, y, out _); if (u != SiteVerdict.Ok) { Mesaj(Neden(u), 3); return Neden(u); }
                AracBirak(); OdaKomut(RoomAction.FoundBase, (int)VillageWorld.Snap(x), (int)VillageWorld.Snap(y)); return Neden(u); // kararı oda sahibi verir
            }
            SiteVerdict s = KurKim(Ben, x, y);
            if (s != SiteVerdict.Ok) { Mesaj(Neden(s), 3); return Neden(s); }
            AracBirak(); return Neden(s);
        }

        /// <summary>Base'i kuran onun sahibidir. Odada bir base vardır, takım onu paylaşır.</summary>
        private SiteVerdict KurKim(int kim, float x, float y)
        {
            SiteVerdict s = _sim.Fighters[kim].IsAlive ? KurUygun(kim, x, y, out _) : SiteVerdict.TooFar;
            if (s == SiteVerdict.Ok) { Vector2 yer = kim == Ben ? KoyBen : RakipYer(kim); s = _koyler.TryFound(x, y, yer.x, yer.y, Govde); }
            if (s != SiteVerdict.Ok) return s;
            _baseSahip = kim; KoyBasla(); HerkeseHaber(kim, BaseNote.Founded); return s;
        }

        private void KoyBasla() { _stash = new Stash(Koyum.StashSlots, _baseAyar.StackSize); _koyCiz = new VillageView(Koyum, transform, _v.Yukseklik); _susDegisti = true; }

        private const string OluNeden = "Karakter ölü";

        // ------------------------------------------------------------------ kare
        private void KoyAksin()
        {
            if (Olu && AracVar) AracBirak();
            if (Koyum == null) return;
            if (!_koyAcildi && Koyum.Main.IsDone) { _koyAcildi = true; Mesaj("Ana bina bitti: " + BossAd(BolgeBossu(AnaYeri.x, AnaYeri.y)) + " base’ini bekliyor. Çevresine sur çiz", 6); }
            KoyOyuncu();
            if (_arac != null && !KoyYakin) AracBirak();
        }

        /// <summary>Köyün dünya saatindeki adımı: önce karakterin yeri, çekildiği hücreye aynı tikte sur konabilir.</summary>
        private void KoyAdim()
        {
            if (!Misafir) YiginAdim(); MadenAdim(); AltinBildir(); if (Koyum == null) return;
            int kisi = 1; if (Online) foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsPresent) kisi++; Koyum.Players = kisi;
            if (Misafir) { BaseAdim(); return; } // köyü oda sahibi işletir
            Koyum.BuildSpeed = Gucum == null ? 1 : Gucum.Scale(SkillStat.CraftSpeed); // ağaçtaki craft ve inşa hızı
            Koyum.SetVisitor(_x, _y, Govde); _koyler.Tick(); BaseAdim();
        }

        /// <summary>Karakterin bastığı hücrelere bina konamaz.</summary>
        private void KoyOyuncu() { Vector2 ben = KoyBen; Koyum.SetVisitor(ben.x, ben.y, Govde); }

        private bool KoyDolu(float x, float y, float pay) => Koyum != null && KoyUzak(x, y) < 30 && Koyum.Hits(x, y, Mathf.Max(pay, Govde));

        /// <summary>Binaya değince kenarından kayar. Ittir gibi itilen uzaklığı verir.</summary>
        private float KoyIttir(ref float X, ref float Y)
        {
            if (Koyum == null || KoyUzak(X, Y) >= 30) return 0;
            double x = X, y = Y, g = Koyum.PushOut(ref x, ref y, Govde, BaseBizim);
            if (g > 0) { X = (float)x; Y = (float)y; }
            return (float)g;
        }

        // ------------------------------------------------------------------ fare
        private void AracBirak() { _koyBasili = _kurSec = false; _kurYer = null; _arac = null; }
        private void AracSec(BaseArac? a) { AracBirak(); _arac = a; }

        private bool ZeminNoktasi(Vector2 ekran, out float x, out float y)
        {
            Ray r = kamera.ScreenPointToRay(ekran); Vector3 o = r.origin, d = r.direction;
            bool var_ = TerrainPick.TryHit(o.x, -o.z, o.y, d.x, -d.z, d.y, 260, _yukseklik, out double X, out double Y);
            x = (float)X; y = (float)Y; return var_;
        }

        private bool KoyHucre(Vector2 ekran, out Cell h)
        {
            h = default; if (!ZeminNoktasi(ekran, out float x, out float y)) return false;
            h = Koyum.Grid.CellAt(x, y); return Koyum.World.Contains(h);
        }

        /// <summary>Araç seçiliyken sol tık inşa eder. false: tık haritanındır (saldırı).</summary>
        private bool KoyTik(Vector2 p)
        {
            if (!AracVar) return false;
            if (Olu) { AracBirak(); return false; }
            if (!Application.isFocused || Time.timeScale <= 0) return true;
            if (_kurSec)
            {
                if (!ZeminNoktasi(p, out float x, out float y)) return true;
                SiteVerdict s = KurUygun(x, y, out _);
                if (s == SiteVerdict.Ok) { _kurYer = new Vector2(x, y); _kurAn = Time.unscaledTime; } else { _kurYer = null; Mesaj(Neden(s), 3); }
                return true;
            }
            if (!KoyHucre(p, out Cell h)) { Mesaj("Burası köy alanının dışında", 2); return true; }
            KoyBas(h); _koyBasis = p; _koySurukle = false;
            return true;
        }

        private void KoyBas(Cell h) { _koyBasili = true; _koySon = h; AracUygula(h, true); }

        /// <summary>Sur ve yıkma sürüklenir; kapı teker teker konur.</summary>
        private void KoySurukle(Cell h)
        {
            if (_arac == BaseArac.Kapi) return;
            Walls.Line(_koySon, h, _koyCizgi); _koySon = h; foreach (Cell c in _koyCizgi) if (!AracUygula(c, false)) break;
        }

        /// <param name="ilk">Basılan hücre: yapılamıyorsa nedeni yazılır. Sürüklerken dolu hücreler sessizce geçilir.</param>
        /// <returns>Sürükleme sürsün mü?</returns>
        private bool AracUygula(Cell h, bool ilk)
        {
            KoyOyuncu();
            if (_arac == BaseArac.Yik)
            {
                if (Koyum.Walls.At(h) != null) OdaKomut(RoomAction.DemolishWall, h.X | h.Y << 8); else if (ilk) Mesaj("Burada yıkılacak sur yok", 2);
                return true;
            }
            if (SurKilitler(h)) { if (ilk) Mesaj("Burada biri duruyor", 2); return true; }
            bool kapi = _arac == BaseArac.Kapi;
            if (!BaseBitti) { Mesaj("Önce ana bina bitmeli", 2); return false; }
            if (!Koyum.Walls.CanBuild(h, kapi)) { if (ilk) Mesaj("Buraya sur çizilemez", 2); return true; }
            int odun = Koyum.Walls.CostOf(h); if (Varim(TurNo("odun")) < odun) { Mesaj("Odun yetmiyor: sur parçası " + _baseAyar.WallWood + " odun", 2); return false; }
            BedeliUzat(odun, 0, 0); OdaKomut(RoomAction.BuildWall, h.X | h.Y << 8, kapi ? 1 : 0); return true;
        }

        private bool AracUyar(BaseArac a, Cell h) => a == BaseArac.Yik ? Koyum.Walls.At(h) != null : Koyum.Walls.CanBuild(h, a == BaseArac.Kapi) && !SurKilitler(h);

        /// <summary>Yaratığın ya da rakibin değdiği hücreye konan sur onu içinde kilitlerdi.</summary>
        private bool SurKilitler(Cell h)
        {
            if (Koyum.Walls.At(h) != null) return false;
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && KoyUzak(m.x, m.y) < 30 && Koyum.Touches(h, m.x, m.y, YaratikPay)) return true;
            foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsAlive && KoyUzak(r.X, r.Y) < 30 && Koyum.Touches(h, r.X, r.Y, YaratikPay)) return true;
            return false;
        }

        private void KoyFare(Mouse f, Vector2 p)
        {
            if (f.rightButton.wasPressedThisFrame && AracVar) AracBirak();
            if (!_koyBasili) return;
            if (SayfaAcik || !Application.isFocused || Time.timeScale <= 0) { _koyBasili = false; return; }
            // Karakter yürürken kamera kayar; yalnız farenin kendisi oynarsa sürüklemedir
            if (!_koySurukle && (p - _koyBasis).magnitude >= KoySurukleEsik * _ol) _koySurukle = true;
            if (_koySurukle && !ArayuzdeMi(p) && KoyHucre(p, out Cell h) && !h.Equals(_koySon)) KoySurukle(h);
            if (!f.leftButton.isPressed) _koyBasili = false;
        }

        private void OnApplicationFocus(bool odak) { if (!odak) _koyBasili = false; }

        // ------------------------------------------------------------------ görüntü
        private void KoyDiz()
        {
            YerSecimiDiz();
            if (Koyum == null) return;
            if (_susDegisti)
            {
                float X = (float)Koyum.Grid.CentreX, Y = (float)Koyum.Grid.CentreY, r = (float)_koyler.Settings.BuildRadius;
                _c.SusGizle(X - r, Y - r, X + r, Y + r, _binali); _susDegisti = false;
            }
            KampDiz();
            if (KoyUzak(_x, _y) > 140) { _koyCiz.Hide(); return; }
            _koyCiz.Draw(_gorur, Koyum.IsBesieged ? 1 : _koyler.Clock.Blend, _t);
            if (_arac == null || SayfaAcik) { _koyCiz.HideMarks(); return; }
            Cell? imlec = _fareVar && !_koyBasili && !ArayuzdeMi(_fare) && KoyHucre(_fare, out Cell h) ? h : (Cell?)null;
            _koyCiz.DrawMarks(imlec, imlec.HasValue && AracUyar(_arac.Value, imlec.Value), _arac == BaseArac.Yik);
        }

        /// <summary>Ana bina, oynanan karakterin o seviyedeki binasıdır. Karakter değişirse bina da onunki olur.</summary>
        private void KampDiz() // Derin Kâhin ile Araf'ın binası daha çizilmedi: Savaşçınınki görünür
        {
            if (Koyum.Main.IsDone && _kampAtes == null)
            {
                _kampAtes = new Nokta { x = (float)Koyum.Grid.CentreX, y = (float)Koyum.Grid.CentreY + 3 };
                System.Array.Resize(ref _v.Isiklar, _v.Isiklar.Length + 1); _v.Isiklar[_v.Isiklar.Length - 1] = _kampAtes;
            }
            int klas = KlasOf(_baseSahip); if (_kampAtes != null) _kampAtes.r = klas == 2 || klas == 4 ? .01f : 8; // Mavi ve turkuaz ateş çevreyi turuncuya boyamasın
            if (_kampKlas == klas && _kampSv == Koyum.Main.Level) return;
            _kampKlas = klas; _kampSv = Koyum.Main.Level; Bina b = System.Array.Find(_kamplar, k => k.klas == klas && k.seviye == Koyum.Main.Level) ?? System.Array.Find(_kamplar, k => k.klas == 0 && k.seviye == Koyum.Main.Level);
            if (b == null) { Debug.LogError("Ana bina çizimi yok: karakter " + klas + ", seviye " + Koyum.Main.Level); return; }
            // Atlas 4x4 kare; çizim karenin üst 1008/1024'ünü kaplar (HaritaBina ile aynı)
            const float kare = .25f, pay = 1008f / 4096;
            _koyCiz.SetMain(Resources.Load<Texture2D>("Harita/AtlasBina" + (b.atlas + 1)),
                new Rect(b.hucre % 4 * kare, 1 - b.hucre / 4 * kare - pay, kare, pay), b.boy, pay / kare);
        }

        private string _yerNeden = "";
        private void YerSecimiDiz()
        {
            float x = 0, y = 0; bool goster = _kurSec && !SayfaAcik;
            if (goster && _kurYer.HasValue) { x = _kurYer.Value.x; y = _kurYer.Value.y; }
            else if (goster) goster = _fareVar && !ArayuzdeMi(_fare) && ZeminNoktasi(_fare, out x, out y);
            if (!goster) { _yerNeden = ""; _yerCiz.Hide(); _yerCizili = false; return; }
            _yerNeden = Neden(KurUygun(x, y, out TownMap harita));
            double X = VillageWorld.Snap(x), Y = VillageWorld.Snap(y);
            if (_yerCizili && X == _yerX && Y == _yerY && harita == _yerHarita) return; // Çizim zaten bu
            _yerCiz.Draw(x, y, _koyler.Settings, harita); _yerX = X; _yerY = Y; _yerHarita = harita; _yerCizili = true;
        }

        /// <summary>Binanın üstünde inşaat çubuğu.</summary>
        private void KoyInsaat()
        {
            BaseArayuz(); if (Koyum == null || Koyum.Main.IsDone && !Koyum.Main.IsUpgrading) return;
            float x = (float)Koyum.Grid.CentreX, y = (float)Koyum.Grid.CentreY; if (!Gorur(x, y)) return;
            Vector2 p = Ekran(x, y, _v.Yukseklik(x, y) + 4); var r = new Rect(p.x - 60, p.y - 8, 120, 14);
            Kutu(r, Murekkep); Kutu(new Rect(r.x + 2, r.y + 2, 116 * (float)Koyum.Main.Progress, 10), Turuncu);
            Yazi(new Rect(r.x, r.y - 21, 120, 20), Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn", 14, Kagit, TextAnchor.UpperCenter, true);
        }

        // ------------------------------------------------------------------ inşa menüsü
        private void KoyMenu()
        {
            if (Koyum != null && (!KoyYakin || !BaseBizim)) return;
            bool kurulu = Koyum != null, acik = kurulu && Koyum.Main.IsDone && !Olu;
            const float w = 84, ara = 6, h = 102; int n = kurulu ? 4 : 1; float en = Mathf.Max(n * w + (n - 1) * ara + 20, kurulu ? 380 : 330), x = _gen - en - 12, y = _yuk - h - 12 - (_panel ? 172 : 0);
            var r = new Rect(x, y, en, h); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            string ipucu = Olu ? OluNeden : !kurulu ? _koyler.IsLost ? "Base’in yıkıldı, bu maçta yenisi kurulamaz" : _kurSec ? _yerNeden.Length > 0 ? _yerNeden : "Yer seç. Sağ tık: bırak" : "Ana binanı istediğin yere kur (tek hak)"
                : !Koyum.Main.IsDone ? "Ana bina kuruluyor, " + Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn"
                : _arac == null ? "Base’in: seviye " + Koyum.Main.Level : _arac == BaseArac.Sur ? "Basılı tutup sürükle. Sağ tık: bırak"
                : _arac == BaseArac.Kapi ? "Boş yere ya da surun üstüne tıkla. Sağ tık: bırak" : "Parçaya tıkla ya da sürükle, odunu döner. Sağ tık: bırak";
            Yazi(new Rect(x + 10, y + 6, en - 20, 20), ipucu, 13, Kagit);
            bool son = !kurulu || Koyum.NextLevel == null; BaseCost s = kurulu ? Koyum.NextCost : default; int o = TurNo("odun"), t = TurNo("tas"), a = TurNo("altin");
            bool yeter = !son && Varim(o) >= s.Wood && Varim(t) >= s.Stone && Varim(a) >= s.Gold;
            if (acik)
                Yazi(new Rect(x + 10, y + 26, en - 20, 20), Koyum.Main.IsUpgrading ? "Yükseliyor, " + Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn" : son ? "En üst seviye"
                    : "Yükselt: odun " + Varim(o) + "/" + s.Wood + ", altın " + Varim(a) + "/" + s.Gold + (s.Stone > 0 ? ", taş " + Varim(t) + "/" + s.Stone : ""), 13, son || yeter || Koyum.Main.IsUpgrading ? Altin : AgYetmez);
            float ustY = y; x += 10; y += 52;
            bool Dug(string m, bool secili, bool etkin)
            {
                var k = new Rect(x, y, w, 40); x += w + ara;
                if (etkin) return Dugme(k, m, secili, 13);
                Kutu(k, new Color(.25f, .23f, .2f, .8f)); Yazi(k, m, 13, new Color(.6f, .57f, .5f), TextAnchor.MiddleCenter); return false;
            }
            if (!kurulu && Dug("Ana bina\nücretsiz", _kurSec, !Olu && !_koyler.IsLost)) { bool ac = !_kurSec; AracBirak(); _kurSec = ac; }
            if (kurulu)
            {
                string bedel = "\n" + _baseAyar.WallWood + " odun"; bool odun = acik && Varim(o) >= _baseAyar.WallWood;
                if (Dug("Sur" + bedel, _arac == BaseArac.Sur, odun)) AracSec(BaseArac.Sur);
                if (Dug("Kapı" + bedel, _arac == BaseArac.Kapi, odun)) AracSec(BaseArac.Kapi);
                if (Dug("Yık", _arac == BaseArac.Yik, acik)) AracSec(BaseArac.Yik);
                if (Dug("Yükselt", false, acik && yeter && !Koyum.Main.IsUpgrading)) Yukselt();
                if (acik && !_mac && !Online && Dugme(new Rect(_gen - 222, ustY - 58, 210, 24), "Deneme: baskın çağır", false, 12) && !_yar.BringSiege(0)) Mesaj("Baskın zaten sürüyor", 3);
                if (acik && !_mac && !Online && Dugme(new Rect(_gen - 222, ustY - 30, 210, 24), _baseRakip ? "Deneme: base sana düşman" : "Deneme: base’ine saldır", _baseRakip, 12)) { _baseRakip = !_baseRakip; Mesaj(_baseRakip ? "Kendi base’in artık rakip sayılıyor: boss, sur ve kapı sana karşı" : "Base yine senin", 5); }
            }
            if (_kurYer.HasValue) KurOnay(ustY);
        }

        private string Yukselt()
        {
            BaseCost b = Koyum.NextCost;
            string m = !BaseBitti ? "Önce ana bina bitmeli" : Koyum.NextLevel == null ? "En üst seviye" : Koyum.Main.IsUpgrading ? "Zaten yükseliyor"
                : Varim(TurNo("odun")) < b.Wood || Varim(TurNo("tas")) < b.Stone || Varim(_altinNo) < b.Gold ? "Kaynak yetmiyor" : null;
            if (m != null) { Mesaj(m, 4); return m; }
            BedeliUzat(b.Wood, b.Stone, b.Gold); OdaKomut(RoomAction.UpgradeBase); return "";
        }

        private void KurOnay(float altY)
        {
            var r = new Rect(_gen - 330 - 12, altY - 92, 330, 84); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .92f)); Cerceve(r, Turuncu);
            Yazi(new Rect(r.x, r.y + 8, r.width, 20), "Buraya kurulsun mu? Taşınamaz. Koruyucu: " + BossAd(BolgeBossu(_kurYer.Value.x, _kurYer.Value.y)), 14, Kagit, TextAnchor.UpperCenter);
            Vector2 yer = _kurYer.Value; GUI.enabled = Time.unscaledTime - _kurAn >= OnayBekle; // Kapalıyken basış da sayılmaz
            if (Dugme(new Rect(r.x + 12, r.y + 36, 148, 38), "Kur", true, 16)) { _kurYer = null; Kur(yer.x, yer.y); }
            if (Dugme(new Rect(r.x + 170, r.y + 36, 148, 38), "Vazgeç", false, 16)) _kurYer = null;
            GUI.enabled = true;
        }

        // ------------------------------------------------------------------ editör denemesi
        /// <summary>
        /// Haritada nokta: koy uygun x y (nedenini yazar), koy kur x y (onay sormaz), koy altin (en yakın dolu yatağa gider). Köyde hücre,
        /// ana binanın ortasına göre x doğuya, y kuzeye: koy arac ana|sur|kapi|yik|yok, koy koy x y, koy surukle x1 y1 x2 y2.
        /// Ayrıca: koy yukselt, koy rakip 0|1, koy hasar n (ana binaya), koy durum.
        /// </summary>
        private string KoyDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
            string is_ = p.Length > 1 ? p[1] : "durum";
            if (is_ == "uygun")
            {
                SiteVerdict yer = _koyler.CheckSite(S(2), S(3), out _), simdi = KurUygun(S(2), S(3), out _);
                return $"yer: {Neden(yer)}; şimdi buradan: {Neden(simdi)}";
            }
            if (is_ == "kur" && p.Length < 4) // en yakın uygun yere gidip kurar
            {
                float bx = Mathf.Round(_x), by = Mathf.Round(_y);
                for (int r = 6; r < 90; r += 4) for (int a = 0; a < 16; a++)
                {
                    float x = bx + Mathf.Round(r * Mathf.Cos(a * Mathf.PI / 8)), y = by + Mathf.Round(r * Mathf.Sin(a * Mathf.PI / 8)); if (_koyler.CheckSite(x, y, out _) != SiteVerdict.Ok) continue;
                    Git(x, y + 7); GorGuncelle(); if (KurUygun(x, y, out _) == SiteVerdict.Ok) return Kur(x, y) + "; " + KoyDurum();
                }
                Git(bx, by); return "yakında uygun yer yok";
            }
            if (is_ == "dunya") return DunyaDurum();
            if (is_ == "ev") { if (Koyum == null) return "base yok"; Git(AnaYeri.x, AnaYeri.y + 7); GorGuncelle(); return DunyaDurum(); }
            if (is_ == "yatak") // en yakın dolu yatağın yanına gider
            {
                Kaynak en = null; foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak != null && k.Yatak.Left > 0 && (en == null || Uz(k.x - _x, k.y - _y) < Uz(en.x - _x, en.y - _y))) en = k;
                Git(en.x, en.y + 3); GorGuncelle(); return "yatak " + KaynakNo(en) + " kalan " + en.Yatak.Left;
            }
            if (is_ == "nokta") // en yakın dolu odun, taş... noktasına gider
            {
                Kaynak en = null; foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak == null && k.mik > 0 && (en == null || Uz(k.x - _x, k.y - _y) < Uz(en.x - _x, en.y - _y))) en = k;
                Git(en.x, en.y + 2); GorGuncelle(); return "nokta " + KaynakNo(en) + " " + en.mik + "/" + en.Ilk;
            }
            if (is_ == "cikis") // en yakın açık çıkışa gider
            {
                Yer en = null; foreach (Yer q in _v.Yerler) if (q.t == "cikis" && Acik(q) && (en == null || Uz(q.x - _x, q.y - _y) < Uz(en.x - _x, en.y - _y))) en = q;
                if (en == null) return "açık çıkış yok"; Git(en.x, en.y + 1); GorGuncelle(); return DunyaDurum();
            }
            if (is_ == "malzeme") { _ortak.Add(-1 - (int)S(2), _x + 1, _y); return DunyaDurum(); } // yalnız oda sahibinde
            if (is_ == "f") { string ne = Eylem(out _, out _, out _); EylemYap(); return "F: " + (ne ?? "iş yok") + "; " + DunyaDurum(); }
            if (is_ == "kur") return Kur(S(2), S(3)) + "; " + KoyDurum();
            if (Olu && is_ != "durum" && !(is_ == "arac" && p[2] == "yok")) return OluNeden;
            if (is_ == "arac" && p[2] == "ana") { AracBirak(); _kurSec = Koyum == null; return KoyDurum(); }
            if (is_ == "arac" && p[2] == "yok") { AracBirak(); return KoyDurum(); }
            if (is_ == "durum") return KoyDurum();
            if (is_ == "altin")
            {
                Kaynak en = null; foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak != null && k.Yatak.Left > 0 && (en == null || Uz(k.x - _x, k.y - _y) < Uz(en.x - _x, en.y - _y))) en = k;
                Git(en.x, en.y + 3); GorGuncelle(); return YatakAd[en.Yatak.Size] + " " + en.Yatak.Left + ", yer " + en.x + " " + en.y;
            }
            if (Koyum == null) return "köy yok, önce: koy kur x y";

            Cell H(int i) => Koyum.Grid.FromCentre(int.Parse(p[i]), int.Parse(p[i + 1]));
            if (is_ == "arac") AracSec(p[2] == "sur" ? BaseArac.Sur : p[2] == "kapi" ? BaseArac.Kapi : p[2] == "yik" ? BaseArac.Yik : (BaseArac?)null);
            else if (is_ == "yukselt") Yukselt();
            else if (is_ == "maden") { MadenKur(MadenYeri()); return MadenDurum(); }
            else if (is_ == "rakip") _baseRakip = p[2] == "1";
            else if (is_ == "hasar") AnaHasar(S(2));
            else if ((is_ == "koy" || is_ == "surukle") && _arac == null) return "önce araç seç: koy arac sur|kapi|yik";
            else if (is_ == "koy") { KoyBas(H(2)); _koyBasili = false; }
            else if (is_ == "surukle") { KoyBas(H(2)); KoySurukle(H(4)); _koyBasili = false; }
            else return "bilinmeyen köy komutu " + is_;
            return KoyDurum();
        }

        private string KoyDurum()
        {
            string yigin = ""; foreach (Yigin g in _yigin) yigin += $" ({g.X:0} {g.Y:0} göz {g.Icerik.Slots.Count})";
            if (Koyum == null) return $"köy yok, yıkıldı {_koyler.IsLost}{(Zindan ? $" zindan {_koruyucu.Boss.Species} {_koruyucu.Boss.Health:0}/{_koruyucu.Boss.MaxHealth:0} {_koruyucu.Boss.Mood} temiz {_koruyucu.IsCleared} can {Benim.Health:0}" : "")}, ana bina aracı {(_kurSec ? "seçili" : "seçili değil")}, yığın{yigin}, çanta {Liste(_canta)}, mesaj {_mesaj}";
            string sur = ""; int parca = 0; foreach (WallPiece w in Koyum.Walls.Pieces) if (parca++ < 12) { Cell c = Koyum.Grid.OffsetOf(w.Cell); sur += $" ({c.X},{c.Y}{(w.IsGate ? " kapı" : "")} {w.Body.Health:0}/{w.Body.Max:0})"; }
            string boss = "yok"; if (_koruyucu != null) { Creature b = _koruyucu.Boss; int y = 0; foreach (Creature c in _koruyucu.Helpers) if (c.IsAlive) y++; boss = $"{b.Species} {b.Health:0}/{b.MaxHealth:0} ({b.X - AnaYeri.x:0.0} {b.Y - AnaYeri.y:0.0}) {b.Mood} dönüş {_koruyucu.SecondsToReturn:0} yardımcı {y}"; }
            return $"köy {Koyum.Grid.CentreX} {Koyum.Grid.CentreY} seviye {Koyum.Main.Level} çizim {_kampKlas}/{_kampSv} can {Koyum.Main.Body.Health:0}/{Koyum.Main.Body.Max:0} inşaat %{Koyum.Main.Progress * 100:0} araç {(_arac.HasValue ? _arac.ToString() : "yok")} rakip {_baseRakip} kıymık {_sim.Splinters(Ben, YapiIlk)} sur {Koyum.Walls.Pieces.Count}:{sur} boss {boss} depo {DepoYazi()} çanta {Liste(_canta)} yığın{yigin} ben {_x - AnaYeri.x:0.0} {_y - AnaYeri.y:0.0} can {Benim.Health:0} tik {_koyler.Clock.Tick} mesaj {_mesaj}";
        }
    }
}
