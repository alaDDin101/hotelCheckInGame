using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Player;

namespace CheckoutAtDawn.Items
{
    public sealed class CurtainInteractable : Interactable
    {
        public int roomNumber;
        public bool closed;

        public override string Prompt
        {
            get { return closed ? CheckoutAtDawn.Core.Loc.T("prompt.curtainsClosed") : CheckoutAtDawn.Core.Loc.T("prompt.curtains"); }
        }

        public override float HoldSeconds
        {
            get { return GameConfig.Current.items.curtainsHold; }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            return !closed;
        }

        public override void Interact(PlayerAvatar player)
        {
            closed = true;
            CheckoutAtDawn.UI.AudioDirector.Instance?.Play("curtain");
            if (NightDirector.Instance != null)
            {
                NightDirector.Instance.NotifyCurtainsClosed(roomNumber);
            }
        }
    }
}
