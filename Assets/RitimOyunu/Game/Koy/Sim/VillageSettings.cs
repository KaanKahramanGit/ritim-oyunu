using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Köyün haritaya oturmasının bütün sayıları, harita birimiyle. Başlangıç değerleridir. Fiyatlar ve hızlar
    /// kasabanınkilerdir (TownSettings).
    /// </summary>
    public sealed class VillageSettings
    {
        /// <summary>
        /// Hücrenin kenarı. Haritadaki karakterin gövdesi 1,2 birim çapındadır: 2 birimlik hücrede bir hücrelik aradan
        /// rahat geçer. 3x3'lük ana bina da 6 birim olur, yani eski çadır (6,4) kadar.
        /// </summary>
        public double CellSize { get; }
        /// <summary>
        /// İnşa alanının yarıçapı; hücre bütünüyle içinde kalmalıdır. Base düzlüğü ve çevresindeki taş halka 14
        /// birimdedir. Köyün nasıl büyüyeceği henüz kararlaştırılmadı.
        /// </summary>
        public double BuildRadius { get; }
        /// <summary>Alan içindeki 2x2 hücrelik cevher yatağı sayısı.</summary>
        public int OrePatches { get; }
        /// <summary>Kapı önündeki kapalı yolun yarı eni ve base ortasından uzaklığı; kapı kuzeydedir.</summary>
        public double GateHalfWidth { get; }
        public double GateFrom { get; }

        public VillageSettings(double cellSize = 2, double buildRadius = 13, int orePatches = 2,
            double gateHalfWidth = 3, double gateFrom = 5)
        {
            if (!(cellSize > 0)) throw new ArgumentOutOfRangeException(nameof(cellSize));
            if (!(buildRadius > 2 * cellSize)) throw new ArgumentOutOfRangeException(nameof(buildRadius));
            if (orePatches < 0) throw new ArgumentOutOfRangeException(nameof(orePatches));
            CellSize = cellSize;
            BuildRadius = buildRadius;
            OrePatches = orePatches;
            GateHalfWidth = gateHalfWidth;
            GateFrom = gateFrom;
        }
    }
}
