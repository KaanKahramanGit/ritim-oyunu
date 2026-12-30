using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>Fare. Input System varsa o, yoksa eski giriş okunur. Konumlar ekran pikselidir, sol alt köşe (0, 0).</summary>
    [DefaultExecutionOrder(-50)] // TownDriver'dan (0) önce: tıklar o karede işlenir
    public sealed class MouseInput : MonoBehaviour
    {
        private const float WheelPause = 0.1f; // Dokunmatik yüzeyin sürekli kaydırması her karede döndürmesin

        /// <summary>Sol düğme.</summary>
        public event Action<Vector2> Pressed;
        public event Action<Vector2> Released;
        /// <summary>Sol düğme basılıyken her karede bir.</summary>
        public event Action<Vector2> Dragged;
        public event Action RightPressed;
        /// <summary>+1 ya da -1.</summary>
        public event Action<int> WheelTurned;

        public Vector2 Position { get; private set; }

        private bool _held;
        private float _wheelReadyAt;

        private void Press(Vector2 position)
        {
            _held = true;
            Pressed?.Invoke(position);
        }

        private void Release(Vector2 position)
        {
            if (!_held) return;
            _held = false;
            Released?.Invoke(position);
        }

        private void OnFrame(Vector2 position, float wheel)
        {
            Position = position;
            if (_held) Dragged?.Invoke(position);
            if (wheel == 0f || Time.unscaledTime < _wheelReadyAt) return;
            _wheelReadyAt = Time.unscaledTime + WheelPause;
            WheelTurned?.Invoke(wheel > 0f ? 1 : -1);
        }

#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
        private InputAction _left, _right;

        private void OnEnable()
        {
            _left = new InputAction("SolTik", InputActionType.Button, "<Mouse>/leftButton");
            _left.performed += context => Press(ReadPosition());
            _left.canceled += context => Release(ReadPosition());
            _left.Enable();
            _right = new InputAction("SagTik", InputActionType.Button, "<Mouse>/rightButton");
            _right.performed += context => RightPressed?.Invoke();
            _right.Enable();
        }

        private void OnDisable()
        {
            _left.Dispose();
            _right.Dispose();
            _held = false;
        }

        private Vector2 ReadPosition() => Mouse.current != null ? Mouse.current.position.ReadValue() : Position;

        private void Update() => OnFrame(ReadPosition(), Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f);
#elif ENABLE_LEGACY_INPUT_MANAGER
        private void OnDisable() => _held = false;

        private void Update()
        {
            Vector2 position = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Press(position);
            if (Input.GetMouseButtonDown(1)) RightPressed?.Invoke();
            OnFrame(position, Input.mouseScrollDelta.y);
            if (_held && !Input.GetMouseButton(0)) Release(position);
        }
#else
        private void Start() => Debug.LogError("Fare okunamıyor: Input System paketi kurulu değil.");
#endif
    }
}
