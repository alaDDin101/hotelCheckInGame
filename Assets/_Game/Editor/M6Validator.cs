using CheckoutAtDawn.Core.Rules;
using UnityEditor;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    public static class M6Validator
    {
        [MenuItem("Checkout at Dawn/Validate M6")]
        public static void ValidateMenu()
        {
            var report = Validate();
            if (report.Passed) Debug.Log(report.Summary);
            else Debug.LogError(report.Summary);
        }

        public static M1Report Validate()
        {
            var errors = new System.Collections.Generic.List<string>();
            if (RunRules.LastNight(true) != 2) errors.Add("Demo must stop after night 2.");
            if (!System.IO.File.Exists(MenuGenerator.MenuPath)) errors.Add("Missing menu.");
            if (!TutorialRules.ShowOnNight(1) || TutorialRules.ShowOnNight(2)) errors.Add("Tutorial hints must show on night 1 only.");
            if (TutorialRules.NextHint(false, false, false, false, false) != TutorialRules.CheckIn) errors.Add("Missing check-in hint.");
            if (string.IsNullOrEmpty(CheckoutAtDawn.Core.Loc.T("hint.voice"))) errors.Add("Missing voice hint.");
            if (!System.IO.File.Exists("Assets/_Game/Scenes/Boot.unity")) errors.Add("Missing boot scene.");

            var report = new M1Report();
            report.Passed = errors.Count == 0;
            report.Summary = report.Passed
                ? "M6 passed: demo nights 1-2, tutorial hint path, and menu flow."
                : "M6 failed:\n- " + string.Join("\n- ", errors.ToArray());
            return report;
        }
    }
}
