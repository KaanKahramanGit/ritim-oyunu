using System;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>Kasabada biriken kaynaklar.</summary>
    public enum Resource { Gold, Wood, Stone }

    /// <summary>Bir bina türünün sayıları. Diziler seviye sırasıyladır: ilki 1. seviye.</summary>
    [Serializable]
    public sealed class BuildingSpec
    {
        public BuildingKind Kind;
        /// <summary>Kapladığı karenin kenarı, hücre.</summary>
        public int Size = 1;
        public int Wood;
        public int Stone;
        /// <summary>Yıkılana kadar dayandığı darbe. Her seviyede bu kadar artar.</summary>
        public int Blows = 10;
        /// <summary>2. ve 3. seviyeye yükseltmenin altını. Boşsa yükseltilmez.</summary>
        public int[] UpgradeGold = Array.Empty<int>();

        public int MaxLevel => 1 + UpgradeGold.Length;
    }

    /// <summary>Canavarlara ateş eden bir kulenin sayıları. Uzunluklar harita birimi, diziler seviye sırasıyladır.</summary>
    [Serializable]
    public sealed class TowerSpec
    {
        public BuildingKind Kind;
        public double Range;
        /// <summary>Bundan yakındakine atamaz.</summary>
        public double MinRange;
        /// <summary>İki atış arası, saniye.</summary>
        public double[] Seconds;
        public double Damage;
        /// <summary>0 ise yalnız hedefe değer; değilse düştüğü yerin çevresine.</summary>
        public double Radius;
        /// <summary>Merminin hızı, birim/saniye.</summary>
        public double Speed;
    }

    /// <summary>
    /// Kaynak, savunma ve ekipman binalarının bütün sayıları. Başlangıç değerleridir, oynanarak seçilecek.
    /// Odun ve taş kurar, altın yükseltir.
    /// </summary>
    [Serializable]
    public sealed class BuildingSettings
    {
        /// <summary>Oduncu kampı ve taş ocağı bu kadar saniyede bir kaynak çıkarır, seviye sırasıyla.</summary>
        public double[] WorkSeconds = { 2, 1.5, 1 };
        /// <summary>Ana binanın tuttuğu en çok odun ve en çok taş. Altının sınırı yoktur.</summary>
        public int BaseStorage = 200;
        /// <summary>Her deponun eklediği yer, seviye sırasıyla.</summary>
        public int[] StoreSpace = { 200, 400, 700 };
        /// <summary>Conveyor'ın dayandığı darbe.</summary>
        public int BeltBlows = 2;
        /// <summary>Hasarın tamamını onarmak, binanın odun ve taş bedelinin bu payıdır.</summary>
        public double RepairShare = 0.5;

        public BuildingSpec[] Buildings =
        {
            new BuildingSpec { Kind = BuildingKind.LumberCamp, Size = OreMine.Size, Wood = 20, Blows = 15, UpgradeGold = new[] { 30, 80 } },
            new BuildingSpec { Kind = BuildingKind.Quarry, Size = OreMine.Size, Wood = 25, Stone = 10, Blows = 18, UpgradeGold = new[] { 30, 80 } },
            new BuildingSpec { Kind = BuildingKind.Store, Size = 2, Wood = 30, Stone = 20, Blows = 18, UpgradeGold = new[] { 30, 80 } },
            new BuildingSpec { Kind = BuildingKind.Wall, Size = 1, Stone = 2, Blows = 8, UpgradeGold = new[] { 2, 5 } },
            new BuildingSpec { Kind = BuildingKind.Gate, Size = 1, Wood = 6, Stone = 2, Blows = 8, UpgradeGold = new[] { 4, 10 } },
            new BuildingSpec { Kind = BuildingKind.ArcherTower, Size = 2, Wood = 25, Stone = 15, Blows = 14, UpgradeGold = new[] { 40, 100 } },
            new BuildingSpec { Kind = BuildingKind.Catapult, Size = 2, Wood = 40, Stone = 40, Blows = 16, UpgradeGold = new[] { 60, 140 } },
            new BuildingSpec { Kind = BuildingKind.WeaponSmith, Size = 2, Wood = 30, Stone = 30, Blows = 18, UpgradeGold = new[] { 50, 120 } },
            new BuildingSpec { Kind = BuildingKind.Armoury, Size = 2, Wood = 25, Stone = 40, Blows = 18, UpgradeGold = new[] { 50, 120 } }
        };

        public TowerSpec[] Towers =
        {
            new TowerSpec { Kind = BuildingKind.ArcherTower, Range = 14, Seconds = new[] { 0.8, 0.65, 0.5 }, Damage = 6, Speed = 45 },
            new TowerSpec { Kind = BuildingKind.Catapult, Range = 24, MinRange = 6, Seconds = new[] { 3, 2.5, 2 }, Damage = 20, Radius = 4, Speed = 20 }
        };

        /// <summary>Kurulamayan türde null (ana bina, conveyor).</summary>
        public BuildingSpec Find(BuildingKind kind)
        {
            foreach (BuildingSpec spec in Buildings) if (spec.Kind == kind) return spec;
            return null;
        }

        public TowerSpec FindTower(BuildingKind kind)
        {
            foreach (TowerSpec spec in Towers) if (spec.Kind == kind) return spec;
            return null;
        }
    }
}
