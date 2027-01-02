using System;
using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Online.Client;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Arkadaşlarla aynı oda. Odayı kuranın bilgisayarı bütün kuralları işletir; misafir yalnız kendi karakterini beklemeden
    /// oynatır, ötekileri, yaratıkları ve darbelerin sonucunu oda sahibinden alır. Her bilgisayarda kendi oyuncusu Ben'dir (0);
    /// paketlerdeki numaralar gelirken çevrilir. Paketlerin biçimi ve tamponlar Game/Online/Sim'dedir, ekranı HaritaOda.cs'dedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        /// <summary>Oda sahibinde, bir misafirin bağlantısı.</summary>
        private sealed class Konuk { public int Es, SonNot, SonDunya, YollananDunya, DunyaAn; public readonly InputQueue Sira = new InputQueue(); }

        private const float YaratikUzak = 110; // misafire bu kadar yakındaki yaratıklar yollanır
        private const string KapandiYazi = "Oda kapandı: odayı kuran çıktı ya da bağlantı koptu";

        private OnlineLink _baglanti; private OnlineRoom _oda; private Codec _codec;
        private bool _odada, _pvp, _oluydum; private int _numaram; // odadaki sıram; odayı kuran 0
        private string _kapat; // doluysa bu karede bağlantı bu yazıyla kapanır
        private readonly PacketWriter _paket = new PacketWriter(); private readonly PacketReader _gelen = new PacketReader();
        private NoteLog _notlar = new NoteLog(); // oda sahibi
        private readonly Snapshot _durum = new Snapshot(); private readonly List<CreatureState> _yarDurum = new List<CreatureState>();
        private readonly List<InputFrame> _kareler = new List<InputFrame>(); private readonly List<CombatCommand> _komutlar = new List<CombatCommand>();
        // misafir
        private InputFrame _kare; private InputHistory _gecmis; private SnapshotBuffer _akis; private readonly List<Snapshot> _gecen = new List<Snapshot>();
        private int _alinanNot, _islenenNot; private float _selamAn; private bool _bagli;
        private Dictionary<int, Yaratik> _yarNo;

        private bool Online => _odada;
        private bool Misafir => _odada && !_baglanti.IsHost;

        // ------------------------------------------------------------------ bağlanma
        private void Bagla(OnlineLink hat)
        {
            _baglanti = hat; _kapat = null; _bagli = false; _selamAn = 0;
            hat.Connected += es => _bagli = true;
            hat.Disconnected += Koptu; hat.Received += PaketGeldi;
            unchecked { _codec = new Codec(Kahramanlar, () => _sim.Venom, () => _sim.Brew, Mathf.RoundToInt(_kampYeri.x) * 7919 + Mathf.RoundToInt(_kampYeri.y) * 31 + KampOzeti() + _yar.WildCount, Silahlar()); }
        }

        private int KampOzeti() { int n = 0; unchecked { foreach (KampYeri k in _savasKamp) n = n * 31 + Mathf.RoundToInt(k.Yer.x) * 1013 + Mathf.RoundToInt(k.Yer.y) * 101; } return n; }

        /// <summary>Oda başlıyor: herkes sıfırdan, kampın kapısında.</summary>
        private void OdayaGir(int numara)
        {
            MacBitti(); _odada = true; _numaram = numara; _pvp = false; _oluydum = false; _odaMesgul = false; _odaYazi = ""; Application.runInBackground = true; // arkaya atılan oyun odayı dondurmasın
            _notlar = new NoteLog(); _gecmis = new InputHistory(); _akis = new SnapshotBuffer(); _kare = new InputFrame(); _alinanNot = _islenenNot = 0;
            _sim.ResetFlasks(Ben); _sim.IsMirror = Misafir; _mermi.Clear(); _bulut.Clear(); _yerAlani.Clear(); SilahAlaniKur();
            foreach (Rakip r in _otekiler) { _sim.Leave(r.Id); r.Pesinde = false; r.Hat = null; }
            _yetenek.ResetPlayer(Ben, _secili); _kahraman.ResetPlayer(Ben, _secili); _sonSeviye = 1; GucUygula(Ben); _sim.SetRanged(Ben, Uzakci); _sim.Revive(Ben); TakimKur();
            _yarNo = new Dictionary<int, Yaratik>(); foreach (Yaratik m in _v.Yaratiklar) { m.SonGelen = -1; _yarNo[m.C.Id] = m; }
            OdaDunyasi(); ElleriVer(); _yar.SetTrialsFight(false); _savaslar.Restart(); OyunaGir(true); KampAile(0); OnlineDogus();
        }

        private void OnlineAl()
        {
            if (_baglanti == null) return;
            _baglanti.Poll();
            if (_kapat == null && !_odada && _bagli && Time.unscaledTime > _selamAn) { _selamAn = Time.unscaledTime + .3f; _codec.WriteHello(_paket, _secili); Yolla(0); } // yanıt gelene kadar yinelenir
            if (_kapat != null) { string neden = _kapat; bool oyunda = _odada; OnlineSil(); if (oyunda) { _menuNot = neden; AnaMenuyeDon(); } else _odaYazi = neden; }
        }

        private void OnlineSil()
        {
            _odaIslem++; _odaMesgul = false; // süren bağlanma denemesi artık boşuna
            if (_baglanti != null)
            {
                Codec.WriteBye(_paket);
                if (!_baglanti.IsHost) Yolla(0); else foreach (Rakip r in _otekiler) if (r.Hat != null) Yolla(r.Hat.Es);
                _baglanti.Flush(); _baglanti.Dispose();
            }
            _oda?.Leave(); if (_odada) Application.runInBackground = false;
            _baglanti = null; _oda = null; _odada = false; _kapat = null;
        }

        private void Yolla(int es) => _baglanti.Send(es, _paket.Data, _paket.Length);

        private void Koptu(int es)
        {
            if (!_baglanti.IsHost) { _kapat ??= _odada ? KapandiYazi : "Odaya ulaşılamadı. Oda açık mı, adres doğru mu?"; return; }
            Rakip r = _otekiler.Find(q => q.Hat != null && q.Hat.Es == es); if (r != null) KonukCikti(r);
        }

        private void PaketGeldi(int es, byte[] veri, int uzunluk)
        {
            try
            {
                _gelen.Open(veri, uzunluk); var tur = (PacketKind)_gelen.Byte();
                if (_baglanti.IsHost) KonuktanGeldi(es, tur); else SahiptenGeldi(tur);
            }
            catch (PacketException e) { Debug.LogWarning("Bozuk paket atıldı: " + e.Message); }
        }

        // ------------------------------------------------------------------ oda sahibi
        private void KonuktanGeldi(int es, PacketKind tur)
        {
            Rakip r = _otekiler.Find(q => q.Hat != null && q.Hat.Es == es);
            switch (tur)
            {
                case PacketKind.Hello when r == null && _odada:
                    if (!_codec.ReadHello(_gelen, out int klas)) { Codec.WriteRefused(_paket, RefuseReason.OtherVersion); Yolla(es); return; }
                    r = _otekiler.Find(q => q.Hat == null);
                    if (r == null) { Codec.WriteRefused(_paket, RefuseReason.Full); Yolla(es); return; }
                    KonukGirdi(r, es, klas); break;
                case PacketKind.Input when r != null:
                    Codec.ReadInput(_gelen, out int not, out int dunya, _kareler); r.Hat.SonDunya = Mathf.Clamp(dunya, r.Hat.SonDunya, _besleme.Revision); r.Hat.SonNot = Mathf.Clamp(not, r.Hat.SonNot, _notlar.Last); r.Hat.Sira.Add(_kareler); break;
                case PacketKind.Bye when r != null: KonukCikti(r); break;
            }
        }

        private void KonukGirdi(Rakip r, int es, int klas)
        {
            r.Hat = new Konuk { Es = es, SonNot = _notlar.Last }; r.Klas = klas; r.Seviye = 1; r.Yuruyor = r.Kosuyor = r.Cokmus = r.Fenerli = false;
            YerBul(_savaslar.Camps[0].Plan.GateX + (r.Id - 1.5f) * 4, _savaslar.Camps[0].Plan.GateY + 9, out r.X, out r.Y); r.OncX = r.GX = r.X; r.OncY = r.GY = r.Y; r.Dx = 0; r.Dy = -1;
            _yetenek.ResetPlayer(r.Id, klas); _kahraman.ResetPlayer(r.Id, klas);
            _loadouts[r.Id] = null; _altinYer[r.Id] = 0; Array.Clear(_tepsi[r.Id], 0, _tepsi[r.Id].Length); // altını kendi yerini bildirince toplar
            _sim.Join(r.Id, r.X / Olcek, -r.Y / Olcek, Derece(r.Dx, r.Dy), UzakciMi(klas)); GucUygula(r.Id); _sim.Revive(r.Id); TakimKur();
            _notlar.Add(_sim.Tick, NoteKind.Room, (int)RoomNote.Joined, r.Id); OdaOldu(RoomNote.Joined, r.Id, 0);
        }

        private void KonukCikti(Rakip r)
        {
            _notlar.Add(_sim.Tick, NoteKind.Room, (int)RoomNote.Left, r.Id); OdaOldu(RoomNote.Left, r.Id, 0);
            _baglanti.Disconnect(r.Hat.Es); r.Hat = null; _sim.Leave(r.Id); if (_baseSahip == r.Id) _baseSahip = Ben; // base odada kalır, sahibi odayı kuran olur
        }

        /// <summary>PvP kapalıyken herkes aynı takımdadır, darbeler dostun içinden geçer.</summary>
        private void TakimKur() { if (!Misafir) for (int i = 0; i < _sim.Fighters.Count; i++) _sim.SetTeam(i, _pvp ? i : 0); }

        /// <summary>Tikin başında: misafirlerin sırası gelen tikleri.</summary>
        private void KonukAdim()
        {
            foreach (Rakip r in _otekiler)
            {
                if (r.Hat == null) continue;
                r.An += _dt * 1000; r.Hat.Sira.Take(_kareler);
                foreach (InputFrame k in _kareler)
                {
                    _sim.SetEquipment(r.Id, k.Equipment);
                    if (k.Ran) _sim.TryRun(r.Id);
                    foreach (InputCommand c in k.Commands) KonukKomut(r, c);
                    SyncGear(r.Id, k.Gear);
                    if (!float.IsNaN(k.X) && !float.IsNaN(k.Y)) { r.X = Mathf.Clamp(k.X, 2, N - 2); r.Y = Mathf.Clamp(k.Y, 2, N - 2); }
                    Vector2 d = Yonu(k.Facing); r.Dx = d.x; r.Dy = d.y; r.Yuruyor = k.IsMoving; r.Kosuyor = k.IsRunning; r.Cokmus = k.IsCrouching; r.Fenerli = k.IsLit;
                }
                if (_loadouts[r.Id] != null) SyncGear(r.Id, _loadouts[r.Id].Codes);
                Yururken(r); _sim.SetCover(r.Id, Calida(r.X, r.Y)); _sim.Place(r.Id, r.X / Olcek, -r.Y / Olcek, Derece(r.Dx, r.Dy)); r.Seviye = _kahraman.Level(r.Id);
            }
        }

        /// <summary>Ayaklar gidilen yolla ilerler; ışınlanma yol sayılmaz.</summary>
        private static void Yururken(Rakip r) { float yol = Uz(r.X - r.OncX, r.Y - r.OncY); if (yol < 3) r.Yol += yol; }

        private void KonukKomut(Rakip r, InputCommand c)
        {
            switch (c.Kind)
            {
                case InputKind.Combat when c.Value >= 0 && c.Value < HeroSettings.AbilityCount: _sim.Submit(new CombatCommand(_sim.Tick, r.Id, (CombatAction)c.Action, c.Aim, c.Value, c.Distance)); break;
                case InputKind.Skill:
                    if ((SkillAction)c.Action == SkillAction.SelectClass && c.Value >= 0 && c.Value < KlasSayi) { r.Klas = c.Value; _sim.SetRanged(r.Id, UzakciMi(c.Value)); }
                    _yetenek.Submit(new SkillCommand(_yetenek.Tick, r.Id, (SkillAction)c.Action, c.Value)); break;
                case InputKind.Hero when (HeroAction)c.Action != HeroAction.GainXp: _kahraman.Submit(new HeroCommand(_kahraman.Tick, r.Id, (HeroAction)c.Action, c.Value)); break;
                case InputKind.Room: if (DunyaIsi((RoomAction)c.Action)) DunyaUygula(r.Id, (RoomAction)c.Action, c.Value, c.Extra); else OdaUygula(r.Id, (RoomAction)c.Action, c.Value); break;
                case InputKind.Hands: _sim.SetWeapons(r.Id, _codec.Weapon(c.Action), _codec.Weapon(c.Value)); break;
            }
        }

        /// <summary>Tikin sonunda: her misafire dünyanın ona görünen yanı.</summary>
        private void DurumYolla()
        {
            if (_sim.Tick % OnlineRules.SnapshotEvery != 0) return;
            bool var = false; int gerek = _notlar.Last; foreach (Rakip r in _otekiler) if (r.Hat != null) { var = true; gerek = Mathf.Min(gerek, r.Hat.SonNot); }
            _notlar.Forget(gerek); if (!var) return;
            _durum.Tick = _sim.Tick; _durum.Pvp = _pvp; _durum.TrialFight = _yar.TrialsFight; _durum.Family = _kampAile; _durum.Day = _gunNo; _durum.Hour = saat;
            for (int i = 0; i < _durum.Players.Length; i++) _sim.Capture(i, _durum.Fighters[i]);
            _durum.Players[Ben] = new PlayerState { IsPresent = true, Class = _secili, Level = _kahraman.Level(Ben), Xp = _kahraman.Xp(Ben), X = _x, Y = _y, Facing = Derece(_dx, _dy), IsMoving = Yuruyorum, IsRunning = _ad == "kosma", IsCrouching = _ad == "egilme", IsLit = FenerYanik };
            foreach (Rakip r in _otekiler)
                _durum.Players[r.Id] = new PlayerState { IsPresent = r.Hat != null, Class = r.Klas, Level = r.Seviye, Xp = _kahraman.Xp(r.Id), X = r.X, Y = r.Y, Facing = Derece(r.Dx, r.Dy), IsMoving = r.Yuruyor, IsRunning = r.Kosuyor, IsCrouching = r.Cokmus, IsLit = r.Fenerli };
            _yar.CaptureZones(_durum.Dangers); TehlikeNo(_durum.Dangers, false); _taret.Capture(_durum.Turrets); _durum.BossesBeaten = _bosslar.Beaten; _durum.Drops.Clear(); _durum.Drops.AddRange(_ortak.All);
            _yarDurum.Clear(); foreach (Creature c in _yar.Creatures) _yarDurum.Add(CreatureSim.Capture(c));
            foreach (Rakip r in _otekiler)
            {
                if (r.Hat == null) continue;
                _durum.You = r.Id; _savaslar.Capture(_durum.Camp, r.X, r.Y); _durum.Ack = r.Hat.Sira.Ack; _notlar.CopyAfter(r.Hat.SonNot, _durum.Notes, 60); _durum.Creatures.Clear();
                for (int i = 0; i < _durum.Turrets.Count; i++) { TurretState t = _durum.Turrets[i]; t.Splinters = _sim.Splinters(r.Id, TurretField.TargetOf(t.Slot)); _durum.Turrets[i] = t; }
                _durum.Stuck.Clear(); if (_sim.Fighters[r.Id].Trait.Kind == TraitKind.Bones) foreach (var b in Yapilar()) { int n = _sim.Splinters(r.Id, b.No); if (n > 0) _durum.Stuck.Add((b.No, n)); }
                foreach (CreatureState c in _yarDurum) if (!_yar.Creatures[c.Id].IsShow && !_yar.Creatures[c.Id].IsGuard && Uz(c.X - r.X, c.Y - r.Y) < YaratikUzak) { CreatureState d = c; d.Splinters = _sim.Splinters(r.Id, ~c.Id); _durum.Creatures.Add(d); }
                foreach (Creature c in Koruyucular()) if (Uz(c.X - r.X, c.Y - r.Y) < YaratikUzak) { CreatureState s = CreatureSim.Capture(c); s.Id = YarNo(c); s.Splinters = _sim.Splinters(r.Id, ~c.Id); _durum.Creatures.Add(s); } // numaraları en büyük, sonda durur
                _codec.WriteSnapshot(_paket, _durum); Yolla(r.Hat.Es);
            }
            DunyaYolla();
        }

        private bool Yuruyorum => _tikL > .15f && !SayfaAcik && _sim.MoveScale(Ben) > 0;

        // ------------------------------------------------------------------ misafir
        private void SahiptenGeldi(PacketKind tur)
        {
            switch (tur)
            {
                case PacketKind.Refused:
                    _kapat = (RefuseReason)_gelen.Byte() == RefuseReason.Full ? "Oda dolu: en çok " + OnlineRules.MaxPlayers + " kişi oynayabilir" : "Oyun sürümleriniz farklı. İkiniz de aynı sürümü açın"; break;
                case PacketKind.Bye: _kapat = KapandiYazi; break;
                case PacketKind.World: DunyaGeldi(Codec.ReadWorld(_gelen)); break;
                case PacketKind.Snapshot:
                    Snapshot s = _codec.ReadSnapshot(_gelen); if (s.You == 0) return;
                    s.MakeLocal();
                    if (!_odada) { OdayaGir(s.You); _x = s.Players[Ben].X; _y = s.Players[Ben].Y; _h = _v.Yukseklik(_x, _y); }
                    if (!_akis.Add(s)) return;
                    foreach (Note n in s.Notes) _alinanNot = Mathf.Max(_alinanNot, n.Number);
                    TehlikeNo(s.Dangers, true); _yar.MirrorZones(s.Dangers); // beklemeden: kaçacak kadar zaman kalsın
                    KendimiDuzelt(s); break;
            }
        }

        /// <summary>Bastığın, gecikmeyi beklemeden karakterine işler; oda sahibine de bu karede gider.</summary>
        private void KareYaz(InputKind tur, int ne, int deger, double yon = 0, double uzak = 0, int ek = 0) { if (Misafir) _kare.Commands.Add(new InputCommand(tur, ne, deger, yon, uzak, ek)); }

        private void KareYolla()
        {
            _kare.Tick = _sim.Tick; _kare.X = _x; _kare.Y = _y; _kare.Facing = Derece(_dx, _dy); _kare.IsMoving = Yuruyorum; _kare.IsRunning = _ad == "kosma"; _kare.IsCrouching = _ad == "egilme"; _kare.IsLit = FenerYanik; _kare.Equipment = Benim.Equipment; _kare.Gear = _localLoadout.Codes;
            bool basti = _kare.Commands.Count > 0; _gecmis.Add(_kare); _kare = new InputFrame();
            if (!basti && _sim.Tick % OnlineRules.SnapshotEvery != 0) return; // basış bekletilmez
            Codec.WriteInput(_paket, _alinanNot, _dunyaSurum, _gecmis.Pending, Mathf.Min(_gecmis.Pending.Count, 60)); Yolla(0);
        }

        /// <summary>Kendi dövüşçüm: oda sahibinin gördüğü son hâl, üstüne onun henüz görmediği tikler.</summary>
        private void KendimiDuzelt(Snapshot s)
        {
            if (s.Ack < 0) return;
            _gecmis.Confirm(s.Ack);
            if (_gecmis.ConfirmedGear != null) SyncGear(Ben, _gecmis.ConfirmedGear);
            _sim.Restore(Ben, s.Fighters[Ben], s.Ack + 1 - s.Tick, true);
            foreach (InputFrame k in _gecmis.Pending)
            {
                _komutlar.Clear(); (WeaponSettings, WeaponSettings)? eller = null;
                foreach (InputCommand c in k.Commands)
                    if (c.Kind == InputKind.Combat) _komutlar.Add(new CombatCommand(k.Tick, Ben, (CombatAction)c.Action, c.Aim, c.Value, c.Distance));
                    else if (c.Kind == InputKind.Room && c.Action == (int)RoomAction.Work) _sim.Work(Ben, c.Value / 100.0);
                    else if (c.Kind == InputKind.Hands) eller = (_codec.Weapon(c.Action), _codec.Weapon(c.Value));
                _sim.SetEquipment(Ben, k.Equipment);
                if (eller.HasValue) _sim.SetWeapons(Ben, eller.Value.Item1, eller.Value.Item2);
                SyncGear(Ben, k.Gear);
                _sim.Replay(Ben, k.Tick, _komutlar, k.Facing, k.Ran);
            }
        }

        /// <summary>Bunları kendi hamlemde beklemeden gösteririm; gerisini (isabet, blok, ölüm) oda sahibi bildirir.</summary>
        private static bool Ongorulur(CombatEventKind k) =>
            k == CombatEventKind.WindupStarted || k == CombatEventKind.ChargeStarted || k == CombatEventKind.Cancelled || k == CombatEventKind.StrikeStarted || k == CombatEventKind.DodgeStarted
            || k == CombatEventKind.BlockRaised || k == CombatEventKind.AbilityStarted || k == CombatEventKind.AbilityCast
            || k == CombatEventKind.WeaponThrown || k == CombatEventKind.WeaponSwapped || k == CombatEventKind.Blasted
            || k == CombatEventKind.ShotFired || k == CombatEventKind.StrikeRepeated || k == CombatEventKind.Acted || k == CombatEventKind.Loaded;

        /// <summary>Tikin başında: oda sahibinden gelen dünyayı bir tik akıtır.</summary>
        private void AkisAdim()
        {
            _akis.Advance(_gecen); _yar.StepMirror(IsikSaati, _gunNo);
            foreach (Snapshot s in _gecen) DurumUygula(s);
            if (_akis.Now != null) AraYerler(_akis.Now, _akis.Next ?? _akis.Now, (float)_akis.Between);
            foreach (Snapshot s in _gecen) foreach (Note n in s.Notes) if (n.Number > _islenenNot) { _islenenNot = n.Number; NotIsle(n); }
            foreach (CreatureEvent o in _yar.Events) YaratikOldu(o);
            foreach (CampEvent o in _savaslar.Events) SavasOldu(o);
            _yar.ClearEvents(); _savaslar.ClearEvents(); YaratikGorsel();
        }

        private void DurumUygula(Snapshot s)
        {
            if (saatAksin) saat = s.Hour; _gunNo = s.Day; _pvp = s.Pvp; if (_kampAile != s.Family) { _kampAile = s.Family; _olcBas = -1; _olcHasar = 0; }
            _yar.MirrorTrialsFight(s.TrialFight); _savaslar.Mirror(s.Camp); _bosslar.Mirror(s.BossesBeaten); _ortak.Mirror(s.Drops); if (_kahraman.Mirror(Ben, s.Players[Ben].Level, s.Players[Ben].Xp)) GucUygula(Ben);
            int kay = _sim.Tick - (int)Math.Round(_akis.View);
            foreach (Rakip r in _otekiler)
            {
                PlayerState p = s.Players[r.Id]; bool yeni = p.IsPresent && !_sim.Fighters[r.Id].IsPresent; _sim.Restore(r.Id, s.Fighters[r.Id], kay, false);
                if (!p.IsPresent) continue;
                r.Klas = p.Class; r.Seviye = p.Level; r.Yuruyor = p.IsMoving; r.Kosuyor = p.IsRunning; r.Cokmus = p.IsCrouching; r.Fenerli = p.IsLit; Vector2 d = Yonu(p.Facing); r.Dx = d.x; r.Dy = d.y;
                if (yeni) { r.X = r.OncX = r.GX = p.X; r.Y = r.OncY = r.GY = p.Y; }
            }
            _taret.Mirror(s.Turrets, kay); foreach (TurretState t in s.Turrets) _sim.MirrorSplinters(Ben, TurretField.TargetOf(t.Slot), t.Splinters);
            if (Benim.Trait.Kind == TraitKind.Bones) foreach (var b in Yapilar()) { int n = 0; foreach ((int hedef, int sayi) in s.Stuck) if (hedef == b.No) n = sayi; _sim.MirrorSplinters(Ben, b.No, n); }
            foreach (CreatureState c in s.Creatures)
            {
                if (!_yarNo.TryGetValue(c.Id, out Yaratik m)) continue;
                _yar.Mirror(m.C, c); if (_t - m.SonGelen > 1) m.Yazilan = m.C.Taken; // uzaktayken yediği hasar sayı olarak uçmasın
                m.SonGelen = _t; _sim.MirrorSplinters(Ben, ~m.C.Id, c.Splinters); // koruyucunun ağ numarası kendi numarası değildir
            }
        }

        private void AraYerler(Snapshot a, Snapshot b, float k)
        {
            Vector2 Ara(float x, float y, float X, float Y) => Uz(X - x, Y - y) > 4 ? new Vector2(x, y) : new Vector2(Mathf.Lerp(x, X, k), Mathf.Lerp(y, Y, k)); // ışınlanan arada kaymaz
            foreach (Rakip r in _otekiler)
            {
                PlayerState p = a.Players[r.Id], q = b.Players[r.Id]; if (!p.IsPresent) continue;
                Vector2 y = q.IsPresent ? Ara(p.X, p.Y, q.X, q.Y) : new Vector2(p.X, p.Y);
                r.An += _dt * 1000; r.X = y.x; r.Y = y.y; Yururken(r); _sim.Place(r.Id, r.X / Olcek, -r.Y / Olcek, Derece(r.Dx, r.Dy));
            }
            foreach (TurretState p in a.Turrets)
                foreach (TurretState q in b.Turrets)
                    if (p.Number == q.Number && _taret.At(p.Slot) is Turret t && t.Number == p.Number) _taret.MirrorPlace(t, p.X + (q.X - p.X) * k, p.Z + (q.Z - p.Z) * k);
            int j = 0;
            foreach (CreatureState c in a.Creatures) // iki liste de numara sırasındadır
            {
                while (j < b.Creatures.Count && b.Creatures[j].Id < c.Id) j++;
                if (!_yarNo.TryGetValue(c.Id, out Yaratik m)) continue;
                Vector2 y = j < b.Creatures.Count && b.Creatures[j].Id == c.Id ? Ara(c.X, c.Y, b.Creatures[j].X, b.Creatures[j].Y) : new Vector2(c.X, c.Y);
                _yar.MirrorPlace(m.C, y.x, y.y, Uz(m.C.X - y.x, m.C.Y - y.y) > 3);
            }
        }

        private void NotIsle(Note n)
        {
            switch (n.Kind)
            {
                case NoteKind.Combat:
                    var ne = (CombatEventKind)n.What; int say = _sim.Fighters.Count;
                    if (n.A < 0 || n.A >= say || n.B >= say || n.A == Ben && Ongorulur(ne)) return;
                    if (ne == CombatEventKind.WeaponThrown) _ucan.Launch(n.A);
                    if (ne == CombatEventKind.ShotFired) _silahAlani.Fire(n.A); else if (ne == CombatEventKind.Acted) { _silahAlani.Act(n.A); AgacDevir(n.A); }
                    Oldu(new CombatEvent(_sim.Tick, ne, n.A, n.B)); break;
                case NoteKind.Creature:
                    if (!_yarNo.TryGetValue(n.A, out Yaratik m)) return;
                    if ((CreatureEventKind)n.What == CreatureEventKind.Hit) m.Vuruldu = true;
                    _yar.MirrorEvent((CreatureEventKind)n.What, m.C, n.X, n.Y); break;
                case NoteKind.Camp: if (n.A >= -1 && n.A < OnlineRules.MaxPlayers && n.What <= (int)CampEventKind.Reset) _savaslar.MirrorEvent(new CampEvent((CampEventKind)n.What, n.A, n.B, n.X, n.Y)); break;
                case NoteKind.Boss: if (n.A >= 0 && n.A < _bosslar.Bosses.Count && n.What <= (int)BossEventKind.Beaten) BossOldu(new BossEvent((BossEventKind)n.What, n.A, n.X, n.Y), n.B); break;
                case NoteKind.Loot: if (n.A >= 0 && n.A < OnlineRules.MaxPlayers) OrtakAlindi(n.A, n.B, n.X, n.Y); break;
                case NoteKind.Room: if (n.A >= 0 && n.A < OnlineRules.MaxPlayers) OdaOldu((RoomNote)n.What, n.A, n.B); break;
            }
        }

        // ------------------------------------------------------------------ oda
        private float KampX(int numara) => _kampYeri.center.x + (Online ? (numara - 1.5f) * 4 : 0); // herkes yan yana
        private float KampY => _kampYeri.yMax - 1;
        private void OnlineDogus() { MeydanaDon(_savaslar.Camps[0]); _blokGitti = false; }

        /// <summary>Herkesi ilgilendiren düğmeler. Misafirinki oda sahibine gider, sonucu herkese birlikte gelir.</summary>
        private void OdaKomut(RoomAction ne, int deger = 0, int ek = 0) { if (Misafir) KareYaz(InputKind.Room, (int)ne, deger, ek: ek); else if (DunyaIsi(ne)) DunyaUygula(Ben, ne, deger, ek); else OdaUygula(Ben, ne, deger); }

        private void OdaUygula(int kim, RoomAction ne, int deger)
        {
            void Not(RoomNote n, int d = 0) { if (Online) _notlar.Add(_sim.Tick, NoteKind.Room, (int)n, kim, d); OdaOldu(n, kim, d); }
            switch (ne)
            {
                case RoomAction.SetPvp when Online && _pvp != (deger != 0): _pvp = deger != 0; TakimKur(); Not(RoomNote.PvpChanged, deger); break;
                case RoomAction.ShowFamily when deger >= 0 && deger < 3: KampAile(deger); break;
                case RoomAction.SetTrialFight when _yar.TrialsFight != (deger != 0): _yar.SetTrialsFight(deger != 0); Not(RoomNote.TrialFightChanged, deger); break;
                case RoomAction.OpenGate: _savaslar.OpenGate(kim, _yarHedef); break; // olanı CampSim bildirir
                case RoomAction.OpenChest: _savaslar.OpenChest(kim, _yarHedef, k => SilahCek(k.Tier)); break;
                case RoomAction.ResetCamp: { Vector2 o = Yeri(kim); _savaslar.Nearest(o.x, o.y).Reset(kim); } break;
                case RoomAction.GiveStolen when Online && HirsizlikUygun(kim, deger): Not(RoomNote.ItemStolen, deger); break;
                case RoomAction.TakeDrop: { Vector2 o = Yeri(kim); if (_sim.Fighters[kim].IsAlive) _ortak.Want(kim, deger, o.x, o.y); } break; // kimin aldığı OrtakAdim'da
                case RoomAction.DropGold when deger > 0 && deger < 1000000: { Vector2 y = kim == Ben ? new Vector2(_x, _y) : RakipYer(kim); _savaslar.Orbs.DropGold(deger, y.x, y.y); break; }
                case RoomAction.RenewCamp when KampVar: KampAile(_kampAile); Not(RoomNote.CampRenewed); break;
            }
        }

        private void OdaOldu(RoomNote ne, int kim, int deger)
        {
            string ad = kim == Ben ? "Sen" : OyuncuAdi(kim);
            switch (ne)
            {
                case RoomNote.Joined: Mesaj(kim == Ben ? "Odadasın. PvP kapalı, sağ üstten açılır" : ad + " odaya girdi", 6); Cal(_sesTik, 1); break;
                case RoomNote.Left: Mesaj(ad + " odadan çıktı", 6); break;
                case RoomNote.PvpChanged: Mesaj(deger != 0 ? "PvP açıldı: artık birbirinize vurabilirsiniz" : "PvP kapandı: birbirinize zarar veremezsiniz", 6); Cal(_sesAgir, .7f); break;
                case RoomNote.CampRenewed: KampDuman(); KampOlcumSil(); Mesaj("Deneme alanı yenilendi", 2.5f); break;
                case RoomNote.ItemStolen: EsyaCalindi(kim, deger); break;
                case RoomNote.Base: BaseOldu((BaseNote)deger, kim); break;
                case RoomNote.GotMaterial when kim == Ben: KaynakGeldi(deger); break;
                case RoomNote.GotItem when kim == Ben: EsyaGeldi(deger); break;
                case RoomNote.BenchPaid when kim == Ben: _esya.Submit(new ItemCommand(_esya.Tick, Ben, (ItemAction)(deger % 16), deger / 16, isPaid: true)); break;
                case RoomNote.TrialFightChanged: Mesaj(deger != 0 ? "Deneme alanındaki yaratıklar artık saldırıyor" : "Deneme alanındaki yaratıklar saldırmıyor", 4); Cal(_sesAgir, .6f); break;
            }
        }

        private string OyuncuAdi(int kim) => "Oyuncu " + (Snapshot.Local(kim, _numaram) + 1);
    }
}
