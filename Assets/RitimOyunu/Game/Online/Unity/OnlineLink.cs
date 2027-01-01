using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace RitimOyunu.Game.Online.Client
{
    /// <summary>
    /// İki bilgisayar arasındaki hat: bayt yollar ve alır, içine bakmaz. Doğrudan adresle ya da internette aracı sunucu
    /// üzerinden kurulur. Paket kaybolabilir ve sırası değişebilir; oyunun paketleri buna göredir.
    /// </summary>
    public sealed class OnlineLink : IDisposable
    {
        public const ushort Port = 7787;

        private struct Late { public double At; public int Peer; public byte[] Data; }

        private NetworkDriver _driver;
        private readonly NetworkPipeline _pipe;
        private readonly List<NetworkConnection> _peers = new List<NetworkConnection>();
        private readonly List<Late> _late = new List<Late>();
        private readonly System.Random _random = new System.Random();
        private byte[] _buffer = new byte[4096];

        public bool IsHost { get; }
        public event Action<int> Connected, Disconnected;
        /// <summary>Gönderen, veri, uzunluk. Dizi yeniden kullanılır, saklanmaz.</summary>
        public event Action<int, byte[], int> Received;

        // Deneme: kötü internet. Yalnız gönderirken uygulanır.
        public int TestDelay, TestJitter, TestLoss;

        public static OnlineLink HostDirect(ushort port = Port) => new OnlineLink(true, Settings(), NetworkEndpoint.AnyIpv4.WithPort(port), default);

        /// <summary>Adres okunamazsa null.</summary>
        public static OnlineLink JoinDirect(string address, ushort port = Port) =>
            NetworkEndpoint.TryParse(address, port, out NetworkEndpoint to) ? new OnlineLink(false, Settings(), NetworkEndpoint.AnyIpv4, to) : null;

        public static OnlineLink HostRelay(RelayServerData data) => new OnlineLink(true, Settings(data), NetworkEndpoint.AnyIpv4, default);
        public static OnlineLink JoinRelay(RelayServerData data) => new OnlineLink(false, Settings(data), NetworkEndpoint.AnyIpv4, data.Endpoint);

        /// <summary>Bu bilgisayarın evdeki ağda görünen adresi; ağ yoksa boş.</summary>
        public static string LocalAddress()
        {
            foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                IPInterfaceProperties p = card.GetIPProperties();
                if (p.GatewayAddresses.Count == 0) continue; // modeme bağlı olmayan sanal kartlar
                foreach (UnicastIPAddressInformation a in p.UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString();
            }
            return "";
        }

        private static NetworkSettings Settings()
        {
            var settings = new NetworkSettings();
            settings.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 12, disconnectTimeoutMS: 10000);            settings.WithFragmentationStageParameters(payloadCapacity: 64 * 1024); // ortak dünya paketi kalabalık odada varsayılanı (4 KB) aşar
            return settings;
        }

        private static NetworkSettings Settings(RelayServerData data)
        {
            NetworkSettings settings = Settings();
            settings.WithRelayParameters(ref data);
            return settings;
        }

        private OnlineLink(bool host, NetworkSettings settings, NetworkEndpoint from, NetworkEndpoint to)
        {
            IsHost = host;
            _driver = NetworkDriver.Create(settings);
            _pipe = _driver.CreatePipeline(typeof(FragmentationPipelineStage)); // kalabalıkta durum tek pakete sığmaz
            if (_driver.Bind(from) != 0 || host && _driver.Listen() != 0)
            {
                _driver.Dispose();
                throw new InvalidOperationException(host ? "Bu bilgisayarda zaten açık bir oda var." : "Bağlantı açılamadı.");
            }
            if (!host) _peers.Add(_driver.Connect(to));
        }

        /// <summary>Her karede bir kez.</summary>
        public void Poll()
        {
            if (!_driver.IsCreated) return;
            _driver.ScheduleUpdate().Complete();
            if (IsHost)
            {
                NetworkConnection fresh;
                while ((fresh = _driver.Accept()) != default) { _peers.Add(fresh); Connected?.Invoke(_peers.Count - 1); }
            }
            for (int i = 0; i < _peers.Count; i++)
            {
                NetworkEvent.Type kind;
                while (_driver.IsCreated && _peers[i].IsCreated && (kind = _driver.PopEventForConnection(_peers[i], out DataStreamReader reader)) != NetworkEvent.Type.Empty)
                {
                    if (kind == NetworkEvent.Type.Connect) Connected?.Invoke(i);
                    else if (kind == NetworkEvent.Type.Disconnect) { _peers[i] = default; Disconnected?.Invoke(i); }
                    else if (kind == NetworkEvent.Type.Data)
                    {
                        int length = reader.Length;
                        if (length > _buffer.Length) _buffer = new byte[length];
                        reader.ReadBytes(new Span<byte>(_buffer, 0, length));
                        Received?.Invoke(i, _buffer, length);
                    }
                }
            }
            for (int i = 0; i < _late.Count; i++)
                if (_late[i].At <= Time.realtimeSinceStartupAsDouble) { Now(_late[i].Peer, _late[i].Data, _late[i].Data.Length); _late.RemoveAt(i--); }
        }

        /// <summary>Bekleyenleri kare sonunu beklemeden yola çıkarır.</summary>
        public void Flush() { if (_driver.IsCreated) _driver.ScheduleFlushSend().Complete(); }

        public void Send(int peer, byte[] data, int length)
        {
            if (TestLoss > 0 && _random.Next(100) < TestLoss) return;
            if (TestDelay <= 0 && TestJitter <= 0) { Now(peer, data, length); return; }
            var copy = new byte[length];
            Array.Copy(data, copy, length);
            _late.Add(new Late { At = Time.realtimeSinceStartupAsDouble + (TestDelay + _random.NextDouble() * TestJitter) / 1000, Peer = peer, Data = copy });
        }

        private void Now(int peer, byte[] data, int length)
        {
            if (!_driver.IsCreated || peer < 0 || peer >= _peers.Count || !_peers[peer].IsCreated) return;
            if (_driver.GetConnectionState(_peers[peer]) != NetworkConnection.State.Connected) return;
            if (_driver.BeginSend(_pipe, _peers[peer], out DataStreamWriter writer, length) != 0) return; // yer yoksa sonraki paket aynısını taşır
            var bytes = new NativeArray<byte>(length, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            NativeArray<byte>.Copy(data, bytes, length);
            writer.WriteBytes(bytes);
            _driver.EndSend(writer);
        }

        public void Disconnect(int peer)
        {
            if (!_driver.IsCreated || peer < 0 || peer >= _peers.Count || !_peers[peer].IsCreated) return;
            _driver.Disconnect(_peers[peer]);
            _peers[peer] = default;
        }

        public void Dispose()
        {
            if (!_driver.IsCreated) return;
            foreach (NetworkConnection c in _peers) if (c.IsCreated) _driver.Disconnect(c);
            _driver.ScheduleUpdate().Complete(); // ötekiler zaman aşımını beklemeden öğrensin
            _driver.Dispose();
        }
    }
}
