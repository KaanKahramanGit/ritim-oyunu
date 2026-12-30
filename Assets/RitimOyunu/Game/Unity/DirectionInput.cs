using System;
using RitimOyunu.Game.Sim;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RitimOyunu.Game.Client
{
    /// <summary>
    /// WASD ve ok tuşları. TapInput ile aynı yaklaşım: zaman, Time.realtimeSinceStartupAsDouble eksenindedir;
    /// Input System varsa olayın kendi zaman damgası, yoksa karenin zamanı kullanılır.
    /// Aynı yönün iki tuşu (W ve yukarı ok) tek tuş gibidir: ilki basınca basılır, sonuncusu bırakınca bırakılır.
    /// </summary>
    [DefaultExecutionOrder(-50)] // BeatConductor'dan (-100) sonra, MoveTestDriver'dan (0) önce
    public sealed class DirectionInput : MonoBehaviour
    {
        /// <summary>Yön, basıldı mı (değilse bırakıldı), gerçek zaman (saniye).</summary>
        public event Action<Direction, bool, double> Changed;

        /// <summary>Bu ana kadarki bütün tuş olayları bildirildi; simülasyon güvenle buraya ilerleyebilir.</summary>
        public double DeliveredUntil { get; private set; }

#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
        public const string SourceName = "Input System (olay zaman damgası)";

        private InputAction[] _actions;

        private void OnEnable()
        {
            DeliveredUntil = Time.realtimeSinceStartupAsDouble;
            InputSystem.onBeforeUpdate += OnBeforeInputUpdate;
            _actions = new[]
            {
                Create(Direction.Up, "<Keyboard>/w", "<Keyboard>/upArrow"),
                Create(Direction.Right, "<Keyboard>/d", "<Keyboard>/rightArrow"),
                Create(Direction.Down, "<Keyboard>/s", "<Keyboard>/downArrow"),
                Create(Direction.Left, "<Keyboard>/a", "<Keyboard>/leftArrow")
            };
        }

        private void OnDisable()
        {
            InputSystem.onBeforeUpdate -= OnBeforeInputUpdate;
            foreach (InputAction action in _actions) action.Dispose();
            _actions = null;
        }

        // Update'in okuduğu an, tuşların okunduğu andan biraz sonradır. Arada basılan tuş bir sonraki karede,
        // geçmiş bir damgayla gelir. Simülasyon bu yüzden yalnız tuşların okunduğu ana kadar ilerletilir.
        private void OnBeforeInputUpdate() => DeliveredUntil = Time.realtimeSinceStartupAsDouble;

        private InputAction Create(Direction direction, string firstKey, string secondKey)
        {
            var action = new InputAction("Yon" + direction, InputActionType.Button);
            action.AddBinding(firstKey);
            action.AddBinding(secondKey);
            action.performed += context => Changed?.Invoke(direction, true, context.time);
            action.canceled += context => Changed?.Invoke(direction, false, context.time);
            action.Enable();
            return action;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        public const string SourceName = "Eski giriş (kare hassasiyetinde)";

        private readonly bool[] _down = new bool[4];

        private void OnEnable() => DeliveredUntil = Time.realtimeSinceStartupAsDouble;

        private void Update()
        {
            DeliveredUntil = Time.realtimeSinceStartupAsDouble;
            Read(Direction.Up, KeyCode.W, KeyCode.UpArrow);
            Read(Direction.Right, KeyCode.D, KeyCode.RightArrow);
            Read(Direction.Down, KeyCode.S, KeyCode.DownArrow);
            Read(Direction.Left, KeyCode.A, KeyCode.LeftArrow);
        }

        private void Read(Direction direction, KeyCode first, KeyCode second)
        {
            bool held = Input.GetKey(first) || Input.GetKey(second);
            // Bir kare içinde basılıp bırakılan tuş GetKey'de görünmez; GetKeyDown onu yakalar.
            bool pressed = Input.GetKeyDown(first) || Input.GetKeyDown(second);
            int index = (int)direction;
            if (!_down[index] && (held || pressed))
            {
                _down[index] = true;
                Changed?.Invoke(direction, true, DeliveredUntil);
            }
            if (_down[index] && !held)
            {
                _down[index] = false;
                Changed?.Invoke(direction, false, DeliveredUntil);
            }
        }
#else
        public const string SourceName = "YOK: Input System paketini kurun";

        private void Start() => Debug.LogError("Tuş okunamıyor: Input System paketi kurulu değil.");
        private void Update() => DeliveredUntil = Time.realtimeSinceStartupAsDouble;
#endif
    }
}
