using CheckoutAtDawn.Core;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.Player
{
    public static class KeyBindings
    {
        public static readonly string[] Actions =
        {
            "moveForward", "moveBack", "moveLeft", "moveRight", "jump", "sprint", "crouch",
            "interact", "drop", "flashlight", "pocket1", "pocket2", "pocket3", "pocket4",
            "whisper", "talk", "shout", "pushToTalk", "sign"
        };

        public static Key Get(string action)
        {
            var save = SaveStore.Load();
            switch (action)
            {
                case "moveForward": return (Key)save.keyMoveForward;
                case "moveBack": return (Key)save.keyMoveBack;
                case "moveLeft": return (Key)save.keyMoveLeft;
                case "moveRight": return (Key)save.keyMoveRight;
                case "jump": return (Key)save.keyJump;
                case "sprint": return (Key)save.keySprint;
                case "crouch": return (Key)save.keyCrouch;
                case "interact": return (Key)save.keyInteract;
                case "drop": return (Key)save.keyDrop;
                case "flashlight": return (Key)save.keyFlashlight;
                case "pocket1": return (Key)save.keyPocket1;
                case "pocket2": return (Key)save.keyPocket2;
                case "pocket3": return (Key)save.keyPocket3;
                case "pocket4": return (Key)save.keyPocket4;
                case "whisper": return (Key)save.keyWhisper;
                case "talk": return (Key)save.keyTalk;
                case "shout": return (Key)save.keyShout;
                case "pushToTalk": return (Key)save.keyPushToTalk;
                case "sign": return (Key)save.keySign;
                default: return Key.None;
            }
        }

        public static void Set(string action, Key key)
        {
            if (key == Key.None || key == Key.Escape)
            {
                return;
            }

            var save = SaveStore.Load();
            var value = (int)key;
            switch (action)
            {
                case "moveForward": save.keyMoveForward = value; break;
                case "moveBack": save.keyMoveBack = value; break;
                case "moveLeft": save.keyMoveLeft = value; break;
                case "moveRight": save.keyMoveRight = value; break;
                case "jump": save.keyJump = value; break;
                case "sprint": save.keySprint = value; break;
                case "crouch": save.keyCrouch = value; break;
                case "interact": save.keyInteract = value; break;
                case "drop": save.keyDrop = value; break;
                case "flashlight": save.keyFlashlight = value; break;
                case "pocket1": save.keyPocket1 = value; break;
                case "pocket2": save.keyPocket2 = value; break;
                case "pocket3": save.keyPocket3 = value; break;
                case "pocket4": save.keyPocket4 = value; break;
                case "whisper": save.keyWhisper = value; break;
                case "talk": save.keyTalk = value; break;
                case "shout": save.keyShout = value; break;
                case "pushToTalk": save.keyPushToTalk = value; break;
                case "sign": save.keySign = value; break;
            }

            SaveStore.Write(save);
        }

        public static bool Held(Keyboard keyboard, string action)
        {
            var key = Read(keyboard, action);
            return key != null && key.isPressed;
        }

        public static bool Pressed(Keyboard keyboard, string action)
        {
            var key = Read(keyboard, action);
            return key != null && key.wasPressedThisFrame;
        }

        public static string Label(string action)
        {
            return Get(action).ToString();
        }

        static UnityEngine.InputSystem.Controls.KeyControl Read(Keyboard keyboard, string action)
        {
            if (keyboard == null)
            {
                return null;
            }

            var key = Get(action);
            if (key == Key.None)
            {
                return null;
            }

            return keyboard[key];
        }
    }
}
