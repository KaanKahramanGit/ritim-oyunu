using System;
using System.Collections.Generic;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Bir köyün geçici küp görüntüsü. Ölçüler harita birimidir; bir hücre 2 birimdir ve parçalar ona göre yazılmıştır.
    /// Işık, gün döngüsü ve savaş sisi haritanın gölgelendirici değerlerinden gelir (KoyKup, KoyGolge).
    /// </summary>
    public sealed class VillageView : IDisposable
    {
        private const float SmokeSeconds = 2.6f;
        private const int SmokeCount = 3;

        private static readonly Color Ore = new Color(0.58f, 0.36f, 0.20f), Item = new Color(0.86f, 0.52f, 0.24f),
            Belt = new Color(0.20f, 0.21f, 0.22f), Rail = new Color(0.46f, 0.47f, 0.47f), Arrow = new Color(0.90f, 0.86f, 0.68f),
            Mine = new Color(0.47f, 0.32f, 0.26f), Dark = new Color(0.15f, 0.14f, 0.14f), Smoke = new Color(0.62f, 0.61f, 0.58f),
            Wall = new Color(0.55f, 0.46f, 0.33f), Roof = new Color(0.50f, 0.27f, 0.18f), Bad = new Color(0.78f, 0.24f, 0.18f),
            Good = new Color(0.42f, 0.72f, 0.42f), Line = new Color(0.90f, 0.84f, 0.66f);

        private readonly Village _village;
        private readonly Func<float, float, float> _height;
        private readonly BoxMesh _fixed = new BoxMesh(), _moving = new BoxMesh(), _marks = new BoxMesh();
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<Object> _owned = new List<Object>();
        private readonly List<PlannedBelt> _planned = new List<PlannedBelt>();
        private long _drawnState;
        private bool _hasDrawn;

        /// <param name="height">Haritanın (x, y) noktasındaki yükseklik.</param>
        public VillageView(Village village, Transform parent, Func<float, float, float> height)
        {
            _village = village;
            _height = height;
            Material box = NewMaterial("Koy/KoyKup"), shadow = NewMaterial("Koy/KoyGolge"), mark = NewMaterial("Koy/KoyIsaret");
            Add("Koy binalar", parent, _fixed, box, shadow);
            Add("Koy hareketli", parent, _moving, box, shadow);
            Add("Koy isaretler", parent, _marks, mark);
        }

        public void Dispose()
        {
            foreach (GameObject shown in _objects)
                if (shown != null) Object.Destroy(shown);
            foreach (Object owned in _owned)
                if (owned != null) Object.Destroy(owned);
        }

        public void Hide() => SetActive(false);

        /// <param name="isSeen">Haritadaki nokta şu an görüş alanında mı?</param>
        /// <param name="own">Oyuncunun kendi köyü: uzaktan da son hâliyle, solgun görünür.</param>
        /// <param name="isKnown">Bu base daha önce görüldü mü? Başkasının köyünden akılda yalnız ana bina kalır.</param>
        /// <param name="time">Duman için, saniye.</param>
        public void Draw(Func<float, float, bool> isSeen, bool own, bool isKnown, double blend, float time)
        {
            SetActive(true);
            DrawBuildings(isSeen, own, isKnown);

            _moving.Clear();
            double progress = _village.Town.BeltProgress(blend);
            foreach (TownBuilding building in _village.Town.Buildings)
            {
                if (building.Item != null) DrawItem(building.Item, progress, isSeen);
                if (building.Kind != BuildingKind.Mine) continue;
                Vector2 at = MapPoint(building.Cell);
                if (isSeen(at.x, at.y)) DrawSmoke(at, building.Cell, time);
            }
            foreach (TownItem item in _village.Town.Arrived) DrawItem(item, progress, isSeen);
            _moving.Write();
        }

        // ---- Binalar ----

        /// <summary>Durağan ağ yalnız bir şey değişince yeniden kurulur.</summary>
        private void DrawBuildings(Func<float, float, bool> isSeen, bool own, bool isKnown)
        {
            TownSim town = _village.Town;
            long state = 17;
            foreach (TownBuilding b in town.Buildings)
                state = unchecked(state * 1000003 + b.Id * 16 + (int)b.Direction * 4 + (IsShown(b) ? 2 : 0) + (IsOpenEnd(b) ? 1 : 0));
            if (_hasDrawn && state == _drawnState) return;
            _hasDrawn = true;
            _drawnState = state;

            _fixed.Clear();
            TownMap map = town.Map;
            for (int y = 0; y < map.Grid.Height; y++)
            for (int x = 0; x < map.Grid.Width; x++)
                if (map.IsOre(new Cell(x, y))) DrawOre(MapPoint(new Cell(x, y)));
            foreach (TownBuilding building in town.Buildings)
                if (IsShown(building)) DrawBuilding(building);
            _fixed.Write();

            bool IsShown(TownBuilding b)
            {
                if (own) return true;
                Vector2 at = MapPoint(b.Cell);
                return b.Kind == BuildingKind.Centre && isKnown || isSeen(at.x, at.y);
            }
        }

        private bool IsOpenEnd(TownBuilding b) => b.Kind == BuildingKind.Belt && !_village.Town.HasOutlet(b.Cell, b.Direction);

        private void DrawOre(Vector2 at)
        {
            float ground = _height(at.x, at.y);
            _fixed.Box(at, North, 0.92f, 0.92f, ground - 0.3f, ground + 0.07f, Ore);
            _fixed.Box(at + new Vector2(-0.4f, -0.36f), North, 0.26f, 0.22f, ground, ground + 0.28f, Item);
            _fixed.Box(at + new Vector2(0.4f, 0.32f), North, 0.2f, 0.28f, ground, ground + 0.22f, Item);
        }

        private void DrawBuilding(TownBuilding building)
        {
            Vector2 at = MapPoint(building.Cell);
            float ground = _height(at.x, at.y);
            switch (building.Kind)
            {
                case BuildingKind.Centre:
                    at = MapPoint(new Cell(building.Cell.X + TownSettings.CentreSize / 2, building.Cell.Y + TownSettings.CentreSize / 2));
                    ground = _height(at.x, at.y);
                    _fixed.Box(at, North, 2.9f, 2.9f, ground - 1f, ground + 1.8f, Wall);
                    _fixed.Box(at, North, 2.1f, 2.1f, ground + 1.8f, ground + 2.8f, Roof);
                    _fixed.Box(at, North, 0.8f, 0.8f, ground + 2.8f, ground + 3.5f, Wall);
                    _fixed.Box(at + new Vector2(0f, 2.9f), North, 0.6f, 0.08f, ground, ground + 1.3f, Dark); // Kapı, güneyde
                    break;
                case BuildingKind.Mine:
                    _fixed.Box(at, North, 0.92f, 0.92f, ground - 1f, ground + 1.1f, Mine);
                    _fixed.Box(at + new Vector2(-0.25f, 0.28f), North, 0.44f, 0.4f, ground + 1.1f, ground + 1.18f, Dark);
                    _fixed.Box(at + ChimneyOffset, North, 0.26f, 0.26f, ground + 1.1f, ground + 1.75f, Rail);
                    break;
                default:
                    Vector2 forward = Forward(building.Direction);
                    var side = new Vector2(-forward.y, forward.x);
                    _fixed.Box(at, forward, 0.78f, 1f, ground - 0.3f, ground + 0.1f, Belt);
                    _fixed.Box(at - side * 0.86f, forward, 0.08f, 1f, ground - 0.3f, ground + 0.18f, Rail);
                    _fixed.Box(at + side * 0.86f, forward, 0.08f, 1f, ground - 0.3f, ground + 0.18f, Rail);
                    DrawArrow(_fixed, at, forward, ground + 0.44f, Arrow); // Cevherin üstünde
                    if (IsOpenEnd(building)) _fixed.Box(at + forward * 0.88f, forward, 0.9f, 0.1f, ground, ground + 0.42f, Bad);
                    break;
            }
        }

        // ---- Hareketliler ----

        private void DrawItem(TownItem item, double progress, Func<float, float, bool> isSeen)
        {
            GridPoint point = _village.Grid.ToMap(item.PositionAt(progress));
            var at = new Vector2((float)point.X, (float)point.Y);
            if (!isSeen(at.x, at.y)) return;
            float ground = _height(at.x, at.y);
            _moving.Box(at, North, 0.3f, 0.3f, ground + 0.1f, ground + 0.4f, Item);
        }

        /// <summary>Bacadan sürekli yükselir; her maden biraz farklı anda başlar.</summary>
        private void DrawSmoke(Vector2 at, Cell cell, float time)
        {
            float start = (cell.X * 0.37f + cell.Y * 0.61f) % 1f, ground = _height(at.x, at.y);
            for (int i = 0; i < SmokeCount; i++)
            {
                float rise = (time / SmokeSeconds + start + (float)i / SmokeCount) % 1f;
                float half = 0.24f * Mathf.Sin(Mathf.PI * rise), middle = ground + 1.8f + 1.7f * rise;
                _moving.Box(at + ChimneyOffset + new Vector2(0.25f * rise, 0f), North, half, half, middle - half, middle + half, Smoke);
            }
        }

        // ---- Izgara ve önizleme ----

        /// <summary>Araç seçili değilken: ızgara ve önizleme yok.</summary>
        public void HideMarks()
        {
            _marks.Clear();
            _marks.Write();
        }

        /// <param name="pointed">İmlecin hücresi; yoksa null.</param>
        /// <param name="direction">Bant aracında konacak yön.</param>
        public void DrawMarks(TownTool tool, Cell? pointed, Direction direction)
        {
            TownSim town = _village.Town;
            _marks.Clear();
            for (int y = 0; y < _village.World.Height; y++)
            for (int x = 0; x < _village.World.Width; x++)
            {
                var cell = new Cell(x, y);
                if (!_village.World.IsObstacle(cell) && town.BuildingAt(cell) == null) DrawFrame(cell, 0.05f, 0.03f, Fade(Line, 0.35f));
            }

            town.GetPlanned(_planned);
            foreach (PlannedBelt planned in _planned) DrawGhost(planned.Cell, true, planned.Direction);
            if (pointed.HasValue)
            {
                Cell cell = pointed.Value;
                if (tool == TownTool.Demolish) DrawFrame(cell, 1.3f, 0.12f, town.CanDemolish(cell) || town.IsWaiting(cell) ? Good : Bad);
                else if (tool == TownTool.Belt && town.IsBelt(cell)) DrawFrame(cell, 0.5f, 0.08f, Line); // Tık burada çevirir
                else
                {
                    BuildingKind kind = tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt;
                    DrawGhost(cell, town.CanPlace(kind, cell) == PlaceResult.Ok, kind == BuildingKind.Belt ? direction : (Direction?)null);
                }
            }
            _marks.Write();
        }

        private void DrawGhost(Cell cell, bool valid, Direction? arrow)
        {
            Vector2 at = MapPoint(cell);
            float level = _height(at.x, at.y) + (_village.Town.BuildingAt(cell) == null ? 0.1f : 1.3f);
            _marks.Box(at, North, 0.88f, 0.88f, level, level + 0.1f, Fade(valid ? Good : Bad, 0.6f));
            if (arrow.HasValue) DrawArrow(_marks, at, Forward(arrow.Value), level + 0.2f, Dark);
        }

        private void DrawFrame(Cell cell, float above, float half, Color color)
        {
            Vector2 at = MapPoint(cell);
            float level = _height(at.x, at.y) + above;
            for (int d = 0; d < 4; d++)
            {
                Vector2 forward = Forward((Direction)d);
                _marks.Box(at + forward * (0.97f - half), forward, 0.97f, half, level, level + 0.04f, color);
            }
        }

        // ---- Parçalar ----

        private static readonly Vector2 North = new Vector2(0f, -1f), ChimneyOffset = new Vector2(0.42f, -0.42f);

        private static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /// <summary>Izgara yönünün haritadaki karşılığı.</summary>
        private static Vector2 Forward(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return North;
                case Direction.Right: return new Vector2(1f, 0f);
                case Direction.Down: return new Vector2(0f, 1f);
                default: return new Vector2(-1f, 0f);
            }
        }

        private static void DrawArrow(BoxMesh mesh, Vector2 at, Vector2 forward, float level, Color color)
        {
            var side = new Vector2(-forward.y, forward.x);
            for (int i = -1; i <= 1; i += 2)
            {
                // Ucu önde birleşen iki çubuk
                Vector2 arm = forward * 0.77f - side * (0.64f * i);
                mesh.Box(at + side * (0.22f * i) + forward * 0.16f, arm, 0.1f, 0.38f, level, level + 0.05f, color);
            }
        }

        private Vector2 MapPoint(Cell cell)
        {
            GridPoint point = _village.Grid.ToMap(cell);
            return new Vector2((float)point.X, (float)point.Y);
        }

        private void SetActive(bool active)
        {
            foreach (GameObject shown in _objects)
                if (shown.activeSelf != active) shown.SetActive(active);
        }

        private Material NewMaterial(string path)
        {
            var shader = Resources.Load<Shader>(path);
            if (shader == null || !shader.isSupported) Debug.LogError("Köy gölgelendiricisi çalışmıyor: " + path);
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            _owned.Add(material);
            return material;
        }

        private void Add(string name, Transform parent, BoxMesh mesh, params Material[] materials)
        {
            var shown = new GameObject(name) { hideFlags = HideFlags.DontSave };
            shown.transform.SetParent(parent, false);
            shown.AddComponent<MeshFilter>().sharedMesh = mesh.Mesh;
            var renderer = shown.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials; // Aynı ağ iki malzemeyle: kutular ve yere düşen gölgeleri
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _objects.Add(shown);
            _owned.Add(mesh.Mesh);
        }
    }
}
