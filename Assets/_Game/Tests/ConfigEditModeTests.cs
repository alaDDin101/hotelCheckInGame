using CheckoutAtDawn.Core;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class ConfigEditModeTests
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
        public void NightAndDeskMatchDesignDocument()
        {
            Assert.AreEqual(480f, config.night.seconds);
            Assert.AreEqual(240f, config.night.arrivalWindow);
            Assert.AreEqual(450f, config.night.lastRequestAt);
            Assert.AreEqual(200f, config.night.eventAt);
            Assert.AreEqual(45f, config.desk.patience);
            Assert.AreEqual(10, config.desk.tip);
            Assert.AreEqual(2f, config.desk.checkInHold);
        }

        [Test]
        public void PlayerCountTablesMatchDesignDocument()
        {
            CollectionAssert.AreEqual(new[] { 3, 4, 4, 5, 5 }, config.PlayersFor(1).guests);
            CollectionAssert.AreEqual(new[] { 110, 160, 180, 230, 240 }, config.PlayersFor(1).rent);
            Assert.AreEqual(110f, config.PlayersFor(1).cooldown);

            CollectionAssert.AreEqual(new[] { 4, 5, 5, 6, 6 }, config.PlayersFor(2).guests);
            CollectionAssert.AreEqual(new[] { 170, 230, 260, 340, 360 }, config.PlayersFor(2).rent);
            Assert.AreEqual(70f, config.PlayersFor(2).cooldown);

            CollectionAssert.AreEqual(new[] { 5, 6, 6, 7, 7 }, config.PlayersFor(3).guests);
            CollectionAssert.AreEqual(new[] { 230, 310, 340, 430, 460 }, config.PlayersFor(3).rent);
            Assert.AreEqual(55f, config.PlayersFor(3).cooldown);

            CollectionAssert.AreEqual(new[] { 6, 7, 7, 8, 8 }, config.PlayersFor(4).guests);
            CollectionAssert.AreEqual(new[] { 300, 390, 430, 520, 570 }, config.PlayersFor(4).rent);
            Assert.AreEqual(45f, config.PlayersFor(4).cooldown);
        }

        [Test]
        public void MovementNoiseAndAngerMatchDesignDocument()
        {
            Assert.AreEqual(3.5f, config.speeds.walk);
            Assert.AreEqual(5.5f, config.speeds.sprint);
            Assert.AreEqual(1.8f, config.speeds.crouch);
            Assert.AreEqual(3f, config.noise.whisper);
            Assert.AreEqual(8f, config.noise.talk);
            Assert.AreEqual(20f, config.noise.shout);
            Assert.AreEqual(0.5f, config.noise.doorFactor);
            Assert.AreEqual(100f, config.anger.max);
            Assert.AreEqual(2f, config.anger.decay);
            Assert.AreEqual(-20f, config.anger.onDone);
            Assert.AreEqual(50f, config.anger.onExpired);
            Assert.AreEqual(1.6f, config.player.eyeHeight);
            Assert.AreEqual(80f, config.player.fov);
            Assert.AreEqual(2.2f, config.player.interactRange);
            Assert.AreEqual(20f, config.player.staminaDrain);
        }

        [Test]
        public void HotelLayoutContainsEveryDesignArea()
        {
            Assert.AreEqual(20, HotelLayout.Areas.Length);
            Assert.AreEqual(3.5f, config.hotel.floorGap);
            Assert.AreEqual(1.4f, config.hotel.doorWidth);
            Assert.AreEqual("staff", HotelLayout.GetArea("staff").Id);
            Assert.AreEqual("room101", HotelLayout.GetArea("room101").Id);
            Assert.IsTrue(HotelLayout.RequiredItemIds.Length >= 18);
        }
    }
}
