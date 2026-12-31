using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace RitimOyunu.Game.Online.Client
{
    /// <summary>
    /// İnternette kodla girilen oda. Odayı kuran kodu alır, arkadaşına söyler; veriler Unity'nin aracı sunucusundan geçer,
    /// bu yüzden modem ayarı gerekmez. Projenin bir Unity Cloud projesine bağlı olmasını ister. Kişisel hesap sormaz.
    /// </summary>
    public sealed class OnlineRoom
    {
        private sealed class Handler : INetworkHandler
        {
            public OnlineLink Link;

            public Task StartAsync(NetworkConfiguration c)
            {
                Link = c.Role == NetworkRole.Client ? OnlineLink.JoinRelay(c.RelayServerData) : OnlineLink.HostRelay(c.RelayServerData);
                return Task.CompletedTask;
            }

            public Task StopAsync()
            {
                Link?.Dispose();
                return Task.CompletedTask;
            }
        }

        private readonly ISession _session;

        public string Code => _session.Code;
        public OnlineLink Link { get; }

        private OnlineRoom(ISession session, OnlineLink link) { _session = session; Link = link; }

        /// <summary>Proje Unity Cloud'a bağlı mı? Değilse yalnız aynı ağdaki oda çalışır.</summary>
        public static bool IsAvailable => !string.IsNullOrEmpty(Application.cloudProjectId);

        private static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                options.SetProfile(Application.isEditor ? "editor" : "p" + UnityEngine.Random.Range(0, 1000000)); // aynı bilgisayarda iki oyun açılırsa iki ayrı oyuncu olsun
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public static async Task<OnlineRoom> Create(int players)
        {
            await SignIn();
            var handler = new Handler();
            var options = new SessionOptions { MaxPlayers = players, IsPrivate = true, Name = "Oda" }.WithRelayNetwork().WithNetworkHandler(handler);
            return new OnlineRoom(await MultiplayerService.Instance.CreateSessionAsync(options), handler.Link);
        }

        public static async Task<OnlineRoom> Join(string code)
        {
            await SignIn();
            var handler = new Handler();
            return new OnlineRoom(await MultiplayerService.Instance.JoinSessionByCodeAsync(code, new JoinSessionOptions().WithNetworkHandler(handler)), handler.Link);
        }

        public async void Leave()
        {
            try { await _session.LeaveAsync(); }
            catch (Exception e) { Debug.LogWarning("Oda kapanırken: " + e.Message); } // zaten kapanmış olabilir
        }

        /// <summary>Hatanın oyuncuya söylenecek hâli.</summary>
        public static string Explain(Exception e)
        {
            if (e is SessionException s)
                switch (s.Error)
                {
                    case SessionError.SessionNotFound:
                    case SessionError.SessionDeleted: return "Bu kodla açık bir oda yok. Kodu yeniden kontrol et";
                    case SessionError.RateLimitExceeded: return "Çok sık denendi, birkaç saniye bekle";
                    case SessionError.Unknown when e.Message.Contains("session code"): return "Kod böyle olamaz. Harfleri ve rakamları yeniden kontrol et"; // biçimi yanlış kodun kendi hata türü yok
                }
            return "Odaya ulaşılamadı. İnternetini kontrol et (" + e.Message + ")";
        }
    }
}
