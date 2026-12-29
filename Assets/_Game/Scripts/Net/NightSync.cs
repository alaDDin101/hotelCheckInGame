using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Guests;
using UnityEngine;

namespace CheckoutAtDawn.Net
{
    public sealed class NightSnapshot
    {
        public float Elapsed;
        public int Wallet;
        public int GuestCount;
        public string GuestSummary;
    }

    public sealed class NightSync : MonoBehaviour
    {
        public NightSnapshot Last { get; private set; }
        float sendTimer;

        void Update()
        {
            var session = RunSession.Instance;
            var night = NightDirector.Instance;
            if (session == null || night == null || night.Clock == null)
            {
                return;
            }

            if (session.Mode == SessionMode.Client)
            {
                ApplyClientView(night);
                return;
            }

            sendTimer -= Time.deltaTime;
            if (sendTimer > 0f)
            {
                return;
            }

            sendTimer = 1f / 30f;
            Last = Capture(night);
        }

        public static NightSnapshot Capture(NightDirector night)
        {
            var summary = string.Empty;
            var guests = night.Guests;
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest == null)
                {
                    continue;
                }

                summary += guest.TypeId + ":" + guest.RoomNumber + ":" + Mathf.RoundToInt(guest.Anger.Anger) + ";";
            }

            return new NightSnapshot
            {
                Elapsed = night.Clock.Elapsed,
                Wallet = night.Wallet.Coins,
                GuestCount = guests.Count,
                GuestSummary = summary
            };
        }

        static void ApplyClientView(NightDirector night)
        {
            // Clients display host state. Solo and host simulate locally.
        }
    }
}
