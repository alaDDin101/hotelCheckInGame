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
        public void EarlyEndFailsTheNightWithoutChargingRentOrAdvancing()
        {
            var startWallet = NightRent(2) + 40;
            Boot(2, startWallet);
            EndBySoloLimit();

            Assert.IsTrue(night.NightOver);
            Assert.IsNotNull(night.LastDawn);
            Assert.IsTrue(night.LastDawn.Failed);
            Assert.AreEqual(0, night.LastDawn.RoomFees);
            Assert.IsFalse(night.LastDawn.PaidRent);
            Assert.IsFalse(night.LastDawn.WonRun);
            Assert.AreEqual(startWallet, night.LastDawn.WalletAfter);
            Assert.AreEqual(startWallet, session.Wallet);
            Assert.AreEqual(2, session.NightIndex);
            Assert.AreEqual(0, session.Stars);
            Assert.IsFalse(RunContinues(night.LastDawn, session.NightIndex, session.LastNight));
            StringAssert.Contains("failed", night.ResultText.ToLowerInvariant());
            StringAssert.Contains("retry", night.ResultText.ToLowerInvariant());
        }

        [Test]
        public void EarlyEndOnTheLastNightDoesNotWin()
        {
            var lastNight = RunRules.LastNight(false);
            var startWallet = NightRent(lastNight) + 15;
            Boot(lastNight, startWallet);
            EndBySoloLimit();

            Assert.IsTrue(night.LastDawn.Failed);
            Assert.IsFalse(night.LastDawn.PaidRent);
            Assert.IsFalse(night.LastDawn.WonRun);
            Assert.AreEqual(startWallet, night.LastDawn.WalletAfter);
            Assert.AreEqual(startWallet, session.Wallet);
            Assert.AreEqual(lastNight, session.NightIndex);
            Assert.AreEqual(0, session.Stars);
            Assert.IsFalse(RunContinues(night.LastDawn, session.NightIndex, session.LastNight));
        }

        [Test]
        public void EarlyEndDoesNotSpendAWalletThatCannotCoverRent()
        {
            var startWallet = NightRent(1) - 1;
            Boot(1, startWallet);
            EndBySoloLimit();

            Assert.IsTrue(night.NightOver);
            Assert.IsTrue(night.LastDawn.Failed);
            Assert.IsFalse(night.LastDawn.PaidRent);
            Assert.IsFalse(night.LastDawn.WonRun);
            Assert.AreEqual(startWallet, night.LastDawn.WalletAfter);
            Assert.AreEqual(startWallet, session.Wallet);
            Assert.AreEqual(1, session.NightIndex);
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
            return dawn != null && !dawn.Failed && dawn.PaidRent && nightIndex < lastNight;
        }

        static void Invoke(MonoBehaviour behaviour, string methodName)
        {
            var method = behaviour.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }
    }
}
