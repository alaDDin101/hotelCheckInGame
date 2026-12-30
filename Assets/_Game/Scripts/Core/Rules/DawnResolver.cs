namespace CheckoutAtDawn.Core.Rules
{
    public sealed class DawnResult
    {
        public int RoomFees;
        public int WalletBeforeRent;
        public int Rent;
        public bool PaidRent;
        public bool WonRun;
        public bool Failed;
        public int WalletAfter;
    }

    public static class DawnResolver
    {
        public static DawnResult Resolve(Wallet wallet, int checkedInNeverRampaged, int roomFee, int rent, int night, int lastNight)
        {
            var result = new DawnResult();
            result.RoomFees = checkedInNeverRampaged * roomFee;
            wallet.Add(result.RoomFees);
            result.WalletBeforeRent = wallet.Coins;
            result.Rent = rent;
            result.PaidRent = wallet.TrySpend(rent);
            result.WalletAfter = wallet.Coins;
            result.WonRun = result.PaidRent && night >= lastNight;
            return result;
        }
    }
}
