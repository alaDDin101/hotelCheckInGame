using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Net;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class PendingSlotTests
    {
        GameConfig config;
        GameObject authorityObject;
        NightAuthority authority;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.ApplyJson(GameConfig.ReadJsonText());
        }

        [TearDown]
        public void TearDown()
        {
            if (authorityObject != null)
            {
                Object.DestroyImmediate(authorityObject);
            }

            if (NightAuthority.Instance == authority)
            {
                typeof(NightAuthority).GetProperty("Instance").SetValue(null, null);
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void TwoSendersDoNotOverwriteVotesBuysOrReady()
        {
            var queue = new PendingRunQueue();
            Assert.IsTrue(queue.Accept(1, "vote:0", "cards"));
            Assert.IsTrue(queue.Accept(2, "vote:2", "cards"));
            Assert.AreEqual(2, queue.VoteCount);

            int firstVote;
            int secondVote;
            Assert.IsTrue(queue.TryDequeueVote(out firstVote));
            Assert.IsTrue(queue.TryDequeueVote(out secondVote));
            Assert.AreEqual(0, firstVote);
            Assert.AreEqual(2, secondVote);
            Assert.IsFalse(queue.TryDequeueVote(out firstVote));

            Assert.IsTrue(queue.Accept(1, "buy:tea", "shop"));
            Assert.IsTrue(queue.Accept(2, "buy:belt", "shop"));
            Assert.AreEqual(2, queue.BuyCount);

            string firstBuy;
            string secondBuy;
            Assert.IsTrue(queue.TryDequeueBuy(out firstBuy));
            Assert.IsTrue(queue.TryDequeueBuy(out secondBuy));
            Assert.AreEqual("tea", firstBuy);
            Assert.AreEqual("belt", secondBuy);
            Assert.IsFalse(queue.TryDequeueBuy(out firstBuy));

            Assert.IsTrue(queue.Accept(1, "ready", "shop"));
            Assert.IsTrue(queue.Accept(2, "ready", "shop"));
            Assert.AreEqual(2, queue.ReadyCount);
            Assert.IsTrue(queue.ConsumeReady());
            Assert.AreEqual(0, queue.ReadyCount);
        }

        [Test]
        public void StaleBuyIsRejectedOutsideShop()
        {
            var queue = new PendingRunQueue();
            Assert.IsFalse(queue.Accept(1, "buy:tea", "cards"));
            Assert.IsFalse(queue.Accept(2, "buy:belt", "night"));
            Assert.IsFalse(queue.Accept(1, "buy:tea", "dawn"));
            Assert.AreEqual(0, queue.BuyCount);

            string item;
            Assert.IsFalse(queue.TryDequeueBuy(out item));

            Assert.IsTrue(queue.Accept(1, "buy:tea", "shop"));
            Assert.AreEqual(1, queue.BuyCount);
            queue.DropForPhase("night");
            Assert.AreEqual(0, queue.BuyCount);
            Assert.IsFalse(queue.TryDequeueBuy(out item));
        }

        [Test]
        public void AuthorityKeepsBothSendersAndRejectsAStaleBuy()
        {
            BootAuthority();
            authority.PublishRun("cards", "a\nb\nc", "0,0,0", 8f);
            Assert.IsTrue(authority.ApplyRunCommand(11, "vote:1"));
            Assert.IsTrue(authority.ApplyRunCommand(22, "vote:0"));
            Assert.AreEqual(2, authority.PendingVoteCount);

            int vote;
            Assert.IsTrue(authority.TryDequeueVote(out vote));
            Assert.AreEqual(1, vote);
            Assert.IsTrue(authority.TryDequeueVote(out vote));
            Assert.AreEqual(0, vote);

            authority.PublishRun("shop", string.Empty, "0,0,0", 20f);
            Assert.IsTrue(authority.ApplyRunCommand(11, "buy:tea"));
            Assert.IsTrue(authority.ApplyRunCommand(22, "buy:espresso"));
            Assert.AreEqual(2, authority.PendingBuyCount);

            string item;
            Assert.IsTrue(authority.TryDequeueBuy(out item));
            Assert.AreEqual("tea", item);
            Assert.IsTrue(authority.TryDequeueBuy(out item));
            Assert.AreEqual("espresso", item);

            authority.PublishRun("cards", "a\nb\nc", "0,0,0", 8f);
            Assert.IsFalse(authority.ApplyRunCommand(11, "buy:tea"));
            Assert.AreEqual(0, authority.PendingBuyCount);
        }

        [Test]
        public void AtomicWalletRejectsTheSecondSpendWhenFundsAreGone()
        {
            var wallet = config.shop.tea;
            Assert.IsTrue(ShopRules.TryBuy(ref wallet, config.shop.tea, 1));
            Assert.AreEqual(0, wallet);
            Assert.IsFalse(ShopRules.TryBuy(ref wallet, config.shop.tea, 1));
            Assert.AreEqual(0, wallet);
        }

        void BootAuthority()
        {
            authorityObject = new GameObject("NightAuthority");
            authority = authorityObject.AddComponent<NightAuthority>();
            typeof(NightAuthority).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(authority, null);
        }
    }
}
