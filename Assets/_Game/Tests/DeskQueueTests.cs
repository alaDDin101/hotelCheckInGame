using System.Reflection;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Economy;
using CheckoutAtDawn.Guests;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class DeskQueueTests
    {
        GameObject nightObject;
        GameObject firstObject;
        GameObject secondObject;
        NightDirector night;

        [SetUp]
        public void SetUp()
        {
            nightObject = new GameObject("NightDirector");
            night = nightObject.AddComponent<NightDirector>();
            InvokeAwake(night);
            firstObject = new GameObject("GuestA");
            secondObject = new GameObject("GuestB");
        }

        [TearDown]
        public void TearDown()
        {
            if (firstObject != null)
            {
                Object.DestroyImmediate(firstObject);
            }

            if (secondObject != null)
            {
                Object.DestroyImmediate(secondObject);
            }

            if (nightObject != null)
            {
                Object.DestroyImmediate(nightObject);
            }

            if (NightDirector.Instance == night)
            {
                var instance = typeof(NightDirector).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                instance.SetValue(null, null);
            }
        }

        [Test]
        public void SecondWaitingGuestBecomesDeskGuestAfterTheFirstLeavesAndCanCheckIn()
        {
            var first = MakeWaitingGuest(firstObject, "mummy");
            var second = MakeWaitingGuest(secondObject, "vampire");

            night.NotifyGuestAtDesk(first);
            night.NotifyGuestAtDesk(second);

            Assert.AreSame(first, night.DeskGuest);
            Assert.AreEqual(GuestPhase.WaitingAtDesk, second.Phase);

            night.NotifyGuestLeftDesk(first);

            Assert.AreSame(second, night.DeskGuest);
            Assert.AreEqual(GuestPhase.WaitingAtDesk, second.Phase);

            night.CompleteLedger();

            Assert.AreSame(second, night.DeskGuest);
            Assert.AreEqual(GuestPhase.WaitingForKey, second.Phase);
            Assert.GreaterOrEqual(second.RoomNumber, 101);
        }

        [Test]
        public void RampageAtTheDeskHandsTheDeskToTheWaitingGuest()
        {
            var first = MakeWaitingGuest(firstObject, "werewolf");
            var second = MakeWaitingGuest(secondObject, "ghost");

            night.NotifyGuestAtDesk(first);
            night.NotifyGuestAtDesk(second);
            Assert.AreSame(first, night.DeskGuest);

            first.Anger.Anger = GameConfig.Current.anger.max;
            InvokeTickAnger(first, night);

            Assert.AreEqual(GuestPhase.Rampaging, first.Phase);
            Assert.AreSame(second, night.DeskGuest);
            night.CompleteLedger();
            Assert.AreEqual(GuestPhase.WaitingForKey, second.Phase);
            Assert.GreaterOrEqual(second.RoomNumber, 101);

            first.Phase = GuestPhase.WaitingAtDesk;
            night.NotifyGuestAtDesk(first);
            night.NotifyGuestLeftDesk(second);

            Assert.AreSame(first, night.DeskGuest);
            night.CompleteLedger();
            Assert.AreEqual(GuestPhase.WaitingForKey, first.Phase);
            Assert.GreaterOrEqual(first.RoomNumber, 101);
        }

        static GuestActor MakeWaitingGuest(GameObject host, string typeId)
        {
            var guest = host.AddComponent<GuestActor>();
            guest.TypeId = typeId;
            guest.Phase = GuestPhase.WaitingAtDesk;
            return guest;
        }

        static void InvokeAwake(NightDirector director)
        {
            var method = typeof(NightDirector).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(director, null);
        }

        static void InvokeTickAnger(GuestActor guest, NightDirector director)
        {
            var method = typeof(GuestActor).GetMethod("TickAnger", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(guest, new object[] { director });
        }
    }
}
