using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>Her karakterin kendi saldırısı: yakın vuruşlar, ok, büyü topu, davul dalgası, zehir şişesi, çekiç darbesi.</summary>
    public sealed partial class HaritaOyun
    {
        private enum MermiTur { Ok, Buyu, Sise, Bicak }
        private sealed class Mermi { public MermiTur Tur; public int Sahip; public bool Agir; public float X, Y, H, Dx, Dy, Hiz, Yol, Menzil, H0; public AbilitySettings Beceri; public double Guc; public Color Renk; public HashSet<int> Vurulan; }
        private sealed class Halka { public float X, Y, R0, R1, T, Sure, Kal; public Color Renk; }
        private sealed class Bulut { public int Sahip; public bool Agir; public float X, Y, T, Sonraki, Yaricap, Sure; public double Kor; }

        private float _nisan = 9;
        private readonly List<Mermi> _mermi = new List<Mermi>();
        private readonly List<Halka> _halka = new List<Halka>();
        private readonly List<Bulut> _bulut = new List<Bulut>();

        private static readonly Color Koyu = new Color(.09f, .07f, .055f), Turkuaz = new Color(.36f, .88f, .82f), Zehir = new Color(.66f, .74f, .16f), Toprak = new Color(.62f, .5f, .33f), Davul = new Color(.93f, .62f, .34f);
        private static Color Alfa(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Vuranın hamle yönündeki koninin içindekilere vurur (cos: koninin genişliği).</summary>
        private void Savur(int kim, float menzil, float cos, float sure, double hasar, DamageType tur = DamageType.Melee, AbilitySettings beceri = null, double guc = 1)
        {
            Vector2 y = Yeri(kim), on = Yonu(_sim.Fighters[kim].ActionDirection); if (beceri != null) CikisYeri(kim, out y, out on, out _, out _);
            foreach (Yaratik m in _v.Yaratiklar)
            {
                if (!m.Var) continue;
                float a = m.x - y.x, b = m.y - y.y, d = Mathf.Max(.001f, Uz(a, b)), e = (a * on.x + b * on.y) / d;
                if (d < menzil + m.Govde && (e > cos || d < 1.6f)) { if (beceri != null) Vur(m, a, b, sure, hasar, kim, tur, beceri, guc); else YaratigaVur(kim, m, a, b, sure); }
            }
            bool Degdi(float x, float z, float r) { float a = x - y.x, b = z - y.y, d = Mathf.Max(.001f, Uz(a, b)); return d < menzil + r && ((a * on.x + b * on.y) / d > cos || d < r + 1); }
            KutuKir(kim, Degdi); TaretVur(kim, hasar, Degdi, null, beceri == null);
        }

        /// <summary>Yetenek ağacının ve süren etkilerin çarpanları; yaratıklara vururken de geçerlidir.</summary>
        private FighterStats Guc(int kim) => _sim.Fighters[kim].Stats;
        private double ElHasari(int kim) => _sim.StrikeDamage(kim);

        private void Patlat(float x, float y, float r, float sure, double hasar, int sahip = Ben, DamageType tur = DamageType.Melee, AbilitySettings beceri = null, double guc = 1)
        {
            foreach (Yaratik m in _v.Yaratiklar) { float a = m.x - x, b = m.y - y; if (m.Var && Uz(a, b) < r + m.Govde) Vur(m, a, b, sure, hasar, sahip, tur, beceri, guc); }
            KutuKir(sahip, (X, Y, R) => Uz(X - x, Y - y) < r + R); TaretVur(sahip, hasar, (X, Y, R) => Uz(X - x, Y - y) < r + R, null, beceri == null);
        }

        private void HalkaEkle(float x, float y, float r0, float r1, float sure, float kal, Color renk, float gecikme = 0) =>
            _halka.Add(new Halka { X = x, Y = y, R0 = r0, R1 = r1, Sure = sure, Kal = kal, Renk = renk, T = -gecikme });

        private void At(int kim, MermiTur t, float ileri, float yuk, float hiz, float menzil)
        {
            Fighter f = _sim.Fighters[kim]; Vector2 y = Yeri(kim), on = Yonu(f.ActionDirection); float h = _v.Yukseklik(y.x, y.y) + yuk;
            _mermi.Add(new Mermi { Tur = t, Sahip = kim, Agir = f.IsHeavy, X = y.x + on.x * ileri, Y = y.y + on.y * ileri, H = h, H0 = h, Dx = on.x, Dy = on.y, Hiz = hiz, Menzil = menzil });
        }

        private void BulutEkle(int sahip, bool agir, float x, float y)
        {
            CombatSettings a = dovusAyari.Combat; float r = (float)(agir ? a.HeavyPoison : a.Poison).Radius * Olcek * Alan(sahip);
            _bulut.Add(new Bulut { Sahip = sahip, Agir = agir, X = x, Y = y, Yaricap = r, Sure = (float)(agir ? a.HeavyPoisonTime : a.PoisonTime) });
            HalkaEkle(x, y, .3f, r * 1.07f, .3f, .6f, Zehir);
        }

        /// <summary>Saldırı animasyonunun vurduğu an.</summary>
        private void Vurus(int kim)
        {
            Fighter f = _sim.Fighters[kim]; Vector2 y = Yeri(kim), on = Yonu(f.ActionDirection);
            if (f.Weapon != null) { SilahVurus(kim); return; }
            float ox = y.x + on.x * 2.7f, oy = y.y + on.y * 2.7f; bool agir = f.IsHeavy; CombatSettings ayar = dovusAyari.Combat;
            switch (Benzer(KlasOf(kim)))
            {
                case 0: Savur(kim, 4.8f, .17f, .22f, ElHasari(kim)); break;
                case 1: Savur(kim, 4.5f, .3f, .34f, ElHasari(kim)); HalkaEkle(ox, oy, .4f, 2.4f, .3f, .5f, Toprak); break;
                case 2: Savur(kim, 3.9f, .2f, .15f, ElHasari(kim)); break;
                case 3: At(kim, MermiTur.Ok, 1.3f, 2.9f, 46, 30); break;
                case 4: At(kim, MermiTur.Buyu, 2.1f, 2.5f, 25, 22); break;
                case 5:
                    float R = (float)(agir ? ayar.HeavyDrum : ayar.Drum).Radius * Olcek * Alan(kim); // davul dalgası her yöne gider
                    Patlat(y.x, y.y, R, .3f, (agir ? ayar.HeavyDrum : ayar.Drum).Damage * Guc(kim).SpellDamage, kim, DamageType.Spell); AlanVur(agir ? RangedKind.HeavyDrum : RangedKind.Drum, kim, y.x, y.y, R / Olcek);
                    HalkaEkle(y.x, y.y, .8f, R * 1.04f, .42f, .8f, Davul); HalkaEkle(y.x, y.y, .6f, R * .86f, .42f, .5f, Davul, .1f); HalkaEkle(y.x, y.y, .5f, R * .67f, .42f, .35f, Davul, .2f);
                    break;
                case 6 when agir: // şişeyi atmaz, gazı önüne boşaltır
                    float u = (float)ayar.HeavyPoisonDistance * Olcek; BulutEkle(kim, true, y.x + on.x * u, y.y + on.y * u); break;
                case 6: At(kim, MermiTur.Sise, 1.2f, 2.6f, 17, Mathf.Clamp((float)f.AimDistance * Olcek, 4, 11)); break;
                case 7: Patlat(ox, oy, 3.6f, .32f, ElHasari(kim), kim); HalkaEkle(ox, oy, .4f, 3.6f, .34f, .8f, Toprak); HalkaEkle(ox, oy, .3f, 2.6f, .34f, .5f, Toprak, .07f); break;
            }
        }

        private void SaldiriIlerle()
        {
            for (int i = _mermi.Count - 1; i >= 0; i--)
            {
                Mermi m = _mermi[i]; bool bitti = false; int adim = Mathf.Max(1, Mathf.CeilToInt(m.Hiz * _dt / .5f));
                for (int k = 0; k < adim && !bitti; k++)
                {
                    float d = m.Hiz * _dt / adim; m.X += m.Dx * d; m.Y += m.Dy * d; m.Yol += d;
                    float zemin = _v.Yukseklik(m.X, m.Y);
                    if (m.Tur == MermiTur.Sise)
                    {
                        float f = Mathf.Clamp01(m.Yol / m.Menzil); m.H = Mathf.Lerp(m.H0, zemin + .3f, f) + Mathf.Sin(f * Mathf.PI) * m.Menzil * .22f;
                        bitti = f >= 1; continue; // şişe yaylı uçar, engelin üstünden geçer
                    }
                    m.H = Mathf.Max(m.H, zemin + 1.1f);
                    bitti = m.Yol >= m.Menzil || zemin > m.H0 + 2.5f;
                    if (m.Yol > 1) foreach (int e in _v.Engeller(m.X, m.Y)) { Vector4 q = _v.Engel(e); if (q.w > .5f && Uz(m.X - q.x, m.Y - q.y) < q.z) { bitti = true; break; } }
                    if (KampaCarpti(m) || YapiyaCarpti(m)) { bitti = true; break; }
                    int kim = MermiDegdi(m);
                    if (kim >= 0 && m.Beceri != null) { bitti = BeceriDegdi(m, kim); continue; }
                    if (kim >= 0) { if (m.Tur == MermiTur.Ok) UzakVur(m.Agir ? RangedKind.HeavyArrow : RangedKind.Arrow, m.Sahip, kim, m.X - m.Dx * 3, m.Y - m.Dy * 3); bitti = true; }
                    float pay = .3f + (DegmePayi(m) - (float)dovusAyari.Combat.BlastTouch) * Olcek;
                    foreach (Yaratik y in _v.Yaratiklar)
                        if (y.Var && Uz(m.X - y.x, m.Y - y.y) < y.Govde * 1.2f + pay)
                        {
                            if (m.Beceri != null) { if (m.Vurulan.Contains(~y.C.Id)) continue; bitti = BeceriYaratigaDegdi(m, y); break; }
                            if (m.Tur == MermiTur.Ok) Vur(y, m.Dx, m.Dy, .2f, (m.Agir ? dovusAyari.Combat.HeavyArrow : dovusAyari.Combat.Arrow).Damage * Guc(m.Sahip).ProjectileDamage, m.Sahip, DamageType.Projectile);
                            bitti = true; break;
                        }
                    if (!bitti && TaretDegdi(m, pay) is Turret t)
                    {
                        if (m.Beceri == null) { if (m.Tur == MermiTur.Ok && !Misafir) { double ok = (m.Agir ? dovusAyari.Combat.HeavyArrow : dovusAyari.Combat.Arrow).Damage * Guc(m.Sahip).ProjectileDamage; _sim.Dealt(m.Sahip, t.TargetId, ok, null); _taret.Hurt(t, ok); } bitti = true; }
                        else { m.Vurulan.Add(t.TargetId); bitti = m.Beceri.Radius > 0 || !m.Beceri.Pierce; if (m.Beceri.Radius <= 0 && !Misafir) { if (m.Beceri.Splinters > 0) _sim.Dealt(m.Sahip, t.TargetId, 0, m.Beceri); _taret.Hurt(t, _sim.AbilityDamage(m.Sahip, m.Beceri, m.Guc)); } }
                    }
                }
                if (!bitti) continue;
                _mermi.RemoveAt(i);
                if (m.Beceri != null && m.Beceri.Radius > 0) { BeceriPatladi(m); continue; }
                if (m.Beceri != null && !m.Beceri.BlastsAtEnd) { _toz.Add(new Vector3(m.X, m.Y, 0)); continue; } // patlamayan yetenek mermisi temel saldırı gibi patlamaz
                if (m.Tur == MermiTur.Ok || m.Tur == MermiTur.Bicak) _toz.Add(new Vector3(m.X, m.Y, 0));
                else if (m.Tur == MermiTur.Buyu) 
                {
                    float R = (float)(m.Agir ? dovusAyari.Combat.HeavyMagic : dovusAyari.Combat.Magic).Radius * Olcek * Alan(m.Sahip);
                    Patlat(m.X, m.Y, R, .26f, (m.Agir ? dovusAyari.Combat.HeavyMagic : dovusAyari.Combat.Magic).Damage * Guc(m.Sahip).SpellDamage, m.Sahip, DamageType.Spell); AlanVur(m.Agir ? RangedKind.HeavyMagic : RangedKind.Magic, m.Sahip, m.X - m.Dx * .5f, m.Y - m.Dy * .5f, R / Olcek);
                    HalkaEkle(m.X, m.Y, .3f, R * 1.02f, .36f, .8f, Turkuaz); HalkaEkle(m.X, m.Y, .2f, R * .7f, .36f, .5f, Color.white, .05f);
                }
                else BulutEkle(m.Sahip, false, m.X, m.Y);
            }
            for (int i = _halka.Count - 1; i >= 0; i--) { _halka[i].T += _dt; if (_halka[i].T >= _halka[i].Sure) _halka.RemoveAt(i); }
            for (int i = _bulut.Count - 1; i >= 0; i--)
            {
                Bulut b = _bulut[i]; b.T += _dt;
                if (b.Kor > 0) { KorYak(b); if (b.T > b.Sure) _bulut.RemoveAt(i); continue; }
                if (b.T >= b.Sonraki) { b.Sonraki += (float)dovusAyari.Combat.PoisonInterval; Patlat(b.X, b.Y, b.Yaricap, .08f, (b.Agir ? dovusAyari.Combat.HeavyPoison : dovusAyari.Combat.Poison).Damage * Guc(b.Sahip).PoisonDamage, b.Sahip, DamageType.Poison); GazZehri(b); AlanVur(b.Agir ? RangedKind.HeavyPoison : RangedKind.Poison, b.Sahip, b.X, b.Y, b.Yaricap / Olcek); }
                if (b.T > b.Sure) _bulut.RemoveAt(i);
            }
            BeceriIlerle();
        }

        // ---- çizim ----
        private readonly List<Vector3> _ha = new List<Vector3>(), _hb = new List<Vector3>();
        private void EfektDiz()
        {
            IzAgi E = _c.Efekt; E.Basla(); _c.Resimli.Basla(); _c.ResimliEk.Basla(); _c.Kollar.Basla(); _c.Esyali.Basla(); Transform k = kamera.transform; Vector3 sag = k.right, ust = k.up;
            float isik = Mathf.Lerp(1, .38f, Mathf.Clamp01((_gece - .3f) / .7f)); // ok ve şişe geceye uyar, büyü parlar
            Color L(Color c, float a = 1) => new Color(c.r * isik, c.g * isik, c.b * isik, a);

            foreach (Halka h in _halka)
            {
                if (h.T <= 0) continue;
                float p = h.T / h.Sure, r = Mathf.Lerp(h.R0, h.R1, 1 - (1 - p) * (1 - p)), kal = h.Kal * (1 - p * .6f), a = (1 - p) * .85f;
                void Cember(float dis, float ic, Color c)
                {
                    _ha.Clear(); _hb.Clear();
                    for (int i = 0; i <= 56; i++)
                    {
                        float q = i * Mathf.PI / 28, dl = 1 + .012f * Mathf.Sin(q * 5 + h.X), cx = Mathf.Cos(q), cy = Mathf.Sin(q);
                        float x1 = h.X + cx * dis * dl, y1 = h.Y + cy * dis * dl, x2 = h.X + cx * ic * dl, y2 = h.Y + cy * ic * dl;
                        _ha.Add(Dunya(x1, y1, _v.Yukseklik(x1, y1) + .3f)); _hb.Add(Dunya(x2, y2, _v.Yukseklik(x2, y2) + .3f));
                    }
                    E.Serit(_ha, _hb, c);
                }
                Cember(r + .07f, Mathf.Max(0, r - kal - .07f), Alfa(Koyu, a * .8f)); Cember(r, Mathf.Max(0, r - kal), Alfa(h.Renk, a)); Cember(r, Mathf.Max(0, r - kal * .4f), Alfa(Color.Lerp(h.Renk, Color.white, .5f), a));
            }
            foreach (Bulut b in _bulut)
            {
                float g = Mathf.Min(1, b.T * 4) * Mathf.Clamp01((b.Sure - b.T) * 1.2f), genis = b.Yaricap / 2.6f;
                if (b.Kor > 0) { KorCiz(E, b, g, sag, ust); continue; }
                for (int i = 0; i < 11; i++)
                {
                    float q = i * 2.4f, r = Mathf.Sqrt(i / 11f) * 2.3f * genis, x = b.X + Mathf.Cos(q + b.T * .5f) * r, y = b.Y + Mathf.Sin(q + b.T * .5f) * r * .8f, s = (1.05f + .3f * Mathf.Sin(b.T * 2 + i)) * Mathf.Min(1, .4f + b.T * 3) * genis;
                    Vector3 o = Dunya(x, y, _v.Yukseklik(x, y) + .7f + .25f * Mathf.Sin(b.T * 1.7f + i * 1.3f));
                    E.Daire(o, sag, ust, s, L(Alfa(new Color(.36f, .42f, .1f), 1), .30f * g)); E.Daire(o + ust * .18f - sag * .12f, sag, ust, s * .66f, L(Zehir, .34f * g));
                }
            }
            foreach (Mermi m in _mermi)
            {
                float geri = m.Hiz * (1 - (float)_dunyaSaati.Blend) / RitimOyunu.Game.Sim.WorldClock.TicksPerSecond; // mermi tikte ilerler, arası yumuşatılır
                Vector3 o = Dunya(m.X - m.Dx * geri, m.Y - m.Dy * geri, m.H), d = Dunya(m.Dx, m.Dy, 0), y = Vector3.Cross(d, k.forward).normalized;
                if (m.Beceri != null) BeceriMermi(m, o, d, isik);
                else if (m.Tur == MermiTur.Ok)
                {
                    Vector3 on = o + d * .7f, ark = o - d * 1.1f;
                    void Cubuk(Vector3 a, Vector3 b, float w, Color c) => E.Dortgen(a + y * w, b + y * w, b - y * w, a - y * w, c);
                    Cubuk(ark - d * .05f, on, .11f, L(Koyu)); Cubuk(ark, on, .055f, L(new Color(.62f, .45f, .28f)));
                    E.Dortgen(on - d * .05f + y * .22f, on + d * .62f, on + d * .62f, on - d * .05f - y * .22f, L(Koyu)); E.Dortgen(on + y * .13f, on + d * .45f, on + d * .45f, on - y * .13f, L(new Color(.78f, .76f, .72f)));
                    foreach (int s in new[] { -1, 1 }) { E.Dortgen(ark - d * .08f, ark + d * .5f, ark + d * .3f + y * s * .26f, ark - d * .3f + y * s * .26f, L(Koyu)); E.Dortgen(ark, ark + d * .42f, ark + d * .25f + y * s * .2f, ark - d * .2f + y * s * .2f, L(new Color(.85f, .76f, .58f))); }
                    Cubuk(ark - d * 1.8f, ark, .04f, new Color(1, .95f, .8f, .25f));
                }
                else if (m.Tur == MermiTur.Buyu && KlasOf(m.Sahip) == KlasKahin) EkMermi(EkResim.KanOku, o, d, m.Agir ? 2.3f : 1.6f, Mathf.Lerp(isik, 1, .5f));
                else if (m.Tur == MermiTur.Buyu)
                {
                    for (int i = 6; i > 0; i--) E.Daire(o - d * i * .32f + ust * .1f * Mathf.Sin(m.Yol * 3 + i), sag, ust, .5f - i * .06f, Alfa(Turkuaz, .30f - i * .035f));
                    float n = (1 + .12f * Mathf.Sin(m.Yol * 4)) * (m.Agir ? 1.7f : 1);
                    E.Daire(o, sag, ust, 1.15f * n, Alfa(Turkuaz, .16f)); E.Daire(o, sag, ust, .8f * n, Alfa(Turkuaz, .24f)); E.Daire(o, sag, ust, .53f, Koyu); E.Daire(o, sag, ust, .46f, new Color(.2f, .62f, .6f)); E.Daire(o + ust * .06f, sag, ust, .34f, Turkuaz); E.Daire(o + ust * .12f - sag * .08f, sag, ust, .15f, Color.white);
                }
                else
                {
                    float a = -m.Yol * 1.3f; Vector3 u = ust * Mathf.Cos(a) + sag * Mathf.Sin(a), s = sag * Mathf.Cos(a) - ust * Mathf.Sin(a);
                    void Kutu3(float w, float h0, float h1, Color c) => E.Dortgen(o + u * h0 - s * w, o + u * h1 - s * w, o + u * h1 + s * w, o + u * h0 + s * w, c);
                    Kutu3(.17f, .2f, .68f, L(Koyu)); E.Daire(o, sag, ust, .42f, L(Koyu)); Kutu3(.1f, .2f, .5f, L(new Color(.75f, .78f, .6f))); Kutu3(.12f, .5f, .62f, L(new Color(.5f, .33f, .2f)));
                    E.Daire(o, sag, ust, .34f, L(Zehir)); E.Daire(o + ust * .08f - sag * .1f, sag, ust, .11f, L(new Color(.95f, .97f, .7f)));
                }
            }
            BeceriDiz(E, sag, ust, isik); TaretEfekt(E, sag, ust, isik); EsyaEfekt(E, sag, ust, isik); SilahEfekt(E, sag, ust, isik);
            YaratikEfekt(E, sag, ust, isik); SavasEfekt(E, sag, ust, isik); BossEfekt(E, sag); AgacEfekt(E, sag, ust, isik);
            E.Bitir(); _c.Resimli.Bitir(); _c.ResimliEk.Bitir(); _c.Kollar.Bitir(); _c.Esyali.Bitir();
        }
    }
}
