using System;
using System.Collections.Generic;
using RitimOyunu.Client;
using RitimOyunu.Game.Client;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>
    /// Haritayı hareket sürücüsüne verir, fareyi kasaba simülasyonuna taşır. Kural içermez. İnşada klavye kullanılmaz.
    /// </summary>
    [DefaultExecutionOrder(10)] // MoveTestDriver'dan (0) sonra: dünya hazır, simülasyon o karede ilerlemiş olur
    public sealed class TownDriver : MapSource
    {
        [SerializeField] private BeatConductor conductor;
        [SerializeField] private MoveTestDriver driver;
        [SerializeField] private MouseInput mouse;
        [SerializeField] private Camera viewCamera;

        private readonly List<PlannedBuilding> _planned = new List<PlannedBuilding>();
        private readonly Dictionary<int, Direction> _turned = new Dictionary<int, Direction>();
        private TownMap _map;
        private Direction _rotation = Direction.Right;
        private Cell? _rotatedCell; // Tekerlek bu hücrede çevrildi; otomatik yön burada kullanılmaz
        private bool _holding;
        private Cell _lastDragCell;

        public TownSim Town { get; private set; }
        /// <summary>Menüden seçili araç; yoksa null.</summary>
        public TownTool? Selected { get; private set; }
        /// <summary>İstenmiş ama henüz konmamış binalar; her karede yenilenir.</summary>
        public IReadOnlyList<PlannedBuilding> Planned => _planned;
        public bool IsHolding => _holding;

        /// <summary>Bandın gösterilecek yönü: çevirme istendiyse kararı beklemeden yeni yön.</summary>
        public Direction ShownDirection(TownBuilding belt) =>
            _turned.TryGetValue(belt.Id, out Direction direction) ? direction : belt.Direction;

        /// <summary>Sol tık simülasyona verildi: araç, hücre, yargı zamanı. Kararı beklemeyen tepki (ses) içindir.</summary>
        public event Action<TownTool, Cell, double> Clicked;

        public void SetReferences(BeatConductor beatConductor, MoveTestDriver moveDriver, MouseInput mouseInput, Camera camera)
        {
            conductor = beatConductor;
            driver = moveDriver;
            mouse = mouseInput;
            viewCamera = camera;
        }

        public override GridMap CreateMap(out Cell start)
        {
            _map = TownMap.CreateDefault();
            start = _map.Start;
            return _map.Grid;
        }

        private void Start() =>
            Town = new TownSim(conductor.Clock, driver.World, driver.Pipeline, _map, new TownSettings());

        private void OnEnable()
        {
            mouse.Pressed += OnPressed;
            mouse.Dragged += OnDragged;
            mouse.Released += OnReleased;
            mouse.RightPressed += OnRightPressed;
            mouse.WheelTurned += OnWheelTurned;
        }

        private void OnDisable()
        {
            mouse.Pressed -= OnPressed;
            mouse.Dragged -= OnDragged;
            mouse.Released -= OnReleased;
            mouse.RightPressed -= OnRightPressed;
            mouse.WheelTurned -= OnWheelTurned;
        }

        public void Select(TownTool? tool)
        {
            Selected = tool;
            _rotatedCell = null;
        }

        /// <summary>İmlecin gösterdiği harita hücresi. Arayüzün üstündeyken ya da harita dışındayken false.</summary>
        public bool TryGetPointedCell(out Cell cell) => TryGetCell(mouse.Position, out cell);

        /// <summary>Şu an tıklansa bant hangi yöne konur?</summary>
        public Direction BeltDirectionAt(Cell cell) => _rotatedCell.HasValue && _rotatedCell.Value.Equals(cell)
            ? _rotation : Town.SuggestDirection(cell, _rotation);

        private bool TryGetCell(Vector2 screen, out Cell cell)
        {
            cell = default;
            if (Town == null || TownPanel.IsOverUi(screen)) return false;
            Ray ray = viewCamera.ScreenPointToRay(screen);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return false;
            Vector3 point = ray.GetPoint(distance);
            cell = new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));
            return driver.World.Contains(cell);
        }

        private const float DragPixels = 8f;
        private Vector2 _pressScreen;
        private bool _dragging;

        private void OnPressed(Vector2 screen, double realTime)
        {
            if (Selected == null || !driver.AcceptsInput || !Application.isFocused || !TryGetCell(screen, out Cell cell)) return;
            double time = driver.JudgeTimeAt(realTime);
            Town.Press(Selected.Value, cell, BeltDirectionAt(cell), time);
            _holding = true;
            _lastDragCell = cell;
            _pressScreen = screen;
            _dragging = false;
            Clicked?.Invoke(Selected.Value, cell, time);
        }

        private void OnDragged(Vector2 screen, double realTime)
        {
            // Kamera kayınca fare kıpırdamadan da hücre değişir; yalnız farenin kendisi oynarsa sürüklemedir.
            if (!_dragging && (screen - _pressScreen).magnitude < DragPixels * MoveTestPanel.Scale) return;
            _dragging = true;
            if (!_holding || !driver.AcceptsInput || !TryGetCell(screen, out Cell cell) || cell.Equals(_lastDragCell)) return;
            _lastDragCell = cell;
            Town.DragTo(cell, driver.JudgeTimeAt(realTime));
        }

        private void OnReleased(Vector2 screen, double realTime)
        {
            if (!_holding || !driver.AcceptsInput) return; // Girdi kapandıysa Update keser
            OnDragged(screen, realTime);
            Town.Release(driver.JudgeTimeAt(realTime));
            _holding = false;
        }

        private void OnRightPressed(double realTime)
        {
            Select(null);
            if (Town == null) return;
            Town.Clear(driver.JudgeTimeAt(realTime));
            _holding = false;
        }

        /// <summary>İmlecin altında konmuş bant varsa, araç ne olursa olsun onu; yoksa bant önizlemesini çevirir.</summary>
        private void OnWheelTurned(int turn, double realTime)
        {
            if (_holding || !TryGetPointedCell(out Cell cell)) return;
            if (Town.IsBelt(cell))
            {
                if (driver.AcceptsInput) Town.Rotate(cell, turn > 0 ? -1 : 1, driver.JudgeTimeAt(realTime));
                return;
            }
            if (Selected != TownTool.Belt) return;
            // Görünen yönden sürsün: otomatik yön gösteriliyorsa ilk çeviriş onu döndürür.
            _rotation = (Direction)(((int)BeltDirectionAt(cell) + (turn > 0 ? 3 : 1)) % 4);
            _rotatedCell = cell;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Interrupt();
        }

        private void Interrupt()
        {
            if (!_holding) return;
            _holding = false;
            Town.Interrupt(driver.Now);
        }

        private void Update()
        {
            if (!driver.AcceptsInput) Interrupt();
            Town.GetPlanned(_planned, _turned);
        }
    }
}
