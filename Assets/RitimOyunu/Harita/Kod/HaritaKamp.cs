using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Deneme alanı: base'inin yakınında bir ailenin bossu ve sıradan yaratıkları. Hasar yerler, canları farklıdır, R ile yenilenirler;
    /// düğmesi açılınca saldırırlar. Kurallar CreatureSim.Trial.cs ve CreatureSim.Fight.cs'dedir; burada yeri, can çubukları, uçan hasar sayıları ve hasar ölçümü var.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float KampEn = 34, KampBoy = 26;
        // ailedeki sıra (0-3, 3 boss) ve kamp ortasına göre yeri
        private static readonly (int sira, float x, float y)[] KampDizi = { (3, 0, -5), (2, -10, -2), (1, 10, -2), (0, -5, 4), (0, 5, 4), (1, 0, 6) };

        private sealed class Sayi { public float X, Y, H, T, Yan; public string Yazi; public Color Renk; public int Boy; }

        private readonly List<Yaratik> _kamp = new List<Yaratik>();
        private readonly List<Sayi> _sayilar = new List<Sayi>();
        private readonly List<double> _canlar = new List<double>(); // dövüşçülerin önceki tikteki canı
        private Rect _kampYeri; private int _kampAile;
        private double _olcHasar; private float _olcBas = -1, _olcSon;
        private bool KampVar => _kamp.Count > 0;
        private bool Kampta => KampVar && Icinde(_kampYeri, _x, _y, 14);

        // ------------------------------------------------------------------ kurulum
        private void KampKur()
        {
            _savaslar = null; _savasKamp.Clear(); DenemeAlaniKur(); SavasKampKur(); BossKur();
        }

        private void DenemeAlaniKur()
        {
            _kamp.Clear(); _sayilar.Clear(); _canlar.Clear(); _olcBas = -1; _olcHasar = 0;
            if (!KampYeriBul(out _kampYeri)) { _kampYeri = default; Debug.LogWarning("Harita: deneme alanına yer bulunamadı"); return; }
            AlaniBosalt(_kampYeri);
            Vector2 o = _kampYeri.center; var hepsi = new List<Yaratik>(_v.Yaratiklar);
            for (int aile = 0; aile < 3; aile++)
                foreach ((int sira, float dx, float dy) in KampDizi)
                {
                    int tur = aile * 4 + sira; YaratikTuru t = _v.YaratikTurleri[tur];
                    var m = new Yaratik { tur = tur, Tur = t, b = t.boy * (sira == 3 ? 1.25f : 1), x = o.x + dx, y = o.y + dy };
                    m.hx = m.x; m.hy = m.y; m.C = _yar.AddTrial((Species)tur, m.x, m.y, m.Govde); m.Yerles(); _kamp.Add(m); hepsi.Add(m);
                }
            _v.Yaratiklar = hepsi.ToArray(); KampAile(_kampAile); Isaretle(o.x, o.y, 40);
        }

        /// <summary>Base'e yakın, düz ve boş bir yer: en az ağaç, en az yükseklik farkı.</summary>
        private bool KampYeriBul(out Rect yer)
        {
            Yer b = _v.Bazlar[_ben]; float enIyi = float.MaxValue; yer = default;
            for (float uzak = 34; uzak <= 74; uzak += 5)
                for (int i = 0; i < 24; i++)
                {
                    float q = i * Mathf.PI / 12, x = b.x + Mathf.Cos(q) * uzak, y = b.y + Mathf.Sin(q) * uzak; var r = new Rect(x - KampEn / 2, y - KampBoy / 2, KampEn, KampBoy);
                    float puan = KampPuan(r) + (uzak - 34) * .25f; if (puan < enIyi) { enIyi = puan; yer = r; }
                }
            return enIyi < float.MaxValue;
        }

        private float KampPuan(Rect r)
        {
            float alt = float.MaxValue, ust = float.MinValue; int engel = 0;
            if (Icinde(r, _rakip.EvX, _rakip.EvY, 16)) return float.MaxValue; // rakip kampta deneme yaparken karışmasın
            foreach (Yer p in _v.Yerler) if (Icinde(r, p.x, p.y, p.r + 2)) return float.MaxValue;
            foreach (Kaynak p in _v.Kaynaklar) if (Icinde(r, p.x, p.y, p.r)) return float.MaxValue;
            for (float y = r.yMin - 2; y <= r.yMax + 2; y += 2)
                for (float x = r.xMin - 2; x <= r.xMax + 2; x += 2)
                {
                    if (x < 4 || y < 4 || x > N - 4 || y > N - 4 || !_v.ZeminUygun(x, y)) return float.MaxValue;
                    float h = _v.Yukseklik(x, y); alt = Mathf.Min(alt, h); ust = Mathf.Max(ust, h);
                    foreach (int e in _v.Engeller(x, y)) { Vector4 v = _v.Engel(e); if (Uz(v.x - x, v.y - y) < v.z + 1.2f) { engel++; break; } }
                }
            return engel * 3 + (ust - alt) * 4;
        }

        private void KampAile(int aile) { _kampAile = aile; _yar.ShowTrials((Family)aile); KampOlcumSil(); foreach (Yaratik m in _kamp) m.Yerles(); }

        /// <summary>R: deneme alanını yeniler. Biten kamp o maçta yeniden açılmaz. Odada herkes yenileyebilir.</summary>
        private void KampYenile()
        {
            if (Savasda) { if (_savas.Stage == CampStage.Open) Mesaj("Bu kamp bitti, bu maçta yeniden açılmaz", 3); else if (_savas.Stage != CampStage.Closed) Mesaj("Kampı yarıda baştan kurmak için sağdaki düğmeye bas", 3); }
            else if (KampVar) OdaKomut(RoomAction.RenewCamp);
        }

        private void KampDuman() { foreach (Yaratik m in _kamp) if (m.C.IsAlive) FilmOynat(Film.Duman, m.x, m.y, m.b * .5f, .5f, Ak); }

        private void KampOlcumSil() { _olcHasar = 0; _olcBas = -1; foreach (Yaratik m in _kamp) m.Yazilan = m.C.Taken; }

        public void AlanGit()
        {
            if (!KampVar) return;
            Git(KampX(_numaram), KampY); _hUz = Mathf.Max(_hUz, 130); Bak(0, 1); GorGuncelle(); Mesaj("Deneme alanı: istediğin gibi vur, R ile yenile. Yaratıkların saldırısını sağdaki düğme açar", 7);
        }

        // ------------------------------------------------------------------ yaratığa vurma
        /// <summary>Oyuncunun yaratığa vuruşu. Canı olanlara zehir ve yavaşlatma da işler; hesap dövüşçülerdekiyle aynıdır.</summary>
        private void Vur(Yaratik m, float a, float b, float sure, double hasar, int sahip = Ben, DamageType tur = DamageType.Melee, AbilitySettings beceri = null, double guc = 1)
        {
            if (Misafir) return; // sonucu oda sahibi bildirir
            Vector2 atan = Yeri(sahip); if (_savaslar != null && !_savaslar.CanHurt(m.C, atan.x, atan.y) || m.C.IsGuard && !BaseDusmani(sahip)) return; // çitin dışından avlanılmaz
            if (beceri != null) hasar += _sim.BreakSeal(sahip, ~m.C.Id, beceri, guc);
            hasar *= Guc(sahip).CreatureDamage;
            if (beceri != null && beceri.Push < 0) // çeken yetenek: atanın yanına kadar gelir
            {
                sure = Mathf.Clamp(Uz(a, b) - ((float)dovusAyari.Combat.PullGap * Olcek + m.Govde), 0, (float)-beceri.Push * Olcek) / yaratikAyari.Creatures.PushSpeed; a = -a; b = -b;
            }
            bool sag = m.C.IsAlive && m.C.MaxHealth > 0; _yar.Hit(m.C, (float)hasar, a, b, sure, sahip); m.Vuruldu = true;
            if (sag) _sim.Dealt(sahip, ~m.C.Id, hasar, beceri);
            if (sag && !m.C.IsAlive) _sim.Killed(sahip, yaratikAyari.Creatures.KillScores[(int)m.C.Species]);
            if (tur == DamageType.Melee) _sim.EnterFight(sahip); // ok ve büyü yaratıkta da savaş başlatmaz
            if (m.C.MaxHealth <= 0 || !m.C.IsAlive) return;
            CombatSettings ayar = dovusAyari.Combat; FighterStats s = Guc(sahip);
            if (tur != DamageType.Poison && s.VenomShare > 0) _yar.Afflict(m.C, "Zehir", (float)(hasar * s.VenomShare / ayar.VenomTime), 1, (float)ayar.VenomTime, (float)ayar.VenomStacks, source: sahip);
            if (beceri != null && beceri.TargetEffect.Duration > 0)
                _yar.Afflict(m.C, beceri.Name, (float)(beceri.TargetEffect.DamagePerSecond * guc * s.PoisonDamage), (float)beceri.TargetEffect.MoveSpeed, (float)beceri.TargetEffect.Duration, source: sahip);
            if (beceri == null) return;
            if (beceri.CharmTime > 0) { _yar.Charm(m.C, (float)beceri.CharmTime); HalkaEkle(m.x, m.y, .4f, 2.6f, .5f, .5f, Hastalik); }
            else if (beceri.CalmTime > 0 && beceri.Stagger > 0) _yar.Hold(m.C, (float)beceri.Stagger, false);
        }

        // ------------------------------------------------------------------ hasar sayıları
        /// <summary>Her tikte, yaratıklardan sonra: yenen hasarı sayıya çevirir. Zehir yarım saniyede bir toplanıp yazılır.</summary>
        private void KampAdim()
        {
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; if (c.MaxHealth <= 0) continue;
                float d = c.Taken - m.Yazilan; bool vur = m.Vuruldu; m.Vuruldu = false;
                if (d <= 0 || !vur && c.IsAlive && _t - m.YaziAn < .5f) continue;
                m.Yazilan = c.Taken; m.YaziAn = _t;
                if (c.IsTrial) { if (_olcBas < 0 || _t - _olcSon > 6) { _olcBas = _t; _olcHasar = 0; } _olcSon = _t; _olcHasar += d; }
                if (Gorur(c.X, c.Y)) SayiEkle(c.X, c.Y, _v.Yukseklik(c.X, c.Y) + m.Tepe * .9f, d, vur ? Color.white : ZehirYazi);
            }
        }

        /// <summary>Dövüşçülerin can kaybı. Kendi kaybın kızıl yazılır.</summary>
        private void DovusSayi()
        {
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                double can = _sim.Fighters[i].Health; if (_canlar.Count <= i) _canlar.Add(can);
                double d = _canlar[i] - can; if (d > 0 && d < .75) continue; // damla damla gelen hasar birikince yazılır
                _canlar[i] = can; if (d <= 0 || !Gorunur(i)) continue;
                Vector2 y = Yeri(i); SayiEkle(y.x, y.y, _v.Yukseklik(y.x, y.y) + KarakterBoy, (float)d, i == Ben ? new Color(1, .42f, .34f) : Color.white);
            }
        }

        private static readonly Color ZehirYazi = new Color(.74f, .92f, .3f);

        private void SayiEkle(float x, float y, float h, float hasar, Color renk)
        {
            if (!_hasarSayi) return;
            if (_sayilar.Count > 60) _sayilar.RemoveAt(0);
            _sayilar.Add(new Sayi { X = x, Y = y, H = h, Yazi = hasar < 1 ? Say(hasar) : Mathf.RoundToInt(hasar).ToString(), Renk = renk, Boy = Mathf.Clamp(15 + (int)(hasar * .28f), 15, 32), Yan = Mathf.Repeat(_sayilar.Count * 17.3f, 34) - 17 });
        }

        // ------------------------------------------------------------------ ekran
        private void KampArayuz()
        {
            foreach (Yaratik m in _v.Yaratiklar)
            {
                Creature c = m.C; if (c.MaxHealth <= 0 || !c.IsSolid || !c.IsTrial && !c.IsCamp && !(c.IsGuard && (int)c.Species % 4 == 3) && c.Health >= c.MaxHealth && !SeckinGorunur(c) || c.IsCamp && c.Mood == Mood.Sleep || Mathf.Abs(m.gx - _x) > 60 || Mathf.Abs(m.gy - _y) > 60 || !Gorur(m.gx, m.gy)) continue;
                bool boss = (int)c.Species % 4 == 3; Vector2 p = Ekran(m.gx, m.gy, _v.Yukseklik(m.gx, m.gy) + m.Tepe + .5f); float en = boss ? 150 : 70;
                Cubuk(new Rect(p.x - en / 2, p.y - 10, en, boss ? 13 : 8), c.Health / c.MaxHealth, c.Afflictions.Count > 0 ? new Color(.52f, .66f, .16f) : Koruyucum(c) ? Yesil : Kan);
                if (c.Shield > 0) Cubuk(new Rect(p.x - en / 2, p.y - 15, en, 5), c.Shield / (c.MaxHealth * yaratikAyari.Creatures.Elite.ShieldShare), new Color(.52f, .56f, 1));
                if (SeckinGorunur(c)) Yazi(new Rect(p.x - 130, p.y - (c.IsTrial ? 43 : 30), 260, 18), SeckinYazi(c.Mods) + (c.Souls > 0 ? "  ×" + c.Souls : ""), 12, SeckinRenk(c.Mods), TextAnchor.UpperCenter, true);
                int zehir = CreatureSim.PoisonStacks(c); if (zehir > 0) Yazi(new Rect(p.x + en / 2 + 4, p.y - (boss ? 13 : 15), 90, 18), ZehirYazisi(zehir), 12, ZehirYazi, TextAnchor.UpperLeft, true);
                if (!c.IsTrial && !((c.IsCamp || c.IsGuard) && boss)) continue;
                Yazi(new Rect(p.x - 110, p.y - (boss ? 48 : 27), 220, 18), m.Ad ?? m.Tur.ad, boss ? 17 : 12, boss ? Altin : Kagit, TextAnchor.UpperCenter, boss);
                if (boss) Yazi(new Rect(p.x - 110, p.y - 28, 220, 16), Mathf.CeilToInt(c.Health - .01f) + " / " + Say(c.MaxHealth), 12, Color.white, TextAnchor.UpperCenter, true);
            }
            foreach (Sayi s in _sayilar)
            {
                Vector2 p = Ekran(s.X, s.Y, s.H + s.T * 2.4f); float a = Mathf.Clamp01((.95f - s.T) * 3);
                Yazi(new Rect(p.x - 60 + s.Yan, p.y - 16, 120, 30), s.Yazi, s.Boy, new Color(s.Renk.r, s.Renk.g, s.Renk.b, a), TextAnchor.MiddleCenter, true);
            }
            if (Event.current.type == EventType.Repaint) for (int i = _sayilar.Count - 1; i >= 0; i--) if ((_sayilar[i].T += Time.unscaledDeltaTime) > .95f) _sayilar.RemoveAt(i);
            float x = _gen - 184, y = 232;
            if (Savasda) { SavasPanel(x, y); return; }
            if (_mac) return;
            if (SavasVar) { if (Dugme(new Rect(x, y, 172, 34), "Kampa git (N)")) KampGit(); y += 40; }
            if (!KampVar) return;
            if (!Kampta) { if (Dugme(new Rect(x, y, 172, 34), "Deneme alanı")) AlanGit(); return; }
            var r = new Rect(x, y, 172, 286); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .86f)); Cerceve(r, Kagit);
            Yazi(new Rect(x, y + 6, 172, 20), "Deneme alanı", 16, Altin, TextAnchor.UpperCenter, true);
            for (int i = 0; i < 3; i++) if (Dugme(new Rect(x + 10, y + 32 + i * 30, 152, 26), AileAd[i], _kampAile == i, 13)) OdaKomut(RoomAction.ShowFamily, i);
            float sure = _olcBas < 0 ? 0 : Mathf.Max(1, _olcSon - _olcBas);
            Yazi(new Rect(x + 12, y + 124, 150, 18), "Toplam hasar  " + System.Math.Round(_olcHasar), 13, Kagit); Yazi(new Rect(x + 12, y + 142, 150, 18), "Saniyede  " + (sure > 0 ? System.Math.Round(_olcHasar / sure, 1) : 0), 13, Kagit);
            if (Dugme(new Rect(x + 10, y + 166, 152, 32), "Yenile (R)", false, 14)) OdaKomut(RoomAction.RenewCamp);
            if (Dugme(new Rect(x + 10, y + 204, 152, 34), _yar.TrialsFight ? "Saldırıyorlar: açık" : "Saldırıyorlar: kapalı", _yar.TrialsFight, 13)) OdaKomut(RoomAction.SetTrialFight, _yar.TrialsFight ? 0 : 1);
            if (!Misafir) SeckinDugme(new Rect(x + 10, y + 244, 152, 34));
        }

        // ------------------------------------------------------------------ editör denemesi: "kamp git|alan|yenile|aile <n>|saldir <0-1>|seckin <0-9>|savas ..."
        private string KampDene(string[] p)
        {
            switch (p.Length > 1 ? p[1] : "") { case "git": _kampaGeldi = _t; KampGit(); break; case "alan": AlanGit(); break; case "seckin": SeckinSec(int.Parse(p[2])); break; case "saldir": OdaKomut(RoomAction.SetTrialFight, int.Parse(p[2])); break; case "savas": return SavasDene(p); case "yenile": KampYenile(); break; case "aile": OdaKomut(RoomAction.ShowFamily, int.Parse(p[2])); break; }
            var s = new List<string>(); foreach (Yaratik m in _kamp) if (m.C.IsAlive) s.Add($"{m.Tur.ad} {m.C.Health:0.0}/{m.C.MaxHealth:0} {m.C.Mood} etki {m.C.Afflictions.Count} uzak {Uz(m.x - _x, m.y - _y):0.0}");
            return $"kamp {_kampYeri} ben {_x:0} {_y:0} hasar {_olcHasar:0.0}: {string.Join("; ", s)}";
        }
    }
}
