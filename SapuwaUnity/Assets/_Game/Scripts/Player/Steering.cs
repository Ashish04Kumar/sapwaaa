using UnityEngine;
using UnityEngine.InputSystem;

namespace Sapuwa
{
    /// <summary>What the player wants, from the joystick on the screen, a keyboard or a gamepad.</summary>
    public static class Steering
    {
        public static Vector2 Touch;                  // written by the joystick; y up = forwards

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Touch = Vector2.zero;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Touch;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                }
                if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look => Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
        public static bool Walk => Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
        public static bool Sprint => (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed) || (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);
        public static bool UsePressed => (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        public static bool HornPressed => (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
        /// 0 for the key "1" and so on, -1 for none
        public static int NumberPressed
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return -1;
                for (int i = 0; i < 3; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) return i;
                return -1;
            }
        }
        /// 1 = down, -1 = up
        public static int StepPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                bool down = k != null && k.downArrowKey.wasPressedThisFrame || g != null && g.dpad.down.wasPressedThisFrame;
                bool up = k != null && k.upArrowKey.wasPressedThisFrame || g != null && g.dpad.up.wasPressedThisFrame;
                return down ? 1 : up ? -1 : 0;
            }
        }
        /// Esc on a computer, the back button on an Android phone
        /// pixels in a second, for lists
        public static float Scroll => (Mouse.current != null ? -Mouse.current.scroll.ReadValue().y * 4000f : 0f) + (Gamepad.current != null ? -Gamepad.current.rightStick.ReadValue().y * 1400f : 0f);
        public static bool BackPressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    }
}
