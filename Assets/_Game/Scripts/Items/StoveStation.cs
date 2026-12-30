using CheckoutAtDawn.Core;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public sealed class StoveStation : Interactable
    {
        public WorldItem cooking;
        public float cookTimer;
        public bool lit;

        public override string Prompt
        {
            get
            {
                if (cooking != null && cooking.itemId == ItemIds.RawSteak)
                {
                    return Loc.T("prompt.cooking") + " " + cookTimer.ToString("0") + "s";
                }

                if (cooking != null && cooking.itemId == ItemIds.CookedSteak)
                {
                    return Loc.T("prompt.cooked") + "  " + cookTimer.ToString("0") + "/" + GameConfig.Current.items.steakBurn.ToString("0") + "s";
                }

                if (cooking != null && cooking.itemId == ItemIds.BurntSteak)
                {
                    return Loc.T("prompt.burnt");
                }

                return Loc.T("prompt.stove");
            }
        }

        public override float HoldSeconds
        {
            get
            {
                var player = PlayerAvatar.Local;
                if (player != null && player.Inventory.Hand != null && player.Inventory.Hand.itemId == ItemIds.Candle)
                {
                    return GameConfig.Current.items.candleLightHold;
                }

                return 0f;
            }
        }

        void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (cooking == null)
            {
                return;
            }

            if (cooking.itemId != ItemIds.RawSteak && cooking.itemId != ItemIds.CookedSteak)
            {
                return;
            }

            cookTimer += deltaTime;
            if (cookTimer >= GameConfig.Current.items.steakBurn)
            {
                cooking.itemId = ItemIds.BurntSteak;
                Tint(cooking, ItemIds.BurntSteak);
            }
            else if (cookTimer >= GameConfig.Current.items.steakCook && cooking.itemId == ItemIds.RawSteak)
            {
                cooking.itemId = ItemIds.CookedSteak;
                Tint(cooking, ItemIds.CookedSteak);
            }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            if (player == null)
            {
                return false;
            }

            if (cooking != null && (cooking.itemId == ItemIds.CookedSteak || cooking.itemId == ItemIds.BurntSteak))
            {
                return player.Inventory.HasFreeSlot();
            }

            var hand = player.Inventory.Hand;
            if (hand == null)
            {
                return false;
            }

            if (hand.itemId == ItemIds.RawSteak && cooking == null)
            {
                return true;
            }

            return hand.itemId == ItemIds.Candle;
        }

        public override void Interact(PlayerAvatar player)
        {
            if (cooking != null && (cooking.itemId == ItemIds.CookedSteak || cooking.itemId == ItemIds.BurntSteak))
            {
                var done = cooking;
                cooking = null;
                cookTimer = 0f;
                done.SetHeld(false, null);
                player.Inventory.TryStore(done);
                return;
            }

            var hand = player.Inventory.Hand;
            if (hand != null && hand.itemId == ItemIds.RawSteak && cooking == null)
            {
                cooking = player.Inventory.TakeHand();
                cooking.SetHeld(false, null);
                cooking.transform.position = transform.position + Vector3.up * 0.9f;
                cookTimer = 0f;
                CheckoutAtDawn.UI.AudioDirector.Instance?.Play("stove");
                return;
            }

            if (hand != null && hand.itemId == ItemIds.Candle)
            {
                hand.itemId = ItemIds.LitCandle;
                Tint(hand, ItemIds.LitCandle);
                lit = true;
            }
        }

        static void Tint(WorldItem item, string id)
        {
            var renderer = item.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            if (!Application.isPlaying)
            {
                return;
            }

            renderer.material.color = WorldItem.ColorFor(id);
        }
    }
}
