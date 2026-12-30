using CheckoutAtDawn.Core;
using CheckoutAtDawn.Items;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class SteakCookTests
    {
        GameObject stoveObject;
        GameObject steakObject;
        StoveStation stove;
        WorldItem steak;

        [SetUp]
        public void SetUp()
        {
            stoveObject = new GameObject("Stove");
            stove = stoveObject.AddComponent<StoveStation>();
            steakObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            steakObject.AddComponent<Rigidbody>();
            steak = steakObject.AddComponent<WorldItem>();
            steak.itemId = ItemIds.RawSteak;
            stove.cooking = steak;
            stove.cookTimer = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            if (steakObject != null)
            {
                Object.DestroyImmediate(steakObject);
            }

            if (stoveObject != null)
            {
                Object.DestroyImmediate(stoveObject);
            }

            WorldItem.All.Clear();
        }

        [Test]
        public void ConfigCookAndBurnTimesMatchDesign()
        {
            Assert.AreEqual(10f, GameConfig.Current.items.steakCook);
            Assert.AreEqual(25f, GameConfig.Current.items.steakBurn);
        }

        [Test]
        public void RawSteakCooksAfterConfiguredCookTime()
        {
            var cook = GameConfig.Current.items.steakCook;
            stove.Tick(cook - 0.01f);
            Assert.AreEqual(ItemIds.RawSteak, steak.itemId);
            Assert.AreEqual(cook - 0.01f, stove.cookTimer, 0.0001f);

            stove.Tick(0.01f);
            Assert.AreEqual(ItemIds.CookedSteak, steak.itemId);
            Assert.AreEqual(cook, stove.cookTimer, 0.0001f);
        }

        [Test]
        public void CookedSteakBurnsAfterConfiguredBurnTime()
        {
            var cook = GameConfig.Current.items.steakCook;
            var burn = GameConfig.Current.items.steakBurn;
            stove.Tick(cook);
            Assert.AreEqual(ItemIds.CookedSteak, steak.itemId);

            stove.Tick(burn - cook - 0.01f);
            Assert.AreEqual(ItemIds.CookedSteak, steak.itemId);

            stove.Tick(0.01f);
            Assert.AreEqual(ItemIds.BurntSteak, steak.itemId);
            Assert.AreEqual(burn, stove.cookTimer, 0.0001f);
        }

        [Test]
        public void SteakLeftTooLongBecomesBurnt()
        {
            stove.Tick(GameConfig.Current.items.steakBurn);
            Assert.AreEqual(ItemIds.BurntSteak, steak.itemId);
        }
    }
}
