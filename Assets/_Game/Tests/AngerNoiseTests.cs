using CheckoutAtDawn.Core;
using CheckoutAtDawn.Core.Rules;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class AngerNoiseTests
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
        public void AngerNoiseAndGuestNumbersMatchDesignDocument()
        {
            Assert.AreEqual(100f, config.anger.max);
            Assert.AreEqual(2f, config.anger.decay);
            Assert.AreEqual(5f, config.anger.decayDelay);
            Assert.AreEqual(-20f, config.anger.onDone);
            Assert.AreEqual(50f, config.anger.onExpired);
            Assert.AreEqual(20f, config.anger.rampageSeconds);
            Assert.AreEqual(50f, config.anger.after);
            Assert.AreEqual(4.5f, config.speeds.rampage);
            Assert.AreEqual(0.8f, config.speeds.ghost);
            Assert.AreEqual(1.0f, config.speeds.werewolfPace);
            Assert.AreEqual(3f, config.noise.whisper);
            Assert.AreEqual(8f, config.noise.talk);
            Assert.AreEqual(20f, config.noise.shout);
            Assert.AreEqual(6f, config.noise.sprint);
            Assert.AreEqual(6f, config.noise.landing);
            Assert.AreEqual(10f, config.noise.drop);
            Assert.AreEqual(14f, config.noise.throwLand);
            Assert.AreEqual(0.5f, config.noise.doorFactor);
            Assert.AreEqual(1f, config.noise.eventInterval);
            Assert.AreEqual(25f, config.vampire.perSecond);
            Assert.AreEqual(30f, config.vampire.cone);
            Assert.AreEqual(8f, config.vampire.range);
            Assert.AreEqual(20f, config.mummy.perNoise);
            Assert.AreEqual(2, config.werewolf.night);
            Assert.AreEqual(30f, config.werewolf.perSecond);
            Assert.AreEqual(8f, config.werewolf.range);
            CollectionAssert.AreEqual(new[] { "cookedSteak", "chewToy" }, config.werewolf.requests);
            Assert.AreEqual(3, config.ghost.night);
            Assert.AreEqual(50f, config.ghost.perTouch);
            Assert.AreEqual(2f, config.ghost.immunity);
            CollectionAssert.AreEqual(new[] { "litCandle", "musicBox" }, config.ghost.requests);
            Assert.AreEqual(25, config.money.damage);
            Assert.AreEqual(20, config.money.knockdownFine);
            Assert.AreEqual(15f, config.knockdown.soloRespawn);
            Assert.AreEqual(3, config.knockdown.soloLimit);
            Assert.AreEqual(3f, config.knockdown.reviveHold);
            Assert.AreEqual(30f, config.knockdown.teamRespawn);
            Assert.AreEqual(10f, config.voice.talkWindow);
            Assert.AreEqual(6f, config.voice.whisperFloor);
            Assert.AreEqual(3f, config.voice.calibrateSeconds);
            Assert.AreEqual(-22f, config.player.voiceDefaultDbfs);
        }

        [Test]
        public void AngerDecayRequestsAndRampageMatchDesignDocument()
        {
            var state = new AngerState();
            AngerRules.Add(state, 40f, config.anger.max);
            AngerRules.TickDecay(state, 4f, config.anger.decay, config.anger.decayDelay);
            Assert.AreEqual(40f, state.Anger);
            AngerRules.TickDecay(state, 2f, config.anger.decay, config.anger.decayDelay);
            Assert.AreEqual(38f, state.Anger);

            AngerRules.Add(state, config.anger.onDone, config.anger.max);
            Assert.AreEqual(18f, state.Anger);
            AngerRules.Add(state, config.anger.onExpired, config.anger.max);
            Assert.AreEqual(68f, state.Anger);

            AngerRules.Add(state, 40f, config.anger.max);
            Assert.IsTrue(AngerRules.ShouldRampage(state, config.anger.max));
            AngerRules.BeginRampage(state, config.anger.rampageSeconds, config.anger.max);
            Assert.IsTrue(state.Rampaging);
            Assert.IsTrue(state.RoomFeeCancelled);
            Assert.IsFalse(AngerRules.PaysRoomFee(true, state));

            var wallet = new Wallet(40);
            Assert.AreEqual(25, wallet.SpendAvailable(config.money.damage));
            Assert.AreEqual(15, wallet.Coins);

            Assert.IsFalse(AngerRules.TickRampage(state, 19f, config.anger.after));
            Assert.IsTrue(AngerRules.TickRampage(state, 1f, config.anger.after));
            Assert.IsFalse(state.Rampaging);
            Assert.AreEqual(config.anger.after, state.Anger);

            AngerRules.BeginRampage(state, config.anger.rampageSeconds, config.anger.max);
            AngerRules.CalmWithTea(state);
            Assert.AreEqual(0f, state.Anger);
            Assert.IsFalse(state.Rampaging);
            Assert.IsTrue(state.RoomFeeCancelled);
            Assert.IsFalse(AngerRules.PaysRoomFee(true, state));
        }

        [Test]
        public void VampireWerewolfAndGhostRulesMatchDesignDocument()
        {
            Assert.IsTrue(GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 0f, 1.6f, 4f, config.vampire.range, config.vampire.cone, true, true));
            Assert.IsFalse(GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 0f, 1.6f, 9f, config.vampire.range, config.vampire.cone, true, true));
            Assert.IsFalse(GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 4f, 1.6f, 4f, config.vampire.range, config.vampire.cone, true, true));
            Assert.IsFalse(GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 0f, 1.6f, 4f, config.vampire.range, config.vampire.cone, false, true));
            Assert.IsFalse(GuestRules.FlashlightHits(0f, 1.6f, 0f, 0f, 0f, 1f, 0f, 1.6f, 4f, config.vampire.range, config.vampire.cone, true, false));
            Assert.AreEqual(25f, GuestRules.AngerOverTime(config.vampire.perSecond, 1f));

            Assert.IsTrue(GuestRules.WerewolfSeesSprint(8f, config.werewolf.range, true, true));
            Assert.IsFalse(GuestRules.WerewolfSeesSprint(8.1f, config.werewolf.range, true, true));
            Assert.IsFalse(GuestRules.WerewolfSeesSprint(4f, config.werewolf.range, false, true));
            Assert.IsFalse(GuestRules.WerewolfSeesSprint(4f, config.werewolf.range, true, false));
            Assert.AreEqual(30f, GuestRules.AngerOverTime(config.werewolf.perSecond, 1f));

            Assert.AreEqual(50f, GuestRules.GhostTouchAnger(config.ghost.perTouch, 0f));
            Assert.AreEqual(0f, GuestRules.GhostTouchAnger(config.ghost.perTouch, config.ghost.immunity));
            Assert.IsTrue(GuestRules.GhostCanBeTouched(0f));
            Assert.IsFalse(GuestRules.GhostCanBeTouched(0.1f));
        }

        [Test]
        public void NoiseDoorFactorFloorAndMummyReachMatchDesignDocument()
        {
            Assert.AreEqual(20f, NoiseRules.EffectiveRadius(config.noise.shout, false, config.noise.doorFactor, false));
            Assert.AreEqual(10f, NoiseRules.EffectiveRadius(config.noise.shout, true, config.noise.doorFactor, false));
            Assert.AreEqual(0f, NoiseRules.EffectiveRadius(config.noise.shout, true, config.noise.doorFactor, true));
            Assert.AreEqual(1.5f, NoiseRules.EffectiveRadius(config.noise.whisper, true, config.noise.doorFactor, false));

            Assert.IsTrue(NoiseRules.Reaches(10f, 0.2f, 0.4f, config.hotel.floorGap, config.noise.shout, true, config.noise.doorFactor, false));
            Assert.IsFalse(NoiseRules.Reaches(10.1f, 0.2f, 0.4f, config.hotel.floorGap, config.noise.shout, true, config.noise.doorFactor, false));
            Assert.IsTrue(NoiseRules.Reaches(3f, 0.2f, 0.3f, config.hotel.floorGap, config.noise.whisper, false, config.noise.doorFactor, false));
            Assert.IsFalse(NoiseRules.Reaches(3f, 0.2f, config.hotel.floorGap, config.hotel.floorGap, config.noise.shout, false, config.noise.doorFactor, false));

            var anger = new AngerState();
            if (NoiseRules.Reaches(2f, 0.2f, 0.2f, config.hotel.floorGap, config.noise.whisper, false, config.noise.doorFactor, false))
            {
                AngerRules.Add(anger, config.mummy.perNoise, config.anger.max);
            }

            Assert.AreEqual(20f, anger.Anger);
            Assert.IsTrue(NoiseRules.CanEmit(1f, 0f, config.noise.eventInterval));
            Assert.IsFalse(NoiseRules.CanEmit(0.5f, 0f, config.noise.eventInterval));
        }

        [Test]
        public void VoiceBandsEmotesAndKnockdownMatchDesignDocument()
        {
            var talk = config.player.voiceDefaultDbfs;
            Assert.AreEqual(VoiceRules.Talk, VoiceRules.BandForLevel(talk, talk, -60f, config.voice.talkWindow, config.voice.whisperFloor));
            Assert.AreEqual(VoiceRules.Shout, VoiceRules.BandForLevel(talk + config.voice.talkWindow + 0.1f, talk, -60f, config.voice.talkWindow, config.voice.whisperFloor));
            Assert.AreEqual(VoiceRules.Whisper, VoiceRules.BandForLevel(talk - config.voice.talkWindow - 1f, talk, -40f, config.voice.talkWindow, config.voice.whisperFloor));
            Assert.AreEqual(VoiceRules.Silence, VoiceRules.BandForLevel(-50f, talk, -40f, config.voice.talkWindow, config.voice.whisperFloor));

            Assert.AreEqual(VoiceRules.Whisper, VoiceRules.BandForEmote(true, false, false));
            Assert.AreEqual(VoiceRules.Talk, VoiceRules.BandForEmote(false, true, false));
            Assert.AreEqual(VoiceRules.Shout, VoiceRules.BandForEmote(false, false, true));
            Assert.AreEqual(config.noise.whisper, NoiseRules.RadiusForVoice(VoiceRules.Whisper, config.noise.whisper, config.noise.talk, config.noise.shout));
            Assert.AreEqual(config.noise.talk, NoiseRules.RadiusForVoice(VoiceRules.Talk, config.noise.whisper, config.noise.talk, config.noise.shout));
            Assert.AreEqual(config.noise.shout, NoiseRules.RadiusForVoice(VoiceRules.Shout, config.noise.whisper, config.noise.talk, config.noise.shout));

            Assert.AreEqual(15f, KnockdownRules.RespawnSeconds(1, config.knockdown.soloRespawn, config.knockdown.teamRespawn));
            Assert.AreEqual(30f, KnockdownRules.RespawnSeconds(2, config.knockdown.soloRespawn, config.knockdown.teamRespawn));
            Assert.IsFalse(KnockdownRules.EndsNight(1, 2, config.knockdown.soloLimit));
            Assert.IsTrue(KnockdownRules.EndsNight(1, 3, config.knockdown.soloLimit));
            Assert.IsFalse(KnockdownRules.EndsNight(2, 3, config.knockdown.soloLimit));
        }
    }
}
