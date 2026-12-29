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
    }
}
