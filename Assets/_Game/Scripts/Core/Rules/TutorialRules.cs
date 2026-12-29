namespace CheckoutAtDawn.Core.Rules
{
    public static class TutorialRules
    {
        public const string CheckIn = "checkin";
        public const string Take = "take";
        public const string Deliver = "deliver";
        public const string Rule = "rule";
        public const string Voice = "voice";

        public static bool ShowOnNight(int night)
        {
            return night == 1;
        }

        public static string NextHint(bool sawCheckIn, bool sawTake, bool sawDeliver, bool sawRule, bool sawVoice)
        {
            if (!sawTake && !sawCheckIn) return CheckIn;
            if (!sawTake) return Take;
            if (!sawCheckIn) return CheckIn;
            if (!sawDeliver) return Deliver;
            if (!sawRule) return Rule;
            if (!sawVoice) return Voice;
            return string.Empty;
        }
    }
}
