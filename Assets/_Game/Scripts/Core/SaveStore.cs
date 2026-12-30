using System;
using System.IO;
using CheckoutAtDawn.Core.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CheckoutAtDawn.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 2;
        public int stars;
        public float fov = 80f;
        public float uiScale = 1f;
        public float mouseSensitivity = 0.12f;
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 0.8f;
        public bool headBob = true;
        public bool pushToTalk;
        public bool sprintToggle;
        public bool crouchToggle;
        public bool colorblind;
        public bool subtitles = true;
        public string language = "en";
        public float talkLevel = -22f;
        public float noiseFloor = -50f;
        public int keyMoveForward = (int)Key.W;
        public int keyMoveBack = (int)Key.S;
        public int keyMoveLeft = (int)Key.A;
        public int keyMoveRight = (int)Key.D;
        public int keyJump = (int)Key.Space;
        public int keySprint = (int)Key.LeftShift;
        public int keyCrouch = (int)Key.LeftCtrl;
        public int keyInteract = (int)Key.E;
        public int keyDrop = (int)Key.G;
        public int keyFlashlight = (int)Key.F;
        public int keyPocket1 = (int)Key.Digit1;
        public int keyPocket2 = (int)Key.Digit2;
        public int keyPocket3 = (int)Key.Digit3;
        public int keyPocket4 = (int)Key.Digit4;
        public int keyWhisper = (int)Key.Z;
        public int keyTalk = (int)Key.X;
        public int keyShout = (int)Key.C;
        public int keyPushToTalk = (int)Key.V;
        public int keySign = (int)Key.Q;
    }

    public static class SaveStore
    {
        static SaveData cached;

        public static string PathName
        {
            get { return Path.Combine(Application.persistentDataPath, "checkout-at-dawn.json"); }
        }

        public static SaveData Load()
        {
            if (cached != null)
            {
                return cached;
            }

            try
            {
                if (File.Exists(PathName))
                {
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathName));
                    if (data != null)
                    {
                        cached = Normalize(data);
                        return cached;
                    }
                }

                var cloud = CheckoutAtDawn.Net.FakeSteam.ReadCloud();
                if (!string.IsNullOrEmpty(cloud))
                {
                    var data = JsonUtility.FromJson<SaveData>(cloud);
                    if (data != null)
                    {
                        cached = Normalize(data);
                        return cached;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save load failed: " + e.Message);
            }

            cached = new SaveData();
            return cached;
        }

        public static void Write(SaveData data)
        {
            if (data == null)
            {
                return;
            }

            try
            {
                var normalized = Normalize(data);
                var json = JsonUtility.ToJson(normalized, true);
                File.WriteAllText(PathName, json);
                CheckoutAtDawn.Net.FakeSteam.WriteCloud(json);
                cached = normalized;
            }
            catch (Exception e)
            {
                cached = null;
                Debug.LogWarning("Save write failed: " + e.Message);
            }
        }

        public static void AddStars(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            var save = Load();
            save.stars += amount;
            Write(save);
        }

        static SaveData Normalize(SaveData data)
        {
            var fresh = new SaveData();
            if (data.version < 2)
            {
                data.headBob = true;
                data.subtitles = true;
                data.masterVolume = fresh.masterVolume;
                data.musicVolume = fresh.musicVolume;
                data.sfxVolume = fresh.sfxVolume;
                data.language = fresh.language;
                data.keyMoveForward = fresh.keyMoveForward;
                data.keyMoveBack = fresh.keyMoveBack;
                data.keyMoveLeft = fresh.keyMoveLeft;
                data.keyMoveRight = fresh.keyMoveRight;
                data.keyJump = fresh.keyJump;
                data.keySprint = fresh.keySprint;
                data.keyCrouch = fresh.keyCrouch;
                data.keyInteract = fresh.keyInteract;
                data.keyDrop = fresh.keyDrop;
                data.keyFlashlight = fresh.keyFlashlight;
                data.keyPocket1 = fresh.keyPocket1;
                data.keyPocket2 = fresh.keyPocket2;
                data.keyPocket3 = fresh.keyPocket3;
                data.keyPocket4 = fresh.keyPocket4;
                data.keyWhisper = fresh.keyWhisper;
                data.keyTalk = fresh.keyTalk;
                data.keyShout = fresh.keyShout;
                data.keyPushToTalk = fresh.keyPushToTalk;
                data.keySign = fresh.keySign;
                data.version = 2;
            }

            data.uiScale = SettingsRules.ClampUiScale(data.uiScale <= 0f ? 1f : data.uiScale);
            data.masterVolume = SettingsRules.ClampVolume(data.masterVolume);
            data.musicVolume = SettingsRules.ClampVolume(data.musicVolume);
            data.sfxVolume = SettingsRules.ClampVolume(data.sfxVolume);
            data.mouseSensitivity = SettingsRules.ClampSensitivity(data.mouseSensitivity <= 0f ? 0.12f : data.mouseSensitivity);
            if (data.fov < 60f) data.fov = 60f;
            if (data.fov > 100f) data.fov = 100f;
            if (string.IsNullOrEmpty(data.language)) data.language = "en";
            return data;
        }
    }
}
