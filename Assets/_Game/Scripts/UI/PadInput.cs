using UnityEngine.InputSystem;

namespace CheckoutAtDawn.UI
{
    public static class PadInput
    {
        static Gamepad Pad
        {
            get { return Gamepad.current; }
        }

        public static bool Confirm
        {
            get { return Pad != null && Pad.buttonSouth.wasPressedThisFrame; }
        }

        public static bool Back
        {
            get { return Pad != null && Pad.buttonEast.wasPressedThisFrame; }
        }

        public static bool West
        {
            get { return Pad != null && Pad.buttonWest.wasPressedThisFrame; }
        }

        public static bool North
        {
            get { return Pad != null && Pad.buttonNorth.wasPressedThisFrame; }
        }

        public static bool Left
        {
            get { return Pad != null && Pad.dpad.left.wasPressedThisFrame; }
        }

        public static bool Right
        {
            get { return Pad != null && Pad.dpad.right.wasPressedThisFrame; }
        }

        public static bool Up
        {
            get { return Pad != null && Pad.dpad.up.wasPressedThisFrame; }
        }

        public static bool Down
        {
            get { return Pad != null && Pad.dpad.down.wasPressedThisFrame; }
        }

        public static bool PrevPage
        {
            get { return Pad != null && Pad.leftShoulder.wasPressedThisFrame; }
        }

        public static bool NextPage
        {
            get { return Pad != null && Pad.rightShoulder.wasPressedThisFrame; }
        }

        public static bool Start
        {
            get { return Pad != null && Pad.startButton.wasPressedThisFrame; }
        }
    }
}
