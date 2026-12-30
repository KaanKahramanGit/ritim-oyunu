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
        private const float KoyMenuUzak = 30;   // Köyüne bu kadar yakınken maden, bant ve yık menüsü görünür
        private const float KoySurukleEsik = 8; // Ekran noktası; bundan az oynayan fare tıktır

        private VillageWorld _koyler; private VillageView _koyCiz; private SitePreview _yerCiz;
        private bool _kurSec; private Vector2? _kurYer; // Ana bina aracı ve onay bekleyen yer
        private TownTool? _arac;
        private bool _koyBasili, _koySurukle; private Vector2 _koyBasis; private Cell _koySon;
        private readonly WheelCounter _koyTeker = new WheelCounter();

        /// <summary>Kurulmadıysa null.</summary>
        private Village Koyum => _koyler.Village;
        private bool KoyYakin => Koyum != null && KoyUzak(_x, _y) < KoyMenuUzak;
        private float KoyUzak(float x, float y) => Uz((float)Koyum.Grid.CentreX - x, (float)Koyum.Grid.CentreY - y);

        // ------------------------------------------------------------------ kurulum
        private void KoyKur()
        {
            var zemin = new GroundMap(N, _v.Yuk, (x, y) => _v.ZeminUygun(x + .5f, y + .5f));
            for (int i = 0; i < _v.EngelSayisi; i++) { Vector4 e = _v.Engel(i); zemin.AddObstacle(e.x, e.y, e.z); }
            foreach (Kaynak p in _v.Kaynaklar) zemin.AddObstacle(p.x, p.y, p.r);
            foreach (Yer p in _v.Yerler) if (p.t == "baz") zemin.AddCamp(p.x, p.y, p.r); else zemin.AddReserved(p.x, p.y, p.r);
            var ayar = new VillageSettings();
            _koyler = new VillageWorld(zemin, ayar, new TownSettings(), new TemporaryOre(ayar.OrePatches));
            _yerCiz = new SitePreview(transform, _v.Yukseklik);
            _v.Dolu = KoyDolu; _arac = null; _koyBasili = _kurSec = false; _kurYer = null;
        }

        private void KoySil() { _koyCiz?.Dispose(); _yerCiz?.Dispose(); _koyCiz = null; _yerCiz = null; }

        private SiteVerdict KurUygun(float x, float y, out TownMap harita)
        {
            SiteVerdict s = _koyler.Check(x, y, _x, _y, Govde, out harita);
            if (s != SiteVerdict.Ok) return s;
            float X = (float)VillageWorld.Snap(x), Y = (float)VillageWorld.Snap(y);
            // Duran yaratığın üstüne bina gelirse içinde kalırdı
            if (Gorur(X, Y) && !System.Array.Exists(_v.Yaratiklar, m => Mathf.Abs(m.x - X) < 4 && Mathf.Abs(m.y - Y) < 4)) return s;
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
                case SiteVerdict.Steep: return "Zemin düz değil";
                default: return "Çevrede cevhere ve banda yer yok";
            }
        }

        private SiteVerdict Kur(float x, float y)
        {
            SiteVerdict s = KurUygun(x, y, out _);
            if (s == SiteVerdict.Ok) s = _koyler.TryFound(x, y, _x, _y, Govde);
            if (s != SiteVerdict.Ok) { Mesaj(Neden(s), 3); return s; }
            Koyum.Town.Happened += KoyOldu;
            _koyCiz = new VillageView(Koyum, transform, _v.Yukseklik);
            AracBirak(); Mesaj("Ana bina kuruluyor", 3);
            return s;
        }

        private void KoyOldu(TownEvent o)
        {
            if (o.Kind != TownEventKind.Refused) return;
            Mesaj(o.Refusal == PlaceResult.NotOpen ? "Önce ana bina bitmeli" : o.Tool == TownTool.Demolish ? "Burada yıkılacak bir şey yok"
                : o.Refusal == PlaceResult.NotOre ? "Maden yalnız cevhere kurulur" : o.Refusal == PlaceResult.NoGold ? "Altın yetmiyor"
                : Koyum.World.IsObstacle(o.Cell) ? "Buraya inşa edilemez" : "Yer dolu", 2);
        }

        // ------------------------------------------------------------------ kare
        private void KoyAksin()
        {
            bool bitti = Koyum != null && Koyum.Main.IsDone;
            _koyler.Advance(Time.deltaTime);
            if (Koyum == null) return;
            if (!bitti && Koyum.Main.IsDone) Mesaj("Ana bina bitti, köyün açıldı", 5);
            KoyOyuncu();
            if (_arac != null && !KoyYakin) AracBirak();
        }

        /// <summary>Karakterin bastığı hücrelere bina konamaz.</summary>
        private void KoyOyuncu() => Koyum.SetVisitor(_x, _y, Govde);

        private bool KoyDolu(float x, float y, float pay) => Koyum != null && KoyUzak(x, y) < 30 && Koyum.Hits(x, y, Mathf.Max(pay, Govde));

        /// <summary>Binaya değince kenarından kayar. Ittir gibi itilen uzaklığı verir.</summary>
        private float KoyIttir(ref float X, ref float Y)
        {
            if (Koyum == null || KoyUzak(X, Y) >= 30) return 0;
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
            bool var_ = TerrainPick.TryHit(o.x, -o.z, o.y, d.x, -d.z, d.y, 260, (a, b) => _v.Yukseklik((float)a, (float)b), out double X, out double Y);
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
            if (!_kurSec && _arac == null) return false;
            if (!Application.isFocused || Time.timeScale <= 0) return true;
            if (_kurSec)
            {
                if (!ZeminNoktasi(p, out float x, out float y)) return true;
                SiteVerdict s = KurUygun(x, y, out _);
                if (s == SiteVerdict.Ok) _kurYer = new Vector2(x, y); else { _kurYer = null; Mesaj(Neden(s), 3); }
                return true;
            }
            if (!KoyHucre(p, out Cell h)) { Mesaj("Burası köy alanının dışında", 2); return true; }
            KoyBas(h); _koyBasis = p; _koySurukle = false;
            return true;
        }

        private void KoyBas(Cell h) { KoyOyuncu(); Koyum.Town.Press(_arac.Value, h, KoyYon(h)); _koyBasili = true; _koySon = h; }
        private Direction KoyYon(Cell h) => Koyum.Town.SuggestDirection(h, Direction.Up);

        private void KoyFare(Mouse f, Vector2 p)
        {
            if (f.rightButton.wasPressedThisFrame && (_kurSec || _arac != null)) AracBirak();
            if (!_koyBasili) return;
            if (_harita || !Application.isFocused || Time.timeScale <= 0) { KoyKes(); return; }
            // Karakter yürürken kamera kayar; yalnız farenin kendisi oynarsa sürüklemedir
            if (!_koySurukle && (p - _koyBasis).magnitude >= KoySurukleEsik * _ol) _koySurukle = true;
            if (_koySurukle && !ArayuzdeMi(p) && KoyHucre(p, out Cell h) && !h.Equals(_koySon)) { _koySon = h; Koyum.Town.DragTo(h); }
            if (!f.leftButton.isPressed) { Koyum.Town.Release(); _koyBasili = false; }
        }

        private void KoyKes() { if (_koyBasili) Koyum.Town.Interrupt(); _koyBasili = false; }
        private void OnApplicationFocus(bool odak) { if (!odak && _koyler != null) KoyKes(); }

        /// <summary>Araç seçili ve imleç bandın üstündeyse tekerlek bandı çevirir. false: kamera yakınlaşır.</summary>
        private bool KoyTekerlek(Vector2 p, float w)
        {
            if (_arac == null || _koyBasili || _harita || ArayuzdeMi(p) || !KoyHucre(p, out Cell h) || !Koyum.Town.IsBelt(h)) return false;
            int n = _koyTeker.Add(w, Time.unscaledTimeAsDouble);
            if (n != 0 && Time.timeScale > 0) Koyum.Town.Rotate(h, -n);
            return true;
        }

        // ------------------------------------------------------------------ görüntü
        private void KoyDiz()
        {
            YerSecimiDiz();
            if (Koyum == null) return;
            if (KoyUzak(_x, _y) > 140) { _koyCiz.Hide(); return; }
            _koyCiz.Draw((x, y) => Gorur(x, y), _koyler.Clock.Blend, _t);
            if (_arac == null || _harita) { _koyCiz.HideMarks(); return; }
            Cell? imlec = _fareVar && !_koyBasili && !ArayuzdeMi(_fare) && KoyHucre(_fare, out Cell h) ? h : (Cell?)null;
            _koyCiz.DrawMarks(_arac.Value, imlec, imlec.HasValue ? KoyYon(imlec.Value) : default);
        }

        private string _yerNeden = "";
        private void YerSecimiDiz()
        {
            float x = 0, y = 0; bool goster = _kurSec && !_harita;
            if (goster && _kurYer.HasValue) { x = _kurYer.Value.x; y = _kurYer.Value.y; }
            else if (goster) goster = _fareVar && !ArayuzdeMi(_fare) && ZeminNoktasi(_fare, out x, out y);
            if (!goster) { _yerNeden = ""; _yerCiz.Hide(); return; }
            _yerNeden = Neden(KurUygun(x, y, out TownMap harita));
            _yerCiz.Draw(x, y, _koyler.Settings, harita);
        }

        /// <summary>Binanın üstünde inşaat çubuğu.</summary>
        private void KoyInsaat()
        {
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
            bool kurulu = Koyum != null, acik = kurulu && Koyum.Main.IsDone; TownSim s = Koyum?.Town;
            const float w = 84, ara = 6; int n = kurulu ? 5 : 4;
            float en = n * w + (n - 1) * ara + 20, x = _gen - en - 12, y = _yuk - 92 - (_panel ? 172 : 0);
            var r = new Rect(x, y, en, 80); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            string ipucu = !kurulu ? _kurSec ? _yerNeden.Length > 0 ? _yerNeden : "Yer seç. Sağ tık: bırak" : "Ana binanı istediğin yere kur (tek hak)"
                : !acik ? "Ana bina kuruluyor, " + Mathf.CeilToInt((float)Koyum.Main.SecondsLeft) + " sn"
                : _arac == null ? "Köyün: bina seç" : _arac == TownTool.Mine ? "Cevhere tıkla. Sağ tık: bırak"
                : _arac == TownTool.Belt ? "Sürükle. Banda tık / tekerlek: çevir. Sağ tık: bırak" : "Binaya tıkla, tam iade. Sağ tık: bırak";
            if (kurulu) Yazi(new Rect(x + 10, y + 5, 200, 20), "Altın " + s.Gold, 15, Altin, TextAnchor.UpperLeft, true);
            Yazi(new Rect(x + (kurulu ? 105 : 10), y + 6, 330, 20), ipucu, 13, Kagit);
            float ustY = y; x += 10; y += 30;
            bool Dug(string m, bool secili, bool etkin)
            {
                var k = new Rect(x, y, w, 40); x += w + ara;
                if (etkin) return Dugme(k, m, secili, 13);
                Kutu(k, new Color(.25f, .23f, .2f, .8f)); Yazi(k, m, 13, new Color(.6f, .57f, .5f), TextAnchor.MiddleCenter); return false;
            }
            int maden = acik ? s.CostOf(BuildingKind.Mine) : 0, bant = acik ? s.CostOf(BuildingKind.Belt) : 0;
            if (!kurulu && Dug("Ana bina\nücretsiz", _kurSec, true)) { bool ac = !_kurSec; AracBirak(); _kurSec = ac; }
            if (Dug(acik ? "Maden\n" + maden + " altın" : "Maden", _arac == TownTool.Mine, acik && s.Gold >= maden)) AracSec(TownTool.Mine);
            if (Dug(acik ? "Bant\n" + bant + " altın" : "Bant", _arac == TownTool.Belt, acik && s.Gold >= bant)) AracSec(TownTool.Belt);
            if (Dug("Yık", _arac == TownTool.Demolish, acik)) AracSec(TownTool.Demolish);
            if (kurulu) { Dug("Kule\nyakında", false, false); Dug("Duvar\nyakında", false, false); }
            if (_kurYer.HasValue) KurOnay(ustY);
        }

        private void KurOnay(float altY)
        {
            var r = new Rect(_gen - 330 - 12, altY - 92, 330, 84); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .92f)); Cerceve(r, Turuncu);
            Yazi(new Rect(r.x, r.y + 8, r.width, 20), "Ana bina buraya kurulsun mu? Sonra taşınamaz.", 14, Kagit, TextAnchor.UpperCenter);
            Vector2 yer = _kurYer.Value;
            if (Dugme(new Rect(r.x + 12, r.y + 36, 148, 38), "Kur", true, 16)) { _kurYer = null; Kur(yer.x, yer.y); }
            if (Dugme(new Rect(r.x + 170, r.y + 36, 148, 38), "Vazgeç", false, 16)) _kurYer = null;
        }

        // ------------------------------------------------------------------ editör denemesi
        /// <summary>
        /// Haritada nokta: koy uygun x y (nedenini yazar), koy kur x y (onay sormaz). Köyde hücre, ana binanın ortasına göre
        /// x doğuya, y kuzeye: koy arac ana|maden|bant|yik|yok, koy koy x y, koy surukle x1 y1 x2 y2, koy cevir x y, koy durum.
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
            if (is_ == "kur") return Neden(Kur(S(2), S(3))) + "; " + KoyDurum();
            if (is_ == "arac" && p[2] == "ana") { AracBirak(); _kurSec = Koyum == null; return KoyDurum(); }
            if (is_ == "arac" && p[2] == "yok") { AracBirak(); return KoyDurum(); }
            if (is_ == "durum") return KoyDurum();
            if (Koyum == null) return "köy yok, önce: koy kur x y";

            Cell H(int i) => Koyum.Grid.FromCentre(int.Parse(p[i]), int.Parse(p[i + 1]));
            if (is_ == "arac") AracSec(p[2] == "maden" ? TownTool.Mine : p[2] == "bant" ? TownTool.Belt : p[2] == "yik" ? TownTool.Demolish : (TownTool?)null);
            else if ((is_ == "koy" || is_ == "surukle") && _arac == null) return "önce araç seç: koy arac maden|bant|yik";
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
                if (b.Kind != BuildingKind.Centre) bina += $" {(b.Kind == BuildingKind.Mine ? "maden" : "bant" + "↑→↓←"[(int)b.Direction])}({c.X},{c.Y})";
            }
            for (int y = 0; y < Koyum.Grid.Size; y++) for (int x = 0; x < Koyum.Grid.Size; x++)
                if (s.Map.IsOre(new Cell(x, y))) { Cell c = Koyum.Grid.OffsetOf(new Cell(x, y)); cevher += $" ({c.X},{c.Y})"; }
            return $"köy {Koyum.Grid.CentreX} {Koyum.Grid.CentreY} seviye {Koyum.Main.Level} inşaat %{Koyum.Main.Progress * 100:0} araç {(_arac.HasValue ? _arac.ToString() : "yok")} altın {s.Gold} çıkan {s.Ledger.Mined} gelen {s.Ledger.Delivered} bantta {bantli} tik {_koyler.Clock.Tick} cevher yeri{cevher} binalar{bina} mesaj {_mesaj}";
        }
    }
}
