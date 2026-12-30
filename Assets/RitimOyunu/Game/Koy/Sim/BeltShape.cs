using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Bandın hangi çizimle gösterileceği. Kuralları etkilemez.</summary>
    public enum BeltShape
    {
        Straight,
        /// <summary>Cevher, akış yönüne bakınca soldan giriyor.</summary>
        CornerFromLeft,
        CornerFromRight,
        /// <summary>Hattın açık ucu: cevher gidecek yer bulamıyor.</summary>
        End
    }

    public static class BeltShapes
    {
        /// <summary>Yalnız bir yandan beslenen bant köşedir; arkadan da ya da iki yandan beslenen düz çizilir.</summary>
        public static BeltShape Of(TownSim town, TownBuilding belt)
        {
            int forward = (int)belt.Direction;
            bool left = IsFedFrom(town, belt, (Direction)((forward + 3) % 4));
            bool right = IsFedFrom(town, belt, (Direction)((forward + 1) % 4));
            bool back = IsFedFrom(town, belt, (Direction)((forward + 2) % 4));
            if (!back && left != right) return left ? BeltShape.CornerFromLeft : BeltShape.CornerFromRight;
            return town.HasOutlet(belt.Cell, belt.Direction) ? BeltShape.Straight : BeltShape.End;
        }

        private static bool IsFedFrom(TownSim town, TownBuilding belt, Direction side)
        {
            TownBuilding feeder = town.BuildingAt(belt.Cell.Neighbour(side));
            return feeder != null && feeder.Kind == BuildingKind.Belt && feeder.Cell.Neighbour(feeder.Direction).Equals(belt.Cell);
        }
    }
}
