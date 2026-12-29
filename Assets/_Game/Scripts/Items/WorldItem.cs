using CheckoutAtDawn.Core;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public sealed class WorldItem : Interactable
    {
        public static readonly System.Collections.Generic.List<WorldItem> All = new System.Collections.Generic.List<WorldItem>();

        public string itemId;
        public bool held;
        public bool thrown;

        Rigidbody body;
        Collider col;
        bool landedNoise;

        public override string Prompt
        {
            get { return held ? string.Empty : CheckoutAtDawn.Core.Loc.T("prompt.take") + " " + CheckoutAtDawn.Core.Loc.ItemFor(itemId); }
        }

        public override float HoldSeconds
        {
            get { return 0f; }
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (!All.Contains(this))
            {
                All.Add(this);
            }
        }

        void OnDestroy()
        {
            All.Remove(this);
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            return !held && player != null && player.Inventory.HasFreeSlot();
        }

        public override void Interact(PlayerAvatar player)
        {
            player.Inventory.TryStore(this);
        }

        public void SetHeld(bool isHeld, Transform holdPoint)
        {
            held = isHeld;
            if (body != null)
            {
                body.isKinematic = false;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = isHeld;
            }

            if (col != null)
            {
                col.enabled = !isHeld;
            }

            if (isHeld && holdPoint != null)
            {
                transform.SetParent(holdPoint, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                transform.SetParent(null, true);
            }
        }

        public void Drop(Vector3 position, Vector3 impulse, bool isThrow)
        {
            SetHeld(false, null);
            transform.position = position;
            thrown = isThrow;
            landedNoise = false;
            if (!isThrow)
            {
                NoiseBus.Emit(position, GameConfig.Current.noise.drop);
            }

            if (body != null)
            {
                body.isKinematic = false;
                body.AddForce(impulse, ForceMode.VelocityChange);
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!thrown || landedNoise || held)
            {
                return;
            }

            landedNoise = true;
            thrown = false;
            NoiseBus.Emit(transform.position, GameConfig.Current.noise.throwLand);
            var player = collision.collider.GetComponentInParent<CheckoutAtDawn.Player.PlayerAvatar>();
            if (player != null)
            {
                player.Stagger();
            }
        }

        public static string DisplayName(string id)
        {
            return Loc.ItemFor(id);
        }

        public static Color ColorFor(string id)
        {
            if (id != null && id.StartsWith("key")) return new Color(0.85f, 0.72f, 0.28f);
            switch (id)
            {
                case ItemIds.BloodJuice: return new Color(0.55f, 0.08f, 0.12f);
                case ItemIds.RawSteak: return new Color(0.7f, 0.25f, 0.25f);
                case ItemIds.CookedSteak: return new Color(0.4f, 0.22f, 0.12f);
                case ItemIds.BurntSteak: return new Color(0.12f, 0.1f, 0.1f);
                case ItemIds.Bandage: return new Color(0.9f, 0.88f, 0.8f);
                case ItemIds.Pillow: return new Color(0.85f, 0.85f, 0.9f);
                case ItemIds.Candle: return new Color(0.95f, 0.9f, 0.7f);
                case ItemIds.LitCandle: return new Color(1f, 0.7f, 0.25f);
                case ItemIds.ChewToy: return new Color(0.3f, 0.7f, 0.4f);
                case ItemIds.MusicBox: return new Color(0.55f, 0.35f, 0.2f);
                case ItemIds.ChamomileTea: return new Color(0.7f, 0.85f, 0.45f);
                default: return Color.white;
            }
        }
    }
}
