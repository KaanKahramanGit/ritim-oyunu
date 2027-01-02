using System;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Online.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Maden binası haritada: bitmiş base'i olan takım altın yatağının üstüne kurar, çıkan altın binanın içinde birikir ve F ile
    /// gidip alınır. Base düşerse maden işlemeyi sürdürür ve herkese açılır. Kural Game/Koy/Sim/Mine.cs'dedir. Çizim geçicidir: haritanın kulübesi kullanılır.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float MadenUzak = 6, MadenOnu = 1.6f; // alma ve kurma uzaklığı; kulübe yatağın bu kadar arkasında durur

        private Mines _madenler;

        private bool BaseBitti => Koyum != null && Koyum.Main.IsDone;
        /// <summary>Base benim takımımın; düşmanı değilim.</summary>
        private bool BaseBizim => Koyum != null && (_baseSahip == Ben || !BaseDusmani(Ben));
        private bool BaseBeni(int kim) => Koyum != null && (kim == _baseSahip || !BaseDusmani(kim));

        private int KaynakNo(Kaynak k) => Array.IndexOf(_v.Kaynaklar, k);
        private Kaynak KaynakBul(int no) => no >= 0 && no < _v.Kaynaklar.Length ? _v.Kaynaklar[no] : null;

        private void MadenAdim()
        {
            if (!Misafir) _madenler.Tick(Gucum == null ? 1 : Gucum.Scale(Game.Skill.Sim.SkillStat.CraftSpeed) * Guc(Ben).CraftRate);
            foreach (Mine m in _madenler.All) { Kaynak k = _v.Kaynaklar[m.Node]; k.mik = k.Yatak.Pieces(k.max); }
        }

        private Mine MadenYakin()
        {
            if (Olu || Koyum != null && !BaseBizim) return null; Mine en = null; float d = MadenUzak;
            foreach (Mine m in _madenler.All) { Kaynak k = _v.Kaynaklar[m.Node]; float u = Uz(k.x - _x, k.y - _y); if (m.IsDone && m.Stored > 0 && u < d) { d = u; en = m; } }
            return en;
        }

        private void MadenAl(Mine m)
        {
            int yer = AltinSiniri - _canta[_altinNo]; _toplaAn = _t;
            if (yer <= 0) { Mesaj("En çok " + AltinSiniri + " altın taşıyabilirsin, base’ine bırak", 2.5f); return; }
            OdaKomut(RoomAction.TakeMine, m.Node, yer);
        }

        /// <summary>Yanındaki, maden kurulabilecek yatak.</summary>
        private Kaynak MadenYeri()
        {
            if (Olu || !BaseBitti || !BaseBizim) return null; Kaynak en = null; float d = MadenUzak;
            foreach (Kaynak k in _v.Kaynaklar) { if (k.Yatak == null || k.Yatak.Left <= 0) continue; float u = Uz(k.x - _x, k.y - _y); if (u < d) { d = u; en = k; } }
            return en != null && _madenler.At(KaynakNo(en)) == null ? en : null;
        }

        private void MadenKur(Kaynak k)
        {
            if (k == null) return;
            if (Varim(TurNo("odun")) < _baseAyar.MineWood || Varim(TurNo("tas")) < _baseAyar.MineStone) { Mesaj("Maden binası " + _baseAyar.MineWood + " odun, " + _baseAyar.MineStone + " taş ister", 3); return; }
            BedeliUzat(_baseAyar.MineWood, _baseAyar.MineStone, 0); OdaKomut(RoomAction.BuildMine, KaynakNo(k));
        }

        // ------------------------------------------------------------------ görüntü
        private void MadenCanli(DizAgi O)
        {
            foreach (Mine m in _madenler.All)
            {
                Kaynak k = _v.Kaynaklar[m.Node]; float x = k.x, y = k.y - MadenOnu; if (Uz(x - _x, y - _y) > 100 || !Gorur(x, y)) continue;
                Ekle(O, "kulube", x, y, _v.Yukseklik(x, y), -7 * (.4f + .6f * (float)m.Progress), false);
                if (m.Stored > 0) Ekle(O, "altin", x + 2.4f, y + 1.4f, _v.Yukseklik(x + 2.4f, y + 1.4f), -(1 + .8f * m.Stored / _baseAyar.MineStore), false);
            }
        }

        private void MadenArayuz()
        {
            foreach (Mine m in _madenler.All)
            {
                Kaynak k = _v.Kaynaklar[m.Node]; if (Uz(k.x - _x, k.y - _y) > 45 || !Gorur(k.x, k.y)) continue;
                Vector2 p = Ekran(k.x, k.y - MadenOnu, _v.Yukseklik(k.x, k.y) + 7);
                if (!m.IsDone) { Cubuk(new Rect(p.x - 45, p.y - 8, 90, 10), (float)m.Progress, Turuncu); continue; }
                Yazi(new Rect(p.x - 110, p.y - 20, 220, 20), "Maden " + m.Stored + "/" + _baseAyar.MineStore + (k.Yatak.Left <= 0 ? ", yatak tükendi" : m.Stored >= _baseAyar.MineStore ? ", dolu" : ""), 14, m.Stored > 0 ? Altin : Kagit, TextAnchor.UpperCenter, true);
            }
            if (!(MadenYeri() is Kaynak yer)) return;
            Vector2 q = Ekran(yer.x, yer.y, _v.Yukseklik(yer.x, yer.y) + 5);
            if (Dugme(new Rect(q.x - 95, q.y - 46, 190, 42), "Maden binası kur\n" + _baseAyar.MineWood + " odun, " + _baseAyar.MineStone + " taş", false, 13)) MadenKur(yer);
        }

        private string MadenDurum()
        {
            string s = ""; foreach (Mine m in _madenler.All) s += $" ({m.Node} %{m.Progress * 100:0} içinde {m.Stored} yatakta {m.Deposit.Left})";
            return "maden" + (s.Length > 0 ? s : " yok");
        }
    }
}
