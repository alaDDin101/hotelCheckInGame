using System.Collections.Generic;

namespace CheckoutAtDawn.Core
{
    public static class Loc
    {
        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "boot.title", "Checkout at Dawn" },
            { "menu.title", "Checkout at Dawn" },
            { "menu.solo", "1  Solo" },
            { "menu.host", "2  Host" },
            { "menu.join", "3  Join" },
            { "menu.demo", "4  Solo demo nights 1-2" },
            { "menu.settings", "5  Settings" },
            { "menu.quit", "6  Quit" },
            { "menu.pad", "Arrows choose    Enter confirm    1-6 jump" },
            { "menu.joinPrompt", "Join code" },
            { "menu.back", "Esc back" },
            { "menu.friendsNone", "No friend lobbies yet" },
            { "menu.friends", "Friend lobbies" },
            { "menu.joinHelp", "Enter to join    Esc back" },
            { "menu.joining", "Joining" },
            { "lobby.solo", "Solo lobby" },
            { "lobby.code", "Lobby" },
            { "lobby.players", "Players" },
            { "lobby.you", "You" },
            { "lobby.ready", "ready" },
            { "lobby.notReady", "not ready" },
            { "lobby.readyKey", "R / X ready" },
            { "lobby.mic", "M / Y mic test" },
            { "lobby.invite", "I invite" },
            { "lobby.start", "Enter / A  start night" },
            { "lobby.waitReady", "Waiting for every player to ready" },
            { "lobby.leave", "Esc leave" },
            { "lobby.inviteSteam", "Steam invite opened" },
            { "lobby.inviteOffline", "Share the lobby code. Steam invite needs Steam." },
            { "lobby.spacewar", "Steam AppId 480 is Spacewar. Public lobbies are shared. A real AppId is required before external tests." },
            { "intro.night", "Night" },
            { "intro.guests", "guests" },
            { "intro.rent", "rent" },
            { "hud.stamina", "Stamina" },
            { "hud.hand", "Hand" },
            { "hud.empty", "empty" },
            { "hud.voice", "Voice" },
            { "hud.silence", "silence" },
            { "hud.desk", "Desk" },
            { "hud.room", "room" },
            { "hud.anger", "anger" },
            { "hud.rampage", "rampage" },
            { "prompt.take", "E: Take" },
            { "prompt.ledgerIdle", "Ledger: no guest waiting" },
            { "prompt.checkin", "Hold E: Check in" },
            { "prompt.takeKey", "Take room key" },
            { "prompt.toRoom", "to room" },
            { "prompt.openDoor", "E: Open door" },
            { "prompt.closeDoor", "E: Close door" },
            { "prompt.fuse", "E: Reset fuse" },
            { "prompt.fuseIdle", "Fuse box" },
            { "prompt.phone", "E: Answer phone" },
            { "prompt.phoneIdle", "Phone" },
            { "prompt.curtains", "E: Close curtains" },
            { "prompt.curtainsClosed", "Curtains closed" },
            { "event.blackout", "Blackout. Hold E on the staff room fuse box." },
            { "event.phone", "Phone ringing. Hold E on the desk phone." },
            { "event.blackoutSub", "Blackout" },
            { "event.phoneSub", "Phone ringing" },
            { "dawn.title", "Dawn report" },
            { "dawn.fees", "Fees" },
            { "dawn.tips", "Tips" },
            { "dawn.damages", "Damages" },
            { "dawn.wallet", "Wallet" },
            { "dawn.rent", "Rent" },
            { "dawn.paid", "Rent paid" },
            { "dawn.missed", "Rent missed" },
            { "dawn.funnyRampage", "Funniest: rampages" },
            { "dawn.funnyAnger", "Funniest: peak anger" },
            { "dawn.stars", "Stars" },
            { "dawn.knockdowns", "Knockdowns" },
            { "dawn.continue", "Enter: continue" },
            { "dawn.retry", "Enter: retry this night" },
            { "dawn.failed", "Night failed. Retry this night." },
            { "cards.title", "Night card" },
            { "cards.help", "1 2 3 vote    Enter confirms" },
            { "cards.votes", "votes" },
            { "shop.title", "Shop" },
            { "shop.wallet", "wallet" },
            { "shop.teaStock", "Tea stock" },
            { "shop.help", "Left/Right or 1-7 buy   Enter ready" },
            { "shop.owned", "owned" },
            { "shop.ready", "Enter ready" },
            { "result.win", "Run won." },
            { "result.lose", "Run lost." },
            { "result.starsRun", "Stars this run" },
            { "result.starsTotal", "Stars total" },
            { "result.again", "Enter: play again" },
            { "result.menu", "M: menu" },
            { "hint.checkin", "Hold E on the desk or guest, take the key, give it to the guest." },
            { "hint.take", "Hold E to take an item." },
            { "hint.deliver", "Look at the guest and press E to deliver." },
            { "hint.rule", "Each guest has one rule. The ring over their head is anger." },
            { "hint.voice", "Voice angers guests. Z whisper, X talk, C shout. Hold V for push-to-talk." },
            { "pause.title", "Paused" },
            { "pause.resume", "Esc resume" },
            { "pause.settings", "S settings" },
            { "pause.rules", "R rule book" },
            { "pause.leave", "L leave" },
            { "downed", "Downed" },
            { "settings.title", "Settings" },
            { "settings.pages", "1 Video  2 Audio  3 Mic  4 Controls  5 Access  6 Language" },
            { "settings.language", "Language English" },
            { "settings.back", "Esc back" },
            { "rule.vampire", "Vampire: do not shine the flashlight on him." },
            { "rule.mummy", "Mummy: any noise that reaches him adds anger." },
            { "rule.werewolf", "Werewolf: do not sprint within 8 m in his sight." },
            { "rule.ghost", "Ghost: do not touch her." },
            { "card.generous", "Generous: tips x1.25. Anger gains x1.25." },
            { "card.nightOwls", "Night Owls: request patience +10 s. Room fee -8." },
            { "card.energy", "Energy Drinks: sprint 6.2 m/s. Drain 25 per second." },
            { "card.carpets", "Thick Carpets: step, landing and drop radius x0.5. Walk 3.2 m/s." },
            { "card.express", "Express Desk: check-in tip 20. Desk patience 25 s." },
            { "card.fullHouse", "Full House: room fee +5. +1 guest, at most 8." },
            { "card.calm", "Calm Music: anger falls 4 per second. Tips 8 and 12." },
            { "card.insurance", "Insurance: no damage cost. Rampage lasts 30 s." },
            { "item.tea", "Chamomile tea" },
            { "item.dndSign", "Do Not Disturb sign" },
            { "item.softShoes", "Soft shoes" },
            { "item.espresso", "Espresso machine" },
            { "item.masterKey", "Master key" },
            { "item.belt", "Bellhop belt" },
            { "item.paddedDoors", "Padded doors" },
            { "item.bloodJuice", "blood juice" },
            { "item.bandage", "bandage roll" },
            { "item.pillow", "pillow" },
            { "item.candle", "candle" },
            { "item.litCandle", "lit candle" },
            { "item.rawSteak", "raw steak" },
            { "item.cookedSteak", "cooked steak" },
            { "item.burntSteak", "burnt steak" },
            { "item.chewToy", "chew toy" },
            { "item.musicBox", "music box" },
            { "item.chamomileTea", "chamomile tea" },
            { "item.curtains", "curtains" },
            { "item.key", "room key" },
            { "prompt.stove", "E: Use stove" },
            { "prompt.cooking", "Cooking steak..." },
            { "prompt.cooked", "E: Take cooked steak" },
            { "prompt.burnt", "E: Take burnt steak" },
            { "guest.asks", "asks for" }
        };

        public static string T(string key)
        {
            string value;
            if (key != null && English.TryGetValue(key, out value))
            {
                return value;
            }

            return key;
        }

        public static bool Has(string key)
        {
            return key != null && English.ContainsKey(key);
        }

        public static string RuleFor(string guestId)
        {
            return T("rule." + guestId);
        }

        public static string CardFor(string cardId)
        {
            var key = "card." + cardId;
            return Has(key) ? T(key) : cardId;
        }

        public static string ItemFor(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return T("hud.empty");
            }

            if (itemId.StartsWith("key"))
            {
                return T("item.key") + " " + itemId.Substring(3);
            }

            var key = "item." + itemId;
            return Has(key) ? T(key) : itemId;
        }
    }
}
