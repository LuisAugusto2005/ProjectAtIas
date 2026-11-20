using UnityEngine;
using UnityEngine.InputSystem;

namespace Atlas.Battle
{
    /// <summary>
    /// Menu input for the battle: keyboard (arrows/WS, Enter/Space, Esc, 1-4), gamepad (D-pad/stick, A, B, X, Y)
    /// and which of the two was used last, so the HUD shows the right button glyphs.
    /// </summary>
    public static class BattleInput
    {
        public static bool UsingGamepad { get; private set; }
        private static int stickDirection;
        private static int stickFrame = -1;
        private static int stickStep;

        public static void Track()
        {
            var pad = Gamepad.current;
            if (pad != null && (pad.wasUpdatedThisFrame && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.dpad.ReadValue().sqrMagnitude > 0.25f
                || pad.leftStick.ReadValue().sqrMagnitude > 0.25f)))
                UsingGamepad = true;
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) UsingGamepad = false;
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f) UsingGamepad = false;
        }

        public static bool Up => Pressed(Key.UpArrow) || Pressed(Key.W)
            || (Gamepad.current?.dpad.up.wasPressedThisFrame ?? false) || Stick() < 0;

        public static bool Down => Pressed(Key.DownArrow) || Pressed(Key.S)
            || (Gamepad.current?.dpad.down.wasPressedThisFrame ?? false) || Stick() > 0;

        public static bool Confirm => Pressed(Key.Enter) || Pressed(Key.Space)
            || Pressed(Key.NumpadEnter) || (Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false);

        /// <summary>Enter / Space only (the gamepad's A is read separately where it means something else).</summary>
        public static bool KeyConfirm => Pressed(Key.Enter) || Pressed(Key.Space) || Pressed(Key.NumpadEnter);

        public static bool PadSouth => Gamepad.current?.buttonSouth.wasPressedThisFrame ?? false;

        public static bool Back =>Pressed(Key.Escape) || Pressed(Key.Backspace)
            || (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false);

        /// <summary>Gamepad face buttons for the command menu: South = 0 (A), West = 1 (X), North = 2 (Y).</summary>
        public static int FaceButton()
        {
            var pad = Gamepad.current;
            if (pad == null) return -1;
            if (pad.buttonWest.wasPressedThisFrame) return 1;
            if (pad.buttonNorth.wasPressedThisFrame) return 2;
            return -1;
        }

        /// <summary>0-based index of a number key pressed this frame (1 = 0), or -1.</summary>
        public static int Number()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return -1;
            for (int i = 0; i < 9; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                    return i;
            return -1;
        }

        public static bool Skip => Confirm || (Mouse.current?.leftButton.wasPressedThisFrame ?? false);

        private static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;

        /// <summary>Left stick as menu steps: -1 up, +1 down, once per push (back to center before the next step).</summary>
        private static int Stick()
        {
            if (stickFrame == Time.frameCount) return stickStep;
            stickFrame = Time.frameCount;
            stickStep = 0;
            float y = Gamepad.current?.leftStick.ReadValue().y ?? 0f;
            int direction = y > 0.6f ? -1 : y < -0.6f ? 1 : 0;
            if (direction != stickDirection && direction != 0) stickStep = direction;
            stickDirection = Mathf.Abs(y) < 0.3f ? 0 : direction != 0 ? direction : stickDirection;
            return stickStep;
        }
    }
}
