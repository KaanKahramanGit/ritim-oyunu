using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Ölüm Şövalyesi'nin haritadaki yanı: kemik kıymıkları, Ruh Çekimi'nin bağı ve Kemik Kafes. Çizimler TEMSİLİDİR: yalnız
    /// oyunda zaten olan izler ve simgeler kullanılır. Kurallar CombatSimBones ile BoneField'dadır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private static readonly Color Kemik = new Color(.93f, .9f, .78f), RuhIsik = new Color(.5f, .95f, .92f);

        private BoneField _kemik;

        /// <summary>Listeden düşen yaratık öldü mü? Uyuyan ve uzaklaşan ölmüş sayılmaz.</summary>
        private bool YaratikOlduMu(int hedef) { foreach (Yaratik m in _v.Yaratiklar) if (~m.C.Id == hedef) return !m.C.IsAlive; return true; }

        private void KemikAdim()
        {
            _kemik.Step();
            foreach (BoneHit h in _kemik.Hits)
            {
                if (YapiMi(h.Target)) { _sim.Sapped(h); if (h.Damage > 0) YapiHasar(h.Owner, h.Target, h.Damage); continue; } // can gelmez; yıkılandan kıymık sıçramaz
                if (_taret.Find(h.Target) is Turret t) { _sim.Sapped(h); _taret.Hurt(t, h.Damage); continue; } // can gelmez; yıkılan taretten kıymık sıçramaz
                if (!(YaratikBul(h.Target) is Yaratik m)) continue;
                if (h.Damage > 0)
                {
                    Vector2 y = Yeri(h.Owner); float can = m.C.Health; Vur(m, m.x - y.x, m.y - y.y, 0, h.Damage, h.Owner, DamageType.Spell);
                    if (m.C.Health >= can) continue; // işlemedi: çitin arkasında ya da hasar almıyor
                }
                _sim.Sapped(h);
                if (h.Effect > 0 && m.C.IsAlive) _yar.Afflict(m.C, h.Ability.Name, 0, (float)h.Pace, (float)h.Ability.TargetEffect.Duration);
            }
        }

        // ------------------------------------------------------------------ çizim
        private bool HedefYeri(int hedef, out Vector2 p)
        {
            p = default; if (hedef == CombatSim.NoTarget) return false;
            if (hedef >= 0) { p = Cizilen(hedef); return Gorunur(hedef); }
            if (YapiMi(hedef) || _taret.Find(hedef) != null) { if (!(YaratikYeri(hedef) is var (x, z))) return false; p = Haritada(x, z); return true; }
            if (!(YaratikBul(hedef) is Yaratik m)) return false; p = new Vector2(m.gx, m.gy); return true;
        }

        /// <summary>Hazırlıkta, bağın şu an kime kurulacağı.</summary>
        private void HedefGoster(IzAgi E, Fighter f, AbilitySettings a, Color c, float p)
        {
            if (f.Id == Ben && HedefYeri(_kemik.Aimed(Ben, a.Range, f.ActionDirection, f.AimDistance), out Vector2 h)) YerDaire(E, h.x, h.y, 2.2f - p, 2.45f - p, Alfa(c, .9f));
        }

        private void KemikDiz(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            foreach (Fighter f in _sim.Fighters)
            {
                if (!f.IsAlive) continue;
                if (f.HasCage(_sim.Tick)) KafesDiz(E, f, isik);
                if (!Gorunur(f.Id)) continue;
                Vector2 ben = Cizilen(f.Id); int kiymik = 0;
                foreach (ActiveEffect e in f.Effects) if (e.Name == CombatSim.SplinterName) kiymik = Mathf.Max(kiymik, e.Count);
                KiymikDiz(E, ben, KarakterBoy * .62f, kiymik, sag, ust);
                foreach (int hedef in f.Bonds) if (HedefYeri(hedef, out Vector2 o)) BagDiz(E, o, ben, sag, ust);
            }
            if (Benim.Trait.Kind != TraitKind.Bones) return;
            foreach (var b in Yapilar()) if (Gorur(b.Yer.x, b.Yer.y)) KiymikDiz(E, b.Yer, .4f, _sim.Splinters(Ben, b.No), sag, ust, 1.2f + b.Yari * 2); // gövdenin önünde, can çubuğunun altında
            foreach (Turret t in _taret.Turrets) { Vector2 p = Haritada(t.X, t.Z); if (Gorur(p.x, p.y)) KiymikDiz(E, p, TaretBoy * .6f, _sim.Splinters(Ben, t.TargetId), sag, ust); }
            foreach (Yaratik m in _v.Yaratiklar) // yaratıkta yalnız kendi kıymıkların
                if (m.Var && m.C.MaxHealth > 0 && Gorur(m.gx, m.gy)) KiymikDiz(E, new Vector2(m.gx, m.gy), 1.6f + m.Govde, _sim.Splinters(Ben, ~m.C.Id), sag, ust);
        }

        /// <summary>Saplı her kıymık gövdenin çevresinde bir kemik ucu: kaç tane olduğu sayılır.</summary>
        private void KiymikDiz(IzAgi E, Vector2 p, float boy, int sayi, Vector3 sag, Vector3 ust, float one = 1.2f)
        {
            if (sayi <= 0) return; Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y)) + ust * boy - kamera.transform.forward * one;
            for (int i = 0; i < sayi; i++)
            {
                float q = (i - (sayi - 1) * .5f) * .36f; Vector3 d = sag * Mathf.Sin(q) + ust * Mathf.Cos(q), n = sag * Mathf.Cos(q) - ust * Mathf.Sin(q);
                E.Dortgen(o + d * 1.25f - n * .17f, o + d * 2.45f, o + d * 2.45f, o + d * 1.25f + n * .17f, Koyu); E.Dortgen(o + d * 1.33f - n * .1f, o + d * 2.3f, o + d * 2.3f, o + d * 1.33f + n * .1f, Kemik);
            }
        }

        /// <summary>Hedeften şövalyeye akan ışık: can hangi yöne gidiyor, akıştan okunur.</summary>
        private void BagDiz(IzAgi E, Vector2 a, Vector2 b, Vector3 sag, Vector3 ust)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / .8f), 3, 40); float kay = Mathf.Repeat(_t * 3, 1);
            for (int i = 0; i < n; i++)
            {
                float k = (i + kay) / n; Vector2 p = Vector2.Lerp(a, b, k); Vector3 o = Dunya(p.x, p.y, _v.Yukseklik(p.x, p.y) + 2.2f + Mathf.Sin(k * 9 + _t * 4) * .25f); float r = .34f - .14f * k;
                E.Daire(o, sag, ust, r * 1.7f, Alfa(RuhIsik, .22f), 10); E.Daire(o, sag, ust, r, Alfa(Color.Lerp(RuhIsik, Color.white, .35f), .9f), 10);
            }
        }

        private void KafesDiz(IzAgi E, Fighter f, float isik)
        {
            Vector2 p = Haritada(f.CageX, f.CageZ); float r = (float)f.CageRadius * Olcek; if (!Gorur(p.x, p.y)) return;
            float gecen = (_sim.Tick - f.CageStart) / 60f, kalan = (f.CageEnd - _sim.Tick) / 60f, g = Mathf.Clamp01(Mathf.Min(gecen * 5, kalan * 4)); Color c = Color.Lerp(Kemik, RuhIsik, .5f + .5f * Mathf.Sin(_t * 4));
            YereSer(Iz.Catlak, p.x, p.y, r * .9f, f.CageStart, Isikli(KlasIsik[KlasOlum], isik, .55f * g)); YereSer(Iz.Kale, p.x, p.y, r * 1.08f, 0, Isikli(KlasIsik[KlasOlum], isik, .9f * g), .6f);
            YerDaire(E, p.x, p.y, 0, r, Alfa(RuhIsik, .07f * g)); YerDaire(E, p.x, p.y, r - .3f, r + .1f, Alfa(Koyu, .5f * g)); YerDaire(E, p.x, p.y, r - .2f, r, Alfa(c, .9f * g));
        }

        // ------------------------------------------------------------------ ekran
        /// <summary>Kendi simgeleri gelene kadar öteki karakterlerin simgelerinden seçilenler: (karakter, satır). Sıra pasif, 1-4, iki ustalık.</summary>
        private static readonly (int Sutun, int Satir)[] KemikSimgeleri = { (1, 0), (3, 1), (4, 3), (2, 3), (1, 5), (5, 5), (4, 0) };

        private void KemikSimge(Rect k, int no)
        {
            (int sutun, int satir) = KemikSimgeleri[no]; Color eski = GUI.color; GUI.color = eski * new Color(.7f, .95f, 1);
            GUI.DrawTextureWithTexCoords(k, _c.BeceriSimge, new Rect((sutun + .02f) / 8f, 1 - (satir + .98f) / 8f, .96f / 8f, .96f / 8f)); GUI.color = eski;
        }

        private void KemikIpucu(List<(string, int, Color)> s, AbilitySettings a, double guc)
        {
            TraitSettings t = Benim.Trait; string V(double v) => Say(_sim.BoneDamage(Ben, v, guc)); string Y(double v) => "%" + Say(v * 100);
            if (a.Splinters > 0) s.Add(((a.Damage > 0 ? "Her biri " : "Değdiğine ") + a.Splinters + " kıymık saplar: " + Say(t.Splinter.Duration) + " sn kalır, en çok " + t.SplinterMax, 13, Kemik));
            BondSettings b = a.Bond; CageSettings c = a.Cage;
            if (b.Kind != BondKind.None)
            {
                s.Add(("Hasar " + V(b.Damage) + ", kıymık başına +" + V(b.DamagePerSplinter) + (b.Kind == BondKind.Rip ? "" : "; her " + Say(a.Interval) + " sn'de bir" + (b.Kind == BondKind.Drain ? ", " + Say(a.Strike) + " sn" : "")), 14, Color.white));
                s.Add(("Hasarın " + Y(b.Heal) + (b.HealPerSplinter > 0 ? "'u + kıymık başına " + Y(b.HealPerSplinter) + "'i" : "'ı") + " can olur; yaratıktan yarısı, taret ve yapıdan hiç", 13, Yesil));
                s.Add((Say(a.Range) + " m'den bağlanır" + (b.Kind == BondKind.Rip ? "" : ", " + Say(b.BreakRange) + " m'de kopar") + "; yalnız bağlanırken bloklanır", 13, Kagit));
            }
            if (c.Time <= 0) return;
            s.Add((Say(a.Radius) + " m, " + Say(c.Time) + " sn. İçeridekine saniyede " + V(c.Damage) + " hasar ve " + c.Splinters + " kıymık", 14, Color.white));
            s.Add(("Kenarı geçene " + V(c.EdgeDamage) + " hasar ve " + c.EdgeSplinters + " kıymık; dash korumaz", 13, Kemik)); s.Add(("Kapanırken kıymık başına " + V(c.CloseDamage) + " hasar", 13, Kemik));
        }
    }
}
