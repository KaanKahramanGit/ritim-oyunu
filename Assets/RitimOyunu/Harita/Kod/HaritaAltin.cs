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
    /// Altın ve yataklar: haritadaki noktalardan F ile toplanır, sınırlı yataklardan elle ya da bina ve conveyor ile çıkar,
    /// ölenin üstünden altın düşer.
    /// Beklemekle artmaz. Üstünde taşıdığın ölünce düşer, ana binaya bıraktığın güvendedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const uint MadenTohumu = 20270101; // harita sabitken madenler de hep aynı yerde
        private GoldSettings _altinAyar; private int _altinNo, _rakipAltin;

        /// <summary>Madenleri seçer, haritaya engel ve görüntü olarak ekler. Haritadaki her şey eklendikten sonra çağrılır.</summary>
        private GoldMines MadenKur(GroundMap zemin, WalkMap yol)
        {
            var ayar = Resources.Load<GoldTuning>("Harita/AltinAyarlari"); if (!ayar) Debug.LogError("Harita/AltinAyarlari bulunamadı, varsayılan sayılar kullanılıyor");
            _altinAyar = ayar ? ayar.Gold : new GoldSettings(); _altinNo = TurNo("altin"); _rakipAltin = _altinAyar.RivalGold;
            foreach (Kaynak k in _v.Kaynaklar) if (k.tur == _altinNo) k.ver = _altinAyar.NodeGold;
            var m = new GoldMines(zemin, yol, System.Array.ConvertAll(_v.Bazlar, b => new GridPoint(b.x, b.y)), _altinAyar, MadenTohumu);
            int n = _v.Kaynaklar.Length; System.Array.Resize(ref _v.Kaynaklar, n + m.All.Count + m.Companions.Count);
            foreach (GoldMine g in m.Deposits)
            {
                Kaynak k = _v.Kaynaklar[n++] = new Kaynak { t = KaynakId(g.Ore.Resource), tur = TurNo(KaynakId(g.Ore.Resource)), x = (float)g.X, y = (float)g.Y, r = 3, Maden = g, yer = MadenParca };
                k.mik = k.max = k.yer.Length; zemin.AddObstacle(g.X, g.Y, GoldMines.Radius);
                for (int i = 0; i < k.yer.Length; i++) { Vector3 e = KaynakEngel(k, i); yol.AddObstacle(e.x, e.y, e.z); }
            }
            return m;
        }

        /// <summary>Büyük bir altın kayası ve çevresindekiler. Maden azaldıkça sondakinden başlayarak boşalırlar.</summary>
        private static readonly KaynakParca[] MadenParca =
        {
            new KaynakParca { a = 0, b = -.3f, s = 2.1f }, new KaynakParca { a = -1.25f, b = .75f, s = 1.25f, f = true },
            new KaynakParca { a = 1.3f, b = .7f, s = 1.35f }, new KaynakParca { a = .1f, b = 1.35f, s = 1 }
        };

        /// <summary>Madenlerin haritadaki görüntüsü içindeki altını izler.</summary>
        private void MadenIzle()
        {
            foreach (Kaynak k in _v.Kaynaklar) if (k.Maden != null) k.mik = Mathf.CeilToInt(k.max * (float)k.Maden.Ore.Left / k.Maden.Ore.Total);
        }

        // ------------------------------------------------------------------ ana binaya bırakma
        private static readonly Resource[] Birikenler = { Resource.Gold, Resource.Wood, Resource.Stone };
        private bool AltinBirakilir
        {
            get
            {
                if (Online || Olu || Koyum == null || !Koyum.Main.IsDone || KoyUzak(_x, _y) >= _altinAyar.DepositReach) return false;
                foreach (Resource r in Birikenler) if (_canta[TurNo(KaynakId(r))] > 0 && !Koyum.Town.IsFull(r)) return true;
                return false;
            }
        }

        /// <summary>Üstündeki altın, odun ve taşı ana binaya bırakır; depoya sığmayan üstünde kalır.</summary>
        private void AltinBirak()
        {
            string s = "";
            foreach (Resource r in Birikenler)
            {
                int no = TurNo(KaynakId(r)), n = Koyum.Town.Deposit(r, _canta[no]); _canta[no] -= n;
                if (n > 0) s += (s.Length > 0 ? ", " : "") + n + " " + _v.Turler[no].ad.ToLowerInvariant();
            }
            Mesaj(s + " ana binada, artık güvende", 3); Cal(_sesSavustur, .5f);
        }

        /// <summary>Köy varken güvendeki altın, odun ve taşın tek yeri ana binadır; depodaki oraya geçer.</summary>
        private void KoyAltini()
        {
            if (Koyum == null) return;
            foreach (Resource r in Birikenler) { int no = TurNo(KaynakId(r)); Koyum.Town.Deposit(r, _depo[no], true); _depo[no] = 0; }
        }

        private string DepoListe()
        {
            if (Koyum == null) return Liste(_depo);
            var d = (int[])_depo.Clone(); foreach (Resource r in Birikenler) d[TurNo(KaynakId(r))] += Koyum.Town.StockOf(r); return Liste(d);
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
            _savas.DropGold(_rakipAltin, _rakip.X, _rakip.Y); _rakipAltin = 0;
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
