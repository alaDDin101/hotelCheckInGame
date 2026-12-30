using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using CheckoutAtDawn.Player;
using UnityEngine;
using UnityEngine.UI;

namespace CheckoutAtDawn.UI
{
    public sealed class GrayboxHud : MonoBehaviour
    {
        public Text prompt;
        public Text stamina;
        public Text slots;
        public Image staminaFill;
        public Text clock;
        public Text wallet;
        public Text requests;
        public Text result;
        public Text hint;
        public Text voice;
        public Text subtitle;
        public Image crosshair;
        Image resultBack;

        void Awake()
        {
            ApplyLayout();
            UiFonts.ApplyTree(transform);
            UiScale.ApplyAll();
        }

        public void Bind(Text promptText, Text staminaText, Text slotsText, Image fill)
        {
            prompt = promptText;
            stamina = staminaText;
            slots = slotsText;
            staminaFill = fill;
        }

        public void Refresh(PlayerAvatar player, Interactable target, float holdTimer)
        {
            if (prompt != null)
            {
                if (target == null)
                {
                    prompt.text = string.Empty;
                }
                else if (target.HoldSeconds > 0f)
                {
                    prompt.text = target.Prompt + "  " + Mathf.Clamp01(holdTimer / target.HoldSeconds).ToString("0%");
                }
                else
                {
                    prompt.text = target.Prompt;
                }
            }

            if (stamina != null && player.Motor != null)
            {
                stamina.text = CheckoutAtDawn.Core.Loc.T("hud.stamina") + " " + Mathf.RoundToInt(player.Motor.Stamina);
            }

            if (staminaFill != null && player.Motor != null)
            {
                staminaFill.fillAmount = player.Motor.Stamina / 100f;
            }

            if (subtitle != null)
            {
                subtitle.text = SubtitleBus.Visible();
            }

            if (voice != null)
            {
                var band = string.IsNullOrEmpty(player.VoiceBand) ? CheckoutAtDawn.Core.Loc.T("hud.silence") : player.VoiceBand;
                var capture = CheckoutAtDawn.Player.VoiceCapture.Local;
                var level = capture != null ? capture.LevelDbfs.ToString("0") : "--";
                voice.text = player.Downed
                    ? CheckoutAtDawn.Core.Loc.T("downed") + "  " + Mathf.CeilToInt(player.DownRemaining) + "s"
                    : CheckoutAtDawn.Core.Loc.T("hud.voice") + " " + band + "  " + level + " dB   whisper | talk | shout";
            }

            if (slots != null && player.Inventory != null)
            {
                var hand = player.Inventory.Hand != null ? CheckoutAtDawn.Core.Loc.ItemFor(player.Inventory.Hand.itemId) : CheckoutAtDawn.Core.Loc.T("hud.empty");
                var text = CheckoutAtDawn.Core.Loc.T("hud.hand") + ": " + hand;
                for (var i = 0; i < player.Inventory.Pockets.Length; i++)
                {
                    var pocket = player.Inventory.Pockets[i] != null ? CheckoutAtDawn.Core.Loc.ItemFor(player.Inventory.Pockets[i].itemId) : CheckoutAtDawn.Core.Loc.T("hud.empty");
                    text += "   " + (i + 1) + ": " + pocket;
                }

                slots.text = text;
            }
        }

        public void RefreshNight(NightDirector night)
        {
            if (night == null)
            {
                return;
            }

            if (clock != null && night.Clock != null)
            {
                clock.text = night.Clock.DisplayTime();
            }

            if (wallet != null && night.Wallet != null)
            {
                wallet.text = night.Wallet.Coins + " / " + night.Rent;
            }

            if (requests != null)
            {
                requests.text = BuildRequestText(night);
            }

            if (result != null)
            {
                if (night.InLobby)
                {
                    result.text = LobbyText(night);
                }
                else if (night.IntroRemaining > 0f)
                {
                    result.text = CheckoutAtDawn.Core.Loc.T("intro.night") + " " + night.NightIndex + "   " + night.GuestCount + " " + CheckoutAtDawn.Core.Loc.T("intro.guests") + "   " + CheckoutAtDawn.Core.Loc.T("intro.rent") + " " + night.Rent + "   " + RuleCard(night.NightIndex);
                }
                else
                {
                    result.text = string.Empty;
                }
            }

            if (resultBack != null && result != null)
            {
                resultBack.enabled = !string.IsNullOrEmpty(result.text);
            }
        }

