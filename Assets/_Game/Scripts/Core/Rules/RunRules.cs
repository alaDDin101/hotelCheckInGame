namespace CheckoutAtDawn.Core.Rules
{
    public static class RunRules
    {
        public static int StarsForNight(bool paidRent, bool wonRun)
        {
            if (!paidRent)
            {
                return 0;
            }

            return wonRun ? 3 : 1;
        }

        public static bool DemoAllowsNight(bool demo, int night)
        {
            return !demo || night <= 2;
        }

        public static int LastNight(bool demo)
        {
            return demo ? 2 : 5;
        }
    }
}
