namespace CheckoutAtDawn.Core.Rules
{
    public static class ArrivalSchedule
    {
        public static float ArrivalTime(int guestIndex, int guestCount, float arrivalWindow)
        {
            if (guestCount <= 0)
            {
                return 0f;
            }

            return guestIndex * arrivalWindow / guestCount;
        }
    }
}
