using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public sealed class LedgerInteractable : Interactable
    {
        public override string Prompt
        {
            get
            {
                var night = NightDirector.Instance;
                if (night == null || night.DeskGuest == null)
                {
                    return CheckoutAtDawn.Core.Loc.T("prompt.ledgerIdle");
                }

                if (night.DeskGuest.Phase == CheckoutAtDawn.Guests.GuestPhase.WaitingForKey)
                {
                    return CheckoutAtDawn.Core.Loc.T("prompt.takeKey") + " " + night.DeskGuest.RoomNumber;
                }

                return CheckoutAtDawn.Core.Loc.T("prompt.checkin") + " " + night.DeskGuest.TypeId + " " + CheckoutAtDawn.Core.Loc.T("prompt.toRoom") + " " + night.PendingRoom;
            }
        }

        public override float HoldSeconds
        {
            get
            {
                var guest = NightDirector.Instance != null ? NightDirector.Instance.DeskGuest : null;
                if (guest != null && guest.Phase == CheckoutAtDawn.Guests.GuestPhase.WaitingForKey)
                {
                    return 0f;
                }

                return Core.GameConfig.Current.desk.checkInHold;
            }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            var guest = NightDirector.Instance != null ? NightDirector.Instance.DeskGuest : null;
            return guest != null && guest.Phase == CheckoutAtDawn.Guests.GuestPhase.WaitingAtDesk;
        }

        public override void Interact(PlayerAvatar player)
        {
            if (NightDirector.Instance != null)
            {
                NightDirector.Instance.CompleteLedger();
            }
        }
    }
}
