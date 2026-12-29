using CheckoutAtDawn.Core;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public sealed class ItemSource : Interactable
    {
        public string itemId;
        public float holdSeconds = 1f;
        public Transform spawnPoint;

        public override string Prompt
        {
            get { return CheckoutAtDawn.Core.Loc.T("prompt.take") + " " + CheckoutAtDawn.Core.Loc.ItemFor(itemId); }
        }

        public override float HoldSeconds
        {
            get { return holdSeconds; }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            if (itemId == ItemIds.ChamomileTea && RunSession.Ensure().TeaStock <= 0)
            {
                return false;
            }

            return player != null && player.Inventory.HasFreeSlot();
        }

        public override void Interact(PlayerAvatar player)
        {
            if (itemId == ItemIds.ChamomileTea)
            {
                var session = RunSession.Ensure();
                if (session.TeaStock <= 0)
                {
                    return;
                }

                session.TeaStock--;
            }

            var item = ItemFactory.Spawn(itemId, spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up);
            ItemWorldLimit.Enforce(itemId, GameConfig.Current.items.maxInWorld);
            player.Inventory.TryStore(item);
        }
    }
}
