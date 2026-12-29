namespace CheckoutAtDawn.Core.Rules
{
    public sealed class SimulatedNight
    {
        public NightClock Clock;
        public Wallet Wallet;
        public int CheckedIn;
        public int Rent;
        public DawnResult Dawn;
        public bool Lost;
        public bool WonNight;
    }

    public static class NightSimulator
    {
        public static SimulatedNight RunIdle(GameConfigNumbers numbers)
        {
            var night = Start(numbers);
            night.Clock.Tick(numbers.NightSeconds);
            Finish(night, numbers);
            return night;
        }

        public static SimulatedNight RunSuccessfulCheckIns(GameConfigNumbers numbers, int guestsToCheckIn, int extraTips)
        {
            var night = Start(numbers);
            for (var i = 0; i < guestsToCheckIn; i++)
            {
                night.Wallet.Add(numbers.DeskTip);
                night.CheckedIn++;
            }

            night.Wallet.Add(extraTips);
            night.Clock.Tick(numbers.NightSeconds);
            Finish(night, numbers);
            return night;
        }

        static SimulatedNight Start(GameConfigNumbers numbers)
        {
            return new SimulatedNight
            {
                Clock = new NightClock(numbers.NightSeconds),
                Wallet = new Wallet(0),
                Rent = numbers.Rent
            };
        }

        static void Finish(SimulatedNight night, GameConfigNumbers numbers)
        {
            night.Dawn = DawnResolver.Resolve(night.Wallet, night.CheckedIn, numbers.RoomFee, numbers.Rent, 1, 5);
            night.Lost = !night.Dawn.PaidRent;
            night.WonNight = night.Dawn.PaidRent;
        }
    }

    public sealed class GameConfigNumbers
    {
        public float NightSeconds;
        public int DeskTip;
        public int RoomFee;
        public int Rent;
    }
}
