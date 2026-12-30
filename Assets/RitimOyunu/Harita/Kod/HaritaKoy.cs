using System.Collections.Generic;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Haritadaki köyler: her base'in ana binası ve çevresindeki inşa alanı. Kurallar Game/Town ve Game/Koy'dadır;
    /// burada yalnız fare, menü, çarpışma ve görüntü haritaya bağlanır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float Govde = .6f;       // Karakterin yarıçapı; Ittir de bunu kullanır
        private const float KoyMenuUzak = 30;  // Base'ine bu kadar yakınken menü görünür
        private const float KoySurukleEsik = 8; // Ekran noktası; bundan az oynayan fare tıktır

        private VillageWorld _koyler; private VillageView[] _koyCiz;
        private TownTool? _arac;
        private bool _koyBasili, _koySurukle; private Vector2 _koyBasis; private Cell _koySon;
        private readonly WheelCounter _koyTeker = new WheelCounter();

        private Village Koyum => _koyler.Villages[_ben];
        private bool KoyYakin => Uz(_v.Bazlar[_ben].x - _x, _v.Bazlar[_ben].y - _y) < KoyMenuUzak;

        /// <summary>Haritanın yürünürlük ve engel bilgisini köye verir.</summary>
        private sealed class KoyZemini : IVillageGround
        {
            private readonly HaritaVeri _v;
            public KoyZemini(HaritaVeri v) => _v = v;
            public bool IsOpen(double x, double y) => _v.ZeminUygun((float)x, (float)y);

            public IEnumerable<GroundObstacle> ObstaclesNear(double x, double y, double distance)
            {
                // Harita engelleri 8 birimlik karelerde tutar; karenin dışındakiler de yarıçaplarından 1,5 fazlasıyla kayıtlıdır
                for (double b = y - distance; ; b = System.Math.Min(b + 8, y + distance))
                {
                    for (double a = x - distance; ; a = System.Math.Min(a + 8, x + distance))
                    {
                        foreach (int i in _v.Engeller((float)a, (float)b)) { Vector4 e = _v.Engel(i); yield return new GroundObstacle(e.x, e.y, e.z); }
                        if (a >= x + distance) break;
                    }
                    if (b >= y + distance) break;
                }
                foreach (Kaynak p in _v.Kaynaklar) yield return new GroundObstacle(p.x, p.y, p.r);
            }
        }

        // ------------------------------------------------------------------ kurulum
        /// <summary>Çizimler kurulmadan önce çağrılır: ana bina, base ortasındaki ateşin yerini alır (ışığı kalır).</summary>
        private void KoyKur()
        {
            int ates = _v.Cizim["ates"]; var kalan = new List<float>(_v.Nesneler.Length);
            for (int i = 0; i < _v.Nesneler.Length; i += 6)
            {
                float x = _v.Nesneler[i], y = _v.Nesneler[i + 1];
                if ((int)_v.Nesneler[i + 4] == ates && System.Array.Exists(_v.Bazlar, b => Uz(b.x - x, b.y - y) < 3)) continue;
                for (int j = 0; j < 6; j++) kalan.Add(_v.Nesneler[i + j]);
            }
            _v.Nesneler = kalan.ToArray();

            _koyler = new VillageWorld(); var zemin = new KoyZemini(_v); var ayar = new VillageSettings();
            _koyCiz = new VillageView[_v.Bazlar.Length];
            for (int i = 0; i < _v.Bazlar.Length; i++)
            {
                Village k = _koyler.Add(_v.Bazlar[i].x, _v.Bazlar[i].y, ayar, new TownSettings(), zemin);
                k.Town.Happened += KoyOldu; // Yalnız oyuncunun işlerinde gelir
                _koyCiz[i] = new VillageView(k, transform, _v.Yukseklik);
            }
            _v.Dolu = KoyDolu; _arac = null; _koyBasili = false;
        }

        private void KoySil() { if (_koyCiz != null) foreach (VillageView c in _koyCiz) c.Dispose(); _koyCiz = null; }

        private void KoyOldu(TownEvent o)
        {
            if (o.Kind != TownEventKind.Refused) return;
            Mesaj(o.Tool == TownTool.Demolish ? "Burada yıkılacak bir şey yok" : o.Refusal == PlaceResult.NotOre ? "Maden yalnız cevhere kurulur"
                : o.Refusal == PlaceResult.NoGold ? "Altın yetmiyor" : Koyum.World.IsObstacle(o.Cell) ? "Buraya inşa edilemez" : "Yer dolu", 2);
        }

        // ------------------------------------------------------------------ kare
        private void KoyAksin()
        {
            _koyler.Advance(Time.deltaTime);
            KoyOyuncu();
            if (_arac != null && !KoyYakin) AracSec(null);
        }

        /// <summary>Karakterin bastığı hücrelere bina konamaz.</summary>
        private void KoyOyuncu() { foreach (Village k in _koyler.Villages) k.SetVisitor(_x, _y, Govde); }

        private bool KoyDolu(float x, float y, float pay)
        {
            foreach (Village k in _koyler.Villages) if (Uz((float)k.Grid.CentreX - x, (float)k.Grid.CentreY - y) < 30 && k.Hits(x, y, Mathf.Max(pay, Govde))) return true;
            return false;
        }

        /// <summary>Binaya değince kenarından kayar. Ittir gibi itilen uzaklığı verir.</summary>
        private float KoyIttir(ref float X, ref float Y)
        {
            foreach (Village k in _koyler.Villages)
            {
                if (Uz((float)k.Grid.CentreX - X, (float)k.Grid.CentreY - Y) >= 30) continue;
                double x = X, y = Y, g = k.PushOut(ref x, ref y, Govde);
                if (g > 0) { X = (float)x; Y = (float)y; return (float)g; }
            }
            return 0;
        }

        // ------------------------------------------------------------------ fare
        private void AracSec(TownTool? a) { Koyum.Town.Clear(); _koyBasili = false; _arac = a; }

        private bool KoyHucre(Vector2 ekran, out Cell h)
        {
            Ray r = kamera.ScreenPointToRay(ekran); Vector3 o = r.origin, d = r.direction; h = default;
            if (!TerrainPick.TryHit(o.x, -o.z, o.y, d.x, -d.z, d.y, 260, (x, y) => _v.Yukseklik((float)x, (float)y), out double X, out double Y)) return false;
            h = Koyum.Grid.CellAt(X, Y); return Koyum.World.Contains(h);
        }

        /// <summary>Araç seçiliyken sol tık inşa eder. false: tık haritanındır (saldırı).</summary>
        private bool KoyTik(Vector2 p)
        {
            if (_arac == null) return false;
            if (!Application.isFocused || Time.timeScale <= 0) return true;
            if (!KoyHucre(p, out Cell h)) { Mesaj("Burası köy alanının dışında", 2); return true; }
            KoyBas(h); _koyBasis = p; _koySurukle = false;
            return true;
        }

        private void KoyBas(Cell h) { KoyOyuncu(); Koyum.Town.Press(_arac.Value, h, KoyYon(h)); _koyBasili = true; _koySon = h; }
        private Direction KoyYon(Cell h) => Koyum.Town.SuggestDirection(h, Direction.Up);

        private void KoyFare(Mouse f, Vector2 p)
        {
            if (f.rightButton.wasPressedThisFrame && _arac != null) AracSec(null);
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
            for (int i = 0; i < _koyCiz.Length; i++)
            {
                Yer b = _v.Bazlar[i];
                if (Mathf.Abs(b.x - _x) > 100 || Mathf.Abs(b.y - _y) > 100) { _koyCiz[i].Hide(); continue; }
                _koyCiz[i].Draw((x, y) => Gorur(x, y), i == _ben, b.kesif, _koyler.Clock.Blend, _t);
                if (i != _ben || _arac == null || _harita) { _koyCiz[i].HideMarks(); continue; }
                Cell? imlec = _fareVar && !_koyBasili && !ArayuzdeMi(_fare) && KoyHucre(_fare, out Cell h) ? h : (Cell?)null;
                _koyCiz[i].DrawMarks(_arac.Value, imlec, imlec.HasValue ? KoyYon(imlec.Value) : default);
            }
        }

        // ------------------------------------------------------------------ inşa menüsü
        private void KoyMenu()
        {
            if (!KoyYakin) return;
            TownSim s = Koyum.Town; const float w = 84, ara = 6;
            float en = 5 * w + 4 * ara + 20, x = _gen - en - 12, y = _yuk - 92 - (_panel ? 172 : 0);
            var r = new Rect(x, y, en, 80); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .82f)); Cerceve(r, Kagit);
            Yazi(new Rect(x + 10, y + 5, 200, 20), "Altın " + s.Gold, 15, Altin, TextAnchor.UpperLeft, true);
            Yazi(new Rect(x + 105, y + 6, 330, 20), _arac == null ? "Köyün: bina seç" : _arac == TownTool.Mine ? "Cevhere tıkla. Sağ tık: bırak"
                : _arac == TownTool.Belt ? "Sürükle. Banda tık / tekerlek: çevir. Sağ tık: bırak" : "Binaya tıkla, tam iade. Sağ tık: bırak", 13, Kagit);
            x += 10; y += 30;
            void Dug(string m, TownTool a, bool yeter)
            {
                if (yeter) { if (Dugme(new Rect(x, y, w, 40), m, _arac == a, 13)) AracSec(a); } else Kapali(m);
                x += w + ara;
            }
            void Kapali(string m) { Kutu(new Rect(x, y, w, 40), new Color(.25f, .23f, .2f, .8f)); Yazi(new Rect(x, y, w, 40), m, 13, new Color(.6f, .57f, .5f), TextAnchor.MiddleCenter); }
            int maden = s.CostOf(BuildingKind.Mine), bant = s.CostOf(BuildingKind.Belt);
            Dug("Maden\n" + maden + " altın", TownTool.Mine, s.Gold >= maden); Dug("Bant\n" + bant + " altın", TownTool.Belt, s.Gold >= bant); Dug("Yık", TownTool.Demolish, true);
            Kapali("Kule\nyakında"); x += w + ara; Kapali("Duvar\nyakında");
        }

        // ------------------------------------------------------------------ editör denemesi
        /// <summary>
        /// koy arac maden|bant|yik|yok, koy koy x y, koy surukle x1 y1 x2 y2, koy cevir x y, koy durum.
        /// Hücreler ana binanın ortasına göredir: x doğuya, y kuzeye.
        /// </summary>
        private string KoyDene(string[] p)
        {
            Cell H(int i) => Koyum.Grid.FromCentre(int.Parse(p[i]), int.Parse(p[i + 1]));
            string is_ = p.Length > 1 ? p[1] : "durum";
            if (is_ == "arac") AracSec(p[2] == "maden" ? TownTool.Mine : p[2] == "bant" ? TownTool.Belt : p[2] == "yik" ? TownTool.Demolish : (TownTool?)null);
            else if ((is_ == "koy" || is_ == "surukle") && _arac == null) return "önce araç seç: koy arac maden|bant|yik";
            else if (is_ == "koy") { KoyBas(H(2)); Koyum.Town.Release(); _koyBasili = false; }
            else if (is_ == "surukle") { KoyBas(H(2)); Koyum.Town.DragTo(H(4)); Koyum.Town.Release(); _koyBasili = false; }
            else if (is_ == "cevir") Koyum.Town.Rotate(H(2), 1);
            else if (is_ != "durum") return "bilinmeyen köy komutu " + is_;

            TownSim s = Koyum.Town; int bantli = 0; string cevher = "", bina = "";
            foreach (TownBuilding b in s.Buildings)
            {
                if (b.Item != null) bantli++;
                Cell c = Koyum.Grid.OffsetOf(b.Cell);
                if (b.Kind != BuildingKind.Centre) bina += $" {(b.Kind == BuildingKind.Mine ? "maden" : "bant" + "↑→↓←"[(int)b.Direction])}({c.X},{c.Y})";
            }
            for (int y = 0; y < Koyum.Grid.Size; y++) for (int x = 0; x < Koyum.Grid.Size; x++)
                if (s.Map.IsOre(new Cell(x, y))) { Cell c = Koyum.Grid.OffsetOf(new Cell(x, y)); cevher += $" ({c.X},{c.Y})"; }
            return $"köy {_v.Bazlar[_ben].ad} araç {(_arac.HasValue ? _arac.ToString() : "yok")} altın {s.Gold} çıkan {s.Ledger.Mined} gelen {s.Ledger.Delivered} bantta {bantli} tik {_koyler.Clock.Tick} cevher yeri{cevher} binalar{bina} mesaj {_mesaj}";
        }
    }
}
