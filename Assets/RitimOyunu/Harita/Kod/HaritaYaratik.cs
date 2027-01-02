using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Yaratik.Client;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Yaratıkları haritaya bağlar: kuralları dünya saatinin tikinde yürütür, hâllerini çizimle, işaretle ve sesle gösterir.
    /// Kural burada yazılmaz, hepsi Game/Yaratik'tedir. Yaratık sergisi de buradadır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        [SerializeField] private CreatureTuning yaratikAyari;

        /// <summary>Haritanın yaratık kurallarına görünen yüzü. Açılmış sergi alanları yaratıklara kapalıdır.</summary>
        private sealed class YaratikDunya : ICreatureWorld
        {
            private readonly HaritaVeri _v; public readonly List<Rect> Kapali = new List<Rect>();
            public YaratikDunya(HaritaVeri v) { _v = v; }
            private bool Acik(float x, float y)
            {
                if (x < 2 || y < 2 || x > N - 2 || y > N - 2) return false;
                foreach (Rect r in Kapali) if (r.Contains(new Vector2(x, y))) return false;
                return true;
            }
            public bool CanStand(float x, float y, float r) => Acik(x, y) && _v.Gecer(x, y, r);
            public bool IsGround(float x, float y) => x > 2 && y > 2 && x < N - 2 && y < N - 2 && _v.ZeminUygun(x, y);
            public bool IsViewBlocked(float x, float y, float X, float Y) => _v.OnuKapali(x, y, X, Y);
        }

        private struct Catlak { public float X, Y, T; public int Kim; }

        private CreatureSim _yar; private YaratikDunya _yarDunya;
        private readonly CreatureTarget[] _yarHedef = new CreatureTarget[OnlineRules.MaxPlayers];
        private readonly int?[] _altinYer = new int?[OnlineRules.MaxPlayers]; // misafirin bildirdiği: daha ne kadar altın taşıyabilir
        private readonly List<VillageSpot> _yarKoy = new List<VillageSpot>();
        private readonly List<Catlak> _catlak = new List<Catlak>();
        private AudioClip _sesKukre;
        private const int YuruKare = 8; private const float EnHizliAdim = 2.6f; // yürüyüşün kare sayısı ve saniyede en çok kaç kez döndüğü

        // ------------------------------------------------------------------ kurulum
        private void YaratikKur()
        {
            if (!yaratikAyari) { Debug.LogError("Harita: yaratık ayar dosyası bağlı değil, başlangıç değerleri kullanılıyor"); yaratikAyari = ScriptableObject.CreateInstance<CreatureTuning>(); }
            _yarDunya = new YaratikDunya(_v); _catlak.Clear();
            _yar = new CreatureSim(_yarDunya, yaratikAyari.Creatures, (uint)Random.Range(1, int.MaxValue));
            foreach (Yer p in _v.Yerler) if (p.zor > 0) p.zor = Loot.Tier(Ganimet, _v.Bolge(p.x, p.y)); // ekranda yazan, yaratıkların gücüyle aynı olsun
            bool BossMu(Yaratik m) { foreach (Yer p in _v.Yerler) if (p.t == "boss" && Uz(p.x - m.hx, p.y - m.hy) < p.r) return true; return false; }
            _bossVeri.Clear(); _bossVeri.AddRange(System.Array.FindAll(_v.Yaratiklar, BossMu)); _v.Yaratiklar = System.Array.FindAll(_v.Yaratiklar, m => !BossMu(m)); // onları BossKur kurar
            var kamp = new Dictionary<Vector2, Clan>();
            foreach (Yaratik m in _v.Yaratiklar)
            {
                var ev = new Vector2(m.hx, m.hy);
                if (!kamp.TryGetValue(ev, out Clan k)) kamp[ev] = k = _yar.AddClan((Family)(m.tur / 4), m.hx, m.hy, false, Loot.Tier(Ganimet, _v.Bolge(m.hx, m.hy)), BolgeModlari(m.hx, m.hy));
                m.C = _yar.Add(k, (Species)m.tur, m.x, m.y, m.Govde); m.Yerles();
            }
        }

        // ------------------------------------------------------------------ tik
        private void YaratikAdim()
        {
            _yarHedef[0] = new CreatureTarget { X = _x, Y = _y, LookX = _dx, LookY = _dy, IsHidden = _gizli, IsCrouching = _ad == "egilme", IsIgnored = Olu, IsLit = FenerYanik, GoldRoom = Mathf.Max(0, AltinSiniri - _canta[_altinNo]) };
            foreach (Rakip r in _otekiler) // deneme rakibi yaratıkları ilgilendirmez
            {
                Fighter f = _sim.Fighters[r.Id];
                _yarHedef[r.Id] = new CreatureTarget { X = r.X, Y = r.Y, LookX = r.Dx, LookY = r.Dy, IsHidden = f.IsHidden, IsCrouching = r.Cokmus, IsIgnored = !Online || !f.IsAlive, IsGuardPrey = f.IsAlive, IsLit = r.Fenerli, GoldRoom = _altinYer[r.Id] };
            }
            _yarKoy.Clear(); if (Koyum != null) _yarKoy.Add(new VillageSpot { X = (float)Koyum.Grid.CentreX, Y = (float)Koyum.Grid.CentreY, Works = Koyum.Main.IsDone ? _kusatilan ??= new Kusatilan(this) : null });
            _yar.Step(YaratikHedefleri(), _yarKoy, IsikSaati, _gunNo); // "hep gece" seçiliyse yaratıklar için de gecedir
            KusatmaVurdu(); _koruyucu?.Step(); YaratikVurdu(); _savaslar.Step(_yarHedef); BossAdim();
            foreach (CreatureEvent o in _yar.Events) YaratikOldu(o);
            foreach (CampEvent o in _savaslar.Events) SavasOldu(o);
            _yar.ClearEvents(); _savaslar.ClearEvents(); YaratikGorsel();
        }

        /// <summary>Yaratıkların bu tikteki yeri ve izleri. Misafirde de çalışır.</summary>
        private void YaratikGorsel()
        {
            KampAdim(); TehlikeIndi(); if (Koyum != null && !Misafir) Koyum.IsBesieged = _yar.IsBesieged(0);
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; m.x = c.X; m.y = c.Y; float yol = Uz(c.X - c.PrevX, c.Y - c.PrevY); m.hz += yol;
                m.adim = c.IsMoving ? m.adim + Mathf.Min(yol / (m.b * m.Tur.adim), EnHizliAdim / 60) : 0; // yürüyüş gittiği yolla ilerler, ayaklar kaymaz
                if (c.Mood == Mood.Dig && yol > 0 && Gorur(c.X, c.Y) && Mathf.Repeat(m.hz, .9f) < yol) _catlak.Add(new Catlak { X = c.X, Y = c.Y, T = _t, Kim = c.Id });
                if (c.Mood == Mood.Windup && _yar.Tick % 9 == 0 && Gorur(c.X, c.Y)) _toz.Add(new Vector3(c.X - c.FaceX * m.b * .3f, c.Y - c.FaceY * m.b * .3f, 0));
                if ((c.Mood == Mood.Charge || c.Mood == Mood.Roll) && _yar.Tick % 5 == 0 && Gorur(c.X, c.Y)) _toz.Add(new Vector3(c.X, c.Y + .1f, 0));
                if (c.IsStirring && c.Sink > .9f && _yar.Tick % (c.Mood == Mood.Rumble ? 5 : 16) == 0 && Gorur(c.X, c.Y))
                    _toz.Add(new Vector3(c.X + Random.value * 1.6f - .8f, c.Y + Random.value - .4f, 0));
            }
        }

        private void YaratikOldu(CreatureEvent o)
        {
            if (Online && !Misafir && !o.Creature.IsShow) _notlar.Add(_sim.Tick, NoteKind.Creature, (int)o.Kind, YarNo(o.Creature), 0, o.X, o.Y);
            Creature c = o.Creature; bool gorunur = Gorur(o.X, o.Y); float d = Uz(o.X - _x, o.Y - _y), ses = c.IsShow ? 0 : Mathf.Clamp01(1.05f - d / 38), uzak = c.IsShow ? 0 : Mathf.Clamp01(1.1f - d / 130);
            void Cember(float r, float kal, Color renk, float gec = 0) { if (gorunur) HalkaEkle(o.X, o.Y, .4f, r, .45f, kal, renk, gec); }
            void Tozlar(int n, float r) { if (gorunur) for (int i = 0; i < n; i++) _toz.Add(new Vector3(o.X + (Random.value * 2 - 1) * r, o.Y + (Random.value * 2 - 1) * r * .7f, -i * .02f)); }
            switch (o.Kind)
            {
                case CreatureEventKind.Hit: Tozlar(3, .7f); Cal(_sesDarbe, ses * .5f); break;
                case CreatureEventKind.Charged: Tozlar(5, 1); Cal(_sesAgir, ses * .7f); break;
                case CreatureEventKind.Stunned: Cember(2.4f, .5f, Toprak); Tozlar(6, 1.2f); Cal(_sesKirik, ses); break;
                case CreatureEventKind.Emerged: Cember(1.8f, .5f, Toprak); Tozlar(5, .9f); Cal(_sesBlok, ses * .6f); break;
                case CreatureEventKind.Erupted: Cember(3.8f, 1, Toprak); Cember(2.6f, .6f, Toprak, .08f); Tozlar(10, 1.8f); Cal(_sesKirik, ses); break;
                case CreatureEventKind.Scattered: Tozlar(3, .6f); Cal(_sesBlok, ses * .3f); break;
                case CreatureEventKind.Roared: Cember(9, .6f, Altin); Cember(7, .5f, Altin, .15f); Cember(5, .4f, Altin, .3f); Cal(_sesKukre, uzak); break;
                case CreatureEventKind.Called: Cember(8, .6f, Turkuaz); Cember(6, .5f, Turkuaz, .2f); Cal(_sesKukre, ses * .6f); break;
            }
            if (c.IsShow) return;
            if (!Misafir && o.Kind == CreatureEventKind.Died && o.Killer >= 0)
                _sim.RefillFlasks(o.Killer, yaratikAyari.Creatures.FlaskRefill[(int)c.Species]);
            if (o.Kind == CreatureEventKind.Died) _silahAlani.AddCorpse((int)c.Species, c.X / Olcek, -c.Y / Olcek);
            if (c.IsTrial)
            {
                if (o.Kind != CreatureEventKind.Died) return;
                FilmOynat(Film.Duman, o.X, o.Y, 2.6f, .6f, Ak); Cal(_sesKirik, ses * .7f);
                foreach (Creature t in _yar.Trials) if (t.IsAlive) return;
                Mesaj("Deneme alanı temizlendi, R ile yenile", 6); return;
            }
            if (c.IsGuard && Zindan && c == _koruyucu.Boss && o.Kind == CreatureEventKind.Spawned) { Cal(_sesKukre, uzak); Mesaj(BossAd(c.Family) + " zindanında kalktı ve artık kimseyi tanımıyor", 6); }
            if (c.IsGuard && Zindan && c == _koruyucu.Boss && o.Kind == CreatureEventKind.Died) { foreach (Yigin y in _yigin) y.Kilitli = false; Mesaj("Zindan temizlendi, sandığı açık", 7); }
            else if (c.IsGuard && _koruyucu != null && c == _koruyucu.Boss && o.Kind == CreatureEventKind.Died) Mesaj("Koruyucun düştü, " + Mathf.RoundToInt(_koruyucu.Now.Respawn) + " sn sonra döner", 6);
            if (c.IsCamp || c.IsGuard)
            {
                if (o.Kind == CreatureEventKind.Spawned) { FilmOynat(Film.Duman, o.X, o.Y, 2.4f, .6f, Ak); Cal(_sesBlok, ses * .5f); }
                else if (o.Kind == CreatureEventKind.Died) { FilmOynat(Film.Duman, o.X, o.Y, 2.6f, .6f, Ak); Cal(_sesKirik, ses * .7f); }
                return;
            }
            switch (o.Kind)
            {
                case CreatureEventKind.Noticed when c.Species == Species.Scout: Mesaj("Dikenli seni gördü. Kesmezsen köyünü bulup sürüsünü getirir", 6); break;
                case CreatureEventKind.ScoutLost: Mesaj("Dikenli izini kaybetti"); break;
                case CreatureEventKind.VillageFound: Mesaj("Dikenli köyünü buldu! Kampına varmadan yakala", 7); break;
                case CreatureEventKind.Died:
                    GanimetDusur(c, o.Killer);
                    if (gorunur) FilmOynat(Film.Duman, o.X, o.Y, 2.6f, .6f, Ak); Cal(_sesKirik, ses * .7f);
                    if (c.Species == Species.Scout) Mesaj("Dikenli öldü, kampı yarın yenisini yollar", 5); break;
                case CreatureEventKind.RaidGathering: Cal(_sesKukre, Mathf.Max(.55f, uzak)); Mesaj("Boynuzlular kükredi: sürü 30 saniye sonra köyüne yürüyecek", 8); break;
                case CreatureEventKind.RaidMarching: Mesaj("Sürü köyüne yürüyor", 6); break;
                case CreatureEventKind.RaidArrived: Mesaj("Sürü base’ini sardı: suru yıkıyor, tezgâh durdu", 7); break;
                case CreatureEventKind.RaidBroken: Mesaj("Sürü dağıldı", 5); break;
            }
        }

        /// <summary>Ekranın üstündeki kalıcı baskın yazısı; baskın yoksa boş.</summary>
        private string BaskinYazi()
        {
            Clan k = _yar.RaidOn(0); if (k == null) return "";
            string vur = ", kalan " + k.Left + "/" + k.Members.Count;
            return k.Raid == RaidState.Gathering ? "Boynuzlular toplanıyor: " + Mathf.CeilToInt((k.RaidPhaseEnd - _yar.Tick) / 60f) + " sn"
                : k.Raid == RaidState.Marching ? "Sürü köyüne geliyor" + vur : "Base’in kuşatma altında, tezgâh durdu" + vur;
        }

        // ------------------------------------------------------------------ görüntü
        private void YaratikDiz()
        {
            DizAgi U = _c.Yaratik, W = _c.YaratikYuru, G = _c.Gomulu; U.Temizle(); W.Temizle(); G.Temizle(); float k = (float)_dunyaSaati.Blend, ca = Mathf.Cos(_aci), sa = Mathf.Sin(_aci);
            _bakan.Clear(); _yakinMob = false;
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; if (!c.IsAlive) continue;
                Yumusat(c.PrevX, c.PrevY, c.X, c.Y, k, out m.gx, out m.gy);
                float d = Uz(m.gx - _x, m.gy - _y); if (d > 100) continue;
                if (c.ShowsNotice) _bakan.Add(m);
                else if (d < 17 && c.IsSolid && !c.IsShow && !c.IsTrial && !c.IsCamp && !c.IsGuard && c.Species != Species.Sentry && c.Mood != Mood.Pile) _yakinMob = true;
                float yan = c.FaceX * ca + c.FaceY * sa; if (Mathf.Abs(yan) > .15f) m.f = yan < 0; // kamera dönünce de gittiği yana baksın
                if (c.Sink >= .98f || !_sisYok && d >= _gorus * .93f) continue;

                float b = m.b, z = 0, e = 0, X = m.gx, on = m.f ? 1 : -1; // e: eksi değeri baktığı yana yatırır
                bool yurur = c.IsMoving && c.Mood != Mood.Roll && c.Sink <= .05f;
                if (!yurur) b *= 1 + .012f * Mathf.Sin(_t * 2.2f + c.Id); // nefes
                switch (c.Mood)
                {
                    case Mood.Windup: e = -on * .1f; X += Mathf.Sin(_t * 46) * .07f; break;
                    case Mood.Charge: e = on * .17f; break;
                    case Mood.Strike: e = on * .2f; break;
                    case Mood.Flee: case Mood.Report: e += on * .09f; break;
                    case Mood.Stunned: e = Mathf.Sin(_t * 6) * .13f; break;
                    case Mood.Roar: b *= 1.04f + .035f * Mathf.Sin(_t * 30); e = -on * .05f; break;
                    case Mood.Roll: e = on * m.hz / Mathf.Max(.5f, m.b * .42f); break;
                    case Mood.Stare: case Mood.Found: z = Mathf.Abs(Mathf.Sin(_t * 5)) * .1f; break;
                    case Mood.Sleep: b *= .97f + .02f * Mathf.Sin(_t * 1.3f + c.Id); break;
                    default: if (c.IsStirring) e = Mathf.Sin(_t * 38) * .022f; break;
                }
                float yer = _v.Yukseklik(m.gx, m.gy) + z - c.Sink * (m.Tepe + .3f);
                if (yurur) W.Ekle(X, m.gy, yer, (m.Tur.dal ? b : -b) * m.Tur.yuruBoy, m.Tur.yuru + (int)(Mathf.Repeat(m.adim, 1) * YuruKare) % YuruKare, 10, .096f, m.f, e);
                else (c.Sink > .05f ? G : U).Ekle(X, m.gy, yer, m.Tur.dal ? b : -b, m.Tur.hucre, 4, .2402f, m.f, e);
            }
            OluDiz(U, W, k); U.Yaz(); W.Yaz(); G.Yaz();
        }

        /// <summary>Kıpırdayan toprak, yerdeki çatlak, sersemleme ve uzaktan görünen fener. EfektDiz çağırır.</summary>
        private void YaratikEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            Color L(Color c, float a) => new Color(c.r * isik, c.g * isik, c.b * isik, a);
            Vector3 Yerde(float x, float y, float h = .16f) => Dunya(x, y, _v.Yukseklik(x, y) + h);
            void Leke(float x, float y, float r, Color c) => E.Daire(Yerde(x, y), new Vector3(1, 0, 0), new Vector3(0, 0, .72f), r, c, 10);

            for (int i = _catlak.Count - 1; i >= 0; i--)
            {
                Catlak a = _catlak[i]; float g = 1 - (_t - a.T) / 2.6f; if (g <= 0) { _catlak.RemoveAt(i); continue; }
                if (!Gorur(a.X, a.Y)) continue;
                for (int j = i - 1; j >= 0; j--) // aynı yaratığın önceki izine kırık çizgiyle bağlanır
                {
                    if (_catlak[j].Kim != a.Kim) continue;
                    Catlak o = _catlak[j]; float u = Uz(a.X - o.X, a.Y - o.Y); if (u > 3 || u < .05f) break;
                    float px = -(a.Y - o.Y) / u, py = (a.X - o.X) / u, w = .2f * g + .05f, s = i % 2 == 0 ? .3f : -.3f, mx = (a.X + o.X) / 2 + px * s, my = (a.Y + o.Y) / 2 + py * s;
                    void Parca(float x1, float y1, float x2, float y2) => E.Dortgen(Yerde(x1 + px * w, y1 + py * w), Yerde(x2 + px * w, y2 + py * w), Yerde(x2 - px * w, y2 - py * w), Yerde(x1 - px * w, y1 - py * w), L(Koyu, .85f * g));
                    Parca(o.X, o.Y, mx, my); Parca(mx, my, a.X, a.Y); break;
                }
            }
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; if (!c.IsAlive || Mathf.Abs(m.gx - _x) > 90 || Mathf.Abs(m.gy - _y) > 90) continue;
                if (_yar.IsLampOn(c) && !_sisYok && _gece > .6f) // sisin içinden kamp ateşi gibi görünür
                {
                    float yan = m.f ? -1 : 1, t = .9f + .1f * Mathf.Sin(_t * 9 + c.Id); Vector3 o = Dunya(m.gx, m.gy, _v.Yukseklik(m.gx, m.gy) + m.b * .3f) + sag * (yan * m.b * .3f);
                    E.Daire(o, sag, ust, 2.6f * t, new Color(1, .55f, .2f, .10f)); E.Daire(o, sag, ust, 1.4f * t, new Color(1, .62f, .25f, .18f)); E.Daire(o, sag, ust, .45f * t, new Color(1, .82f, .45f, .55f));
                }
                if (!Gorur(m.gx, m.gy)) continue;
                if (SeckinGorunur(c)) SeckinHalka(E, m);
                if (c.IsStirring && c.Sink > .5f)
                {
                    float guc = c.Mood == Mood.Rumble ? 1.5f : 1;
                    for (int i = 0; i < 6; i++)
                    {
                        float q = i * 1.05f + c.Id, r = (.35f + .55f * (i % 3) / 2f) * guc, hop = Mathf.Max(0, Mathf.Sin(_t * (9 + i) + i * 2)) * .16f * guc, x = m.gx + Mathf.Cos(q) * r, y = m.gy + Mathf.Sin(q) * r * .8f;
                        Leke(x, y, .34f * guc, L(Koyu, .7f)); E.Daire(Yerde(x, y, .2f + hop), sag, ust, .22f * guc, L(new Color(.36f, .26f, .17f), 1), 8);
                    }
                }
                if (c.Mood == Mood.Stunned)
                    for (int i = 0; i < 3; i++)
                    {
                        float q = _t * 5 + i * 2.09f; Vector3 o = Dunya(m.gx, m.gy, _v.Yukseklik(m.gx, m.gy) + m.Tepe + .3f) + sag * (Mathf.Cos(q) * .9f) + ust * (Mathf.Sin(q) * .25f);
                        E.Daire(o, sag, ust, .2f, L(Koyu, 1), 6); E.Daire(o, sag, ust, .13f, Altin, 6);
                    }
            }
        }

        // ------------------------------------------------------------------ sergi: her türden bir örnek
        private static readonly Rect YaratikSergi = new Rect(1150, 975, 68, 58); // Orta ova: haritada boş bırakılan düz yer
        private static readonly int[] SergiDizi = { 0, 2, 1, 3, 4, 5, 6, 7, 8, 9, 10, 11 }; // her sırada küçükten büyüğe
        private static readonly string[] SergiYazi =
        {
            "Merakla gelir, korkunca kampa kaçar", "Eşinir, dümdüz hücum eder", "Gözcü: köyünü bulup sürüyü getirir", "Kükreyince aile toplanır",
            "Toprağın altında bekler, birden çıkar", "Bakınca donar, dönünce yaklaşır", "Gece ışığıyla tuzağa çeker", "Kampta kıpırdamaz, Sürünenleri çağırır",
            "Taş sanılır, basınca yuvarlanır", "Yuvaya giden yolu kapatır", "Yerin altından gelip fırlar", "Yuvanın ocağı, oyunda hiç ayrılmaz"
        };
        private static readonly string[] AileAd = { "Boynuzlular", "Kayıplar", "Taşkanlar" };
        private readonly List<Yaratik> _yarSergi = new List<Yaratik>();
        private bool YaratikSergide => _yarSergi.Count > 0 && Icinde(YaratikSergi, _x, _y, 20);

        /// <summary>Yaratık sergisini açar ve oraya gider.</summary>
        public void YaratikSergiGit()
        {
            if (_yarSergi.Count == 0) YaratikSergiKur();
            _hUz = _uz = 112; Git(YaratikSergi.center.x, YaratikSergi.center.y + 4);
            Mesaj("Bütün yaratıklar: her sırada bir aile. Burada sana dokunmazlar", 6);
        }

        private void YaratikSergiKur()
        {
            AlaniBosalt(YaratikSergi); var hepsi = new List<Yaratik>(_v.Yaratiklar);
            for (int i = 0; i < 12; i++)
            {
                YaratikTuru t = _v.YaratikTurleri[SergiDizi[i]];
                var m = new Yaratik { tur = SergiDizi[i], Tur = t, b = t.boy, x = YaratikSergi.center.x + (i % 4 - 1.5f) * 16, y = YaratikSergi.yMax - 14 - i / 4 * 16 };
                m.hx = m.x; m.hy = m.y; m.C = _yar.AddShow((Species)m.tur, m.x, m.y, m.Govde); m.Yerles(); _yarSergi.Add(m); hepsi.Add(m);
            }
            _v.Yaratiklar = hepsi.ToArray();
            for (float y = YaratikSergi.yMin; y <= YaratikSergi.yMax; y += 20) Isaretle(YaratikSergi.center.x, y, 70);
            SisIsle();
        }

        private void YaratikSergiYazi()
        {
            foreach (Yaratik m in _yarSergi)
            {
                Vector2 e = Ekran(m.hx, m.hy + 2.2f, _v.Yukseklik(m.hx, m.hy + 2.2f)); if (e.y < 0 || e.y > _yuk) continue;
                Yazi(new Rect(e.x - 140, e.y, 280, 22), m.Tur.ad + " (" + AileAd[m.tur / 4] + ")", 15, Altin, TextAnchor.UpperCenter, true);
                Yazi(new Rect(e.x - 140, e.y + 18, 280, 18), SergiYazi[m.tur], 12, Kagit, TextAnchor.UpperCenter);
            }
        }

        // ------------------------------------------------------------------ editör denemesi: "yaratik sergi | durum | seckin | git <tür> [zorluk] | vur <hasar> [tür]"; son ikisi gezenler içindir
        private string YaratikDene(string[] p)
        {
            if (p.Length > 1 && p[1] == "sergi") YaratikSergiGit();
            if (p.Length > 1 && p[1] == "seckin") // en yakın seçkinin yanına gider, hepsini sayar
            {
                Yaratik s = null; int n = 0, hepsi = 0; foreach (Yaratik m in _v.Yaratiklar) { if (m.C.IsAlive && !m.C.IsTrial && !m.C.IsShow && !m.C.IsCamp) hepsi++; if (!SeckinGorunur(m.C) || m.C.IsTrial) continue; n++; if (s == null || Uz(m.C.X - _x, m.C.Y - _y) < Uz(s.C.X - _x, s.C.Y - _y)) s = m; }
                if (s == null) return "seçkin yok"; Git(s.C.X + 5, s.C.Y + 2); GorGuncelle(); return $"{n} seçkin / {hepsi}, en yakını {s.Tur.ad} zorluk {s.C.Clan.Tier} [{SeckinYazi(s.C.Mods)}] can {s.C.Health:0}/{s.C.MaxHealth:0} kalkan {s.C.Shield:0}";
            }
            if (p.Length > 2)
            {
                int sayi = int.Parse(p[2]), zor = p.Length > 3 ? int.Parse(p[3]) : 0; Yaratik en = null; float u = float.MaxValue; bool git = p[1] == "git";
                foreach (Yaratik m in _v.Yaratiklar)
                {
                    Creature c = m.C; float d = Uz(c.X - _x, c.Y - _y); if (!c.IsAlive || c.IsShow || c.IsTrial || c.IsCamp || c.IsGuard || d >= u) continue;
                    if (git ? (int)c.Species != sayi || zor > 0 && c.Clan.Tier != zor : p.Length > 3 && (int)c.Species != zor) continue;
                    u = d; en = m;
                }
                if (en == null) return "yok";
                if (git) { Git(en.C.X + 6, en.C.Y + 2); GorGuncelle(); } else Vur(en, 1, 0, .1f, sayi);
                return $"{en.Tur.ad} zorluk {en.C.Clan.Tier} can {en.C.Health:0}/{en.C.MaxHealth:0} dövüşüyor {en.C.IsFighting} {en.C.Mood} uzaklık {Uz(en.C.X - _x, en.C.Y - _y):0.0} canım {Benim.Health:0} yerde {_yigin.Count} {(_yigin.Count > 0 ? _yigin[_yigin.Count - 1].Ad : "")} top {_savaslar.Orbs.All.Count} çanta [{Liste(_canta)}] mesaj {_mesaj}";
            }
            if (p.Length > 1 && p[1] == "baskin") _yar.BringSiege(0);
            if (p.Length > 2 && p[1] == "boss" && _koruyucu != null) _yar.Hit(_koruyucu.Boss, int.Parse(p[2]), 0, 1, 0); // base'in ya da zindanın boss'u
            var say = new SortedDictionary<string, int>(); foreach (Creature c in _yar.Creatures) if (!c.IsShow) { string s = c.Species + "/" + c.Mood; say.TryGetValue(s, out int n); say[s] = n + 1; }
            string y = ""; foreach (KeyValuePair<string, int> s in say) y += s.Key + " " + s.Value + ", ";
            return $"yaratık {_yar.Creatures.Count}, gece {_yar.IsNight}, baskın [{BaskinYazi()}] {y}mesaj {_mesaj}";
        }
    }
}
