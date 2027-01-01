using System;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;

namespace RitimOyunu.Game.Koy.Sim
{
    /// <summary>Ana bina buraya kurulabilir mi, kurulamıyorsa neden?</summary>
    public enum SiteVerdict
    {
        Ok,
        /// <summary>Tek kurma hakkı kullanıldı.</summary>
        AlreadyFounded,
        TooFar,
        /// <summary>Karakter ana binanın yerinde duruyor.</summary>
        PlayerInWay,
        /// <summary>Su, dağ ya da haritanın dışı.</summary>
        Closed,
        /// <summary>Kamp, çıkış, mağara, harabe gibi bir yer.</summary>
        Reserved,
        /// <summary>Ağaç, kaya ya da kaynak.</summary>
        Obstacle,
        Steep,
        /// <summary>Cevherle ana bina birbirine yer bırakmıyor.</summary>
        NoRoom,
        /// <summary>Bina konunca karakter ağaç, su ve binanın arasında kapalı kalır.</summary>
        BlocksExit
    }

    /// <summary>Haritadaki bir noktanın çevresinden kasaba haritası çıkarır. Rastgelelik yoktur.</summary>
    public static class VillageSite
    {
        /// <param name="map">Yer uygunsa kurulacak köyün haritası; değilse null.</param>
        public static SiteVerdict Check(VillageGrid grid, VillageSettings settings, GroundMap ground, IOreSource ore, out TownMap map)
        {
            map = null;
            double half = TownSettings.CentreSize * settings.CellSize / 2;
            GroundFlag centre = ground.Look(grid.CentreX - half, grid.CentreY - half, grid.CentreX + half, grid.CentreY + half, out double rise);
            if ((centre & GroundFlag.Closed) != 0) return SiteVerdict.Closed;
            if ((centre & GroundFlag.Reserved) != 0) return SiteVerdict.Reserved;
            if ((centre & GroundFlag.Obstacle) != 0) return SiteVerdict.Obstacle;
            if (rise > settings.MaxCentreRise) return SiteVerdict.Steep;

            TownMap site = MapOf(grid, settings, ground);
            if (!ore.TryPlace(grid, site)) return SiteVerdict.NoRoom;
            map = site;
            return SiteVerdict.Ok;
        }

        /// <summary>Yere bakmadan köyün haritası: inşa edilebilen hücreler açık, ötekiler kapalı.</summary>
        internal static TownMap MapOf(VillageGrid grid, VillageSettings settings, GroundMap ground)
        {
            var cells = new GridMap(grid.Size, grid.Size);
            Cell corner = grid.FromCentre(-(TownSettings.CentreSize / 2), -(TownSettings.CentreSize / 2));
            for (int y = 0; y < grid.Size; y++)
            for (int x = 0; x < grid.Size; x++)
            {
                var cell = new Cell(x, y);
                if (!IsCentre(cell, corner) && !IsBuildable(grid, settings, ground, cell)) cells.Block(cell);
            }
            return new TownMap(cells, corner, grid.FromCentre(0, 0));
        }

        internal static bool IsCentre(Cell cell, Cell corner) =>
            cell.X >= corner.X && cell.Y >= corner.Y &&
            cell.X < corner.X + TownSettings.CentreSize && cell.Y < corner.Y + TownSettings.CentreSize;

        internal static bool IsBuildable(VillageGrid grid, VillageSettings settings, GroundMap ground, Cell cell)
        {
            GridPoint middle = grid.ToMap(cell);
            double half = grid.CellSize / 2;
            double farX = Math.Abs(middle.X - grid.CentreX) + half, farY = Math.Abs(middle.Y - grid.CentreY) + half;
            if (Math.Sqrt(farX * farX + farY * farY) > settings.BuildRadius) return false;
            return ground.Look(middle.X - half, middle.Y - half, middle.X + half, middle.Y + half, out double rise) == GroundFlag.None &&
                   rise <= settings.MaxCellRise;
        }
    }
}
