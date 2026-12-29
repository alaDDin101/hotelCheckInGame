using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Player;

namespace CheckoutAtDawn.Items
{
    public sealed class FuseInteractable : Interactable
    {
        public override string Prompt
        {
            get
            {
                var night = NightDirector.Instance;
                if (night != null && night.ActiveEvent == EventRules.Blackout)
                {
                    return CheckoutAtDawn.Core.Loc.T("prompt.fuse");
                }

                return CheckoutAtDawn.Core.Loc.T("prompt.fuseIdle");
            }
        }

        public override float HoldSeconds
        {
            get { return GameConfig.Current.run.fuseHold; }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            var night = NightDirector.Instance;
            return player != null && night != null && night.ActiveEvent == EventRules.Blackout;
        }

        public override void Interact(PlayerAvatar player)
        {
            if (NightDirector.Instance != null)
            {
                NightDirector.Instance.ResolveFuse();
                CheckoutAtDawn.UI.AudioDirector.Instance?.Play("fuse");
            }
        }
    }
}
