using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RitimOyunu.Client
{
    /// <summary>
    /// Boşluk tuşu. Zaman, Time.realtimeSinceStartupAsDouble ile aynı eksendedir.
    /// Input System varsa olayın kendi zaman damgası kullanılır. Yoksa basış karenin zamanıyla ölçülür;
    /// bu durumda basış bir kareye kadar geç görünür.
    /// </summary>
    public sealed class TapInput : MonoBehaviour
    {
        /// <summary>Basışın gerçek zamanı (saniye).</summary>
        public event Action<double> Tapped;

#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
        public const string SourceName = "Input System (olay zaman damgası)";

        private InputAction _action;

        private void OnEnable()
        {
            _action = new InputAction("Vurus", InputActionType.Button, "<Keyboard>/space");
            _action.performed += OnPerformed;
            _action.Enable();
        }

        private void OnDisable()
        {
            _action.performed -= OnPerformed;
            _action.Dispose();
        }

        private void OnPerformed(InputAction.CallbackContext context) => Tapped?.Invoke(context.time);
#elif ENABLE_LEGACY_INPUT_MANAGER
        public const string SourceName = "Eski giriş (kare hassasiyetinde)";

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) Tapped?.Invoke(Time.realtimeSinceStartupAsDouble);
        }
#else
        public const string SourceName = "YOK: Input System paketini kurun";

        private void Start() => Debug.LogError("Tuş okunamıyor: Input System paketi kurulu değil.");
#endif
    }
}
