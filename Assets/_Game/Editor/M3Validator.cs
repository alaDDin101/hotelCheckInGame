using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    public static class M3Validator
    {
        [MenuItem("Checkout at Dawn/Validate M3")]
        public static void ValidateMenu()
        {
            var report = Validate();
            if (report.Passed) Debug.Log(report.Summary);
            else Debug.LogError(report.Summary);
        }

        public static M1Report Validate()
        {
            var errors = new System.Collections.Generic.List<string>();
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Hotel.unity", OpenSceneMode.Single);
            if (Object.FindAnyObjectByType<NightDirector>() == null)
            {
                errors.Add("Missing NightDirector.");
            }

            var config = GameConfig.Load();
            if (config.noise.doorFactor != 0.5f)
            {
                errors.Add("Door factor must be 0.5.");
            }

            if (NoiseRules.EffectiveRadius(config.noise.shout, true, config.noise.doorFactor, false) != config.noise.shout * config.noise.doorFactor)
            {
                errors.Add("Closed door or wall must halve noise radius.");
            }

            if (!NoiseRules.Reaches(3f, 0.2f, 0.2f, config.hotel.floorGap, config.noise.whisper, false, config.noise.doorFactor, false))
            {
                errors.Add("Whisper must reach a mummy inside its radius.");
            }

            if (NoiseRules.Reaches(4f, 0.2f, config.hotel.floorGap, config.hotel.floorGap, config.noise.shout, false, config.noise.doorFactor, false))
            {
                errors.Add("Noise must stay on its floor.");
            }

            var anger = new AngerState();
            AngerRules.Add(anger, config.anger.max, config.anger.max);
            if (!AngerRules.ShouldRampage(anger, config.anger.max))
            {
                errors.Add("Anger 100 must rampage.");
            }

            if (!GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 0f, 1.6f, 4f, config.vampire.range, config.vampire.cone, true, true))
            {
                errors.Add("Vampire flashlight rule failed.");
            }

            if (!GuestRules.WerewolfSeesSprint(4f, config.werewolf.range, true, true))
            {
                errors.Add("Werewolf sprint rule failed.");
            }

            if (GuestRules.GhostTouchAnger(config.ghost.perTouch, 0f) != config.ghost.perTouch)
            {
                errors.Add("Ghost touch rule failed.");
            }

            if (VoiceRules.BandForEmote(false, false, true) != VoiceRules.Shout)
            {
                errors.Add("Shout emote failed.");
            }

            var report = new M1Report();
            report.Passed = errors.Count == 0;
            report.Summary = report.Passed
                ? "M3 passed: anger, rampage, Werewolf, Ghost, noise, and emotes; each rule including the door factor."
                : "M3 failed:\n- " + string.Join("\n- ", errors.ToArray());
            return report;
        }

        public static void GenerateAndValidate()
        {
            HotelGenerator.Generate();
            var m1 = M1Validator.Validate();
            var m2 = M2Validator.Validate();
            var m3 = Validate();
            if (!m1.Passed || !m2.Passed || !m3.Passed)
            {
                Debug.LogError(m1.Summary);
                Debug.LogError(m2.Summary);
                Debug.LogError(m3.Summary);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log(m1.Summary);
            Debug.Log(m2.Summary);
            Debug.Log(m3.Summary);
            EditorApplication.Exit(0);
        }
    }
}
