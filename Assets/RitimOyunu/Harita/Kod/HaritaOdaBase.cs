using System;
using System.Collections.Generic;
using RitimOyunu.Game.Agac.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;
using Tree = RitimOyunu.Game.Agac.Sim.Tree;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Base, depo, kaynak, maden ve ağaçlar odada. Kararı oda sahibi verir; misafir isteğini yollar, çantasına gireni ondan alır ve
    /// ortak dünyanın son hâlini ayrı bir paketle görür (WorldState). Çanta herkesin kendi bilgisayarındadır: bedele katkısını önce
    /// uzatır (Offer), artanı geri gelir. Tek başına oynarken aynı yol doğrudan işler.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const int KaynakPay = 100000;    // "tür × bu + miktar"
        private const int KoruyucuIlk = 1000000; // base koruyucularının ağdaki ilk numarası; herkesin yaratık listesinde yeri farklı olabilir
        private const int DunyaSik = 6, DunyaYine = 15; // ortak dünyaya kaç tikte bir bakılır; alındığı bildirilmezse kaç tikte bir yinelenir

        private int _baseSahip; // base'i kuran; odadaki herkes onun dostu ya da düşmanıdır
        private int[][] _tepsi; // misafirlerin bedel için uzattığı
        private WorldFeed _besleme = new WorldFeed(); private readonly WorldState _dunya = new WorldState(); private int _dunyaSurum, _bildirilenYer = -1, _yiginNo;
        private readonly List<(int Agac, float Yon)> _kesilenler = new List<(int, float)>();

        private static int KaynakKod(int tur, int n) => tur * KaynakPay + n;

        // ------------------------------------------------------------------ yeni oda
        /// <summary>Odaya herkes aynı dünyayla başlar: ağaçlar yerinde, kaynaklar dolu, kaynak çantası boş.</summary>
        private void OdaDunyasi()
        {
            foreach ((int no, _) in _kesilenler) AgacGeri(_orman.Trees[no]);
            _kesilenler.Clear(); _oynayanAgac.Clear(); _kutuk.Clear();
            foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak == null) k.mik = k.Ilk;
            _tepsi = new int[OnlineRules.MaxPlayers][]; for (int i = 0; i < _tepsi.Length; i++) _tepsi[i] = new int[_v.Turler.Length];
            Array.Clear(_altinYer, 0, _altinYer.Length); Array.Clear(_canta, 0, _canta.Length); _bekleyen.Clear();
            _besleme = new WorldFeed(); _dunyaSurum = 0; _bildirilenYer = -1; _sayacVar = false;
        }

        private void AgacGeri(Tree a)
        {
            if (a.State == TreeState.Standing) return;
            _orman.Restore(a); _c.AgacGizle(a.Id, false); int e = _agacEngelIlk[a.Id]; if (e < 0 || _agacEngel[a.Id] >= 0) return;
            Vector4 q = _v.Engel(e); _v.EngelEkle(e); _agacEngel[a.Id] = e; _koyler.AddObstacle(q.x, q.y, q.z);
        }

        // ------------------------------------------------------------------ bedel ve çanta
        private BaseKasa Kasa(int kim) => kim == Ben ? _kasa : new BaseKasa(this, kim);

        /// <summary>Misafir: deponun yetmediği kısmı çantasından oda sahibine uzatır. Tek başına ve oda sahibinde kasa çantayı zaten görür.</summary>
        private void BedeliUzat(int odun, int tas, int altin)
        {
            if (!Misafir) return;
            void Uzat(int tur, int bedel) { int n = Mathf.Min(_canta[tur], bedel - Depoda(tur)); if (n <= 0) return; _canta[tur] -= n; OdaKomut(RoomAction.Offer, KaynakKod(tur, n)); }
            Uzat(TurNo("odun"), odun); Uzat(TurNo("tas"), tas); Uzat(_altinNo, altin);
        }

        private void Haber(int kim, RoomNote ne, int deger) { if (kim == Ben) OdaOldu(ne, kim, deger); else _notlar.Add(_sim.Tick, NoteKind.Room, (int)ne, kim, deger); }
        private void BaseHaber(int kim, BaseNote ne) => Haber(kim, RoomNote.Base, (int)ne);
        private void HerkeseHaber(int kim, BaseNote ne) { if (Online) _notlar.Add(_sim.Tick, NoteKind.Room, (int)RoomNote.Base, kim, (int)ne); OdaOldu(RoomNote.Base, kim, (int)ne); }

        private void KaynakVer(int kim, int tur, int n) { if (n > 0) Haber(kim, RoomNote.GotMaterial, KaynakKod(tur, n)); }
        private void EsyaVer(int kim, ItemSettings e) => Haber(kim, RoomNote.GotItem, _esyaAyar.Encode(e));

        /// <summary>Uzatılıp harcanmayan geri döner.</summary>
        private void TepsiBosalt(int kim)
        {
            if (kim == Ben) return; int[] t = _tepsi[kim];
            for (int i = 0; i < t.Length; i++) { KaynakVer(kim, i, t[i]); t[i] = 0; }
        }

        // ------------------------------------------------------------------ oda sahibi: istekler
        /// <summary>Ortak dünyayla ilgili istek. Tek başına oynarken de buradan geçer.</summary>
        private void DunyaUygula(int kim, RoomAction ne, int deger, int ek)
        {
            Vector2 yer = kim == Ben ? KoyBen : RakipYer(kim); bool canli = _sim.Fighters[kim].IsAlive, bizim = BaseBeni(kim);
            bool Yakin(float x, float y, float d) => canli && Uz(x - yer.x, y - yer.y) < d + 3; // misafirin yeri biraz geç gelir
            bool Koyde() => bizim && canli && KoyUzak(yer.x, yer.y) < KoyMenuUzak + 5;
            switch (ne)
            {
                case RoomAction.Offer: { int t = deger / KaynakPay, n = deger % KaynakPay; if (kim != Ben && t >= 0 && t < _v.Turler.Length && n > 0) _tepsi[kim][t] += n; return; }
                case RoomAction.FoundBase: if (KurKim(kim, deger, ek) != SiteVerdict.Ok) BaseHaber(kim, BaseNote.Refused); break;
                case RoomAction.UpgradeBase when Koyde():
                    switch (Koyum.TryUpgrade(Kasa(kim))) { case BaseResult.Ok: HerkeseHaber(kim, BaseNote.Upgrading); break; case BaseResult.NoResources: BaseHaber(kim, BaseNote.NoResources); break; } break;
                case RoomAction.BuildWall when Koyde():
                {
                    var h = new Game.Sim.Cell(deger & 255, deger >> 8); if (!Koyum.World.Contains(h) || SurKilitler(h) || kim != Ben && Koyum.Touches(h, _x, _y, Govde)) break;
                    BaseResult s = Koyum.TryBuildWall(h, ek == 1, Kasa(kim)); if (s == BaseResult.Ok) { _susDegisti = true; if (kim == Ben) Cal(_sesBlok, .35f); } else if (s == BaseResult.NoResources) BaseHaber(kim, BaseNote.NoResources); break;
                }
                case RoomAction.DemolishWall when Koyde(): if (Koyum.DemolishWall(new Game.Sim.Cell(deger & 255, deger >> 8), Kasa(kim))) { _susDegisti = true; if (kim == Ben) Cal(_sesKirik, .3f); } break;
                case RoomAction.PayBench when Koyde() && BaseBitti:
                {
                    int odun, tas, altin = 0; var is_ = (ItemAction)deger;
                    if (is_ == ItemAction.Forge) { odun = _esyaAyar.Bench.Wood; tas = _esyaAyar.Bench.Stone; altin = Bench.At(_esyaAyar, Koyum.Main.Level).Gold; }
                    else if (is_ == ItemAction.Craft && ek >= 0 && ek < _esyaAyar.Items.Length && _esyaAyar.Items[ek].CanBeCrafted) { odun = _esyaAyar.Items[ek].Wood; tas = _esyaAyar.Items[ek].Stone; }
                    else break;
                    if (is_ == ItemAction.Forge && Koyum.IsBesieged) BaseHaber(kim, BaseNote.Refused);
                    else if (Kasa(kim).TrySpend(odun, tas, altin)) Haber(kim, RoomNote.BenchPaid, deger + ek * 16); else BaseHaber(kim, BaseNote.NoResources);
                    break;
                }
                case RoomAction.StoreItem: { ItemSettings e = _esyaAyar.Decode(deger); if (e == null || e.IsFlask) break; if (!Koyde() || !BaseBitti || !_stash.Add(e)) { EsyaVer(kim, e); BaseHaber(kim, BaseNote.StashFull); } break; }
                case RoomAction.StoreMaterial:
                {
                    int t = deger / KaynakPay, n = deger % KaynakPay; if (t < 0 || t >= _v.Turler.Length) break;
                    int kalan = n - (Koyde() && BaseBitti ? _stash.Add(t, n) : 0); if (kalan > 0) { KaynakVer(kim, t, kalan); BaseHaber(kim, BaseNote.StashFull); } break;
                }
                case RoomAction.TakeItem:
                {
                    Stash s = DepoBul(deger, Koyde() && BaseBitti, Yakin); if (s == null) break; ItemSettings e = null;
                    foreach (StashSlot g in s.Slots) if (g.Item != null && _esyaAyar.Encode(g.Item) == ek) { e = g.Item; break; }
                    if (e != null && s.Take(e)) EsyaVer(kim, e); else BaseHaber(kim, BaseNote.Gone); break;
                }
                case RoomAction.TakeMaterial:
                {
                    Stash s = DepoBul(deger, Koyde() && BaseBitti, Yakin); int t = ek / KaynakPay, n = ek % KaynakPay; if (s == null || t < 0 || t >= _v.Turler.Length) break;
                    n = s.Take(t, n); if (n > 0) KaynakVer(kim, t, n); else BaseHaber(kim, BaseNote.Gone); break;
                }
                case RoomAction.Gather:
                {
                    Kaynak k = KaynakBul(deger); if (k == null || k.mik <= 0 || !Yakin(k.x, k.y, 6)) break;
                    if (k.Yatak != null) { KaynakVer(kim, k.tur, k.Yatak.Dig(_baseAyar, ek)); k.mik = k.Yatak.Pieces(k.max); }
                    else { k.mik--; KaynakVer(kim, k.tur, Mathf.Max(1, k.ver)); }
                    break;
                }
                case RoomAction.BuildMine:
                {
                    Kaynak k = KaynakBul(deger); if (k?.Yatak == null || !bizim || !Yakin(k.x, k.y, MadenUzak)) break;
                    MineResult s = _madenler.TryBuild(deger, k.Yatak, BaseBitti, Kasa(kim));
                    if (s == MineResult.Ok) HerkeseHaber(kim, BaseNote.MineBuilt); else BaseHaber(kim, s == MineResult.NoResources ? BaseNote.NoResources : BaseNote.Refused); break;
                }
                case RoomAction.TakeMine:
                {
                    Mine m = _madenler.At(deger); Kaynak k = KaynakBul(deger); if (m == null || !bizim && Koyum != null || !Yakin(k.x, k.y, MadenUzak)) break;
                    KaynakVer(kim, _altinNo, _madenler.Take(m, ek)); break;
                }
                case RoomAction.FellTree when kim != Ben && deger >= 0 && deger < _orman.Trees.Count:
                {
                    Tree a = _orman.Trees[deger]; if (!Yakin(a.X, a.Y, 8)) break;
                    Vector2 d = Yonu(ek); _orman.FellToward(a, kim, d.x, d.y); break;
                }
                case RoomAction.Work when kim != Ben && deger >= 0 && deger < 10000: _sim.Work(kim, deger / 100.0); return;
                case RoomAction.DropItem: { ItemSettings e = _esyaAyar.Decode(deger); if (e != null && !e.IsFlask) _ortak.Add(deger, yer.x, yer.y); break; }
                case RoomAction.GoldRoom when kim != Ben: _altinYer[kim] = Mathf.Max(0, deger); return;
            }
            TepsiBosalt(kim);
        }

        /// <param name="no">0 depo, yoksa yığın.</param>
        private Stash DepoBul(int no, bool depoAcik, Func<float, float, float, bool> yakin)
        {
            if (no == 0) return depoAcik ? _stash : null;
            Yigin y = _yigin.Find(q => q.No == no); return y != null && !y.Kilitli && yakin(y.X, y.Y, YiginUzak) ? y.Icerik : null;
        }

        private static bool DunyaIsi(RoomAction ne) => ne >= RoomAction.Offer;

        /// <summary>Oda sahibinde: kimsenin yakınında olmadığı nokta zamanla dolar. Yatak dolmaz.</summary>
        private void OdaKaynak()
        {
            if (_t - _sonSim < .7f) return; _sonSim = _t;
            for (int i = 0; i < 3; i++)
            {
                Kaynak k = _v.Kaynaklar[UnityEngine.Random.Range(0, _v.Kaynaklar.Length)]; if (k.Yatak != null || k.mik >= k.Ilk || Uz(k.x - _x, k.y - _y) < 60) continue;
                bool bos = true; foreach (Rakip r in _otekiler) if (r.Hat != null && Uz(k.x - r.X, k.y - r.Y) < 60) bos = false;
                if (bos) k.mik++;
            }
        }

        // ------------------------------------------------------------------ oda sahibi: ortak dünyayı yolla
        private static SlotState Goz(ItemsSettings ayar, StashSlot g) => g.Item != null ? new SlotState { Kind = -1, Count = ayar.Encode(g.Item) } : new SlotState { Kind = g.Kind, Count = g.Count };

        private void DunyaYolla()
        {
            if (_sim.Tick % DunyaSik == 0)
            {
                WorldState s = _dunya; s.Clear(); s.IsLost = _koyler.IsLost; s.Owner = _baseSahip;
                if (Koyum != null)
                {
                    MainBuilding a = Koyum.Main; s.HasBase = true; s.IsDone = a.IsDone; s.IsWorking = a.Progress < 1; s.IsBesieged = Koyum.IsBesieged; s.X = AnaYeri.x; s.Y = AnaYeri.y;
                    s.Level = a.Level; s.Progress = (int)(a.Progress * 1000); s.Health = Mathf.CeilToInt((float)a.Body.Health); s.Capacity = _stash.Capacity;
                    foreach (WallPiece w in Koyum.Walls.Pieces) s.Walls.Add((w.Cell.X, w.Cell.Y, w.IsGate, (float)w.Body.Health));
                    foreach (StashSlot g in _stash.Slots) s.Stash.Add(Goz(_esyaAyar, g));
                }
                else if (s.IsLost) { s.X = _zindanYer.x; s.Y = _zindanYer.y; s.Level = _koruyucu == null ? 0 : _koruyucu.Level; }
                foreach (Yigin y in _yigin)
                {
                    var p = new PileState { Id = y.No, X = y.X, Y = y.Y, IsChest = y.Sandik, IsLocked = y.Kilitli }; foreach (StashSlot g in y.Icerik.Slots) p.Slots.Add(Goz(_esyaAyar, g)); s.Piles.Add(p);
                }
                for (int i = 0; i < _v.Kaynaklar.Length; i++) { Kaynak k = _v.Kaynaklar[i]; if (k.Yatak != null ? k.Yatak.Left != k.Yatak.Max : k.mik != k.Ilk) s.Nodes.Add((i, k.Yatak != null ? k.Yatak.Left : k.mik)); }
                foreach (Mine m in _madenler.All) s.Mines.Add((m.Node, m.Stored, (float)m.Progress));
                s.Trees.AddRange(_kesilenler); _besleme.Offer(s);
            }
            foreach (Rakip r in _otekiler)
            {
                Konuk k = r.Hat; if (k == null || k.SonDunya >= _besleme.Revision || k.YollananDunya == _besleme.Revision && _sim.Tick - k.DunyaAn < DunyaYine) continue;
                k.YollananDunya = _besleme.Revision; k.DunyaAn = _sim.Tick; _baglanti.Send(k.Es, _besleme.Data, _besleme.Data.Length);
            }
        }

        // ------------------------------------------------------------------ misafir: ortak dünya geldi
        private void DunyaGeldi(WorldState s)
        {
            if (!_odada || s.Revision <= _dunyaSurum) return; bool ilk = _dunyaSurum == 0; _dunyaSurum = s.Revision;
            foreach ((int no, float yon) in s.Trees)
            {
                if (no < 0 || no >= _orman.Trees.Count || _orman.Trees[no].State != TreeState.Standing) continue; Tree a = _orman.Trees[no]; Vector2 d = Yonu(yon);
                if (!ilk) { _orman.FellToward(a, -1, d.x, d.y); continue; }
                _orman.Remove(a); _kesilenler.Add((no, yon)); _c.AgacGizle(no, true); AgacEngeliKalkti(a); // sonradan gelen, eski ağaçların devrilişini izlemez
            }
            int sira = 0;
            for (int i = 0; i < _v.Kaynaklar.Length; i++)
            {
                Kaynak k = _v.Kaynaklar[i]; int kalan = k.Yatak != null ? k.Yatak.Max : k.Ilk; if (sira < s.Nodes.Count && s.Nodes[sira].Node == i) kalan = s.Nodes[sira++].Left;
                if (k.Yatak == null) k.mik = Mathf.Clamp(kalan, 0, k.max); else { k.Yatak.Mirror(kalan); k.mik = k.Yatak.Pieces(k.max); }
            }
            _madenler.Mirror(s.Mines, no => KaynakBul(no)?.Yatak);
            _yigin.Clear();
            foreach (PileState p in s.Piles) { var d = new Stash(int.MaxValue, _baseAyar.StackSize); d.Mirror(Gozler(p.Slots)); _yigin.Add(new Yigin { No = p.Id, X = p.X, Y = p.Y, Sandik = p.IsChest, Kilitli = p.IsLocked, Icerik = d, Ad = "Zindanın sandığını" }); }
            BaseGeldi(s);
        }

        private IEnumerable<(ItemSettings, int, int)> Gozler(List<SlotState> gozler)
        {
            foreach (SlotState g in gozler)
                if (g.Kind < 0) { ItemSettings e = _esyaAyar.Decode(g.Count); if (e != null) yield return (e, -1, 0); }
                else if (g.Kind < _v.Turler.Length) yield return (null, g.Kind, g.Count);
        }

        private void BaseGeldi(WorldState s)
        {
            if (!s.HasBase)
            {
                if (!s.IsLost || _koyler.IsLost) return;
                _zindanYer = new Vector2(s.X, s.Y);
                if (Koyum != null) { if (_koruyucu == null) KoruyucuKur(s.X, s.Y); KoyKaldir(true); YikilisGoster(_zindanYer); return; }
                KoruyucuKur(s.X, s.Y); _koruyucu.SetLevel(s.Level); _koruyucu.Fall(); _koyler.Lose(); return; // odaya zindan varken girildi
            }
            if (s.X < 20 || s.Y < 20 || s.X > N - 20 || s.Y > N - 20) return;
            if (Koyum == null) { _koyler.MirrorFound(s.X, s.Y); KoyBasla(); }
            _baseSahip = Snapshot.Local(s.Owner, _numaram); int parca = Koyum.Walls.Pieces.Count;
            Koyum.Mirror(s.IsDone, s.Level, s.IsWorking, s.Progress / 1000.0, s.Health, s.IsBesieged, s.Walls); if (Koyum.Walls.Pieces.Count != parca) { _susDegisti = true; if (KoyUzak(_x, _y) < 40) Cal(_sesBlok, .3f); }
            _stash.Mirror(Gozler(s.Stash)); _stash.Capacity = s.Capacity;
        }

        private void YikilisGoster(Vector2 p)
        {
            FilmOynat(Film.Patlama, p.x, p.y, 7, .8f, Ak); FilmOynat(Film.Duman, p.x, p.y, 7, 1.2f, Ak, -1, .15f); CalUzak(_sesKirik, p, 1); Mesaj("Base yıkıldı, yeri zindan oluyor! Boss’unu yenen deposunu alır", 8);
        }

        // ------------------------------------------------------------------ koruyucuların ağdaki numarası
        private int YarNo(Creature c)
        {
            if (!c.IsGuard) return c.Id; if (_koruyucu == null) return -1; if (c == _koruyucu.Boss) return KoruyucuIlk;
            for (int i = 0; i < _koruyucu.Helpers.Count; i++) if (_koruyucu.Helpers[i] == c) return KoruyucuIlk + 1 + i;
            return -1;
        }

        private IEnumerable<Creature> Koruyucular() { if (_koruyucu == null) yield break; yield return _koruyucu.Boss; foreach (Creature c in _koruyucu.Helpers) yield return c; }

        /// <summary>Oda sahibinde: tehlikenin sahibi ağ numarasıyla gider. Misafirde tersi.</summary>
        private void TehlikeNo(List<DangerState> liste, bool gelen)
        {
            for (int i = 0; i < liste.Count; i++)
            {
                DangerState d = liste[i];
                if (gelen) { if (d.Creature >= KoruyucuIlk) d.Creature = _yarNo.TryGetValue(d.Creature, out Yaratik m) ? m.C.Id : -1; }
                else if (d.Creature >= 0 && d.Creature < _yar.Creatures.Count) d.Creature = YarNo(_yar.Creatures[d.Creature]);
                liste[i] = d;
            }
        }

        // ------------------------------------------------------------------ misafir: eşya komutları
        /// <returns>Doğruysa iş oda sahibine gitti; çantanın kendi kuralına düşmez.</returns>
        private bool OdaEsya(ItemAction ne, int goz)
        {
            void Olmadi(ItemResult s) => EsyaOldu(new ItemEvent(Ben, ne, s, null));
            bool depo = ne == ItemAction.Store || ne == ItemAction.StoreMaterials || ne == ItemAction.StoreKind || ne == ItemAction.Fetch;
            if (depo && (!Esyam.AtBase || _stash == null)) { Olmadi(ItemResult.NotAtBase); return true; }
            switch (ne)
            {
                case ItemAction.Store:
                    if (_stash.Slots.Count >= _stash.Capacity) { Olmadi(ItemResult.StashFull); return true; }
                    ItemSettings e = _esya.GiveAway(Ben, goz); if (e != null) OdaKomut(RoomAction.StoreItem, _esyaAyar.Encode(e)); _goz = -1; return true;
                case ItemAction.StoreMaterials:
                {
                    var turler = new List<int>(); for (int i = 0; i < _canta.Length; i++) if (_canta[i] > 0) turler.Add(i);
                    turler.Sort((a, b) => _canta[a] != _canta[b] ? _canta[a].CompareTo(_canta[b]) : a.CompareTo(b)); foreach (int t in turler) KaynakBirak(t); return true; // azı önce, tek oyuncudaki gibi
                }
                case ItemAction.StoreKind: if (goz >= 0 && goz < _canta.Length) KaynakBirak(goz); return true;
                case ItemAction.Fetch: if (goz >= 0 && goz < _stash.Slots.Count) GozIste(0, _stash.Slots[goz], true); return true;
                case ItemAction.Loot: if (YiginYakin() is Yigin y) foreach (StashSlot g in y.Icerik.Slots) GozIste(y.No, g, false); return true;
                case ItemAction.Forge: case ItemAction.Craft:
                {
                    ItemResult s = ne == ItemAction.Forge ? _esya.CanForge(Ben) : _esya.CanCraft(Ben, goz); if (s != ItemResult.Done) { Olmadi(s); return true; }
                    if (ne == ItemAction.Forge) BedeliUzat(_esyaAyar.Bench.Wood, _esyaAyar.Bench.Stone, Bench.At(_esyaAyar, Koyum.Main.Level).Gold); else BedeliUzat(_esyaAyar.Items[goz].Wood, _esyaAyar.Items[goz].Stone, 0);
                    OdaKomut(RoomAction.PayBench, (int)ne, goz); return true;
                }
                default: return false;
            }
        }

        private void KaynakBirak(int tur) { int n = Mathf.Min(_canta[tur], KaynakPay - 1); if (n <= 0) return; _canta[tur] -= n; OdaKomut(RoomAction.StoreMaterial, KaynakKod(tur, n)); }

        private void GozIste(int depo, StashSlot g, bool anlat)
        {
            if (g.Item != null)
            {
                if (_bekleyen.Count == 0 && Esyam.HasRoomFor(g.Item)) OdaKomut(RoomAction.TakeItem, depo, _esyaAyar.Encode(g.Item)); else if (anlat) Mesaj("Çantada uygun boşluk yok", 3); return;
            }
            int n = Mathf.Min(g.Count, g.Kind == _altinNo ? _baseAyar.GoldLimit - _canta[_altinNo] : int.MaxValue);
            if (n > 0) OdaKomut(RoomAction.TakeMaterial, depo, KaynakKod(g.Kind, n)); else if (anlat) Mesaj("En çok " + _baseAyar.GoldLimit + " altın taşıyabilirsin", 3);
        }

        /// <summary>Oda sahibi yerdeki altını kime vereceğini bundan bilir.</summary>
        private void AltinBildir()
        {
            int yer = Mathf.Max(0, _baseAyar.GoldLimit - _canta[_altinNo]); if (!Misafir || yer == _bildirilenYer) return;
            _bildirilenYer = yer; OdaKomut(RoomAction.GoldRoom, yer);
        }

        /// <summary>Deneme: iki oyuncuda aynı çıkması gereken ortak durum, sonra kendi çantası.</summary>
        private string DunyaDurum()
        {
            string s = "ORTAK "; 
            if (Koyum != null)
            {
                s += $"base {AnaYeri.x:0} {AnaYeri.y:0} sv {Koyum.Main.Level} bitti {BaseBitti} can {Koyum.Main.Body.Health:0} sur {Koyum.Walls.Pieces.Count} depo [";
                foreach (StashSlot g in _stash.Slots) s += g.Item != null ? g.Item.Name + "; " : _v.Turler[g.Kind].ad + " " + g.Count + "; "; s += "/" + _stash.Capacity + "]";
            }
            else s += "base yok" + (_koyler.IsLost ? " yıkıldı, zindan sv " + _koruyucu?.Level + " temiz " + _koruyucu?.IsCleared : "");
            foreach (Yigin y in _yigin) s += $" yığın({y.No} {y.X:0} {y.Y:0} göz {y.Icerik.Slots.Count} kilit {y.Kilitli})";
            int eksik = 0; long yatak = 0; foreach (Kaynak k in _v.Kaynaklar) if (k.Yatak != null) yatak += k.Yatak.Left; else eksik += k.Ilk - k.mik;
            s += $" {MadenDurum()} yatak {yatak} eksik {eksik} kesik {_kesilenler.Count} yerde {_ortak?.All.Count}";
            return s + $" | BEN bizim {BaseBizim} yanında {Esyam.AtBase} çanta {Liste(_canta)} eşya {Esyam.Bag.Count} bekleyen {_bekleyen.Count} can {Benim.Health:0} stamina {Benim.Stamina:0} konum {_x:0} {_y:0} sürüm {(Misafir ? _dunyaSurum : _besleme.Revision)}/{_besleme.Data?.Length} mesaj {_mesaj}";
        }

        // ------------------------------------------------------------------ haberler
        private void BaseOldu(BaseNote ne, int kim)
        {
            bool ben = kim == Ben; void Yaz(string m, float sure) => Mesaj(ben ? m : OyuncuAdi(kim) + ": " + char.ToLower(m[0]) + m.Substring(1), sure);
            switch (ne)
            {
                case BaseNote.Founded: Yaz("Ana bina kuruluyor", 4); break;
                case BaseNote.Upgrading: Yaz("Base yükseliyor: tezgâh, sur, depo ve boss birlikte", 4); Cal(_sesBlok, .6f); break;
                case BaseNote.MineBuilt: Yaz("Maden binası kuruluyor, çıkan altın içinde birikir", 4); if (ben) Cal(_sesBlok, .6f); break;
                case BaseNote.Refused when ben: Mesaj("Şu an olmuyor", 3); break;
                case BaseNote.NoResources when ben: Mesaj("Kaynak yetmiyor", 3); break;
                case BaseNote.StashFull when ben: Mesaj("Depo dolu: base’ini yükselt ya da yer aç", 3); break;
                case BaseNote.Gone when ben: Mesaj("Biri senden önce aldı", 3); break;
            }
        }

        private void KaynakGeldi(int kod)
        {
            int tur = kod / KaynakPay, n = kod % KaynakPay; if (tur < 0 || tur >= _canta.Length || n <= 0) return;
            _canta[tur] += n; Mesaj("+" + n + " " + _v.Turler[tur].ad + (tur == _altinNo ? " (" + _canta[tur] + "/" + _baseAyar.GoldLimit + ")" : ""), 2.5f);
        }

        private void EsyaGeldi(int kod)
        {
            ItemSettings e = _esyaAyar.Decode(kod); if (e == null) return;
            _bekleyen.Add(e); Mesaj(e.Name + " çantanda", 3); Cal(_sesTik, .8f);
        }
    }
}
