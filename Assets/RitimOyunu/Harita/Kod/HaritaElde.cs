using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Online.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Karakterin elindeki silah ve yerde duran eşya. Kareleri silahsız çizilen karakterde (KlasVeri.json, "el") silah her karede elin
    /// yerine takılır; öteki karakterlerin kendi silahı hâlâ karelerine çizilidir. Yeni silah için kod gerekmez: çizimi ve EsyaVeri.json
    /// satırı yeter (tutus: 0 tek el, 1 çift el, 2 sürüklenir; ek: fazladan açı; dik: hep dik durur). Oynanış kuralı içermez.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float HucreBoy = 205.7f, AyakCizgisi = 245.7f; // 256 piksellik hücrede karakterin boyu ve ayağının yeri
        private const float YerdenErisim = 3.2f, YerdeAralik = 2.2f;
        private GroundItems _yerde = new GroundItems();
        private readonly Dictionary<WeaponSettings, EsyaResmi> _silahResim = new Dictionary<WeaponSettings, EsyaResmi>();

        // ------------------------------------------------------------------ elde
        private EsyaResmi SilahResmi(WeaponSettings w)
        {
            if (w == null) return null; if (_silahResim.TryGetValue(w, out EsyaResmi r)) return r;
            int h = EsyaHucre(SilahId(w)); return _silahResim[w] = h < 0 ? null : _esyaResim[h];
        }

        /// <summary>Hareketin eldeki silaha uyan kareleri: tek el, çift el ya da sürükleyerek. Kare sayısı hepsinde aynıdır.</summary>
        private Hareket Tutus(int klas, Fighter f, string ad)
        {
            Dictionary<string, Hareket> a = _v.Ani[klas]; EsyaResmi r = f == null || f.IsWeaponAway || !_v.KlasAni[klas].ElVar ? null : SilahResmi(f.Weapon);
            if (r != null && r.tutus == 2 && a.TryGetValue(ad + "@surukle", out Hareket h)) return h;
            return r != null && r.tutus > 0 && a.TryGetValue(ad + "@cift", out h) ? h : a[ad];
        }

        private void KarakterEkle(DizAgi govde, DizAgi elde, int klas, Fighter f, string ad, int kare, float x, float y, float z, int yon, bool ters) =>
            HucreEkle(govde, elde, klas, f, Tutus(klas, f, ad).Yon(yon)[kare], ad, x, y, z, yon, ters, 0);

        /// <param name="f">null: dizide duran karakter, kendi silahıyla.</param>
        private void HucreEkle(DizAgi govde, DizAgi elde, int klas, Fighter f, int hucre, string ad, float x, float y, float z, int yon, bool ters, float egim)
        {
            KlasVeri k = _v.KlasAni[klas]; govde.Ekle(x, y, z, -KarakterBoy, hucre, 16, .0605f, ters, egim, k.satir);
            if (!k.ElVar || f != null && f.IsWeaponAway) return;
            ElVerisi e = k.el; EsyaResmi r = f == null ? null : SilahResmi(f.Weapon); if (f != null && f.Weapon != null && r == null) return;
            bool on = yon == 1, suruk = r != null && r.tutus == 2 && _v.Ani[klas].ContainsKey(ad + "@surukle");
            float boy = (r?.boy ?? e.kendi.boy) * HucreBoy * e.oran[hucre], tx = r?.tutx ?? e.kendi.tutx, ty = r?.tuty ?? e.kendi.tuty, aci;
            if (suruk) // ucu yerde, arkasında
            {
                float in_ = (AyakCizgisi - e.y[hucre]) * (yon == 0 ? 1 : on ? .8f : 1.1f) / (ty * boy * .97f);
                aci = 180 - Mathf.Acos(Mathf.Min(.97f, in_)) * Mathf.Rad2Deg; if (yon < 2) aci = -aci;
            }
            else aci = r == null ? e.aci[hucre] : r.dik ? 0 : e.aci[hucre] + (on ? -r.ek : r.ek);
            if (on) tx = 1 - tx; // önden bakınca aynalanır: balta ağzı dışarı bakar
            float c = Mathf.Cos(aci * Mathf.Deg2Rad), s = Mathf.Sin(aci * Mathf.Deg2Rad), yari = boy / 2; Vector2 ust = new Vector2(s, -c), sag = new Vector2(c, s);
            Vector2 orta = new Vector2(e.x[hucre], e.y[hucre]) + ust * ((ty - .5f) * boy) - sag * ((tx - .5f) * boy);
            Rect uv = r == null ? new Rect(e.kendi.hucre % 16 / 16f, 1 - (e.kendi.hucre / 16 + 1f) / k.satir, 1 / 16f, 1f / k.satir) : EsyaUv(EsyaHucre(r.id));
            (r == null ? govde : elde).EkleEl(x, y, z, -KarakterBoy, orta, sag * yari, ust * yari, on ? new Vector4(uv.xMax, uv.yMin, uv.xMin, uv.yMax) : new Vector4(uv.xMin, uv.yMin, uv.xMax, uv.yMax), e.kat[hucre], ters, egim);
            if (e.no[hucre] < 0 || e.kat[hucre] < 0) return;
            int n = e.yama + e.no[hucre], ic = n % 16; float en = 1 / 64f, yuk = 1f / (k.satir * 4), u = (n / 16 % 16 * 4 + ic % 4) * en, v = 1 - (n / 16 / 16 * 4 + ic / 4) * yuk; // parmaklar sapın önünde
            govde.EkleEl(x, y, z, -KarakterBoy, new Vector2(e.px[hucre], e.py[hucre]), new Vector2(32, 0), new Vector2(0, -32), new Vector4(u, v - yuk, u + en, v), 2, ters, egim);
        }

        // ------------------------------------------------------------------ yerde
        private void YereBirak(ItemSettings e)
        {
            if (Online) { OdaKomut(RoomAction.DropItem, _esyaAyar.Encode(e)); Mesaj(e.Name + " yere bırakıldı, herkes alabilir", 2); Cal(_sesTik, .7f); return; } // odada yerdeki eşya ortaktır
            float x = _x + _dx * 1.6f, y = _y + _dy * 1.6f; if (!_v.Gecer(x, y)) { x = _x; y = _y; }
            _yerde.Drop(e, x, y, YerdeAralik, (a, b) => _v.Gecer((float)a, (float)b)); Mesaj(e.Name + " yere bırakıldı", 2); Cal(_sesTik, .7f);
        }

        private GroundItem YakinEsya() => Olu ? null : _yerde.Nearest(_x, _y, YerdenErisim);

        private bool YerdenAl()
        {
            GroundItem g = YakinEsya(); if (g == null) return false;
            bool el = !Benim.IsWeaponAway && !Benim.IsSwapping && Benim.Phase == FighterPhase.Free; // hamle sürerken eldeki değişmez
            if (!_esya.PickUp(Ben, el ? Benim.Hand : -1, g.Item, out bool elde)) { Mesaj("Çantan dolu", 2); return true; }
            _yerde.Remove(g); if (elde) ElleriVer(); Mesaj(g.Item.Name + (elde ? " eline alındı" : " çantana girdi"), 2); Cal(_sesTik, .8f); return true;
        }

        private void YerdekiCiz(IzAgi E, Vector3 sag, Vector3 ust, float isik)
        {
            GroundItem yakin = YakinEsya();
            foreach (GroundItem g in _yerde.Items)
            {
                float x = (float)g.X, y = (float)g.Y; if (Mathf.Abs(x - _x) > 70 || Mathf.Abs(y - _y) > 70 || !Gorur(x, y)) continue;
                int h = EsyaHucre(g.Item.Id); float yari = h < 0 ? 1 : Mathf.Max(.75f, _esyaResim[h].boy * KarakterBoy * HucreBoy / 256 * .5f);
                YerDaire(E, x, y, 0, .8f, new Color(0, 0, 0, .2f));
                if (g == yakin) YerDaire(E, x, y, .95f, 1.08f, Alfa(Altin, .75f + .2f * Mathf.Sin(_t * 5))); // F bunu alır
                EsyaCiz(g.Item.Id, Dunya(x, y, _v.Yukseklik(x, y) + .45f), sag * .93f + ust * .37f, yari, isik); // yatık durur
            }
        }
    }
}
