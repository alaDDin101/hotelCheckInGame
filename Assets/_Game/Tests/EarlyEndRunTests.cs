using System.Reflection;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class EarlyEndRunTests
    {
        GameObject nightObject;
        GameObject sessionObject;
        NightDirector night;
        RunSession session;

        [TearDown]
        public void TearDown()
        {
            if (nightObject != null)
            {
                Object.DestroyImmediate(nightObject);
            }

            if (sessionObject != null)
            {
                Object.DestroyImmediate(sessionObject);
            }

            typeof(NightDirector).GetProperty("Instance").SetValue(null, null);
            typeof(RunSession).GetProperty("Instance").SetValue(null, null);
        }

        [Test]
        public void EarlyEndWithCoveredRentKeepsTheRunOpenBeforeTheLastNight()
        {
            Boot(2, NightRent(2));
            EndBySoloLimit();

            Assert.IsTrue(night.NightOver);
            Assert.IsNotNull(night.LastDawn);
            Assert.AreEqual(0, night.LastDawn.RoomFees);
            Assert.IsTrue(night.LastDawn.PaidRent);
            Assert.IsFalse(night.LastDawn.WonRun);
            Assert.AreEqual(0, night.LastDawn.WalletAfter);
            Assert.AreEqual(0, session.Wallet);
            Assert.AreEqual(0, session.Stars);
            Assert.IsTrue(RunContinues(night.LastDawn, session.NightIndex, session.LastNight));
        }

        [Test]
        public void EarlyEndOnTheLastNightWinsWhenRentIsPaid()
        {
            var lastNight = RunRules.LastNight(false);
            Boot(lastNight, NightRent(lastNight) + 15);
            EndBySoloLimit();

            Assert.IsTrue(night.LastDawn.PaidRent);
            Assert.IsTrue(night.LastDawn.WonRun);
            Assert.AreEqual(15, night.LastDawn.WalletAfter);
            Assert.AreEqual(15, session.Wallet);
            Assert.IsFalse(RunContinues(night.LastDawn, session.NightIndex, session.LastNight));
        }

        [Test]
        public void EarlyEndWithoutRentLosesTheRun()
        {
            Boot(1, NightRent(1) - 1);
            EndBySoloLimit();

            Assert.IsTrue(night.NightOver);
            Assert.IsFalse(night.LastDawn.PaidRent);
            Assert.IsFalse(night.LastDawn.WonRun);
            Assert.AreEqual(NightRent(1) - 1, night.LastDawn.WalletAfter);
            Assert.IsFalse(RunContinues(night.LastDawn, session.NightIndex, session.LastNight));
        }

        void Boot(int nightIndex, int wallet)
        {
            sessionObject = new GameObject("RunSession");
            session = sessionObject.AddComponent<RunSession>();
            typeof(RunSession).GetProperty("Instance").SetValue(null, session);
            session.BeginSolo(false);
            session.NightIndex = nightIndex;
            session.PlayerCount = 1;
            session.Wallet = wallet;

            nightObject = new GameObject("NightDirector");
            night = nightObject.AddComponent<NightDirector>();
            Invoke(night, "Awake");
            Invoke(night, "BootNight");
        }

        void EndBySoloLimit()
        {
            var limit = GameConfig.Current.knockdown.soloLimit;
            for (var i = 0; i < limit; i++)
            {
                night.NotifyKnockdown();
            }
        }

        static int NightRent(int nightIndex)
        {
            return GameConfig.Current.PlayersFor(1).rent[nightIndex - 1];
        }

        static bool RunContinues(DawnResult dawn, int nightIndex, int lastNight)
        {
            return dawn != null && dawn.PaidRent && nightIndex < lastNight;
        }

        static void Invoke(MonoBehaviour behaviour, string methodName)
        {
            var method = behaviour.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }
    }
}
