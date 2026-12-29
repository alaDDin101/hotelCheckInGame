using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;

using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class RunRulesTests
    {
        GameConfig config;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.ApplyJson(GameConfig.ReadJsonText());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
        }

        [Test]
        public void ShopCardsAndRunNumbersMatchDesignDocument()
        {
            Assert.AreEqual(60f, config.shop.seconds);
            Assert.AreEqual(30, config.shop.tea);
            Assert.AreEqual(25, config.shop.dndSign);
            Assert.AreEqual(80, config.shop.softShoes);
            Assert.AreEqual(90, config.shop.espresso);
            Assert.AreEqual(100, config.shop.masterKey);
            Assert.AreEqual(120, config.shop.belt);
            Assert.AreEqual(150, config.shop.paddedDoors);
            Assert.AreEqual(3, config.shop.teaMax);
            Assert.AreEqual(60f, config.shop.dndSeconds);
            Assert.AreEqual(22f, config.shop.espressoRegen);
            Assert.AreEqual(3f, config.shop.softShoeSprint);
            Assert.AreEqual(1.25f, config.cards.generousTipMult);
            Assert.AreEqual(1.25f, config.cards.generousAngerMult);
            Assert.AreEqual(10f, config.cards.nightOwlsPatienceAdd);
            Assert.AreEqual(-8, config.cards.nightOwlsRoomFeeAdd);
            Assert.AreEqual(6.2f, config.cards.energySprint);
            Assert.AreEqual(25f, config.cards.energyDrain);
            Assert.AreEqual(0.5f, config.cards.carpetsStepDropMult);
            Assert.AreEqual(3.2f, config.cards.carpetsWalk);
            Assert.AreEqual(20, config.cards.expressDeskTip);
            Assert.AreEqual(25f, config.cards.expressDeskPatience);
            Assert.AreEqual(5, config.cards.fullHouseRoomFeeAdd);
            Assert.AreEqual(1, config.cards.fullHouseGuestAdd);
            Assert.AreEqual(8, config.cards.fullHouseGuestMax);
            Assert.AreEqual(4f, config.cards.calmDecay);
            Assert.AreEqual(8, config.cards.calmTip);
            Assert.AreEqual(12, config.cards.calmFastTip);
            Assert.AreEqual(0, config.cards.insuranceDamage);
            Assert.AreEqual(30f, config.cards.insuranceRampageSeconds);
            Assert.AreEqual(15f, config.run.voteSeconds);
            Assert.AreEqual(4f, config.run.fuseHold);
            Assert.AreEqual(60f, config.run.blackoutSeconds);
            Assert.AreEqual(15f, config.run.phoneRing);
            Assert.AreEqual(2f, config.run.phoneHold);
            Assert.AreEqual(20, config.money.phone);
        }

        [Test]
        public void LobbyCardsShopEventsAndStarsMatchDesignDocument()
        {
            var code = LobbyRules.MakeCode(12);
            Assert.AreEqual(6, code.Length);
            Assert.IsTrue(LobbyRules.IsValidCode(code));
            Assert.IsFalse(LobbyRules.IsValidCode("BAD"));
            Assert.IsTrue(LobbyRules.CanJoin(false));
            Assert.IsFalse(LobbyRules.CanJoin(true));

            var offer = CardRules.Offer(new string[0], 4);
            Assert.AreEqual(3, offer.Length);
            Assert.AreNotEqual(offer[0], offer[1]);
            var votes = new[] { 1, 1, 0 };
            Assert.AreEqual(offer[1], CardRules.ResolveVote(offer, votes, 1));

            Assert.IsTrue(ShopRules.CanBuy(30, config.shop.tea, 1));
            Assert.IsFalse(ShopRules.CanBuy(10, config.shop.tea, 1));
            Assert.IsFalse(EventRules.ShouldFire(1, 200f, config.night.eventAt, false));
            Assert.IsTrue(EventRules.ShouldFire(2, 200f, config.night.eventAt, false));
            Assert.AreEqual(EventRules.Blackout, EventRules.Choose(2));
            Assert.AreEqual(EventRules.Phone, EventRules.Choose(3));
            Assert.AreEqual(1, RunRules.StarsForNight(true, false));
            Assert.AreEqual(3, RunRules.StarsForNight(true, true));
            Assert.AreEqual(7, 5 * RunRules.StarsForNight(true, false) + 2);
            Assert.AreEqual(2, RunRules.LastNight(true));
            Assert.AreEqual(5, RunRules.LastNight(false));
            Assert.IsFalse(RunRules.DemoAllowsNight(true, 3));
            Assert.IsTrue(TutorialRules.ShowOnNight(1));
            Assert.AreEqual(TutorialRules.Voice, TutorialRules.NextHint(true, true, true, true, false));
            Assert.AreEqual(3f, config.player.pingSeconds);
            Assert.AreEqual(0.5f, config.player.throwStagger);
            Assert.AreEqual(30f, config.knockdown.teamRespawn);
            Assert.AreEqual(3f, config.run.reviveHold);
        }
    }
}
