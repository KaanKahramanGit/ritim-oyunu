using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Ana bina: base'in seviyesi, inşaatı ve canı. Tezgâh, sur, depo ve koruyucu boss hep bu seviyededir. Süre dünya saatiyle
    /// işler. Yükselirken base eski seviyesiyle çalışmayı sürdürür.
    /// </summary>
    public sealed class MainBuilding
    {
        private readonly BaseSettings _settings;
        private double _done;
        private bool _working = true;

        public int Level { get; private set; }
        public int MaxLevel => _settings.Levels.Length - 1;
        /// <summary>İlk inşaatı bitti mi? Yükseltme sırasında da doğrudur.</summary>
        public bool IsDone { get; private set; }
        public bool IsUpgrading => IsDone && _working;
        /// <summary>Süren inşaatın payı, 0-1; iş yoksa 1.</summary>
        public double Progress => _working ? _done / Ticks : 1;
        public double SecondsLeft => _working ? (Ticks - _done) / WorldClock.TicksPerSecond : 0;
        public Durability Body { get; }

        private long Ticks => Math.Max(1, (long)Math.Round(_settings.Levels[IsDone ? Level + 1 : 0].BuildSeconds * WorldClock.TicksPerSecond));

        public MainBuilding(BaseSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Body = new Durability(settings, settings.Levels[0].MainHealth);
        }

        internal bool StartUpgrade()
        {
            if (!IsDone || _working || Level >= MaxLevel) return false;
            _working = true;
            _done = 0;
            return true;
        }

        internal void Mirror(bool done, int level, bool working, double progress, double health)
        {
            IsDone = done; _working = working;
            Level = Math.Max(0, Math.Min(MaxLevel, level));
            _done = progress * Ticks;
            Body.Mirror(_settings.Levels[Level].MainHealth, health);
        }

        /// <summary>Dünya saatinin bir tiki.</summary>
        /// <param name="speed">İnşa edenin hızı: 1,5 ise süre üçte bir kısalır.</param>
        /// <returns>Bu tikte ana bina bitti ya da seviye atladıysa true.</returns>
        internal bool Tick(double speed = 1)
        {
            Body.Tick();
            if (!_working) return false;
            long ticks = Ticks;
            _done = Math.Min(ticks, _done + speed);
            if (_done < ticks) return false;
            _working = false;
            if (!IsDone) { IsDone = true; return true; }
            Level++;
            Body.Raise(_settings.Levels[Level].MainHealth);
            return true;
        }
    }
}
