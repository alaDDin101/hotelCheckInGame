namespace CheckoutAtDawn.Core.Rules
{
    public static class ShopRules
    {
        public static bool CanBuy(int wallet, int price, int stock)
        {
            return price >= 0 && wallet >= price && stock != 0;
        }

        public static bool TryBuy(ref int wallet, int price, int stock)
        {
            if (!CanBuy(wallet, price, stock))
            {
                return false;
            }

            wallet -= price;
            return true;
        }

        public static int TeaStockAfterBuy(int stock, int teaMax)
        {
            if (stock <= 0)
            {
                return 0;
            }

            var next = stock - 1;
            return next > teaMax ? teaMax : next;
        }
    }
}
