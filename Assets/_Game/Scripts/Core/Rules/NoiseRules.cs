namespace CheckoutAtDawn.Core.Rules
{
    public static class NoiseRules
    {
        public static int FloorOf(float y, float floorGap)
        {
            if (floorGap <= 0f)
            {
                return 0;
            }

            return y >= floorGap * 0.5f ? 1 : 0;
        }

        public static float EffectiveRadius(float radius, bool occluded, float doorFactor, bool paddedDoors)
        {
            if (radius <= 0f)
            {
                return 0f;
            }

            if (!occluded)
            {
                return radius;
            }

            if (paddedDoors)
            {
                return 0f;
            }

            return radius * doorFactor;
        }

        public static bool Reaches(
            float distance,
            float sourceY,
            float listenerY,
            float floorGap,
            float radius,
            bool occluded,
            float doorFactor,
            bool paddedDoors)
        {
            if (FloorOf(sourceY, floorGap) != FloorOf(listenerY, floorGap))
            {
                return false;
            }

            return distance <= EffectiveRadius(radius, occluded, doorFactor, paddedDoors);
        }

        public static bool CanEmit(float now, float lastEmitAt, float interval)
        {
            return now - lastEmitAt >= interval;
        }

        public static float RadiusForVoice(string band, float whisper, float talk, float shout)
        {
            if (band == "whisper")
            {
                return whisper;
            }

            if (band == "talk")
            {
                return talk;
            }

            if (band == "shout")
            {
                return shout;
            }

            return 0f;
        }
    }
}
