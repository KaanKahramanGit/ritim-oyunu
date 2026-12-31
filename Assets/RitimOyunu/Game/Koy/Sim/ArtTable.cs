using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Ayakta duran, hep kameraya dönük bir çizim. Harita döndürülse de ön yüzü görünür.</summary>
    public readonly struct StandingArt
    {
        /// <summary>Resources/Koy/Cizim içindeki dosyanın uzantısız adı.</summary>
        public readonly string File;
        /// <summary>Resmin bütün eninin haritadaki karşılığı, birim. Boyu resmin en-boy oranından çıkar.</summary>
        public readonly double Width;
        /// <summary>Ayak noktası: resmin solundan ve altından oranı. Resmin bu yeri zemine değer.</summary>
        public readonly double FootX, FootY;
        /// <summary>
        /// Ayak noktası, kapladığı alanın ortasından kameraya doğru bu kadar öndedir. Resmin altı böylece tabanın ön
        /// kenarına oturur; önünde duran önde, arkasında duran arkada çizilir.
        /// </summary>
        public readonly double Toward;

        public StandingArt(string file, double width, double toward, double footX = 0.5, double footY = 0.04)
        {
            File = file;
            Width = width;
            Toward = toward;
            FootX = footX;
            FootY = footY;
        }
    }

    /// <summary>
    /// Köyün bütün çizimlerinin dosya adı, boyu ve ayak noktası. PNG'ler Game/Koy/Unity/Resources/Koy/Cizim klasörüne
    /// bu adlarla konur; dosya yoksa kodla üretilen yer tutucu görünür. Yere yatık çizimler tam bir hücreyi kaplar.
    /// </summary>
    public static class ArtTable
    {
        /// <summary>Haritanın kamerası yatayın bu kadar altına bakar, radyan (HaritaOyun.Pitch).</summary>
        public const double CameraPitch = 0.84;

        // Ayakta duranlar. Toward, tabanın yarı eninin 0,8'idir (bkz. ArtTableTests).

        /// <summary>
        /// Karakterin resmi 4,7 birimdir; ana bina 8,5 ile onun yaklaşık iki katıdır. Daha büyüğü, arkasında kalan köy
        /// hücrelerinin çoğunu kapatırdı.
        /// </summary>
        public static StandingArt MainBuilding(int level) => new StandingArt("ana-bina-" + level, 8.5, 2.4);

        /// <summary>
        /// Karakterin kendi ana binası. Çizimi haritanın atlasındadır (BinaVeri.json), eni oradan gelir. Taşlar resmin en
        /// altındadır, boşluk yoktur.
        /// </summary>
        public static StandingArt CharacterBuilding(double width) => new StandingArt("", width, 2.4, footY: 0.02);

        public static readonly StandingArt Construction = new StandingArt("ana-bina-insaat", 8.5, 2.4);
        public static readonly StandingArt Mine = new StandingArt("maden", 2.6, 0.8);
        public static readonly StandingArt Ore = new StandingArt("cevher", 0.9, 0.25, footY: 0.1);
        public static readonly StandingArt Smoke = new StandingArt("duman", 0.8, 0.8, footY: 0.5);

        // Yere yatanlar. Resmin üstü bandın aktığı yöndür. Köşede cevher SOL kenardan girer, üstten çıkar; sağdan giren
        // köşe bunun aynadaki hâlidir.

        public const string BeltStraight = "bant-duz";
        public const string BeltCorner = "bant-kose";
        public const string BeltEnd = "bant-uc";
        public const string OreBed = "cevher-yatagi";

        /// <summary>
        /// Dikey duran resim, yukarıdan bakan kamerada kısalır. Ekranda kendi oranında görünmesi için dünyada bu kadar uzun olur.
        /// </summary>
        public static readonly double UprightStretch = 1 / Math.Cos(CameraPitch);
    }
}
