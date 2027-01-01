using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Client;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Game.Online.Sim;
using UnityEngine;
using Rastgele = UnityEngine.Random;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Eşyaları (ItemSim) haritaya bağlar: çanta ve yapım sayfası, eldeki silahlar, uçan balta, fener ve olta.
    /// Kural burada yazılmaz; silahların kuralları CombatSim'de, envanterinki ItemSim'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private enum OltaIsi { Yok, Balik, Bant }

        /// <summary>Yapımda önce depo, yetmezse çantadaki odun ve taş harcanır.</summary>
        private sealed class Malzeme : IMaterials
        {
            private readonly HaritaOyun _o; private readonly int _odun, _tas;
            public Malzeme(HaritaOyun o) { _o = o; _odun = o.TurNo("odun"); _tas = o.TurNo("tas"); }
            public int Wood => _o.Elde(Resource.Wood);
            public int Stone => _o.Elde(Resource.Stone);
            public void Spend(int wood, int stone)
            {
                if (_o.Koyum != null) { int o = Mathf.Min(wood, _o.Koyum.Town.Wood), t = Mathf.Min(stone, _o.Koyum.Town.Stone); _o.Koyum.Town.TrySpend(0, o, t); wood -= o; stone -= t; }
                Harca(_odun, wood); Harca(_tas, stone);
            }
            private void Harca(int tur, int n) { int d = Mathf.Min(n, _o._depo[tur]); _o._depo[tur] -= d; _o._canta[tur] -= n - d; }
        }

        private ItemsSettings _esyaAyar; private ItemSim _esya; private RodSim _olta; private ThrownWeapons _ucan; private MagnetMarks _miknatis;
        private bool _cantaAcik, _fener, _kinDolu, _oltaDugme; private int _goz = -1;
        private readonly float[] _izMenzil = new float[OnlineRules.MaxPlayers], _izYari = new float[OnlineRules.MaxPlayers]; // son silah darbesinin izi: menzil (harita birimi) ve yarım açı (radyan)
        private OltaIsi _oltaIs; private Vector2 _oltaUc;

        private Inventory Esyam => _esya.Players[Ben];
        private ItemSettings Elimdeki => Esyam.Hands[Benim.Hand];
        private int TurNo(string id) => Array.FindIndex(_v.Turler, t => t.id == id);
        private bool Alet(ToolKind t) => Esyam.Has(t);
        private bool FenerYanik => _fener && !Olu;

        // ------------------------------------------------------------------ kurulum
        private void EsyaKur()
        {
            var ayar = Resources.Load<ItemTuning>("Harita/EsyaAyarlari");
            if (!ayar) Debug.LogError("Harita: eşya ayar dosyası bulunamadı, başlangıç değerleri kullanılıyor");
            _esyaAyar = ayar ? ayar.Items : new ItemsSettings();
            _yerde = new GroundItems(); _esya = new ItemSim(_esyaAyar); _esya.AddPlayer(new Malzeme(this));
            _olta = new RodSim(_esyaAyar, (uint)Rastgele.Range(1, int.MaxValue));
            _ucan = new ThrownWeapons(_sim, SilahDurur); _miknatis = new MagnetMarks(_sim, YaratikYeri); SilahAlaniKur();
            for (int i = 0; i < _atilmaDegen.Length; i++) _atilmaDegen[i] = new HashSet<int>();
            _cantaAcik = _fener = _kinDolu = _oltaDugme = false; _goz = -1; _oltaIs = OltaIsi.Yok; Array.Clear(_izMenzil, 0, _izMenzil.Length);
        }

        /// <summary>Uçan silahı durduran yer: gövde, kaya, bina ve atanın hayli üstündeki yamaç. Suyun üstünden geçer.</summary>
        private bool SilahDurur(int sahip, double X, double Z) => SilahDurur(sahip, X, Z, true);
        private bool SilahDurur(int sahip, double X, double Z, bool kir)
        {
            float x = (float)X * Olcek, y = -(float)Z * Olcek; Turret taret = sahip < 0 ? _taret.Find(sahip) : null; Vector2 s = taret != null ? Haritada(taret.X, taret.Z) : Yeri(sahip);
            if (_v.Yukseklik(x, y) > _v.Yukseklik(s.x, s.y) + 3.5f || _v.Dolu != null && _v.Dolu(x, y, .3f)) return true;
            if (KampDolu(x, y, .15f)) { if (kir) KutuKir(sahip, (X, Y, r) => Uz(X - x, Y - y) < r + 1); return true; }
            foreach (int e in _v.Engeller(x, y)) { Vector4 q = _v.Engel(e); if (q.w > .5f && Uz(x - q.x, y - q.y) < q.z) return true; }
            return false;
        }

        // ------------------------------------------------------------------ tuşlar
        private void EsyaKomut(ItemAction ne, int goz = 0, int el = 0) => _esya.Submit(new ItemCommand(_esya.Tick, Ben, ne, goz, el));

        private void CantaAcKapa()
        {
            _cantaAcik = !_cantaAcik; _goz = -1; if (!_cantaAcik) return;
            _harita = false; if (_agac) AgacAcKapa(); AracBirak(); SaldiriBirak(); BlokBirak();
        }

        private void SilahDegis()
        {
            if (SayfaAcik) return;
            if (Benim.IsWeaponAway) { Mesaj("Silahın havada, dönmesini bekle", 2); return; }
            Komut(Ben, CombatAction.SwapWeapon);
        }

        private void FenerAcKapa()
        {
            if (!_fener && !Alet(ToolKind.Lantern)) { Mesaj("Fenerin yok, base’inde yapabilirsin (Tab)", 3); return; }
            if (!_fener && Benim.InCover) { Mesaj("Çalının içinde fener yanmaz", 2); return; }
            _fener = !_fener; Cal(_sesTik, .6f);
        }


        // ------------------------------------------------------------------ tik
        private void EsyaAdim()
        {
            _esya.SetState(Ben, Savasta && !_silahPanel, !Online && KoyYakin && Koyum.Main.IsDone); _esya.Step(); // köy odada henüz kapalı
            foreach (ItemEvent o in _esya.Events) EsyaOldu(o);
            if (_fener && (Benim.InCover || !Alet(ToolKind.Lantern))) { _fener = false; Mesaj("Fenerin söndü", 2); }
            bool dolu = _sim.SheathFraction(Ben) >= 1; if (dolu && !_kinDolu) Cal(_sesSavustur, .25f); _kinDolu = dolu;
            OltaAdim();
        }

        private void EsyaOldu(ItemEvent o)
        {
            string neden = o.Result == ItemResult.InFight ? "Savaşta eldekiler değişmez" : o.Result == ItemResult.BagFull ? "Çantan dolu"
                : o.Result == ItemResult.NotAtBase ? "Bunun için bitmiş ana binanın yanında ol" : o.Result == ItemResult.NoResources ? "Odun ya da taş yetmiyor" : "";
            if (o.Result != ItemResult.Done) { if (neden.Length > 0) Mesaj(neden, 3); return; }
            if (o.Action == ItemAction.Craft) { Mesaj(o.Item.Name + " yapıldı, çantanda", 3); Cal(_sesBlok, .5f); }
            if (o.Action != ItemAction.Craft) _goz = -1;
            if (o.Action == ItemAction.Drop || o.Action == ItemAction.DropHand) YereBirak(o.Item);
            if (o.Action == ItemAction.Equip || o.Action == ItemAction.Unequip || o.Action == ItemAction.DropHand) ElleriVer();
        }

        /// <summary>Çantadaki eller dövüş kurallarına geçer; misafirinki oda sahibine de gider.</summary>
        private void ElleriVer()
        {
            WeaponSettings a = Esyam.Hands[0]?.Weapon, b = Esyam.Hands[1]?.Weapon; _sim.SetWeapons(Ben, a, b);
            if (Misafir) KareYaz(InputKind.Hands, _codec.WeaponNumber(a), _codec.WeaponNumber(b));
        }

        private WeaponSettings[] Silahlar() => Array.ConvertAll(Array.FindAll(_esyaAyar.Items, e => e.IsWeapon), e => e.Weapon);

        /// <summary>Dövüş kurallarından sonra: uçan silahlar ilerler, dövüşçülere kural, yaratıklara burası vurur.</summary>
        private void UcanAdim()
        {
            _ucan.Step(); SilahAlaniAdim(); TaretAdim(); CagriAdim();
            foreach (ThrownWeapon t in _ucan.Flying)
            {
                float x = (float)t.X * Olcek, y = -(float)t.Z * Olcek, r = (float)t.Weapon.ThrowRadius * Olcek;
                if (t.Strikes) TaretVur(t.Owner, t.Weapon.ThrowDamage * Guc(t.Owner).MeleeDamage, (X, Y, R) => Uz(X - x, Y - y) < R + r, t.Touch);
                foreach (Yaratik m in _v.Yaratiklar)
                    if (t.Strikes && m.Var && Uz(m.x - x, m.y - y) < m.Govde + r && t.Touch(~m.C.Id)) // ~Id dövüşçü numaralarıyla karışmaz
                    {
                        Vector2 s = Yeri(t.Owner); double hasar = t.Weapon.ThrowDamage * Guc(t.Owner).MeleeDamage; float cek = Mathf.Min((float)t.TakePull(), Uz(s.x - m.x, s.y - m.y) / Olcek - (float)ThrownWeapons.PullGap);
                        if (cek > 0) Vur(m, s.x - m.x, s.y - m.y, ItSure(cek), hasar, t.Owner);
                        else Vur(m, x - (float)t.PreviousX * Olcek, y + (float)t.PreviousZ * Olcek, .25f, hasar, t.Owner);
                    }
            }
            AtilmaAdim();
            foreach ((int kim, int kime, double hasar) in _sim.Reflections)
                if (YaratikBul(kime) is Yaratik m) { Vector2 k = Yeri(kim); HalkaEkle(k.x, k.y, .4f, 2.6f, .28f, .7f, Kan); Vur(m, m.x - k.x, m.y - k.y, .05f, hasar, kim); } // dikenli kalkan
            _miknatis.Step();
            foreach ((int sahip, int hedef) in _miknatis.Fresh) if (!Misafir) Oldu(new CombatEvent(_sim.Tick, CombatEventKind.Marked, sahip, hedef));
            foreach (MagnetPull c in _miknatis.Pulls)
                if (YaratikBul(c.Target) is Yaratik m) Vur(m, (float)c.DirectionX, -(float)c.DirectionZ, ItSure((float)c.Distance), c.Damage * Guc(c.Owner).MeleeDamage, c.Owner);
        }

        /// <summary>Kampın çiti, kapısı, kutusu ya da çadırı burayı kapatıyor mu?</summary>
        private bool KampDolu(float x, float y, float pay) => SavasVar && _savas.IsBlocked(x, y, pay);

        // ---- yeni silahların haritadaki yanı: yaratıklar, kor, işaretlenen ağaç ve binalar
        private readonly HashSet<int>[] _atilmaDegen = new HashSet<int>[OnlineRules.MaxPlayers];

        /// <summary>Yaratığı bu kadar metre iten süre.</summary>
        private float ItSure(float metre) => metre * Olcek / yaratikAyari.Creatures.PushSpeed;
        private Yaratik YaratikBul(int hedef) { foreach (Yaratik m in _v.Yaratiklar) if (~m.C.Id == hedef) return m.Var ? m : null; return null; }
        private (double, double)? YaratikYeri(int hedef) { if (_taret.Find(hedef) is Turret t) return (t.X, t.Z); Yaratik m = YaratikBul(hedef); return m == null ? ((double, double)?)null : (m.x / Olcek, -m.y / Olcek); }

        /// <summary>Silahın darbesi yaratığa değdi: seriye sayılır, mıknatıs işaretler.</summary>
        private void SilahDegdi(int kim, Yaratik m)
        {
            _sim.CountHit(kim); if (_sim.Fighters[kim].Weapon == null) return;
            _sim.Landed(kim, ~m.C.Id); _miknatis.Mark(kim, ~m.C.Id, m.x / Olcek, -m.y / Olcek);
        }

        /// <summary>Atılan silahın sahibi, yolundaki yaratıklara birer kez çarpar.</summary>
        private void AtilmaAdim()
        {
            foreach (Fighter f in _sim.Fighters)
            {
                HashSet<int> degen = _atilmaDegen[f.Id]; if (!f.IsLeaping || f.Weapon == null || f.IsJumping) { degen.Clear(); continue; }
                Vector2 y = Yeri(f.Id), on = Yonu(f.ActionDirection); float r = (float)f.Weapon.LeapRange * Olcek;
                KutuKir(f.Id, (X, Y, R) => Uz(X - y.x, Y - y.y) < r + R && (X - y.x) * on.x + (Y - y.y) * on.y > 0);
                TaretVur(f.Id, _sim.StrikeDamage(f.Id), (X, Y, R) => Uz(X - y.x, Y - y.y) < r + R && (X - y.x) * on.x + (Y - y.y) * on.y > 0, degen.Add);
                foreach (Yaratik m in _v.Yaratiklar)
                {
                    float a = m.x - y.x, b = m.y - y.y; if (!m.Var || Uz(a, b) > r + m.Govde || a * on.x + b * on.y < 0 || !degen.Add(m.C.Id)) continue;
                    Vur(m, on.x, on.y, ItSure((float)f.Weapon.LeapPush), _sim.StrikeDamage(f.Id), f.Id); _sim.CountHit(f.Id);
                }
            }
        }

        /// <summary>Dünyayı işaretleyen silah: vurulan dilimdeki en yakın ağaç, kaya ya da bina.</summary>
        private void DunyaIsaretle(int kim, float menzil)
        {
            if (Misafir) return; Vector2 y = Yeri(kim), on = Yonu(_sim.Fighters[kim].ActionDirection); float en = float.MaxValue; int no = 0; Vector2 yer = default;
            for (float u = 0; u <= menzil; u += 1.5f)
            {
                float x = y.x + on.x * u, z = y.y + on.y * u;
                foreach (int e in _v.Engeller(x, z))
                {
                    Vector4 q = _v.Engel(e); float a = q.x - y.x, b = q.y - y.y, d = Uz(a, b);
                    if (q.w > .5f && d - q.z < menzil && d < en && (a * on.x + b * on.y) > d * .6f) { en = d; no = e; yer = new Vector2(q.x, q.y); }
                }
                if (u < en && _v.Dolu != null && _v.Dolu(x, z, .3f)) { en = u; no = 1000000 + Mathf.FloorToInt(x / 3) * 2048 + Mathf.FloorToInt(z / 3); yer = new Vector2(x, z); break; }
            }
            if (en < float.MaxValue) { _miknatis.Mark(kim, int.MinValue + no, yer.x / Olcek, -yer.y / Olcek, true); HalkaEkle(yer.x, yer.y, .4f, 2.4f, .3f, .4f, Mavi); }
        }

        /// <summary>Kızgın çekiç patladı; bırakıyorsa yere kor serilir.</summary>
        private void Patladi(int kim)
        {
            WeaponSettings w = _sim.Fighters[kim].Weapon; if (w == null) return; Vector2 y = Yeri(kim); float r = (float)w.BlastRadius * Olcek;
            if (w.JumpsToThrown) { HalkaEkle(y.x, y.y, .5f, r * 1.05f, .35f, 1.2f, Toprak); HalkaEkle(y.x, y.y, .4f, r * .7f, .35f, .8f, Celik, .06f); if (Gorur(y.x, y.y)) FilmOynat(Film.Duman, y.x, y.y, r, .5f, Ak); Cal(_sesKirik, .9f); return; } // kalkanla iniş
            HalkaEkle(y.x, y.y, .5f, r * 1.05f, .35f, 1.2f, Ates); HalkaEkle(y.x, y.y, .4f, r * .7f, .35f, .8f, Altin, .06f); Cal(_sesKirik, .9f); _silahAlani.Ignite(y.x / Olcek, -y.y / Olcek, w.BlastRadius);
            if (w.EmberTime > 0) _bulut.Add(new Bulut { Sahip = kim, X = y.x, Y = y.y, Yaricap = r, Sure = (float)w.EmberTime, Kor = w.EmberDamage, Sonraki = (float)dovusAyari.Combat.PoisonInterval });
        }

        private void KorYak(Bulut b)
        {
            if (b.T < b.Sonraki) return; b.Sonraki += (float)dovusAyari.Combat.PoisonInterval; _silahAlani.Ignite(b.X / Olcek, -b.Y / Olcek, b.Yaricap / Olcek);
            Patlat(b.X, b.Y, b.Yaricap, .02f, b.Kor * Guc(b.Sahip).MeleeDamage, b.Sahip, DamageType.Poison);
            foreach (Fighter f in _sim.Fighters)
            {
                Vector2 k = Yeri(f.Id);
                if (_sim.CanHarm(b.Sahip, f.Id) && _sim.CanBeHit(f.Id) && Uz(k.x - b.X, k.y - b.Y) < b.Yaricap) _sim.Report(new RangedHit(RangedKind.Ember, b.Sahip, f.Id, b.X / Olcek, -b.Y / Olcek, b.Kor));
            }
        }

        private void KorCiz(IzAgi E, Bulut b, float g, Vector3 sag, Vector3 ust)
        {
            YerDaire(E, b.X, b.Y, 0, b.Yaricap, Alfa(Ates, .22f * g)); YerDaire(E, b.X, b.Y, b.Yaricap - .16f, b.Yaricap, Alfa(Turuncu, .7f * g));
            for (int i = 0; i < 14; i++)
            {
                float q = i * 2.4f, r = Mathf.Sqrt((i + .5f) / 14f) * b.Yaricap * .9f, x = b.X + Mathf.Cos(q) * r, y = b.Y + Mathf.Sin(q) * r, f = Mathf.Repeat(b.T * 1.4f + i * .37f, 1);
                Vector3 o = Dunya(x, y, _v.Yukseklik(x, y) + .2f + f * 1.3f); E.Daire(o, sag, ust, .34f * (1 - f * .6f), Alfa(Color.Lerp(Altin, Ates, f), (1 - f) * .75f * g));
            }
        }

        /// <summary>Eldeki silahla vurulan an; karakterin kendi saldırısı yerine geçer.</summary>
        /// <param name="karsilik">Misafire oda sahibinden haber gelen karşılık: kından çıktığı bellidir, darbe bitmiş olabilir.</param>
        private void SilahVurus(int kim, bool karsilik = false)
        {
            Fighter f = _sim.Fighters[kim]; if (f.Weapon == null) return;
            if (kim == Ben) YonVer(f.ActionDirection); _izMenzil[kim] = 0;
            if (f.IsThrowing || f.IsLeaping) { Cal(_sesAgir, .7f); return; }
            if (f.IsPulsing || f.IsActing) return; // çeker ya da diker, savurmaz
            if (f.IsShooting) { Cal(_sesTik, .5f); return; } // mermi WeaponField'da
            if (f.IsConing) { Cal(_sesKirik, .9f); Vector2 a = Yeri(kim), o = Yonu(f.ActionDirection); FilmOynat(Film.Duman, a.x + o.x * 3, a.y + o.y * 3, 2.4f, .4f, Ak); }
            bool kin = karsilik || f.IsDrawing;
            _izMenzil[kim] = (float)(karsilik ? f.Weapon.DrawRange : _sim.StrikeRange(kim)) * Olcek; _izYari[kim] = (float)(karsilik ? f.Weapon.DrawArc : _sim.StrikeArc(kim)) * .5f * Mathf.Deg2Rad;
            Savur(kim, _izMenzil[kim], Mathf.Cos(_izYari[kim]), kin ? .35f : .2f, _sim.StrikeDamage(kim));
            if (kin) Cal(_sesSavustur, .5f);
            if (f.Weapon.MarksWorld && !f.IsWeaponAway) DunyaIsaretle(kim, _izMenzil[kim]);
        }

        // ------------------------------------------------------------------ olta
        private OltaIsi OltaNe(out Vector2 uc, out Cell bant)
        {
            uc = default; bant = default; if (Olu || !Alet(ToolKind.Rod)) return OltaIsi.Yok;
            Vector2 b = KoyBen;
            if (Koyum != null && KoyUzak(b.x, b.y) < 60)
            {
                float en = _esyaAyar.StealReach * Olcek; bool var_ = false;
                foreach (TownBuilding t in Koyum.Town.Buildings)
                {
                    if (t.Kind != BuildingKind.Belt || t.Item == null) continue;
                    GridPoint p = Koyum.Grid.ToMap(t.Cell); float d = Uz((float)p.X - b.x, (float)p.Y - b.y); if (d >= en) continue;
                    en = d; uc = new Vector2((float)p.X, (float)p.Y); bant = t.Cell; var_ = true;
                }
                if (var_) return OltaIsi.Bant;
            }
            for (float r = 1.5f; r <= _esyaAyar.FishReach * Olcek; r += 1.5f)
                for (int i = 0; i < 16; i++)
                {
                    float q = i * Mathf.PI / 8, x = b.x + Mathf.Cos(q) * r, y = b.y + Mathf.Sin(q) * r;
                    if (_v.Su(x, y)) { uc = new Vector2(b.x + Mathf.Cos(q) * (r + 1), b.y + Mathf.Sin(q) * (r + 1)); return OltaIsi.Balik; }
                }
            return OltaIsi.Yok;
        }

        private void OltaBasla(bool dugme) { if (!DovusMesgul) { _oltaIs = OltaNe(out _oltaUc, out _); _oltaDugme = dugme; } }
        private void OltaBirak() { _oltaIs = OltaIsi.Yok; _oltaDugme = false; _olta.Stop(Ben); }

        private void OltaAdim()
        {
            if (_oltaIs == OltaIsi.Yok) return;
            if (!_fTus && !_oltaDugme || _tikL > .15f || SayfaAcik || Olu || !_sim.CanWork(Ben)) { OltaBirak(); return; }
            YonVer(Derece(_oltaUc.x - _x, _oltaUc.y - _y));
            if (!_olta.Work(Ben, _oltaIs == OltaIsi.Bant)) return;
            OltaIsi simdi = OltaNe(out Vector2 uc, out Cell bant); // bant bu arada ilerledi
            if (simdi != _oltaIs) { if (_oltaIs == OltaIsi.Bant) Mesaj("Bantta alacak bir şey kalmadı", 2); OltaBirak(); return; }
            _oltaUc = uc;
            Resource alinan = default; if (simdi == OltaIsi.Bant && !Koyum.Town.TryTake(bant, out alinan)) return;
            int tur = TurNo(simdi == OltaIsi.Bant ? KaynakId(alinan) : "balik"); _canta[tur]++;
            Mesaj("+1 " + _v.Turler[tur].ad, 2); Cal(_sesTik, .8f);
        }

        // ------------------------------------------------------------------ görünüş
        private static readonly Color Agacsi = new Color(.5f, .33f, .19f);

        private void EsyaEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            Color L(Color c, float a = 1) => new Color(c.r * isik, c.g * isik, c.b * isik, a);
            YerdekiCiz(E, sag, ust, isik); float dolu = (float)_sim.SheathFraction(Ben);
            if (dolu >= 1 && !Olu && !_gizli) YerSerit(E, _x, _y, 1.35f, 1.55f, 0, Mathf.PI * 2, Alfa(Altin, .5f + .2f * Mathf.Sin(_t * 5)), 40); // kın dolu

            float kare = (float)_dunyaSaati.Blend;
            void Zincir(float x0, float y0, float x1, float y1, float yuk, Color c)
            {
                float d = Uz(x1 - x0, y1 - y0); int n = Mathf.Clamp(Mathf.CeilToInt(d / .7f), 1, 40);
                for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0, x1, i / (float)n), y = Mathf.Lerp(y0, y1, i / (float)n); Vector3 o = Dunya(x, y, _v.Yukseklik(x, y) + yuk); E.Daire(o, sag, ust, .24f, L(Koyu)); E.Daire(o, sag, ust, .15f, c); }
            }
            void Capa(Vector3 o, Vector3 u, Vector3 s, WeaponSettings w_)
            {
                if (EsyaCiz(SilahId(w_), o, u, 2, isik)) return;
                void Kol(Vector3 a, Vector3 b, Vector3 y, float w, Color c) => E.Dortgen(a - y * w, b - y * w, b + y * w, a + y * w, c);
                foreach (bool dis in new[] { true, false })
                {
                    Color c = L(dis ? Koyu : Celik); float w = dis ? .2f : .11f;
                    Kol(o - u * 1.2f, o + u * 1.2f, s, w, c); Kol(o - u * .75f - s * .6f, o - u * .75f + s * .6f, u, w, c);
                    foreach (int y in new[] { -1, 1 }) Kol(o + u * 1.2f, o + u * .55f + s * y * 1.05f, (u + s * y * .5f).normalized, w, c);
                }
            }
            foreach (Fighter f in _sim.Fighters)
            {
                if (!f.IsPresent || !f.IsAlive || f.Weapon == null || !Gorunur(f.Id)) continue;
                Vector2 b = Cizilen(f.Id), on = Yonu(f.ActionDirection); double isi = f.IsWeaponAway || !f.Weapon.Heats ? 0 : f.Heat / (double)f.Weapon.HeatMax;
                if (isi > 0) YerSerit(E, b.x, b.y, 1.35f, 1.6f, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * Mathf.Min(1, (float)isi), Alfa(isi >= 1 ? Ates : Turuncu, isi >= 1 ? .7f + .25f * Mathf.Sin(_t * 9) : .55f), 40); // herkes görür: patlamak üzere
                float yol = (float)f.Weapon.LeapDistance * Olcek; if (_sim.TryLeapTarget(f.Id, out double hx, out double hz)) { Vector2 v = Haritada(hx, hz) - b; yol = Mathf.Min(yol, v.magnitude); on = v.normalized; } // noktalar hedefi gösterir
                if (_sim.WillLeap(f.Id)) for (float u = 2; u <= yol; u += 1.1f) YerDaire(E, b.x + on.x * u, b.y + on.y * u, 0, .22f, Alfa(Celik, .6f));
                if (!f.IsLeaping || f.Weapon.LeapsToStuck || f.IsJumping) continue; // çapa çizimi yalnız çapanındır
                float kalan = (float)f.Weapon.LeapDistance * Olcek * Mathf.Clamp01((f.PhaseEnd - _sim.Tick) / (float)Mathf.Max(1, f.PhaseEnd - f.PhaseStart)) + 1.5f, X = b.x + on.x * kalan, Y = b.y + on.y * kalan;
                Zincir(b.x, b.y, X, Y, 1.6f, L(Celik)); Capa(Dunya(X, Y, _v.Yukseklik(X, Y) + 1.2f), -ust, sag, f.Weapon);
            }
            foreach (MagnetMark m in _miknatis.Marks)
            {
                if (m.Owner != Ben && m.Target != Ben && !Gorunur(m.Owner)) continue;
                Vector2 p = m.Target >= 0 ? Cizilen(m.Target) : new Vector2((float)m.X * Olcek, -(float)m.Z * Olcek); Yaratik y = m.IsFixed || m.Target >= 0 ? null : YaratikBul(m.Target); if (y != null) p = new Vector2(y.gx, y.gy);
                if (!Gorur(p.x, p.y)) continue; float son = Mathf.Clamp01((m.EndTick - _sim.Tick) / 60f);
                for (int i = 0; i < 3; i++) { float q = _t * 3 + i * 2.094f; YerSerit(E, p.x, p.y, 1.5f, 1.8f, q, q + 1.3f, Alfa(m.IsFixed ? Celik : Mavi, .4f + .45f * son), 10); }
                foreach (MagnetMark o in _miknatis.Marks)
                    if (o != m && o.Owner == m.Owner && m.Target < o.Target) for (float k = 0; k <= 1; k += .08f) { float x = Mathf.Lerp((float)m.X, (float)o.X, k) * Olcek, z = -Mathf.Lerp((float)m.Z, (float)o.Z, k) * Olcek; E.Daire(Dunya(x, z, _v.Yukseklik(x, z) + 1.5f), sag, ust, .13f, Alfa(Mavi, .55f)); }
            }
            foreach (ThrownWeapon t in _ucan.Flying)
            {
                float x = Mathf.Lerp((float)t.PreviousX, (float)t.X, kare) * Olcek, y = -Mathf.Lerp((float)t.PreviousZ, (float)t.Z, kare) * Olcek, a = _t * 16;
                if (!Gorur(x, y)) continue;
                Vector3 o = Dunya(x, y, _v.Yukseklik(x, y) + 2.2f), u = ust * Mathf.Cos(a) + sag * Mathf.Sin(a), s = sag * Mathf.Cos(a) - ust * Mathf.Sin(a);
                void Cubuk3(float w, float h0, float h1, Color c) => E.Dortgen(o + u * h0 - s * w, o + u * h1 - s * w, o + u * h1 + s * w, o + u * h0 + s * w, c);
                if (t.Weapon.JumpsToThrown)
                {
                    bool gelen = _sim.Fighters[t.Owner].IsJumping; float R = (float)t.Weapon.BlastRadius * Olcek; Color c = t.Owner == Ben || Dost(t.Owner) ? Altin : Kan;
                    if (!t.IsReturning) { YerDaire(E, x, y, R - .2f, R, Alfa(c, gelen ? .95f : .5f)); YerDaire(E, x, y, 0, R, Alfa(c, gelen ? .25f : .07f)); } // ineceği yer, herkes görür
                    o = Dunya(x, y, _v.Yukseklik(x, y) + (t.IsResting || gelen ? 1.1f : 2.2f)); E.Daire(o, sag, ust, 1.05f, L(Koyu)); E.Daire(o, sag, ust, .92f, L(Agacsi)); E.Daire(o, sag, ust, .34f, L(Celik)); YerDaire(E, x, y, 0, .8f, new Color(0, 0, 0, .22f)); continue;
                }
                if (t.Weapon.ThrowPull > 0) { Vector2 el_ = Cizilen(t.Owner); Zincir(el_.x, el_.y, x, y, 2, L(Celik)); }
                if (t.Weapon.ThrowCatches) { Capa(o, u, s, t.Weapon); YerDaire(E, x, y, 0, .8f, new Color(0, 0, 0, .22f)); continue; }
                E.Daire(o, sag, ust, 1.7f, new Color(1, .95f, .8f, .1f));
                if (EsyaCiz(SilahId(t.Weapon), o, u, 1.75f, isik)) { YerDaire(E, x, y, 0, .8f, new Color(0, 0, 0, .22f)); continue; }
                Cubuk3(.19f, -1.35f, 1.4f, L(Koyu)); Cubuk3(.11f, -1.28f, 1.33f, L(Agacsi));
                foreach (int y_ in new[] { -1, 1 }) // iki ağız
                {
                    E.Dortgen(o + u * 1.25f, o + u * 1.65f + s * y_ * 1.05f, o + u * .3f + s * y_ * 1.05f, o + u * .7f, L(Koyu));
                    E.Dortgen(o + u * 1.15f, o + u * 1.48f + s * y_ * .92f, o + u * .47f + s * y_ * .92f, o + u * .8f, L(Celik));
                }
                YerDaire(E, x, y, 0, .8f, new Color(0, 0, 0, .22f));
            }
            if (_oltaIs == OltaIsi.Yok) return;
            Vector3 el = Dunya(_x + _dx * 1.2f, _y + _dy * 1.2f, _h + 3.6f), uc = Dunya(_oltaUc.x, _oltaUc.y, _v.Yukseklik(_oltaUc.x, _oltaUc.y) + .35f + .08f * Mathf.Sin(_t * 3)), yan = sag * .035f;
            E.Dortgen(el - yan, uc - yan, uc + yan, el + yan, L(Kagit, .8f)); E.Daire(uc, sag, ust, .24f, L(Kan)); // misina ve şamandıra
        }

        // ------------------------------------------------------------------ ekran
        /// <summary>Sol altta iki el: seçili olan parlak, kın çubuğu silahın altında.</summary>
        private void EsyaArayuz()
        {
            const float en = 156, boy = 44; float y = _yuk - (_panel ? 238 : 60) - boy, x = 12; Fighter f = Benim;
            for (int i = 0; i < Inventory.HandCount; i++)
            {
                var r = new Rect(x, y - (1 - i) * (boy + 5), en, boy); bool secili = f.Hand == i; ItemSettings e = Esyam.Hands[i];
                Kutu(r, new Color(.08f, .067f, .055f, secili ? .9f : .6f)); Cerceve(r, secili ? Altin : Alfa(Kagit, .4f), secili ? 2 : 1); _alan.Add(r);
                string alt = secili && f.IsWeaponAway ? f.Weapon != null && f.Weapon.JumpsToThrown ? "sol tık: kalkana zıpla" : f.IsPlanted || f.Weapon != null && f.Weapon.Act == WeaponAct.PlantBanner ? "dikili, yumruklar" : "havada, yumruklar" : f.IsSwapping ? secili ? "bırakılıyor" : "ele alınıyor" : e == null ? "karakterin kendi saldırısı" : "";
                EsyaSimge(new Rect(r.xMax - 40, r.y + 4, 36, 36), e, secili ? 1 : .6f);
                Yazi(new Rect(r.x + 8, r.y + 4, en - 14, 18), e == null ? "Boş el" : e.Name, 14, secili ? Altin : Kagit, TextAnchor.UpperLeft, secili);
                if (alt.Length > 0) Yazi(new Rect(r.x + 8, r.y + 23, en - 14, 16), alt, 11, Kagit);
                double kin = secili ? Math.Max(Math.Max(_sim.SheathFraction(Ben), _sim.HeatFraction(Ben)), Math.Max(Math.Max(_sim.LeapFraction(Ben), _sim.ComboFraction(Ben)), Math.Max(_sim.TensionFraction(Ben), Math.Max(_sim.LoadFraction(Ben), Math.Max(_sim.ActFraction(Ben), _sim.ChargeFraction(Ben)))))) : -1; // kın, ısı, bekleme, seri, germe ya da kurma
                string not = secili && alt.Length == 0 ? SilahNotu(f) : ""; if (not.Length > 0) Yazi(new Rect(r.xMax + 8, r.y + 12, 130, 18), not, 13, Altin);
                if (kin >= 0 && alt.Length == 0) Cubuk(new Rect(r.x + 8, r.y + 27, en - 54, 9), (float)kin, kin >= 1 ? _sim.HeatFraction(Ben) >= 1 ? Ates : Altin : Celik);
            }
            Yazi(new Rect(x, y - boy - 24, 260, 16), "X değiştir   Tab çanta" + (Alet(ToolKind.Lantern) ? "   L fener" + (_fener ? " (yanıyor)" : "") : ""), 12, Kagit);
            if (_oltaIs != OltaIsi.Yok) { Vector2 p = Ekran(_x, _y, _h + 6); Yazi(new Rect(p.x - 100, p.y - 20, 200, 20), _oltaIs == OltaIsi.Balik ? "Balık bekleniyor" : "Banttan çekiliyor", 14, Kagit, TextAnchor.UpperCenter); }
        }

        private void CantaEkrani()
        {
            Kutu(new Rect(0, 0, _gen, _yuk), new Color(.03f, .035f, .04f, .72f));
            const float W = 900, H = 560; var r = new Rect((_gen - W) / 2, (_yuk - H) / 2, W, H); _alan.Add(new Rect(0, 0, _gen, _yuk));
            Kutu(r, new Color(.09f, .075f, .06f, .97f)); Cerceve(r, Kagit);
            float x = r.x + 20, y = r.y + 14; ItemSettings bak = null; Vector2 fare = Event.current.mousePosition; bool savas = Savasta;
            Yazi(new Rect(x, y, 300, 28), "Çanta", 24, Altin, TextAnchor.UpperLeft, true); if (Dugme(new Rect(r.xMax - 130, y, 112, 30), "Kapat (Tab)")) { CantaAcKapa(); return; }
            y += 40;
            for (int i = 0; i < Inventory.HandCount; i++)
            {
                var k = new Rect(x + i * 212, y, 204, 78); ItemSettings e = Esyam.Hands[i]; if (k.Contains(fare) && e != null) bak = e;
                Kutu(k, new Color(.2f, .17f, .13f)); Cerceve(k, Benim.Hand == i ? Altin : Kagit, Benim.Hand == i ? 2 : 1);
                float sol = EsyaSimge(new Rect(k.x + 3, k.y + 3, 48, 48), e) ? 54 : 8; Yazi(new Rect(k.x + sol, k.y + 5, 190, 16), i + 1 + ". el" + (Benim.Hand == i ? ", seçili" : ""), 12, Kagit); Yazi(new Rect(k.x + sol, k.y + 26, 200 - sol, 22), e == null ? "boş" : e.Name, e == null ? 16 : 14, e == null ? Kagit : Altin, TextAnchor.UpperLeft, true);
                if (e != null && Dugme(new Rect(k.x + 54, k.y + 52, 68, 21), "çantaya", false, 12)) EsyaKomut(ItemAction.Unequip, 0, i);
                if (e != null && Dugme(new Rect(k.x + 126, k.y + 52, 72, 21), "yere bırak", false, 12)) EsyaKomut(ItemAction.DropHand, 0, i);
            }
            y += 88; const float g = 66, ara = 5; const int sutun = 6;
            for (int i = 0; i < _esyaAyar.BagSize; i++)
            {
                var k = new Rect(x + i % sutun * (g + ara), y + i / sutun * (g + ara), g, g); ItemSettings e = i < Esyam.Bag.Count ? Esyam.Bag[i] : null;
                Kutu(k, e == null ? new Color(.13f, .11f, .09f) : new Color(.25f, .21f, .16f)); Cerceve(k, _goz == i ? Turuncu : Alfa(Kagit, .35f), _goz == i ? 2 : 1); if (e == null) continue;
                if (k.Contains(fare)) bak = e;
                if (!EsyaSimge(new Rect(k.x + 3, k.y + 3, g - 6, g - 6), e)) { string[] s = e.Name.Split(' '); for (int j = 0; j < s.Length; j++) Yazi(new Rect(k.x, k.y + 33 - s.Length * 9 + j * 18, g, 18), s[j], 13, Kagit, TextAnchor.MiddleCenter, true); }
                if (GUI.Button(k, GUIContent.none, GUIStyle.none)) { _goz = i; Cal(_sesTik, .5f); }
            }
            float alt = y + Mathf.CeilToInt(_esyaAyar.BagSize / (float)sutun) * (g + ara) + 6;
            if (_goz >= Esyam.Bag.Count) _goz = -1;
            if (_goz >= 0)
            {
                ItemSettings e = Esyam.Bag[_goz]; bak ??= e; float bx = x; int goz = _goz;
                if (e.IsWeapon) for (int i = 0; i < 2; i++) { if (Dugme(new Rect(bx, alt, 116, 32), i + 1 + ". ele al")) EsyaKomut(ItemAction.Equip, goz, i); bx += 124; }
                else { Yazi(new Rect(bx, alt + 7, 240, 20), "Çantadayken iş görür", 14, Kagit); bx += 248; }
                if (Dugme(new Rect(bx, alt, 110, 32), "Yere bırak")) EsyaKomut(ItemAction.Drop, goz);
            }
            else Yazi(new Rect(x, alt + 7, 420, 20), savas ? "Savaştasın: eldekiler değişmez" : "Ele almak ya da yere bırakmak için bir eşyaya tıkla", 14, savas ? AgYetmez : Kagit);
            Yazi(new Rect(x, r.yMax - 28, 430, 20), "Kaynak: " + Liste(_canta), 13, Kagit);

            // base'de yapım
            float X = r.x + 474, Y = r.y + 54, en = W - 494; IMaterials m = new Malzeme(this);
            Yazi(new Rect(X, Y, en, 22), "Base’de yap", 18, Altin, TextAnchor.UpperLeft, true); Yazi(new Rect(X + 130, Y + 3, en - 130, 20), "Odun " + m.Wood + ", taş " + m.Stone + " (depo + çanta)", 13, Kagit); Y += 30;
            for (int i = 0; i < _esyaAyar.Items.Length; i++)
            {
                ItemSettings e = _esyaAyar.Items[i]; if (!e.CanBeCrafted) continue; ItemResult s = _esya.CanCraft(Ben, i); var k = new Rect(X, Y, en, 42); if (k.Contains(fare)) bak = e;
                Kutu(k, new Color(.16f, .135f, .105f)); float ic = EsyaSimge(new Rect(X + 3, Y + 2, 38, 38), e) ? 46 : 10; Yazi(new Rect(X + ic, Y + 3, 200, 20), e.Name, 15, Kagit, TextAnchor.UpperLeft, true);
                Yazi(new Rect(X + ic, Y + 22, 190, 16), e.Wood + " odun" + (e.Stone > 0 ? ", " + e.Stone + " taş" : ""), 12, s == ItemResult.NoResources ? AgYetmez : Kagit);
                if (s == ItemResult.Done) { if (Dugme(new Rect(k.xMax - 86, Y + 6, 78, 30), "Yap")) EsyaKomut(ItemAction.Craft, i); }
                else Yazi(new Rect(k.xMax - 158, Y, 150, 42), s == ItemResult.NotAtBase ? "ana binanda" : s == ItemResult.BagFull ? "çanta dolu" : "yetmiyor", 13, Alfa(Kagit, .7f), TextAnchor.MiddleRight);
                Y += 46;
            }
            if (bak != null) { float ic = EsyaSimge(new Rect(X, Y + 6, 76, 76), bak) ? 84 : 0; Yazi(new Rect(X + ic, Y + 6, en - ic, 22), bak.Name, 17, Altin, TextAnchor.UpperLeft, true); Paragraf(X + ic, Y + 30, en - ic, EsyaSayi(bak) + bak.Description, 14, Kagit); }
            if (Dugme(new Rect(X, r.yMax - 42, 230, 28), "Deneme: her eşyadan ver", false, 13)) HepsiniVer();
        }

        private static string EsyaSayi(ItemSettings e)
        {
            if (!e.IsWeapon) return ""; WeaponSettings w = e.Weapon;
            bool atar = w.Shot != ShotKind.None; string mermi = !atar ? "" : (w.ShotDamage > 0 ? Say(w.ShotDamage) + (w.ShotCount > 1 ? " x " + w.ShotCount : w.BurstCount > 1 ? " x " + w.BurstCount : "") + " hasar, " : "") + Say(w.ShotRange) + " m";
            if (atar && !w.HeavyShoots && w.MeleeWithin <= 0) return "Atış " + mermi + ", hazırlık " + Say(w.Windup) + " sn" + (w.LoadTime > 0 ? ", dolma " + Say(w.LoadTime) + " sn" : "") + ".\n";
            return "Hasar " + Say(w.Damage) + (w.NoHeavy || atar ? "" : ", ağır " + Say(w.HeavyDamage)) + (atar ? ", atınca " + mermi : "") + ", menzil " + Say(w.Range) + " m, hazırlık " + Say(w.Windup) + " sn"
                + (w.HasSheath ? ". Kından " + Say(w.DrawDamage) + " hasar, " + Say(w.DrawRange) + " m" : "") + (w.JumpsToThrown ? ". Zıplayınca " + Say(w.BlastDamage) + " hasar, " + Say(w.BlastRadius) + " m" : w.IsThrown ? ". Fırlatınca " + Say(w.ThrowDamage) + " hasar, " + Say(w.ThrowDistance) + " m" : "") 
                + (w.HasCombo ? ". " + w.ComboHits + ". isabet " + Say(w.ComboDamage) + " hasar" : "") + (w.Heats ? ". Patlama " + Say(w.BlastDamage) + " hasar, " + Say(w.BlastRadius) + " m" : "")
                + (w.Leaps ? ". Atılma " + Say(w.LeapDamage) + " hasar, " + Say(w.LeapDistance) + " m" : "") + (w.Marks ? ". Çarpışma " + Say(w.PulseDamage) + " hasar, işaret " + Say(w.MarkTime) + " sn" : "") + ".\n";
        }

        private void HepsiniVer() { foreach (ItemSettings e in _esyaAyar.Items) if (!_esya.Give(Ben, e)) { Mesaj("Çantan dolu", 2); break; } }

        // ------------------------------------------------------------------ editör denemesi: "esya hepsi|al <göz> <el>|cikar <el>|yap <no>|degis|fener|canta|kaynak <n>|olta|bak"
        private string EsyaDene(string[] p)
        {
            int S(int i) => int.Parse(p[i]);
            switch (p.Length > 1 ? p[1] : "")
            {
                case "hepsi": HepsiniVer(); break;
                case "panel": _silahPanel = !_silahPanel; break;
                case "ver": EleVer(p[2] == "bos" ? null : Array.Find(_esyaAyar.Items, e => e.Id == p[2])); break;
                case "al": EsyaKomut(ItemAction.Equip, S(2), S(3)); break;
                case "cikar": EsyaKomut(ItemAction.Unequip, 0, S(2)); break;
                case "birak": EsyaKomut(ItemAction.DropHand, 0, S(2)); break;
                case "topla": YerdenAl(); break;
                case "don": Bak(S(2), S(3)); break; // ekranda yön: 1 0 sağ, 0 -1 ön, 0 1 arka
                case "yap": EsyaKomut(ItemAction.Craft, S(2)); break;
                case "degis": SilahDegis(); break;
                case "fener": FenerAcKapa(); break;

                case "canta": CantaAcKapa(); break;
                case "kaynak": _canta[TurNo("odun")] += S(2); _canta[TurNo("tas")] += S(2); break;
                case "olta": OltaBasla(true); break;
                case "su": // en yakın suyun kıyısına gider
                    for (float r = 5; r < 900; r += 3) for (int i = 0; i < 48; i++) { float q = i * Mathf.PI / 24, x = _x + Mathf.Cos(q) * r, y = _y + Mathf.Sin(q) * r; if (x > 10 && y > 10 && x < N - 10 && y < N - 10 && _v.Su(x, y)) { Git(x, y); r = 999; break; } }
                    break;
            }
            string can = ""; foreach (ItemSettings e in Esyam.Bag) can += e.Id + " ";
            string uc = ""; foreach (ThrownWeapon t in _ucan.Flying) uc += $"({t.X * Olcek - _x:0.0} {-t.Z * Olcek - _y:0.0}{(t.IsReturning ? " dönüyor" : "")})";
            string oteki = ""; foreach (Rakip r in _otekiler) { Fighter f = _sim.Fighters[r.Id]; if (f.IsPresent) oteki += $"{r.Id}:{(f.Weapon == null ? "-" : Array.Find(_esyaAyar.Items, e => e.Weapon == f.Weapon)?.Id)}{(f.IsWeaponAway ? "(havada)" : "")} can {f.Health:0.0}{(r.Fenerli ? " fenerli" : "")} "; }
            string yar = ""; foreach (Yaratik m in _v.Yaratiklar) if (m.Var && m.C.MaxHealth > 0 && Uz(m.x - _x, m.y - _y) < 40) yar += $"({m.C.Id} {m.x - _x:0.0} {m.y - _y:0.0} can {m.C.Health:0})";
            string isr = ""; foreach (MagnetMark m in _miknatis.Marks) isr += $"{m.Owner}>{m.Target}{(m.IsFixed ? "s" : "")} ";
            return $"ısı {Benim.Heat} seri {Benim.ComboCount} atılma {_sim.LeapFraction(Ben):0.00} işaret [{isr.Trim()}] yaratık {yar} kor {_bulut.FindAll(b => b.Kor > 0).Count} can {Benim.Health:0.0} ötekiler [{oteki.Trim()}] eller {Esyam.Hands[0]?.Id ?? "-"} | {Esyam.Hands[1]?.Id ?? "-"} seçili {Benim.Hand} değişiyor {Benim.IsSwapping} kın {_sim.SheathFraction(Ben):0.00} uçan {uc} çanta [{can.Trim()}] yerde {_yerde.Items.Count} fener {_fener} olta {_oltaIs}/{OltaNe(out _, out _)} base {Esyam.AtBase} kaynak {Liste(_canta)} depo {Liste(_depo)} evre {Benim.Phase} konum {_x:0.0} {_y:0.0} mesaj {_mesaj}";
        }
    }
}
