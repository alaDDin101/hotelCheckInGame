using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class NightRulesTests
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
        public void ConfigNumbersMatchDesignDocument()
        {
            Assert.AreEqual(480f, config.night.seconds);
            Assert.AreEqual(10, config.requests.tip);
            Assert.AreEqual(15, config.requests.fastTip);
            Assert.AreEqual(0.4f, config.requests.fastRemaining);
            Assert.AreEqual(20f, config.requests.firstDelay);
            CollectionAssert.AreEqual(new[] { 75f, 70f, 65f, 60f, 55f }, config.requests.patience);
            Assert.AreEqual(30, config.money.roomFee);
            Assert.AreEqual(25, config.money.damage);
            Assert.AreEqual(20, config.money.knockdownFine);
            Assert.AreEqual(20, config.money.phone);
            Assert.AreEqual(2f, config.speeds.guest);
            Assert.AreEqual(1, config.vampire.night);
            CollectionAssert.AreEqual(new[] { "bloodJuice", "curtains" }, config.vampire.requests);
            CollectionAssert.AreEqual(new[] { "bandage", "pillow" }, config.mummy.requests);
            Assert.AreEqual(10f, config.items.steakCook);
            Assert.AreEqual(25f, config.items.steakBurn);
            Assert.AreEqual(3, config.items.maxInWorld);
            Assert.AreEqual(2f, config.items.curtainsHold);
            Assert.AreEqual(60f, config.shop.seconds);
            Assert.AreEqual(30, config.shop.tea);
        }

        [Test]
        public void ClockArrivalsAndDeskMatchDesignDocument()
        {
            var clock = new NightClock(config.night.seconds);
            Assert.AreEqual("22:00", clock.DisplayTime());
            clock.Tick(60f);
            Assert.AreEqual("23:00", clock.DisplayTime());
            clock.Tick(60f);
            Assert.AreEqual("00:00", clock.DisplayTime());
            clock.Tick(360f);
            Assert.AreEqual("06:00", clock.DisplayTime());
            Assert.IsTrue(clock.Finished);

            Assert.AreEqual(0f, ArrivalSchedule.ArrivalTime(0, 3, config.night.arrivalWindow));
            Assert.AreEqual(80f, ArrivalSchedule.ArrivalTime(1, 3, config.night.arrivalWindow));
            Assert.AreEqual(160f, ArrivalSchedule.ArrivalTime(2, 3, config.night.arrivalWindow));

            var occupied = new bool[8];
            Assert.AreEqual(101, DeskRules.LowestFreeRoom(occupied, 101, 108));
            occupied[0] = true;
            Assert.AreEqual(102, DeskRules.LowestFreeRoom(occupied, 101, 108));
            Assert.IsTrue(DeskRules.KeyMatches("key101", 101));
            Assert.IsFalse(DeskRules.KeyMatches("key102", 101));
            Assert.IsTrue(DeskRules.TimedOut(45f, config.desk.patience));
        }

        [Test]
        public void RequestTipsAndPatienceMatchDesignDocument()
        {
            Assert.AreEqual(75f, RequestRules.PatienceForNight(config.requests.patience, 1));
            Assert.AreEqual(55f, RequestRules.PatienceForNight(config.requests.patience, 5));
            Assert.AreEqual(15, RequestRules.TipFor(30f, 75f, config.requests.tip, config.requests.fastTip, config.requests.fastRemaining));
            Assert.AreEqual(10, RequestRules.TipFor(29f, 75f, config.requests.tip, config.requests.fastTip, config.requests.fastRemaining));
            Assert.IsFalse(RequestRules.CanStartRequest(450f, config.night.lastRequestAt, false));
            Assert.IsTrue(RequestRules.CanStartRequest(449f, config.night.lastRequestAt, false));
            Assert.IsFalse(RequestRules.CanStartRequest(10f, config.night.lastRequestAt, true));
        }

        [Test]
        public void SoloNightCanBeWonAndLost()
        {
            var numbers = new GameConfigNumbers
            {
                NightSeconds = config.night.seconds,
                DeskTip = config.desk.tip,
                RoomFee = config.money.roomFee,
                Rent = config.PlayersFor(1).rent[0]
            };

            var lost = NightSimulator.RunIdle(numbers);
            Assert.IsTrue(lost.Lost);
            Assert.AreEqual(0, lost.Wallet.Coins);

            var won = NightSimulator.RunSuccessfulCheckIns(numbers, 3, 0);
            Assert.IsTrue(won.WonNight);
            Assert.AreEqual(10, won.Wallet.Coins);
            Assert.AreEqual(120, won.Dawn.WalletBeforeRent);
        }

        [Test]
        public void CarefulSoloRunCanPayFiveNights()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.ApplyJson(GameConfig.ReadJsonText());
            var wallet = 0;
            var table = config.PlayersFor(1);
            for (var night = 1; night <= 5; night++)
            {
                var guests = table.guests[night - 1];
                wallet += guests * (config.desk.tip + config.money.roomFee + config.requests.tip);
                Assert.GreaterOrEqual(wallet, table.rent[night - 1]);
                wallet -= table.rent[night - 1];
            }

            Object.DestroyImmediate(config);
        }

        [Test]
        public void LobbyStartAndLocalizationMatchDesignDocument()
        {
            Assert.IsTrue(LobbyRules.CanStart(true, 1, 0));
            Assert.IsFalse(LobbyRules.CanStart(false, 2, 1));
            Assert.IsTrue(LobbyRules.CanStart(false, 2, 2));
            Assert.IsTrue(Loc.Has("lobby.start"));
            Assert.IsTrue(Loc.Has("menu.pad"));
            Assert.IsTrue(Loc.Has("settings.language"));
            Assert.AreEqual("cooked steak", Loc.ItemFor("cookedSteak"));
            Assert.AreEqual(Loc.T("card.insurance"), Loc.CardFor("insurance"));
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.ApplyJson(GameConfig.ReadJsonText());
            Assert.AreEqual(20f, config.voice.range);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void WalletNeverGoesBelowZero()
        {
            var wallet = new Wallet(0);
            Assert.IsFalse(wallet.TrySpend(10));
            Assert.AreEqual(0, wallet.Coins);
            wallet.Add(15);
            Assert.IsTrue(wallet.TrySpend(10));
            Assert.AreEqual(5, wallet.Coins);
        }
    }
}
