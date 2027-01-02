using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Ustanın taretlerinin ve davulcunun vuruşlarının haritadaki yanı: taretlere gelen hasarı iletir, olanı gösterir ve çizer.
    /// Kural burada yazılmaz: taretler TurretField'da, davul CombatSim'dedir. Resimler AtlasTaret'tedir (Tools/Harita/taret_ciz.mjs).
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Bir taretin son gösterilen hâli. Olan biten hâlin değişmesinden anlaşılır; misafirde de böyle çalışır.</summary>
        private sealed class TaretIz { public int No, Atis, Kizgin; public double Can; public Vector2 Onceki, Yer; }
        private sealed class TaretOku { public Vector2 Nereden, Nereye; public float T, Sure; public bool Kizgin; }
        private sealed class BuyukDavul { public float X, Y, T, Vurdu = -1; }

        private const float TaretBoy = 3.9f, DavulBoy = 5.6f;
        private TurretField _taret; private readonly TaretIz[] _taretIz = new TaretIz[TurretField.MaxCount]; private readonly List<TaretOku> _taretOku = new List<TaretOku>();
        private readonly CreatureTarget[] _yarTum = new CreatureTarget[OnlineRules.MaxPlayers + TurretField.MaxCount];
        private readonly int[] _davulAn = new int[OnlineRules.MaxPlayers]; private readonly BuyukDavul[] _davul = new BuyukDavul[OnlineRules.MaxPlayers];

        private void TaretKur(IFieldWorld dunya)
        {
            _taret = new TurretField(_sim, dunya, (x, z) => { Vector2 p = Haritada(x, z); return _v.Gecer(p.x, p.y, .8f) && !KampDolu(p.x, p.y, .8f); });
            Array.Clear(_taretIz, 0, _taretIz.Length); _taretOku.Clear(); Array.Clear(_davul, 0, _davul.Length); for (int i = 0; i < _davulAn.Length; i++) _davulAn[i] = -1000;
        }

        // ------------------------------------------------------------------ kurallarla bağ
        /// <summary>Saldıran yaratıkların gördüğü hedefler: önce oyuncular, sonra taretler. Boş yerler uzakta ve yok sayılır.</summary>
        private CreatureTarget[] YaratikHedefleri()
        {
            Array.Copy(_yarHedef, _yarTum, _yarHedef.Length);
            for (int i = 0; i < TurretField.MaxCount; i++)
            {
                Turret t = _taret.At(i); Vector2 p = t != null ? Haritada(t.X, t.Z) : new Vector2(-9999, -9999);
                _yarTum[_yarHedef.Length + i] = new CreatureTarget { X = p.x, Y = p.y, LookY = 1, IsIgnored = true, IsTurret = t != null };
            }
            return _yarTum;
        }

        /// <summary>Oyuncunun saldırısı değdiği rakip taretlere işler. Dostunki ve kendininki zarar görmez.</summary>
        /// <param name="ilk">Birden çok tik süren vuruşta: bu taret bu vuruşta ilk kez mi değdi?</param>
        /// <param name="duz">Yetenek değil, düz vuruş: Araf'ın terazisine yazılır.</param>
        private void TaretVur(int sahip, double hasar, Func<float, float, float, bool> degdi, Func<int, bool> ilk = null, bool duz = false)
        {
            if (Misafir || hasar <= 0) return; YapiVur(sahip, hasar, degdi, ilk, duz);
            for (int i = _taret.Turrets.Count - 1; i >= 0; i--)
            {
                Turret t = _taret.Turrets[i]; if (!_sim.CanHarm(sahip, t.Owner)) continue;
                Vector2 p = Haritada(t.X, t.Z); if (degdi(p.x, p.y, TaretGovde) && (ilk == null || ilk(t.TargetId))) { if (duz) _sim.Dealt(sahip, t.TargetId, hasar, null); _taret.Hurt(t, hasar); }
            }
        }

        private float TaretGovde => (float)_taret.Settings.Radius * Olcek;

        /// <summary>Merminin değdiği rakip taret, yoksa null.</summary>
        private Turret TaretDegdi(Mermi m, float pay)
        {
            foreach (Turret t in _taret.Turrets)
            {
                Vector2 p = Haritada(t.X, t.Z);
                if (_sim.CanHarm(m.Sahip, t.Owner) && (m.Vurulan == null || !m.Vurulan.Contains(t.TargetId)) && Uz(p.x - m.X, p.y - m.Y) < TaretGovde + pay) return t;
            }
            return null;
        }

        /// <summary>Oda sahibinde, dövüş kurallarından sonra: taretler kurulur, kayar ve ateş eder.</summary>
        private void TaretAdim()
        {
            if (!Misafir)
            {
                _taret.Step();
                for (int i = 0; i < _taret.Hits.Count; i++)
                {
                    TurretHit h = _taret.Hits[i];
                    if (YapiMi(h.Target)) YapiHasar(h.Owner, h.Target, h.Damage);
                    else if (_taret.Find(h.Target) is Turret t) _taret.Hurt(t, h.Damage);
                    else if (YaratikBul(h.Target) is Yaratik m) Vur(m, (float)h.DirectionX, -(float)h.DirectionZ, .1f, h.Damage, h.Owner, DamageType.Projectile);
                }
            }
            TaretGorsel();
        }

        /// <summary>Simyacının gazı değdiği yaratığı zehirler; öteki zehirlerin üstüne biner.</summary>
        private void GazZehri(Bulut b)
        {
            CombatSettings a = dovusAyari.Combat; if (Misafir || a.BrewTime <= 0) return; Vector2 atan = Yeri(b.Sahip);
            foreach (Yaratik m in _v.Yaratiklar)
                if (m.Var && m.C.IsAlive && m.C.MaxHealth > 0 && (!m.C.IsGuard || BaseDusmani(b.Sahip)) && Uz(m.x - b.X, m.y - b.Y) < b.Yaricap + m.Govde && (_savaslar == null || _savaslar.CanHurt(m.C, atan.x, atan.y)))
                    _yar.Afflict(m.C, CombatSim.BrewName, (float)(a.BrewDamage * Guc(b.Sahip).PoisonDamage), 1, (float)a.BrewTime, source: b.Sahip);
        }

        // ------------------------------------------------------------------ olanlar
        private void TaretGorsel()
        {
            for (int i = 0; i < _taretIz.Length; i++)
            {
                Turret t = _taret.At(i); TaretIz iz = _taretIz[i];
                if (iz != null && (t == null || t.Number != iz.No))
                {
                    if (Gorur(iz.Yer.x, iz.Yer.y)) { FilmOynat(Film.Patlama, iz.Yer.x, iz.Yer.y, 2, .5f, Ak); FilmOynat(Film.Duman, iz.Yer.x, iz.Yer.y, 2, .7f, Ak, -1, .1f); CalUzak(_sesKirik, iz.Yer, .7f); }
                    _taretIz[i] = iz = null;
                }
                if (t == null) continue;
                Vector2 y = Haritada(t.X, t.Z); bool gorunur = Gorur(y.x, y.y);
                if (iz == null)
                {
                    _taretIz[i] = iz = new TaretIz { No = t.Number, Can = t.Health, Atis = t.ShotTick, Kizgin = t.AngerEnd, Onceki = y, Yer = y };
                    if (gorunur) { FilmOynat(Film.Duman, y.x, y.y, 1.9f, .6f, Ak); HalkaEkle(y.x, y.y, .4f, 2.4f, .35f, .5f, Toprak); CalUzak(_sesBlok, y, .7f); }
                }
                iz.Onceki = iz.Yer; iz.Yer = y;
                if (Uz(y.x - iz.Onceki.x, y.y - iz.Onceki.y) > .05f && _sim.Tick % 3 == 0) _toz.Add(new Vector3(y.x, y.y, 0));
                double fark = iz.Can - t.Health; iz.Can = t.Health;
                if (gorunur && fark > .01) SayiEkle(y.x, y.y, _v.Yukseklik(y.x, y.y) + TaretBoy, (float)fark, Dost(t.Owner) || t.Owner == Ben ? new Color(1, .42f, .34f) : Color.white);
                else if (gorunur && fark < -.01) FilmOynat(Film.Sifa, y.x, y.y, 2.2f, .7f, Ak);
                if (t.AngerEnd > iz.Kizgin + 5 && _taret.IsAngry(t) && gorunur) { HalkaEkle(y.x, y.y, .4f, 3.2f, .35f, .9f, Ates); FilmOynat(Film.Kivilcim, y.x, y.y, 2.6f, .6f, Ak); CalUzak(_sesAgir, y, .9f); }
                iz.Kizgin = t.AngerEnd;
                if (t.ShotTick > iz.Atis + 2) // misafirde tikler bir iki oynayabilir
                {
                    Vector2 n = Haritada(t.ShotX, t.ShotZ); _taretOku.Add(new TaretOku { Nereden = y, Nereye = n, Sure = Mathf.Max(.05f, Uz(n.x - y.x, n.y - y.y) / 75), Kizgin = _taret.IsAngry(t) });
                    iz.Atis = t.ShotTick; CalUzak(_sesTik, y, .7f);
                }
            }
            for (int i = _taretOku.Count - 1; i >= 0; i--) if ((_taretOku[i].T += _dt) >= _taretOku[i].Sure) { if (_taretOku[i].Kizgin) FilmOynat(Film.Kivilcim, _taretOku[i].Nereye.x, _taretOku[i].Nereye.y, 1.3f, .35f, Ak, 1.8f); _taretOku.RemoveAt(i); }
            DavulAdim();
        }

        private void CalUzak(AudioClip s, Vector2 y, float siddet) => Cal(s, siddet * Mathf.Clamp01(1.05f - Uz(y.x - _x, y.y - _y) / 45));

        // ------------------------------------------------------------------ davul
        /// <summary>Davulun bir vuruşu: dövüşçülere kural vurur, yaratıklara buradan işler.</summary>
        private void DavulVurusu(Fighter f)
        {
            if (Math.Abs(f.PhaseStart - _davulAn[f.Id]) <= 20) return; // bu vuruş işlendi; misafirde başlangıç bir iki tik oynayabilir
            AbilitySettings a = f.Casting; CikisYeri(f.Id, out Vector2 y, out _, out _, out _); _davulAn[f.Id] = f.PhaseStart; Color renk = BeceriRenk(f.Id, f.CastingSlot);
            CalUzak(_sesDarbe, y, .6f);
            if (a.Shape == AbilityShape.Circle)
            {
                float r = (float)a.Radius * Olcek * Alan(f.Id); HalkaEkle(y.x, y.y, .6f, r * 1.02f, .42f, .8f, renk); HalkaEkle(y.x, y.y, .5f, r * .8f, .42f, .45f, renk, .09f);
                IzOynat(Iz.Ses, y.x, y.y, r * .2f, r, .5f, Alfa(Ak, .8f), _t); BeceriPatlat(a, f.CastingPower, f.Id, y.x, y.y, r, .12f);
            }
            else HalkaEkle(y.x, y.y, .5f, (float)a.AllyRadius * Olcek * Alan(f.Id), .55f, .35f, renk);
            FilmOynat(Film.Nota, y.x, y.y, 1.6f, .6f, Ak, KarakterBoy + .6f); DostaIsik(f, a);
        }

        /// <summary>Canı ya da gücü alan herkesin üstünde görünür.</summary>
        private void DostaIsik(Fighter f, AbilitySettings a)
        {
            if (!a.Heals && a.AllyRadius <= 0) return; float r = (float)a.AllyRadius * Olcek * Alan(f.Id); Vector2 y = Yeri(f.Id);
            foreach (Fighter o in _sim.Fighters)
            {
                Vector2 p = Yeri(o.Id); if (!o.IsPresent || !o.IsAlive || o != f && (_sim.CanHarm(f.Id, o.Id) || Uz(p.x - y.x, p.y - y.y) > r)) continue;
                if (a.Heals) FilmOynat(Film.Sifa, p.x, p.y, a.Pulse ? 2 : 2.9f, .7f, a.Pulse ? Alfa(Ak, .8f) : Ak); else if (o != f) IzOynat(Iz.Nota, p.x, p.y, .8f, 2.6f, .6f, Ak, _t);
            }
        }

        /// <summary>Süren davulun sıradaki vuruşunu ve ultinin kocaman davulunu izler.</summary>
        private void DavulAdim()
        {
            foreach (Fighter f in _sim.Fighters)
            {
                AbilitySettings a = f.Casting; BuyukDavul d = _davul[f.Id];
                if (a != null && a.Pulse && f.Phase == FighterPhase.Strike) DavulVurusu(f);
                bool buyuk = a != null && f.IsAlive && KlasOf(f.Id) == 5 && f.CastingSlot == HeroSettings.Ultimate;
                if (buyuk && d == null && f.Phase == FighterPhase.Windup) { Vector2 y = Yeri(f.Id), on = Yonu(f.ActionDirection); _davul[f.Id] = d = new BuyukDavul { X = y.x + on.x * 2.6f, Y = y.y + on.y * 2.6f }; }
                if (d == null) continue;
                d.T += _dt; if (buyuk && f.Phase != FighterPhase.Windup && d.Vurdu < 0) d.Vurdu = d.T;
                if (d.Vurdu < 0 ? buyuk : d.T < d.Vurdu + 1.1f) continue;
                FilmOynat(Film.Duman, d.X, d.Y, 2.6f, .6f, Ak); _davul[f.Id] = null;
            }
        }

        // ------------------------------------------------------------------ çizim
        private Vector2 TaretYeri(int i) => Vector2.Lerp(_taretIz[i].Onceki, _taretIz[i].Yer, Uz(_taretIz[i].Yer.x - _taretIz[i].Onceki.x, _taretIz[i].Yer.y - _taretIz[i].Onceki.y) > 3 ? 1 : (float)_dunyaSaati.Blend);

        private void TaretDiz(DizAgi D)
        {
            D.Temizle();
            foreach (Turret t in _taret.Turrets)
            {
                if (_taretIz[t.Slot] == null) continue; Vector2 p = TaretYeri(t.Slot); if (!Gorur(p.x, p.y)) continue;
                Vector2 d = Yonu(t.Facing), e = EkranHarita(d.x, d.y); int yon = Mathf.Abs(e.x) >= Mathf.Abs(e.y) * .75f ? 0 : e.y > 0 ? 2 : 1; bool atti = _sim.Tick - t.ShotTick < 14;
                D.Ekle(p.x, p.y, AyakYuk(p.x, p.y, _v.Yukseklik(p.x, p.y)), -TaretBoy, yon * 4 + (_taret.IsAngry(t) ? 2 : 0) + (atti ? 1 : 0), 4, .2402f, yon == 0 && e.x < 0, atti ? (e.x < 0 ? -.05f : .05f) : 0);
            }
            foreach (Turret t in _taret.Turrets)
            {
                if (_taretIz[t.Slot] == null || !_taret.IsAngry(t)) continue; Vector2 p = TaretYeri(t.Slot); if (!Gorur(p.x, p.y)) continue;
                float son = Mathf.Clamp01((t.AngerEnd - _sim.Tick) / 40f);
                for (int i = 0; i < 7; i++) // çevresini saran alevler: her biri kendi temposunda titrer
                {
                    float q = i * .898f + t.Slot, u = _t * 9 + i * 1.7f; int kare = Mathf.FloorToInt(u) % 4; float x = p.x + Mathf.Sin(q) * 1.45f, y = p.y + Mathf.Cos(q) * 1.45f;
                    D.Ekle(x, y, AyakYuk(x, y, _v.Yukseklik(x, y)), -(1.25f + .35f * Mathf.Sin(u * .9f + i)) * (.35f + .65f * son), 14 + kare % 2, 4, .2402f, kare > 1);
                }
            }
            foreach (BuyukDavul d in _davul)
            {
                if (d == null || !Gorur(d.X, d.Y)) continue;
                float k = d.Vurdu < 0 ? Mathf.Clamp01(d.T / .35f) : 1, gec = d.T - d.Vurdu, boy = DavulBoy * (1 - (1 - k) * (1 - k)) * (d.Vurdu >= 0 && gec < .25f ? 1 + .1f * (1 - gec / .25f) : 1);
                if (boy > .3f) D.Ekle(d.X, d.Y, AyakYuk(d.X, d.Y, _v.Yukseklik(d.X, d.Y)), -boy, 12 + (d.Vurdu >= 0 && gec < .25f ? 1 : 0), 4, .2402f, false);
            }
            D.Yaz();
        }

        private void TaretEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            foreach (Turret t in _taret.Turrets)
            {
                if (_taretIz[t.Slot] == null || !_taret.IsAngry(t)) continue; Vector2 p = TaretYeri(t.Slot); if (!Gorur(p.x, p.y)) continue;
                KorCiz(E, new Bulut { X = p.x, Y = p.y, Yaricap = 1.9f, T = _t + t.Slot }, Mathf.Clamp01((t.AngerEnd - _sim.Tick) / 30f), sag, ust);
            }
            foreach (TaretOku o in _taretOku)
            {
                Vector2 p = Vector2.Lerp(o.Nereden, o.Nereye, o.T / o.Sure), d = o.Nereye - o.Nereden; float h0 = _v.Yukseklik(o.Nereden.x, o.Nereden.y) + 2.5f, h1 = _v.Yukseklik(o.Nereye.x, o.Nereye.y) + 1.8f;
                Vector3 n = Dunya(p.x, p.y, Mathf.Lerp(h0, h1, o.T / o.Sure)); if (o.Kizgin) E.Daire(n, sag, ust, .5f, Alfa(Ates, .5f)); MermiCiz(MermiResim.Ok, n, Dunya(d.x, d.y, 0), 1.2f, o.Kizgin ? 1 : isik);
            }
        }

        private void TaretArayuz()
        {
            foreach (Turret t in _taret.Turrets)
            {
                if (_taretIz[t.Slot] == null) continue; Vector2 y = TaretYeri(t.Slot); if (!Gorur(y.x, y.y)) continue;
                Vector2 p = Ekran(y.x, y.y, _v.Yukseklik(y.x, y.y) + TaretBoy * 1.05f);
                Cubuk(new Rect(p.x - 27, p.y - 8, 54, 8), (float)(t.Health / _taret.Settings.Health), t.Owner == Ben || Dost(t.Owner) ? Yesil : Kan);
            }
        }

        private void TaretIpucu(TurretUse ne, double guc, List<(string, int, Color)> s)
        {
            CombatSettings a = dovusAyari.Combat; TurretSettings t = a.TurretRules;
            if (ne == TurretUse.Place)
            {
                s.Add(("Taret: " + Say(t.Health) + " can, " + Say(t.Interval) + " sn'de bir " + Say(a.Turret.Damage * guc) + " hasar, menzil " + Say(t.Range) + " m", 14, Color.white));
                s.Add(("En çok " + t.Max + " taret; fazlası en eskisinin yerine kurulur", 13, Kagit));
            }
            else if (ne == TurretUse.Anger) s.Add(("Kızgın taret, " + Say(t.AngerTime) + " sn: x" + Say(t.AngerRate) + " hız, x" + Say(t.AngerDamage) + " hasar", 13, Ates));
            else s.Add(("Değdiği taretin canı dolar, yanına bir taret daha kurulur (en çok " + t.Max + ")", 13, Ates));
        }

        private static string ZehirYazisi(int kat) => kat > 1 ? "Zehir x" + kat : "Zehir";
    }
}
