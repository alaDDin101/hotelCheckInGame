using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.UI
{
    public sealed class SettingsScreen
    {
        public string Page = "video";
        string rebinding;
        float calibrateLeft;
        float calibrateTalk;
        float calibrateFloor = 0f;
        int calibrateSamples;
        bool calibrating;

        public bool Handle(Keyboard keyboard)
        {
            if (keyboard == null && Gamepad.current == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(rebinding))
            {
                if (keyboard != null) CaptureBind(keyboard);
                return false;
            }

            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame) Page = "video";
            if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) Page = "audio";
            if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame) Page = "mic";
            if (keyboard != null && keyboard.digit4Key.wasPressedThisFrame) Page = "controls";
            if (keyboard != null && keyboard.digit5Key.wasPressedThisFrame) Page = "access";
            if (keyboard != null && keyboard.digit6Key.wasPressedThisFrame) Page = "language";
            if (PadInput.NextPage) Page = NextPage(Page, 1);
            if (PadInput.PrevPage) Page = NextPage(Page, -1);

            var save = SaveStore.Load();
            var changed = false;
            if (Page == "video")
            {
                if (Down(keyboard, "leftBracket") || PadInput.Left) { save.fov = Mathf.Max(GameConfig.Current.player.fovMin, save.fov - 5f); changed = true; }
                if (Down(keyboard, "rightBracket") || PadInput.Right) { save.fov = Mathf.Min(GameConfig.Current.player.fovMax, save.fov + 5f); changed = true; }
                if (Down(keyboard, "minus") || PadInput.Down) { save.uiScale = SettingsRules.ClampUiScale(save.uiScale - 0.1f); changed = true; }
                if (Down(keyboard, "equals") || PadInput.Up) { save.uiScale = SettingsRules.ClampUiScale(save.uiScale + 0.1f); changed = true; }
                if (Down(keyboard, "h") || PadInput.Confirm) { save.headBob = !save.headBob; changed = true; }
            }
            else if (Page == "audio")
            {
                if (Down(keyboard, "leftBracket") || PadInput.Left) { save.masterVolume = SettingsRules.ClampVolume(save.masterVolume - 0.1f); changed = true; }
                if (Down(keyboard, "rightBracket") || PadInput.Right) { save.masterVolume = SettingsRules.ClampVolume(save.masterVolume + 0.1f); changed = true; }
                if (Down(keyboard, "minus") || PadInput.Down) { save.musicVolume = SettingsRules.ClampVolume(save.musicVolume - 0.1f); changed = true; }
                if (Down(keyboard, "equals") || PadInput.Up) { save.musicVolume = SettingsRules.ClampVolume(save.musicVolume + 0.1f); changed = true; }
                if (Down(keyboard, "comma")) { save.sfxVolume = SettingsRules.ClampVolume(save.sfxVolume - 0.1f); changed = true; }
                if (Down(keyboard, "period") || PadInput.Confirm) { save.sfxVolume = SettingsRules.ClampVolume(save.sfxVolume + 0.1f); changed = true; }
            }
            else if (Page == "mic")
            {
                if (Down(keyboard, "t") || PadInput.Confirm) { save.pushToTalk = !save.pushToTalk; changed = true; }
                if (Down(keyboard, "c") || PadInput.West) BeginCalibration();
            }
            else if (Page == "controls")
            {
                if (Down(keyboard, "minus") || PadInput.Left) { save.mouseSensitivity = SettingsRules.ClampSensitivity(save.mouseSensitivity - 0.02f); changed = true; }
                if (Down(keyboard, "equals") || PadInput.Right) { save.mouseSensitivity = SettingsRules.ClampSensitivity(save.mouseSensitivity + 0.02f); changed = true; }
                if (Down(keyboard, "r") || PadInput.Confirm) rebinding = NextAction(null);
                if (Down(keyboard, "n") || PadInput.West) rebinding = NextAction(rebinding);
            }
            else if (Page == "access")
            {
                if (Down(keyboard, "b") || PadInput.Confirm) { save.colorblind = !save.colorblind; changed = true; }
                if (Down(keyboard, "u") || PadInput.West) { save.subtitles = !save.subtitles; changed = true; }
                if (Down(keyboard, "y") || PadInput.Up) { save.sprintToggle = !save.sprintToggle; changed = true; }
                if (Down(keyboard, "k") || PadInput.Down) { save.crouchToggle = !save.crouchToggle; changed = true; }
            }

            if (changed)
            {
                SaveStore.Write(save);
                UiScale.ApplyAll();
                if (PlayerAvatar.Local != null && PlayerAvatar.Local.viewCamera != null)
                {
                    PlayerAvatar.Local.viewCamera.fieldOfView = save.fov;
                }
            }

            TickCalibration();
            return (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || PadInput.Back;
        }

        static bool Down(Keyboard keyboard, string key)
        {
            if (keyboard == null)
            {
                return false;
            }

            switch (key)
            {
                case "leftBracket": return keyboard.leftBracketKey.wasPressedThisFrame;
                case "rightBracket": return keyboard.rightBracketKey.wasPressedThisFrame;
                case "minus": return keyboard.minusKey.wasPressedThisFrame;
                case "equals": return keyboard.equalsKey.wasPressedThisFrame;
                case "h": return keyboard.hKey.wasPressedThisFrame;
                case "comma": return keyboard.commaKey.wasPressedThisFrame;
                case "period": return keyboard.periodKey.wasPressedThisFrame;
                case "t": return keyboard.tKey.wasPressedThisFrame;
                case "c": return keyboard.cKey.wasPressedThisFrame;
                case "r": return keyboard.rKey.wasPressedThisFrame;
                case "n": return keyboard.nKey.wasPressedThisFrame;
                case "b": return keyboard.bKey.wasPressedThisFrame;
                case "u": return keyboard.uKey.wasPressedThisFrame;
                case "y": return keyboard.yKey.wasPressedThisFrame;
                default: return keyboard.kKey.wasPressedThisFrame;
            }
        }

        static string NextPage(string page, int step)
        {
            var pages = new[] { "video", "audio", "mic", "controls", "access", "language" };
            var index = 0;
            for (var i = 0; i < pages.Length; i++)
            {
                if (pages[i] == page) index = i;
            }

            index = (index + step + pages.Length) % pages.Length;
            return pages[index];
        }

        public string Text()
        {
            var save = SaveStore.Load();
            var header = Loc.T("settings.title") + "\n" + Loc.T("settings.pages") + "\n";
            if (!string.IsNullOrEmpty(rebinding))
            {
                return header + "Press a key for " + rebinding + "\nEsc cancel bind";
            }

            if (Page == "video")
            {
                return header + "FOV " + save.fov.ToString("0") + "  [ ]\nUI scale " + save.uiScale.ToString("0.0") + "  - =\nHead bob " + OnOff(save.headBob) + "  H\nBumpers pages    Esc back";
            }

            if (Page == "audio")
            {
                return header + "Master " + save.masterVolume.ToString("0.0") + "  [ ]\nMusic " + save.musicVolume.ToString("0.0") + "  - =\nEffects " + save.sfxVolume.ToString("0.0") + "  , .\nEsc back";
            }

            if (Page == "mic")
            {
                var capture = VoiceCapture.Local;
                var level = capture != null ? capture.LevelDbfs.ToString("0") : "--";
                var status = calibrating ? "Calibrating " + Mathf.CeilToInt(calibrateLeft) + "s" : "C calibrate 3s";
                return header + "Push to talk " + OnOff(save.pushToTalk) + "  T\nTalk level " + save.talkLevel.ToString("0") + " dB\nNoise floor " + save.noiseFloor.ToString("0") + " dB\nNow " + level + " dB\n" + status + "\nEsc back";
            }

            if (Page == "controls")
            {
                var lines = header + "Mouse " + save.mouseSensitivity.ToString("0.00") + "  - =\nR rebind first   N next\n";
                for (var i = 0; i < KeyBindings.Actions.Length; i++)
                {
                    lines += KeyBindings.Actions[i] + " " + KeyBindings.Label(KeyBindings.Actions[i]);
                    lines += i % 2 == 1 || i == KeyBindings.Actions.Length - 1 ? "\n" : "    ";
                }

                return lines + "Esc back";
            }

            if (Page == "language")
            {
                return header + Loc.T("settings.language") + "\n" + Loc.T("settings.back");
            }

            return header + "Colorblind ring " + OnOff(save.colorblind) + "  B\nSubtitles " + OnOff(save.subtitles) + "  U\nSprint toggle " + OnOff(save.sprintToggle) + "  Y\nCrouch toggle " + OnOff(save.crouchToggle) + "  K\n" + Loc.T("settings.language") + "\n" + Loc.T("settings.back");
        }

        void BeginCalibration()
        {
            calibrating = true;
            calibrateLeft = GameConfig.Current.voice.calibrateSeconds;
            calibrateTalk = 0f;
            calibrateFloor = 0f;
            calibrateSamples = 0;
            VoiceCapture.EnsurePreview();
        }

        void TickCalibration()
        {
            if (!calibrating)
            {
                return;
            }

            var capture = VoiceCapture.Local;
            if (capture != null)
            {
                calibrateTalk += capture.LevelDbfs;
                if (calibrateSamples == 0 || capture.LevelDbfs < calibrateFloor)
                {
                    calibrateFloor = capture.LevelDbfs;
                }

                calibrateSamples++;
            }

            calibrateLeft -= Time.unscaledDeltaTime;
            if (calibrateLeft > 0f)
            {
                return;
            }

            calibrating = false;
            if (capture != null && calibrateSamples > 0)
            {
                capture.ApplyCalibration(calibrateTalk / calibrateSamples, calibrateFloor);
            }
        }

        void CaptureBind(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                rebinding = null;
                return;
            }

            foreach (var key in keyboard.allKeys)
            {
                if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape)
                {
                    KeyBindings.Set(rebinding, key.keyCode);
                    rebinding = NextAction(rebinding);
                    return;
                }
            }
        }

        static string NextAction(string current)
        {
            if (string.IsNullOrEmpty(current))
            {
                return KeyBindings.Actions[0];
            }

            for (var i = 0; i < KeyBindings.Actions.Length; i++)
            {
                if (KeyBindings.Actions[i] == current)
                {
                    return i + 1 < KeyBindings.Actions.Length ? KeyBindings.Actions[i + 1] : null;
                }
            }

            return null;
        }

        static string OnOff(bool value)
        {
            return value ? "on" : "off";
        }
    }
}
