using UnityEngine;
using UnityEngine.InputSystem;

namespace FishingGame
{
    /// <summary>
    /// All keyboard/mouse reading in one place, using the new Input System.
    /// Change a key here and it changes everywhere.
    /// </summary>
    public static class GameInput
    {
        private static Keyboard Kb => Keyboard.current;
        private static Mouse Ms => Mouse.current;

        /// <summary>WASD as a vector (x = left/right, y = forward/back).</summary>
        public static Vector2 Move
        {
            get
            {
                if (Kb == null) return Vector2.zero;
                float x = (Kb.dKey.isPressed ? 1f : 0f) - (Kb.aKey.isPressed ? 1f : 0f);
                float y = (Kb.wKey.isPressed ? 1f : 0f) - (Kb.sKey.isPressed ? 1f : 0f);
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }

        /// <summary>Mouse movement this frame (pixels).</summary>
        public static Vector2 Look => Ms != null ? Ms.delta.ReadValue() : Vector2.zero;

        public static bool Sprint => Kb != null && Kb.leftShiftKey.isPressed;

        // Left mouse button: cast / hook / reel.
        public static bool PrimaryPressed => Ms != null && Ms.leftButton.wasPressedThisFrame;
        public static bool PrimaryHeld => Ms != null && Ms.leftButton.isPressed;
        public static bool PrimaryReleased => Ms != null && Ms.leftButton.wasReleasedThisFrame;

        // Right mouse button: cancel / reel in.
        public static bool CancelPressed => Ms != null && Ms.rightButton.wasPressedThisFrame;

        // Space or left mouse: used to raise the catch zone in the Phase 2 minigame.
        public static bool ReelHeld => PrimaryHeld || (Kb != null && Kb.spaceKey.isPressed);

        public static bool InteractPressed => Kb != null && Kb.eKey.wasPressedThisFrame;
        public static bool InventoryPressed => Kb != null && (Kb.tabKey.wasPressedThisFrame || Kb.iKey.wasPressedThisFrame);
        public static bool EscapePressed => Kb != null && Kb.escapeKey.wasPressedThisFrame;
    }
}
