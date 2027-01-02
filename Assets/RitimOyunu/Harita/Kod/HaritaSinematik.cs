using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Açılış filmi ve ana menünün arkasında dönen görüntü. Film oyun açılınca bir kez oynar, herhangi bir tuş geçer; son karesi
    /// menü döngüsünün ilk karesidir. Videolar Tools/Sinematik ile çekilir. Video açılamazsa menü eskisi gibi resimle gelir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private const float FilmBekle = 6, FilmTusGecikme = .4f; // saniye: video bu sürede başlamazsa menüye geçilir
        private const float MenuSesi = .9f;
        private static bool _filmOynadi; // oyundan menüye dönünce yeniden oynamasın

        /// <summary>Oyuna her girişte film yeniden oynar. Editörde Play durunca statik alanlar silinmediği için elle sıfırlanır.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void FilmSifirla() => _filmOynadi = false;

        private VideoPlayer _film, _menuFilm; private AudioSource _filmSes, _menuSes; private RenderTexture _filmDoku, _menuDoku;
        private float _filmBas; private bool _filmAcildi, _sonKare;

        /// <summary>Dünya yüklenince: ilk açılışta film, sonra menü.</summary>
        private void FilmYaDaMenu()
        {
            _menuFilm = Oynatici("MenuDongu", true, out _menuSes, out _menuDoku); if (_menuFilm) _menuFilm.Prepare();
            var ses = Resources.Load<AudioClip>("Harita/MenuSes"); if (ses) { _menuSes = _menuSes ? _menuSes : gameObject.AddComponent<AudioSource>(); _menuSes.clip = ses; _menuSes.loop = true; _menuSes.playOnAwake = false; _menuSes.spatialBlend = 0; _menuSes.volume = MenuSesi; }
            if (!_filmOynadi) _film = Oynatici("AcilisFilmi", false, out _filmSes, out _filmDoku);
            if (!_film) { MenuyuAc(); return; }
            _filmOynadi = true; _filmAcildi = false; _filmBas = Time.unscaledTime; _ekran = Ekranlar.Film; _film.Play();
        }

        private VideoPlayer Oynatici(string ad, bool dongu, out AudioSource ses, out RenderTexture doku)
        {
            ses = null; doku = null; var klip = Resources.Load<VideoClip>("Harita/" + ad); if (!klip) return null;
            var g = new GameObject(ad) { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false);
            doku = new RenderTexture((int)klip.width, (int)klip.height, 0) { hideFlags = HideFlags.DontSave }; doku.Create();
            RenderTexture eski = RenderTexture.active; RenderTexture.active = doku; GL.Clear(false, true, Color.black); RenderTexture.active = eski;
            ses = g.AddComponent<AudioSource>(); ses.playOnAwake = false; ses.spatialBlend = 0;
            var v = g.AddComponent<VideoPlayer>(); v.playOnAwake = false; v.source = VideoSource.VideoClip; v.clip = klip; v.isLooping = dongu; v.skipOnDrop = true;
            v.renderMode = VideoRenderMode.RenderTexture; v.targetTexture = doku; v.aspectRatio = VideoAspectRatio.Stretch;
            if (!dongu && klip.audioTrackCount > 0) { v.audioOutputMode = VideoAudioOutputMode.AudioSource; v.controlledAudioTrackCount = 1; v.EnableAudioTrack(0, true); v.SetTargetAudioSource(0, ses); }
            else v.audioOutputMode = VideoAudioOutputMode.None;
            v.errorReceived += (p, hata) => { Debug.LogWarning("Video açılamadı: " + ad + ": " + hata); if (p == _film && _ekran == Ekranlar.Film) MenuyuAc(); };
            v.loopPointReached += p => { if (p == _film && _ekran == Ekranlar.Film) MenuyuAc(); };
            return v;
        }

        /// <summary>Film oynarken her kare: bir tuşa basılınca ya da video hiç başlamazsa menü gelir.</summary>
        private void FilmIlerle()
        {
            _filmAcildi |= _film && _film.frame > 0; float gecen = Time.unscaledTime - _filmBas;
            bool tus = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)
                || Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
            if (!_film || tus && gecen > FilmTusGecikme || !_filmAcildi && gecen > FilmBekle) MenuyuAc();
        }

        private void MenuyuAc()
        {
            _ekran = Ekranlar.AnaMenu; _sayfa = Sayfalar.Kok; _menuSec = 0; _menuBas = false;
            _sonKare = _film && _film.frame > 0 && _film.frame + 3 >= (long)_film.frameCount; if (_film) { _film.Stop(); if (_filmSes) _filmSes.Stop(); } // doku son kareyi tutar
            if (_menuFilm) _menuFilm.Play(); if (_menuSes && _menuSes.clip) _menuSes.Play();
            if (_lobiAc) { _lobiAc = false; SayfaSec(Sayfalar.Lobi); }
        }

        private void FilmEkrani()
        {
            Kutu(new Rect(0, 0, _gen, _yuk), Color.black); Resim(_filmDoku);
            float t = Time.unscaledTime - _filmBas; if (t > 1 && t < 5) Yazi(new Rect(_gen - 420, _yuk - 40, 400, 24), "Geçmek için bir tuşa bas", 16, new Color(Kagit.r, Kagit.g, Kagit.b, Mathf.Clamp01(Mathf.Min(t - 1, 5 - t)) * .8f), TextAnchor.UpperRight);
        }

        /// <summary>Menünün arkası: döngü hazırsa döngü; değilse filmin son karesi, o da yoksa resim.</summary>
        private void MenuArkasi()
        {
            if (_menuFilm && _menuFilm.frame > 0) Resim(_menuDoku); else if (_sonKare && _filmDoku) Resim(_filmDoku); else Resim(_menuResim);
        }

        /// <summary>Oyuna girince ya da sahne kapanınca: videolar ve dokuları bellekten çıkar.</summary>
        private void FilmSil()
        {
            foreach (VideoPlayer v in new[] { _film, _menuFilm }) if (v) { v.Stop(); v.targetTexture = null; Destroy(v.gameObject); }
            foreach (RenderTexture d in new[] { _filmDoku, _menuDoku }) if (d) { d.Release(); Destroy(d); }
            if (_menuSes) { _menuSes.Stop(); Destroy(_menuSes); }
            _film = _menuFilm = null; _filmDoku = _menuDoku = null; _filmSes = _menuSes = null; _filmAcildi = _sonKare = false;
        }

        private string FilmDene(string[] p)
        {
            if (p.Length > 2 && p[2] == "gec" && _ekran == Ekranlar.Film) MenuyuAc();
            string D(VideoPlayer v) => v ? v.frame + "/" + v.frameCount + (v.isPlaying ? " oynuyor" : " durdu") : "yok";
            return _ekran + ", film " + D(_film) + (_filmSes ? " ses " + _filmSes.isPlaying : "") + ", döngü " + D(_menuFilm) + ", menü sesi " + (_menuSes && _menuSes.isPlaying);
        }
    }
}
