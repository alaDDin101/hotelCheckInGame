using CheckoutAtDawn.Art;
using UnityEngine;

namespace CheckoutAtDawn.Guests
{
    public static class GuestLook
    {
        public static void Dress(GameObject body, string typeId)
        {
            HotelArt.DressGuest(body, typeId);
        }
    }
}
