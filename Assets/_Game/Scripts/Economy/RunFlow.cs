using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CheckoutAtDawn.Economy
{
    public sealed class RunFlow : MonoBehaviour
    {
        public static RunFlow Instance { get; private set; }
        public string Phase { get { return phase; } }

        Text panel;
        string phase = "night";
        float voteTimer;
        int[] votes = new int[3];
        int shopCursor;
        float shopLeft;
        bool shopArmed;
        readonly string[] shopIds = { "tea", "dndSign", "softShoes", "espresso", "masterKey", "belt", "paddedDoors" };

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var go = new GameObject("RunPanel");
            go.transform.SetParent(canvas.transform, false);
            panel = go.AddComponent<Text>();
            CheckoutAtDawn.UI.UiFonts.Apply(panel, false);
            panel.fontSize = 22;
            panel.color = new Color(1f, 0.96f, 0.88f);
            panel.alignment = TextAnchor.MiddleCenter;
            var rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 520f);
            panel.text = string.Empty;
        }

        void Update()
        {
            var night = NightDirector.Instance;
            var session = RunSession.Ensure();
            if (night == null || panel == null)
            {
                return;
            }

            var authority = CheckoutAtDawn.Net.NightAuthority.Instance;
            if (session.Mode == SessionMode.Client)
            {
                DrawClient(night, session, authority);
                return;
            }

            if (authority != null)
            {
                authority.PublishRun(phase, OfferText(session), votes[0] + "," + votes[1] + "," + votes[2], phase == "shop" ? shopLeft : voteTimer);
            }

            ConsumeRemote(session);

            if (phase == "night")
            {
                if (night.NightOver)
                {
                    phase = "dawn";
                }
                else if (!string.IsNullOrEmpty(night.ActiveEvent))
                {
                    panel.text = night.ActiveEvent == EventRules.Blackout
                        ? Loc.T("event.blackout")
                        : Loc.T("event.phone");
                }
                else
                {
                    panel.text = string.Empty;
                }

                return;
            }

            if (phase == "dawn")
            {
                var dawn = night.LastDawn;
                var report = night.ResultText;
                if (dawn != null)
                {
                    report = "Dawn report\nFees " + dawn.RoomFees + "\nWallet " + dawn.WalletBeforeRent + "\nRent " + dawn.Rent + "\n" + (dawn.PaidRent ? "Rent paid" : "Rent missed");
                }

                if (night.LastDawn != null && night.LastDawn.Failed)
                {
                    panel.text = night.ResultText + "\n" + Loc.T("dawn.retry");
                    if (PressedContinue() || remoteContinue)
                    {
                        remoteContinue = false;
                        CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastScene("Hotel");
                        SceneManager.LoadScene("Hotel");
                    }

                    return;
                }

                panel.text = DawnReport(night, session) + "\n" + Loc.T("dawn.continue");
                if (PressedContinue() || remoteContinue)
                {
                    remoteContinue = false;
                    if (night.LastDawn == null || !night.LastDawn.PaidRent || session.NightIndex >= session.LastNight)
                    {
                        phase = "result";
                    }
                    else
                    {
                        session.CardOffer = CardRules.Offer(session.Cards.ToArray(), RunSeedRules.CardSeed(session.RunSeed, session.NightIndex, session.Wallet));
                        votes = new int[3];
                        voteTimer = GameConfig.Current.run.voteSeconds;
                        phase = "cards";
                    }
                }

                return;
            }

            if (phase == "cards")
            {
                voteTimer -= Time.deltaTime;
                panel.text = CardText(session, votes, voteTimer) + "\n" + Loc.T("cards.help");
                VoteKeys();
                if (voteTimer <= 0f || PressedContinue() || remoteContinue)
                {
                    remoteContinue = false;
                    var winner = CardRules.ResolveVote(session.CardOffer, votes, FirstVote());
                    if (!string.IsNullOrEmpty(winner) && !session.Cards.Contains(winner))
                    {
                        session.Cards.Add(winner);
                    }

                    phase = "shop";
                    shopCursor = 0;
                    shopLeft = GameConfig.Current.shop.seconds;
                    shopArmed = true;
                }

                return;
            }

            if (phase == "shop")
            {
                shopLeft -= Time.deltaTime;
                panel.text = ShopText(session) + "\n" + Mathf.CeilToInt(shopLeft) + "s\n" + Loc.T("shop.help");
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.leftArrowKey.wasPressedThisFrame) shopCursor = (shopCursor + shopIds.Length - 1) % shopIds.Length;
                    if (keyboard.rightArrowKey.wasPressedThisFrame) shopCursor = (shopCursor + 1) % shopIds.Length;
                    if (keyboard.eKey.wasPressedThisFrame) Buy(session, shopIds[shopCursor]);
                    if (keyboard.digit1Key.wasPressedThisFrame) Buy(session, shopIds[0]);
                    if (keyboard.digit2Key.wasPressedThisFrame) Buy(session, shopIds[1]);
                    if (keyboard.digit3Key.wasPressedThisFrame) Buy(session, shopIds[2]);
                    if (keyboard.digit4Key.wasPressedThisFrame) Buy(session, shopIds[3]);
                    if (keyboard.digit5Key.wasPressedThisFrame) Buy(session, shopIds[4]);
                    if (keyboard.digit6Key.wasPressedThisFrame) Buy(session, shopIds[5]);
                    if (keyboard.digit7Key.wasPressedThisFrame) Buy(session, shopIds[6]);
                }

                if (CheckoutAtDawn.UI.PadInput.Left) shopCursor = (shopCursor + shopIds.Length - 1) % shopIds.Length;
                if (CheckoutAtDawn.UI.PadInput.Right) shopCursor = (shopCursor + 1) % shopIds.Length;
                if (CheckoutAtDawn.UI.PadInput.West) Buy(session, shopIds[shopCursor]);

                if (PressedContinue() || remoteContinue || shopLeft <= 0f)
                {
                    remoteContinue = false;
                    session.NightIndex++;
                    CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastScene("Hotel");
                    SceneManager.LoadScene("Hotel");
                }

                return;
            }

            panel.text = (night.LastDawn != null && night.LastDawn.PaidRent ? Loc.T("result.win") : Loc.T("result.lose")) + "\n" + Loc.T("result.starsRun") + " " + session.Stars + "\n" + Loc.T("result.starsTotal") + " " + SaveStore.Load().stars + "\n" + Loc.T("result.again") + "\n" + Loc.T("result.menu");
            var resultKeys = UnityEngine.InputSystem.Keyboard.current;
            if ((resultKeys != null && resultKeys.mKey.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Back)
            {
                session.ResetRun();
                CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastScene("Menu");
                CheckoutAtDawn.Net.GameNetwork.LeaveSession = true;
                SceneManager.LoadScene("Menu");
                return;
            }

            if (PressedContinue() || remoteContinue)
            {
                remoteContinue = false;
                session.PlayAgain();
                CheckoutAtDawn.Net.NightAuthority.Instance?.BroadcastScene("Hotel");
                SceneManager.LoadScene("Hotel");
            }
        }

        public void PilotAdvance()
        {
            remoteContinue = true;
        }

        void ConsumeRemote(RunSession session)
        {
            var authority = CheckoutAtDawn.Net.NightAuthority.Instance;
            if (authority == null)
            {
                return;
            }

            authority.DropStalePending(phase);

            if (phase == "cards")
            {
                int vote;
                while (authority.TryDequeueVote(out vote))
                {
                    if (vote >= 0 && vote < votes.Length)
                    {
                        votes[vote]++;
                    }
                }
            }

            if (phase == "shop")
            {
                string item;
                while (authority.TryDequeueBuy(out item))
                {
                    Buy(session, item);
                }
            }

            var remoteReady = phase == "shop" && authority.ConsumeReady();
            if (authority.PendingContinue || remoteReady)
            {
                authority.PendingContinue = false;
                remoteContinue = true;
            }

            if (phase == "result" && authority.PendingMenu)
            {
                authority.PendingMenu = false;
                session.ResetRun();
                authority.BroadcastScene("Menu");
                CheckoutAtDawn.Net.GameNetwork.LeaveSession = true;
                SceneManager.LoadScene("Menu");
            }
        }

        bool remoteContinue;

        void DrawClient(NightDirector night, RunSession session, CheckoutAtDawn.Net.NightAuthority authority)
        {
            var remotePhase = authority != null ? authority.RunPhase : "night";
            if (remotePhase == "night")
            {
                if (night.NightOver)
                {
                    panel.text = night.ResultText + "\n" + Loc.T("dawn.continue");
                    if (PressedContinue())
                    {
                        authority?.RequestRun("continue");
                    }
                }
                else if (!string.IsNullOrEmpty(night.ActiveEvent))
                {
                    panel.text = night.ActiveEvent == EventRules.Blackout
                        ? Loc.T("event.blackout")
                        : Loc.T("event.phone");
                }
                else
                {
                    panel.text = string.Empty;
                }

                return;
            }

            if (remotePhase == "dawn")
            {
                if (night.LastDawn != null && night.LastDawn.Failed)
                {
                    panel.text = night.ResultText + "\n" + Loc.T("dawn.retry");
                }
                else
                {
                    panel.text = DawnReport(night, session) + "\n" + Loc.T("dawn.continue");
                }

                if (PressedContinue()) authority?.RequestRun("continue");
                return;
            }

            if (remotePhase == "cards")
            {
                panel.text = Loc.T("cards.title") + "\n" + ClientCards(authority) + "\n" + Loc.T("cards.help");
                var voteKeys = UnityEngine.InputSystem.Keyboard.current;
                if (voteKeys != null && authority != null)
                {
                    if (voteKeys.digit1Key.wasPressedThisFrame) authority.RequestRun("vote:0");
                    if (voteKeys.digit2Key.wasPressedThisFrame) authority.RequestRun("vote:1");
                    if (voteKeys.digit3Key.wasPressedThisFrame) authority.RequestRun("vote:2");
                }

                if (authority != null)
                {
                    if (CheckoutAtDawn.UI.PadInput.Left) authority.RequestRun("vote:0");
                    if (CheckoutAtDawn.UI.PadInput.Up) authority.RequestRun("vote:1");
                    if (CheckoutAtDawn.UI.PadInput.Right) authority.RequestRun("vote:2");
                }

                if (PressedContinue()) authority?.RequestRun("continue");
                return;
            }

            if (remotePhase == "shop")
            {
                panel.text = ClientShopText(session);
                var buyKeys = UnityEngine.InputSystem.Keyboard.current;
                if (authority != null)
                {
                    if (buyKeys != null && buyKeys.digit1Key.wasPressedThisFrame) authority.RequestRun("buy:tea");
                    if (buyKeys != null && buyKeys.digit2Key.wasPressedThisFrame) authority.RequestRun("buy:dndSign");
                    if (buyKeys != null && buyKeys.digit3Key.wasPressedThisFrame) authority.RequestRun("buy:softShoes");
                    if (buyKeys != null && buyKeys.digit4Key.wasPressedThisFrame) authority.RequestRun("buy:espresso");
                    if (buyKeys != null && buyKeys.digit5Key.wasPressedThisFrame) authority.RequestRun("buy:masterKey");
                    if (buyKeys != null && buyKeys.digit6Key.wasPressedThisFrame) authority.RequestRun("buy:belt");
                    if (buyKeys != null && buyKeys.digit7Key.wasPressedThisFrame) authority.RequestRun("buy:paddedDoors");
                    if (CheckoutAtDawn.UI.PadInput.Left) shopCursor = (shopCursor + shopIds.Length - 1) % shopIds.Length;
                    if (CheckoutAtDawn.UI.PadInput.Right) shopCursor = (shopCursor + 1) % shopIds.Length;
                    if (CheckoutAtDawn.UI.PadInput.West) authority.RequestRun("buy:" + shopIds[shopCursor]);
                }

                if (PressedContinue()) authority?.RequestRun("ready");
                return;
            }

            panel.text = (night.LastDawn != null && night.LastDawn.PaidRent ? Loc.T("result.win") : Loc.T("result.lose")) + "\n" + Loc.T("dawn.stars") + " " + session.Stars + "\n" + Loc.T("result.again") + "\n" + Loc.T("result.menu");
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if ((keyboard != null && keyboard.mKey.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Back)
            {
                authority?.RequestRun("menu");
            }

            if (PressedContinue())
            {
                authority?.RequestRun("again");
            }
        }

        static string DawnReport(NightDirector night, RunSession session)
        {
            var dawn = night.LastDawn;
            var report = night.ResultText;
            if (dawn != null)
            {
                report = Loc.T("dawn.title") + "\n" + Loc.T("dawn.fees") + " " + dawn.RoomFees + "\n" + Loc.T("dawn.tips") + " " + night.TipsEarned + "\n" + Loc.T("dawn.damages") + " " + night.DamagesPaid + "\n" + Loc.T("dawn.wallet") + " " + dawn.WalletBeforeRent + "\n" + Loc.T("dawn.rent") + " " + dawn.Rent + "\n" + (dawn.PaidRent ? Loc.T("dawn.paid") : Loc.T("dawn.missed"));
            }

            var funny = night.Rampages > 0
                ? Loc.T("dawn.funnyRampage") + " " + night.Rampages
                : Loc.T("dawn.funnyAnger") + " " + Mathf.RoundToInt(night.HighestAnger);
            return report + "\n" + funny + "\n" + Loc.T("dawn.stars") + " " + session.Stars + "\n" + Loc.T("dawn.knockdowns") + " " + night.Knockdowns;
        }

        static string OfferText(RunSession session)
        {
            if (session.CardOffer == null || session.CardOffer.Length == 0)
            {
                return string.Empty;
            }

            return string.Join("\n", session.CardOffer);
        }

        static bool PressedContinue()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return (keyboard != null && keyboard.enterKey.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Confirm;
        }

        void VoteKeys()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if ((keyboard != null && keyboard.digit1Key.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Left) votes[0]++;
            if (((keyboard != null && keyboard.digit2Key.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Up) && votes.Length > 1) votes[1]++;
            if (((keyboard != null && keyboard.digit3Key.wasPressedThisFrame) || CheckoutAtDawn.UI.PadInput.Right) && votes.Length > 2) votes[2]++;
        }

        int FirstVote()
        {
            for (var i = 0; i < votes.Length; i++)
            {
                if (votes[i] > 0) return i;
            }

            return 0;
        }

        static string CardText(RunSession session, int[] votes, float timer)
        {
            var text = Loc.T("cards.title") + "  " + Mathf.CeilToInt(timer) + "s\n";
            for (var i = 0; i < session.CardOffer.Length; i++)
            {
                var count = votes != null && i < votes.Length ? votes[i] : 0;
                text += (i + 1) + ". " + Loc.CardFor(session.CardOffer[i]) + "  " + count + " " + Loc.T("cards.votes") + "\n";
            }

            return text;
        }

        static string ClientCards(CheckoutAtDawn.Net.NightAuthority authority)
        {
            if (authority == null || string.IsNullOrEmpty(authority.CardOffer))
            {
                return string.Empty;
            }

            var ids = authority.CardOffer.Split('\n');
            var text = string.Empty;
            for (var i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrEmpty(ids[i])) continue;
                text += (i + 1) + ". " + Loc.CardFor(ids[i]) + "\n";
            }

            return text;
        }

        string ShopText(RunSession session)
        {
            var text = Loc.T("shop.title") + "  " + Loc.T("shop.wallet") + " " + session.Wallet + "\n";
            for (var i = 0; i < shopIds.Length; i++)
            {
                var mark = i == shopCursor ? "> " : "  ";
                var owned = shopIds[i] != "tea" && shopIds[i] != "dndSign" && Owned(session, shopIds[i]) ? "  " + Loc.T("shop.owned") : string.Empty;
                text += mark + (i + 1) + " " + Loc.ItemFor(shopIds[i]) + "  " + Price(shopIds[i]) + owned + "\n";
            }

            return text + Loc.T("shop.teaStock") + " " + session.TeaStock;
        }

        static string ClientShopText(RunSession session)
        {
            return Loc.T("shop.title") + "  " + Loc.T("shop.wallet") + " " + session.Wallet
                + "\n1 " + Loc.ItemFor("tea") + " " + Price("tea")
                + "   2 " + Loc.ItemFor("dndSign") + " " + Price("dndSign")
                + "   3 " + Loc.ItemFor("softShoes") + " " + Price("softShoes")
                + "\n4 " + Loc.ItemFor("espresso") + " " + Price("espresso")
                + "   5 " + Loc.ItemFor("masterKey") + " " + Price("masterKey")
                + "\n6 " + Loc.ItemFor("belt") + " " + Price("belt")
                + "   7 " + Loc.ItemFor("paddedDoors") + " " + Price("paddedDoors")
                + "\n" + Loc.T("shop.teaStock") + " " + session.TeaStock
                + "\n" + Loc.T("shop.ready");
        }

        static int Price(string id)
        {
            var shop = GameConfig.Current.shop;
            switch (id)
            {
                case "tea": return shop.tea;
                case "dndSign": return shop.dndSign;
                case "softShoes": return shop.softShoes;
                case "espresso": return shop.espresso;
                case "masterKey": return shop.masterKey;
                case "belt": return shop.belt;
                default: return shop.paddedDoors;
            }
        }

        static void Buy(RunSession session, string id)
        {
            var price = Price(id);
            var stock = id == "tea" ? GameConfig.Current.shop.teaMax - session.TeaStock : Owned(session, id) ? 0 : 1;
            if (id == "dndSign") stock = 1;
            var wallet = session.Wallet;
            if (!ShopRules.TryBuy(ref wallet, price, stock))
            {
                return;
            }

            session.Wallet = wallet;
            if (id == "tea") session.TeaStock++;
            else if (id == "dndSign") session.DndSigns++;
            else if (id == "softShoes") session.SoftShoes = true;
            else if (id == "espresso") session.Espresso = true;
            else if (id == "masterKey") session.MasterKey = true;
            else if (id == "belt") session.Belt = true;
            else if (id == "paddedDoors") session.PaddedDoors = true;
        }

        static bool Owned(RunSession session, string id)
        {
            if (id == "softShoes") return session.SoftShoes;
            if (id == "espresso") return session.Espresso;
            if (id == "masterKey") return session.MasterKey;
            if (id == "belt") return session.Belt;
            if (id == "paddedDoors") return session.PaddedDoors;
            return false;
        }
    }
}
