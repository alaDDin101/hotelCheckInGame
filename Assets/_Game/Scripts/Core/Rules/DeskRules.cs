namespace CheckoutAtDawn.Core.Rules
{
    public static class DeskRules
    {
        public static int LowestFreeRoom(bool[] occupied, int firstRoom, int lastRoom)
        {
            for (var room = firstRoom; room <= lastRoom; room++)
            {
                var index = room - firstRoom;
                if (occupied == null || index >= occupied.Length || !occupied[index])
                {
                    return room;
                }
            }

            return -1;
        }

        public static bool KeyMatches(string heldItemId, int room)
        {
            return heldItemId == "key" + room;
        }

        public static bool TimedOut(float waited, float patience)
        {
            return waited >= patience;
        }
    }
}
