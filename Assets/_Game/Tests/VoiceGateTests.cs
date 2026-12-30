using System.IO;
using CheckoutAtDawn.Core.Rules;
using NUnit.Framework;
using UnityEngine;

namespace CheckoutAtDawn.Tests
{
    public sealed class VoiceGateTests
    {
        [Test]
        public void ServerUsesSenderAsSpeakerAndIgnoresClaimedField()
        {
            ulong speaker;
            Assert.IsTrue(VoiceRules.TryResolveSpeaker(true, 2, 9, 0, out speaker));
            Assert.AreEqual(2ul, speaker);
            Assert.AreNotEqual(9ul, speaker);
        }

        [Test]
        public void ClientRejectsVoiceThatDidNotComeFromTheServer()
        {
            ulong speaker;
            Assert.IsFalse(VoiceRules.TryResolveSpeaker(false, 3, 2, 0, out speaker));
            Assert.IsTrue(VoiceRules.TryResolveSpeaker(false, 0, 2, 0, out speaker));
            Assert.AreEqual(2ul, speaker);
        }

        [Test]
        public void UnknownOrLocalSpeakersAreRejected()
        {
            Assert.IsFalse(VoiceRules.SpeakerAllowed(7, 1, false));
            Assert.IsFalse(VoiceRules.SpeakerAllowed(1, 1, true));
            Assert.IsTrue(VoiceRules.SpeakerAllowed(2, 1, true));
        }

        [Test]
        public void VoicePacketsAreRateAndSampleLimited()
        {
            Assert.IsFalse(VoiceRules.SampleRateAllowed(0));
            Assert.IsFalse(VoiceRules.SampleRateAllowed(96000));
            Assert.IsTrue(VoiceRules.SampleRateAllowed(8000));
            Assert.IsTrue(VoiceRules.SampleRateAllowed(24000));
            Assert.IsTrue(VoiceRules.PacketAllowed(1f, -1f, 0.1f));
            Assert.IsFalse(VoiceRules.PacketAllowed(1.02f, 1f, 0.1f));
            Assert.IsTrue(VoiceRules.PacketAllowed(1.05f, 1f, 0.1f));
        }

        [Test]
        public void MicDoesNotStartInSoloOrWhenUnused()
        {
            Assert.IsFalse(VoiceRules.ShouldStartMic(true, false, false, true));
            Assert.IsFalse(VoiceRules.ShouldStartMic(true, false, false, false));
            Assert.IsTrue(VoiceRules.ShouldStartMic(true, true, false, false));
            Assert.IsTrue(VoiceRules.ShouldStartMic(true, false, true, false));
            Assert.IsFalse(VoiceRules.ShouldStartMic(false, false, false, false));
            Assert.IsTrue(VoiceRules.ShouldStartMic(false, false, false, true));
        }

        [Test]
        public void CaptureRequiresDeviceAndPermission()
        {
            Assert.IsFalse(VoiceRules.CanStartMic(0, true));
            Assert.IsFalse(VoiceRules.CanStartMic(1, false));
            Assert.IsFalse(VoiceRules.CanStartMic(0, false));
            Assert.IsTrue(VoiceRules.CanStartMic(1, true));
        }

        [Test]
        public void EmotesAndMicBandsStaySilentWhenPushToTalkIsClosed()
        {
            Assert.IsFalse(VoiceRules.VoiceGateOpen(true, false));
            Assert.IsTrue(VoiceRules.VoiceGateOpen(true, true));
            Assert.IsTrue(VoiceRules.VoiceGateOpen(false, false));
            Assert.AreEqual(VoiceRules.Silence, VoiceRules.BandAfterGate(false, VoiceRules.Shout, true, VoiceRules.Talk));
            Assert.AreEqual(VoiceRules.Shout, VoiceRules.BandAfterGate(true, VoiceRules.Shout, true, VoiceRules.Talk));
            Assert.AreEqual(VoiceRules.Talk, VoiceRules.BandAfterGate(true, VoiceRules.Silence, true, VoiceRules.Talk));
            Assert.AreEqual(VoiceRules.Silence, VoiceRules.BandAfterGate(true, VoiceRules.Silence, false, VoiceRules.Talk));
        }

        [Test]
        public void VoiceScriptsBindSpeakerCaptureAndPushToTalkGates()
        {
            var voiceLink = ReadGameScript("Scripts/Net/VoiceLink.cs");
            var capture = ReadGameScript("Scripts/Player/VoiceCapture.cs");
            var avatar = ReadGameScript("Scripts/Player/PlayerAvatar.cs");
            var remote = ReadGameScript("Scripts/Net/RemoteCrew.cs");

            StringAssert.Contains("TryResolveSpeaker", voiceLink);
            StringAssert.Contains("ReadValueSafe(out claimed)", voiceLink);
            StringAssert.Contains("RemoteCrew.TryGet", voiceLink);
            StringAssert.Contains("PacketAllowed", voiceLink);
            StringAssert.Contains("SampleRateAllowed", voiceLink);
            StringAssert.Contains("GateOpen()", voiceLink);
            Assert.IsFalse(voiceLink.Contains("RemoteCrew.PlayerFor(speaker)"));
            Assert.IsFalse(voiceLink.Contains("reader.ReadValueSafe(out speaker)"));

            StringAssert.Contains("HasUserAuthorization", capture);
            StringAssert.Contains("RequestUserAuthorization", capture);
            StringAssert.Contains("CanStartMic", capture);
            StringAssert.Contains("ShouldStartMic", capture);
            StringAssert.Contains("MicNeeded()", capture);
            StringAssert.Contains("permissionRequested", capture);
            StringAssert.Contains("GateOpen()", capture);
            StringAssert.Contains("StopMic()", capture);

            StringAssert.Contains("BandAfterGate", avatar);
            StringAssert.Contains("VoiceGateOpen", avatar);
            StringAssert.Contains("pushToTalk", avatar);

            StringAssert.Contains("TryGet", remote);
        }

        static string ReadGameScript(string relative)
        {
            var path = Path.Combine(Application.dataPath, "_Game", relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.IsTrue(File.Exists(path), path);
            return File.ReadAllText(path);
        }
    }
}
