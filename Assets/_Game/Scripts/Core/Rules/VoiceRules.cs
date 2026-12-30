namespace CheckoutAtDawn.Core.Rules
{
    public static class VoiceRules
    {
        public const string Silence = "silence";
        public const string Whisper = "whisper";
        public const string Talk = "talk";
        public const string Shout = "shout";

        public static string BandForLevel(float dbfs, float talkLevel, float noiseFloor, float talkWindow, float whisperFloorAdd)
        {
            if (dbfs > talkLevel + talkWindow)
            {
                return Shout;
            }

            if (dbfs >= talkLevel - talkWindow)
            {
                return Talk;
            }

            if (dbfs >= noiseFloor + whisperFloorAdd)
            {
                return Whisper;
            }

            return Silence;
        }

        public static string BandForEmote(bool whisper, bool talk, bool shout)
        {
            if (shout)
            {
                return Shout;
            }

            if (talk)
            {
                return Talk;
            }

            if (whisper)
            {
                return Whisper;
            }

            return Silence;
        }

        public static bool CanStartMic(int deviceCount, bool hasPermission)
        {
            return deviceCount > 0 && hasPermission;
        }

        public static bool ShouldStartMic(bool solo, bool preview, bool micTest, bool gateOpen)
        {
            if (preview || micTest)
            {
                return gateOpen || preview || micTest;
            }

            if (solo)
            {
                return false;
            }

            return gateOpen;
        }

        public static bool VoiceGateOpen(bool pushToTalk, bool pushToTalkHeld)
        {
            return !pushToTalk || pushToTalkHeld;
        }

        public static string BandAfterGate(bool gateOpen, string emote, bool micReady, string micBand)
        {
            if (!gateOpen)
            {
                return Silence;
            }

            if (!string.IsNullOrEmpty(emote) && emote != Silence)
            {
                return emote;
            }

            if (micReady && !string.IsNullOrEmpty(micBand))
            {
                return micBand;
            }

            return Silence;
        }

        public static bool TryResolveSpeaker(bool receiverIsServer, ulong sender, ulong claimedSpeaker, ulong serverClientId, out ulong speaker)
        {
            if (receiverIsServer)
            {
                speaker = sender;
                return true;
            }

            speaker = claimedSpeaker;
            return sender == serverClientId;
        }

        public static bool SpeakerAllowed(ulong speaker, ulong localClientId, bool speakerConnected)
        {
            return speakerConnected && speaker != localClientId;
        }

        public static bool SampleRateAllowed(int rate)
        {
            return rate > 0 && rate <= 48000;
        }

        public static bool PacketAllowed(float now, float lastAccepted, float packetSeconds)
        {
            if (packetSeconds <= 0f)
            {
                return true;
            }

            return lastAccepted < 0f || now - lastAccepted + 0.0001f >= packetSeconds * 0.5f;
        }
    }
}
