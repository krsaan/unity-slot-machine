using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SlotGame.Gameplay
{
    public enum ShortcutKey
    {
        Spin,        // Space
        BetUp,       // Right or Up arrow
        BetDown,     // Left or Down arrow
        ToggleAuto,  // A
        ToggleMusic  // M
    }

    /// <summary>
    /// Keyboard controls. Works with either of Unity's input systems, whichever the project uses,
    /// so the game does not break if the project setting is changed.
    /// </summary>
    public static class KeyboardShortcuts
    {
        public static bool WasPressed(ShortcutKey shortcut)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return false;

            switch (shortcut)
            {
                case ShortcutKey.Spin: return keyboard.spaceKey.wasPressedThisFrame;
                case ShortcutKey.BetUp: return keyboard.rightArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
                case ShortcutKey.BetDown: return keyboard.leftArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
                case ShortcutKey.ToggleAuto: return keyboard.aKey.wasPressedThisFrame;
                case ShortcutKey.ToggleMusic: return keyboard.mKey.wasPressedThisFrame;
                default: return false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (shortcut)
            {
                case ShortcutKey.Spin: return Input.GetKeyDown(KeyCode.Space);
                case ShortcutKey.BetUp: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow);
                case ShortcutKey.BetDown: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.DownArrow);
                case ShortcutKey.ToggleAuto: return Input.GetKeyDown(KeyCode.A);
                case ShortcutKey.ToggleMusic: return Input.GetKeyDown(KeyCode.M);
                default: return false;
            }
#else
            return false;
#endif
        }
    }
}
