using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Oyuncunun köyü: haritada seçtiği yere bir kez ana bina kurar, sonra çevresinde inşa eder. Kurallar Game/Town ve
    /// Game/Koy'dadır; burada yalnız fare, menü, çarpışma ve görüntü haritaya bağlanır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float Govde = .6f;        // Karakterin yarıçapı; Ittir de bunu kullanır
        private const float KoySurukleEsik = 8; // Ekran noktası; bundan az oynayan fare tıktır
        private const float YaratikPay = .7f;   // Yaratığın yürürken binaya bıraktığı pay; bundan yakını onu kilitler
        private const float OnayBekle = .3f;    // Onay kutusu açılınca bu kadar saniye tık almaz: çift tık yanlışlıkla kurmasın

        private VillageWorld _koyler; private VillageView _koyCiz; private SitePreview _yerCiz;
        private bool _kurSec; private Vector2? _kurYer; private float _kurAn; // Ana bina aracı, onay bekleyen yer ve onayın açıldığı an
        private TownTool? _arac;
        private bool _koyBasili, _koySurukle; private Vector2 _koyBasis; private Cell _koySon;
        private readonly WheelCounter _koyTeker = new WheelCounter();
        private System.Func<double, double, double> _yukseklik; private System.Func<float, float, bool> _gorur, _binali;
        private double _yerX, _yerY; private TownMap _yerHarita; private bool _yerCizili, _susDegisti, _koyAcildi; // Çizilmiş önizleme; gizlenecek süs

        private Bina[] _kamplar; private int _kampKlas = -1; private Nokta _kampAtes; // Çizimler (BinaVeri.json), çizili olanın karakteri, ocağın ışığı

        /// <summary>Kurulmadıysa null.</summary>
        private Village Koyum => _koyler.Village;
        private bool Olu => !Benim.IsAlive || _ad == "olme";
        private bool AracVar => _kurSec || _arac != null;
        /// <summary>Karakterin mantıktaki yeri: ekrandaki yer iki tik arasında yumuşatılır, inşa kuralları gerçeğine bakar.</summary>
        private Vector2 KoyBen => _x != _gorX || _y != _gorY ? new Vector2(_x, _y) : new Vector2(_mx, _my);
        /// <summary>Köyün binaları bundan uzakta olmaz; bu kadar yakınken inşa menüsü görünür.</summary>
        private float KoyAlan => (float)_koyler.Settings.BuildRadius + 4;
        private bool KoyYakin => Koyum != null && KoyUzak(_x, _y) < KoyAlan + 12;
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
            GoldMines madenler = MadenKur(zemin, yol); BinaAyarOku();
            _koyler = new VillageWorld(zemin, yol, new VillageSettings(buildRadius: _altinAyar.BuildRadius), new TownSettings(startGold: _altinAyar.StartGold, buildings: _binaAyar), madenler, _dunyaSaati);
            _yerCiz = new SitePreview(transform, _v.Yukseklik);
            _yukseklik = (a, b) => _v.Yukseklik((float)a, (float)b); _gorur = (x, y) => Gorur(x, y);
            _binali = (x, y) => Koyum.Town.BuildingAt(Koyum.Grid.CellAt(x, y)) != null; _yerCizili = _susDegisti = _koyAcildi = false; _susAlan = null;
            _savas = null; _v.Dolu = (a, b, pay) => KoyDolu(a, b, pay) || _savas != null && _savas.IsBlocked(a, b, pay); _arac = null; _koyBasili = _kurSec = false; _kurYer = null;
            _kamplar = JsonUtility.FromJson<BinaDosya>(Resources.Load<TextAsset>("Harita/BinaVeri").text).binalar; _kampKlas = -1; _kampAtes = null;
        }

        private void KoySil() { _koyCiz?.Dispose(); _yerCiz?.Dispose(); _koyCiz = null; _yerCiz = null; }

        private SiteVerdict KurUygun(float x, float y, out TownMap harita)
        {
            Vector2 ben = KoyBen; SiteVerdict s = _koyler.Check(x, y, ben.x, ben.y, Govde, out harita);
            if (s != SiteVerdict.Ok) return s;
            float X = (float)VillageWorld.Snap(x), Y = (float)VillageWorld.Snap(y);
            bool bos = Gorur(X, Y) && !(KampVar && Icinde(_kampYeri, X, Y, 6)) && !(SavasVar && Icinde(_savasYeri, X, Y, 6));
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && Mathf.Abs(m.x - X) < 4 && Mathf.Abs(m.y - Y) < 4) bos = false; // Binanın içinde kalırdı
            foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsAlive && Mathf.Abs(r.X - X) < 4 && Mathf.Abs(r.Y - Y) < 4) bos = false;
            if (bos) return s;
            harita = null; return SiteVerdict.Reserved;
        }

        private static string Neden(SiteVerdict s)
        {
            switch (s)
            {
                case SiteVerdict.Ok: return "Uygun";
                case SiteVerdict.AlreadyFounded: return "Ana binanı zaten kurdun";
                case SiteVerdict.TooFar: return "Çok uzak, yaklaş";
                case SiteVerdict.PlayerInWay: return "Üstünde duruyorsun, kenara çekil";
                case SiteVerdict.Closed: return "Su, dağ ya da harita kenarı";
                case SiteVerdict.Reserved: return "Burası dolu: kamp, çıkış, yaratık ya da özel yer";
                case SiteVerdict.Obstacle: return "Ağaç, kaya ya da kaynak var";
                case SiteVerdict.BlocksExit: return "Çıkışını kapatır";
                case SiteVerdict.Steep: return "Zemin düz değil";
                default: return "Madene ya da yatağa çok yakın";
            }
        }

        /// <returns>Kurulduysa "Uygun", kurulmadıysa nedeni.</returns>
        private string Kur(float x, float y)
        {
            if (Olu) { AracBirak(); return OluNeden; }
            SiteVerdict s = KurUygun(x, y, out _);
            if (s == SiteVerdict.Ok) { Vector2 ben = KoyBen; s = _koyler.TryFound(x, y, ben.x, ben.y, Govde); }
            if (s != SiteVerdict.Ok) { Mesaj(Neden(s), 3); return Neden(s); }
            Koyum.Town.Happened += KoyOldu;
            _koyCiz = new VillageView(Koyum, transform, _v.Yukseklik); _susDegisti = true;
            KoyAltini(); AracBirak(); Mesaj("Ana bina kuruluyor", 3);
            return Neden(s);
        }

        private const string OluNeden = "Karakter ölü";

        private void KoyOldu(TownEvent o)
        {
            if (o.Kind != TownEventKind.MineEmptied && BinaOldu(o)) return;
            if (o.Kind == TownEventKind.Placed || o.Kind == TownEventKind.Demolished) _susDegisti = true;
            if (o.Kind == TownEventKind.MineEmptied) { Mesaj(YatakAd(o.Building.Ore.Resource) + " tükendi", 5); Cal(_sesKirik, .5f); return; }
            if (o.Kind != TownEventKind.Refused) return;
            Mesaj(o.Refusal == PlaceResult.NotOpen ? "Önce ana bina bitmeli" : o.Tool == TownTool.Demolish ? "Burada yıkılacak bir şey yok"
                : o.Refusal == PlaceResult.NotOre ? "Maden yalnız cevhere kurulur" : o.Refusal == PlaceResult.NoGold ? "Altın yetmiyor"
                : o.Refusal == PlaceResult.NoMaterial ? "Odun ya da taş yetmiyor" : o.Refusal == PlaceResult.NotWood ? "Oduncu kampı yalnız odunluğun üstüne kurulur"
                : o.Refusal == PlaceResult.NotStone ? "Taş ocağı yalnız taş yatağına ya da altın madenine kurulur" : o.Refusal == PlaceResult.MaxLevel ? "En yüksek seviyede"
                : o.Tool == TownTool.Upgrade ? "Burada yükseltilecek bir bina yok"
                : Koyum.World.IsObstacle(o.Cell) ? "Buraya inşa edilemez" : o.Tool == TownTool.Build ? "Sığmıyor: ağaç, kaya, bina ya da biri var" : "Yer dolu", 2);
        }

        // ------------------------------------------------------------------ kare
        private void KoyAksin()
        {
            if (Olu && AracVar) AracBirak();
            if (Koyum == null) return;
            if (!_koyAcildi && Koyum.Main.IsDone) { _koyAcildi = true; Mesaj("Ana bina bitti. " + (Koyum.Town.Map.Mines.Count > 0 ? "Yatakların üstüne bina kurup conveyor bağlayabilirsin" : "Alanında yatak yok, kaynakları F ile topla"), 6); }
            KoyOyuncu();
            if (_arac != null && !KoyYakin) AracBirak();
        }

        /// <summary>Köyün dünya saatindeki adımı: önce karakterin yeri, çekildiği hücreye aynı tikte bant konabilir.</summary>
        private void KoyAdim()
        {
            if (Koyum == null) return;
            Koyum.BuildSpeed = Gucum == null ? 1 : Gucum.Scale(SkillStat.CraftSpeed); // ağaçtaki craft ve inşa hızı
            TehditTopla(); Koyum.SetVisitor(_x, _y, Govde); _koyler.Tick(); KuleVurdu();
        }

        /// <summary>Karakterin bastığı hücrelere bina konamaz.</summary>
        private void KoyOyuncu() { Vector2 ben = KoyBen; Koyum.SetVisitor(ben.x, ben.y, Govde); }

        private bool KoyDolu(float x, float y, float pay) => Koyum != null && KoyUzak(x, y) < KoyAlan && Koyum.Hits(x, y, Mathf.Max(pay, Govde));

        /// <summary>Binaya değince kenarından kayar. Ittir gibi itilen uzaklığı verir.</summary>
        private float KoyIttir(ref float X, ref float Y)
        {
            if (Koyum == null || KoyUzak(X, Y) >= KoyAlan) return 0;
            double x = X, y = Y, g = Koyum.PushOut(ref x, ref y, Govde);
            if (g > 0) { X = (float)x; Y = (float)y; }
            return (float)g;
        }

        // ------------------------------------------------------------------ fare
        private void AracBirak() { Koyum?.Town.Clear(); _koyBasili = _kurSec = false; _kurYer = null; _arac = null; }
        private void AracSec(TownTool? a) { AracBirak(); _arac = a; }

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

        private void KoyBas(Cell h)
        {
            KoyOyuncu();
            if (MadenKilitler(_arac.Value, h)) { Mesaj("Burada yaratık var", 2); return; }
            BedelHazirla(_arac.Value, h); Koyum.Town.Press(_arac.Value, h, KoyYon(h)); _koyBasili = true; _koySon = h;
        }

        /// <summary>Yaratığın değdiği hücreye konan bina onu içinde kilitlerdi. Banttan geçilir.</summary>
        private bool MadenKilitler(TownTool a, Cell h)
        {
            if (a != TownTool.Build) return false;
            BuildingKind tur = Koyum.Town.Chosen; if (tur == BuildingKind.LumberCamp || tur == BuildingKind.Quarry) return false; // yatağın yeri zaten engel
            int n = _binaAyar.Find(tur).Size; Cell kose = TownSim.CornerAt(h, n);
            for (int i = 0; i < n * n; i++)
            {
                var c = new Cell(kose.X + i % n, kose.Y + i / n);
                foreach (Yaratik m in _v.Yaratiklar) if (m.Var && KoyUzak(m.x, m.y) < KoyAlan && Koyum.Touches(c, m.x, m.y, YaratikPay)) return true;
                foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsAlive && KoyUzak(r.X, r.Y) < KoyAlan && Koyum.Touches(c, r.X, r.Y, YaratikPay)) return true;
            }
            return false;
        }

        private Direction KoyYon(Cell h) => Koyum.Town.SuggestDirection(h, Direction.Up);

        private void KoyFare(Mouse f, Vector2 p)
        {
            if (f.rightButton.wasPressedThisFrame && AracVar) AracBirak();
            if (!_koyBasili) return;
            if (SayfaAcik || !Application.isFocused || Time.timeScale <= 0) { KoyKes(); return; }
            // Karakter yürürken kamera kayar; yalnız farenin kendisi oynarsa sürüklemedir
            if (!_koySurukle && (p - _koyBasis).magnitude >= KoySurukleEsik * _ol) _koySurukle = true;
            if (_koySurukle && _arac == TownTool.Build) BedelHazirla(TownTool.Build, _koySon); // sur örerken malzeme üstünden de gelir
            if (_koySurukle && !ArayuzdeMi(p) && KoyHucre(p, out Cell h) && !h.Equals(_koySon)) { _koySon = h; Koyum.Town.DragTo(h); }
            if (!f.leftButton.isPressed) { Koyum.Town.Release(); _koyBasili = false; }
        }

        private void KoyKes() { if (_koyBasili) Koyum.Town.Interrupt(); _koyBasili = false; }
        private void OnApplicationFocus(bool odak) { if (!odak && _koyler != null) KoyKes(); }

        /// <summary>Araç seçili ve imleç bandın üstündeyse tekerlek bandı çevirir. false: kamera yakınlaşır.</summary>
        private bool KoyTekerlek(Vector2 p, float w)
        {
            if (_arac == null || _koyBasili || SayfaAcik || ArayuzdeMi(p) || !KoyHucre(p, out Cell h) || !Koyum.Town.IsBelt(h)) return false;
            int n = _koyTeker.Add(w, Time.unscaledTimeAsDouble);
            if (n != 0 && Time.timeScale > 0) Koyum.Town.Rotate(h, -n);
            return true;
        }

        // ------------------------------------------------------------------ görüntü
        private void KoyDiz()
        {
            YerSecimiDiz();
            if (Koyum == null) return;
            if (_susDegisti)
            {
                float X = (float)Koyum.Grid.CentreX, Y = (float)Koyum.Grid.CentreY, x0 = X - 4, y0 = Y - 4, x1 = X + 4, y1 = Y + 4;
                foreach (TownBuilding b in Koyum.Town.Buildings) { GridPoint q = Koyum.MiddleOf(b); x0 = Mathf.Min(x0, (float)q.X - 4); x1 = Mathf.Max(x1, (float)q.X + 4); y0 = Mathf.Min(y0, (float)q.Y - 4); y1 = Mathf.Max(y1, (float)q.Y + 4); }
                _susAlan = _susAlan.HasValue ? Birlesim(_susAlan.Value, Rect.MinMaxRect(x0, y0, x1, y1)) : Rect.MinMaxRect(x0, y0, x1, y1); // yıkılanın yeri de tazelensin
                _c.SusGizle(_susAlan.Value.xMin, _susAlan.Value.yMin, _susAlan.Value.xMax, _susAlan.Value.yMax, _binali); _susDegisti = false;
            }
            KampDiz();
            if (KoyUzak(_x, _y) > 140) { _koyCiz.Hide(); return; }
            _koyCiz.Draw(_gorur, Koyum.IsBesieged ? 1 : _koyler.Clock.Blend, _t); // kuşatmada bant durur, arada titremesin
            if (_arac == null || SayfaAcik) { _koyCiz.HideMarks(); return; }
            Cell? imlec = _fareVar && !_koyBasili && !ArayuzdeMi(_fare) && KoyHucre(_fare, out Cell h) ? h : (Cell?)null;
            Cell odak = imlec ?? (_koyBasili ? _koySon : Koyum.Grid.CellAt(_x, _y));
            _koyCiz.DrawMarks(_arac.Value, imlec, odak, imlec.HasValue ? KoyYon(imlec.Value) : default, imlec.HasValue && MadenKilitler(_arac.Value, imlec.Value));
        }

        /// <summary>Ana bina, oynanan karakterin o seviyedeki binasıdır. Karakter değişirse bina da onunki olur.</summary>
        private void KampDiz()
        {
            if (Koyum.Main.IsDone && _kampAtes == null)
            {
                _kampAtes = new Nokta { x = (float)Koyum.Grid.CentreX, y = (float)Koyum.Grid.CentreY + 3 };
                System.Array.Resize(ref _v.Isiklar, _v.Isiklar.Length + 1); _v.Isiklar[_v.Isiklar.Length - 1] = _kampAtes;
            }
            if (_kampAtes != null) _kampAtes.r = _secili == 2 || _secili == 4 ? .01f : 8; // Mavi ve turkuaz ateş çevreyi turuncuya boyamasın
            if (_kampKlas == _secili) return;
            _kampKlas = _secili; _koyCiz.SetCharacter(_secili); Bina b = System.Array.Find(_kamplar, k => k.klas == _secili && k.seviye == Koyum.Main.Level);
            if (b == null) { Debug.LogError("Ana bina çizimi yok: karakter " + _secili + ", seviye " + Koyum.Main.Level); return; }
            // Atlas 4x4 kare; çizim karenin üst 1008/1024'ünü kaplar (HaritaBina ile aynı)
            const float kare = .25f, pay = 1008f / 4096;
            _koyCiz.SetMain(Resources.Load<Texture2D>("Harita/AtlasBina" + (b.atlas + 1)),
                new Rect(b.hucre % 4 * kare, 1 - b.hucre / 4 * kare - pay, kare, pay), b.boy, pay / kare);
        }

        private Rect? _susAlan;
        private static Rect Birlesim(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        private string _yerNeden = "";
        private void YerSecimiDiz()
        {
            float x = 0, y = 0; bool goster = _kurSec && !SayfaAcik;
            if (goster && _kurYer.HasValue) { x = _kurYer.Value.x; y = _kurYer.Value.y; }
            else if (goster) goster = _fareVar && !ArayuzdeMi(_fare) && ZeminNoktasi(_fare, out x, out y);
            if (!goster) { _yerNeden = ""; _yerCiz.Hide(); _yerCizili = false; return; }
            _yerNeden = Neden(KurUygun(x, y, out TownMap harita)); if (harita != null) _yerNeden += harita.Mines.Count > 0 ? ", alanda " + AlandaNe(harita) : ", alanda yatak yok";
            double X = VillageWorld.Snap(x), Y = VillageWorld.Snap(y);
            if (_yerCizili && X == _yerX && Y == _yerY && harita == _yerHarita) return; // Çizim zaten bu
            _yerCiz.Draw(x, y, _koyler.Settings, harita); _yerX = X; _yerY = Y; _yerHarita = harita; _yerCizili = true;
        }

        private static string AlandaNe(TownMap h)
        {
            int a = 0, o = 0, t = 0; foreach ((Cell _, OreMine m) in h.Mines) if (m.Resource == Resource.Gold) a++; else if (m.Resource == Resource.Wood) o++; else t++;
            return a + " altın madeni, " + o + " odunluk, " + t + " taş yatağı";
        }

        /// <summary>Binanın üstünde inşaat çubuğu.</summary>
        private void KoyInsaat()
        {
            BinaCubuk();
            if (Koyum == null || Koyum.Main.IsDone) return;
            float x = (float)Koyum.Grid.CentreX, y = (float)Koyum.Grid.CentreY; if (!Gorur(x, y)) return;
            Vector2 p = Ekran(x, y, _v.Yukseklik(x, y) + 4); var r = new Rect(p.x - 60, p.y - 8, 120, 14);
            Kutu(r, Murekkep); Kutu(new Rect(r.x + 2, r.y + 2, 116 * (float)Koyum.Main.Progress, 10), Turuncu);
            Yazi(new Rect(r.x, r.y - 21, 120, 20), Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn", 14, Kagit, TextAnchor.UpperCenter, true);
        }

        // ------------------------------------------------------------------ inşa menüsü
        private void KoyMenu()
        {
            if (Koyum != null && !KoyYakin) return;
            if (Koyum != null) { InsaMenu(); return; }
            const float w = 84, ara = 6; const int n = 3;
            float en = n * w + (n - 1) * ara + 20, x = _gen - en - 12, y = _yuk - 92 - (_panel ? 172 : 0);
            var r = new Rect(x, y, en, 80); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            string ipucu = Olu ? OluNeden : _kurSec ? _yerNeden.Length > 0 ? _yerNeden : "Yer seç. Sağ tık: bırak" : "Ana binanı istediğin yere kur (tek hak)";
            Yazi(new Rect(x - 190, y - 24, en + 190, 20), ipucu, 14, Kagit, TextAnchor.UpperRight);
            float ustY = y; x += 10; y += 30;
            bool Dug(string m, bool secili, bool etkin)
            {
                var k = new Rect(x, y, w, 40); x += w + ara;
                if (etkin) return Dugme(k, m, secili, 13);
                Kutu(k, new Color(.25f, .23f, .2f, .8f)); Yazi(k, m, 13, new Color(.6f, .57f, .5f), TextAnchor.MiddleCenter); return false;
            }
            if (Dug("Ana bina\nücretsiz", _kurSec, !Olu)) { bool ac = !_kurSec; AracBirak(); _kurSec = ac; }
            Dug("Conveyor", false, false); Dug("Binalar", false, false);
            if (_kurYer.HasValue) KurOnay(ustY - 26);
        }

        private void KurOnay(float altY)
        {
            var r = new Rect(_gen - 330 - 12, altY - 92, 330, 84); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .92f)); Cerceve(r, Turuncu);
            Yazi(new Rect(r.x, r.y + 8, r.width, 20), "Ana bina buraya kurulsun mu? Sonra taşınamaz.", 14, Kagit, TextAnchor.UpperCenter);
            Vector2 yer = _kurYer.Value; GUI.enabled = Time.unscaledTime - _kurAn >= OnayBekle; // Kapalıyken basış da sayılmaz
            if (Dugme(new Rect(r.x + 12, r.y + 36, 148, 38), "Kur", true, 16)) { _kurYer = null; Kur(yer.x, yer.y); }
            if (Dugme(new Rect(r.x + 170, r.y + 36, 148, 38), "Vazgeç", false, 16)) _kurYer = null;
            GUI.enabled = true;
        }

        // ------------------------------------------------------------------ editör denemesi
        /// <summary>
        /// Haritada nokta: koy uygun x y (nedenini yazar), koy kur x y (onay sormaz). Köyde hücre, ana binanın ortasına göre
        /// x doğuya, y kuzeye: koy arac ana|bant|yik|yukselt|yok ya da bina adı (LumberCamp...), koy koy x y, koy surukle x1 y1 x2 y2,
        /// koy cevir x y, koy vur x y darbe, koy baskin [uzaklık], koy ver altın odun taş, koy sinif 0-3, koy durum.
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
            if (is_ == "kur") return Kur(S(2), S(3)) + "; " + KoyDurum();
            if (Olu && is_ != "durum" && !(is_ == "arac" && p[2] == "yok")) return OluNeden;
            if (is_ == "arac" && p[2] == "ana") { AracBirak(); _kurSec = Koyum == null; return KoyDurum(); }
            if (is_ == "arac" && p[2] == "yok") { AracBirak(); return KoyDurum(); }
            if (is_ == "durum") return KoyDurum();
            if (Koyum == null) return "köy yok, önce: koy kur x y";

            Cell H(int i) => Koyum.Grid.FromCentre(int.Parse(p[i]), int.Parse(p[i + 1]));
            if (is_ == "arac" && System.Enum.TryParse(p[2], out BuildingKind tur)) { AracSec(TownTool.Build); Koyum.Town.Chosen = tur; }
            else if (is_ == "arac") AracSec(p[2] == "bant" ? TownTool.Belt : p[2] == "yik" ? TownTool.Demolish : p[2] == "yukselt" ? TownTool.Upgrade : (TownTool?)null);
            else if (is_ == "sinif") { AracBirak(); _sinif = (BinaSinifi)int.Parse(p[2]); }
            else if (is_ == "baskin") return _yar.StartTrialRaid(0, p.Length > 2 ? S(2) : 40) == null ? "Boynuzlu kampı yok" : BaskinYazi();
            else if (is_ == "vur") { TownBuilding b = Koyum.Town.BuildingAt(H(2)); if (b != null) Koyum.Town.Strike(b.Id, int.Parse(p[4])); }
            else if (is_ == "ver") { Koyum.Town.Deposit(int.Parse(p[2])); Koyum.Town.Deposit(Resource.Wood, int.Parse(p[3]), true); Koyum.Town.Deposit(Resource.Stone, int.Parse(p[4]), true); }
            else if ((is_ == "koy" || is_ == "surukle") && _arac == null) return "önce araç seç: koy arac bant|yik|bina";
            else if (is_ == "koy") { KoyBas(H(2)); Koyum.Town.Release(); _koyBasili = false; }
            else if (is_ == "surukle") { KoyBas(H(2)); Koyum.Town.DragTo(H(4)); Koyum.Town.Release(); _koyBasili = false; }
            else if (is_ == "cevir") Koyum.Town.Rotate(H(2), 1);
            else return "bilinmeyen köy komutu " + is_;
            return KoyDurum();
        }

        private string KoyDurum()
        {
            if (Koyum == null) return $"köy yok, ana bina aracı {(_kurSec ? "seçili" : "seçili değil")} mesaj {_mesaj}";
            TownSim s = Koyum.Town; int bantli = 0; string cevher = "", bina = "";
            foreach (TownBuilding b in s.Buildings)
            {
                if (b.Item != null) bantli++;
                Cell c = Koyum.Grid.OffsetOf(b.Cell);
                if (b.Ore != null) cevher += $" {KaynakId(b.Ore.Resource)}({c.X + 1},{c.Y + 1}) {b.Ore.Left}/{b.Ore.Total}{(b.IsBareDeposit ? "" : " " + b.Kind + b.Level + " " + b.Blows + "/" + b.MaxBlows + (Koyum.Town.IsConnected(b) ? " bağlı" : " bağsız"))}";
                else if (b.Kind == BuildingKind.Belt) bina += $" bant{"↑→↓←"[(int)b.Direction]}({c.X},{c.Y})";
                else if (b.Kind != BuildingKind.Centre) bina += $" {b.Kind}{b.Level}({c.X},{c.Y}) {b.Blows}/{b.MaxBlows}";
            }
            for (int y = 0; y < Koyum.Grid.Size; y++) for (int x = 0; x < Koyum.Grid.Size; x++)
                if (s.Map.IsOre(new Cell(x, y))) { Cell c = Koyum.Grid.OffsetOf(new Cell(x, y)); cevher += $" ({c.X},{c.Y})"; }
            return $"köy {Koyum.Grid.CentreX} {Koyum.Grid.CentreY} seviye {Koyum.Main.Level} bina {_kampKlas} inşaat %{Koyum.Main.Progress * 100:0} araç {(_arac.HasValue ? _arac.ToString() : "yok")} altın {s.Gold} odun {s.Wood} taş {s.Stone} yer {s.Storage} silah {_gerec.Weapon} zırh {_gerec.Armour} uçan {Koyum.Towers.Flying.Count} çıkan {s.Ledger.Mined} gelen {s.Ledger.Delivered} bantta {bantli} tik {_koyler.Clock.Tick} cevher yeri{cevher} binalar{bina} mesaj {_mesaj}";
        }
    }
}
