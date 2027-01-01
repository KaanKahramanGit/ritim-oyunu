using System;
using System.Collections.Generic;
using RitimOyunu.Game.Koy.Sim;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Koy.Client
{
    /// <summary>
    /// Köyün görüntüsü. Binalar, maden ve cevher hep kameraya dönük çizimlerdir: harita döndürülünce de ön yüzleri görünür.
    /// Bant ve cevher yatağı yere yatıktır, haritayla döner. Boylar ve dosya adları ArtTable'dadır. Işık, gün döngüsü,
    /// gölge ve savaş sisi haritanınkidir.
    /// </summary>
    public sealed class VillageView : IDisposable
    {
        private const float SmokeSeconds = 2.6f;
        private const int SmokeCount = 3;
        private const int GridReach = 8; // Izgara odağın çevresinde bu kadar hücre çizilir
        private const float BuildingAlphaWhileBuilding = 0.45f; // Araç seçiliyken arkasındaki hücreler de görünsün

        internal static readonly Color Ore = new Color(0.95f, 0.74f, 0.22f), Bad = new Color(0.78f, 0.24f, 0.18f),
            Good = new Color(0.42f, 0.72f, 0.42f);
        internal static readonly Vector2 North = new Vector2(0f, -1f);

        private static readonly Color Arrow = new Color(0.90f, 0.86f, 0.68f), Dark = new Color(0.15f, 0.14f, 0.14f),
            Line = new Color(0.90f, 0.84f, 0.66f);

        private readonly Village _village;
        private readonly ArtTextures _art = new ArtTextures();
        private readonly List<MeshObject> _objects = new List<MeshObject>();
        private readonly List<PlannedBelt> _planned = new List<PlannedBelt>();

        // Yere yatanlar
        private readonly FlatMesh _beds, _straight, _corners, _ends, _signs, _marks;
        // Kameraya dönenler
        private readonly SpriteMesh _main = new SpriteMesh(), _mines = new SpriteMesh(), _items = new SpriteMesh(), _logs = new SpriteMesh(), _rocks = new SpriteMesh(), _smoke = new SpriteMesh();
        private readonly Dictionary<BuildingKind, (SpriteMesh mesh, MeshObject shown)> _kinds = new Dictionary<BuildingKind, (SpriteMesh, MeshObject)>();
        private readonly MeshObject _mainObject, _marksObject;
        private int _character;
        private Texture2D _ownTexture; // Karakterin kendi ana binası; yoksa ArtTable'daki dosya ya da yer tutucu çizilir
        private Rect _ownArea;
        private float _ownWidth, _ownAspect;
        private long _drawnState;
        private bool _hasDrawn;

        /// <param name="height">Haritanın (x, y) noktasındaki yükseklik.</param>
        public VillageView(Village village, Transform parent, Func<float, float, float> height)
        {
            _village = village;
            _beds = new FlatMesh(height);
            _straight = new FlatMesh(height);
            _corners = new FlatMesh(height);
            _ends = new FlatMesh(height);
            _signs = new FlatMesh(height);
            _marks = new FlatMesh(height);

            // Zemin 2000, gölge 2005, ağaç ve binalar 2020, karakter 2025. Oklar cevherin üstünde, karakterin altındadır.
            AddFlat("Koy cevher yatagi", _beds, ArtTable.OreBed, 2001, 0.2f);
            AddFlat("Koy bant duz", _straight, ArtTable.BeltStraight, 2002, 0.3f);
            AddFlat("Koy bant kose", _corners, ArtTable.BeltCorner, 2002, 0.3f);
            AddFlat("Koy bant uc", _ends, ArtTable.BeltEnd, 2002, 0.3f);
            AddFlat("Koy bant isaretleri", _signs, null, 2023, 1f);
            _mainObject = AddStanding("Koy ana bina", _main);
            AddStanding("Koy madenler", _mines).With(_art.Get(ArtTable.Mine.File));
            AddStanding("Koy cevher", _items).With(_art.Get(ArtTable.Ore.File));
            AddStanding("Koy odun", _logs).With(_art.Get(ArtTable.Log.File));
            AddStanding("Koy tas", _rocks).With(_art.Get(ArtTable.Rock.File));
            foreach (BuildingSpec spec in village.Town.Settings.Buildings.Buildings)
            {
                var mesh = new SpriteMesh();
                MeshObject shown = AddStanding("Koy " + ArtTable.Building(spec.Kind).File, mesh);
                _kinds.Add(spec.Kind, (mesh, shown));
            }
            AddStanding("Koy duman", _smoke).With(_art.Get(ArtTable.Smoke.File));

            _marksObject = new MeshObject("Koy isaretler", parent, _marks.Mesh, "Koy/KoyIsaret");
            _marksObject.SetActive(false);

            void AddFlat(string name, FlatMesh mesh, string file, int queue, float towardCamera)
            {
                MeshObject added = new MeshObject(name, parent, mesh.Mesh, "Koy/KoyYer").With(queue, towardCamera);
                if (file != null) added.With(_art.Get(file));
                _objects.Add(added);
            }

            MeshObject AddStanding(string name, SpriteMesh mesh)
            {
                var added = new MeshObject(name, parent, mesh.Mesh, "Koy/KoyCizim", "Harita/HaritaGolge");
                _objects.Add(added);
                return added;
            }
        }

        /// <summary>Ana bina olarak karakterin kendi çizimini gösterir. İnşaat sürerken aynı bina soluk görünür, bitince tamamlanır.</summary>
        /// <param name="area">Çizimin dokudaki yeri, 0-1.</param>
        /// <param name="width">Çizimin eninin haritadaki karşılığı.</param>
        /// <param name="aspect">Çizimin boyu / eni.</param>
        public void SetMain(Texture2D texture, Rect area, float width, float aspect)
        {
            _ownTexture = texture;
            _ownArea = area;
            _ownWidth = width;
            _ownAspect = aspect;
            _mainObject.SetFloat("_Bina", 1f);
            _hasDrawn = false;
        }

        /// <summary>Binalar bu karakterin görünüşünü alır.</summary>
        public void SetCharacter(int character)
        {
            _character = character;
            _hasDrawn = false;
        }

        /// <summary>Kendi çizimi olan bina, inşaat ilerledikçe belirginleşir.</summary>
        private float MainAlpha => _ownTexture == null || _village.Main.IsDone ? 1f : 0.3f + 0.4f * (float)_village.Main.Progress;

        public void Dispose()
        {
            foreach (MeshObject shown in _objects) shown.Dispose();
            _marksObject.Dispose();
            _art.Dispose();
        }

        public void Hide()
        {
            foreach (MeshObject shown in _objects) shown.SetActive(false);
            _marksObject.SetActive(false);
        }

        /// <summary>Oyuncunun kendi köyü: binaları uzaktan da son hâliyle, solgun görünür; hareketliler yalnız görüş alanında.</summary>
        /// <param name="isSeen">Haritadaki nokta şu an görüş alanında mı?</param>
        /// <param name="time">Duman için, saniye.</param>
        public void Draw(Func<float, float, bool> isSeen, double blend, float time)
        {
            foreach (MeshObject shown in _objects) shown.SetActive(true);
            DrawBuildings();

            _items.Clear();
            _logs.Clear();
            _rocks.Clear();
            _smoke.Clear();
            double progress = _village.Town.BeltProgress(blend);
            foreach (TownBuilding building in _village.Town.Buildings)
            {
                if (building.Item != null) DrawItem(building.Item, progress, isSeen);
                if (building.Kind != BuildingKind.Mine || building.Ore != null) continue;
                Vector2 at = MapPoint(building.Cell);
                if (isSeen(at.x, at.y)) DrawSmoke(at, building.Cell, time);
            }
            foreach (TownItem item in _village.Town.Arrived) DrawItem(item, progress, isSeen);
            _items.Write();
            _logs.Write();
            _rocks.Write();
            _smoke.Write();
        }

        // ---- Binalar ----

        /// <summary>Durağan ağlar yalnız bir şey değişince yeniden kurulur; harita dönünce değil.</summary>
        private void DrawBuildings()
        {
            TownSim town = _village.Town;
            long state = _village.Main.IsDone ? _village.Main.Level + 1 : 0;
            foreach (TownBuilding b in town.Buildings)
                state = unchecked((state * 31 + (int)b.Kind) * 1000003 + b.Id * 32 + (int)b.Direction * 8 +
                    (b.Kind == BuildingKind.Belt ? (int)BeltShapes.Of(town, b) * 2 + (town.HasOutlet(b.Cell, b.Direction) ? 0 : 1) : 0));
            if (_hasDrawn && state == _drawnState) return;
            _hasDrawn = true;
            _drawnState = state;

            _beds.Clear();
            _straight.Clear();
            _corners.Clear();
            _ends.Clear();
            _signs.Clear();
            _main.Clear();
            _mines.Clear();
            foreach ((SpriteMesh mesh, MeshObject _) in _kinds.Values) mesh.Clear();

            TownMap map = town.Map;
            for (int y = 0; _village.Main.IsDone && y < map.Grid.Height; y++) // Cevher köyle birlikte ortaya çıkar
            for (int x = 0; x < map.Grid.Width; x++)
                if (map.IsOre(new Cell(x, y))) _beds.Add(MapPoint(new Cell(x, y)), North, 1f, 1f, 0.02f, Color.white);

            var centre = new Vector2((float)_village.Grid.CentreX, (float)_village.Grid.CentreY);
            if (_ownTexture != null)
            {
                _mainObject.With(_ownTexture);
                _main.Add(centre, ArtTable.CharacterBuilding(_ownWidth), _ownAspect, area: _ownArea);
            }
            else
            {
                StandingArt main = _village.Main.IsDone ? ArtTable.MainBuilding(_village.Main.Level) : ArtTable.Construction;
                _mainObject.With(_art.Get(main.File));
                _main.Add(centre, main, _art.Aspect(main.File));
            }
            foreach (TownBuilding building in town.Buildings)
                if (_kinds.TryGetValue(building.Kind, out (SpriteMesh mesh, MeshObject shown) kind)) DrawKind(building, kind.mesh, kind.shown);
                else if (building.Ore != null) continue; // Çıplak yatağı harita çizer
                else if (building.Kind == BuildingKind.Mine) _mines.Add(MapPoint(building.Cell), ArtTable.Mine, _art.Aspect(ArtTable.Mine.File));
                else if (building.Kind == BuildingKind.Belt) DrawBelt(building);

            _beds.Write();
            _straight.Write();
            _corners.Write();
            _ends.Write();
            _signs.Write();
            _main.Write();
            _mines.Write();
            foreach ((SpriteMesh mesh, MeshObject _) in _kinds.Values) mesh.Write();
        }

        private void DrawKind(TownBuilding building, SpriteMesh mesh, MeshObject shown)
        {
            StandingArt art = ArtTable.Building(building.Kind);
            Texture2D texture = _art.GetBuilding(art.File, _character);
            shown.With(texture);
            mesh.Add(Middle(building), art, (float)texture.height / texture.width);
        }

        private Vector2 Middle(TownBuilding building)
        {
            GridPoint point = _village.MiddleOf(building);
            return new Vector2((float)point.X, (float)point.Y);
        }

        private void DrawBelt(TownBuilding belt)
        {
            Vector2 at = MapPoint(belt.Cell), forward = Forward(belt.Direction);
            BeltShape shape = BeltShapes.Of(_village.Town, belt);
            FlatMesh mesh = shape == BeltShape.Straight ? _straight : shape == BeltShape.End ? _ends : _corners;
            mesh.Add(at, forward, 1f, 1f, 0.03f, Color.white, shape == BeltShape.CornerFromRight);
            DrawArrow(_signs, at, forward, 0.05f, Arrow);
            if (!_village.Town.HasOutlet(belt.Cell, belt.Direction)) _signs.Add(at + forward * 0.86f, forward, 0.9f, 0.12f, 0.05f, Bad);
        }

        // ---- Hareketliler ----

        private void DrawItem(TownItem item, double progress, Func<float, float, bool> isSeen)
        {
            GridPoint point = _village.Grid.ToMap(item.PositionAt(progress));
            var at = new Vector2((float)point.X, (float)point.Y);
            if (!isSeen(at.x, at.y)) return;
            StandingArt art = item.Resource == Resource.Wood ? ArtTable.Log : item.Resource == Resource.Stone ? ArtTable.Rock : ArtTable.Ore;
            (item.Resource == Resource.Wood ? _logs : item.Resource == Resource.Stone ? _rocks : _items).Add(at, art, _art.Aspect(art.File), 0.05f);
        }

        /// <summary>Madenin üstünden sürekli yükselir; her maden biraz farklı anda başlar.</summary>
        private void DrawSmoke(Vector2 at, Cell cell, float time)
        {
            float start = (cell.X * 0.37f + cell.Y * 0.61f) % 1f;
            for (int i = 0; i < SmokeCount; i++)
            {
                float rise = (time / SmokeSeconds + start + (float)i / SmokeCount) % 1f;
                _smoke.Add(at, ArtTable.Smoke, _art.Aspect(ArtTable.Smoke.File), 3.6f + 2.2f * rise, Mathf.Sin(Mathf.PI * rise));
            }
        }

        // ---- Izgara ve önizleme ----

        /// <summary>Araç seçili değilken: ızgara ve önizleme yok.</summary>
        public void HideMarks()
        {
            _marksObject.SetActive(false);
            _mainObject.SetFloat("_Gorun", MainAlpha);
            foreach ((SpriteMesh _, MeshObject shown) in _kinds.Values) shown.SetFloat("_Gorun", 1f);
        }

        /// <param name="pointed">İmlecin hücresi; yoksa null.</param>
        /// <param name="focus">Izgaranın ortası: imleç, yoksa karakter.</param>
        /// <param name="direction">Bant aracında konacak yön.</param>
        public void DrawMarks(TownTool tool, Cell? pointed, Cell focus, Direction direction, bool blocked = false)
        {
            TownSim town = _village.Town;
            _marksObject.SetActive(true);
            _mainObject.SetFloat("_Gorun", BuildingAlphaWhileBuilding);
            foreach ((SpriteMesh _, MeshObject shown) in _kinds.Values) shown.SetFloat("_Gorun", tool == TownTool.Build || tool == TownTool.Belt ? 0.65f : 1f);
            _marks.Clear();
            for (int y = focus.Y - GridReach; y <= focus.Y + GridReach; y++)
            for (int x = focus.X - GridReach; x <= focus.X + GridReach; x++)
            {
                var cell = new Cell(x, y);
                if (!_village.World.IsObstacle(cell) && town.BuildingAt(cell) == null) DrawFrame(cell, 0.05f, 0.03f, Fade(Line, 0.35f));
            }

            foreach (TownBuilding mine in town.Buildings)
                if (mine.Ore != null) DrawSquare(mine, mine.Ore.Left == 0 ? Bad : tool == TownTool.Build && mine.IsBareDeposit && Fits(town.Chosen, mine.Ore.Resource) ? Good : Ore);

            town.GetPlanned(_planned);
            foreach (PlannedBelt planned in _planned) DrawGhost(planned.Cell, true, planned.Direction);
            if (pointed.HasValue)
            {
                Cell cell = pointed.Value;
                TownBuilding under = town.BuildingAt(cell);
                if (tool == TownTool.Build) DrawPlan(town, cell, blocked);
                else if (tool == TownTool.Upgrade)
                {
                    if (under != null && town.UpgradeCost(under) is int cost && (cost >= 0 || under.Blows < under.MaxBlows)) DrawSquare(under, under.Blows < under.MaxBlows || town.Gold >= cost ? Good : Bad);
                    else DrawFrame(cell, 0.5f, 0.08f, Bad);
                }
                else if (tool == TownTool.Demolish && under != null && town.CanDemolish(cell)) DrawSquare(under, Good);
                else if (tool == TownTool.Demolish) DrawFrame(cell, 1.3f, 0.12f, town.CanDemolish(cell) || town.IsWaiting(cell) ? Good : Bad);
                else if (tool == TownTool.Belt && town.IsBelt(cell)) DrawFrame(cell, 0.5f, 0.08f, Line); // Tık burada çevirir
                else
                {
                    BuildingKind kind = tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt;
                    DrawGhost(cell, !blocked && town.CanPlace(kind, cell) == PlaceResult.Ok, kind == BuildingKind.Belt ? direction : (Direction?)null);
                }
            }
            _marks.Write();
        }

        private void DrawGhost(Cell cell, bool valid, Direction? arrow)
        {
            Vector2 at = MapPoint(cell);
            float level = _village.Town.BuildingAt(cell) == null ? 0.1f : 1.3f;
            _marks.Add(at, North, 0.88f, 0.88f, level, Fade(valid ? Good : Bad, 0.6f));
            if (arrow.HasValue) DrawArrow(_marks, at, Forward(arrow.Value), level + 0.1f, Dark);
        }

        private static bool Fits(BuildingKind kind, Resource resource) =>
            kind == BuildingKind.LumberCamp && resource == Resource.Wood || kind == BuildingKind.Quarry && resource != Resource.Wood;

        /// <summary>Kurulacak binanın yeri; kulenin menzili de görünür.</summary>
        private void DrawPlan(TownSim town, Cell cell, bool blocked)
        {
            BuildingSpec spec = town.Settings.Buildings.Find(town.Chosen);
            bool valid = !blocked && town.CanPlace(town.Chosen, cell) == PlaceResult.Ok;
            TownBuilding under = town.BuildingAt(cell);
            bool onDeposit = spec.Kind == BuildingKind.LumberCamp || spec.Kind == BuildingKind.Quarry;
            if (onDeposit && valid) { DrawSquare(under, Good); return; }
            int size = onDeposit ? 1 : spec.Size;
            Cell corner = TownSim.CornerAt(cell, size);
            for (int i = 0; i < size * size; i++) DrawGhost(new Cell(corner.X + i % size, corner.Y + i / size), valid, null);
            TowerSpec tower = town.Settings.Buildings.FindTower(spec.Kind);
            if (tower == null) return;
            GridPoint middle = _village.Grid.ToMap(new GridPoint(corner.X + (size - 1) / 2.0, corner.Y + (size - 1) / 2.0));
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI / 32f;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                _marks.Add(new Vector2((float)middle.X, (float)middle.Y) + outward * (float)tower.Range, outward, Mathf.PI * (float)tower.Range / 64f, 0.1f, 0.14f, Fade(Line, 0.8f));
            }
        }

        /// <summary>Binanın ya da yatağın çevresi. Conveyor yatağın çevresinden başlar.</summary>
        private void DrawSquare(TownBuilding building, Color color)
        {
            Vector2 at = Middle(building);
            const float half = 0.12f;
            float edge = building.Size - half;
            for (int d = 0; d < 4; d++)
            {
                Vector2 forward = Forward((Direction)d);
                _marks.Add(at + forward * edge, forward, building.Size, half, 0.12f, Fade(color, 0.9f));
            }
        }

        private void DrawFrame(Cell cell, float above, float half, Color color)
        {
            Vector2 at = MapPoint(cell);
            for (int d = 0; d < 4; d++)
            {
                Vector2 forward = Forward((Direction)d);
                _marks.Add(at + forward * (0.97f - half), forward, 0.97f, half, above, color);
            }
        }

        // ---- Parçalar ----

        internal static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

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

        private static void DrawArrow(FlatMesh mesh, Vector2 at, Vector2 forward, float level, Color color)
        {
            var side = new Vector2(-forward.y, forward.x);
            for (int i = -1; i <= 1; i += 2)
            {
                // Ucu önde birleşen iki çubuk
                Vector2 arm = forward * 0.77f - side * (0.64f * i);
                mesh.Add(at + side * (0.22f * i) + forward * 0.16f, arm, 0.1f, 0.38f, level, color);
            }
        }

        private Vector2 MapPoint(Cell cell)
        {
            GridPoint point = _village.Grid.ToMap(cell);
            return new Vector2((float)point.X, (float)point.Y);
        }
    }
}
