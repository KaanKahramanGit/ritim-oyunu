using System;
using RitimOyunu.Game.Sim;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Kasabanın bütün sayıları. Başlangıç değerleridir, oynanarak seçilecek. Başka hiçbir yerde tekrar yazılmaz.
    /// Süreler saniye, hızlar saniyede hücredir ve dünya saatiyle işler.
    /// </summary>
    public sealed class TownSettings
    {
        /// <summary>Haritanın kenarı, hücre.</summary>
        public const int MapSize = 41;
        /// <summary>Kasaba merkezinin kenarı, hücre.</summary>
        public const int CentreSize = 3;

        public BuildingSettings Buildings { get; }
        public int StartGold { get; }
        /// <summary>İlk madenin fiyatı; ayaktaki her maden sonrakini MineCostStep kadar pahalılaştırır.</summary>
        public int MineCost { get; }
        public int MineCostStep { get; }
        public int BeltCost { get; }
        /// <summary>Maden bu kadar saniyede bir cevher çıkarır.</summary>
        public double MineSeconds { get; }
        /// <summary>Bandın hızı, saniyede hücre.</summary>
        public double BeltSpeed { get; }
        /// <summary>Karakterin yürüme hızı, saniyede hücre.</summary>
        public double WalkSpeed { get; }

        public TownSettings(int startGold = 60, int mineCost = 40, int mineCostStep = 10, int beltCost = 1,
            double mineSeconds = 2, double beltSpeed = 4, double walkSpeed = 4,
            BuildingSettings buildings = null)
        {
            Buildings = buildings ?? new BuildingSettings();
            StartGold = NotNegative(startGold, nameof(startGold));
            MineCost = NotNegative(mineCost, nameof(mineCost));
            MineCostStep = NotNegative(mineCostStep, nameof(mineCostStep));
            BeltCost = NotNegative(beltCost, nameof(beltCost));
            if (!(mineSeconds * WorldClock.TicksPerSecond >= 1)) throw new ArgumentOutOfRangeException(nameof(mineSeconds));
            if (!(beltSpeed > 0 && beltSpeed <= WorldClock.TicksPerSecond)) throw new ArgumentOutOfRangeException(nameof(beltSpeed));
            if (!(walkSpeed > 0)) throw new ArgumentOutOfRangeException(nameof(walkSpeed));
            MineSeconds = mineSeconds;
            BeltSpeed = beltSpeed;
            WalkSpeed = walkSpeed;
        }

        private static int NotNegative(int value, string name) =>
            value >= 0 ? value : throw new ArgumentOutOfRangeException(name);
    }
}
