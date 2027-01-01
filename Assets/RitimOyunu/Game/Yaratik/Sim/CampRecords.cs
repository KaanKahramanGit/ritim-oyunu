using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Kamp kapısı kapalıyken boştur; açılınca dalgalar gelir, sonra boss, sonra anahtar ve sandık.</summary>
    public enum CampStage { Closed, Waves, Boss, Key, Open }

    public enum CampEventKind
    {
        /// <summary>Oyuncu kapıyı açtı.</summary>
        GateOpened,
        /// <summary>Value: dalganın sırası, 1'den başlar.</summary>
        WaveCame,
        BossWoke, KeyDropped, KeyTaken, KeyLost,
        /// <summary>Value: sandıktan çıkanın numarası, yoksa 0.</summary>
        ChestOpened,
        /// <summary>Value: kutunun sırası.</summary>
        CrateBroken,
        /// <summary>Value: tecrübe miktarı.</summary>
        OrbTaken,
        /// <summary>Value: altın miktarı.</summary>
        GoldTaken,
        /// <summary>Kamp baştan kuruldu; içeride kalan dışarı alınır.</summary>
        Reset
    }

    public readonly struct CampEvent
    {
        public readonly CampEventKind Kind;
        /// <summary>Yapan oyuncu, yoksa -1.</summary>
        public readonly int Player;
        public readonly int Value;
        public readonly float X, Y;
        public CampEvent(CampEventKind kind, int player, int value, float x, float y) { Kind = kind; Player = player; Value = value; X = x; Y = y; }
    }

    /// <summary>Yerde duran tecrübe topu ya da altın.</summary>
    public struct XpOrb
    {
        public int Id, Amount;
        public bool IsGold;
        public float X, Y;
        /// <summary>Bundan önce toplanmaz; düştüğü görülsün.</summary>
        public long ReadyTick;
    }

    public sealed class Crate
    {
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float Radius { get; internal set; }
        public bool IsBroken { get; internal set; }
    }

    /// <summary>Bir dalga: hangi türden kaç tane.</summary>
    [Serializable]
    public sealed class CampWave
    {
        public Species[] Creatures = Array.Empty<Species>();
        public CampWave() { }
        public CampWave(params Species[] creatures) { Creatures = creatures; }
    }

    /// <summary>Kampın ve yere düşen tecrübenin sayıları; başlangıç değerleridir. Süreler saniye, uzunluklar harita birimidir.</summary>
    [Serializable]
    public sealed class CampSettings
    {
        /// <summary>Her dalga bir öncekinden kalabalık ya da güçlüdür.</summary>
        public CampWave[] Waves =
        {
            new CampWave(Species.Cub, Species.Cub, Species.Cub),
            new CampWave(Species.Cub, Species.Cub, Species.Cub, Species.Rammer),
            new CampWave(Species.Cub, Species.Cub, Species.Rammer, Species.Rammer, Species.Scout),
            new CampWave(Species.Cub, Species.Rammer, Species.Rammer, Species.Rammer, Species.Scout, Species.Scout)
        };
        public Species Boss = Species.GreatHorn;
        /// <summary>Dalga bitince yenisinin gelmesine kadar.</summary>
        public float WaveDelay = 2.5f;
        /// <summary>Kapı açılırken yakındaki her ek oyuncu yaratıkların canını bu kadar artırır.</summary>
        public float HealthPerPlayer = 0.6f;
        /// <summary>Kampta ayakta kimse bu kadar süre kalmazsa kapı kapanır, kamp baştan kurulur.</summary>
        public float EmptyReset = 20;
        public float UseReach = 5, KeyReach = 2.6f;

        /// <summary>Ölen yaratığın bıraktığı tecrübe, Species sırasıyla.</summary>
        public int[] Xp = { 8, 20, 15, 120, 10, 15, 15, 120, 8, 25, 20, 150 };
        public int CrateXp = 5, ChestXp = 100;
        /// <summary>Ölen yaratığın düşürdüğü altın, Species sırasıyla. Her dördün sonuncusu ailenin boss'udur.</summary>
        public int[] Gold = { 1, 4, 3, 60, 2, 3, 3, 60, 1, 5, 4, 75 };
        public int ChestGold = 100;
        /// <summary>Düşen altın en çok bu kadar yığına bölünür; bir yığında en az GoldPile kadar olur.</summary>
        public int GoldPiles = 6, GoldPile = 10;
        /// <summary>Büyük tecrübe bu kadarlık toplara bölünür.</summary>
        public int OrbSize = 20;
        public float OrbReach = 2.6f, OrbDelay = 0.45f;
    }

    /// <summary>Dört kenarı olan bir alan.</summary>
    public readonly struct Box
    {
        public readonly float MinX, MinY, MaxX, MaxY;
        public Box(float minX, float minY, float maxX, float maxY) { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
        public bool Contains(float x, float y, float inset = 0) => x > MinX + inset && x < MaxX - inset && y > MinY + inset && y < MaxY - inset;
        public float CentreX => (MinX + MaxX) / 2;
        public float CentreY => (MinY + MaxY) / 2;
    }

    /// <summary>
    /// Kampın planı. Kapı güney çitinin ortasındadır; avlu kapının, boss alanı avlunun kuzeyindedir, sandık boss'un arkasındadır.
    /// </summary>
    public sealed class CampPlan
    {
        public const float Width = 46, YardDepth = 44, ArenaDepth = 32, Depth = YardDepth + ArenaDepth, GateWidth = 9;

        public float GateX { get; }
        public float GateY { get; }
        public float InnerY => GateY - YardDepth;
        public Box Yard { get; }
        public Box Arena { get; }
        public Box All { get; }
        public float BossX => GateX;
        public float BossY => InnerY - 17;
        public float ChestX => GateX;
        public float ChestY => InnerY - ArenaDepth + 4;

        // Kapıya göre: doğu, kuzey, yarıçap
        internal static readonly (float X, float Y, float R)[] CrateSpots =
        {
            (-9, 9, 1.4f), (-12, 9.5f, 1.4f), (13, 13, 1.4f), (-15, 24, 1.4f), (10, 27, 1.4f), (12.6f, 26, 1.4f), (-5, 36, 1.4f), (17, 38, 1.4f)
        };
        /// <summary>Kırılmayan eşyalar: çadırlar, ateşler, davul. Çizimleri haritadadır (HaritaKamp.cs), sıraları aynıdır.</summary>
        public static readonly (float X, float Y, float R)[] SolidSpots =
        {
            (-18, 14, 2.6f), (18, 20, 2.6f), (-18, 33, 2.6f), (18, 31, 2.6f), (0, 20, 1.7f), (-13, 40, 1.8f), (-16, 56, 1.5f), (16, 56, 1.5f), (-16, 71, 1.5f), (16, 71, 1.5f)
        };
        public static readonly (float X, float Y)[] SpawnSpots = { (0, 32), (-9, 30), (8, 34), (-14, 19), (14, 23), (5, 40), (-10, 36), (13, 35) };

        public CampPlan(float gateX, float gateY)
        {
            GateX = gateX; GateY = gateY;
            Yard = new Box(gateX - Width / 2, gateY - YardDepth, gateX + Width / 2, gateY);
            Arena = new Box(gateX - Width / 2, gateY - Depth, gateX + Width / 2, gateY - YardDepth);
            All = new Box(gateX - Width / 2, gateY - Depth, gateX + Width / 2, gateY);
        }

        public (float X, float Y) At((float X, float Y) spot) => (GateX + spot.X, GateY - spot.Y);
        public (float X, float Y, float R) At((float X, float Y, float R) spot) => (GateX + spot.X, GateY - spot.Y, spot.R);
    }

    /// <summary>Kampların ağdan geçen hâli: misafire en yakın kampın hepsi, ötekilerin yalnız bitip bitmediği.</summary>
    public sealed class CampState
    {
        /// <summary>Anlatılan kampın sırası.</summary>
        public int Number;
        /// <summary>Biten kamplar, kamp başına bir bit.</summary>
        public int Opened;
        public CampStage Stage;
        public int Wave, Left;
        /// <summary>Anahtarı taşıyan oyuncu; kimsede değilse -1.</summary>
        public int KeyHolder = -1;
        public bool KeyOnGround;
        public float KeyX, KeyY;
        /// <summary>Kırık kutular, kutu başına bir bit.</summary>
        public int Broken;
        public readonly List<XpOrb> Orbs = new List<XpOrb>();
    }
}
