using System.Collections.Generic;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>
    /// Kasabayı kurar, dünya saatini ilerletir, tuşları ve fareyi simülasyona taşır. Kural içermez.
    /// İnşada klavye kullanılmaz.
    /// </summary>
    public sealed class TownDriver : MonoBehaviour
    {
        [SerializeField] private MouseInput mouse;
        [SerializeField] private Camera viewCamera;

        private readonly List<PlannedBelt> _planned = new List<PlannedBelt>();
        private Direction _rotation = Direction.Right;
        private Cell? _rotatedCell; // Tekerlek bu hücrede çevrildi; otomatik yön burada kullanılmaz
        private bool _holding;
        private Cell _lastDragCell;

        public TownGame Game { get; private set; }
        public TownSim Town => Game.Town;
        /// <summary>Menüden seçili araç; yoksa null.</summary>
        public TownTool? Selected { get; private set; }
        /// <summary>Karakterin çekilmesini bekleyen bantlar; her karede yenilenir.</summary>
        public IReadOnlyList<PlannedBelt> Planned => _planned;
        public bool IsHolding => _holding;
        /// <summary>Oyun durmuşken (Time.timeScale 0) dünya saati de durur, inşa edilmez.</summary>
        public bool AcceptsInput => Time.timeScale > 0f;

        public void SetReferences(MouseInput mouseInput, Camera camera)
        {
            mouse = mouseInput;
            viewCamera = camera;
        }

        // Awake: öteki bileşenler Start'larında hazır bulur.
        private void Awake() => Game = new TownGame(TownMap.CreateDefault(), new TownSettings());

        private void OnEnable()
        {
            mouse.Pressed += OnPressed;
            mouse.Dragged += OnDragged;
            mouse.Released += OnReleased;
            mouse.Interrupted += Interrupt;
            mouse.RightPressed += OnRightPressed;
            mouse.WheelTurned += OnWheelTurned;
        }

        private void OnDisable()
        {
            mouse.Pressed -= OnPressed;
            mouse.Dragged -= OnDragged;
            mouse.Released -= OnReleased;
            mouse.Interrupted -= Interrupt;
            mouse.RightPressed -= OnRightPressed;
            mouse.WheelTurned -= OnWheelTurned;
            Interrupt();
        }

        /// <summary>Aracı değiştirir. Karakterin çekilmesini bekleyen yol iptal olur.</summary>
        public void Select(TownTool? tool)
        {
            if (tool != Selected)
            {
                Town.Clear();
                _holding = false;
            }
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
            if (TownPanel.IsOverUi(screen)) return false;
            Ray ray = viewCamera.ScreenPointToRay(screen);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return false;
            Vector3 point = ray.GetPoint(distance);
            cell = new Cell(Mathf.RoundToInt(point.x), Mathf.RoundToInt(point.z));
            return Game.World.Contains(cell);
        }

        private const float DragPixels = 8f;
        private Vector2 _pressScreen;
        private bool _dragging;

        private void OnPressed(Vector2 screen)
        {
            if (Selected == null || !AcceptsInput || !Application.isFocused || !TryGetCell(screen, out Cell cell)) return;
            Town.Press(Selected.Value, cell, BeltDirectionAt(cell));
            _holding = true;
            _lastDragCell = cell;
            _pressScreen = screen;
            _dragging = false;
        }

        private void OnDragged(Vector2 screen)
        {
            if (!_holding || !AcceptsInput) return;
            // Kamera kayınca fare kıpırdamadan da hücre değişir; yalnız farenin kendisi oynarsa sürüklemedir.
            if (!_dragging && (screen - _pressScreen).magnitude < DragPixels * TownPanel.Scale) return;
            _dragging = true;
            if (!TryGetCell(screen, out Cell cell) || cell.Equals(_lastDragCell)) return;
            _lastDragCell = cell;
            Town.DragTo(cell);
        }

        private void OnReleased(Vector2 screen)
        {
            if (!_holding || !AcceptsInput) return; // Girdi kapandıysa Update keser
            OnDragged(screen);
            Town.Release();
            _holding = false;
        }

        private void OnRightPressed()
        {
            Select(null);
            Town.Clear(); // Araç zaten boşken de
            _holding = false;
        }

        /// <summary>İmlecin altında konmuş bant varsa, araç ne olursa olsun onu; yoksa bant önizlemesini çevirir.</summary>
        /// <param name="turns">İleri çevirmek saat yönünün tersidir.</param>
        private void OnWheelTurned(int turns)
        {
            if (_holding || !TryGetPointedCell(out Cell cell)) return;
            if (Town.IsBelt(cell))
            {
                if (AcceptsInput) Town.Rotate(cell, -turns);
                return;
            }
            if (Selected != TownTool.Belt) return;
            // Görünen yönden sürsün: otomatik yön gösteriliyorsa ilk çeviriş onu döndürür.
            _rotation = (Direction)((((int)BeltDirectionAt(cell) - turns) % 4 + 4) % 4);
            _rotatedCell = cell;
        }

        private void Interrupt()
        {
            if (!_holding) return;
            _holding = false;
            Town.Interrupt();
        }

        private void Update()
        {
            if (!AcceptsInput) Interrupt();
            Vector2 walk = WalkInput.Read();
            Game.Advance(Time.deltaTime, walk.x, walk.y);
            Town.GetPlanned(_planned);
        }
    }
}
