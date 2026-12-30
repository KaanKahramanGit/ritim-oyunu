using UnityEngine;
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>WASD ve ok tuşları.</summary>
    public static class WalkInput
    {
        /// <summary>Basılı yön: x sağa, y yukarı. Boyu 1'i aşabilir; kısaltmak Walker'ın işidir.</summary>
        public static Vector2 Read()
        {
#if ENABLE_INPUT_SYSTEM && RITIM_INPUT_SYSTEM
            Keyboard keys = Keyboard.current;
            if (keys == null) return Vector2.zero;
            return Direction(keys.wKey.isPressed || keys.upArrowKey.isPressed, keys.sKey.isPressed || keys.downArrowKey.isPressed,
                keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Direction(Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow),
                Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow),
                Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow),
                Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow));
#else
            return Vector2.zero;
#endif
        }

        private static Vector2 Direction(bool up, bool down, bool right, bool left) =>
            new Vector2((right ? 1f : 0f) - (left ? 1f : 0f), (up ? 1f : 0f) - (down ? 1f : 0f));
    }
}
