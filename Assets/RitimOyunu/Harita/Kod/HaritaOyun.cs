using System;
using RitimOyunu.Game.Online.Sim;
using RitimOyunu.Game.Koy.Sim;
using System.Collections.Generic;
using RitimOyunu.Game.Agac.Sim;
using RitimOyunu.Game.Combat.Client;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Ganimet.Sim;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Skill.Client;
using RitimOyunu.Game.Skill.Sim;
using RitimOyunu.Game.Yaratik.Client;
using RitimOyunu.Game.Esya.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;
using Tree = RitimOyunu.Game.Agac.Sim.Tree; // UnityEngine.Tree değil
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Rastgele = UnityEngine.Random;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// "Harita denemesi" sayfasının Unity karşılığı: gezme, savaşçı animasyonları, gün döngüsü, savaş sisi,
    /// kaynak toplama, base ve çıkışlar, saklanma. Köy HaritaKoy.cs'de, yaratıklar HaritaYaratik.cs'dedir.
    /// </summary>
    public sealed partial class HaritaOyun : MonoBehaviour
    {
        private const int N = HaritaVeri.N, SisN = HaritaVeri.SisN;
        private const float SisK = HaritaVeri.SisKare;
        private const float KarakterBoy = 4.71f, Pitch = .84f, YariAci = .19f;

        [SerializeField] private Camera kamera;
        [Range(0, 24)] public float saat = 10;
        public bool saatAksin = true;

        /// <summary>Işık seçimi. Saat her durumda işler: çıkışlar 4 saatte bir değişmeye devam eder. Bilgisayarda saklanır.</summary>
        private enum Isiklama { Dongu, Gunduz, Gece }
        private const string IsikKaydi = "RitimOyunu.Harita.Isik";
        private Isiklama _isik;
        private float IsikSaati => _isik == Isiklama.Gunduz ? 12 : _isik == Isiklama.Gece ? 0 : saat;
        private void IsikSec(Isiklama i) { _isik = i; PlayerPrefs.SetInt(IsikKaydi, (int)i); PlayerPrefs.Save(); }

        [SerializeField] private CombatTuning dovusAyari;

        public void SetReferences(Camera c, CombatTuning dovus, CreatureTuning yaratik, SkillTuning yetenek, HeroTuning karakter) { kamera = c; dovusAyari = dovus; yaratikAyari = yaratik; yetenekAyari = yetenek; karakterAyari = karakter; }

        private HaritaVeri _v;
        private HaritaCizim _c;
        private RenderPipelineAsset _eskiHat;
        private UniversalRenderPipelineAsset _hat;

        // oyuncu
        private float _x, _y, _h, _adim, _aci, _hAci, _uz = 100, _hUz = 100;
        private int _sonAyak, _secili, _ben, _gunNo = 1;
        // görüş ve sis
        private readonly byte[] _sis = new byte[SisN * SisN];
        private float _gorus = 30, _sonAn, _sonSim, _sonBuyu;
        private bool _sisYok = true, _dizili, _kenar = true, _harita, _hasarSayi = true;
        // kaynak ve çıkış
        private readonly int[] _canta = new int[16], _depo = new int[16];
        private float _sayac, _toplaAn; private bool _sayacVar; private Vector3 _sayacYer;
        private string _mesaj = ""; private float _mesajBitis;
        // canlılar
        private readonly List<Vector3> _toz = new List<Vector3>();
        private readonly List<Yaratik> _bakan = new List<Yaratik>();
        private readonly List<Vector3> _yakinEngel = new List<Vector3>();
        private bool _gizli, _yakinMob; private float _gizG;
        private float _dt, _t;

        private static float Yum(float v) { v = Mathf.Clamp01(v); return v * v * (3 - 2 * v); }
        private static float Uz(float a, float b) => Mathf.Sqrt(a * a + b * b);
        private static Vector3 Dunya(float x, float y, float h) => new Vector3(x, h, -y);

        // ------------------------------------------------------------------ kurulum
        private void OnEnable()
        {
            _kurBas = Time.realtimeSinceStartup;
            if (!kamera) kamera = Camera.main;
            _hazir = false; _ekran = Ekranlar.Yukleme; _secili = Mathf.Clamp(PlayerPrefs.GetInt(KarakterKaydi, 0), 0, KlasSayi - 1);
            kamera.cullingMask = 0; // dünya kurulana ve oyuna girilene kadar yalnız menü çizilir
            kamera.nearClipPlane = 2; kamera.farClipPlane = 200; kamera.fieldOfView = YariAci * 2 * Mathf.Rad2Deg;
            kamera.clearFlags = CameraClearFlags.SolidColor; kamera.backgroundColor = new Color(.010f, .012f, .016f);
            kamera.allowMSAA = true; kamera.allowHDR = false;

            // Yaprak ve karakter kenarları 4x kenar yumuşatma ister. Projenin ayar dosyası değişmesin diye oynarken bir kopyası kullanılır.
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u)
            {
                _eskiHat = QualitySettings.renderPipeline;
                _hat = Instantiate(u); _hat.hideFlags = HideFlags.DontSave;
                QualitySettings.renderPipeline = _hat;
            }
            AyarOku();
            _acilis = StartCoroutine(Acilis());
        }

        private void OnDisable()
        {
            _hazir = false; _acilis = null; StopAllCoroutines();
            foreach (HaritaBinaEk e in GetComponents<HaritaBinaEk>()) Destroy(e);
            foreach (HaritaBolgeEk e in GetComponents<HaritaBolgeEk>()) Destroy(e);
            if (_hat) { QualitySettings.renderPipeline = _eskiHat; Destroy(_hat); }
            FilmSil(); _c?.Sil(); ArayuzSil(); KoySil(); OnlineSil(); DovusSil(); AgacSil(); YetenekSil();
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (!transform.GetChild(i).GetComponent<Camera>()) Destroy(transform.GetChild(i).gameObject);
        }

        private void Basla() { Yer b = _v.Bazlar[_ben]; _x = b.x + 1; _y = b.y + 5; _h = _v.Yukseklik(_x, _y); }

        private void Git(float x, float y)
        {
            if (YerBul(x, y, out float X, out float Y)) { _x = X; _y = Y; _h = _v.Yukseklik(X, Y); }
        }

        /// <summary>İstenen noktanın yakınında durulabilecek yer.</summary>
        private bool YerBul(float x, float y, out float X, out float Y)
        {
            for (int r = 0; r < 40; r++)
                for (int i = 0; i < 12; i++)
                {
                    X = x + Mathf.Cos(i * .524f + 1.57f) * r; Y = y + Mathf.Sin(i * .524f + 1.57f) * r;
                    if (X > 2 && Y > 2 && X < N - 2 && Y < N - 2 && _v.Gecer(X, Y)) return true;
                }
            X = x; Y = y; return false;
        }

        private void Mesaj(string m, float sn = 4) { _mesaj = m; _mesajBitis = Time.unscaledTime + sn; }

        // ------------------------------------------------------------------ girdi
        private void Girdi(out float sx, out float sy)
        {
            sx = sy = 0;
            if (_ekran == Ekranlar.EscMenu) { MenuGirdi(); return; }
            Keyboard k = Keyboard.current; Mouse f = Mouse.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) // açık olan en üstteki şeyi kapatır, hiçbiri yoksa menüyü açar
            {
                if (_cantaAcik) CantaAcKapa(); else if (_agac) AgacAcKapa(); else if (_harita) _harita = false; else if (AracVar) AracBirak(); else { EscMenuAc(); return; }
            }
            if (k != null)
            {
                sx = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                sy = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
                if (k.qKey.wasPressedThisFrame) _hAci -= Mathf.PI / 4;
                if (k.eKey.wasPressedThisFrame) _hAci += Mathf.PI / 4;
                if (k.mKey.wasPressedThisFrame) { if (_agac) AgacAcKapa(); if (_cantaAcik) CantaAcKapa(); _harita = !_harita; }
                if (k.pKey.wasPressedThisFrame) { if (_cantaAcik) CantaAcKapa(); AgacAcKapa(); }
                if (k.iKey.wasPressedThisFrame) CantaAcKapa();
                if (k.digit5Key.wasPressedThisFrame && !SayfaAcik) UseFlask(false);
                if (k.digit6Key.wasPressedThisFrame && !SayfaAcik) UseFlask(true);
                if (k.xKey.wasPressedThisFrame) SilahDegis();
                if (!_mac && k.gKey.wasPressedThisFrame && !SayfaAcik) _silahPanel = !_silahPanel;
                if (k.lKey.wasPressedThisFrame && !SayfaAcik) FenerAcKapa();
                if (!_mac && k.tKey.wasPressedThisFrame && !SayfaAcik && Mouse.current != null && ZeminNoktasi(Mouse.current.position.ReadValue(), out float tx, out float ty)) Isinlan(tx, ty);
                if (!_mac && k.tabKey.wasPressedThisFrame && !SayfaAcik) _panel = !_panel;
                _fTus = k.fKey.isPressed; if (k.fKey.wasPressedThisFrame && !SayfaAcik) EylemYap(true);
                KeyControl[] beceri = { k.digit1Key, k.digit2Key, k.digit3Key, k.digit4Key };
                for (int i = 0; i < beceri.Length; i++) if (beceri[i].wasPressedThisFrame) BeceriBas(i);
                KeyControl[] sayi = { k.f1Key, k.f2Key, k.f3Key, k.f4Key, k.f5Key, k.f6Key, k.f7Key, k.f8Key, k.f9Key, k.f10Key }; // yalnız denemede: oyunda karakter baştan seçilir
                for (int i = 0; i < sayi.Length && !_mac; i++) if (sayi[i].wasPressedThisFrame) KarakterSec(i);
                _kosTus = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                if (k.spaceKey.wasPressedThisFrame) DodgeBas(sx, sy);
                if (!_mac && k.rKey.wasPressedThisFrame && !SayfaAcik) KampYenile();
                if (!_mac && k.nKey.wasPressedThisFrame && !SayfaAcik) KampGit();
                if (!_mac && k.hKey.wasPressedThisFrame) HareketYap("darbe-alma");
                if (!_mac && k.kKey.wasPressedThisFrame) HareketYap("olme");
            }
            if (f != null)
            {
                Vector2 p = f.position.ReadValue();
                _fare = DenemeSuruyor && _denemeFare is Vector3 df ? (Vector2)kamera.WorldToScreenPoint(df) : p; _fareVar = true;
                float w = f.scroll.ReadValue().y;
                if (w != 0 && !_agac && !_cantaAcik && Application.isFocused) _hUz = Mathf.Clamp(_hUz * (w > 0 ? .9f : 1.11f), 42, 170);
                bool arac = AracVar; KoyFare(f, p); // inşa aracı seçiliyken fare köyündür: sol tık inşa eder, sağ tık aracı bırakır
                if (f.leftButton.wasPressedThisFrame && !SayfaAcik && !ArayuzdeMi(p) && !KoyTik(p))
                { _saldiriTus = true; SaldiriBas(); }
                if (f.leftButton.wasReleasedThisFrame) SaldiriBirak();
                if (f.rightButton.wasPressedThisFrame && !arac && !SayfaAcik && !ArayuzdeMi(p)) BlokBas();
                if (f.rightButton.wasReleasedThisFrame) BlokBirak();
            }
        }

        private void KarakterSec(int i) { if (i == _secili) return; KesBirak(); _secili = i; _ad = "bekleme"; _an = 0; _c.KlasSec(i); DovusKarakterSec(); }

        // ------------------------------------------------------------------ kare
        private void Update()
        {
            OnlineAl();
            if (!DunyaAcik) { if (_ekran == Ekranlar.AnaMenu) MenuGirdi(); else if (_ekran == Ekranlar.Film) FilmIlerle(); return; }
            _dt = Mathf.Min(.05f, Time.deltaTime); _t = Time.time;
            Girdi(out float sx, out float sy);
            if (DenemeYon.sqrMagnitude > 0) { sx = DenemeYon.x; sy = DenemeYon.y; }
            _aci += (_hAci - _aci) * Mathf.Min(1, _dt * 9); _uz += (_hUz - _uz) * Mathf.Min(1, _dt * 7);
            DovusIlerle(sx, sy, Uz(sx, sy)); _baglanti?.Flush(); KoyAksin();

            if (saatAksin && !Misafir) { saat += _dt / 12; if (saat >= 24) { saat -= 24; _gunNo++; } }
            _h += (_v.Yukseklik(_x, _y) - _h) * Mathf.Min(1, _dt * 14);
            Isik();
            float hg = _sisYok ? 5000 : (26 - (11 - (FenerYanik ? _esyaAyar.LanternSight : 0)) * Yum((_gece - .4f) / .6f) + Mathf.Min(9, Mathf.Max(0, _h - 2) * 1.3f)) * (float)Guc(Ben).Sight;
            _gorus += (hg - _gorus) * (_sisYok ? 1 : Mathf.Min(1, _dt * 3));
            if (!Online) DunyaAksin(); else if (!Misafir) OdaKaynak();
            if (_t - _sonAn > .13f) { _sonAn = _t; if (!_sisYok) GorGuncelle(); }
            KazSurdur(); Cikis();
            if (_mesaj.Length > 0 && Time.unscaledTime > _mesajBitis) _mesaj = "";
        }

        private void LateUpdate()
        {
            if (!DunyaAcik) return;
            var yon = Quaternion.Euler(Pitch * Mathf.Rad2Deg, _aci * Mathf.Rad2Deg, 0);
            kamera.transform.SetPositionAndRotation(Dunya(_x, _y, _h + 1) - yon * Vector3.forward * _uz, yon);
            Shader.SetGlobalVector("_HCam", new Vector4(_x, _y)); Shader.SetGlobalFloat("_HYaw", _aci);
            Shader.SetGlobalFloat("_HZaman", _t); Shader.SetGlobalFloat("_HGor", _gorus);
            CanliDiz(); YaratikDiz(); KarakterDiz(); LekeDiz(); IzDiz(); EfektDiz(); KoyDiz();
        }

        // ------------------------------------------------------------------ gün döngüsü
        // saat, ortam ışığı, güneş, doygunluk, gölge, gece (0-1)
        private static readonly float[][] Gun =
        {
            new[] { 0, .07f, .09f, .15f, 0, 0, 0, .5f, 0, 1 }, new[] { 5, .05f, .065f, .11f, 0, 0, 0, .5f, 0, 1 },
            new[] { 7, .30f, .31f, .36f, .34f, .24f, .17f, .62f, .35f, .5f }, new[] { 12, .46f, .47f, .45f, .52f, .48f, .38f, .78f, .5f, .12f },
            new[] { 16, .38f, .36f, .34f, .52f, .40f, .26f, .76f, .5f, .25f }, new[] { 18.5f, .27f, .21f, .24f, .50f, .25f, .14f, .74f, .45f, .75f },
            new[] { 20.3f, .075f, .08f, .13f, .03f, .03f, .06f, .55f, 0, 1 }, new[] { 24, .07f, .09f, .15f, 0, 0, 0, .5f, 0, 1 }
        };
        private float _gece = .3f;
        private readonly Vector4[] _lamba = new Vector4[8];

        private void Isik()
        {
            float s = IsikSaati; int i = 0; while (i < Gun.Length - 2 && Gun[i + 1][0] <= s) i++;
            float[] a = Gun[i], b = Gun[i + 1]; float f = Yum((s - a[0]) / (b[0] - a[0]));
            float M(int j) => a[j] + (b[j] - a[j]) * f;
            _gece = M(9);
            Shader.SetGlobalVector("_HAmb", new Vector4(M(1), M(2), M(3))); Shader.SetGlobalVector("_HGunes", new Vector4(M(4), M(5), M(6)));
            Shader.SetGlobalFloat("_HDoy", M(7)); Shader.SetGlobalFloat("_HGolG", M(8));
            Shader.SetGlobalVector("_HGolge", new Vector4(Mathf.Clamp((s - 12) / 6, -1, 1) * 1.25f, .42f));

            float ti = .93f + .05f * Mathf.Sin(_t * 11) + .04f * Mathf.Sin(_t * 27);
            for (int j = 0; j < 8; j++) _lamba[j] = new Vector4(0, 0, 1, 0);
            _lamba[0] = new Vector4(_x, _y + .3f, FenerYanik ? _esyaAyar.LanternLight : 11 + _gece * 2, Yum((_gece - .45f) / .4f) * ti);
            // en yakın yedi ateş
            Span<float> uz = stackalloc float[8]; for (int j = 0; j < 8; j++) uz[j] = float.MaxValue;
            foreach (Nokta q in _v.Isiklar) IsikEkle(uz, q.x, q.y, q.r, ti);
            foreach (Rakip r in _otekiler) if (r.Fenerli && _sim.Fighters[r.Id].IsAlive) IsikEkle(uz, r.GX, r.GY, _esyaAyar.LanternLight, ti);
            foreach (Yaratik m in _v.Yaratiklar) // fener ve ocak
                if (_yar.IsLampOn(m.C)) IsikEkle(uz, m.gx, m.gy, 9, ti); else if (m.C.Species == Species.Hearth && m.Var) IsikEkle(uz, m.gx, m.gy, m.b * 1.7f, ti);
            if (_savaslar != null) // tecrübe topu: çok olsa da en yakın ikisi aydınlatır
            {
                int a1 = -1, a2 = -1; float d1 = 30, d2 = 30;
                for (int j = 0; j < _savaslar.Orbs.All.Count; j++) { float d = Uz(_savaslar.Orbs.All[j].X - _x, _savaslar.Orbs.All[j].Y - _y); if (d < d1) { a2 = a1; d2 = d1; a1 = j; d1 = d; } else if (d < d2) { a2 = j; d2 = d; } }
                if (a1 >= 0) IsikEkle(uz, _savaslar.Orbs.All[a1].X, _savaslar.Orbs.All[a1].Y, 5, 1); if (a2 >= 0) IsikEkle(uz, _savaslar.Orbs.All[a2].X, _savaslar.Orbs.All[a2].Y, 5, 1);
            }
            Shader.SetGlobalVectorArray("_HLamba", _lamba);
        }

        /// <summary>En yakın yedi ışığın arasına yakınlık sırasıyla koyar.</summary>
        private void IsikEkle(Span<float> uz, float x, float y, float r, float titreme)
        {
            float d = Uz(x - _x, y - _y); if (d >= uz[7]) return;
            int j = 7; while (j > 1 && uz[j - 1] > d) { uz[j] = uz[j - 1]; _lamba[j] = _lamba[j - 1]; j--; }
            uz[j] = d; _lamba[j] = new Vector4(x, y, r, (.15f + 1.15f * _gece * _gece) * titreme);
        }

        // ------------------------------------------------------------------ savaş sisi
        private bool Acik(Yer p) => (Mathf.FloorToInt(saat / 4) + p.no) % 3 == 0; // ortak kapılar 4 saatte bir değişir
        private bool Gorur(float x, float y, float e = 0) => _sisYok || Uz(x - _x, y - _y) < _gorus * .92f + e;
        private void SisIsle() => _c.KesifYaz(_sis);

        private void Isaretle(float x, float y, float r)
        {
            float R = r / SisK, cx = x / SisK, cy = y / SisK;
            for (int j = Mathf.Max(0, Mathf.FloorToInt(cy - R)); j <= Mathf.Min(SisN - 1, cy + R); j++)
                for (int i = Mathf.Max(0, Mathf.FloorToInt(cx - R)); i <= Mathf.Min(SisN - 1, cx + R); i++)
                {
                    var v = (byte)(Mathf.Clamp01((R - Uz(i - cx, j - cy)) / 2.5f) * 255); int k = j * SisN + i;
                    if (v > _sis[k]) _sis[k] = v;
                }
        }

        /// <summary>Görüş alanındakilerin "son görülen hâli" güncellenir; dışarıdakiler olduğu gibi kalır.</summary>
        private void GorGuncelle()
        {
            Isaretle(_x, _y, _gorus * .95f);
            foreach (Kaynak p in _v.Kaynaklar) if (Gorur(p.x, p.y)) { p.kesif = true; p.gMik = p.mik; }
            foreach (Yer p in _v.Yerler)
            {
                if (Gorur(p.x, p.y, p.r * .5f)) { p.kesif = true; if (p.t == "baz") p.gSev = p.sev; if (p.t == "cikis") p.gAcik = Acik(p); }
                if (p.t != "kule" || p.acildi || Uz(p.x - _x, p.y - _y) >= 8) continue;
                p.acildi = true; Isaretle(p.x, p.y, 95);
                foreach (Kaynak q in _v.Kaynaklar) if (!q.kesif && Uz(q.x - p.x, q.y - p.y) < 88) { q.kesif = true; q.gMik = q.mik; }
                foreach (Yer q in _v.Yerler) if (!q.kesif && Uz(q.x - p.x, q.y - p.y) < 88) { q.kesif = true; q.gSev = q.sev; q.gAcik = q.t == "cikis" && Acik(q); }
                Mesaj(p.ad + " çevreyi açtı");
            }
            SisIsle();
        }

        /// <summary>Sen bakmazken dünya değişir.</summary>
        private void DunyaAksin()
        {
            if (_t - _sonSim > .7f)
            {
                _sonSim = _t;
                for (int i = 0; i < 3; i++)
                {
                    Kaynak p = _v.Kaynaklar[Rastgele.Range(0, _v.Kaynaklar.Length)];
                    if (p.Yatak != null || Gorur(p.x, p.y, 6)) continue; // altın yatağı yalnız kazılarak azalır, geri dolmaz
                    if (p.mik > 0 && Rastgele.value < .5f) p.mik--; else if (p.mik < p.max) p.mik++;
                }
            }
            if (_t - _sonBuyu > 22) { _sonBuyu = _t; Yer b = _v.Bazlar[Rastgele.Range(0, _v.Bazlar.Length)]; if (b.no != _ben && b.sev < 5) b.sev++; }
        }

        // ------------------------------------------------------------------ kaynak toplama ve çıkış
        private string Eylem(out Kaynak kaynak, out Vector3 yer, out float sn)
        {
            kaynak = null; yer = default; sn = 0; float m = 5.2f;
            string kamp = KampEylem(out _); if (kamp != null) return kamp;
            if (OrtakYakin(out SharedDrop od)) return OrtakAd(od.What) + " al (F)";
            if (YakinEsya() is GroundItem yerde) return yerde.Item.Name + " al (F)";
            if (MadenYakin() is Mine md) return "Maden binasından al (F), " + md.Stored + " altın";
            if (!Olu && YiginYakin() is Yigin yg) return yg.Ad + " al (F)";
            foreach (Kaynak p in _v.Kaynaklar) { float d = Uz(p.x - _x, p.y - _y); if (d < m && p.mik > 0) { m = d; kaynak = p; } }
            if (kaynak != null) return kaynak.Yatak != null ? "Altın kaz (F basılı)" : _v.Turler[kaynak.tur].ad + " topla (F)";
            foreach (Yer p in _v.Yerler)
            {
                if (p.t == "baz" && p.no == _ben && Uz(p.x - _x, p.y - 11 - _y) < 5) { yer = new Vector3(p.x, p.y - 11, 6); sn = 5; return "Base’inden çıkış yap (F)"; }
                if (p.t == "cikis" && Uz(p.x - _x, p.y - _y) < p.r && Acik(p)) { yer = new Vector3(p.x, p.y, p.r + 1); sn = 8; return "Buradan çık (F)"; }
            }
            if (KesiyorMu || _oltaIs != OltaIsi.Yok) return null;
            Tree a = YakinAgacim(); if (a != null) return AgacYazi(a) + " (F basılı)";
            return OltaNe(out _) == OltaIsi.Yok ? null : "Balık tut (F basılı)";
        }


        /// <param name="tus">F tuşundan mı? Ekrandaki düğmeyle başlayan kesme tuş tutmayı beklemez.</param>
        private void EylemYap(bool tus = false)
        {
            if (KampEylemYap() || OrtakAl() || YerdenAl() || Eylem(out Kaynak k, out Vector3 yer, out float sn) == null) return;
            if (!Olu && YiginYakin() != null) { EsyaKomut(ItemAction.Loot); return; }
            if (MadenYakin() is Mine md) { MadenAl(md); return; }
            if (k?.Yatak != null) { AltinKaz(k); return; }
            if (k == null && sn == 0) { Tree a = YakinAgacim(); if (a != null) KesBasla(a, !tus); else OltaBasla(!tus); return; }
            if (k != null)
            {
                if (_t - _toplaAn < .35f / (float)(Gucum.Scale(SkillStat.GatherSpeed) * Guc(Ben).GatherRate)) return;
                _toplaAn = _t; if (Misafir) { OdaKomut(RoomAction.Gather, KaynakNo(k)); return; } k.mik--; int ver = Mathf.Max(1, k.ver); _canta[k.tur] += ver;
                Mesaj("+" + ver + " " + _v.Turler[k.tur].ad + (k.mik > 0 ? "" : k.t == "altin" ? ". Bu nokta bitti" : ". Bu nokta bitti, zamanla yenilenir"), 2.5f);
            }
            else if (!_sayacVar) { _sayacVar = true; _sayacYer = yer; _sayac = sn; }
        }

        private void Cikis()
        {
            if (!_sayacVar) return;
            if (_mac && Olu) { _sayacVar = false; return; }
            if (Uz(_x - _sayacYer.x, _y - _sayacYer.y) > _sayacYer.z) { _sayacVar = false; Mesaj("Alandan ayrıldın, çıkış iptal"); return; }
            _sayac -= _dt * (float)(Gucum.Scale(SkillStat.ExtractionSpeed) * Guc(Ben).ExtractionRate); Mesaj("Çıkışa " + Mathf.CeilToInt(_sayac), 1);
            if (_sayac > 0) return;
            if (_mac) { MacBit(true); return; }
            _sayacVar = false; int n = 0;
            for (int i = 0; i < _canta.Length; i++) { n += _canta[i]; _depo[i] += _canta[i]; _canta[i] = 0; }
            if (Online) // oda sürer: yalnız çıkanın kaynağı kurtulur, kendisi kapıda yeniden başlar
            {
                string acilan = BlueprintAc(); Dogus(OnlineDogus); Mesaj((n > 0 ? "Çıkış başarılı, " + n + " kaynak çıkardın" : "Çıkış başarılı") + (acilan.Length > 0 ? ". Yeni blueprint: " + acilan : ""), 8); return;
            }
            string plan = BlueprintAc(); MacBitti(); Basla(); YeniKosu();
            Mesaj((n > 0 ? "Çıkış başarılı, " + n + " kaynak çıkardın" : "Çıkış başarılı") + (plan.Length > 0 ? ". Yeni blueprint: " + plan : ". Yeni maç başladı"), 8);
        }

        private void BaskaBase()
        {
            MacBitti(); _ben = (_ben + 1) % _v.Bazlar.Length; Array.Clear(_sis, 0, _sis.Length);
            foreach (Yer p in _v.Yerler) { p.kesif = p.acildi = false; p.gSev = 0; }
            foreach (Kaynak p in _v.Kaynaklar) { p.kesif = false; p.gMik = -1; }
            Array.Clear(_canta, 0, _canta.Length); Array.Clear(_depo, 0, _depo.Length);
            _sayacVar = false; Basla(); YeniKosu(); Mesaj(_v.Bazlar[_ben].ad + " ile başladın, sis sıfırlandı");
        }

        private void SisAcKapa()
        {
            _sisYok = !_sisYok; if (!_sisYok) _gorus = 30;
            Mesaj(_sisYok ? "Test modu: bütün harita açık, uzağa M ya da T ile ışınlan" : "Sis geri geldi");
        }

        // ------------------------------------------------------------------ çarpışma
        private Vector3 KaynakEngel(Kaynak p, int i) =>
            new Vector3(p.x + p.yer[i].a, p.y + p.yer[i].b - .1f, _v.Turler[p.tur].boy * p.yer[i].s * (p.t == "lif" || p.t == "sifali" ? .2f : .33f));
        private static Vector2 CadirYer(Yer p, int i) { float a = i * 1.257f + .63f; return new Vector2(p.x + Mathf.Cos(a) * 8.6f, p.y + Mathf.Sin(a) * 8.2f + .2f); }

        private void YakinEngel()
        {
            _yakinEngel.Clear();
            foreach (Kaynak p in _v.Kaynaklar)
            {
                if (Mathf.Abs(p.x - _x) >= 8 || Mathf.Abs(p.y - _y) >= 8) continue;
                for (int i = 0; i < p.mik && i < p.yer.Length; i++)
                    _yakinEngel.Add(KaynakEngel(p, i));
            }
            DovusEngeli();
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && !Koruyucum(m.C) && Mathf.Abs(m.x - _x) < 8 && Mathf.Abs(m.y - _y) < 8) _yakinEngel.Add(new Vector3(m.x, m.y, m.Govde));
            foreach (Yer p in _v.Bazlar)
                if (Uz(p.x - _x, p.y - _y) < 24)
                    for (int i = 0; i < Mathf.Min(5, p.sev); i++)
                    {
                        Vector2 c = CadirYer(p, i);
                        _yakinEngel.Add(new Vector3(c.x - .9f, c.y, 1.6f)); _yakinEngel.Add(new Vector3(c.x + .9f, c.y, 1.6f));
                    }
            foreach (Mine m in _madenler.All) { Kaynak k = _v.Kaynaklar[m.Node]; if (Mathf.Abs(k.x - _x) < 8 && Mathf.Abs(k.y - _y) < 10) _yakinEngel.Add(new Vector3(k.x, k.y - MadenOnu - .6f, 1.7f)); }
            if (_dizili) for (int i = 0; i < KlasSayi; i++) { Vector2 d = DizYer(i); _yakinEngel.Add(new Vector3(d.x, d.y, .6f)); }
        }

        private static float Ittir(ref float X, ref float Y, float ex, float ey, float er)
        {
            float a = X - ex, b = Y - ey, d = Uz(a, b); if (d == 0) d = .001f;
            float g = er + Govde - d; if (g <= 0) return 0;
            X += a / d * g; Y += b / d * g; return g;
        }

        /// <summary>Nesneye değince içinden geçmez, kenarından kayar.</summary>
        private void Yuru(float vx, float vy)
        {
            float X = _x, Y = _y;
            if (_v.ZeminUygun(X + vx, Y)) X += vx;
            if (_v.ZeminUygun(X, Y + vy)) Y += vy;
            YakinEngel(); float en = 0;
            for (int k = 0; k < 6; k++)
            {
                en = 0;
                foreach (int i in _v.Engeller(X, Y)) { Vector4 e = _v.Engel(i); en = Mathf.Max(en, Ittir(ref X, ref Y, e.x, e.y, e.z)); }
                foreach (Vector3 e in _yakinEngel) en = Mathf.Max(en, Ittir(ref X, ref Y, e.x, e.y, e.z));
                en = Mathf.Max(en, Mathf.Max(KoyIttir(ref X, ref Y), KampIttir(ref X, ref Y)));
                if (en <= .01f) break;
            }
            if (en < .12f && _v.ZeminUygun(X, Y)) { _x = X; _y = Y; }
        }

        // ------------------------------------------------------------------ canlı nesneler ve yaratıklar
        private void Ekle(DizAgi a, string ad, float x, float y, float z, float boy, bool ters) => a.Ekle(x, y, z, boy, _v.Cizim[ad], 8, .1202f, ters);
        private void Ekle(DizAgi a, int no, float x, float y, float z, float boy, bool ters) => a.Ekle(x, y, z, boy, no, 8, .1202f, ters);

        private void CanliDiz()
        {
            DizAgi O = _c.Canli; O.Temizle(); const float U = 100;
            foreach (Kaynak p in _v.Kaynaklar)
            {
                if (Mathf.Abs(p.x - _x) > U || Mathf.Abs(p.y - _y) > U) continue;
                int m = Gorur(p.x, p.y) ? p.mik : p.gMik; if (m < 0) continue;
                KaynakTuru t = _v.Turler[p.tur];
                for (int i = 0; i < p.yer.Length; i++)
                {
                    KaynakParca q = p.yer[i];
                    Ekle(O, i < m ? t.dolu : t.bos, p.x + q.a, p.y + q.b, _v.Yukseklik(p.x + q.a, p.y + q.b), -(i < m ? t.boy * q.s : 1.5f * q.s), q.f);
                }
            }
            foreach (Yer p in _v.Yerler)
            {
                if (Mathf.Abs(p.x - _x) > U || Mathf.Abs(p.y - _y) > U) continue;
                bool g = Gorur(p.x, p.y, p.r); if (!g && !p.kesif) continue;
                if (p.t == "cikis") Ekle(O, (g ? Acik(p) : p.gAcik) ? "kapi" : "kapiK", p.x, p.y - 1, _v.Yukseklik(p.x, p.y - 1), -11, false);
                if (p.t != "baz") continue;
                Ekle(O, "bayrak" + p.no, p.x - 6.6f, p.y + 2, _v.Yukseklik(p.x - 6.6f, p.y + 2), 6, false);
                Ekle(O, p.no == _ben ? "kapi" : "kapiK", p.x, p.y - 12.6f, _v.Yukseklik(p.x, p.y - 12.6f), -8, false);
                for (int i = 0; i < Mathf.Min(5, g ? p.sev : p.gSev); i++)
                {
                    float a = i * 1.257f + .63f, X = p.x + Mathf.Cos(a) * 8.6f, Y = p.y + Mathf.Sin(a) * 8.2f + .6f;
                    Ekle(O, "cadir", X, Y, _v.Yukseklik(X, Y), -6.4f, i % 2 > 0);
                }
            }
            KampCanli(O); BaseCanli(O);
            // adım tozu
            int ayak = Mathf.FloorToInt(_adim / Mathf.PI);
            if (_adim > 0 && ayak != _sonAyak) { _sonAyak = ayak; _toz.Add(new Vector3(_x + (ayak % 2 != 0 ? .45f : -.45f), _y + .1f, 0)); }
            for (int i = _toz.Count - 1; i >= 0; i--)
            {
                Vector3 q = _toz[i]; q.z += _dt; if (q.z >= .38f) { _toz.RemoveAt(i); continue; }
                _toz[i] = q;
                Ekle(O, "toz", q.x, q.y, _v.Yukseklik(q.x, q.y) + q.z * .8f, -(.55f + q.z * 2.4f) * (q.z > .24f ? 1 - (q.z - .24f) * 5 : 1), false);
            }
            _gizli = Benim.IsHidden; AgacDiz();
            _gizG += ((_gizli || GolgeInfazi(Benim) ? 1 : 0) - _gizG) * Mathf.Min(1, _dt * 8);
            O.Yaz();
        }

        // ------------------------------------------------------------------ karakterler
        private Vector2 DizYer(int i) => new Vector2(_v.Bazlar[_ben].x - 11.55f + i * 3.3f, _v.Bazlar[_ben].y - 5.4f);
        /// <summary>Yokuşta ayak zemine gömülmesin.</summary>
        private float AyakYuk(float x, float y, float h) => Mathf.Max(h, _v.Yukseklik(x - Mathf.Sin(_aci) * .5f, y + Mathf.Cos(_aci) * .5f) - .05f);

        private void KarakterDiz()
        {
            _c.KenarIsigi(_kenar && _gece > .62f); foreach (DizAgi a in _c.Yetenek) a.Temizle(); _c.Kopya.Temizle(); _c.Elde.Temizle(); _c.EldeBen.Temizle();
            for (int i = 0; i < _c.Dizili.Length; i++)
            {
                DizAgi d = _c.Dizili[i]; d.Temizle(); Vector2 y = DizYer(i); foreach (Rakip r in _otekiler) if (GorunusKlas(r.Id) == i) RakipDiz(d, r);
                if (_dizili && i < KlasSayi && Gorur(y.x, y.y))
                {
                    // dizilenler nefes alır; sen saldırınca, zıplayınca, yuvarlanınca hepsi aynısını kendi çizimiyle yapar
                    bool taklit = !Serbest; string ad = taklit ? _ad == Atak ? _v.KlasAni[i].saldiri : _ad : "bekleme"; Hareket A = _v.Ani[i][ad];
                    int k = taklit ? Mathf.Min(A.n - 1, (int)(Oran * A.n)) : (int)(_t * 1000 / A.ms + i) % A.n;
                    KarakterEkle(d, _c.Elde, i, null, ad, k, y.x, y.y, AyakYuk(y.x, y.y, _v.Yukseklik(y.x, y.y)), taklit ? _yon : 1, taklit && _yon == 0 && _sol);
                }
                d.Yaz();
            }
            _c.Oyuncu.Temizle();
            int yetenek = YetenekKaresi(Benim);
            if (yetenek >= 0) YetenekKareDiz(GorunusKlas(Ben), yetenek, _x, _y, AyakYuk(_x, _y, _h), _yon, _yon == 0 && _sol);
            else HucreEkle(_c.Oyuncu, _c.EldeBen, GorunusKlas(Ben), Benim, KareNo(), _ad, _x, _y, AyakYuk(_x, _y, _h), _yon, _yon == 0 && _sol, Egim());
            _c.Oyuncu.Yaz(); _c.Elde.Yaz(); _c.EldeBen.Yaz(); _c.Gizlilik(GorunusKlas(Ben), _gizG); _c.KlasSec(GorunusKlas(Ben)); foreach (DizAgi a in _c.Yetenek) a.Yaz(); KopyaDiz(); _c.Kopya.Yaz(); TaretDiz(_c.Taret);
        }

        /// <summary>Ayak altındaki temas gölgesi.</summary>
        private void LekeDiz()
        {
            _c.Leke.Temizle();
            void K(float x, float y, float b)
            {
                float X = x - Mathf.Sin(_aci) * .21f * b, Y = y + Mathf.Cos(_aci) * .21f * b;
                Ekle(_c.Leke, "leke", X, Y, _v.Yukseklik(X, Y), -b, false);
            }
            foreach (Rakip r in _otekiler) if (Gorunur(r.Id)) K(r.GX, r.GY, _sim.Fighters[r.Id].IsAlive ? 3.6f : 4.4f);
            K(_x, _y, _ad == "olme" ? 4.4f : 3.6f);
            if (_dizili) for (int i = 0; i < KlasSayi; i++) { Vector2 d = DizYer(i); if (Gorur(d.x, d.y)) K(d.x, d.y, 3.6f); }
            foreach (Turret t in _taret.Turrets) if (_taretIz[t.Slot] != null) { Vector2 p = TaretYeri(t.Slot); if (Gorur(p.x, p.y)) K(p.x, p.y, 3.4f); }
            foreach (Yaratik m in _v.Yaratiklar) if (m.Var && Uz(m.gx - _x, m.gy - _y) < Mathf.Min(80, _gorus * .93f)) K(m.gx, m.gy, m.b * m.Tur.golge * (1 - m.C.Sink * .6f));
            _c.Leke.Yaz();
        }

        // ------------------------------------------------------------------ editör denemesi (AjanKoprusu "harita-dene")
        [System.NonSerialized] public Vector2 DenemeYon;
        [System.NonSerialized] public bool DenemeSuruyor;
        public string Dene(string satir)
        {
            string[] p = satir.Split(' ');
            if (!_hazir) return "henüz yükleniyor";
            if (p[0] == "menu") return MenuDene(p);
            if (p[0] == "online") return OnlineDene(p);
            if (p[0] == "mac") return MacDene(p);
            if (_ekran == Ekranlar.AnaMenu || _ekran == Ekranlar.Film) OyunaGir(false); // denemeler filmi ve menüyü atlar
            if (p[0] == "koy") return KoyDene(p);
            if (p[0] == "yaratik") return YaratikDene(p);
            float S(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
            switch (p[0])
            {
                case "isinlan": Isinlan(S(1), S(2)); break;
                case "git": Git(S(1), S(2)); GorGuncelle(); break;
                case "saat": saat = S(1); saatAksin = false; _isik = Isiklama.Dongu; break; // denemede geçicidir, kayda yazılmaz
                case "isik": IsikSec((Isiklama)(int)S(1)); break;
                case "cali": Git(_v.Calilar[(int)S(1)].x, _v.Calilar[(int)S(1)].y); GorGuncelle(); break;
                case "yuru": DenemeYon = new Vector2(S(1), S(2)); break;
                case "yap": HareketYap(p[1]); break;
                case "bak": Bak(S(1), S(2)); break;
                case "uzak": _hUz = _uz = S(1); break;
                case "sinif": KarakterSec((int)S(1)); break;
                case "diz": _dizili = !_dizili; break;
                case "harita": _harita = !_harita; break;
                case "panel": _panel = !_panel; break;
                case "sis": SisAcKapa(); break;
                case "eylem": EylemYap(); break;
                case "dovus": return DovusDene(p);
                case "agac": return AgacDene(p);
                case "yetenek": return YetenekDene(p);
                case "beceri": return BeceriDene(p);
                case "kamp": return KampDene(p);
                case "boss": return BossDene(p);
                case "esya": return EsyaDene(p);
            }
            return $"konum {_x:0.0} {_y:0.0} yuk {_h:0.0} hareket {_ad} yon {_yon} sol {_sol} gorus {_gorus:0.0} fps {1 / Mathf.Max(.0001f, Time.smoothDeltaTime):0} mesaj {_mesaj} gizli {_gizli} saat {saat:0.00} isik {_isik} gece {_gece:0.00} bakan {_bakan.Count}";
        }
    }
}
