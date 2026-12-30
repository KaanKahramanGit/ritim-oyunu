using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>
    /// Fare. DirectionInput ile aynı yaklaşım: zaman, Time.realtimeSinceStartupAsDouble eksenindedir;
    /// Input System varsa düğme olayının kendi zaman damgası, yoksa karenin zamanı kullanılır.
    /// Konumlar ekran pikselidir, sol alt köşe (0, 0).
    /// </summary>
    [DefaultExecutionOrder(-50)] // BeatConductor'dan (-100) sonra, MoveTestDriver'dan (0) önce
    public sealed class MouseInput : MonoBehaviour
    {
        private const float WheelPause = 0.1f; // Dokunmatik yüzeyin sürekli kaydırması her karede döndürmesin

        /// <summary>Sol düğme: konum, gerçek zaman.</summary>
        public event Action<Vector2, double> Pressed;
        public event Action<Vector2, double> Released;
        /// <summary>Sol düğme basılıyken her karede bir.</summary>
        public event Action<Vector2, double> Dragged;
        public event Action<double> RightPressed;
        /// <summary>+1 ya da -1, gerçek zaman.</summary>
        public event Action<int, double> WheelTurned;

        public Vector2 Position { get; private set; }

        private bool _held;
        private float _wheelReadyAt;

        private void Press(Vector2 position, double time)
        {
            _held = true;
            Pressed?.Invoke(position, time);
        }

        private void Release(Vector2 position, double time)
        {
            if (!_held) return;
            _held = false;
            Released?.Invoke(position, time);
        }

        private void OnFrame(Vector2 position, float wheel, double time)
        {
            Position = position;
            if (_held) Dragged?.Invoke(position, time);
            if (wheel == 0f || Time.unscaledTime < _wheelReadyAt) return;
            _wheelReadyAt = Time.unscaledTime + WheelPause;
            WheelTurned?.Invoke(wheel > 0f ? 1 : -1, time);
        }

#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
        private InputAction _left, _right;
        private double _readAt;

        private void OnEnable()
        {
            _readAt = Time.realtimeSinceStartupAsDouble;
            InputSystem.onBeforeUpdate += OnBeforeInputUpdate;
            _left = new InputAction("SolTik", InputActionType.Button, "<Mouse>/leftButton");
            _left.performed += context => Press(ReadPosition(), context.time);
            _left.canceled += context => Release(ReadPosition(), context.time);
            _left.Enable();
            _right = new InputAction("SagTik", InputActionType.Button, "<Mouse>/rightButton");
            _right.performed += context => RightPressed?.Invoke(context.time);
            _right.Enable();
        }

        private void OnDisable()
        {
            InputSystem.onBeforeUpdate -= OnBeforeInputUpdate;
            _left.Dispose();
            _right.Dispose();
            _held = false;
        }

        private void OnBeforeInputUpdate() => _readAt = Time.realtimeSinceStartupAsDouble;

        private Vector2 ReadPosition() => Mouse.current != null ? Mouse.current.position.ReadValue() : Position;

        private void Update() =>
            OnFrame(ReadPosition(), Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f, _readAt);
#elif ENABLE_LEGACY_INPUT_MANAGER
        private void OnDisable() => _held = false;

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            Vector2 position = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Press(position, now);
            if (Input.GetMouseButtonDown(1)) RightPressed?.Invoke(now);
            OnFrame(position, Input.mouseScrollDelta.y, now);
            if (_held && !Input.GetMouseButton(0)) Release(position, now);
        }
#else
        private void Start() => Debug.LogError("Fare okunamıyor: Input System paketi kurulu değil.");
#endif
    }
}
