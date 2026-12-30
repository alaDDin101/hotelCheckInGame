using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class NetAuthorityTests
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
        public void BadStateParseIsRejected()
        {
            float x;
            float y;
            float z;
            float yaw;
            float pitch;
            bool hasLook;
            Assert.IsFalse(NetRules.TryParseState(null, out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.IsFalse(NetRules.TryParseState("nope", out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.IsFalse(NetRules.TryParseState("1|2", out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.IsFalse(NetRules.TryParseState("a|0|0|0|0|silence|0", out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.IsTrue(NetRules.TryParseState("10.00|0.10|4.00|0|0|silence|0|90.0|0.0", out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.AreEqual(10f, x, 0.001f);
            Assert.IsTrue(hasLook);
        }

        [Test]
        public void NanAndImpossibleMovesAreRejected()
        {
            float x;
            float y;
            float z;
            float yaw;
            float pitch;
            bool hasLook;
            Assert.IsFalse(NetRules.TryParseState("NaN|0.10|4.00|0|0|silence|0", out x, out y, out z, out yaw, out pitch, out hasLook));
            Assert.IsFalse(NetRules.MoveAllowed(false, 0f, 0f, 0f, float.NaN, 0.1f, 4f, 0.016f));
            Assert.IsFalse(NetRules.MoveAllowed(true, 10f, 0.1f, 4f, 30f, 0.1f, 4f, 0.016f));
            Assert.IsFalse(NetRules.MoveAllowed(false, 0f, 0f, 0f, 400f, 0.1f, 4f, 0.016f));
            Assert.IsTrue(NetRules.MoveAllowed(true, 10f, 0.1f, 4f, 10.05f, 0.1f, 4f, 0.016f));
        }

        [Test]
        public void OutOfRangeThrowSpeedIsClampedToConfiguredMinMax()
        {
            float speed;
            Assert.IsFalse(NetRules.TryClampThrowSpeed("fast", out speed));
            Assert.IsFalse(NetRules.TryClampThrowSpeed("NaN", out speed));
            Assert.IsTrue(NetRules.TryClampThrowSpeed("99", out speed));
            Assert.AreEqual(config.player.throwSpeedMax, speed);
            Assert.IsTrue(NetRules.TryClampThrowSpeed("1", out speed));
            Assert.AreEqual(config.player.throwSpeedMin, speed);
            Assert.IsTrue(NetRules.TryClampThrowSpeed("8", out speed));
            Assert.AreEqual(8f, speed);
        }

        [Test]
        public void ClientMessagesFromTheWrongSenderAreRejected()
        {
            Assert.IsFalse(NetRules.ClientMessageAllowed(false, 2, 0, true));
            Assert.IsFalse(NetRules.ClientMessageAllowed(true, 0, 0, true));
            Assert.IsFalse(NetRules.ClientMessageAllowed(true, 2, 0, false));
            Assert.IsTrue(NetRules.ClientMessageAllowed(true, 2, 0, true));
            Assert.IsFalse(NetRules.ServerMessageAllowed(3, 0));
            Assert.IsTrue(NetRules.ServerMessageAllowed(0, 0));
        }
    }
}
