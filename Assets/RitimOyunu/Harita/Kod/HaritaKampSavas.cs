using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Dalgalı kamplar: kapıları, dalgaları, boss'ları, anahtarları ve sandıkları. Kuralları CampWorld.cs ve CampSim.cs'dedir, yerleri KampYerleri.json'da; burada çitleri, yaratıkların yerdeki
    /// uyarıları, tecrübe topları ve ekranı var. Hasar vermeden vurulan deneme alanı ayrıdır (HaritaKamp.cs).
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float MeydanBoy = 18; // kapının önündeki düzlük: burada doğulur ve oyuncular birbiriyle dövüşür
        private const int BolgeKutu = 14, BolgeFici = 12, BolgeAcikSandik = 26;
        // CampPlan.SolidSpots sırasıyla: AtlasBolge1 hücresi ve boyu
        private static readonly (int hucre, float boy)[] KampEsya = { (5, 7.5f), (6, 8.5f), (7, 7), (8, 7), (10, 3.8f), (9, 5.8f), (16, 5), (16, 5), (16, 5), (16, 5) };
        private static readonly Color Isaret = new Color(1, .33f, .16f), Duzu = new Color(1, .72f, .42f), XpRenk = new Color(1, .84f, .22f);

        /// <summary>Haritadaki bir kampın görünen yanı.</summary>
        private sealed class KampYeri
        {
            public CampSim S; public Rect Yer; public GameObject SandikAcik; public readonly List<GameObject> Kutu = new List<GameObject>();
            public readonly float[] Kapi = { 1, 1 }; // 1 kapalı, 0 açık; görüntüsü yumuşar
        }
        [Serializable] private sealed class KampYerDosya { public Nokta[] yerler; }

        private CampWorld _savaslar; private readonly List<KampYeri> _savasKamp = new List<KampYeri>();
        private readonly List<Yaratik> _savasYar = new List<Yaratik>();
        private float[] _bolgeOn;
        private readonly List<DangerState> _tehlike = new List<DangerState>();

        private bool SavasVar => _savasKamp.Count > 0;
        /// <summary>Bana en yakın kamp. Önce SavasVar'a bakılır.</summary>
        private CampSim _savas => YakinKamp(_x, _y).S;
        private KampYeri YakinKamp(float x, float y) { CampSim s = _savaslar.Nearest(x, y); return _savasKamp.Find(k => k.S == s); }
        /// <summary>Kampın içinde ya da kapısının önünde.</summary>
        private bool Savasda => KampAlani(_x, _y, 6);
        /// <summary>Bu nokta bir kampın çitinde, içinde ya da kapısının önünde mi?</summary>
        private bool KampAlani(float x, float y, float pay) { foreach (KampYeri k in _savasKamp) if (Icinde(k.Yer, x, y, pay)) return true; return false; }

        // ------------------------------------------------------------------ kurulum
        private void SavasKampKur()
        {
            _savasYar.Clear();
            var yerler = new List<CampSite>(); var alan = new List<Rect>(); const float en = CampPlan.Width + 4, boy = CampPlan.Depth + MeydanBoy + 4;
            foreach (Nokta q in JsonUtility.FromJson<KampYerDosya>(Resources.Load<TextAsset>("Harita/KampYerleri").text).yerler)
            {
                yerler.Add(new CampSite(q.x, q.y, BolgeBossu(q.x, q.y), Loot.Tier(Ganimet, _v.Bolge(q.x, q.y)))); alan.Add(new Rect(q.x - en / 2, q.y + MeydanBoy - boy, en, boy));
            }
            AlaniBosalt(alan);
            _savaslar = new CampWorld(_yar, yaratikAyari.Creatures, _yarDunya, yerler, s => _v.YaratikTurleri[(int)s].boy * _v.YaratikTurleri[(int)s].govde, (uint)UnityEngine.Random.Range(1, int.MaxValue));
            var boss = new HashSet<Creature>(); for (int i = 0; i < alan.Count; i++) { _savasKamp.Add(new KampYeri { S = _savaslar.Camps[i], Yer = alan[i] }); boss.Add(_savaslar.Camps[i].Boss); }
            if (!SavasVar) return;
            for (float y = alan[0].yMin; y <= alan[0].yMax; y += 18) Isaretle(yerler[0].GateX, y, 36); // ilk kamp baştan haritada; ötekiler gezince bulunur
            var hepsi = new List<Yaratik>(_v.Yaratiklar);
            foreach (Creature c in _yar.Creatures)
            {
                if (!c.IsCamp) continue;
                YaratikTuru t = _v.YaratikTurleri[(int)c.Species]; var m = new Yaratik { tur = (int)c.Species, Tur = t, b = t.boy * (boss.Contains(c) ? CampSim.BossSize : 1), hx = c.X, hy = c.Y, C = c };
                m.Yerles(); _savasYar.Add(m); hepsi.Add(m);
            }
            _v.Yaratiklar = hepsi.ToArray();
            var isik = new List<Nokta>(_v.Isiklar);
            foreach (KampYeri k in _savasKamp)
            {
                CampPlan plan = k.S.Plan; void Yak(float x, float y, float r) => isik.Add(new Nokta { x = plan.GateX + x, y = plan.GateY - y, r = r });
                for (int i = 0; i < KampEsya.Length; i++) if (KampEsya[i].hucre != 8) Yak(CampPlan.SolidSpots[i].X, CampPlan.SolidSpots[i].Y, i == 4 ? 13 : KampEsya[i].hucre == 16 ? 10 : 7);
                Yak(-6.4f, 0, 8); Yak(6.4f, 0, 8); Yak(0, 55, 12); Yak(0, 65, 12); // gece boss da görünsün
            }
            if (KampVar) isik.Add(new Nokta { x = _kampYeri.center.x, y = _kampYeri.center.y, r = 17 });
            _v.Isiklar = isik.ToArray();
            if (!Online) RakipEveDon(); // deneme rakibi kapının önünde bekler
        }

        /// <summary>Kampın içinde PvP hep açıktır: odanın PvP'si kapalı olsa da aynı kamptakiler birbirine vurur. Misafir de kendi hesaplar.</summary>
        private void ArenaKur()
        {
            if (!SavasVar) return;
            int Kacinci(float x, float y) { for (int i = 0; i < _savasKamp.Count; i++) if (_savasKamp[i].S.Plan.All.Contains(x, y)) return i + 1; return 0; }
            int ben = Kacinci(_x, _y); if (Online && !_pvp && ben > 0 && _sim.Fighters[Ben].Arena == 0) Mesaj("Kampın içindesin: burada oyuncular birbirine vurabilir", 4);
            _sim.SetArena(Ben, ben); foreach (Rakip r in _otekiler) _sim.SetArena(r.Id, Kacinci(r.X, r.Y));
        }

        // ------------------------------------------------------------------ sandığın silahı
        /// <summary>Sandıktan çıkan silahı oda sahibi çeker; olayda tek sayıyla gider, 0 boş demektir.</summary>
        private int SandikCek(CampSim k)
        {
            LootGrade g = Loot.Grade(Ganimet, k.Tier, GanimetZari); Item e = Bench.Pick(_esyaAyar, g.IsUnique, g.Mods, GanimetZari);
            return e == null ? 0 : 1 + Array.IndexOf(_esyaAyar.Items, e.Base) * SandikMod + e.Mods;
        }
        private const int SandikMod = 16;

        private Item SandikSilahi(int no)
        {
            int tur = (no - 1) / SandikMod; return no <= 0 || tur >= _esyaAyar.Items.Length || !_esyaAyar.Items[tur].IsWeapon ? null : new Item(_esyaAyar.Items[tur], (no - 1) % SandikMod);
        }

        /// <summary>Silah sandığın önüne düşer, F ile alınır. Çanta odada paylaşılmadığı için yalnız sandığı açan görür ve alır.</summary>
        private void SandikDok(CampPlan p, Item e)
        {
            var s = new Stash(1, _baseAyar.StackSize); s.Add(e); float y = p.ChestY + 3;
            _yigin.Add(new Yigin { X = p.ChestX, Y = y, Icerik = s, Ad = e.Name, Cizim = "sandik", Boy = 2 });
            for (int i = 0; i < 3; i++) HalkaEkle(p.ChestX, y, .4f, 2.5f + i, .5f, .6f, NadirRenk(e), i * .12f);
        }

        // ------------------------------------------------------------------ görünüşü: çit, çadır, kule, kutu, sandık
        private bool SusKalir(float x, float y) => !KampAlani(x, y, 3);

        /// <summary>Kampın yerindeki bölge süslerini kaldırır, kampın duran eşyasını onların yanına ekler.</summary>
        private float[] KampSusle(float[] d)
        {
            if (!SavasVar) return d;
            var s = new List<float>(d.Length + 1200 * _savasKamp.Count);
            for (int i = 0; i < d.Length; i += 6) if (SusKalir(d[i], d[i + 1])) for (int k = 0; k < 6; k++) s.Add(d[i + k]);
            foreach (KampYeri k in _savasKamp) KampSusu(s, k.S.Plan);
            return s.ToArray();
        }

        private void KampSusu(List<float> s, CampPlan p)
        {
            void Koy(float dogu, float kuzey, float boy, int hucre, bool ters = false) { float x = p.GateX + dogu, y = p.GateY - kuzey; s.Add(x); s.Add(y); s.Add(_v.Yukseklik(x, y)); s.Add(-boy); s.Add(hucre); s.Add(ters ? 1 : 0); }
            const float yari = CampPlan.Width / 2, g = CampPlan.GateWidth / 2; int n = 0;
            void Kazik(float x, float y) { n++; Koy(x, y, 4.3f + n * 7 % 5 * .16f, 13, n % 2 == 0); }
            foreach (float sira in new[] { 0, CampPlan.YardDepth, CampPlan.Depth }) for (float x = -yari; x <= yari + .1f; x += 1.92f) if (sira == CampPlan.Depth || Mathf.Abs(x) > g + 1.2f) Kazik(x, sira);
            for (float y = 1.6f; y < CampPlan.Depth; y += 1.6f) { Kazik(-yari, y); Kazik(yari, y); }
            for (int i = 0; i < KampEsya.Length; i++) Koy(CampPlan.SolidSpots[i].X, CampPlan.SolidSpots[i].Y, KampEsya[i].boy, KampEsya[i].hucre, CampPlan.SolidSpots[i].X > 0);
            foreach (int yan in new[] { -1, 1 })
            {
                Koy(yan * 6.4f, 0, 12.5f, 17, yan > 0); Koy(yan * 6.4f, CampPlan.YardDepth, 9.5f, 18, yan > 0); // kapıların iki yanı
                Koy(yan * yari, CampPlan.Depth, 11, 17, yan > 0); Koy(yan * 12, -7, 5, 37, yan > 0);
            }
        }

        /// <summary>Kırılan ya da değişen eşya: her biri ayrı nesnedir, açılıp kapatılır.</summary>
        private GameObject BolgeParca(float x, float y, float boy, int hucre, bool ters)
        {
            _bolgeOn ??= JsonUtility.FromJson<DipOlcu>(Resources.Load<TextAsset>("Harita/DipVeri").text).bolgeOn;
            if (!_parcaMalzeme) { Texture2D t = Resources.Load<Texture2D>("Harita/AtlasBolge1"); _parcaMalzeme = SergiMalzeme("HaritaNesne", t); _parcaMalzeme.SetFloat("_Zem", 1); _parcaGolge = SergiMalzeme("HaritaGolge", t); }
            var p = new Vector3[4]; var k = new Vector3[4]; var u = new Vector3[4]; float o = _bolgeOn[hucre] * boy, h = _v.Yukseklik(x, y);
            for (int q = 0; q < 4; q++) { float X = q == 1 || q == 2 ? 1 : 0, Y = q >= 2 ? 1 : 0; p[q] = Dunya(x, y, h); k[q] = new Vector3(X - .5f, Y, -boy); u[q] = new Vector3((hucre % 8 + (ters ? 1 - X : X)) / 8f, 1 - (hucre / 8 / 8f + (1 - Y) * .1202f), o); }
            var a = new Mesh { hideFlags = HideFlags.DontSave }; a.SetVertices(p); a.SetUVs(0, k); a.SetUVs(1, u); a.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, false); a.bounds = new Bounds(Dunya(x, y, h), Vector3.one * 30);
            return SergiNesne("KampEsya", a, _parcaMalzeme, _parcaGolge);
        }
        private Material _parcaMalzeme, _parcaGolge; // hepsi aynı çizimden

        private void KampNesneKur()
        {
            if (!SavasVar) return; var t = new TabanAgi();
            foreach (KampYeri k in _savasKamp)
            {
                CampPlan p = k.S.Plan; for (int i = 0; i < k.S.Crates.Count; i++) { Crate c = k.S.Crates[i]; k.Kutu.Add(BolgeParca(c.X, c.Y, i % 3 == 0 ? 4 : 3.6f, i % 3 == 0 ? BolgeFici : BolgeKutu, i % 2 == 0)); }
                k.SandikAcik = BolgeParca(p.ChestX, p.ChestY, 4.6f, BolgeAcikSandik, false); k.SandikAcik.SetActive(false);
                void Toprak1(float kuzey, float en, float tas) => t.Ekle(new Bina { X = p.GateX, Y = p.GateY - kuzey, en = en, boy = 8 }, tas); // çiğnenmiş toprak
                Toprak1(0, 14, .3f); Toprak1(21, 26, .2f); Toprak1(CampPlan.YardDepth, 14, .5f); Toprak1(60, 28, .8f);
            }
            SergiNesne("KampTaban", t.Yaz(), SergiMalzeme("HaritaTaban", null));
        }

        /// <summary>Her karede: kapılar, kapalı sandık ve kırılmamış kutular.</summary>
        private void KampCanli(DizAgi O) { foreach (KampYeri k in _savasKamp) if (Uz(k.S.Plan.GateX - _x, k.S.Plan.Yard.MinY - _y) <= 160) KampCanli(O, k); }

        private void KampCanli(DizAgi O, KampYeri k)
        {
            CampPlan p = k.S.Plan;
            void Kapi(int i, bool acik, float y) { k.Kapi[i] = Mathf.MoveTowards(k.Kapi[i], acik ? 0 : 1, _dt * 2.6f); if (k.Kapi[i] > .02f) Ekle(O, "kapiK", p.GateX, y, _v.Yukseklik(p.GateX, y), -9.6f * k.Kapi[i], false); }
            Kapi(0, k.S.IsGateOpen, p.GateY); Kapi(1, k.S.IsInnerOpen, p.InnerY);
            foreach (int yan in new[] { -1, 1 }) { float x = p.GateX + yan * 7, y = p.ChestY - 2.6f; Ekle(O, "totem", x, y, _v.Yukseklik(x, y), -6.5f, yan > 0); }
            bool acildi = k.S.Stage == CampStage.Open; if (!acildi) Ekle(O, "sandik", p.ChestX, p.ChestY, _v.Yukseklik(p.ChestX, p.ChestY), -5.2f, false);
            if (k.SandikAcik && k.SandikAcik.activeSelf != acildi) k.SandikAcik.SetActive(acildi);
            for (int i = 0; i < k.Kutu.Count; i++) if (k.Kutu[i].activeSelf == k.S.Crates[i].IsBroken) k.Kutu[i].SetActive(!k.S.Crates[i].IsBroken);
        }

        // ------------------------------------------------------------------ gitme ve doğma
        /// <summary>En yakın bitmemiş kampın kapısına gider. Zaten bir kamptaysa deneme alanına.</summary>
        public void KampGit()
        {
            if (!SavasVar || Savasda && KampVar && _ekran == Ekranlar.Oyun && _t - _kampaGeldi > .5f) { AlanGit(); return; }
            CampSim k = _savaslar.Nearest(_x, _y, c => c.Stage != CampStage.Open) ?? _savas;
            MeydanaDon(k); _hUz = Mathf.Max(_hUz, 130); _kampaGeldi = _t;
            Mesaj("Kamp, zorluk " + k.Tier + "/5: " + (k.Stage == CampStage.Closed ? "F ile kapıyı açınca savaş başlar. İçeride oyuncular birbirine vurabilir" : k.Stage == CampStage.Open ? "bu maçta bitirildi" : "kapı açık, savaş sürüyor"), 7);
        }
        private float _kampaGeldi = -9;

        /// <summary>Kampın kapısının önüne; verilmezse en yakınınkine.</summary>
        private void MeydanaDon(CampSim k = null)
        {
            k ??= _savas; Git(k.Plan.GateX + (Online ? (_numaram - 1.5f) * 4 : 0), k.Plan.GateY + 9); Bak(0, 1); GorGuncelle();
            if (!Online && _otekiler.Count > 0 && Uz(_rakip.X - _x, _rakip.Y - _y) > 80) { RakipEveDon(); _sim.Revive(Oteki); }
        }

        /// <summary>Ölen kampta düştüyse kapısının önünde, deneme alanında düştüyse orada, yoksa verilen yerde kalkar.</summary>
        private void Dogus(Action yoksa)
        {
            if (Savasda) MeydanaDon(); else if (Kampta) { Git(KampX(_numaram), KampY); Bak(0, 1); GorGuncelle(); } else yoksa();
            _blokGitti = false;
        }

        // ------------------------------------------------------------------ kapı ve sandık (F)
        private const RoomAction KampYok = (RoomAction)(-1);

        /// <summary>Kampta F tuşunun yapacağı iş; yoksa null.</summary>
        private string KampEylem(out RoomAction ne)
        {
            ne = KampYok; if (!SavasVar || Olu) return null; CampPlan p = _savas.Plan; float uzan = yaratikAyari.Creatures.Camp.UseReach;
            if (_savas.Stage == CampStage.Closed && Uz(_x - p.GateX, _y - p.GateY) < uzan + 1) { ne = RoomAction.OpenGate; return "Kapıyı aç (F)"; }
            if (_savas.Stage == CampStage.Open || Uz(_x - p.ChestX, _y - p.ChestY) >= uzan) return null;
            if (_savas.KeyHolder == Ben) { ne = RoomAction.OpenChest; return "Sandığı aç (F)"; }
            return "Sandık kilitli";
        }

        private bool KampEylemYap()
        {
            if (KampEylem(out RoomAction ne) == null) return false;
            if (ne != KampYok) OdaKomut(ne); else Mesaj(_savas.KeyHolder >= 0 ? "Anahtar " + OyuncuAdi(_savas.KeyHolder) + " üstünde" : _savas.KeyOnGround ? "Anahtar yerde, önce onu al" : "Anahtarı boss düşürür", 3);
            return true;
        }

        // ------------------------------------------------------------------ vuruşlar
        /// <summary>Yaratıkların bu tikte oyunculara değen darbeleri. Hasarı, bloğu ve dash'i dövüş kuralları işler.</summary>
        private void YaratikVurdu()
        {
            foreach (CreatureBlow b in _yar.Blows)
                if (b.Target >= _yarHedef.Length) { if (_taret.At(b.Target - _yarHedef.Length) is Turret t) _taret.Hurt(t, b.Attack.Damage * CreatureSim.Might(b.Creature)); }
                else if (b.Target < _sim.Fighters.Count && _sim.CanBeHit(b.Target)) _sim.Report(new RangedHit(b.Attack.IsSkill ? RangedKind.CreatureSkill : RangedKind.Creature, b.Target, b.Target, b.X / Olcek, -b.Y / Olcek, b.Attack.Damage * CreatureSim.Might(b.Creature), source: b.Attack.Shape == AttackShape.Rain ? CombatSim.NoTarget : ~b.Creature.Id)); // uzaktan atılan dikenli kalkandan dönmez
        }

        /// <summary>Vuruşun değdiği kutular kırılır.</summary>
        private void KutuKir(int kim, Func<float, float, float, bool> degdi)
        {
            if (Misafir || !SavasVar) return;
            foreach (KampYeri k in _savasKamp) for (int i = 0; i < k.S.Crates.Count; i++) { Crate c = k.S.Crates[i]; if (!c.IsBroken && degdi(c.X, c.Y, c.Radius)) _savaslar.Break(k.S, i, kim); }
        }

        /// <summary>Mermi çite, kapıya, kutuya ya da çadıra çarptı.</summary>
        private bool KampaCarpti(Mermi m)
        {
            if (!SavasVar || !_savaslar.IsBlocked(m.X, m.Y, .15f)) return false;
            KutuKir(m.Sahip, (x, y, r) => Uz(x - m.X, y - m.Y) < r + .4f); return true;
        }

        private float KampIttir(ref float X, ref float Y) => _savaslar == null ? 0 : _savaslar.Push(ref X, ref Y, Govde);

        // ------------------------------------------------------------------ olaylar
        /// <summary>Kampta olan. Oda sahibi misafirlere de bildirir; tecrübeyi yalnız kuralları işleten bilgisayar verir.</summary>
        private void SavasOldu(CampEvent o)
        {
            if (!Misafir)
            {
                if (Online) _notlar.Add(_sim.Tick, NoteKind.Camp, (int)o.Kind, o.Player, o.Value, o.X, o.Y);
                if (o.Kind == CampEventKind.OrbTaken) _kahraman.Submit(new HeroCommand(_kahraman.Tick, o.Player, HeroAction.GainXp, o.Value));
            }
            KampYeri k = YakinKamp(o.X, o.Y); string boss = _v.YaratikTurleri[(int)k.S.Boss.Species].ad; bool benim = o.Player == Ben, yakin = Icinde(k.Yer, _x, _y, 30); float ses = Mathf.Clamp01(1.05f - Uz(o.X - _x, o.Y - _y) / 45); string kim = benim || o.Player < 0 ? "" : OyuncuAdi(o.Player);
            void Yaz(string m, float sn = 5) { if (yakin) Mesaj(m, sn); }
            void KapiTozu(float y) { for (int i = -2; i <= 2; i++) FilmOynat(Film.Duman, o.X + i * 2, y, 2.4f, .7f, new Color(.85f, .74f, .58f), -1, Mathf.Abs(i) * .05f); }
            switch (o.Kind)
            {
                case CampEventKind.GateOpened: KapiTozu(o.Y); Cal(_sesKirik, ses); Cal(_sesKukre, ses * .6f); Yaz((benim ? "Kapıyı açtın" : kim + " kapıyı açtı") + ": yaratıklar geliyor!"); break;
                case CampEventKind.WaveCame: Yaz("Dalga " + o.Value + " / " + k.S.WaveCount, 3.5f); Cal(_sesAgir, ses); break;
                case CampEventKind.BossWoke: KapiTozu(k.S.Plan.InnerY); Yaz(boss + " uyandı! Yerdeki kızıl alanlardan çık ya da dash at", 7); break;
                case CampEventKind.KeyDropped: FilmOynat(Film.Kivilcim, o.X, o.Y, 3, .7f, AltinAk); Cal(_sesSavustur, ses); Yaz(boss + " yenildi! Düşürdüğü anahtarı al", 7); break;
                case CampEventKind.KeyTaken: Cal(_sesSavustur, ses); Yaz(benim ? "Anahtar sende: arkadaki sandığı aç" : "Anahtarı " + kim + " aldı"); break;
                case CampEventKind.KeyLost: Yaz("Anahtar yere düştü"); break;
                case CampEventKind.ChestOpened:
                    Item silah = SandikSilahi(o.Value); FilmOynat(Film.Kivilcim, o.X, o.Y, 5, .9f, AltinAk); IzOynat(Iz.Aura, o.X, o.Y, 1, 6, 1.2f, AltinAk); Cal(_sesSavustur, ses);
                    if (benim && silah != null) SandikDok(k.S.Plan, silah);
                    Yaz((benim ? "Sandığı açtın: " : kim + " sandığı açtı: ") + (silah == null ? "kamp tamamlandı" : silah.Name + " (" + NadirYazi(silah) + ")"), 7); break;
                case CampEventKind.CrateBroken: FilmOynat(Film.Tas, o.X, o.Y, 2.4f, .6f, new Color(.95f, .8f, .6f)); FilmOynat(Film.Duman, o.X, o.Y, 1.8f, .5f, Ak); Cal(_sesKirik, ses * .5f); break;
                case CampEventKind.OrbTaken:
                    if (!Gorur(o.X, o.Y)) break;
                    HalkaEkle(o.X, o.Y, .3f, 1.8f, .35f, .4f, XpRenk); FilmOynat(Film.Kivilcim, o.X, o.Y, 1.3f, .4f, AltinAk); Cal(_sesTik, ses * .7f);
                    if (benim) _sayilar.Add(new Sayi { X = _x, Y = _y, H = _h + KarakterBoy, Yazi = "+" + o.Value + " XP", Renk = XpRenk, Boy = 18 }); break;
                case CampEventKind.Reset: KapiTozu(o.Y); if (Icinde(Kutu2(k.S.Plan.All), _x, _y, 0) && !Olu) MeydanaDon(k.S); Yaz("Kamp yeniden kuruldu, kapı kapandı", 4); break;
            }
        }

        private static Rect Kutu2(Box b) => Rect.MinMaxRect(b.MinX, b.MinY, b.MaxX, b.MaxY);

        /// <summary>Darbenin indiği tikte, yerdeki alanın izi. Misafirde de aynı sayaçla çalışır.</summary>
        private void TehlikeIndi()
        {
            foreach (DangerZone z in _yar.Zones)
            {
                if (z.HitTick != _yar.Tick || !Gorur(z.X, z.Y, 10)) continue;
                float ses = Mathf.Clamp01(1.05f - Uz(z.X - _x, z.Y - _y) / 40), don = Mathf.Atan2(z.DirX, -z.DirY); bool boss = (int)z.Creature.Species % 4 == 3;
                switch (z.Shape)
                {
                    case AttackShape.Swing: IzOynat(Iz.Yay, z.X + z.DirX * z.Radius * .35f, z.Y + z.DirY * z.Radius * .35f, z.Radius * .7f, z.Radius * .9f, .3f, KizilAk, don); Cal(_sesAgir, ses * .4f); break;
                    case AttackShape.Slam:
                        IzOynat(Iz.Catlak, z.X, z.Y, z.Radius * .5f, z.Radius, 1.3f, Ak, z.X); HalkaEkle(z.X, z.Y, .5f, z.Radius, .35f, .7f, Toprak); Cal(_sesKirik, ses);
                        for (int i = 0; i < 6; i++) FilmOynat(Film.Tas, z.X + Mathf.Sin(i * 1.05f) * z.Radius * .6f, z.Y + Mathf.Cos(i * 1.05f) * z.Radius * .6f, 1.5f + z.Radius * .1f, .6f, Ak, -1, i % 3 * .04f); break;
                    case AttackShape.Rain when Duser(z.Creature.Species):
                        IzOynat(Iz.Krater, z.X, z.Y, z.Radius * .7f, z.Radius * 1.02f, boss ? 2.4f : 1.2f, Ak, z.X); FilmOynat(Film.Meteor, z.X, z.Y, z.Radius * 1.1f, .6f, Ak); Cal(_sesDarbe, ses * (boss ? 1 : .6f)); break;
                    case AttackShape.Rain: IzOynat(Iz.Diken, z.X, z.Y, z.Radius * .6f, z.Radius, .9f, Ak, z.X); FilmOynat(Film.Tas, z.X, z.Y, z.Radius * .8f, .5f, Ak); Cal(_sesBlok, ses * .6f); break;
                }
            }
        }

        /// <summary>Gökten kaya ya da kor düşürenler; ötekilerin saldırısı topraktan çıkar.</summary>
        private static bool Duser(Species s) => s == Species.GreatHorn || s == Species.Lantern || s == Species.Hearth;

        // ------------------------------------------------------------------ yerdeki uyarılar, tecrübe topları, anahtar
        private void SavasEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            float simdi = _yar.Tick + (float)_dunyaSaati.Blend;
            foreach (DangerZone z in _yar.Zones)
            {
                if (simdi < z.StartTick || simdi >= z.HitTick || Uz(z.X - _x, z.Y - _y) > 75) continue;
                float p = Mathf.Clamp01((simdi - z.StartTick) / Mathf.Max(1, z.HitTick - z.StartTick)), yon = Mathf.Atan2(z.DirX, -z.DirY); Color c = z.Attack.IsSkill ? Isaret : Duzu;
                switch (z.Shape)
                {
                    case AttackShape.Swing: float yari = z.Attack.Arc * .5f * Mathf.Deg2Rad; YerSerit(E, z.X, z.Y, 0, z.Radius * p, yon - yari, yon + yari, Alfa(c, .22f), 16); YerSerit(E, z.X, z.Y, z.Radius - .16f, z.Radius, yon - yari, yon + yari, Alfa(c, .75f), 16); break;
                    case AttackShape.Charge: HucumYolu(E, z, p, c); break;
                    default:
                        Uyari(E, z.X, z.Y, z.Radius, p, c); if (z.Shape != AttackShape.Rain) break;
                        Vector3 iz = (ust * .9f + sag * .32f).normalized, o = Dunya(z.X, z.Y, _v.Yukseklik(z.X, z.Y) + 1);
                        if (Duser(z.Creature.Species)) MermiCiz(MermiResim.Goktasi, o + iz * ((1 - p) * 28), -iz, Mathf.Max(1.1f, z.Radius * .72f), 1);
                        else if (z.Creature.Species == Species.Scout) MermiCiz(MermiResim.Ok, o + iz * ((1 - p) * 20), -iz, 1.3f, isik); break;
                }
            }
            if (_savaslar == null) return;
            foreach (XpOrb t in _savaslar.Orbs.All)
            {
                if (!Gorur(t.X, t.Y)) continue;
                float sal = Mathf.Sin(_t * 2.6f + t.Id * 1.7f), boy = .42f + Mathf.Min(.3f, t.Amount * .009f), nab = 1 + .1f * Mathf.Sin(_t * 6 + t.Id); Vector3 o = Dunya(t.X, t.Y, _v.Yukseklik(t.X, t.Y) + 1.25f + sal * .22f);
                YerDaire(E, t.X, t.Y, 0, 1.5f * nab, Alfa(XpRenk, .20f)); // yere vuran ışığı
                E.Daire(o, sag, ust, boy * 3.6f * nab, Alfa(XpRenk, .10f)); E.Daire(o, sag, ust, boy * 2.3f * nab, Alfa(XpRenk, .20f)); E.Daire(o, sag, ust, boy * 1.35f, new Color(1, .74f, .12f, .75f)); E.Daire(o, sag, ust, boy, new Color(1, .9f, .38f)); E.Daire(o + ust * boy * .22f - sag * boy * .18f, sag, ust, boy * .5f, new Color(1, 1, .86f));
                for (int i = 0; i < 3; i++) { float q = _t * 2.2f + i * 2.09f + t.Id; E.Daire(o + sag * (Mathf.Cos(q) * boy * 2) + ust * (Mathf.Sin(q) * boy * .8f), sag, ust, .09f, new Color(1, .95f, .6f, .9f), 6); }
            }
            foreach (KampYeri k in _savasKamp) AnahtarGoster(E, k.S, sag, ust);
        }

        private void AnahtarGoster(IzAgi E, CampSim k, Vector3 sag, Vector3 ust)
        {
            if (k.KeyOnGround && Gorur(k.KeyX, k.KeyY))
            {
                float y = _v.Yukseklik(k.KeyX, k.KeyY); YerDaire(E, k.KeyX, k.KeyY, 0, 2.2f, Alfa(XpRenk, .16f)); YerDaire(E, k.KeyX, k.KeyY, 2 + .15f * Mathf.Sin(_t * 4), 2.3f + .15f * Mathf.Sin(_t * 4), Alfa(XpRenk, .7f));
                Vector3 dip = Dunya(k.KeyX, k.KeyY, y); E.Dortgen(dip - sag * .5f, dip + sag * .5f, dip + sag * .15f + Vector3.up * 14, dip - sag * .15f + Vector3.up * 14, Alfa(XpRenk, .16f)); // uzaktan görünsün
                AnahtarCiz(E, dip + Vector3.up * (2 + .25f * Mathf.Sin(_t * 3)), sag, ust, 1);
            }
            else if (k.KeyHolder >= 0 && Gorunur(k.KeyHolder)) { Vector2 y = Cizilen(k.KeyHolder); AnahtarCiz(E, Dunya(y.x, y.y, _v.Yukseklik(y.x, y.y) + KarakterBoy + 1.5f), sag, ust, .6f); }
        }

        /// <summary>Hücumun geçeceği şerit: dolan kısmı ne zaman geleceğini gösterir.</summary>
        private void HucumYolu(IzAgi E, DangerZone z, float p, Color c)
        {
            float boy = z.Attack.Length + z.Radius, r = z.Radius;
            void Serit(float sol, float sagi, float son, Color renk)
            {
                _ha.Clear(); _hb.Clear(); const int n = 14;
                for (int i = 0; i <= n; i++)
                {
                    float u = son * i / n; void Nokta(List<Vector3> l, float yan) { float x = z.X + z.DirX * u - z.DirY * yan, y = z.Y + z.DirY * u + z.DirX * yan; l.Add(Dunya(x, y, _v.Yukseklik(x, y) + .25f)); }
                    Nokta(_ha, sol); Nokta(_hb, sagi);
                }
                E.Serit(_ha, _hb, renk);
            }
            Serit(-r, r, boy, Alfa(c, .12f)); Serit(-r, r, boy * p, Alfa(c, .2f)); Serit(-r, -r + .18f, boy, Alfa(c, .7f)); Serit(r - .18f, r, boy, Alfa(c, .7f));
        }

        private static void AnahtarCiz(IzAgi E, Vector3 o, Vector3 sag, Vector3 ust, float b)
        {
            void Ciz(float pay, Color c)
            {
                E.Daire(o + ust * (.75f * b), sag, ust, .48f * b + pay, c, 14); void Parca(float x0, float y0, float x1, float y1) => E.Dortgen(o + sag * (x0 * b - pay) + ust * (y0 * b - pay), o + sag * (x1 * b + pay) + ust * (y0 * b - pay), o + sag * (x1 * b + pay) + ust * (y1 * b + pay), o + sag * (x0 * b - pay) + ust * (y1 * b + pay), c);
                Parca(-.12f, -1, .12f, .4f); Parca(.12f, -1, .5f, -.78f); Parca(.12f, -.6f, .42f, -.4f);
            }
            Ciz(.09f, Koyu); Ciz(0, new Color(1, .8f, .25f)); E.Daire(o + ust * (.75f * b), sag, ust, .2f * b, Koyu, 12);
        }

        // ------------------------------------------------------------------ ekran
        private string SavasDurumu()
        {
            switch (_savas.Stage)
            {
                case CampStage.Closed: return "Kapı kapalı";
                case CampStage.Waves: return _savas.Left > 0 ? "Dalga " + _savas.Wave + " / " + _savas.WaveCount + ", kalan " + _savas.Left : "Yeni dalga geliyor";
                case CampStage.Boss: return "Boss'u yen";
                case CampStage.Key: return _savas.KeyHolder == Ben ? "Sandığı aç" : _savas.KeyHolder > 0 ? "Anahtar " + OyuncuAdi(_savas.KeyHolder) + " üstünde" : "Anahtarı al";
                default: return "Tamamlandı";
            }
        }

        private void SavasPanel(float x, float y)
        {
            bool bitti = _savas.Stage == CampStage.Open; var r = new Rect(x, y, 172, 142); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .86f)); Cerceve(r, Kagit);
            Yazi(new Rect(x, y + 6, 172, 20), "Kamp, zorluk " + _savas.Tier + "/5", 16, Altin, TextAnchor.UpperCenter, true); Yazi(new Rect(x, y + 28, 172, 20), SavasDurumu(), 14, Color.white, TextAnchor.UpperCenter);
            if (bitti) Yazi(new Rect(x + 6, y + 54, 160, 36), "Bu maçta yeniden açılmaz", 13, Kagit, TextAnchor.MiddleCenter); else if (Dugme(new Rect(x + 10, y + 54, 152, 36), "Baştan kur", false, 14)) OdaKomut(RoomAction.ResetCamp);
            if (KampVar && Dugme(new Rect(x + 10, y + 98, 152, 34), "Deneme alanı (N)", false, 14)) AlanGit();
        }

        private string SavasDene(string[] p)
        {
            switch (p.Length > 2 ? p[2] : "")
            {
                case "git": MeydanaDon(_savaslar.Camps[int.Parse(p[3])]); break; // kampın sırası
                case "kapi": OdaKomut(RoomAction.OpenGate); break;
                case "sandik": OdaKomut(RoomAction.OpenChest); break;
                case "sifirla": OdaKomut(RoomAction.ResetCamp); break;
                case "kes": foreach (Creature c in _savas.Pack) if (c.IsAlive) _yar.Hit(c, 99999, 0, 1, 0); break;
                case "boss": _yar.Hit(_savas.Boss, p.Length > 3 ? float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture) : 99999, 0, 1, 0); break;
                case "yer": _x = _savas.Plan.GateX + float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture); _y = _savas.Plan.GateY - float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture); GorGuncelle(); break; // kapıya göre doğu, kuzey
            }
            if (!SavasVar) return "kamp yok";
            var s = new List<string>(); foreach (Yaratik m in _savasYar) if (m.C.IsAlive && _savas.Plan.All.Contains(m.x, m.y)) s.Add($"{m.Tur.ad} {m.C.Health:0}/{m.C.MaxHealth:0} {m.C.Mood} {m.x - _savas.Plan.GateX:0} {_savas.Plan.GateY - m.y:0}");
            return $"kamp {_savasKamp.FindIndex(k => k.S == _savas)}/{_savasKamp.Count} zorluk {_savas.Tier} {_savas.Family} yer {_savas.Plan.GateX:0} {_savas.Plan.GateY:0} ben {_x - _savas.Plan.GateX:0.0} {_savas.Plan.GateY - _y:0.0} {_savas.Stage} dalga {_savas.Wave} kalan {_savas.Left} anahtar {_savas.KeyHolder}/{_savas.KeyOnGround} top {_savaslar.Orbs.All.Count} arena {_sim.Fighters[Ben].Arena} yığın {string.Join(",", _yigin.ConvertAll(q => q.Ad))} alan {_yar.Zones.Count} svy {_kahraman.Level(Ben)} xp {_kahraman.Xp(Ben)}/{_kahraman.XpToNext(Ben)} can {Benim.Health:0.0} mesaj [{_mesaj}]: {string.Join("; ", s)}";
        }
    }
}
