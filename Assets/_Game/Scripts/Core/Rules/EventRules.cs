using System;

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

        public static float TimeAt(int seed, float min, float max)
        {
            if (max < min)
            {
                var swap = min;
                min = max;
                max = swap;
            }

            if (max <= min)
            {
                return min;
            }

            var rng = new Random(seed);
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
