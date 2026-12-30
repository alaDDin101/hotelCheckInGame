using System.Collections.Generic;
using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class RunSeedTests
    {
        GameConfig config;
        GameObject sessionObject;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.ApplyJson(GameConfig.ReadJsonText());
        }

        [TearDown]
        public void TearDown()
        {
            if (sessionObject != null)
            {
                Object.DestroyImmediate(sessionObject);
            }

            typeof(RunSession).GetProperty("Instance").SetValue(null, null);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void SameRunSeedRepeatsRosterEventsAndCards()
        {
            var ids = new[] { "vampire", "mummy" };
            var rosterA = GuestDraw.Draw(ids, 3, RunSeedRules.RosterSeed(42, 1));
            var rosterB = GuestDraw.Draw(ids, 3, RunSeedRules.RosterSeed(42, 1));
            CollectionAssert.AreEqual(rosterA, rosterB);

            var eventSeed = RunSeedRules.EventSeed(42, 2, 1);
            Assert.AreEqual(EventRules.Choose(eventSeed), EventRules.Choose(eventSeed));
            Assert.AreEqual(
                EventRules.TimeAt(eventSeed, config.night.eventAtMin, config.night.eventAtMax),
                EventRules.TimeAt(eventSeed, config.night.eventAtMin, config.night.eventAtMax));

            var cardsA = CardRules.Offer(new string[0], RunSeedRules.CardSeed(42, 1, 40));
            var cardsB = CardRules.Offer(new string[0], RunSeedRules.CardSeed(42, 1, 40));
            CollectionAssert.AreEqual(cardsA, cardsB);
        }

        [Test]
        public void HostSeedsSpreadRosterEventTimeTypeAndCards()
        {
            var ids = new[] { "vampire", "mummy" };
            var rosters = new HashSet<string>();
            var eventTypes = new HashSet<string>();
            var eventTimes = new HashSet<int>();
            var offers = new HashSet<string>();

            for (var seed = 1; seed <= 64; seed++)
            {
                rosters.Add(string.Join(",", GuestDraw.Draw(ids, 3, RunSeedRules.RosterSeed(seed, 1))));

                var eventSeed = RunSeedRules.EventSeed(seed, 2, 1);
                eventTypes.Add(EventRules.Choose(eventSeed));
                var at = EventRules.TimeAt(eventSeed, config.night.eventAtMin, config.night.eventAtMax);
                Assert.GreaterOrEqual(at, config.night.eventAtMin);
                Assert.LessOrEqual(at, config.night.eventAtMax);
                eventTimes.Add(Mathf.RoundToInt(at));

                offers.Add(string.Join(",", CardRules.Offer(new string[0], RunSeedRules.CardSeed(seed, 1, 0))));
            }

            Assert.Greater(rosters.Count, 1);
            Assert.AreEqual(2, eventTypes.Count);
            Assert.Greater(eventTimes.Count, 1);
            Assert.Greater(offers.Count, 1);
            Assert.Less(config.night.eventAtMin, config.night.eventAtMax);
            Assert.AreEqual(200f, config.night.eventAt);
        }

        [Test]
        public void NewRunPicksAFreshHostSeed()
        {
            sessionObject = new GameObject("RunSession");
            var session = sessionObject.AddComponent<RunSession>();
            typeof(RunSession).GetProperty("Instance").SetValue(null, session);

            session.BeginSolo(false);
            var first = session.RunSeed;
            Assert.AreNotEqual(0, first);

            var seeds = new HashSet<int> { first };
            for (var i = 0; i < 8; i++)
            {
                session.PlayAgain();
                Assert.AreNotEqual(0, session.RunSeed);
                seeds.Add(session.RunSeed);
            }

            Assert.Greater(seeds.Count, 1);
        }
    }
}