        public void ApplyLayout()
        {
            BindNamedText(ref clock, "Clock");
            BindNamedText(ref wallet, "Wallet");
            BindNamedText(ref requests, "Requests");
            BindNamedText(ref result, "Result");
            Place(clock, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(280f, 40f), TextAnchor.UpperCenter, false);
            Place(wallet, new Vector2(1f, 1f), new Vector2(-20f, -16f), new Vector2(220f, 36f), TextAnchor.UpperRight, false);
            Place(requests, new Vector2(0f, 1f), new Vector2(20f, -64f), new Vector2(640f, 160f), TextAnchor.UpperLeft, true);
            if (hint == null)
            {
                var hintTransform = transform.Find("Hint");
                if (hintTransform != null)
                {
                    hint = hintTransform.GetComponent<Text>();
                }
            }

            Place(hint, new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(760f, 32f), TextAnchor.LowerCenter, false);
            if (voice == null)
            {
                var voiceTransform = transform.Find("Voice");
                if (voiceTransform != null)
                {
                    voice = voiceTransform.GetComponent<Text>();
                }
            }

            Place(voice, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(760f, 32f), TextAnchor.LowerCenter, false);
            if (subtitle == null)
            {
                var subtitleTransform = transform.Find("Subtitle");
                if (subtitleTransform != null)
                {
                    subtitle = subtitleTransform.GetComponent<Text>();
                }
                else
                {
                    var go = new GameObject("Subtitle");
                    go.transform.SetParent(transform, false);
                    subtitle = go.AddComponent<Text>();
                    UiFonts.Apply(subtitle, false);
                    subtitle.fontSize = 18;
                    subtitle.color = new Color(1f, 0.96f, 0.88f);
                }
            }

            Place(subtitle, new Vector2(0.5f, 0f), new Vector2(0f, 148f), new Vector2(760f, 32f), TextAnchor.LowerCenter, false);
            if (crosshair == null)
            {
                var existing = transform.Find("Crosshair");
                if (existing != null)
                {
                    crosshair = existing.GetComponent<Image>();
                }
                else
                {
                    var go = new GameObject("Crosshair");
                    go.transform.SetParent(transform, false);
                    crosshair = go.AddComponent<Image>();
                    crosshair.color = new Color(1f, 0.96f, 0.88f, 0.9f);
                    var rect = crosshair.rectTransform;
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(6f, 6f);
                }
            }

            Place(prompt, new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(720f, 40f), TextAnchor.MiddleCenter, false);
            Place(result, new Vector2(0.5f, 0.5f), new Vector2(0f, 72f), new Vector2(760f, 280f), TextAnchor.MiddleCenter, true);
            if (result != null)
            {
                result.fontSize = 22;
            }

            if (resultBack == null && result != null)
            {
                var existing = transform.Find("ResultBack");
                if (existing != null)
                {
                    resultBack = existing.GetComponent<Image>();
                }
                else
                {
                    var go = new GameObject("ResultBack");
                    go.transform.SetParent(transform, false);
                    go.transform.SetSiblingIndex(result.transform.GetSiblingIndex());
                    resultBack = go.AddComponent<Image>();
                    resultBack.color = new Color(0.08f, 0.06f, 0.12f, 0.82f);
                    resultBack.raycastTarget = false;
                }
            }

            if (resultBack != null)
            {
                var rect = resultBack.rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, 72f);
                rect.sizeDelta = new Vector2(780f, 300f);
                resultBack.enabled = false;
            }
        }

        void BindNamedText(ref Text field, string childName)
        {
            if (field != null)
            {
                return;
            }

            var child = transform.Find(childName);
            if (child != null)
            {
                field = child.GetComponent<Text>();
            }
        }

