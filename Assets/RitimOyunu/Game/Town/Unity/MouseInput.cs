using System;
using RitimOyunu.Game.Town.Sim;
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
        /// <summary>Sol düğme.</summary>
        public event Action<Vector2> Pressed;
        public event Action<Vector2> Released;
        /// <summary>
        /// Sol düğmeyi oyuncu bırakmadı ama artık izlenemiyor: odak kaybı ya da bileşenin kapanması.
        /// Her Pressed'in ardından ya Released ya bu gelir.
        /// </summary>
        public event Action Interrupted;
        /// <summary>Sol düğme basılıyken her karede bir.</summary>
        public event Action<Vector2> Dragged;
        public event Action RightPressed;
        /// <summary>Çentik sayısı; ileri artı, geri eksi.</summary>
        public event Action<int> WheelTurned;

        public Vector2 Position { get; private set; }

        private readonly WheelCounter _wheel = new WheelCounter();
        private bool _held;
        private bool _releasing;
        private Vector2 _releasedAt;

        private void Press(Vector2 position)
        {
            FinishRelease(); // Aynı karede bırakılıp yeniden basıldı
            _held = true;
            Pressed?.Invoke(position);
        }

        // Odak kaybolurken Input System düğmeyi kendisi "bırakır" ve bu, odak haberinden önce gelebilir.
        // Bu yüzden bırakma hemen bildirilmez; Update'te odak hâlâ duruyorsa gerçektir.
        private void Release(Vector2 position)
        {
            if (!_held) return;
            _held = false;
            _releasing = true;
            _releasedAt = position;
        }

        private void FinishRelease()
        {
            if (!_releasing) return;
            if (!Application.isFocused)
            {
                Interrupt();
                return;
            }
            _releasing = false;
            Released?.Invoke(_releasedAt);
        }

        private void Interrupt()
        {
            if (!_held && !_releasing) return;
            _held = _releasing = false;
            Interrupted?.Invoke();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Interrupt();
        }

        private void OnFrame(Vector2 position, float scroll)
        {
            Position = position;
            FinishRelease();
            if (_held) Dragged?.Invoke(position);
            int turns = _wheel.Add(scroll, Time.unscaledTimeAsDouble);
            if (turns != 0) WheelTurned?.Invoke(turns);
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
            Interrupt(); // Dispose da düğmeyi "bırakır"; önce kesilir
            _left.Dispose();
            _right.Dispose();
        }

        private Vector2 ReadPosition() => Mouse.current != null ? Mouse.current.position.ReadValue() : Position;

        private void Update() => OnFrame(ReadPosition(), Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f);
#elif ENABLE_LEGACY_INPUT_MANAGER
        private void OnDisable() => Interrupt();

        private void Update()
        {
            Vector2 position = Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) Press(position);
            if (Input.GetMouseButtonDown(1)) RightPressed?.Invoke();
            if (_held && !Input.GetMouseButton(0)) Release(position);
            OnFrame(position, Input.mouseScrollDelta.y);
        }
#else
        private void Start() => Debug.LogError("Fare okunamıyor: Input System paketi kurulu değil.");
#endif
    }
}
