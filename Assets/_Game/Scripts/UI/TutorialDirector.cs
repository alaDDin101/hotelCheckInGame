using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using UnityEngine;

namespace CheckoutAtDawn.UI
{
    public sealed class TutorialDirector : MonoBehaviour
    {
        bool sawCheckIn;
        bool sawTake;
        bool sawDeliver;
        bool sawRule;
        bool sawVoice;

        void Update()
        {
            var night = NightDirector.Instance;
            var hud = FindAnyObjectByType<GrayboxHud>();
            var player = PlayerAvatar.Local;
            if (night == null || hud == null || hud.hint == null)
            {
                return;
            }

            if (!TutorialRules.ShowOnNight(night.NightIndex) || night.NightOver)
            {
                if (night.NightIndex != 1)
                {
                    hud.hint.text = string.Empty;
                }

                return;
            }

            if (night.DeskGuest != null && night.DeskGuest.CheckedIn)
            {
                sawCheckIn = true;
            }

            if (player != null && player.Inventory != null && player.Inventory.Hand != null)
            {
                sawTake = true;
                if (player.Inventory.Hand.itemId != null && player.Inventory.Hand.itemId.StartsWith("key"))
                {
                    sawTake = true;
                }
            }

            if (night.Guests != null)
            {
                for (var i = 0; i < night.Guests.Count; i++)
                {
                    var guest = night.Guests[i];
                    if (guest != null && guest.CheckedIn)
                    {
                        sawCheckIn = true;
                        sawRule = true;
                    }

                    if (guest != null && string.IsNullOrEmpty(guest.ActiveRequest) && guest.CheckedIn && guest.RequestMax > 0f)
                    {
                        sawDeliver = true;
                    }
                }
            }

            if (player != null && player.VoiceBand != VoiceRules.Silence)
            {
                sawVoice = true;
            }

            var next = TutorialRules.NextHint(sawCheckIn, sawTake, sawDeliver, sawRule, sawVoice);
            hud.hint.text = string.IsNullOrEmpty(next) ? string.Empty : Loc.T("hint." + next);
        }
    }
}
