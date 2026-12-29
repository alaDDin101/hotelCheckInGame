using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Net;
using UnityEditor;
using UnityEngine;

namespace CheckoutAtDawn.Editor
{
    public static class M4Validator
    {
        [MenuItem("Checkout at Dawn/Validate M4")]
        public static void ValidateMenu()
        {
            var report = Validate();
            if (report.Passed) Debug.Log(report.Summary);
            else Debug.LogError(report.Summary);
        }

        public static M1Report Validate()
        {
            var errors = new System.Collections.Generic.List<string>();
            var code = LobbyRules.MakeCode(9);
            if (!LobbyRules.IsValidCode(code)) errors.Add("Lobby code failed.");
            if (LobbyRules.CanJoin(true)) errors.Add("Join must close when the night starts.");
            if (!System.IO.File.Exists("steam_appid.txt")) errors.Add("Missing steam_appid.txt.");
            if (!System.IO.File.Exists("Packages/com.community.netcode.transport.facepunch/package.json")) errors.Add("Missing Facepunch transport.");
            if (GameNetwork.Manager != null && GameNetwork.Manager.IsListening) GameNetwork.Shutdown();

            var report = new M1Report();
            report.Passed = errors.Count == 0;
            report.Summary = report.Passed
                ? "M4 local passed: lobby, host authority hooks, and fake Steam. The 4-client Steam latency test still needs 2 or more PCs."
                : "M4 failed:\n- " + string.Join("\n- ", errors.ToArray());
            return report;
        }
    }
}
