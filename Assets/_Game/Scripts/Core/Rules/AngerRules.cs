namespace CheckoutAtDawn.Core.Rules
{
    public sealed class AngerState
    {
        public float Anger;
        public float QuietSeconds;
        public bool Rampaging;
        public float RampageRemaining;
        public bool EverRampaged;
        public bool RoomFeeCancelled;
        public bool DamageCharged;
    }

    public static class AngerRules
    {
        public static float Clamp(float anger, float max)
        {
            if (anger < 0f)
            {
                return 0f;
            }

            return anger > max ? max : anger;
        }

        public static void Add(AngerState state, float amount, float max)
        {
            if (state == null || state.Rampaging || amount == 0f)
            {
                return;
            }

            state.Anger = Clamp(state.Anger + amount, max);
            if (amount > 0f)
            {
                state.QuietSeconds = 0f;
            }
        }

        public static void TickDecay(AngerState state, float dt, float decayPerSecond, float decayDelay)
        {
            if (state == null || state.Rampaging || dt <= 0f || state.Anger <= 0f)
            {
                return;
            }

            state.QuietSeconds += dt;
            if (state.QuietSeconds < decayDelay)
            {
                return;
            }

            var decayingFor = state.QuietSeconds - decayDelay;
            var step = decayingFor < dt ? decayingFor : dt;
            state.Anger = Clamp(state.Anger - decayPerSecond * step, state.Anger);
        }

        public static bool ShouldRampage(AngerState state, float max)
        {
            return state != null && !state.Rampaging && state.Anger >= max;
        }

        public static void BeginRampage(AngerState state, float rampageSeconds, float max)
        {
            state.Anger = max;
            state.Rampaging = true;
            state.RampageRemaining = rampageSeconds;
            state.EverRampaged = true;
            state.RoomFeeCancelled = true;
            state.QuietSeconds = 0f;
        }

        public static bool TickRampage(AngerState state, float dt, float afterAnger)
        {
            if (state == null || !state.Rampaging)
            {
                return false;
            }

            state.RampageRemaining -= dt;
            if (state.RampageRemaining > 0f)
            {
                return false;
            }

            state.Rampaging = false;
            state.RampageRemaining = 0f;
            state.Anger = afterAnger;
            state.QuietSeconds = 0f;
            return true;
        }

        public static void CalmWithTea(AngerState state)
        {
            if (state == null)
            {
                return;
            }

            state.Anger = 0f;
            state.Rampaging = false;
            state.RampageRemaining = 0f;
            state.QuietSeconds = 0f;
        }

        public static bool PaysRoomFee(bool checkedIn, AngerState state)
        {
            return checkedIn && (state == null || !state.RoomFeeCancelled);
        }
    }
}
