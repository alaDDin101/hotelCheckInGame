using System.Reflection;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using CheckoutAtDawn.Economy;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class NightEndEventTests
    {
        GameObject nightObject;
        GameObject sessionObject;
        GameObject canvasObject;
        GameObject flowObject;
        NightDirector night;
        RunFlow flow;

        [SetUp]
        public void SetUp()
        {
            sessionObject = new GameObject("RunSession");
            var session = sessionObject.AddComponent<RunSession>();
            typeof(RunSession).GetProperty("Instance").SetValue(null, session);
            session.BeginSolo(false);
            session.NightIndex = 2;
            session.PlayerCount = 1;

            nightObject = new GameObject("NightDirector");
            night = nightObject.AddComponent<NightDirector>();
            InvokeAwake(night);
            InvokeBootNight(night);

            canvasObject = new GameObject("Canvas");
            canvasObject.AddComponent<Canvas>();
            flowObject = new GameObject("RunFlow");
            flow = flowObject.AddComponent<RunFlow>();
            InvokeAwake(flow);
            InvokeStart(flow);
        }

        [TearDown]
        public void TearDown()
        {
            DestroyIfPresent(flowObject);
            DestroyIfPresent(canvasObject);
            DestroyIfPresent(nightObject);
            DestroyIfPresent(sessionObject);
            typeof(RunFlow).GetProperty("Instance").SetValue(null, null);
            typeof(NightDirector).GetProperty("Instance").SetValue(null, null);
            typeof(RunSession).GetProperty("Instance").SetValue(null, null);
        }

        [Test]
        public void SoloLimitKnockdownsDuringBlackoutEndTheNightAndClearTheEvent()
        {
            BeginActiveEvent(EventRules.Blackout);
            KnockDownUntilNightEnds();

            Assert.IsTrue(night.NightOver);
            Assert.IsTrue(string.IsNullOrEmpty(night.ActiveEvent));
            Assert.AreEqual(0f, night.EventRemaining);
            Assert.IsNotNull(night.LastDawn);
            Assert.AreEqual(GameConfig.Current.knockdown.soloLimit, night.Knockdowns);
        }

        [Test]
        public void SoloLimitKnockdownsDuringPhoneEndTheNightAndClearTheEvent()
        {
            BeginActiveEvent(EventRules.Phone);
            KnockDownUntilNightEnds();

            Assert.IsTrue(night.NightOver);
            Assert.IsTrue(string.IsNullOrEmpty(night.ActiveEvent));
            Assert.IsNotNull(night.LastDawn);
        }

        [Test]
        public void RunFlowAdvancesToDawnWhenNightEndsWhileAnEventIsStillActive()
        {
            BeginActiveEvent(EventRules.Blackout);
            SetNightOver(true);

            InvokeUpdate(flow);

            Assert.AreEqual("dawn", flow.Phase);
        }

        void BeginActiveEvent(string eventId)
        {
            night.PlayerCount = 1;
            typeof(NightDirector).GetProperty("ActiveEvent").SetValue(night, eventId);
            typeof(NightDirector).GetProperty("EventRemaining").SetValue(
                night,
                eventId == EventRules.Blackout
                    ? GameConfig.Current.run.blackoutSeconds
                    : GameConfig.Current.run.phoneRing);
        }

        void KnockDownUntilNightEnds()
        {
            var limit = GameConfig.Current.knockdown.soloLimit;
            for (var i = 0; i < limit; i++)
            {
                night.NotifyKnockdown();
            }
        }

        void SetNightOver(bool nightOver)
        {
            typeof(NightDirector).GetProperty("NightOver").SetValue(night, nightOver);
        }

        static void InvokeBootNight(NightDirector director)
        {
            var method = typeof(NightDirector).GetMethod("BootNight", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(director, null);
        }

        static void InvokeAwake(MonoBehaviour behaviour)
        {
            var method = behaviour.GetType().GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }

        static void InvokeStart(MonoBehaviour behaviour)
        {
            var method = behaviour.GetType().GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }

        static void InvokeUpdate(MonoBehaviour behaviour)
        {
            var method = behaviour.GetType().GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(behaviour, null);
        }

        static void DestroyIfPresent(GameObject target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
