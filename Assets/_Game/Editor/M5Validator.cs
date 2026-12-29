using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using UnityEditor;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    public static class M5Validator
    {
        [MenuItem("Checkout at Dawn/Validate M5")]
        public static void ValidateMenu()
        {
            var report = Validate();
            if (report.Passed) Debug.Log(report.Summary);
            else Debug.LogError(report.Summary);
        }

        public static M1Report Validate()
        {
            var errors = new System.Collections.Generic.List<string>();
            if (!System.IO.File.Exists(MenuGenerator.BootPath)) errors.Add("Missing Boot scene.");
            if (!System.IO.File.Exists(MenuGenerator.MenuPath)) errors.Add("Missing Menu scene.");
            if (!System.IO.File.Exists("Assets/_Game/Scenes/Hotel.unity")) errors.Add("Missing Hotel scene.");

            var config = GameConfig.Load();
            if (config.shop.paddedDoors != 150) errors.Add("Shop prices missing.");
            if (CardRules.Offer(new string[0], 1).Length != 3) errors.Add("Card offer must be 3.");
            if (!EventRules.ShouldFire(2, config.night.eventAt, config.night.eventAt, false)) errors.Add("Night 2 event missing.");
            if (RunRules.StarsForNight(true, true) != 3) errors.Add("Win stars must be 3.");

            var wallet = 0;
            var paid = true;
            for (var night = 1; night <= 5; night++)
            {
                var rent = config.PlayersFor(1).rent[night - 1];
                wallet += config.PlayersFor(1).guests[night - 1] * (config.desk.tip + config.money.roomFee + config.requests.tip);
                if (wallet < rent)
                {
                    paid = false;
                    break;
                }

                wallet -= rent;
            }

            if (!paid) errors.Add("A careful solo run should be able to pay every rent.");

            var report = new M1Report();
            report.Passed = errors.Count == 0;
            report.Summary = report.Passed
                ? "M5 passed: cards, shop, events, and screens; a 5-night run can complete."
                : "M5 failed:\n- " + string.Join("\n- ", errors.ToArray());
            return report;
        }
    }
}
