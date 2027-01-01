using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Altının ve haritadaki yatakların sayıları. Altın beklemekle artmaz: haritadan toplanır, sınırlı madenlerden elle ya da
    /// taş ocağı ve conveyor ile çıkar, yere düşenden alınır. Binaların sayıları BuildingSettings'tedir. Yaratıkların ve sandığın bıraktığı altın CampSettings'tedir. Uzunluklar harita birimidir.
    /// </summary>
    [Serializable]
    public sealed class GoldSettings
    {
        /// <summary>Ana bina bitince elde olan altın.</summary>
        public int StartGold = 60;
        /// <summary>Haritadaki altın noktasının bir parçası, F ile bir alışta.</summary>
        public int NodeGold = 5;

        /// <summary>Yatakta F basılıyken iki kazma arası, saniye.</summary>
        public double HandSeconds = 0.7;
        /// <summary>Bir kazmada çıkan kaynak.</summary>
        public int HandAmount = 1;

        /// <summary>Başlangıç kamplarının yakınındaki madenlerin altını.</summary>
        public int NearMineGold = 100;
        /// <summary>Haritaya yayılan madenlerin en az ve en çok altını.</summary>
        public int MinMineGold = 150;
        public int MaxMineGold = 300;
        /// <summary>Her başlangıç kampının çevresindeki maden sayısı ve uzaklıkları.</summary>
        public int NearMines = 2;
        public double NearFrom = 40;
        public double NearTo = 130;
        /// <summary>Haritanın geri kalanında bu kenarlı her kareye bir maden aranır.</summary>
        public double Spread = 200;
        /// <summary>İki maden birbirine bundan yakın olmaz.</summary>
        public double MinGap = 50;

        /// <summary>Her altın madeninin yakınında bir odunluk ve bir taş yatağı aranır: uzaklığı ve içindeki.</summary>
        public double CompanionFrom = 18;
        public double CompanionTo = 34;
        public int DepositWood = 250;
        public int DepositStone = 250;

        /// <summary>Köyün inşa alanı: bant ana binadan bu kadar uzağa döşenir.</summary>
        public double BuildRadius = 40;
        /// <summary>Çantadaki altın ana binaya bu kadar yakından bırakılır.</summary>
        public double DepositReach = 9;
        /// <summary>Deneme rakibinin üstündeki altın; bir kez düşer.</summary>
        public int RivalGold = 20;
    }
}
