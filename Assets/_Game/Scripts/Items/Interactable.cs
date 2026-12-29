using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public abstract float HoldSeconds { get; }
        public abstract bool CanInteract(Player.PlayerAvatar player);
        public abstract void Interact(Player.PlayerAvatar player);
    }
}
