using System.Collections.Generic;
using RitimOyunu.Client;
using RitimOyunu.Game.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>
    /// Kasabanın görüntüsü: cevher, binalar, iskeleler, banttaki cevherler ve yerleştirme önizlemesi.
    /// Zemin, karakter ve kamera MoveTestWorld'ündür. Hücre (x, y) dünyada (x, 0, y) noktasındadır.
    /// </summary>
    [DefaultExecutionOrder(55)] // Simülasyon ve TownDriver o karede ilerledikten sonra
    public sealed class TownWorldView : MonoBehaviour
    {
        private const float PopSeconds = 0.18f;

        [SerializeField] private BeatConductor conductor;
        [SerializeField] private MoveTestDriver driver;
        [SerializeField] private TownDriver town;
        [Tooltip("Derlenmiş oyunda gölgelendirici bulunamazsa kullanılır. Menü tarafından atanır.")]
        [SerializeField] private Material fallbackMaterial;

        private sealed class BuildingView
        {
            public Transform Root;
            public GameObject Finished, Scaffold;
            public Transform Puff;
            public GameObject OpenEnd;
            public Direction Direction;
            public float PopStart;
            public bool Seen;
        }

        private sealed class GhostView
        {
            public GameObject Root, Slab, Arrow, Cross;
            public Renderer[] Renderers;
        }

        private readonly Dictionary<int, BuildingView> _views = new Dictionary<int, BuildingView>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<Transform> _items = new List<Transform>();
        private readonly List<GhostView> _ghosts = new List<GhostView>();
        private readonly List<Material> _materials = new List<Material>();
        private Material _oreMaterial, _itemMaterial, _beltMaterial, _railMaterial, _arrowMaterial, _mineMaterial,
            _darkMaterial, _smokeMaterial, _centreMaterial, _roofMaterial, _scaffoldMaterial, _validMaterial, _invalidMaterial;
        private int _itemsUsed, _ghostsUsed;

        public void SetReferences(BeatConductor beatConductor, MoveTestDriver moveDriver, TownDriver townDriver, Material material)
        {
            conductor = beatConductor;
            driver = moveDriver;
            town = townDriver;
            fallbackMaterial = material;
        }

        private void Start()
        {
            _oreMaterial = NewMaterial(0.58f, 0.36f, 0.20f);
            _itemMaterial = NewMaterial(0.82f, 0.50f, 0.24f);
            _beltMaterial = NewMaterial(0.17f, 0.18f, 0.19f);
            _railMaterial = NewMaterial(0.42f, 0.44f, 0.45f);
            _arrowMaterial = NewMaterial(0.90f, 0.88f, 0.72f);
            _mineMaterial = NewMaterial(0.44f, 0.30f, 0.25f);
            _darkMaterial = NewMaterial(0.13f, 0.13f, 0.14f);
            _smokeMaterial = NewMaterial(0.62f, 0.62f, 0.60f);
            _centreMaterial = NewMaterial(0.32f, 0.41f, 0.47f);
            _roofMaterial = NewMaterial(0.45f, 0.54f, 0.58f);
            _scaffoldMaterial = NewMaterial(0.80f, 0.68f, 0.30f);
            _validMaterial = NewMaterial(0.38f, 0.68f, 0.42f);
            _invalidMaterial = NewMaterial(0.74f, 0.25f, 0.21f);

            TownMap map = town.Town.Map;
            for (int x = 0; x < map.Grid.Width; x++)
            for (int y = 0; y < map.Grid.Height; y++)
            {
                if (!map.IsOre(new Cell(x, y))) continue;
                Part(PrimitiveType.Cube, transform, new Vector3(x, 0.01f, y), new Vector3(0.92f, 0.03f, 0.92f), _oreMaterial);
                Part(PrimitiveType.Cube, transform, new Vector3(x - 0.2f, 0.06f, y + 0.18f), new Vector3(0.26f, 0.12f, 0.22f), _itemMaterial);
                Part(PrimitiveType.Cube, transform, new Vector3(x + 0.2f, 0.05f, y - 0.16f), new Vector3(0.2f, 0.1f, 0.28f), _itemMaterial);
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in _materials) Destroy(material);
        }

        private void Update()
        {
            UpdateBuildings();
            UpdateItems();
            UpdateGhosts();
        }

        // ---- Binalar ----

        private void UpdateBuildings()
        {
            double visualTime = conductor.Latency.VisualTime(conductor.SongTime);
            float phase = (float)conductor.Clock.PhaseAt(visualTime);
            float pulse = Mathf.Exp(-6f * phase);

            foreach (BuildingView view in _views.Values) view.Seen = false;
            foreach (TownBuilding building in town.Town.Buildings)
            {
                if (!_views.TryGetValue(building.Id, out BuildingView view))
                    _views.Add(building.Id, view = CreateBuilding(building));
                view.Seen = true;
                if (building.IsDone && view.Scaffold != null)
                {
                    Destroy(view.Scaffold);
                    view.Scaffold = null;
                    view.Finished.SetActive(true);
                    view.PopStart = Time.time;
                }
                if (building.Kind == BuildingKind.Belt) UpdateBelt(view, building, pulse);

                float pop = 1f + 0.3f * Mathf.Clamp01(1f - (Time.time - view.PopStart) / PopSeconds);
                bool works = building.Kind == BuildingKind.Mine && building.IsDone;
                view.Root.localScale = new Vector3(pop, works ? pop * (1f + 0.1f * pulse) : pop, pop);
                if (!works) continue;
                view.Puff.localPosition = new Vector3(0.2f, 1.0f + 0.6f * phase, 0.2f); // Bacadan her vuruşta bir duman
                view.Puff.localScale = Vector3.one * (0.3f * (1f - phase));
            }

            _gone.Clear();
            foreach (KeyValuePair<int, BuildingView> pair in _views)
                if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                Destroy(_views[id].Root.gameObject);
                _views.Remove(id);
            }
        }

        private void UpdateBelt(BuildingView view, TownBuilding belt, float pulse)
        {
            Direction direction = town.ShownDirection(belt);
            if (direction != view.Direction)
            {
                view.Direction = direction;
                view.PopStart = Time.time;
            }
            view.Root.localRotation = Rotation(direction);
            bool open = !town.Town.HasOutlet(belt.Cell, direction);
            view.OpenEnd.SetActive(open);
            if (open) view.OpenEnd.transform.localScale = new Vector3(0.9f, 0.2f + 0.14f * pulse, 0.12f);
        }

        private BuildingView CreateBuilding(TownBuilding building)
        {
            float offset = building.Kind == BuildingKind.Centre ? (TownSettings.CentreSize - 1) * 0.5f : 0f;
            Transform root = Empty("Bina", transform);
            root.localPosition = new Vector3(building.Cell.X + offset, 0f, building.Cell.Y + offset);
            Transform finished = Empty("Hazir", root);
            var view = new BuildingView
            {
                Direction = building.Direction, Root = root, Finished = finished.gameObject,
                PopStart = building.Kind == BuildingKind.Centre ? float.NegativeInfinity : Time.time
            };

            switch (building.Kind)
            {
                case BuildingKind.Centre:
                    Part(PrimitiveType.Cube, finished, new Vector3(0f, 0.3f, 0f), new Vector3(2.9f, 0.6f, 2.9f), _centreMaterial);
                    Part(PrimitiveType.Cube, finished, new Vector3(0f, 0.75f, 0f), new Vector3(1.9f, 0.3f, 1.9f), _roofMaterial);
                    Part(PrimitiveType.Cylinder, finished, new Vector3(0f, 1.0f, 0f), new Vector3(0.9f, 0.15f, 0.9f), _darkMaterial);
                    break;
                case BuildingKind.Mine:
                    Part(PrimitiveType.Cube, finished, new Vector3(0f, 0.25f, 0f), new Vector3(0.92f, 0.5f, 0.92f), _mineMaterial);
                    Part(PrimitiveType.Cube, finished, new Vector3(-0.12f, 0.52f, -0.14f), new Vector3(0.44f, 0.06f, 0.4f), _darkMaterial);
                    Part(PrimitiveType.Cylinder, finished, new Vector3(0.2f, 0.7f, 0.2f), new Vector3(0.26f, 0.25f, 0.26f), _railMaterial);
                    view.Puff = Part(PrimitiveType.Sphere, finished, Vector3.zero, Vector3.zero, _smokeMaterial).transform;
                    break;
                default:
                    Part(PrimitiveType.Cube, finished, new Vector3(0f, 0.04f, 0f), new Vector3(0.76f, 0.08f, 1f), _beltMaterial);
                    Part(PrimitiveType.Cube, finished, new Vector3(-0.42f, 0.06f, 0f), new Vector3(0.08f, 0.12f, 1f), _railMaterial);
                    Part(PrimitiveType.Cube, finished, new Vector3(0.42f, 0.06f, 0f), new Vector3(0.08f, 0.12f, 1f), _railMaterial);
                    CreateArrow(finished, 0.3f, _arrowMaterial); // Cevherin üstünde kalır, dolu bantta da okunur
                    // Hattın açık ucu: kırmızı takoz
                    view.OpenEnd = Part(PrimitiveType.Cube, root, new Vector3(0f, 0.14f, 0.44f), Vector3.one, _invalidMaterial);
                    break;
            }

            if (building.IsDone) return view;
            finished.gameObject.SetActive(false);
            Transform scaffold = Empty("Iskele", root);
            view.Scaffold = scaffold.gameObject;
            float height = building.Kind == BuildingKind.Mine ? 0.7f : 0.3f;
            for (int i = 0; i < 4; i++)
                Part(PrimitiveType.Cube, scaffold, new Vector3(i % 2 == 0 ? -0.4f : 0.4f, height / 2f, i < 2 ? -0.4f : 0.4f),
                    new Vector3(0.1f, height, 0.1f), _scaffoldMaterial);
            for (int i = -1; i <= 1; i += 2)
                Part(PrimitiveType.Cube, scaffold, new Vector3(0f, height, 0f), new Vector3(0.09f, 0.05f, 1.15f), _scaffoldMaterial)
                    .transform.localRotation = Quaternion.Euler(0f, 45f * i, 0f);
            if (building.Kind == BuildingKind.Belt) CreateArrow(scaffold, 0.36f, _scaffoldMaterial);
            return view;
        }

        // ---- Banttaki cevher ----

        private void UpdateItems()
        {
            _itemsUsed = 0;
            double progress = town.Town.ProgressAt(driver.Now);
            foreach (TownBuilding belt in town.Town.Buildings)
                if (belt.Item != null) ShowItem(belt.Item, progress);
            if (progress < 1)
                foreach (TownItem item in town.Town.Arrived) ShowItem(item, progress); // Merkezin içine kadar
            for (int i = _itemsUsed; i < _items.Count; i++) _items[i].gameObject.SetActive(false);
        }

        private void ShowItem(TownItem item, double progress)
        {
            if (_itemsUsed == _items.Count)
                _items.Add(Part(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.3f, 0.16f, 0.3f), _itemMaterial).transform);
            Transform shown = _items[_itemsUsed++];
            shown.gameObject.SetActive(true);
            GridPoint point = item.PositionAt(progress);
            shown.localPosition = new Vector3((float)point.X, 0.17f, (float)point.Y);
        }

        // ---- Önizleme ----

        private void UpdateGhosts()
        {
            _ghostsUsed = 0;
            int gold = town.Town.Gold;
            foreach (PlannedBuilding planned in town.Planned)
            {
                gold -= town.Town.CostOf(planned.Kind);
                ShowGhost(planned.Cell, gold >= 0, planned.Kind == BuildingKind.Belt ? planned.Direction : (Direction?)null, false);
            }

            if (town.Selected.HasValue && !town.IsHolding && town.TryGetPointedCell(out Cell cell))
            {
                TownTool tool = town.Selected.Value;
                if (tool == TownTool.Belt && town.Town.IsBelt(cell))
                {
                    // Tık burada bandı çevirir; önizleme oku örtmesin
                }
                else if (tool == TownTool.Demolish) ShowGhost(cell, town.Town.CanDemolish(cell), null, true);
                else
                {
                    BuildingKind kind = tool == TownTool.Mine ? BuildingKind.Mine : BuildingKind.Belt;
                    bool valid = town.Town.CanPlace(kind, cell) == PlaceResult.Ok;
                    ShowGhost(cell, valid, kind == BuildingKind.Belt ? town.BeltDirectionAt(cell) : (Direction?)null, false);
                }
            }
            for (int i = _ghostsUsed; i < _ghosts.Count; i++) _ghosts[i].Root.SetActive(false);
        }

        private void ShowGhost(Cell cell, bool valid, Direction? arrow, bool cross)
        {
            if (_ghostsUsed == _ghosts.Count) _ghosts.Add(CreateGhost());
            GhostView ghost = _ghosts[_ghostsUsed++];
            ghost.Root.SetActive(true);
            ghost.Slab.SetActive(!cross);
            ghost.Arrow.SetActive(arrow.HasValue);
            ghost.Cross.SetActive(cross);
            // Dolu hücrede de görünsün diye binaların üstünde durur
            float height = town.Town.BuildingAt(cell) == null ? 0.02f : 1.15f;
            ghost.Root.transform.localPosition = new Vector3(cell.X, height, cell.Y);
            ghost.Root.transform.localRotation = Rotation(arrow ?? Direction.Up);
            Material material = valid ? _validMaterial : _invalidMaterial;
            if (material == null) return;
            foreach (Renderer part in ghost.Renderers) part.sharedMaterial = material;
        }

        private GhostView CreateGhost()
        {
            Transform root = Empty("Onizleme", transform);
            GameObject slab = Part(PrimitiveType.Cube, root, new Vector3(0f, 0.06f, 0f), new Vector3(0.84f, 0.12f, 0.84f), _validMaterial);
            GameObject arrow = CreateArrow(root, 0.2f, _darkMaterial);
            Transform cross = Empty("Carpi", root);
            for (int i = -1; i <= 1; i += 2)
                Part(PrimitiveType.Cube, cross, new Vector3(0f, 0.08f, 0f), new Vector3(0.16f, 0.1f, 0.95f), _validMaterial)
                    .transform.localRotation = Quaternion.Euler(0f, 45f * i, 0f);
            var renderers = new List<Renderer> { slab.GetComponent<Renderer>() };
            renderers.AddRange(cross.GetComponentsInChildren<Renderer>());
            return new GhostView
            {
                Root = root.gameObject, Slab = slab, Arrow = arrow, Cross = cross.gameObject, Renderers = renderers.ToArray()
            };
        }

        // ---- Parçalar ----

        private static Quaternion Rotation(Direction direction) => Quaternion.Euler(0f, 90f * (int)direction, 0f);

        /// <summary>Ucu +Z'ye bakan ok.</summary>
        private static GameObject CreateArrow(Transform parent, float height, Material material)
        {
            Transform arrow = Empty("Ok", parent);
            for (int i = -1; i <= 1; i += 2)
                Part(PrimitiveType.Cube, arrow, new Vector3(0.11f * i, height, 0.08f), new Vector3(0.1f, 0.03f, 0.4f), material)
                    .transform.localRotation = Quaternion.Euler(0f, -40f * i, 0f);
            return arrow.gameObject;
        }

        private static Transform Empty(string name, Transform parent)
        {
            Transform made = new GameObject(name).transform;
            made.SetParent(parent, false);
            return made;
        }

        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>()); // Fizik kullanılmıyor
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        private Material NewMaterial(float red, float green, float blue)
        {
            Material material = MoveTestWorld.CreateMaterial(new Color(red, green, blue), fallbackMaterial);
            if (material != null) _materials.Add(material);
            return material;
        }
    }
}
