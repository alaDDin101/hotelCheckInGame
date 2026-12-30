using System.Collections.Generic;
using System.Reflection;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Guests;
using CheckoutAtDawn.Items;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class CurtainRequestTests
    {
        GameObject nightObject;
        GameObject guestObject;
        GameObject curtainObject;
        NightDirector night;
        GuestActor guest;
        CurtainInteractable curtain;

        [SetUp]
        public void SetUp()
        {
            nightObject = new GameObject("NightDirector");
            night = nightObject.AddComponent<NightDirector>();
            InvokeAwake(night);
            SetWallet(night, new Wallet(0));
            SetClock(night, new NightClock(GameConfig.Current.night.seconds));

            guestObject = new GameObject("Guest_vampire");
            guest = guestObject.AddComponent<GuestActor>();
            guest.TypeId = "vampire";
            guest.RoomNumber = 101;
            guest.Phase = GuestPhase.InRoom;
            guest.ActiveRequest = ItemIds.Curtains;
            guest.RequestMax = 75f;
            guest.RequestRemaining = 75f;
            Guests(night).Add(guest);

            curtainObject = new GameObject("Window101");
            curtain = curtainObject.AddComponent<CurtainInteractable>();
            curtain.roomNumber = 101;
        }

        [TearDown]
        public void TearDown()
        {
            if (curtainObject != null)
            {
                Object.DestroyImmediate(curtainObject);
            }

            if (guestObject != null)
            {
                Object.DestroyImmediate(guestObject);
            }

            if (nightObject != null)
            {
                Object.DestroyImmediate(nightObject);
            }

            if (NightDirector.Instance == night)
            {
                typeof(NightDirector).GetProperty("Instance").SetValue(null, null);
            }
        }

        [Test]
        public void ClosedCurtainsBeforeRequestStillCompleteIt()
        {
            curtain.closed = true;
            Assert.IsFalse(curtain.CanInteract(null));

            night.NotifyRequestStarted(guest);

            Assert.IsTrue(string.IsNullOrEmpty(guest.ActiveRequest));
            Assert.Greater(night.Wallet.Coins, 0);
            Assert.AreEqual(night.Wallet.Coins, night.TipsEarned);
        }

        [Test]
        public void RequestStartAgainstClosedCurtainsCompletesImmediately()
        {
            curtain.closed = true;
            guest.ActiveRequest = null;
            SetPrivate(guest, "requestsCompleted", 1);
            SetPrivate(guest, "requestCooldown", 0f);

            InvokeTickRequests(guest, night);

            Assert.IsTrue(string.IsNullOrEmpty(guest.ActiveRequest));
            Assert.Greater(night.Wallet.Coins, 0);
            Assert.AreEqual(night.Wallet.Coins, night.TipsEarned);
        }

        [Test]
        public void OpenCurtainsLeaveTheRequestActiveUntilTheyClose()
        {
            curtain.closed = false;

            night.NotifyRequestStarted(guest);

            Assert.AreEqual(ItemIds.Curtains, guest.ActiveRequest);
            Assert.AreEqual(0, night.Wallet.Coins);

            curtain.Interact(null);

            Assert.IsTrue(curtain.closed);
            Assert.IsTrue(string.IsNullOrEmpty(guest.ActiveRequest));
            Assert.Greater(night.Wallet.Coins, 0);
        }

        [Test]
        public void ClosingCurtainsCompletesAnActiveCurtainRequest()
        {
            curtain.Interact(null);

            Assert.IsTrue(curtain.closed);
            Assert.IsTrue(string.IsNullOrEmpty(guest.ActiveRequest));
            Assert.Greater(night.Wallet.Coins, 0);
        }

        static List<GuestActor> Guests(NightDirector director)
        {
            var field = typeof(NightDirector).GetField("guests", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field);
            return (List<GuestActor>)field.GetValue(director);
        }

        static void SetWallet(NightDirector director, Wallet wallet)
        {
            var property = typeof(NightDirector).GetProperty("Wallet");
            Assert.IsNotNull(property);
            property.SetValue(director, wallet);
        }

        static void SetClock(NightDirector director, NightClock clock)
        {
            var property = typeof(NightDirector).GetProperty("Clock");
            Assert.IsNotNull(property);
            property.SetValue(director, clock);
        }

        static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field);
            field.SetValue(target, value);
        }

        static void InvokeTickRequests(GuestActor actor, NightDirector director)
        {
            var method = typeof(GuestActor).GetMethod("TickRequests", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(actor, new object[] { director });
        }

        static void InvokeAwake(NightDirector director)
        {
            var method = typeof(NightDirector).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(director, null);
        }
    }
}
