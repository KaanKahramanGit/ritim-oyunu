using System;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>
    /// Kasabanın bütün sayıları. GEÇİCİDİR: ekip henüz onaylamadı. Oyunun başka hiçbir yerinde tekrar yazılmaz.
    /// Vuruş penceresi burada yoktur: hareketinkiyle aynıdır (MoveSettings.Window) ve vuruş hattından gelir.
    /// </summary>
    public sealed class TownSettings
    {
        /// <summary>Haritanın kenarı, hücre.</summary>
        public const int MapSize = 41;
        /// <summary>Kasaba merkezinin kenarı, hücre.</summary>
        public const int CentreSize = 3;

        public int StartGold { get; }
        /// <summary>İlk madenin fiyatı; ayaktaki her maden sonrakini MineCostStep kadar pahalılaştırır.</summary>
        public int MineCost { get; }
        public int MineCostStep { get; }
        public int BeltCost { get; }
        /// <summary>Ritim dışı konan bina bu kadar vuruş iskele kalır.</summary>
        public int ScaffoldBeats { get; }
        /// <summary>Maden bu kadar vuruşta bir cevher çıkarır.</summary>
        public int MineBeats { get; }
        /// <summary>Bandın hızı, hücre/vuruş.</summary>
        public int BeltCellsPerBeat { get; }

        public TownSettings(int startGold = 60, int mineCost = 40, int mineCostStep = 10, int beltCost = 1,
            int scaffoldBeats = 4, int mineBeats = 4, int beltCellsPerBeat = 2)
        {
            StartGold = NotNegative(startGold, nameof(startGold));
            MineCost = NotNegative(mineCost, nameof(mineCost));
            MineCostStep = NotNegative(mineCostStep, nameof(mineCostStep));
            BeltCost = NotNegative(beltCost, nameof(beltCost));
            ScaffoldBeats = Positive(scaffoldBeats, nameof(scaffoldBeats));
            MineBeats = Positive(mineBeats, nameof(mineBeats));
            BeltCellsPerBeat = Positive(beltCellsPerBeat, nameof(beltCellsPerBeat));
        }

        private static int NotNegative(int value, string name) =>
            value >= 0 ? value : throw new ArgumentOutOfRangeException(name);

        private static int Positive(int value, string name) =>
            value > 0 ? value : throw new ArgumentOutOfRangeException(name);
    }
}
