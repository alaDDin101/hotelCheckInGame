namespace CheckoutAtDawn.Core.Rules
{
    public sealed class Wallet
    {
        public int Coins { get; private set; }

        public Wallet(int start = 0)
        {
            Coins = start < 0 ? 0 : start;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Coins += amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount)
            {
                return false;
            }

            Coins -= amount;
            return true;
        }

        public int SpendAvailable(int amount)
        {
            if (amount <= 0 || Coins <= 0)
            {
                return 0;
            }

            var taken = amount < Coins ? amount : Coins;
            Coins -= taken;
            return taken;
        }
    }
}
