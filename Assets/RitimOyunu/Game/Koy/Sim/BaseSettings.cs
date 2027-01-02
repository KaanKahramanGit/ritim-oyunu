using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Base'in bir seviyesi: oraya yükselmenin bedeli ve o seviyedeki can ile depo.</summary>
    [Serializable]
    public sealed class BaseLevel
    {
        public int Wood, Stone, Gold;
        /// <summary>İnşaat süresi, saniye.</summary>
        public float BuildSeconds;
        /// <summary>Bir sur parçasının canı.</summary>
        public float WallHealth;
        /// <summary>Ana binanın canı. ÖNERİ: ekip daha konuşmadı.</summary>
        public float MainHealth;
        public int StashSlots;
    }

    /// <summary>Grubun ödeyeceği ya da ödediği kaynak.</summary>
    public struct BaseCost
    {
        public int Wood, Stone, Gold;
    }

    /// <summary>Altın yatağının bir boyu.</summary>
    [Serializable]
    public sealed class DepositSettings
    {
        public int Gold;
        /// <summary>Bir kazışta çıkan altın: zengin yatak daha hızlı doldurur.</summary>
        public int PerDig;
    }

    /// <summary>
    /// Base'in ve altının bütün sayıları; başlangıç değerleridir. Süreler saniye, uzunluklar harita birimidir.
    /// Tezgâhınkiler eşya ayarlarında, koruyucu boss'unkiler yaratık ayarlarındadır.
    /// </summary>
    [Serializable]
    public sealed class BaseSettings
    {
        /// <summary>Sıra numarası seviyedir. Bedeller 4., 9. ve 15. dakika hedefine göre seçildi, oynanarak ayarlanacak.</summary>
        public BaseLevel[] Levels =
        {
            new BaseLevel { BuildSeconds = 10, WallHealth = 150, MainHealth = 800, StashSlots = 10 },
            new BaseLevel { Wood = 60, Gold = 50, BuildSeconds = 15, WallHealth = 300, MainHealth = 1200, StashSlots = 20 },
            new BaseLevel { Wood = 150, Gold = 150, BuildSeconds = 20, WallHealth = 500, MainHealth = 1700, StashSlots = 30 },
            new BaseLevel { Wood = 250, Stone = 150, Gold = 250, BuildSeconds = 30, WallHealth = 750, MainHealth = 2400, StashSlots = 40 }
        };

        /// <summary>Base grubundur. Her ek oyuncu bedeli bu kadar artırır, depoya da bu kadar göz ekler.</summary>
        public float ExtraPlayerCost = 0.6f;
        public int ExtraPlayerSlots = 5;

        public BaseCost CostOf(int level, int players)
        {
            BaseLevel l = Levels[level];
            double many = 1 + ExtraPlayerCost * (Math.Max(1, players) - 1);
            return new BaseCost { Wood = (int)Math.Round(l.Wood * many), Stone = (int)Math.Round(l.Stone * many), Gold = (int)Math.Round(l.Gold * many) };
        }

        public int SlotsOf(int level, int players) => Levels[level].StashSlots + ExtraPlayerSlots * (Math.Max(1, players) - 1);

        /// <summary>Yıkılan base'in zindanındaki sandık: deponun yanında yükseltmelere harcananın bu payı ve bu kadar altın. ÖNERİ.</summary>
        public float RuinShare = 0.5f;
        public int RuinGold = 30;

        /// <summary>İnşa alanının yarıçapı: surun en geniş hâli. En büyük ana bina içinde kalır, baskın halkası (16) dışında.</summary>
        public float BuildRadius = 15;
        /// <summary>Bir sur parçasının odunu.</summary>
        public int WallWood = 2;
        /// <summary>Kapının canı, surun bu kadarıdır.</summary>
        public float GateHealth = 0.5f;
        /// <summary>Son darbeden bu kadar sonra onarım başlar ve saniyede canın bu payı dolar.</summary>
        public float RepairDelay = 20, RepairShare = 0.01f;

        /// <summary>Çantada taşınabilen en çok altın.</summary>
        public int GoldLimit = 50;
        /// <summary>Bir depo gözüne sığan kaynak.</summary>
        public int StackSize = 50;

        /// <summary>Küçükten büyüğe; yatak, uyan en büyük boydadır. Küçüğü de tek başına 3. seviyeye yeter.</summary>
        public DepositSettings[] Deposits =
        {
            new DepositSettings { Gold = 500, PerDig = 3 },
            new DepositSettings { Gold = 700, PerDig = 5 },
            new DepositSettings { Gold = 1000, PerDig = 8 }
        };
        /// <summary>İki kazışın arası.</summary>
        public float DigTime = 0.8f;

        /// <summary>Maden binası: bedeli, inşaatı, bir altının süresi ve içinde en çok kaç altın durur. ÖNERİ.</summary>
        public int MineWood = 20, MineStone = 10;
        public float MineBuildSeconds = 10, MineSeconds = 2;
        public int MineStore = 50;
    }
}
