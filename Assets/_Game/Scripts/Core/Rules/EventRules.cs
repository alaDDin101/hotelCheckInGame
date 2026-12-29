namespace CheckoutAtDawn.Core.Rules
{
    public static class EventRules
    {
        public const string Blackout = "blackout";
        public const string Phone = "phone";

        public static bool ShouldFire(int night, float elapsed, float eventAt, bool alreadyFired)
        {
            return night >= 2 && !alreadyFired && elapsed >= eventAt;
        }

        public static string Choose(int seed)
        {
            return (seed & 1) == 0 ? Blackout : Phone;
        }
    }
}
