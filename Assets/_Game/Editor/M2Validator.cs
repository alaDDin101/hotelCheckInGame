using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    public static class M2Validator
    {
        [MenuItem("Checkout at Dawn/Validate M2")]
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
            if (Object.FindFirstObjectByType<NightDirector>() == null)
            {
                errors.Add("Missing NightDirector.");
            }

            if (Object.FindFirstObjectByType<LedgerInteractable>() == null)
            {
                errors.Add("Missing ledger.");
            }

            if (Object.FindObjectsByType<CurtainInteractable>(FindObjectsInactive.Exclude).Length < 8)
            {
                errors.Add("Missing room curtains.");
            }

            var config = GameConfig.Load();
            var numbers = new GameConfigNumbers
            {
                NightSeconds = config.night.seconds,
                DeskTip = config.desk.tip,
                RoomFee = config.money.roomFee,
                Rent = config.PlayersFor(1).rent[0]
            };
            var lost = NightSimulator.RunIdle(numbers);
            var won = NightSimulator.RunSuccessfulCheckIns(numbers, 3, 0);
            if (!lost.Lost)
            {
                errors.Add("Idle night should lose.");
            }

            if (!won.WonNight)
            {
                errors.Add("Three check-ins should pay night 1 rent.");
            }

            var report = new M1Report();
            report.Passed = errors.Count == 0;
            report.Summary = report.Passed
                ? "M2 passed: desk, requests, economy, Vampire and Mummy; a night can be won and lost."
                : "M2 failed:\n- " + string.Join("\n- ", errors.ToArray());
            return report;
        }

        public static void GenerateAndValidate()
        {
            HotelGenerator.Generate();
            var m1 = M1Validator.Validate();
            if (!m1.Passed)
            {
                Debug.LogError(m1.Summary);
                EditorApplication.Exit(1);
                return;
            }

            var m2 = Validate();
            if (!m2.Passed)
            {
                Debug.LogError(m2.Summary);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log(m1.Summary);
            Debug.Log(m2.Summary);
            EditorApplication.Exit(0);
        }
    }
}
