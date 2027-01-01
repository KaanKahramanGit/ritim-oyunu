using System;

namespace RitimOyunu.Game.Town.Sim
{
    /// <summary>Atölyelerde güçlendirmenin sayıları. Diziler derece sırasıyladır; atölyenin seviyesi kadar derece alınır.</summary>
    [Serializable]
    public sealed class GearSettings
    {
        /// <summary>Verilen hasarın çarpanına eklenen.</summary>
        public double[] WeaponBonus = { 0.1, 0.2, 0.3 };
        /// <summary>Alınan hasardan düşülen pay.</summary>
        public double[] ArmourBonus = { 0.08, 0.16, 0.24 };
        public int[] Wood = { 15, 30, 50 };
        public int[] Stone = { 25, 50, 80 };
        public int[] Gold = { 15, 40, 80 };
    }

    public enum GearResult { Done, NotWorkshop, LevelTooLow, MaxGrade, NotEnough }

    /// <summary>Bir oyuncunun silah ve zırh derecesi; kendi atölyelerinde yükselir.</summary>
    public sealed class Gear
    {
        private readonly GearSettings _settings;

        /// <summary>0: güçlendirilmemiş.</summary>
        public int Weapon { get; private set; }
        public int Armour { get; private set; }
        public double DamageScale => 1 + (Weapon == 0 ? 0 : _settings.WeaponBonus[Weapon - 1]);
        public double TakenScale => 1 - (Armour == 0 ? 0 : _settings.ArmourBonus[Armour - 1]);

        public Gear(GearSettings settings) => _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        public int GradeAt(TownBuilding workshop) => workshop.Kind == BuildingKind.WeaponSmith ? Weapon : Armour;

        /// <summary>Sonraki derecenin bedeli ve alınabilir mi; malzemeye bakmaz.</summary>
        public GearResult Look(TownBuilding workshop, out int gold, out int wood, out int stone)
        {
            gold = wood = stone = 0;
            if (workshop == null || workshop.Kind != BuildingKind.WeaponSmith && workshop.Kind != BuildingKind.Armoury) return GearResult.NotWorkshop;
            int grade = GradeAt(workshop);
            if (grade >= _settings.Gold.Length) return GearResult.MaxGrade;
            gold = _settings.Gold[grade];
            wood = _settings.Wood[grade];
            stone = _settings.Stone[grade];
            return grade >= workshop.Level ? GearResult.LevelTooLow : GearResult.Done;
        }

        public GearResult Improve(TownSim town, TownBuilding workshop)
        {
            GearResult can = Look(workshop, out int gold, out int wood, out int stone);
            if (can != GearResult.Done) return can;
            if (!town.TrySpend(gold, wood, stone)) return GearResult.NotEnough;
            if (workshop.Kind == BuildingKind.WeaponSmith) Weapon++;
            else Armour++;
            return GearResult.Done;
        }
    }
}
