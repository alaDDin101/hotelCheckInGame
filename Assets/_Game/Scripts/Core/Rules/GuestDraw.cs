using System;
using System.Collections.Generic;

namespace CheckoutAtDawn.Core.Rules
{
    public static class GuestDraw
    {
        public static string[] Draw(string[] unlocked, int guestCount, int seed)
        {
            var result = new string[guestCount];
            if (unlocked == null || unlocked.Length == 0 || guestCount <= 0)
            {
                return result;
            }

            var rng = new Random(seed);
            var counts = new Dictionary<string, int>();
            for (var i = 0; i < unlocked.Length; i++)
            {
                counts[unlocked[i]] = 0;
            }

            var cap = (int)Math.Ceiling(guestCount / (double)unlocked.Length) + 1;
            for (var i = 0; i < guestCount; i++)
            {
                string pick = unlocked[rng.Next(unlocked.Length)];
                var guard = 0;
                while (counts[pick] >= cap && guard < 16)
                {
                    pick = unlocked[rng.Next(unlocked.Length)];
                    guard++;
                }

                counts[pick] = counts[pick] + 1;
                result[i] = pick;
            }

            return result;
        }
    }
}
