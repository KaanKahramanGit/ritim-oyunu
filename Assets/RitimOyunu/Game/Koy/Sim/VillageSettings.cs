using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Köyün haritaya oturmasının bütün sayıları, harita birimiyle. Başlangıç değerleridir. Fiyatlar ve hızlar
    /// kasabanınkilerdir (TownSettings), inşaat süreleri MainBuilding'dedir.
    /// </summary>
    public sealed class VillageSettings
    {
        /// <summary>
        /// Hücrenin kenarı. Haritadaki karakterin gövdesi 1,2 birim çapındadır: 2 birimlik hücrede bir hücrelik aradan
        /// rahat geçer. 3x3'lük ana bina da 6 birim olur, yani çadır (6,4) kadar.
        /// </summary>
        public double CellSize { get; }
        /// <summary>
        /// İnşa alanının yarıçapı; hücre bütünüyle içinde kalmalıdır. Köyün nasıl büyüyeceği henüz kararlaştırılmadı.
        /// </summary>
        public double BuildRadius { get; }
        /// <summary>Alan içindeki 2x2 hücrelik cevher yatağı sayısı.</summary>
        public int OrePatches { get; }
        /// <summary>Ana binanın altındaki zeminin en yüksek ve en alçak yeri arasında izin verilen fark.</summary>
        public double MaxCentreRise { get; }
        /// <summary>Maden ya da bant konacak hücrede izin verilen fark.</summary>
        public double MaxCellRise { get; }
        /// <summary>
        /// Ana binanın ortası karakterden en çok bu kadar uzağa konur. Gece en dar görüş 13,8 birimdir; bunun içinde kalır.
        /// </summary>
        public double Reach { get; }

        public VillageSettings(double cellSize = 2, double buildRadius = 13, int orePatches = 2, double maxCentreRise = 1,
            double maxCellRise = 1, double reach = 12)
        {
            if (!(cellSize > 0)) throw new ArgumentOutOfRangeException(nameof(cellSize));
            if (!(buildRadius > 2 * cellSize)) throw new ArgumentOutOfRangeException(nameof(buildRadius));
            if (orePatches < 0) throw new ArgumentOutOfRangeException(nameof(orePatches));
            CellSize = cellSize;
            BuildRadius = buildRadius;
            OrePatches = orePatches;
            MaxCentreRise = maxCentreRise;
            MaxCellRise = maxCellRise;
            Reach = reach;
        }
    }
}
