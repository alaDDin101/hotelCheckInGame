using System;

namespace CheckoutAtDawn.Core.Rules
{
    public static class RunSeedRules
    {
        public static int NewHostSeed()
        {
            unchecked
            {
                var seed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
                return seed == 0 ? 1 : seed;
            }
        }

        public static int Mix(int runSeed, int salt)
        {
            unchecked
            {
                var mixed = (runSeed * 397) ^ salt;
                return mixed == 0 ? 1 : mixed;
            }
        }

        public static int RosterSeed(int runSeed, int nightIndex)
        {
            return Mix(runSeed, nightIndex * 17 + 1);
        }

        public static int EventSeed(int runSeed, int nightIndex, int playerCount)
        {
            return Mix(runSeed, nightIndex * 31 + playerCount);
        }

        public static int CardSeed(int runSeed, int nightIndex, int wallet)
        {
            return Mix(runSeed, nightIndex * 17 + wallet);
        }
    }
}
