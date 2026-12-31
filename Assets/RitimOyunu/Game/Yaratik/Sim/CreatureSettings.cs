using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>
    /// Yaratık davranışlarının bütün sayıları; başlangıç değerleridir. Süreler saniye, uzunluklar harita birimi
    /// (2,6 birim yaklaşık 1 metre), hızlar birim/saniye. Oyuncu 6,8-9,8 ile yürür, 14,3-17,1 ile koşar.
    /// </summary>
    [Serializable]
    public sealed class CreatureSettings
    {
        // Ortak
        public float SightDay = 17;
        public float SightNight = 11;
        /// <summary>Eğilen oyuncu bu oranda uzaktan görülür.</summary>
        public float CrouchScale = 0.5f;
        /// <summary>Uyuyan yaratığın görüşü bu oranda kalır.</summary>
        public float SleepScale = 0.4f;
        /// <summary>Oyuncudan bundan uzaktaki yaratık bekler; gözcü ve baskın dışında.</summary>
        public float ActiveRange = 120;
        public float NightStart = 20;
        public float NightEnd = 6;
        public float WalkSpeed = 3.5f;
        public float PushSpeed = 13;
        /// <summary>Kampın duyduğu haberin süresi.</summary>
        public float AlarmTime = 12;
        /// <summary>Kampından bu kadar uzaklaşan peşini bırakır.</summary>
        public float Leash = 45;

        // Yavru
        public float CubRoamMin = 14, CubRoamMax = 32, CubFollow = 7, CubScare = 4.5f, CubFleeSpeed = 11;

        // Dikenli: gözcü
        public float ScoutHealth = 36;
        public float ScoutRoamMin = 28, ScoutRoamMax = 65, ScoutSpeed = 5.5f;
        /// <summary>Gözcünün görüşüne eklenen.</summary>
        public float ScoutSightBonus = 7;
        public float ScoutStare = 1.5f;
        public float ScoutFollowMin = 14, ScoutFollowMax = 26, ScoutFollowSpeed = 12.5f, ScoutBackSpeed = 9;
        /// <summary>Saklanan ya da bu kadar uzaklaşan oyuncunun izi ScoutLoseTime sonra kaybolur.</summary>
        public float ScoutLoseRange = 70, ScoutLoseTime = 5;
        /// <summary>İzleme uzaklığından büyük olmalı: köyünde duran oyuncuyu izleyen gözcü köyü de görür.</summary>
        public float VillageSight = 30;
        /// <summary>Yürüyenden hızlı, koşandan yavaş: haberi götürürken koşarak yakalanır.</summary>
        public float ScoutReportSpeed = 12;

        // Baskın
        public float RaidGather = 30;
        public float RaidSpeed = 7;
        public float RaidRing = 16;
        /// <summary>Bu kadar vuruş yiyen sürü dağılır. Öteki yaratıkların canı gelince kalkacak.</summary>
        public int RaidHits = 10;
        /// <summary>Aynı savuruşun değdiği birkaç yaratık tek vuruş sayılsın.</summary>
        public float RaidHitGap = 0.35f;

        // Tosvuran
        public float RamRange = 20, RamWindup = 1, RamSpeed = 24, RamDistance = 28, RamStun = 2.5f, RamCooldown = 3;

        // Koca Boynuz
        public float RoarTime = 1.6f, RoarCooldown = 18;

        // Sürünen
        public float CrawlerNight = 7, CrawlerDay = 4.5f, CrawlerLured = 9, CrawlerStir = 14, CrawlerGroup = 16;
        /// <summary>Hiçbir sürpriz oyuncuya bundan yakında çıkmaz.</summary>
        public float SafeGap = 2.6f;
        public float CrawlerEmerge = 0.6f, CrawlerSpeed = 8.6f, CrawlerGiveUp = 22, CrawlerLose = 4;

        // Nöbetçi
        public float SentryRange = 30, SentryDayRange = 16, SentrySpeed = 6.5f, SentryStop = 3.4f;
        /// <summary>Bakış yönüyle yaratığın yönü arasındaki açının kosinüsü bundan büyükse oyuncu ona bakıyordur.</summary>
        public float SentryLook = 0.35f;

        // Fenerci
        public float LanternRoamMin = 22, LanternRoamMax = 50, LanternSight = 34, LanternNear = 9, LanternFar = 19, LanternDrift = 4, LanternSpeed = 8;

        // Çağıran
        public float CallerStir = 14, CallerWake = 9, CallerCooldown = 20;

        // Çakıl
        public float PebbleStep = 2.4f, PebbleRollSpeed = 12, PebbleRollTime = 1.1f, PebbleWait = 4, PebbleReturn = 9;

        // Yontuk
        public float CarvedRing = 8.5f, CarvedSight = 26, CarvedSpeed = 5.5f;

        // Oyucu
        public float DiggerSense = 28, DiggerSpeed = 7.5f, DiggerGap = 5.5f, DiggerRumble = 0.9f, DiggerUp = 3.5f, DiggerCooldown = 8;

        // Deneme kampı: her türün canı, Species sırasıyla. Boss sürüsünden çok daha dayanıklıdır.
        public float[] TrialHealth = { 40, 140, 90, 900, 60, 110, 90, 800, 35, 220, 160, 1200 };

        public bool IsNight(float hour) => hour >= NightStart || hour < NightEnd;
    }
}
