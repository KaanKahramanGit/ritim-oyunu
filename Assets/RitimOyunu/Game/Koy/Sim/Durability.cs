using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Yapının canı: hasar alır, bir süre vurulmayınca yavaş yavaş onarılır.</summary>
    public sealed class Durability
    {
        private readonly BaseSettings _settings;
        private long _untouched;

        public double Max { get; private set; }
        public double Health { get; private set; }
        public bool IsBroken => Health <= 0;
        public double Share => Max <= 0 ? 0 : Health / Max;

        public Durability(BaseSettings settings, double max)
        {
            _settings = settings;
            Max = Health = max;
        }

        internal void Hurt(double damage)
        {
            if (!(damage > 0) || IsBroken) return;
            Health = Math.Max(0, Health - damage);
            _untouched = 0;
        }

        /// <summary>Seviye atlayınca can dolmaz, yalnız aradaki fark eklenir: 120/300, 320/500 olur.</summary>
        internal void Raise(double max)
        {
            if (IsBroken) return;
            Health = Math.Max(1, Math.Min(max, Health + max - Max));
            Max = max;
        }

        internal void Mirror(double max, double health) { Max = max; Health = Math.Max(0, Math.Min(max, health)); }

        internal void Tick()
        {
            if (IsBroken || Health >= Max || ++_untouched <= _settings.RepairDelay * WorldClock.TicksPerSecond) return;
            Health = Math.Min(Max, Health + Max * _settings.RepairShare / WorldClock.TicksPerSecond);
        }
    }
}
