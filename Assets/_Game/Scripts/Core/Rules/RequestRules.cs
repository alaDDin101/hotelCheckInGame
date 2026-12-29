namespace CheckoutAtDawn.Core.Rules
{
    public static class RequestRules
    {
        public static float PatienceForNight(float[] patienceByNight, int night)
        {
            var index = night - 1;
            if (patienceByNight == null || index < 0 || index >= patienceByNight.Length)
            {
                return 0f;
            }

            return patienceByNight[index];
        }

        public static int TipFor(float remainingPatience, float maxPatience, int tip, int fastTip, float fastRemaining)
        {
            if (maxPatience <= 0f)
            {
                return tip;
            }

            return remainingPatience / maxPatience + 0.0001f >= fastRemaining ? fastTip : tip;
        }

        public static bool CanStartRequest(float now, float lastRequestAt, bool hasActiveRequest)
        {
            return !hasActiveRequest && now < lastRequestAt;
        }

        public static bool Expired(float remaining)
        {
            return remaining <= 0f;
        }
    }
}
