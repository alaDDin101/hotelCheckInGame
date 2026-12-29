using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Player;

namespace CheckoutAtDawn.Items
{
    public sealed class PhoneInteractable : Interactable
    {
        public override string Prompt
        {
            get
            {
                var night = NightDirector.Instance;
                if (night != null && night.ActiveEvent == EventRules.Phone)
                {
                    return CheckoutAtDawn.Core.Loc.T("prompt.phone");
                }

                return CheckoutAtDawn.Core.Loc.T("prompt.phoneIdle");
            }
        }

        public override float HoldSeconds
        {
            get { return GameConfig.Current.run.phoneHold; }
        }

        public override bool CanInteract(PlayerAvatar player)
        {
            var night = NightDirector.Instance;
            return player != null && night != null && night.ActiveEvent == EventRules.Phone;
        }

        public override void Interact(PlayerAvatar player)
        {
            if (NightDirector.Instance != null)
            {
                NightDirector.Instance.AnswerPhone();
            }
        }
    }
}
