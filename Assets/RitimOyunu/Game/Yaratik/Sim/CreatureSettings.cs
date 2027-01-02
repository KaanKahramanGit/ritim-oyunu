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

        // Gezenlerin dövüşü
        /// <summary>Bölge zorluğu 1-5 için can ve hasar çarpanı.</summary>
        public float[] TierHealth = { 0.6f, 0.8f, 1, 1.3f, 1.6f }, TierDamage = { 0.6f, 0.8f, 1, 1.2f, 1.4f };
        /// <summary>Dövüşürken gördüğü uzaklık; vurulan, okçuyu da görsün diye daha uzağa bakar.</summary>
        public float WildSight = 26, ProvokedSight = 60;
        /// <summary>Rakibini bu kadar süre göremezse bırakır; yeniden saldırmadan önce dinlenir.</summary>
        public float WildForget = 4, WildRest = 5;
        /// <summary>Kendi başlattığı dövüşte ilk saldırıdan önceki bekleyiş.</summary>
        public float WildPause = 0.4f;
        /// <summary>Vurulana bu kadar yakın olan ailesi yardıma gelir.</summary>
        public float HelpRange = 16;
        /// <summary>Son darbeden bu kadar sonra saniyede canının bu payı kadar iyileşir.</summary>
        public float RecoverDelay = 6, RecoverShare = 0.05f;
        /// <summary>Koca Boynuz kampından en çok bu kadar uzaklaşır.</summary>
        public float LeaderReach = 14;
        /// <summary>Bu kadar yaklaşana saldırırlar: baskındakiler, Yontuk ve Ocakkalp.</summary>
        public float RaidAggro = 8, CarvedAggro = 6, HearthAggro = 12;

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
        /// <summary>Köyün çevresinde bu kadar süre kimse kalmazsa kuşatma biter: uzakta takılan tek yaratık köyü kilitlemesin.</summary>
        public float RaidEmpty = 30;
        // Kuşatma: yapıya değme uzaklığı, iki darbenin arası, türlerin yapılara hasarı (Yavru, Tosvuran, Dikenli, Koca Boynuz)
        public float SiegeReach = 1.3f, SiegeRest = 1.5f;
        public float[] SiegeDamage = { 2, 10, 2, 14, 0, 0, 0, 0, 0, 0, 0, 0 };

        // Tosvuran
        public float RamRange = 20, RamStun = 2.5f;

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

        // Her türün canı (deneme alanı, kamp ve 3. zorluktaki gezenler; gezen Dikenli dışında), Species sırasıyla. Boss sürüsünden çok daha dayanıklıdır.
        public float[] TrialHealth = { 40, 140, 90, 900, 60, 110, 90, 800, 35, 220, 160, 1200 };

        /// <summary>Öldürenin Kelle Kılıcı'na yazılan puan, tür sırasıyla: küçük 1, orta 3, elit 15, boss 40.</summary>
        public int[] KillScores = { 1, 3, 3, 40, 1, 3, 3, 40, 1, 15, 3, 40 };
        public int[] FlaskRefill = { 1, 3, 2, 5, 1, 3, 2, 5, 1, 4, 3, 5 };

        // Saldıran yaratıklar
        /// <summary>Deneme alanındakiler bu kadar yaklaşana saldırır.</summary>
        public float TrialSight = 20;
        /// <summary>Kampın boss'u canının bu payının altında saldırılarını AngryCooldown katı sürede tazeler ve daha çok daire düşürür.</summary>
        public float AngryBelow = 0.5f, AngryCooldown = 0.65f;
        /// <summary>Türlerin saldırıları, Species sırasıyla. İlki düz vuruş, ötekiler yetenek.</summary>
        public CreatureArms[] Arms =
        {
            new CreatureArms { Speed = 8, Attacks = new[] {
                Swing("Isırık", 4, 2.2f, 0.5f, 1.5f), Charge("Sıçrama", 7, 1, 9, 22, 0.7f, 6, 4, 9) } },
            new CreatureArms { Speed = 5.5f, Attacks = new[] {
                Swing("Tos", 8, 2.6f, 0.6f, 1.8f), Charge("Hücum", 16, 1.6f, 22, 26, 1, 7, 5, 20) } },
            new CreatureArms { Speed = 7, Attacks = new[] {
                Swing("Diken", 6, 2.4f, 0.55f, 1.6f), Rain("Diken Yağmuru", 8, 2.1f, 3, 3, 0.15f, 1, 5.5f, 22) } },
            new CreatureArms { Speed = 5, Attacks = new[] {
                Swing("Pençe", 14, 4, 0.8f, 2.4f, 130), Slam("Yer Sarsıntısı", 22, 8, 1.3f, 8, 7), Charge("Koca Hücum", 24, 2.8f, 30, 28, 1.2f, 12, 9, 30), Rain("Gök Taşları", 20, 4.6f, 4, 9, 0.25f, 1.5f, 11, 80) } },
            new CreatureArms { Speed = 7.5f, Attacks = new[] {
                Swing("Pençe", 6, 2.4f, 0.5f, 1.5f), Slam("Toprak Patlaması", 10, 4, 0.9f, 6, 3) } },
            new CreatureArms { Speed = 5.5f, Attacks = new[] {
                Swing("Dal", 8, 3, 0.7f, 1.9f), Rain("Kök", 11, 2.6f, 1, 0, 0, 0.9f, 5, 18) } },
            new CreatureArms { Speed = 6, Attacks = new[] {
                Swing("Çengel", 6, 2.4f, 0.6f, 1.7f), Rain("Kor", 8, 2.2f, 3, 4, 0.2f, 1, 6, 20) } },
            new CreatureArms { Speed = 0, Attacks = new[] {
                Swing("Kök Darbesi", 12, 4.5f, 0.8f, 2.4f, 160), Slam("Uğultu", 18, 9, 1.4f, 8, 8), Rain("Kök Yağmuru", 15, 3.6f, 5, 8, 0.2f, 1.3f, 7, 40) } },
            new CreatureArms { Speed = 7.5f, Attacks = new[] {
                Swing("Taş", 3, 2, 0.45f, 1.4f), Charge("Yuvarlanma", 7, 1, 14, 18, 0.7f, 5, 3, 13) } },
            new CreatureArms { Speed = 4.5f, Attacks = new[] {
                Swing("Yumruk", 12, 3, 0.8f, 2.2f), Slam("Taş Dalga", 16, 6, 1.1f, 7, 5) } },
            new CreatureArms { Speed = 5.5f, Attacks = new[] {
                Swing("Kazma", 9, 2.8f, 0.65f, 1.8f), Rain("Alttan Fırlama", 14, 3.4f, 1, 0, 0, 1, 6, 22) } },
            new CreatureArms { Speed = 0, Attacks = new[] {
                Swing("Köz", 14, 4.5f, 0.8f, 2.4f, 160), Slam("Alev Halkası", 22, 10, 1.4f, 9, 9), Rain("Lav Topları", 18, 4.2f, 5, 9, 0.2f, 1.4f, 7, 45) } }
        };

        internal static CreatureAttack Swing(string name, float damage, float radius, float windup, float cooldown, float arc = 100) => new CreatureAttack
        { Name = name, Shape = AttackShape.Swing, Damage = damage, Radius = radius, MaxRange = radius * 0.8f, Windup = windup, Cooldown = cooldown, Arc = arc };

        internal static CreatureAttack Slam(string name, float damage, float radius, float windup, float cooldown, float range) => new CreatureAttack
        { Name = name, Shape = AttackShape.Slam, IsSkill = true, Damage = damage, Radius = radius, MaxRange = range, Windup = windup, Cooldown = cooldown, Rest = 0.8f };

        internal static CreatureAttack Charge(string name, float damage, float width, float length, float speed, float windup, float cooldown, float min, float max) => new CreatureAttack
        { Name = name, Shape = AttackShape.Charge, IsSkill = true, Damage = damage, Radius = width, Length = length, Speed = speed, Windup = windup, Cooldown = cooldown, MinRange = min, MaxRange = max, Rest = 0.8f };

        internal static CreatureAttack Rain(string name, float damage, float radius, int count, float spread, float gap, float windup, float cooldown, float range) => new CreatureAttack
        { Name = name, Shape = AttackShape.Rain, IsSkill = true, Damage = damage, Radius = radius, Count = count, Spread = spread, Gap = gap, Windup = windup, Cooldown = cooldown, MaxRange = range, Rest = 0.8f };

        // Kamp
        public CampSettings Camp = new CampSettings();
        public BossSettings Boss = new BossSettings();

        // Base'in koruyucu boss'u
        public GuardSettings Guard = new GuardSettings();

        // Bölgelerin seçkin yaratıkları
        public EliteSettings Elite = new EliteSettings();

        public bool IsNight(float hour) => hour >= NightStart || hour < NightEnd;
    }
}
