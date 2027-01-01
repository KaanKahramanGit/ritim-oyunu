using System;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>
    /// Altının sayıları. Altın beklemekle artmaz: haritadan toplanır, sınırlı madenlerden bantla çekilir ya da yere düşenden
    /// alınır. Yaratıkların ve sandığın bıraktığı altın CampSettings'tedir. Uzunluklar harita birimidir.
    /// </summary>
    [Serializable]
    public sealed class GoldSettings
    {
        /// <summary>Ana bina bitince elde olan altın.</summary>
        public int StartGold = 60;
        /// <summary>Haritadaki altın noktasının bir parçası, F ile bir alışta.</summary>
        public int NodeGold = 5;

        /// <summary>Bandı bağlı madenin iki altını arası, saniye.</summary>
        public double MineSeconds = 1;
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

        /// <summary>Köyün inşa alanı: bant ana binadan bu kadar uzağa döşenir.</summary>
        public double BuildRadius = 40;
        /// <summary>Çantadaki altın ana binaya bu kadar yakından bırakılır.</summary>
        public double DepositReach = 7;
        /// <summary>Deneme rakibinin üstündeki altın; bir kez düşer.</summary>
        public int RivalGold = 20;
    }
}
