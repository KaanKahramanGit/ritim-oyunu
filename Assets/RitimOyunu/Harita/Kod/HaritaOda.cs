using System;
using System.Collections.Generic;
using System.Text;
using RitimOyunu.Game.Online.Client;
using RitimOyunu.Game.Online.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>"Arkadaşınla oyna" sayfası ve oyundaki oda köşesi: PvP düğmesi, oda kodu, odadakiler.</summary>
    public sealed partial class HaritaOyun
    {
        private static string _menuNot = ""; // sahne baştan kurulsa da ana menüde görünsün: "Oda kapandı"
        private string _odaYazi = "", _odaKod = "", _adresim; private bool _odaMesgul, _yaziyor; private int _odaIslem;
        private GUIStyle _girisStil;

        // ------------------------------------------------------------------ kurma ve katılma
        private void AyniAgdaKur()
        {
            try { OnlineLink hat = OnlineLink.HostDirect(); Bagla(hat); _adresim = OnlineLink.LocalAddress(); OdayaGir(0); }
            catch (InvalidOperationException e) { _odaYazi = e.Message; }
        }

        private void OdayaKatil()
        {
            string kod = _odaKod.Trim(); if (_odaMesgul || kod.Length == 0) return;
            if (!kod.Contains(".")) { InternetOdasi(kod.ToUpperInvariant()); return; }
            OnlineLink hat = OnlineLink.JoinDirect(kod); if (hat == null) { _odaYazi = "Bu adres okunamadı. Örnek: 192.168.1.20"; return; }
            _odaMesgul = true; _odaYazi = "Odaya bağlanılıyor..."; Bagla(hat);
        }

        /// <param name="kod">null: oda kur.</param>
        private async void InternetOdasi(string kod)
        {
            if (!OnlineRoom.IsAvailable) { _odaYazi = "İnternet odası henüz açılmadı: oyun bir Unity projesine bağlanmalı. Şimdilik aynı ağda oynanabilir"; return; }
            int islem = ++_odaIslem; _odaMesgul = true; _odaYazi = kod == null ? "Oda kuruluyor..." : "Odaya bağlanılıyor...";
            try
            {
                OnlineRoom oda = kod == null ? await OnlineRoom.Create(OnlineRules.MaxPlayers) : await OnlineRoom.Join(kod);
                if (!this || islem != _odaIslem) { oda.Link?.Dispose(); oda.Leave(); return; } // bu arada vazgeçildi
                _oda = oda; Bagla(oda.Link); if (kod == null) OdayaGir(0);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Oda: " + e); if (!this || islem != _odaIslem) return;
                OnlineSil(); _odaYazi = OnlineRoom.Explain(e);
            }
        }

        private void OnlineVazgec() { if (!_odada) OnlineSil(); _odaYazi = ""; }

        // ------------------------------------------------------------------ menü sayfası
        private void OnlineSayfasi()
        {
            SayfaBasi("Arkadaşınla oyna", "En çok " + OnlineRules.MaxPlayers + " kişi. Herkes kampın kapısında başlar; PvP kapalı başlar, sağ üstteki düğmeyle açılır."); float y = 150;
            if (_odaMesgul)
            {
                _yaziyor = false; Yazi(new Rect(70, y, 900, 30), _odaYazi, 22, Kagit); y += 56;
                if (MenuSatiri(ref y, "Vazgeç")) { OnlineSil(); _odaYazi = ""; }
                return;
            }
            if (MenuSatiri(ref y, "İnternette oda kur")) InternetOdasi(null);
            Yazi(new Rect(70, y - 4, 900, 22), OnlineRoom.IsAvailable ? "Bir kod çıkar, arkadaşına yolla" : "Henüz açılmadı: oyun bir Unity projesine bağlanmalı", 15, OnlineRoom.IsAvailable ? Kagit : AgYetmez); y += 34;
            if (_ekran != Ekranlar.AnaMenu) return;
            if (MenuSatiri(ref y, "Aynı ağda oda kur")) AyniAgdaKur();
            Yazi(new Rect(70, y - 4, 900, 22), "Aynı modeme bağlı olanlar için. Kod yerine bilgisayarının adresi yazılır", 15, Kagit); y += 48;
            if (_ekran != Ekranlar.AnaMenu) return;

            Yazi(new Rect(70, y, 500, 24), "Oda kodu ya da adres", 18, Altin, TextAnchor.UpperLeft, true); y += 28;
            _girisStil ??= new GUIStyle { font = _yazi, fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 12, 0, 0), clipping = TextClipping.Clip };
            _girisStil.normal.textColor = Murekkep; GUI.skin.settings.cursorColor = Murekkep; GUI.skin.settings.selectionColor = new Color(Turuncu.r, Turuncu.g, Turuncu.b, .5f);
            var r = new Rect(70, y, 320, 46); Kutu(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), _yaziyor ? Turuncu : Murekkep); Kutu(r, Kagit);
            GUI.SetNextControlName("oda"); _odaKod = GUI.TextField(r, _odaKod, 40, _girisStil); if (Event.current.type == EventType.Repaint) _yaziyor = GUI.GetNameOfFocusedControl() == "oda";
            if (Dugme(new Rect(400, y, 110, 46), "Yapıştır", false, 15)) _odaKod = (GUIUtility.systemCopyBuffer ?? "").Trim(); y += 58;
            if (MenuSatiri(ref y, "Katıl")) { OdayaKatil(); return; }
            if (_odaYazi.Length > 0) { Yazi(new Rect(70, y + 2, _gen - 140, 26), _odaYazi, 18, AgYetmez, TextAnchor.UpperLeft, true); y += 36; }
            y += 6; if (MenuSatiri(ref y, "Geri")) SayfaSec(Sayfalar.Kok);
        }

        // ------------------------------------------------------------------ oyunda, küçük haritanın solu
        private void OdaArayuz()
        {
            const float en = 190; float x = _gen - 184 - en - 12, y = 12;
            if (Dugme(new Rect(x, y, en, 40), _pvp ? "PvP açık" : "PvP kapalı", _pvp, 17)) OdaKomut(RoomAction.SetPvp, _pvp ? 0 : 1);
            y += 46; string kod = _oda != null ? _oda.Code : _baglanti.IsHost ? _adresim : "";
            var satir = new List<(string, Color)>();
            for (int no = 0; no < OnlineRules.MaxPlayers; no++)
            {
                int kim = Snapshot.Local(no, _numaram); if (!_sim.Fighters[kim].IsPresent) continue;
                satir.Add(((no + 1) + ". " + _v.Klaslar[KlasOf(kim)].ad + (kim == Ben ? " (sen)" : "") + "  sv " + (kim == Ben ? _kahraman.Level(Ben) : _otekiler[kim - 1].Seviye), kim == Ben ? Altin : Kagit));
            }
            var r = new Rect(x, y, en, 14 + satir.Count * 20 + (kod.Length > 0 ? 62 : 0)); _alan.Add(r); Kutu(r, new Color(.08f, .067f, .055f, .86f)); Cerceve(r, Kagit); y += 6;
            if (kod.Length > 0)
            {
                Yazi(new Rect(x + 10, y, en - 20, 18), _oda != null ? "Oda kodu" : "Adresin (aynı ağ)", 13, Kagit); Yazi(new Rect(x + 10, y + 24, en - 20, 26), kod, 20, Color.white, TextAnchor.UpperLeft, true);
                if (Dugme(new Rect(x + en - 72, y, 64, 22), "Kopyala", false, 12)) { GUIUtility.systemCopyBuffer = kod; Mesaj("Kopyalandı, arkadaşına yolla", 3); }
                y += 50; Kutu(new Rect(x + 10, y, en - 20, 1), Alfa(Kagit, .4f)); y += 8;
            }
            foreach ((string yazi, Color renk) in satir) { Yazi(new Rect(x + 10, y, en - 20, 18), yazi, 14, renk); y += 20; }
        }

        // ------------------------------------------------------------------ deneme: "online kur | katil <adres> | pvp <0-1> | nisan <x> <y> | kotu <gecikme> <oynama> <kayıp> | durum"
        private string OnlineDene(string[] p)
        {
            switch (p.Length > 1 ? p[1] : "")
            {
                case "kur": AyniAgdaKur(); break;
                case "internet": InternetOdasi(null); break;
                case "ayril": AnaMenuyeDon(); break;
                case "katil": _odaKod = p[2]; SayfaSec(Sayfalar.Online); OdayaKatil(); break;
                case "pvp": OdaKomut(RoomAction.SetPvp, int.Parse(p[2])); break;
                case "nisan": DenemeSuruyor = true; DenemeNisan = new Vector2(float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture)); break;
                case "kotu": _baglanti.TestDelay = int.Parse(p[2]); _baglanti.TestJitter = int.Parse(p[3]); _baglanti.TestLoss = int.Parse(p[4]); break;
            }
            var s = new StringBuilder($"oda {_odada} misafir {_odada && Misafir} numara {_numaram} pvp {_pvp} yazi [{_odaYazi}{_menuNot}] mesaj [{_mesaj}] ekran {_ekran} kod [{_oda?.Code}]");
            if (!_odada) return s.ToString();
            for (int i = 0; i < _sim.Fighters.Count; i++)
            {
                var f = _sim.Fighters[i]; if (!f.IsPresent) continue; Vector2 y = Yeri(i);
                s.Append($"\n  [{i}] klas {KlasOf(i)} yer {y.x:0.0} {y.y:0.0} can {f.Health:0.0} st {f.Stamina:0.0} mana {f.Mana:0.0} {f.Phase} takim {f.Team} etki {f.Effects.Count}");
            }
            if (Misafir) s.Append($"\n  tik {_sim.Tick} bekleyen {_gecmis.Pending.Count} gorunen {_akis.View:0.0} not {_islenenNot}/{_alinanNot} gonderilen {_paket.Length} bayt");
            else foreach (Rakip r in _otekiler) if (r.Hat != null) s.Append($"\n  tik {_sim.Tick} konuk {r.Id} sirada {r.Hat.Sira.Waiting} islenen {r.Hat.Sira.Ack} not {r.Hat.SonNot}/{_notlar.Last} yaratik {_durum.Creatures.Count} paket {_paket.Length} bayt");
            int olu = 0; float can = 0; foreach (var m in _kamp) if (m.C.IsAlive) can += m.C.Health; else olu++;
            s.Append($"\n  kamp aile {_kampAile} can {can:0.0} olu {olu}, olay {string.Join(" ", _olaylar)}"); _olaylar.Clear();
            return s.ToString();
        }
    }
}
