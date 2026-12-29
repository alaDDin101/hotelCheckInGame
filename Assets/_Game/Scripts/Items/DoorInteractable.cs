using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public sealed class DoorInteractable : Interactable
    {
        public Transform door;
        public bool open;
        public Vector3 closedPosition;
        public Vector3 openPosition;

        public override string Prompt
        {
            get { return open ? CheckoutAtDawn.Core.Loc.T("prompt.closeDoor") : CheckoutAtDawn.Core.Loc.T("prompt.openDoor"); }
        }

        public override float HoldSeconds
        {
            get { return 0f; }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            return door != null;
        }

        public override void Interact(PlayerAvatar player)
        {
            open = !open;
            door.position = open ? openPosition : closedPosition;
            CheckoutAtDawn.UI.AudioDirector.Instance?.Play("door");
        }
    }
}
