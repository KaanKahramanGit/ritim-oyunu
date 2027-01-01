using System;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>Ana bina kurulmadan önceki önizleme: 3x3 yer, köy alanının sınırı ve uygunsa alana giren madenler.</summary>
    public sealed class SitePreview : IDisposable
    {
        private const int RingParts = 72;

        private readonly FlatMesh _marks;
        private readonly MeshObject _object;

        public SitePreview(Transform parent, Func<float, float, float> height)
        {
            _marks = new FlatMesh(height);
            _object = new MeshObject("Koy yer secimi", parent, _marks.Mesh, "Koy/KoyIsaret");
        }

        public void Dispose() => _object.Dispose();
        public void Hide() => _object.SetActive(false);

        /// <param name="map">VillageWorld.Check'in verdiği harita; yer uygun değilse null.</param>
        public void Draw(double x, double y, VillageSettings settings, TownMap map)
        {
            var grid = new VillageGrid(VillageWorld.Snap(x), VillageWorld.Snap(y), settings);
            var middle = new Vector2((float)grid.CentreX, (float)grid.CentreY);
            Color color = map != null ? VillageView.Good : VillageView.Bad;
            _marks.Clear();
            float half = (float)settings.CellSize * 0.44f;
            for (int cy = -1; cy <= 1; cy++)
            for (int cx = -1; cx <= 1; cx++)
                _marks.Add(MapPoint(grid, grid.FromCentre(cx, cy)), VillageView.North, half, half, 0.15f, VillageView.Fade(color, 0.6f));

            float radius = (float)settings.BuildRadius, part = Mathf.PI * radius / RingParts;
            for (int i = 0; i < RingParts; i++)
            {
                float angle = i * 2f * Mathf.PI / RingParts;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                _marks.Add(middle + outward * radius, outward, part, 0.09f, 0.12f, VillageView.Fade(color, 0.75f));
            }
            if (map != null)
                for (int cell = 0; cell < grid.Size * grid.Size; cell++)
                {
                    var ore = new Cell(cell % grid.Size, cell / grid.Size);
                    if (map.IsOre(ore) || InMine(map, ore)) _marks.Add(MapPoint(grid, ore), VillageView.North, half, half, 0.1f, VillageView.Fade(VillageView.Ore, 0.8f));
                }
            _marks.Write();
            _object.SetActive(true);
        }

        private static bool InMine(TownMap map, Cell cell)
        {
            foreach ((Cell corner, OreMine _) in map.Mines)
                if (cell.X >= corner.X && cell.Y >= corner.Y && cell.X < corner.X + OreMine.Size && cell.Y < corner.Y + OreMine.Size) return true;
            return false;
        }

        private static Vector2 MapPoint(VillageGrid grid, Cell cell)
        {
            GridPoint point = grid.ToMap(cell);
            return new Vector2((float)point.X, (float)point.Y);
        }
    }
}
