using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Client;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Sim;
using UnityEngine;
using Rastgele = UnityEngine.Random;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Dövüş kurallarını (CombatSim) haritaya bağlar: tuşları komuta çevirir, hareketi dünya saatinin tikinde yürütür,
    /// evreleri animasyonla gösterir. Tek başına oynarken bir deneme rakibi, odada öteki oyuncular vardır (HaritaOnline.cs).
    /// Kural burada yazılmaz, hepsi CombatSim'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>1 metrenin haritadaki karşılığı: 4,71 birimlik karakter 1,8 metre sayılır.</summary>
        private const float Olcek = KarakterBoy / 1.8f;
        private const int Ben = 0, Oteki = 1, RakipKlas = 1;

        /// <summary>Karşındaki savaşçı: deneme rakibi ya da odadaki başka bir oyuncu.</summary>
        private sealed class Rakip
        {
            public int Id, Klas = RakipKlas, Seviye = 1; public Konuk Hat; // Hat: oda sahibinde, bu oyuncunun bağlantısı
            public float Soluk, SolukAn;
            public float X, Y, OncX, OncY, GX, GY, EvX, EvY; // mantık, önceki tik, görünen, evi
            public float Dx, Dy = 1, Yol, An;
            public bool Yuruyor, Kosuyor, Pesinde, Cokmus, Fenerli;
        }

        private readonly WorldClock _dunyaSaati = new WorldClock();
        private CombatSim _sim; private DummyBrain _beyin;
        private readonly List<Rakip> _otekiler = new List<Rakip>(); // numarası 1'den başlayan bütün dövüşçüler; yeri boş olanlar da
        private Action _tik;
        private float _mx, _my, _oncX, _oncY, _gorX, _gorY; // oyuncunun mantık konumu, önceki tikteki yeri, ekranda gösterilen yeri
        private float _tikSx, _tikSy, _tikL;
        private bool _dovusAni, _yuzAlindi, _saldiriTus, _blokTus, _blokGitti;

        private Rakip _rakip => _otekiler[0]; // deneme rakibi; odada bu yer de bir oyuncunundur
        private Fighter Benim => _sim.Fighters[Ben];
        private Fighter Rakibim => _sim.Fighters[Oteki];
        private bool Savasta => Benim.InFight;
        private bool DovusMesgul => Benim.Phase != FighterPhase.Free || Benim.IsBlocking;
        private bool YuzKilitli => Benim.CombatOwnsFacing;
        private bool Kosabilir() => _sim.TryRun(Ben);
        /// <summary>Dostunu çalıda da görürsün.</summary>
        private bool Gorunur(int kim) => kim == Ben || _sim.Fighters[kim].IsPresent && (!_sim.Fighters[kim].IsHidden || !_sim.CanHarm(kim, Ben)) && Gorur(_otekiler[kim - 1].GX, _otekiler[kim - 1].GY);
        private bool Dost(int kim) => Online && !_sim.CanHarm(kim, Ben);
        /// <summary>Saklanma çalısının içi. Gizli olup olmadığına CombatSim karar verir.</summary>
        private bool Calida(float x, float y) { foreach (Nokta q in _v.Calilar) if (Mathf.Abs(q.x - x) < 2.3f && Mathf.Abs(q.y - y) < 1.7f) return true; return false; }
        private bool Uzakci => UzakciMi(_secili);

        // ------------------------------------------------------------------ kurulum
        private void DovusKur()
        {
            if (!dovusAyari) { Debug.LogError("Harita: dövüş ayar dosyası bağlı değil, başlangıç değerleri kullanılıyor"); dovusAyari = ScriptableObject.CreateInstance<CombatTuning>(); }
            _sim = new CombatSim(dovusAyari.Combat); _tik = Tik;
            _otekiler.Clear(); for (int i = 1; i < OnlineRules.MaxPlayers; i++) _otekiler.Add(new Rakip { Id = i });
            RakipEveDon(); _sim.Add(_x / Olcek, -_y / Olcek, Derece(_dx, _dy), Uzakci);
            foreach (Rakip r in _otekiler) { _sim.Add(r.X / Olcek, -r.Y / Olcek, 0); if (r.Id != Oteki) _sim.Leave(r.Id); }
            _beyin = new DummyBrain(_sim, Oteki, Ben, dovusAyari.Dummy, (uint)Rastgele.Range(1, int.MaxValue));
            _gorX = _mx = _oncX = _x; _gorY = _my = _oncY = _y;
            SesKur();
        }

        private void DovusSil()
        {
            foreach (AudioClip s in new[] { _sesAgir, _sesBlok, _sesSavustur, _sesDarbe, _sesKirik, _sesKukre, _sesTik }) if (s) Destroy(s);
        }

        private void DovusKarakterSec() { _sim?.SetRanged(Ben, Uzakci); AgacKomut(SkillAction.SelectClass, _secili); SeviyeKomut(HeroAction.SelectClass, _secili); }

        private void RakipEveDon()
        {
            Yer b = _v.Bazlar[_ben]; bool kampta = SavasVar && (_ekran == Ekranlar.Yukleme || Savasda); // kapının önündeki düzlükte, yolun kenarında
            YerBul(kampta ? _savas.Plan.GateX + 17 : b.x + 1, kampta ? _savas.Plan.GateY + 12 : b.y + 20, out _rakip.EvX, out _rakip.EvY);
            _rakip.X = _rakip.OncX = _rakip.GX = _rakip.EvX; _rakip.Y = _rakip.OncY = _rakip.GY = _rakip.EvY; _rakip.Pesinde = false;
        }

        // ------------------------------------------------------------------ açılar (dövüşte 0 derece kuzey, 90 doğu)
        private static float Derece(float dx, float dy) => Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg;
        private static Vector2 Yonu(double derece) { float r = (float)derece * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(r), -Mathf.Cos(r)); }
        /// <summary>Ekrandaki yönü haritadakine çevirir; aynı işlem tersini de yapar.</summary>
        private Vector2 EkranHarita(float a, float b) { float c = Mathf.Cos(_aci), s = Mathf.Sin(_aci); return new Vector2(c * a + s * b, s * a - c * b); }
        private void YonVer(double derece) { Vector2 d = Yonu(derece), e = EkranHarita(d.x, d.y); Bak(e.x, e.y); }
        /// <summary>Hamlede gövde hamlenin yönüne, öteki durumlarda yüzün yönüne çizilir.</summary>
        private static double Gorunus(Fighter f) =>
            f.Phase == FighterPhase.Windup || f.Phase == FighterPhase.Strike || f.Phase == FighterPhase.Recovery || f.Phase == FighterPhase.Dodge ? f.ActionDirection : f.Facing;

        /// <param name="tus">Basılan yetenek; -1: basış yok, süren hamleye bakılır.</param>
        private double Nisan(int tus = -1)
        {
            float a = DenemeNisan.x, b = DenemeNisan.y;
            if (DenemeSuruyor && DenemeNisan != Vector2.zero) { Vector2 e = EkranHarita(a, b); return Derece(e.x, e.y); }
            if (!FareYonu(out _, out _)) return Benim.Facing;
            AbilitySettings yetenek = tus >= 0 ? _sim.Ability(Ben, tus).Ability : Benim.Casting;
            bool yere = yetenek != null ? yetenek.Shape == AbilityShape.Ground : Benim.Ranged ? KlasOf(Ben) == 6 : Benim.Weapon != null && (Benim.Weapon.Shot == ShotKind.Lob || Benim.Weapon.Act == WeaponAct.PlantStaff); // şişe de yere düşer
            Vector2 d = FareYeri(yere) - new Vector2(_x, _y); _nisan = d.magnitude;
            return _nisan < .3f ? Benim.Facing : Derece(d.x, d.y);
        }

        /// <summary>
        /// İmlecin haritadaki yeri. İmleç bir düşmanın üstündeyse onun ayağının bastığı yerdir. Değilse mermiye, elden çıktığı
        /// yükseklikte bakılır: ekranda dümdüz giden mermi böylece tam imlecin içinden geçer. Yere atılan zemine bakar.
        /// </summary>
        private Vector2 FareYeri(bool yere)
        {
            float en = float.MaxValue; Vector2 yer = default; Vector3 sag = kamera.transform.right, ust = kamera.transform.up;
            void Dene(float x, float y, float boy, float yari)
            {
                Vector3 ayak = Dunya(x, y, _v.Yukseklik(x, y)), p = kamera.WorldToScreenPoint(ayak), bas = kamera.WorldToScreenPoint(ayak + ust * boy);
                float w = Mathf.Abs(kamera.WorldToScreenPoint(ayak + sag * yari).x - p.x), uzak = Mathf.Abs(_fare.x - p.x);
                if (p.z <= 0 || uzak > w || uzak >= en || _fare.y < p.y - w * .4f || _fare.y > bas.y) return;
                en = uzak; yer = new Vector2(x, y);
            }
            foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsAlive && _sim.CanHarm(Ben, r.Id) && Gorunur(r.Id)) Dene(r.GX, r.GY, KarakterBoy, 1.3f);
            foreach (Turret t in _taret.Turrets) { Vector2 p = Haritada(t.X, t.Z); if (_sim.CanHarm(Ben, t.Owner) && Gorur(p.x, p.y)) Dene(p.x, p.y, TaretBoy, 1.3f); }
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && !Koruyucum(m.C) && Mathf.Abs(m.gx - _x) < 70 && Mathf.Abs(m.gy - _y) < 70 && Gorur(m.gx, m.gy)) Dene(m.gx, m.gy, m.Tepe, Mathf.Max(1, m.Govde));
            if (en < float.MaxValue) return yer;
            Ray isin = kamera.ScreenPointToRay(_fare); float k = (_h + (yere ? 0 : 2.8f) - isin.origin.y) / isin.direction.y; Vector3 o = isin.origin + isin.direction * k;
            return new Vector2(o.x, -o.z);
        }

        // ------------------------------------------------------------------ tuşlar
        private void Komut(int kim, CombatAction ne, double yon = 0, int tus = 0)
        {
            if (_sim.Submit(new CombatCommand(_sim.Tick, kim, ne, yon, tus, _nisan / Olcek))) KareYaz(InputKind.Combat, (int)ne, tus, yon, _nisan / Olcek);
        }
        /// <summary>Deneme tuşlarının hareketi (H, K) sürüyor.</summary>
        private bool Havada => !Serbest && !_dovusAni && !_kesAni;

        private void SaldiriBas()
        {
            if (SayfaAcik || Havada) return;
            Komut(Ben, _saldiriTus ? CombatAction.AttackHold : CombatAction.Attack, Nisan());
        }

        /// <summary>Hazırlık bitmeden bırakılırsa saldırı hafif kalır.</summary>
        private void SaldiriBirak()
        {
            if (_saldiriTus) Komut(Ben, CombatAction.AttackRelease);
            _saldiriTus = false;
        }

        /// <summary>Boşluk: yürünen yöne, duruyorsa yüzün baktığı yöne dash.</summary>
        private void DodgeBas(float sx, float sy)
        {
            if (SayfaAcik || Havada) return;
            Vector2 d = EkranHarita(sx, sy);
            Komut(Ben, CombatAction.Dodge, Uz(sx, sy) > .15f ? Derece(d.x, d.y) : Benim.Facing);
        }

        /// <summary>Hazırlıkta saldırıyı iptal eder (feint), başka zaman blok ve savaş duruşudur.</summary>
        private void BlokBas()
        {
            if (Benim.Phase == FighterPhase.Windup) { Komut(Ben, CombatAction.Cancel); return; }

            _blokTus = true; BlokGonder();
        }

        private void BlokGonder()
        {
            if (!_blokTus || _blokGitti || Havada || SayfaAcik || !Benim.IsAlive) return;
            _blokGitti = true; Komut(Ben, CombatAction.BlockDown, Nisan());
        }

        private void BlokBirak()
        {
            if (_blokGitti) Komut(Ben, CombatAction.BlockUp);
            _blokTus = _blokGitti = false;
        }

        // ------------------------------------------------------------------ dünya saati
        private void DovusIlerle(float sx, float sy, float l)
        {
#if UNITY_EDITOR
            if (Time.frameCount % 30 == 0) _sim.Apply(dovusAyari.Combat); // ayar dosyası oynarken değiştirilebilsin
#endif
            if (_x != _gorX || _y != _gorY) { _mx = _oncX = _x; _my = _oncY = _y; } // başka bir yere taşındı
            _x = _mx; _y = _my; _tikSx = sx; _tikSy = sy; _tikL = l;
            float kare = _dt; _dt = 1f / WorldClock.TicksPerSecond;
            _dunyaSaati.Advance(Time.deltaTime, _tik);
            _dt = kare; _mx = _x; _my = _y;
            float k = (float)_dunyaSaati.Blend;
            Yumusat(_oncX, _oncY, _mx, _my, k, out _gorX, out _gorY); _x = _gorX; _y = _gorY;
            foreach (Rakip r in _otekiler) Yumusat(r.OncX, r.OncY, r.X, r.Y, k, out r.GX, out r.GY);
        }

        private static void Yumusat(float ox, float oy, float x, float y, float k, out float gx, out float gy)
        {
            if (Uz(x - ox, y - oy) > 3) k = 1; // ışınlanma: arada kayma görünmesin
            gx = Mathf.Lerp(ox, x, k); gy = Mathf.Lerp(oy, y, k);
        }

        private void Tik()
        {
            _oncX = _x; _oncY = _y; foreach (Rakip r in _otekiler) { r.OncX = r.X; r.OncY = r.Y; }
            if (Misafir) AkisAdim(); else if (Online) KonukAdim();
            ArenaKur();
            YetenekAdim(); EsyaAdim(); BlokGonder();
            if (Benim.IsBlocking || Benim.Phase == FighterPhase.Windup || _sim.AimsWhileStriking(Ben)) Komut(Ben, CombatAction.Aim, Nisan());
            KesAdim(); AniHareket(_tikSx, _tikSy, _tikL); ZincirTut(); GirdapCek(); _sim.SetCover(Ben, Calida(_x, _y));
            _sim.Place(Ben, _x / Olcek, -_y / Olcek, Derece(_dx, _dy));
            if (!Online && !_mac)
            {
                RakipYuru(); _sim.SetCover(Oteki, Calida(_rakip.X, _rakip.Y));
                _sim.Place(Oteki, _rakip.X / Olcek, -_rakip.Y / Olcek, Derece(_rakip.Dx, _rakip.Dy));
                if (_rakip.Pesinde && !(DenemeSuruyor && DenemeBeyinsiz)) _beyin.Think();
            }
            if (!Misafir) YaratikAdim();
            OrtakAdim(); SaldiriIlerle(); KoyAdim(); AgacAdim();
            if (Misafir) { KareYolla(); _sim.StepMirror(Ben); } else _sim.Step();
            UcanAdim();
            for (int i = 0; i < _sim.Events.Count; i++) if (!Misafir || Ongorulur(_sim.Events[i].Kind)) Oldu(_sim.Events[i]); // yaratığa değen darbe listeye yeni olay ekleyebilir
            if (Online && !Misafir) DurumYolla();
            DovusSayi(); Esitle(); AltinDusur(); Kaldir();
        }

        /// <summary>Kuralların kararını görünüşe geçirir.</summary>
        private void Esitle()
        {
            Fighter f = Benim;
            if (Donuyor(f)) { YonVer(_sim.Tick * 14.0); _yuzAlindi = true; }
            else if (f.CombatOwnsFacing) { YonVer(Gorunus(f)); _yuzAlindi = true; }
            else if (_yuzAlindi) { YonVer(f.Facing); _yuzAlindi = false; }
            if (DovusMesgul) { _dovusAni = true; DovusKare(f, _secili, _tikL > .15f && _sim.MoveScale(Ben) > 0, out _ad, out _an); }
            else if (_dovusAni) { _dovusAni = false; _ad = "bekleme"; _an = 0; }
            foreach (Rakip r in _otekiler)
                if (_sim.Fighters[r.Id].CombatOwnsFacing) { Vector2 d = Yonu(Donuyor(_sim.Fighters[r.Id]) ? _sim.Tick * 14.0 : Gorunus(_sim.Fighters[r.Id])); r.Dx = d.x; r.Dy = d.y; }
        }

        /// <summary>Ölen bir süre sonra kalkar: sen base'inde, rakip kendi yerinde, kampta ölen kapısının önünde.</summary>
        private void Kaldir()
        {
            if (Misafir) { if (_oluydum && Benim.IsAlive) Dogus(OnlineDogus); _oluydum = !Benim.IsAlive; return; } // kararı oda sahibi verir
            foreach (Fighter f in _sim.Fighters)
            {
                if (!f.IsPresent || f.IsAlive || _sim.Tick - f.PhaseStart < CombatSim.ToTicks(dovusAyari.Dummy.RespawnTime)) continue;
                if (_mac && f.Id == Ben) { MacBit(false); return; }
                _sim.Revive(f.Id);
                if (Online) { if (f.Id == Ben) Dogus(OnlineDogus); } else if (f.Id == Oteki) RakipEveDon(); else { Dogus(Basla); _sayacVar = false; }
            }
        }

        // ------------------------------------------------------------------ hareket
        private float YolYon(Vector2 d, float hiz)
        {
            float ox = _x, oy = _y; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(hiz) * _dt / .4f));
            for (int i = 0; i < n; i++) Yuru(d.x * hiz * _dt / n, d.y * hiz * _dt / n);
            return Uz(_x - ox, _y - oy);
        }

        // ---- taşın yanından geçme: yalnız yürürken ve koşarken; dodge ile atılma dümdüz gider
        private const float OnuneBak = 2.6f; // bir metre
        private readonly SideStep _yan = new SideStep(), _rakipYan = new SideStep();

        /// <summary>Önünü taş, kaya ya da gövde kesiyorsa yanından geçen yön. Rakip ve yaratıklar engel sayılmaz: üstlerine yürünebilir.</summary>
        private Vector2 YanindanGec(SideStep yan, float x, float y, Vector2 d, float govde)
        {
            if (d.sqrMagnitude < .0001f) return d;
            if (!TasVar(x, y, d, govde)) { yan.Pick(Derece(d.x, d.y), a => true); return d; }
            return Yonu(yan.Pick(Derece(d.x, d.y), a => { Vector2 e = Yonu(a); return !TasVar(x, y, e, govde) && _v.ZeminUygun(x + e.x * 1.2f, y + e.y * 1.2f) && !KampDolu(x + e.x * 1.2f, y + e.y * 1.2f, govde - .1f) && (_v.Dolu == null || !_v.Dolu(x + e.x * 1.2f, y + e.y * 1.2f, govde - .1f)); }));
        }

        private bool TasVar(float x, float y, Vector2 d, float govde)
        {
            bool Keser(float X, float Y, float r)
            {
                float a = X - x, b = Y - y, on = a * d.x + b * d.y; if (on <= 0) return false; // arkada ya da tam yanda
                float u = Mathf.Min(on, OnuneBak), p = a - d.x * u, q = b - d.y * u; r += govde - .05f; return p * p + q * q < r * r;
            }
            foreach (int i in _v.Engeller(x, y)) { Vector4 e = _v.Engel(i); if (Keser(e.x, e.y, e.z)) return true; }
            foreach (int i in _v.Engeller(x + d.x * OnuneBak, y + d.y * OnuneBak)) { Vector4 e = _v.Engel(i); if (Keser(e.x, e.y, e.z)) return true; } // komşu hücre
            foreach (Kaynak p in _v.Kaynaklar)
            {
                if (Mathf.Abs(p.x - x) >= 10 || Mathf.Abs(p.y - y) >= 10) continue;
                for (int i = 0; i < p.mik && i < p.yer.Length; i++) { Vector3 e = KaynakEngel(p, i); if (Keser(e.x, e.y, e.z)) return true; }
            }
            return false;
        }

        /// <summary>Hamle ya da blok sürerken hareketi kurallar belirler. Doğruysa olağan yürüyüş bu tikte çalışmaz.</summary>
        private bool DovusHareketi(float sx, float sy, bool yur)
        {
            if (!DovusMesgul) return false;
            _adim = 0; float atilma = (float)_sim.ForcedSpeed(Ben), olcek = (float)_sim.MoveScale(Ben);
            if (atilma > 0) YolYon(Yonu(_sim.ForcedDirection(Ben)), atilma * Olcek);
            else if (yur && olcek > 0)
            {
                if (!YuzKilitli) Bak(sx, sy);
                _yol += YolYon(YanindanGec(_yan, _x, _y, EkranHarita(sx, sy).normalized, Govde), YuruHizi(_secili) * olcek); _faz = Mathf.Repeat(_yol / 5.8f, 1);
            }
            return true;
        }

        private float YuruHizi(int klas) => 8 * 110f / _v.Ani[klas]["yurume"].ms;
        private float KosHizi(int klas) => 15.5f * Mathf.Sqrt(110f / _v.Ani[klas]["yurume"].ms);

        private void DovusEngeli() { foreach (Rakip r in _otekiler) if (_sim.Fighters[r.Id].IsAlive) _yakinEngel.Add(new Vector3(r.X, r.Y, 1.2f)); foreach (Turret t in _taret.Turrets) { Vector2 p = Haritada(t.X, t.Z); _yakinEngel.Add(new Vector3(p.x, p.y, 1)); } }

        /// <summary>Deneme rakibinin yürüyüşü: yakına gelince peşine düşer, çok uzaklaşınca bırakıp evine döner.</summary>
        private void RakipYuru()
        {
            Rakip r = _rakip; Fighter f = Rakibim; r.Yuruyor = r.Kosuyor = false; r.An += _dt * 1000;
            float a = _x - r.X, b = _y - r.Y, d = Uz(a, b);
            r.Pesinde = f.IsAlive && Benim.IsAlive && !Benim.IsHidden && d < (r.Pesinde ? dovusAyari.Dummy.GiveUpFrom : dovusAyari.Dummy.NoticeFrom) * Olcek;
            if (!f.IsAlive) return;
            float atilma = (float)_sim.ForcedSpeed(Oteki);
            if (atilma > 0) { RakipIt(Yonu(_sim.ForcedDirection(Oteki)) * (atilma * Olcek * _dt)); return; }
            float dur = (float)dovusAyari.Dummy.AttackFrom * Olcek * .8f;
            if (!r.Pesinde) { a = r.EvX - r.X; b = r.EvY - r.Y; d = Uz(a, b); dur = 1; }
            if (d < .01f) return;
            var yon = new Vector2(a / d, b / d);
            if (!f.CombatOwnsFacing && (r.Pesinde || d > dur)) { r.Dx = yon.x; r.Dy = yon.y; }
            float olcek = (float)_sim.MoveScale(Oteki);
            if (d <= dur || olcek == 0) return;
            r.Yuruyor = true; r.Kosuyor = r.Pesinde && d > 4 * Olcek && _sim.TryRun(Oteki);
            float hiz = (r.Kosuyor ? KosHizi(RakipKlas) : YuruHizi(RakipKlas)) * olcek; r.Yol += RakipIt(YanindanGec(_rakipYan, r.X, r.Y, yon, .75f) * (hiz * _dt));
        }

        private float RakipIt(Vector2 v)
        {
            Rakip r = _rakip; float ox = r.X, oy = r.Y;
            if (_v.Gecer(r.X + v.x, r.Y + v.y, .7f)) { r.X += v.x; r.Y += v.y; v = Vector2.zero; } // çapraz açıksa eksen eksen denenmez, köşeye takılmaz
            if (_v.Gecer(r.X + v.x, r.Y, .7f)) r.X += v.x;
            if (_v.Gecer(r.X, r.Y + v.y, .7f)) r.Y += v.y;
            if (Benim.IsAlive && Uz(r.X - _x, r.Y - _y) < 1.8f && Uz(r.X - _x, r.Y - _y) < Uz(ox - _x, oy - _y)) { r.X = ox; r.Y = oy; } // içinden geçmesin
            return Uz(r.X - ox, r.Y - oy);
        }

        // ------------------------------------------------------------------ görünüş
        /// <summary>Evreyi eldeki çizimlere yayar. Darbe karesi, darbenin gerçekten vurduğu ana denk gelir.</summary>
        private void DovusKare(Fighter f, int klas, bool yuruyor, out string ad, out float an)
        {
            string atak = _v.KlasAni[klas].saldiri; int vur = klas == 3 ? 3 : 4;
            float p = f.PhaseEnd > f.PhaseStart ? Mathf.Clamp01((_sim.Tick - f.PhaseStart) / (float)(f.PhaseEnd - f.PhaseStart)) * .999f : 0, k; // k: kare
            switch (f.Phase)
            {
                case FighterPhase.Windup: ad = atak; k = f.IsHeavy ? vur - .01f : p * vur; break; // ağırlaşınca silah havada bekler
                case FighterPhase.Strike when f.Casting != null && f.Casting.Dash != 0: ad = "dash"; k = (.15f + p * .6f) * _v.Ani[klas][ad].n; break;
                case FighterPhase.Strike when Donuyor(f): ad = atak; k = vur; break;
                case FighterPhase.Strike: ad = atak; k = vur + p; break;
                case FighterPhase.Recovery: ad = atak; k = vur + 1 + p * (_v.Ani[klas][ad].n - vur - 1); break;
                case FighterPhase.Dodge: ad = "dash"; k = p < .5f ? 1 + p * 9 : 5.5f + (p - .5f) * 2 * (_v.Ani[klas][ad].n - 5.5f); break; // yolun yarısı hareket, kalanı toparlanma
                case FighterPhase.Staggered:
                case FighterPhase.Open: ad = "darbe-alma"; k = p * _v.Ani[klas][ad].n; break;
                case FighterPhase.Exhausted: // dizinin üstünde soluklanır
                    ad = "egilme"; k = p < .15f ? p / .15f * 3 : p < .85f ? 3 + Mathf.PingPong((p - .15f) * 6, 2.5f) : 6 + (p - .85f) / .15f * (_v.Ani[klas][ad].n - 6); break;
                case FighterPhase.Dead: ad = "olme"; an = (_sim.Tick - f.PhaseStart) * 1000f / CombatSim.TicksPerSecond; return;
                default: ad = yuruyor ? "yurume" : atak; k = 1; break; // geçici blok duruşu: çizimi gelene kadar saldırının ilk karesi
            }
            an = k * _v.Ani[klas][ad].ms;
        }

        // ------------------------------------------------------------------ uzak saldırılar: yer haritada, sonuç CombatSim'de
        private Vector2 Yeri(int kim) => kim == Ben ? new Vector2(_x, _y) : new Vector2(_otekiler[kim - 1].X, _otekiler[kim - 1].Y);
        /// <summary>Ekranda gösterildiği yer: iki tikin arası.</summary>
        private Vector2 Cizilen(int kim) => kim == Ben ? new Vector2(_x, _y) : new Vector2(_otekiler[kim - 1].GX, _otekiler[kim - 1].GY);

        /// <summary>Merminin gövdeye değme payı, metre: düz gidenlerde geniş, değince patlayanlarda dar.</summary>
        private float DegmePayi(Mermi m)
        {
            CombatSettings a = dovusAyari.Combat; bool patlar = m.Beceri != null ? m.Beceri.Radius > 0 : m.Tur == MermiTur.Buyu;
            return (float)(patlar ? a.BlastTouch : (m.Agir ? a.HeavyArrow : a.Arrow).Radius);
        }

        /// <summary>Merminin değdiği dövüşçü, yoksa -1. Dodge atanın içinden geçer.</summary>
        private int MermiDegdi(Mermi m)
        {
            float r = DegmePayi(m) * Olcek;
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                Vector2 y = Yeri(i);
                if (_sim.CanHarm(m.Sahip, i) && _sim.CanBeHit(i) && (m.Vurulan == null || !m.Vurulan.Contains(i)) && Uz(y.x - m.X, y.y - m.Y) < r) return i;
            }
            return -1;
        }

        private void UzakVur(RangedKind tur, int sahip, int kim, float x, float y) => _sim.Report(new RangedHit(tur, sahip, kim, x / Olcek, -y / Olcek));

        private void AlanVur(RangedKind tur, int sahip, float x, float y, double yaricap)
        {
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                Vector2 k = Yeri(i);
                if (_sim.CanHarm(sahip, i) && _sim.CanBeHit(i) && Uz(k.x - x, k.y - y) < yaricap * Olcek) UzakVur(tur, sahip, i, x, y);
            }
        }

        private void RakipDiz(DizAgi d, Rakip r)
        {
            if (!Gorunur(r.Id)) return;
            Fighter f = _sim.Fighters[r.Id]; string ad; float an; Hareket A; int k;
            if (f.Phase != FighterPhase.Free || f.IsBlocking) DovusKare(f, r.Klas, r.Yuruyor, out ad, out an);
            else if (r.Cokmus) { ad = "egilme"; an = 3 * _v.Ani[r.Klas][ad].ms; }
            else { ad = r.Kosuyor ? "kosma" : r.Yuruyor ? "yurume" : "bekleme"; an = r.An; }
            A = _v.Ani[r.Klas][ad];
            if (ad == "yurume" || ad == "kosma") k = Mathf.Min(A.n - 1, (int)(Mathf.Repeat(r.Yol / (ad == "kosma" ? 10.5f : 5.8f), 1) * A.n));
            else if (ad == "bekleme") k = (int)(Soluk(r, f, an) / A.ms) % A.n;
            else k = Mathf.Min(A.n - 1, (int)(an / A.ms));
            Vector2 e = EkranHarita(r.Dx, r.Dy); int yon = Mathf.Abs(e.x) >= Mathf.Abs(e.y) * .75f ? 0 : e.y > 0 ? 2 : 1;
            int yetenek = YetenekKaresi(f); if (yetenek >= 0) { YetenekKareDiz(GorunusKlas(r.Id), yetenek, r.GX, r.GY, AyakYuk(r.GX, r.GY, _v.Yukseklik(r.GX, r.GY)), yon, yon == 0 && e.x < 0); return; }
            KarakterEkle(d, _c.Elde, r.Klas, f, ad, k, r.GX, r.GY, AyakYuk(r.GX, r.GY, _v.Yukseklik(r.GX, r.GY)), yon, yon == 0 && e.x < 0);
        }

        /// <summary>Yorulan rakip daha hızlı nefes alır; staminası yalnız buradan anlaşılır.</summary>
        private float Soluk(Rakip r, Fighter f, float an)
        {
            float gec = Mathf.Clamp(an - r.SolukAn, 0, 100); r.SolukAn = an;
            r.Soluk += gec * (1 + 2.5f * (1 - Mathf.Clamp01((float)(f.Stamina / _sim.MaxStamina(f.Id)))));
            return r.Soluk;
        }

        private void Oldu(CombatEvent o)
        {
            if (_olaylar.Count < 200) _olaylar.Add(o.Kind + ":" + o.Actor + ">" + o.Target);
            if (Online && !Misafir) _notlar.Add(o.Tick, NoteKind.Combat, (int)o.Kind, o.Actor, o.Target);
            if (o.Target == Oteki) _rakip.Pesinde = true; // uzaktan vurulan rakip atanın üstüne gelir
            void Halka(int kim, float r, float kal, Color c) { Vector2 k = Yeri(kim); HalkaEkle(k.x, k.y, .4f, r, .28f, kal, c); }
            switch (o.Kind)
            {
                case CombatEventKind.AbilityStarted: BeceriBasladi(o.Actor); break;
                case CombatEventKind.AbilityCast: BeceriCikti(o.Actor); break;
                case CombatEventKind.StrikeStarted: if (_sim.Fighters[o.Actor].IsDashing) Halka(o.Actor, 2.4f, .5f, Toprak); if (o.Actor == Ben || Online) Vurus(o.Actor); break;
                case CombatEventKind.ChargeStarted: // daralan halka: ağır saldırı geliyor, halka kapanınca vurur
                    Vector2 y = Yeri(o.Actor); HalkaEkle(y.x, y.y, 3.4f, .5f, (float)dovusAyari.Combat.HeavyCharge, .5f, Altin); Cal(_sesAgir, .6f); break;
                case CombatEventKind.Hit: Halka(o.Target, 2.2f, .5f, Kan); Cal(_sesDarbe, .7f); break;
                case CombatEventKind.Poisoned: Halka(o.Target, 1.6f, .35f, Zehir); break;
                case CombatEventKind.Finisher: Halka(o.Target, 3.6f, 1, Kan); Cal(_sesDarbe, 1); break;
                case CombatEventKind.Blocked: Halka(o.Target, 2, .4f, Toprak); Cal(_sesBlok, .7f); break;
                case CombatEventKind.Deflected: Halka(o.Target, 3, .7f, Color.white); Cal(_sesSavustur, .8f); break;
                case CombatEventKind.Countered: Halka(o.Actor, 4.2f, .9f, Altin); Cal(_sesSavustur, 1); if (Misafir && o.Actor == Ben) SilahVurus(Ben, true); break; // kendi karşılığımın darbesi önceden görülmez
                case CombatEventKind.Burned: Halka(o.Target, 1.6f, .35f, Ates); break;
                case CombatEventKind.Blasted: Patladi(o.Actor); break;
                case CombatEventKind.Marked: if (Misafir) _miknatis.Mark(o.Actor, o.Target); Halka(o.Target, 2.4f, .4f, Mavi); break;
                case CombatEventKind.Pulsed: if (Misafir) _miknatis.Release(o.Actor); Halka(o.Actor, 6, .7f, Mavi); Cal(_sesAgir, .8f); break;
                case CombatEventKind.WeaponSwapped: Cal(_sesTik, .7f); break;
                case CombatEventKind.StrikeRepeated: if (o.Actor == Ben || Online) SilahVurus(o.Actor); break;
                case CombatEventKind.ShotFired: WeaponSettings ates = _sim.Fighters[o.Actor].Weapon; Cal(ates != null && (ates.Type == WeaponType.Gun || ates.Type == WeaponType.Mortar) ? _sesKirik : _sesTik, .7f); break;
                case CombatEventKind.Acted: if (_sim.Fighters[o.Actor].IsActing) Cal(_sesBlok, .7f); break;
                case CombatEventKind.Loaded: if (o.Actor == Ben) Cal(_sesBlok, .4f); break;
                case CombatEventKind.Stole: Calindi(o.Actor, o.Target); break;
                case CombatEventKind.Slept: Halka(o.Actor, 2.6f, .5f, Mor); break;
                case CombatEventKind.Tethered: Halka(o.Actor, 2.4f, .5f, Celik); Cal(_sesBlok, .7f); break;
                case CombatEventKind.Reflected: Halka(o.Actor, 2.6f, .7f, Kan); Halka(o.Target, 2, .5f, Kan); Cal(_sesDarbe, .8f); break;
                case CombatEventKind.Popped: Cal(_sesDarbe, .9f); break;
                case CombatEventKind.Exhausted: Cal(_sesKirik, .8f); break;
            }
        }

        private static readonly Color Kan = new Color(.72f, .16f, .1f);

        /// <summary>İki tarafın canı ve kendi kaynakların görünür; sonuç yazısı yoktur. Senin çubukların HaritaBeceri.cs dosyasında.</summary>
        private void DovusArayuz()
        {
            foreach (Rakip r in _otekiler)
            {
                Fighter f = _sim.Fighters[r.Id]; if (!f.IsAlive || !Gorunur(r.Id)) continue;
                Vector2 p = Ekran(r.GX, r.GY, _v.Yukseklik(r.GX, r.GY) + KarakterBoy * 1.15f); bool dost = Dost(r.Id);
                Cubuk(new Rect(p.x - 34, p.y - 8, 68, 8), (float)(f.Health / _sim.MaxHealth(r.Id)), dost ? Yesil : Kan);
                int zehir = _sim.PoisonStacks(r.Id); if (zehir > 0) Yazi(new Rect(p.x + 38, p.y - 13, 90, 18), ZehirYazisi(zehir), 13, ZehirYazi, TextAnchor.UpperLeft, true);
                if (Online) Yazi(new Rect(p.x - 80, p.y - 28, 160, 18), OyuncuAdi(r.Id), 13, dost ? new Color(.75f, .93f, .7f) : new Color(1, .72f, .62f), TextAnchor.UpperCenter, true);
            }
        }

        private void Cubuk(Rect r, float oran, Color c)
        {
            Kutu(r, Murekkep);
            Kutu(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(oran), r.height - 4), c);
        }

        // ------------------------------------------------------------------ ses (koddan üretilir)
        private AudioSource _kaynak; private AudioClip _sesAgir, _sesBlok, _sesSavustur, _sesDarbe, _sesKirik, _sesTik;
        private void Cal(AudioClip s, float siddet) { if (_kaynak && s) _kaynak.PlayOneShot(s, siddet); }

        private void SesKur()
        {
            var g = new GameObject("DovusSesi") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            _kaynak = g.AddComponent<AudioSource>(); _kaynak.playOnAwake = false; _kaynak.spatialBlend = 0;
            _sesAgir = SesUret("Agir", .35f, 5, .1f, 130, 196);
            _sesBlok = SesUret("Blok", .16f, 14, .5f, 190, 310);
            _sesSavustur = SesUret("Savusturma", .5f, 7, .25f, 1240, 1870, 2930);
            _sesDarbe = SesUret("Darbe", .18f, 16, .9f, 95, 140);
            _sesKirik = SesUret("Kirilma", .45f, 6, .35f, 70, 104);
            _sesTik = SesUret("Tik", .05f, 70, .15f, 420, 640);
            _sesKukre = SesUret("Kukreme", 1.5f, 2.2f, .4f, 58, 61, 87, 116, 123);
        }

        private static AudioClip SesUret(string ad, float sure, float sonme, float hisirti, params float[] hz)
        {
            int hiz = AudioSettings.outputSampleRate; var o = new float[(int)(hiz * sure)]; var r = new System.Random(1);
            for (int i = 0; i < o.Length; i++)
            {
                float t = i / (float)hiz, v = 0;
                foreach (float f in hz) v += Mathf.Sin(2 * Mathf.PI * f * t) / hz.Length;
                v += ((float)r.NextDouble() * 2 - 1) * hisirti * Mathf.Exp(-t * 60);
                o[i] = Mathf.Clamp(v * Mathf.Exp(-t * sonme) * Mathf.Min(1, (o.Length - i) / 200f) * .7f, -1, 1);
            }
            AudioClip s = AudioClip.Create(ad, o.Length, 1, hiz, false); s.SetData(o, 0); return s;
        }

        // ------------------------------------------------------------------ editör denemesi: "dovus <komut>"
        [NonSerialized] public Vector2 DenemeNisan;
        [NonSerialized] public bool DenemeBeyinsiz;
        /// <summary>Deneme: gerçek fare yerine imlecin üstünde durduğu dünya noktası.</summary>
        private Vector3? _denemeFare;
        private readonly List<string> _olaylar = new List<string>();

        private string DovusDene(string[] p)
        {
            float S(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
            double bana = Derece(_x - _rakip.X, _y - _rakip.Y);
            switch (p[1])
            {
                case "nisan": DenemeNisan = new Vector2(S(2), S(3)); break;
                case "vur": SaldiriBas(); break;
                case "agir": _saldiriTus = true; SaldiriBas(); break;
                case "agir-birak": SaldiriBirak(); break;
                case "rakip-agir": Komut(Oteki, CombatAction.AttackHold, bana); break;
                case "blok": BlokBas(); break;
                case "birak": BlokBirak(); break;
                case "kac": DodgeBas(S(2), S(3)); break;
                case "beyin": DenemeSuruyor = true; DenemeBeyinsiz = p[2] == "0"; break;
                case "rakip-vur": Komut(Oteki, CombatAction.Attack, bana); break;
                case "rakip-iptal": Komut(Oteki, CombatAction.Cancel); break;
                case "rakip-blok": Komut(Oteki, CombatAction.BlockDown, bana); break;
                case "rakip-birak": Komut(Oteki, CombatAction.BlockUp); break;
                case "kos": _kosDugme = p[2] == "1"; break;
                case "yenile": _sim.Revive(Ben); _sim.Revive(Oteki); break;
                case "tas": // n. taşın 5 birim batısına koyar
                {
                    int n = (int)S(2); for (int i = 0; i < _v.EngelSayisi; i++) { Vector4 e = _v.Engel(i); if (e.z > .9f && Uz(e.x - 1305, e.y - 1498) < 260 && n-- == 0) { Git(e.x - e.z - 5, e.y + S(3)); GorGuncelle(); return $"tas {e.x:0.0} {e.y:0.0} r {e.z:0.0} ben {_x:0.0} {_y:0.0} yer {(_v.Gecer(e.x + e.z + 2, e.y) ? "acik" : "kapali")}"; } }
                    return "yok";
                }
                case "yer": return $"ben {_x:0.0} {_y:0.0}";
                case "onu": return $"kapali {_v.OnuKapali(_x, _y, _rakip.X, _rakip.Y)}";
                case "fare": DenemeSuruyor = true; _denemeFare = p.Length > 2 ? Dunya(_rakip.X, _rakip.Y, _v.Yukseklik(_rakip.X, _rakip.Y) + S(2)) : (Vector3?)null; break; // rakibin bu kadar üstü
                case "rakip-yer": // karaktere göre metre: doğu, güney
                    YerBul(_x + S(2) * Olcek, _y + S(3) * Olcek, out _rakip.X, out _rakip.Y); _rakip.OncX = _rakip.EvX = _rakip.X; _rakip.OncY = _rakip.EvY = _rakip.Y; break; // evi de orası olur, yerinde durur
            }
            string T(Fighter f) => $"{f.Phase}{(f.IsBlocking ? "+blok" : "")}{(f.IsHidden ? "+gizli" : "")} can {f.Health:0} st {f.Stamina:0} mana {f.Mana:0.0} etki {f.Effects.Count} yuz {f.Facing:0} hamle {f.ActionDirection:0}";
            string s = $"ben[{T(Benim)}] rakip[{T(Rakibim)}] uzaklik {Uz(_x - _rakip.GX, _y - _rakip.GY) / Olcek:0.00} m, konum {_x:0.0} {_y:0.0}, ani {_ad} {_an:0}, savas {Savasta}, olay {string.Join(" ", _olaylar)}";
            _olaylar.Clear(); return s;
        }
    }
}
