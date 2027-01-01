using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    /// <summary>Koruyucu boss'un base'in bir seviyesindeki hâli.</summary>
    [Serializable]
    public sealed class GuardLevel
    {
        public float Health;
        /// <summary>Öldükten bu kadar saniye sonra geri gelir.</summary>
        public float Respawn;
        /// <summary>Açık yetenek sayısı; düz vuruş hep açıktır.</summary>
        public int Skills;
        /// <summary>Yanındaki küçük yaratık sayısı.</summary>
        public int Helpers;
        /// <summary>Yarı canın altında hızlanır.</summary>
        public bool Rages;
    }

    /// <summary>
    /// Base'i bekleyen boss'un sayıları. Hangi boss olduğunu base'in kurulduğu bölge belirler; hepsi eşit güçtedir: aynı sıradaki
    /// saldırıların hasarı ve beklemesi türden türe aynıdır.
    /// </summary>
    [Serializable]
    public sealed class GuardSettings
    {
        /// <summary>Sıra numarası base seviyesidir.</summary>
        public GuardLevel[] Levels =
        {
            new GuardLevel { Health = 400, Respawn = 120, Skills = 1 },
            new GuardLevel { Health = 650, Respawn = 150, Skills = 2 },
            new GuardLevel { Health = 900, Respawn = 180, Skills = 3, Helpers = 2 },
            new GuardLevel { Health = 1200, Respawn = 210, Skills = 3, Helpers = 4, Rages = true }
        };

        /// <summary>Base'in ortasından bu kadar uzaktakini görür ve bu kadar uzağa gider (harita birimi).</summary>
        public float Sight = 34, Roam = 24;
        /// <summary>Base'i kuşatan yaratıklara vuruşu: yakındaki erişimi, köklü boss'un menzili, arası (yardımcıda iki katı) ve hasarı.</summary>
        public float DefendReach = 1.5f, DefendRange = 22, DefendRest = 4, DefendShare = 0.5f; // DefendShare: kuşatana her vuruşta azami canının bu payı; bölge ne kadar zor olursa olsun süre aynı kalır
        /// <summary>Ölen yardımcı, boss ayaktayken bu kadar saniye sonra geri gelir.</summary>
        public float HelperRespawn = 45;
        /// <summary>Köklü boss'lar yürümez: rakip gövdelerinden bu kadar uzaksa toprağa girip yanında çıkar.</summary>
        public float BurrowRange = 9, BurrowTime = 0.9f, BurrowRest = 7;

        /// <summary>Yıkılan base'in zindanı: boss bu kadar saniye sonra, canı bu kadar katıyla kalkar; yanında bu kadar fazla yardımcı olur.</summary>
        public float RuinWait = 6, RuinHealth = 1.5f;
        public int RuinHelpers = 2;

        /// <summary>
        /// Haritadaki bölgelerin sırasıyla boss'un ailesi: 0 Koca Boynuz, 1 Çağıran, 2 Ocakkalp. Orta yeşil 0, batı karanlık 1, güney
        /// ateş 2. GEÇİCİ: kuzeydeki buzun ve doğudaki şimşeğin kendi boss'u çizilene kadar kuzey 0, doğu 2 kullanır.
        /// </summary>
        public int[] FamilyOfRegion =
        {
            0, 0, 0, 0, 0, 0, 0, 0, // orta
            0, 0, 0, 0, 0,          // kuzey: buz
            2, 2, 2, 2, 2,          // doğu: şimşek
            2, 2, 2, 2, 2,          // güney: ateş
            1, 1, 1, 1, 1,          // batı: karanlık
            0, 0, 0,                // kuzeydoğu
            2, 2, 2,                // güneydoğu
            1, 2, 1,                // güneybatı
            1, 1, 1,                // kuzeybatı
            2, 1                    // donmuş yanardağ, fırtına çukuru
        };

        /// <summary>Boss'ların saldırıları, aile sırasıyla. İlki düz vuruş; ötekiler açılma sırasıyla yetenekler.</summary>
        public CreatureArms[] Arms =
        {
            new CreatureArms { Speed = 5.5f, Attacks = new[] {
                CreatureSettings.Swing("Pençe", 14, 4.2f, 0.8f, 2.4f, 140), CreatureSettings.Slam("Yer Sarsıntısı", 20, 8.5f, 1.35f, 8, 7.5f),
                CreatureSettings.Rain("Gök Taşları", 16, 4.2f, 4, 9, 0.2f, 1.5f, 10, 40), CreatureSettings.Charge("Koca Hücum", 22, 2.8f, 26, 28, 1.3f, 12, 8, 28) } },
            new CreatureArms { Speed = 0, Attacks = new[] {
                CreatureSettings.Swing("Kök Darbesi", 14, 4.2f, 0.8f, 2.4f, 140), CreatureSettings.Slam("Uğultu", 20, 8.5f, 1.35f, 8, 7.5f),
                CreatureSettings.Rain("Kök Yağmuru", 16, 4.2f, 4, 9, 0.2f, 1.5f, 10, 40), CreatureSettings.Slam("Kök Halkası", 22, 12.5f, 1.9f, 12, 11) } },
            new CreatureArms { Speed = 0, Attacks = new[] {
                CreatureSettings.Swing("Köz", 14, 4.2f, 0.8f, 2.4f, 140), CreatureSettings.Slam("Alev Halkası", 20, 8.5f, 1.35f, 8, 7.5f),
                CreatureSettings.Rain("Lav Topları", 16, 4.2f, 4, 9, 0.2f, 1.5f, 10, 40), CreatureSettings.Slam("Ocak Patlaması", 22, 12.5f, 1.9f, 12, 11) } }
        };
    }
}
