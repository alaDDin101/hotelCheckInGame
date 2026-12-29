using CheckoutAtDawn.Core;
using CheckoutAtDawn.Items;
using UnityEngine;

namespace CheckoutAtDawn.Player
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        public WorldItem Hand { get; private set; }
        public WorldItem[] Pockets { get; private set; }

        Transform holdPoint;
        int pocketSlots;

        public void Setup(Transform hold, int pockets)
        {
            holdPoint = hold;
            pocketSlots = pockets;
            Pockets = new WorldItem[pockets];
        }

        public bool HasFreeSlot()
        {
            if (Hand == null)
            {
                return true;
            }

            for (var i = 0; i < Pockets.Length; i++)
            {
                if (Pockets[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryStore(WorldItem item)
        {
            if (item == null)
            {
                return false;
            }

            if (Hand == null)
            {
                SetHand(item);
                return true;
            }

            for (var i = 0; i < Pockets.Length; i++)
            {
                if (Pockets[i] == null)
                {
                    Pockets[i] = item;
                    item.SetHeld(true, holdPoint);
                    item.gameObject.SetActive(false);
                    return true;
                }
            }

            return false;
        }

        public WorldItem TakeHand()
        {
            var item = Hand;
            Hand = null;
            return item;
        }

        public WorldItem ConsumeHand()
        {
            var item = TakeHand();
            if (item != null)
            {
                Object.Destroy(item.gameObject);
            }

            return item;
        }

        public void DropHand(Vector3 impulse)
        {
            if (Hand == null)
            {
                return;
            }

            var item = Hand;
            Hand = null;
            item.Drop(holdPoint.position + holdPoint.forward * 0.4f, impulse, impulse.sqrMagnitude > 0.01f);
        }

        public void SwapHandWithPocket(int pocketIndex)
        {
            if (pocketIndex < 0 || pocketIndex >= Pockets.Length)
            {
                return;
            }

            var pocket = Pockets[pocketIndex];
            var hand = Hand;
            if (hand != null)
            {
                hand.gameObject.SetActive(false);
            }

            Pockets[pocketIndex] = hand;
            if (pocket != null)
            {
                pocket.gameObject.SetActive(true);
                SetHand(pocket);
            }
            else
            {
                Hand = null;
            }
        }

        public void ShowReplica(WorldItem hand, WorldItem[] pockets)
        {
            if (Hand != null && Hand != hand)
            {
                Hand.gameObject.SetActive(false);
            }

            Hand = hand;
            if (Hand != null)
            {
                Hand.gameObject.SetActive(true);
                Hand.SetHeld(true, holdPoint);
            }

            if (Pockets == null)
            {
                return;
            }

            for (var i = 0; i < Pockets.Length; i++)
            {
                var next = pockets != null && i < pockets.Length ? pockets[i] : null;
                if (Pockets[i] != null && Pockets[i] != next && Pockets[i] != Hand)
                {
                    Pockets[i].gameObject.SetActive(false);
                }

                Pockets[i] = next;
                if (Pockets[i] != null)
                {
                    Pockets[i].SetHeld(true, holdPoint);
                    Pockets[i].gameObject.SetActive(false);
                }
            }
        }

        public void Cycle(int direction)
        {
            if (pocketSlots <= 0)
            {
                return;
            }

            var order = new WorldItem[pocketSlots + 1];
            order[0] = Hand;
            for (var i = 0; i < pocketSlots; i++)
            {
                order[i + 1] = Pockets[i];
            }

            if (direction > 0)
            {
                var first = order[0];
                for (var i = 0; i < order.Length - 1; i++)
                {
                    order[i] = order[i + 1];
                }

                order[order.Length - 1] = first;
            }
            else
            {
                var last = order[order.Length - 1];
                for (var i = order.Length - 1; i > 0; i--)
                {
                    order[i] = order[i - 1];
                }

                order[0] = last;
            }

            Hand = null;
            for (var i = 0; i < pocketSlots; i++)
            {
                Pockets[i] = null;
            }

            if (order[0] != null)
            {
                order[0].gameObject.SetActive(true);
                SetHand(order[0]);
            }

            for (var i = 0; i < pocketSlots; i++)
            {
                Pockets[i] = order[i + 1];
                if (Pockets[i] != null)
                {
                    Pockets[i].SetHeld(true, holdPoint);
                    Pockets[i].gameObject.SetActive(false);
                }
            }
        }

        void SetHand(WorldItem item)
        {
            Hand = item;
            item.gameObject.SetActive(true);
            item.SetHeld(true, holdPoint);
        }
    }
}
