using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>Kasabanın bütünü: dünya saati, doluluk, karakter ve kasaba. Bir tikte işlerin sırası buradadır.</summary>
    public sealed class TownGame
    {
        private readonly Action _onTick;
        private double _walkX, _walkY;

        public WorldClock Clock { get; } = new WorldClock();
        public World World { get; }
        public Walker Player { get; }
        public TownSim Town { get; }

        /// <summary>Her tikin sonunda.</summary>
        public event Action Ticked;

        public TownGame(TownMap map, TownSettings settings)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            World = new World(map.Grid);
            Player = new Walker(World, map.Start, settings.WalkSpeed);
            Town = new TownSim(World, map, settings);
            _onTick = Tick;
        }

        /// <summary>Geçen süreyi işler.</summary>
        /// <param name="walkX">Yürüme yönü; sıfırsa karakter durur.</param>
        public void Advance(double seconds, double walkX, double walkY)
        {
            _walkX = walkX;
            _walkY = walkY;
            Clock.Advance(seconds, _onTick);
        }

        private void Tick()
        {
            Player.Tick(_walkX, _walkY); // Önce karakter: çekildiği hücreye aynı tikte bant konabilir
            Town.Tick();
            Ticked?.Invoke();
        }

        /// <summary>Bütün durumun özeti.</summary>
        public ulong StateHash()
        {
            unchecked
            {
                ulong hash = Town.StateHash();
                foreach (double value in new[] { Player.Position.X, Player.Position.Y, Player.Facing.X, Player.Facing.Y })
                    hash = (hash ^ (ulong)BitConverter.DoubleToInt64Bits(value)) * 1099511628211;
                return hash;
            }
        }
    }
}
