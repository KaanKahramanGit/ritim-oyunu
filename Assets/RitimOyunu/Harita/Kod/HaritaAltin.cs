using RitimOyunu.Game.Koy.Client;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Yerdeki altın: yaratıktan, boss'tan, sandıktan ve ölen oyuncudan düşer, üstünden geçen alır. Üstünde en çok GoldLimit taşınır,
    /// sığmayan yerde kalır. Yataktan kazma HaritaBase.cs'de, maden binası HaritaMaden.cs'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private GoldSettings _altinAyar; private int _altinNo, _rakipAltin;

        private void AltinKur()
        {
            var ayar = Resources.Load<GoldTuning>("Harita/AltinAyarlari"); if (!ayar) Debug.LogError("Harita/AltinAyarlari bulunamadı, varsayılan sayılar kullanılıyor");
            _altinAyar = ayar ? ayar.Gold : new GoldSettings(); _altinNo = TurNo("altin"); _rakipAltin = _altinAyar.RivalGold;
        }

        // ------------------------------------------------------------------ düşen altın
        /// <summary>Ölen, üstündeki altının hepsini düşürür. Odada yere oda sahibi bırakır.</summary>
        private void AltinDusur()
        {
            if (!Benim.IsAlive && _canta[_altinNo] > 0)
            {
                int n = _canta[_altinNo]; _canta[_altinNo] = 0; OdaKomut(RoomAction.DropGold, n);
                Mesaj("Üstündeki " + n + " altın yere düştü", 5);
            }
            if (Online || _rakipAltin <= 0 || Rakibim.IsAlive) return;
            _savaslar.Orbs.DropGold(_rakipAltin, _rakip.X, _rakip.Y); _rakipAltin = 0;
        }

        private Vector2 RakipYer(int kim) { foreach (Rakip r in _otekiler) if (r.Id == kim) return new Vector2(r.X, r.Y); return new Vector2(_x, _y); }

        private void AltinAlindi(CampEvent o, bool benim, float ses)
        {
            if (benim) { _canta[_altinNo] += o.Value; _sayilar.Add(new Sayi { X = _x, Y = _y, H = _h + KarakterBoy, Yazi = "+" + o.Value + " altın", Renk = AltinPara, Boy = 20 }); }
            if (!Gorur(o.X, o.Y)) return;
            HalkaEkle(o.X, o.Y, .3f, 1.8f, .35f, .4f, AltinPara); FilmOynat(Film.Kivilcim, o.X, o.Y, 1.6f, .45f, AltinAk); Cal(_sesSavustur, ses * .5f);
        }

        private static readonly Color AltinPara = new Color(.98f, .74f, .16f), AltinKoyu = new Color(.36f, .20f, .05f), AltinIsik = new Color(1, .93f, .55f);

        /// <summary>Yerde duran paralar. Tecrübe topu havada döner, altın yerde yığılıdır.</summary>
        private void AltinCiz(IzAgi E, XpOrb t, Vector3 sag, Vector3 ust)
        {
            int n = Mathf.Clamp(2 + t.Amount / 6, 2, 7); float par = Mathf.Repeat(_t * .7f + t.Id * .37f, 1);
            YerDaire(E, t.X, t.Y, 0, 1.3f + n * .08f, Alfa(AltinPara, .16f));
            for (int i = 0; i < n; i++)
            {
                float q = t.Id * 1.3f + i * 2.4f, r = i == 0 ? 0 : .28f + .09f * i, x = t.X + Mathf.Cos(q) * r, y = t.Y + Mathf.Sin(q) * r * .7f;
                Vector3 o = Dunya(x, y, _v.Yukseklik(x, y) + .34f + (i % 3) * .1f); Vector3 yat = ust * .72f;
                E.Daire(o - ust * .07f, sag, yat, .44f, AltinKoyu, 12); E.Daire(o, sag, yat, .38f, AltinPara, 12); E.Daire(o + ust * .02f, sag, yat, .24f, AltinIsik, 10); E.Daire(o + ust * .02f, sag, yat, .18f, AltinPara, 10);
            }
            Vector3 tepe = Dunya(t.X, t.Y, _v.Yukseklik(t.X, t.Y) + .9f + par * .6f); E.Daire(tepe, sag, ust, .1f * Mathf.Sin(par * Mathf.PI), AltinIsik, 6);
        }
    }
}