        static void Place(Text text, Vector2 anchor, Vector2 pos, Vector2 size, TextAnchor align, bool wrap)
        {
            if (text == null)
            {
                return;
            }

            var rect = text.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            text.alignment = align;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static string PatienceBar(float remaining)
        {
            var filled = Mathf.RoundToInt(remaining * 8f);
            var bar = string.Empty;
            for (var i = 0; i < 8; i++)
            {
                bar += i < filled ? "|" : ".";
            }

            return bar;
        }

        static string LobbyText(NightDirector night)
        {
            var session = CheckoutAtDawn.Core.RunSession.Instance;
            var code = session != null ? session.LobbyCode : string.Empty;
            var label = string.IsNullOrEmpty(code) ? CheckoutAtDawn.Core.Loc.T("lobby.solo") : CheckoutAtDawn.Core.Loc.T("lobby.code") + "  " + code;
            var ready = session != null && session.LocalReady ? CheckoutAtDawn.Core.Loc.T("lobby.ready") : CheckoutAtDawn.Core.Loc.T("lobby.notReady");
            var text = label + "\n" + CheckoutAtDawn.Core.Loc.T("lobby.players") + " " + night.PlayerCount + "\n" + CheckoutAtDawn.Core.Loc.T("lobby.you") + "  " + ready;
            var crew = CheckoutAtDawn.Net.RemoteCrew.All;
            var index = 2;
            foreach (var pair in crew)
            {
                text += "\n" + index + "  " + pair.Key;
                index++;
            }

            text += "\n" + CheckoutAtDawn.Core.Loc.T("lobby.readyKey") + "   " + CheckoutAtDawn.Core.Loc.T("lobby.mic") + "   " + CheckoutAtDawn.Core.Loc.T("lobby.invite");
            var solo = session == null || session.Mode == CheckoutAtDawn.Core.SessionMode.Solo || night.PlayerCount <= 1;
            if (session != null && session.Mode != CheckoutAtDawn.Core.SessionMode.Client)
            {
                text += "\n" + (CheckoutAtDawn.Core.Rules.LobbyRules.CanStart(solo, night.PlayerCount, night.ReadyCount) ? CheckoutAtDawn.Core.Loc.T("lobby.start") : CheckoutAtDawn.Core.Loc.T("lobby.waitReady"));
            }

            text += "\n" + CheckoutAtDawn.Core.Loc.T("lobby.leave");
            if (session != null && session.Mode != CheckoutAtDawn.Core.SessionMode.Solo && !string.IsNullOrEmpty(CheckoutAtDawn.Net.GameNetwork.Status))
            {
                text += "\n" + CheckoutAtDawn.Net.GameNetwork.Status;
            }

            if (CheckoutAtDawn.Net.FakeSteam.UsingSpacewarAppId && session != null && session.Mode != CheckoutAtDawn.Core.SessionMode.Solo)
            {
                text += "\n" + CheckoutAtDawn.Core.Loc.T("lobby.spacewar");
            }

            if (night.MicTest)
            {
                var capture = CheckoutAtDawn.Player.VoiceCapture.Local;
                var level = capture != null ? capture.LevelDbfs.ToString("0") : "--";
                var band = capture != null ? capture.Band : CheckoutAtDawn.Core.Loc.T("hud.silence");
                text += "\n" + CheckoutAtDawn.Core.Loc.T("hud.voice") + " " + band + "  " + level + " dB";
            }

            if (!string.IsNullOrEmpty(night.LobbyNote))
            {
                text += "\n" + night.LobbyNote;
            }

            return text;
        }

        static string RuleCard(int nightIndex)
        {
            if (nightIndex == 2) return CheckoutAtDawn.Core.Loc.RuleFor("werewolf");
            if (nightIndex >= 3) return CheckoutAtDawn.Core.Loc.RuleFor("ghost");
            return CheckoutAtDawn.Core.Loc.RuleFor("vampire") + "  " + CheckoutAtDawn.Core.Loc.RuleFor("mummy");
        }

        static string BuildRequestText(NightDirector night)
        {
            var lines = string.Empty;
            if (night.DeskGuest != null)
            {
                var room = night.DeskGuest.RoomNumber >= 101 ? night.DeskGuest.RoomNumber : night.PendingRoom;
                lines += CheckoutAtDawn.Core.Loc.T("hud.desk") + ": " + night.DeskGuest.TypeId + "  " + CheckoutAtDawn.Core.Loc.T("hud.room") + " " + room + "\n";
                if (night.DeskGuest.Phase == CheckoutAtDawn.Guests.GuestPhase.WaitingForKey)
                {
                    lines += CheckoutAtDawn.Core.Loc.T("prompt.takeKey") + " " + room + "\n";
                }
                else
                {
                    lines += CheckoutAtDawn.Core.Loc.T("hint.checkin") + "\n";
                }
            }

            var guests = night.Guests;
            var order = new System.Collections.Generic.List<GuestActor>();
            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest != null && !string.IsNullOrEmpty(guest.ActiveRequest))
                {
                    order.Add(guest);
                }
            }

            order.Sort((a, b) => a.RequestRemaining.CompareTo(b.RequestRemaining));
            for (var i = 0; i < order.Count; i++)
            {
                var guest = order[i];
                var patience = guest.RequestMax <= 0f ? 0f : Mathf.Clamp01(guest.RequestRemaining / guest.RequestMax);
                lines += guest.RoomNumber + " " + guest.TypeId + ": " + CheckoutAtDawn.Core.Loc.ItemFor(guest.ActiveRequest) + "  " + Mathf.CeilToInt(guest.RequestRemaining) + "s  " + PatienceBar(patience) + "  " + CheckoutAtDawn.Core.Loc.T("hud.anger") + " " + Mathf.RoundToInt(guest.Anger.Anger) + "\n";
            }

            for (var i = 0; i < guests.Count; i++)
            {
                var guest = guests[i];
                if (guest != null && guest.Anger != null && guest.Anger.Rampaging)
                {
                    lines += guest.TypeId + " " + CheckoutAtDawn.Core.Loc.T("hud.rampage") + "\n";
                }
            }

            return lines;
        }
    }
}
