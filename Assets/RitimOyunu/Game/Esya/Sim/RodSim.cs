using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Esya.Sim
{
    /// <summary>
    /// Oltayla iş: beklenen süre dolunca bir balık gelir ya da banttaki cevher çekilir. Oltayı tutan her tikte
    /// Work çağırır; bırakan Stop demelidir. Bekleme süreleri seed'den gelir.
    /// </summary>
    public sealed class RodSim
    {
        /// <summary>WorldClock ile aynı olmalı.</summary>
        public const int TicksPerSecond = 60;

        private sealed class Cast { public bool Steals; public int Passed, Needed; }

        private readonly ItemsSettings _settings;
        private readonly Dictionary<int, Cast> _casts = new Dictionary<int, Cast>();
        private uint _random;

        public RodSim(ItemsSettings settings, uint seed)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = seed == 0 ? 1 : seed; // xorshift sıfırdan çıkamaz
        }

        /// <param name="steals">Banttan mı alıyor? Balıkta bekleme her seferinde değişir.</param>
        /// <returns>Bu tikte iş bitti mi? Bitince sıradaki kendiliğinden başlar.</returns>
        public bool Work(int player, bool steals)
        {
            if (!_casts.TryGetValue(player, out Cast cast) || cast.Steals != steals) _casts[player] = cast = Start(steals);
            if (++cast.Passed < cast.Needed) return false;
            _casts[player] = Start(steals);
            return true;
        }

        public void Stop(int player) => _casts.Remove(player);

        public bool IsWorking(int player) => _casts.ContainsKey(player);

        private Cast Start(bool steals)
        {
            float seconds = steals ? _settings.StealTime : _settings.FishMinTime + (_settings.FishMaxTime - _settings.FishMinTime) * Next();
            return new Cast { Steals = steals, Needed = Math.Max(1, (int)MathF.Round(seconds * TicksPerSecond)) };
        }

        private float Next()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return _random / 4294967296f;
        }
    }
}
