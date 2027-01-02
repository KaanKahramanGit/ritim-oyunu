using System;
using System.Collections.Generic;
using RitimOyunu.Game.Agac.Sim;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;
using Rastgele = UnityEngine.Random;
using Tree = RitimOyunu.Game.Agac.Sim.Tree;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Silah türlerinin haritadaki yanı: mermiler, yağ, dikilen silahlar, kaldırılan ölüler, zincir ve silah deneme paneli.
    /// Kural burada yazılmaz: uçuş ve alanlar WeaponField'da, isabetin sonucu CombatSim'dedir; burası yaratıklara uygular ve çizer.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Haritanın silah kurallarına görünen yüzü.</summary>
        private sealed class AlanDunya : IFieldWorld
        {
            private readonly HaritaOyun _o; private readonly List<FieldCreature> _liste = new List<FieldCreature>(); private int _tik = -1; private readonly bool _canli;
            /// <param name="canli">Yaratıklardan yalnız canı olanlar.</param>
            public AlanDunya(HaritaOyun o, bool canli = false) { _o = o; _canli = canli; }
            public bool IsSolid(int owner, double x, double z) => _o.SilahDurur(owner, x, z, false);
            public IReadOnlyList<FieldCreature> Creatures
            {
                get
                {
                    if (_tik == _o._sim.Tick) return _liste;
                    _tik = _o._sim.Tick; _liste.Clear();
                    foreach (Yaratik m in _o._v.Yaratiklar) if (m.Var && !m.C.IsShow && m.C.Mood != Mood.Sleep && (!_canli || m.C.MaxHealth > 0 && m.C.IsAlive)) _liste.Add(new FieldCreature(~m.C.Id, m.x / Olcek, -m.y / Olcek, m.Govde / Olcek, m.C.IsGuard && !_o.Zindan && !_o._baseRakip ? _o._baseSahip : -1));
                    _o.YapiHedefleri(_liste);
                    foreach (Turret t in _o._taret.Turrets) _liste.Add(new FieldCreature(t.TargetId, t.X, t.Z, _o._taret.Settings.Radius, t.Owner, FieldKind.Turret));
                    return _liste;
                }
            }
        }

        private WeaponField _silahAlani; private readonly List<WeaponShot> _ucanMermi = new List<WeaponShot>();
        private readonly HashSet<(int Veren, int Alan)> _bekleyenHirsizlik = new HashSet<(int, int)>(); // oda sahibi: kurbanın çantasından ne çıktığını bekler

        private void SilahAlaniKur() { var dunya = new AlanDunya(this); _silahAlani = new WeaponField(_sim, dunya); TaretKur(dunya); _cagri = new SummonField(_sim, dunya); _kemik = new BoneField(_sim, new AlanDunya(this, true), YaratikOlduMu); _sim.Locate = YaratikYeri; _bekleyenHirsizlik.Clear(); }

        private static Vector2 Haritada(double x, double z) => new Vector2((float)x * Olcek, -(float)z * Olcek);

        // ------------------------------------------------------------------ yaratıklara isabet
        private HitTarget Hedef(Yaratik m)
        {
            Creature c = m.C; bool yavas = CreatureSim.IsSlowed(c);
            return new HitTarget { Id = ~c.Id, X = m.x / Olcek, Z = -m.y / Olcek, Facing = Derece(c.FaceX, c.FaceY), IsSlowed = yavas, IsWindingUp = c.Mood == Mood.Windup, IsWeak = yavas || c.Mood == Mood.Stunned, Poison = _yar.PoisonLeft(c) };
        }

        /// <summary>Eldeki silahın ya da yumruğun darbesi yaratığa değdi.</summary>
        private void YaratigaVur(int kim, Yaratik m, float a, float b, float sure)
        {
            if (Misafir || m.C.IsGuard && !BaseDusmani(kim)) return; // sonucu oda sahibi bildirir; kendi koruyucuna vurulmaz
            WeaponTouch d = _sim.TouchCreature(kim, Hedef(m));
            Vur(m, a, b, d.Push > 0 ? ItSure((float)d.Push) : sure, d.Damage, kim); DegenUygula(m, d); SilahDegdi(kim, m);
        }

        private void DegenUygula(Yaratik m, in WeaponTouch d)
        {
            Creature c = m.C; if (d.Popped > 0) HalkaEkle(m.x, m.y, .4f, 2.8f, .3f, .7f, Altin); if (!c.IsAlive) return;
            if (d.ClearsPoison) _yar.ClearPoison(c);
            if (d.Effect != null) _yar.Afflict(c, "Silah", 0, (float)d.Effect.MoveSpeed, (float)d.Effect.Duration, 1, (float)d.Effect.Damage);
            if (d.Sleep > 0) { _yar.Hold(c, (float)d.Sleep, true); HalkaEkle(m.x, m.y, .4f, 2.6f, .5f, .5f, Mor); }
            else if (d.Stagger > 0) _yar.Hold(c, (float)d.Stagger, false);
            if (d.Charm > 0) { _yar.Charm(c, (float)d.Charm); HalkaEkle(m.x, m.y, .4f, 2.6f, .5f, .5f, Yesil); }
        }

        private void AlanVurdu(in FieldHit h)
        {
            if (YapiMi(h.Target)) { if (!h.IsSoak) YapiHasar(h.Owner, h.Target, h.Damage, true); return; }
            if (_taret.Find(h.Target) is Turret t) { if (!Misafir && !h.IsSoak) { _sim.Dealt(h.Owner, h.Target, h.Damage, null); _taret.Hurt(t, h.Damage); } return; }
            Yaratik m = YaratikBul(h.Target); if (Misafir || m == null) return;
            if (h.IsSoak) { _yar.Afflict(m.C, "Yağ", 0, (float)h.Weapon.FoeEffect.MoveSpeed, (float)h.Weapon.FoeEffect.Duration); return; }
            float a = (float)h.DirectionX, b = -(float)h.DirectionZ;
            if (!h.IsShot) { Vur(m, a, b, .1f, h.Damage, h.Owner, h.Element == DamageElement.Fire ? DamageType.Poison : DamageType.Spell); return; }
            WeaponTouch d = _sim.TouchCreature(h.Owner, Hedef(m), h.Weapon, h.Damage, h.Element);
            Vur(m, a, b, h.Weapon.ShotPush > 0 ? ItSure((float)h.Weapon.ShotPush) : .2f, d.Damage, h.Owner, DamageType.Projectile); DegenUygula(m, d); _sim.CountHit(h.Owner);
            if (h.IsPinned) _yar.Hold(m.C, (float)h.Weapon.PinTime, false);
        }

        // ------------------------------------------------------------------ tik
        private void SilahAlaniAdim()
        {
            _ucanMermi.Clear(); _ucanMermi.AddRange(_silahAlani.Shots); _silahAlani.Step();
            foreach (WeaponShot s in _ucanMermi) if (s.Weapon.Shot != ShotKind.Lob && !s.IsReturning) { Vector2 p = Haritada(s.X, s.Z); KutuKir(s.Owner, (X, Y, R) => Uz(X - p.x, Y - p.y) < R + 1.2f); }
            for (int i = 0; i < _silahAlani.Hits.Count; i++) AlanVurdu(_silahAlani.Hits[i]);
            for (int i = 0; i < _silahAlani.Events.Count; i++) AlanOldu(_silahAlani.Events[i]); // patlama yağı tutuşturur: liste uzar
            for (int i = 0; i < _sim.Events.Count; i++) if (_sim.Events[i].Kind == CombatEventKind.Acted) AgacDevir(_sim.Events[i].Actor);
            if (Misafir) return;
            foreach (Fighter f in _sim.Fighters)
                if (_sim.TryTether(f.Id, out _, out _, out double boy, out int hedef) && hedef < 0 && YaratikBul(hedef) is Yaratik m) { Vector2 y = Yeri(f.Id); _yar.Drag(m.C, y.x, y.y, (float)boy * Olcek); }
        }

        private void AlanOldu(in FieldEvent o)
        {
            Vector2 p = Haritada(o.X, o.Z); float d = Uz(p.x - _x, p.y - _y), ses = Mathf.Clamp01(1.05f - d / 60);
            void Halka(float r, float kal, Color c, float gec = 0) { if (Gorur(p.x, p.y)) HalkaEkle(p.x, p.y, .3f, r, .35f, kal, c, gec); }
            switch (o.Kind)
            {
                case FieldEventKind.Burst:
                    float R = (float)o.Weapon.BlastSize * Olcek; Halka(R * 1.05f, 1.1f, Ates); Halka(R * .7f, .8f, Altin, .06f); Cal(_sesKirik, ses);
                    if (Gorur(p.x, p.y)) FilmOynat(Film.Patlama, p.x, p.y, R * 1.1f, .6f, Ak); KutuKir(o.Owner, (X, Y, r) => Uz(X - p.x, Y - p.y) < R + r); _silahAlani.Ignite(o.X, o.Z, o.Weapon.BlastSize); break;
                case FieldEventKind.Bounced: Halka(1.4f, .4f, Celik); Cal(_sesBlok, ses * .5f); break;
                case FieldEventKind.Chained: Halka(1.4f, .4f, Celik); Cal(_sesTik, ses); break;
                case FieldEventKind.Ignited: Halka((float)o.Weapon.BlastSize * Olcek, 1, Ates); Cal(_sesKirik, ses * .7f); break;
                case FieldEventKind.Soaked: Halka((float)o.Weapon.BlastSize * Olcek, .5f, Toprak); Cal(_sesBlok, ses * .5f); break;
                case FieldEventKind.Raised: if (Gorur(p.x, p.y)) FilmOynat(Film.Duman, p.x, p.y, 2.6f, .6f, Yesil); Cal(_sesAgir, ses * .7f); break;
                case FieldEventKind.MinionLost: if (Gorur(p.x, p.y)) FilmOynat(Film.Duman, p.x, p.y, 2, .5f, Ak); break;
                case FieldEventKind.MinionStruck: Cal(_sesDarbe, ses * .4f); break;
                case FieldEventKind.Uprooted: Halka(2.4f, .5f, Toprak); Cal(_sesKirik, ses * .6f); if (o.Weapon == Benim.Weapon && o.Owner != Ben) Mesaj("Sancağın söküldü", 2); break;
                case FieldEventKind.NothingToRaise when o.Owner == Ben: Mesaj("Kaldıracak ceset yok: yakında bir yaratık ölmeli, en çok " + o.Weapon.ActMax + " ölü", 2.5f); break;
            }
        }

        /// <summary>Baltanın yakınındaki ağaç imlecin yönüne devrilir; ağaç yoksa bekleme de başlamaz.</summary>
        private void AgacDevir(int kim)
        {
            Fighter f = _sim.Fighters[kim]; if (f.Weapon == null || f.Weapon.Act != WeaponAct.FellTree) return;
            Vector2 y = Yeri(kim), on = Yonu(f.ActionDirection); Tree en = null; float u = (float)f.Weapon.ActRange * Olcek;
            foreach (Tree a in _orman.Trees) { if (a.State != TreeState.Standing || Mathf.Abs(a.X - y.x) > 20 || Mathf.Abs(a.Y - y.y) > 20) continue; float d = Uz(a.X - y.x, a.Y - y.y) - a.Radius; if (d < u) { u = d; en = a; } }
            if (en == null) return; _orman.FellToward(en, kim, on.x, on.y); _sim.StartActCooldown(kim);
        }

        /// <summary>Zincirin boyundan uzağa yürünmez.</summary>
        private void ZincirTut()
        {
            Vector2 Geri(int kim, float x, float y)
            {
                if (!_sim.TryTether(kim, out double a, out double b, out double boy, out _)) return Vector2.zero;
                Vector2 v = Haritada(a, b) - new Vector2(x, y); float d = v.magnitude, fazla = d - (float)boy * Olcek; return fazla > 0 ? v / d * Mathf.Min(fazla, 1.2f) : Vector2.zero;
            }
            Vector2 g = Geri(Ben, _x, _y); if (g != Vector2.zero) Yuru(g.x, g.y);
            if (!Online) { g = Geri(Oteki, _rakip.X, _rakip.Y); if (g != Vector2.zero) RakipIt(g); }
        }

        // ------------------------------------------------------------------ aşırma
        /// <summary>Kurbanın kendi bilgisayarı çantasından birini seçer, oda sahibi hırsıza iletir. Deneme rakibinin çantası yoktur: odun çıkar.</summary>
        private void Calindi(int hirsiz, int kurban)
        {
            if (!Online) { if (hirsiz == Ben) { _canta[TurNo("odun")] += 3; Mesaj("Aşırdın: 3 odun (deneme rakibinin çantası yok)", 3); Cal(_sesTik, 1); } return; }
            if (!Misafir) _bekleyenHirsizlik.Add((kurban, hirsiz));
            if (kurban != Ben) return;
            ItemSettings e = _esya.Take(Ben, Rastgele.value); int no = _esyaAyar.Encode(e);
            OdaKomut(RoomAction.GiveStolen, no * 16 + Snapshot.Local(hirsiz, _numaram));
        }

        private bool HirsizlikUygun(int kurban, int deger) => deger >= 0 && (deger / 16 == 0 || _esyaAyar.Decode(deger / 16)?.IsFlask == false) && _bekleyenHirsizlik.Remove((kurban, deger % 16)); // oda sahibinin numaraları paketlerinkiyle aynıdır

        private void EsyaCalindi(int kurban, int deger)
        {
            int no = deger / 16, hirsiz = Snapshot.Local(deger % 16, _numaram); ItemSettings e = _esyaAyar.Decode(no);
            if (hirsiz == Ben) { if (e == null) Mesaj("Çantası boştu", 3); else { bool sigdi = _esya.Give(Ben, e); Mesaj(sigdi ? "Aşırdın: " + e.Name : "Çantan dolu, " + e.Name + " düştü", 4); Cal(_sesTik, 1); } }
            else if (kurban == Ben && e != null) { Mesaj(OyuncuAdi(hirsiz) + " çantandan aşırdı: " + e.Name, 5); Cal(_sesKirik, .7f); }
        }

        // ------------------------------------------------------------------ görünüş
        private static readonly Color Yag = new Color(.16f, .13f, .1f);
        private static Color ElementRenk(DamageElement e, Color yoksa) => e == DamageElement.Fire ? Ates : e == DamageElement.Cold ? Buz : e == DamageElement.Lightning ? Turkuaz : yoksa;

        private void SilahEfekt(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            Color L(Color c, float a = 1) => new Color(c.r * isik, c.g * isik, c.b * isik, a);
            float kare = (float)_dunyaSaati.Blend;
            void Cizgi(Vector3 a, Vector3 b, float w, Color c) { Vector3 n = Vector3.Cross(b - a, kamera.transform.forward).normalized * w; E.Dortgen(a - n, b - n, b + n, a + n, c); }
            void Zincir(Vector2 a, Vector2 b) { int n = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / .7f), 1, 40); for (int i = 0; i <= n; i++) { Vector2 p = Vector2.Lerp(a, b, i / (float)n); Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 1.5f); E.Daire(o, sag, ust, .24f, L(Koyu)); E.Daire(o, sag, ust, .15f, L(Celik)); } }
            void Noktalar(Vector2 b, Vector2 on, float boy, float r, Color c) { for (float u = 1.6f; u <= boy; u += 1.3f) YerDaire(E, b.x + on.x * u, b.y + on.y * u, 0, r, c); }

            foreach (WeaponZone z in _silahAlani.Zones)
            {
                Vector2 p = Haritada(z.X, z.Z); if (!Gorur(p.x, p.y)) continue; float r = (float)z.Radius * Olcek, son = Mathf.Clamp01((z.EndTick - _sim.Tick) / 40f);
                YerDaire(E, p.x, p.y, 0, r, L(Yag, .5f * son)); YerDaire(E, p.x, p.y, r - .15f, r, L(z.IsBurning ? Ates : Toprak, .8f * son));
                if (z.IsBurning) KorCiz(E, new Bulut { X = p.x, Y = p.y, Yaricap = r, T = (_sim.Tick + kare) / 60f }, son, sag, ust);
            }
            foreach (DroppedWeapon d in _silahAlani.Dropped)
            {
                Vector2 p = Haritada(d.X, d.Z); if (!Gorur(p.x, p.y)) continue; Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + .1f); float boy = d.Weapon.Type == WeaponType.Javelin ? 2.6f : 1.1f;
                string yerde = SilahId(d.Weapon); if (yerde == "sacilan-bicaklar") yerde = "tek-bicak";
                if (!EsyaCiz(yerde, o + (ust + sag * .35f) * boy * .55f, -ust - sag * .35f, boy * .75f, isik)) { Cizgi(o, o + ust * boy + sag * boy * .35f, .13f, L(Koyu)); Cizgi(o, o + ust * boy * .95f + sag * boy * .33f, .07f, L(Celik)); }
                if (d.Owner == Ben) YerDaire(E, p.x, p.y, .7f + .12f * Mathf.Sin(_t * 5), .9f + .12f * Mathf.Sin(_t * 5), Alfa(Altin, .8f)); // senin: üstünden geç
            }
            foreach (PlantedWeapon d in _silahAlani.Planted)
            {
                Vector2 p = Haritada(d.X, d.Z); if (!Gorur(p.x, p.y)) continue; Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y)); bool asa = d.Weapon.Act == WeaponAct.PlantStaff; Color c = asa ? Mor : Dost(d.Owner) || d.Owner == Ben ? Altin : Kan;
                bool resim = EsyaCiz(SilahId(d.Weapon), o + ust * 2.6f, ust + sag * .05f * Mathf.Sin(_t * 1.5f), 2.8f, isik);
                if (!resim) { Cizgi(o, o + ust * 5, .17f, L(Koyu)); Cizgi(o, o + ust * 4.9f, .09f, L(Agacsi)); }
                if (asa && resim) { E.Daire(o + ust * 4.6f, sag, ust, 1 + .1f * Mathf.Sin(_t * 4), Alfa(c, .25f)); continue; }
                if (asa) { E.Daire(o + ust * 5, sag, ust, .75f, Alfa(c, .3f)); E.Daire(o + ust * 5, sag, ust, .4f, c); continue; }
                float s = .2f * Mathf.Sin(_t * 4), R = (float)d.Weapon.BlastSize * Olcek; if (!resim) E.Dortgen(o + ust * 4.8f, o + ust * (4.7f + s) + sag * 2, o + ust * (3.3f + s) + sag * 2, o + ust * 3.3f, L(c));
                YerDaire(E, p.x, p.y, R - .2f, R, Alfa(c, .6f)); YerDaire(E, p.x, p.y, 0, R, Alfa(c, .07f));
            }
            foreach (WeaponShot s in _silahAlani.Shots)
            {
                Vector2 p = Vector2.Lerp(Haritada(s.PreviousX, s.PreviousZ), Haritada(s.X, s.Z), kare); WeaponSettings w = s.Weapon; Color c = ElementRenk(s.Element, w.Type == WeaponType.Flask ? Toprak : Celik);
                if (w.Shot == ShotKind.Lob)
                {
                    Vector2 h = Haritada(s.TargetX, s.TargetZ); float k = (float)s.Progress, R = (float)w.BlastSize * Olcek; if (Gorur(h.x, h.y)) Uyari(E, h.x, h.y, R, k, w.ZoneTime > 0 ? Toprak : Ates);
                    if (!Gorur(p.x, p.y)) continue; Vector3 q = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 2 + Mathf.Sin(k * Mathf.PI) * (w.ZoneTime > 0 ? 4 : 11));
                    E.Daire(q, sag, ust, .6f, L(Koyu)); E.Daire(q, sag, ust, .46f, L(w.ZoneTime > 0 ? Toprak : new Color(.35f, .34f, .33f))); YerDaire(E, p.x, p.y, 0, .5f, new Color(0, 0, 0, .25f)); continue;
                }
                if (!Gorur(p.x, p.y)) continue;
                Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 2.5f), d = Dunya((float)s.DirectionX, -(float)s.DirectionZ, 0).normalized;
                YerDaire(E, p.x, p.y, 0, .35f, new Color(0, 0, 0, .2f));
                switch (w.Type)
                {
                    case WeaponType.Book: E.Daire(o, sag, ust, 1.1f, Alfa(c, .25f)); E.Daire(o, sag, ust, .6f, c); E.Daire(o, sag, ust, .28f, Color.white); break;
                    case WeaponType.Gun: Cizgi(o - d * 3, o, .05f, Alfa(Altin, .7f)); E.Daire(o, sag, ust, .22f, L(Koyu)); E.Daire(o, sag, ust, .14f, Altin); break;
                    case WeaponType.Blowpipe: Cizgi(o - d * .9f, o, .08f, L(Koyu)); Cizgi(o - d * .8f, o, .045f, L(Zehir)); break;
                    case WeaponType.MixedKnife:
                        float a = _t * 22; Vector3 u = ust * Mathf.Cos(a) + sag * Mathf.Sin(a), y = sag * Mathf.Cos(a) - ust * Mathf.Sin(a);
                        string atilan = SilahId(w); if (atilan == "sacilan-bicaklar") atilan = "tek-bicak";
                        if (EsyaCiz(atilan, o, atilan == "kunai" || atilan == "tek-bicak" ? d : u, w.ChainTargets > 0 ? 1.1f : .95f, isik)) break; // bıçak ucuyla gider, halka ve yıldız döner
                        if (w.ChainTargets > 0) { E.Daire(o, sag, ust, .85f, L(Koyu)); E.Daire(o, sag, ust, .72f, L(Celik)); E.Daire(o, sag, ust, .42f, L(Koyu)); E.Daire(o + u * .55f, sag, ust, .14f, Color.white); break; }
                        Cizgi(o - u * .65f, o + u * .65f, .15f, L(Koyu)); Cizgi(o - y * .65f, o + y * .65f, .15f, L(Koyu)); Cizgi(o - u * .55f, o + u * .55f, .08f, L(Celik)); Cizgi(o - y * .55f, o + y * .55f, .08f, L(Celik)); break;
                    default:
                        float boy = w.Type == WeaponType.Javelin ? 3.2f : 1.9f; if (w.Type == WeaponType.Javelin && EsyaCiz(SilahId(w), o - d * boy * .5f, d, boy * .55f, isik)) { Cizgi(o - d * (boy + 1.6f), o - d * boy, .04f, new Color(1, .95f, .8f, .25f)); break; }
                        Cizgi(o - d * boy, o, .12f, L(Koyu)); Cizgi(o - d * boy, o, .06f, L(Agacsi)); Cizgi(o - d * .5f, o + d * .15f, .13f, L(Celik)); Cizgi(o - d * (boy + 1.6f), o - d * boy, .04f, new Color(1, .95f, .8f, .25f)); break;
                }
            }
            foreach (Minion m in _silahAlani.Minions) { Vector2 p = Vector2.Lerp(Haritada(m.PreviousX, m.PreviousZ), Haritada(m.X, m.Z), kare); if (Gorur(p.x, p.y)) YerDaire(E, p.x, p.y, 1.1f, 1.35f, Alfa(Dost(m.Owner) || m.Owner == Ben ? Yesil : Kan, .75f)); }

            foreach (Fighter f in _sim.Fighters)
            {
                if (!f.IsPresent || !f.IsAlive || !Gorunur(f.Id)) continue;
                Vector2 b = Cizilen(f.Id), on = Yonu(f.ActionDirection); WeaponSettings w = f.Weapon;
                if (_sim.TryTether(f.Id, out double tx, out double tz, out _, out int kime) && !(kime >= 0 && kime < f.Id)) Zincir(b, Haritada(tx, tz));
                if (f.IsAsleep) for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(_t * .7f + i / 3f, 1); E.Daire(Dunya(b.x, b.y, _v.Yukseklik(b.x, b.y) + KarakterBoy + k * 1.6f) + sag * (.4f + k * .8f), sag, ust, .14f + .2f * k, Alfa(Mor, 1 - k)); }
                for (int i = 0, n = _sim.StuckIn(Ben, f.Id); i < n; i++) { Vector3 o = Dunya(b.x, b.y, _v.Yukseklik(b.x, b.y) + 2.2f + i * .5f) + sag * (i % 2 == 0 ? .4f : -.4f); Cizgi(o, o + sag * (i % 2 == 0 ? 1 : -1) + ust * .4f, .06f, L(Celik)); }
                if (w == null || f.IsWeaponAway) continue;
                if (f.Charge > 0) { float g = (float)_sim.ChargeFraction(f.Id); YerSerit(E, b.x, b.y, 2.2f, 2.6f, 0, Mathf.PI * 2, Alfa(Altin, .18f), 40); YerSerit(E, b.x, b.y, 2.2f, 2.6f, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * Mathf.Clamp01(g), Alfa(Altin, .55f + .25f * Mathf.Sin(_t * 7)), 40); } // biriken güç, herkes görür
                if (_sim.GuardsWhileLoading(f.Id)) { float q = (float)f.Facing * Mathf.Deg2Rad; YerSerit(E, b.x, b.y, 1.9f, 2.15f, q - .7f, q + .7f, Alfa(Celik, .8f)); }
                DamageElement tasinan = _sim.CarriedElement(f.Id); if (tasinan != DamageElement.None) YerSerit(E, b.x, b.y, 1.35f, 1.6f, 0, Mathf.PI * 2, Alfa(ElementRenk(tasinan, Celik), .6f));
                bool hazirlik = f.Phase == FighterPhase.Windup && f.Casting == null, sikar = hazirlik || f.IsShooting && w.BurstCount > 1;
                if (!sikar || w.HasAmmo && f.Ammo <= 0 && !f.IsShooting || f.Id != Ben && !w.ShowsAim) continue;
                if (w.Shot == ShotKind.Cone) { float q = (float)f.ActionDirection * Mathf.Deg2Rad, y = (float)w.ShotArc * .5f * Mathf.Deg2Rad, r = (float)w.ShotRange * Olcek; YerSerit(E, b.x, b.y, 1, r, q - y, q + y, Alfa(Kan, .16f)); YerSerit(E, b.x, b.y, r - .2f, r, q - y, q + y, Alfa(Kan, .7f)); continue; }
                if (w.Shot == ShotKind.Lob) { float u = Mathf.Clamp((float)f.AimDistance, (float)w.ShotMinRange, (float)w.ShotRange) * Olcek, r = (float)w.BlastSize * Olcek; YerDaire(E, b.x + on.x * u, b.y + on.y * u, r - .2f, r, Alfa(Turuncu, .7f)); continue; }
                if (w.Shot != ShotKind.Straight || w.HeavyShoots && !f.IsHeavy || w.MeleeWithin > 0 && f.AimDistance <= w.MeleeWithin) continue;
                float menzil = (float)(w.ShotRange * (1 + (w.TensionRange - 1) * Math.Max(0, _sim.TensionFraction(f.Id)))) * Olcek;
                if (!w.ShowsAim) { for (int i = 0; i < w.ShotCount; i++) Noktalar(b, Yonu(f.ActionDirection + (w.ShotCount > 1 ? w.ShotArc * (i / (w.ShotCount - 1.0) - .5) : 0)), menzil, .17f, Alfa(ElementRenk(w.Elements == ElementSource.Pages ? (DamageElement)(f.Page + 1) : DamageElement.None, Celik), .45f)); continue; }
                for (float u = 1.4f; u < menzil; u += 1) { float x0 = b.x + on.x * u, y0 = b.y + on.y * u, x1 = x0 + on.x, y1 = y0 + on.y; Cizgi(Dunya(x0, y0, _v.Yukseklik(x0, y0) + .3f), Dunya(x1, y1, _v.Yukseklik(x1, y1) + .3f), .1f, Alfa(Kan, .85f)); } // herkes görür
            }
            foreach (Yaratik m in _v.Yaratiklar)
            {
                if (!m.Var || Mathf.Abs(m.gx - _x) > 60 || Mathf.Abs(m.gy - _y) > 60) continue; int n = _sim.StuckIn(Ben, ~m.C.Id);
                for (int i = 0; i < n; i++) { Vector3 o = Dunya(m.gx, m.gy, _v.Yukseklik(m.gx, m.gy) + m.Tepe * .4f + i * .4f); Cizgi(o, o + sag * (i % 2 == 0 ? 1.3f : -1.3f) + ust * .5f, .06f, L(Celik)); }
            }
        }

        /// <summary>Kaldırılan ölüler kendi türünün çizimiyle, biraz küçük yürür.</summary>
        private void OluDiz(DizAgi duran, DizAgi yuruyen, float kare)
        {
            foreach (Minion m in _silahAlani.Minions)
            {
                if (m.Kind < 0 || m.Kind >= _v.YaratikTurleri.Length) continue;
                YaratikTuru t = _v.YaratikTurleri[m.Kind]; Vector2 a = Haritada(m.PreviousX, m.PreviousZ), b = Haritada(m.X, m.Z), p = Vector2.Lerp(a, b, kare); if (!Gorur(p.x, p.y)) continue;
                Vector2 yon = b - a; bool yurur = yon.sqrMagnitude > 1e-5f, sol = yon.x * Mathf.Cos(_aci) + yon.y * Mathf.Sin(_aci) < 0; float boy = Mathf.Min(t.boy, 5) * .8f, e = _sim.Tick - m.StrikeTick < 12 ? (sol ? -.2f : .2f) : 0, yer = _v.Yukseklik(p.x, p.y);
                if (yurur) yuruyen.Ekle(p.x, p.y, yer, (t.dal ? boy : -boy) * t.yuruBoy, t.yuru + (int)(Mathf.Repeat(_t * 1.6f, 1) * YuruKare) % YuruKare, 10, .096f, sol, e);
                else duran.Ekle(p.x, p.y, yer, t.dal ? boy : -boy, t.hucre, 4, .2402f, sol, e);
            }
        }

        // ------------------------------------------------------------------ ekran
        /// <summary>Seçili silahın hâli: cephane, sayfa, taşınan element, puan.</summary>
        private string SilahNotu(Fighter f)
        {
            WeaponSettings w = f.Weapon; if (w == null) return "";
            if (w.HasAmmo) return f.Ammo > 0 ? w.AmmoMax > 1 ? f.Ammo + "/" + w.AmmoMax : "hazır" : w.AmmoDrops ? "hepsi yerde" : w.LoadsStanding && _tikL > .15f ? "kurmak için dur" : "doluyor";
            if (w.Elements == ElementSource.Pages) return f.Page == 0 ? "ateş" : f.Page == 1 ? "buz" : "yıldırım";
            DamageElement e = _sim.CarriedElement(f.Id); if (e != DamageElement.None) return e == DamageElement.Fire ? "ateş" : e == DamageElement.Cold ? "buz" : "yıldırım";
            if (f.Charge > 0) return "+" + Mathf.RoundToInt((float)f.Charge) + " güç";
            return w.HeadShare > 0 ? "+%" + Mathf.RoundToInt((float)(w.HeadShare * Math.Sqrt(f.Heads)) * 100) : "";
        }

        private static readonly (string Ad, WeaponType[] Turler)[] Mesafeler =
        {
            ("Yakın", new[] { WeaponType.Sword, WeaponType.Greatsword, WeaponType.Axe, WeaponType.Dagger, WeaponType.Mace, WeaponType.Glove, WeaponType.Rapier, WeaponType.Scythe, WeaponType.TwinBlades, WeaponType.Shield }),
            ("Orta", new[] { WeaponType.Spear, WeaponType.Chain, WeaponType.Thrown, WeaponType.Staff, WeaponType.Halberd, WeaponType.Whip, WeaponType.Flask, WeaponType.Book, WeaponType.Instrument, WeaponType.MixedKnife }),
            ("Uzak", new[] { WeaponType.Bow, WeaponType.Crossbow, WeaponType.Gun, WeaponType.Blowpipe, WeaponType.Mortar, WeaponType.Javelin })
        };

        private static string TurAdi(WeaponType t) => t switch
        {
            WeaponType.Sword => "Kılıç", WeaponType.Greatsword => "Büyük Kılıç", WeaponType.Axe => "Balta", WeaponType.Dagger => "Hançer", WeaponType.Mace => "Gürz", WeaponType.Glove => "Eldiven",
            WeaponType.Rapier => "Meç", WeaponType.Scythe => "Tırpan", WeaponType.TwinBlades => "İkiz Silah", WeaponType.Spear => "Mızrak", WeaponType.Chain => "Zincirli", WeaponType.Thrown => "Fırlatılan",
            WeaponType.Staff => "Asa", WeaponType.Halberd => "Teber", WeaponType.Whip => "Kamçı", WeaponType.Flask => "Şişe", WeaponType.Book => "Kitap", WeaponType.Instrument => "Çalgı",
            WeaponType.MixedKnife => "Karma Bıçak", WeaponType.Bow => "Yay", WeaponType.Crossbow => "Arbalet", WeaponType.Gun => "Tüfek", WeaponType.Blowpipe => "Üfleme Borusu", WeaponType.Mortar => "Havan",
            WeaponType.Javelin => "Cirit", WeaponType.Shield => "Kalkan", _ => ""
        };

        private bool _silahPanel; private int _silahMesafe;

        /// <summary>Yalnız deneme: basılan silah seçili ele gelir. Panel açıkken savaşta da olur.</summary>
        private void SilahPaneli()
        {
            if (!_silahPanel) return;
            const float en = 146, satir = 25, ust = 128; float x = 190, y = ust + 62; ItemSettings bak = Elimdeki; Vector2 fare = Event.current.mousePosition;
            var zemin = new Rect(x - 8, ust, en * 3 + 28, 470); _alan.Add(zemin); Kutu(zemin, new Color(.05f, .04f, .035f, .82f)); Cerceve(zemin, Alfa(Kagit, .5f), 1);
            Yazi(new Rect(x, ust + 5, 200, 22), "Silah dene (G)", 15, Altin, TextAnchor.UpperLeft, true);
            if (Dugme(new Rect(x + en * 2 + 12, ust + 5, en, 22), "Boş el", Elimdeki == null, 12)) EleVer(null);
            for (int i = 0; i < Mesafeler.Length; i++) if (Dugme(new Rect(x + i * (en + 6), ust + 32, en, 24), Mesafeler[i].Ad, _silahMesafe == i, 13)) _silahMesafe = i;
            float X = x, Y = y;
            foreach (WeaponType t in Mesafeler[_silahMesafe].Turler)
            {
                List<ItemSettings> liste = new List<ItemSettings>(); foreach (ItemSettings e in _esyaAyar.Items) if (e.IsWeapon && e.Weapon.Type == t) liste.Add(e);
                if (liste.Count == 0) continue;
                if (Y + 18 + liste.Count * satir > ust + 392) { X += en + 6; Y = y; }
                Yazi(new Rect(X + 2, Y, en, 18), TurAdi(t), 12, Turuncu, TextAnchor.UpperLeft, true); Y += 18;
                foreach (ItemSettings e in liste) { var r = new Rect(X, Y, en, satir - 3); if (r.Contains(fare)) bak = e; if (Dugme(r, e.Name, Elimdeki?.Template == e, 12)) EleVer(e); EsyaSimge(new Rect(r.x + 1, r.y, satir - 3, satir - 3), e); Y += satir; }
                Y += 4;
            }
            if (bak == null) return;
            Kutu(new Rect(x - 4, ust + 394, en * 3 + 20, 72), new Color(.1f, .085f, .07f, .95f)); EsyaSimge(new Rect(x, ust + 398, 64, 64), bak); Paragraf(x + 70, ust + 397, en * 3 - 60, bak.Name + ": " + EsyaSayi(bak) + bak.Description, 12, Kagit);
        }

        private void EleVer(ItemSettings e)
        {
            int el = Benim.Hand; if (Elimdeki?.Template == e) return;
            if (Benim.IsWeaponAway || Benim.IsSwapping || Benim.Phase != FighterPhase.Free) { Mesaj("Hamlen bitsin, sonra bas", 2); return; }
            if (e != null && Esyam.Hands[1 - el]?.Template == e) { Komut(Ben, CombatAction.SwapWeapon); return; }
            _esya.GiveToHand(Ben, el, e); ElleriVer(); Cal(_sesTik, .6f);
        }
    }
}
