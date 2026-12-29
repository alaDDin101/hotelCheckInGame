using System;

namespace CheckoutAtDawn.Core.Rules
{
    public sealed class NightClock
    {
        public float Duration { get; }
        public float Elapsed { get; private set; }
        public bool Finished { get { return Elapsed >= Duration; } }

        public NightClock(float durationSeconds)
        {
            Duration = durationSeconds;
        }

        public void SetElapsed(float elapsed)
        {
            Elapsed = Math.Min(Duration, Math.Max(0f, elapsed));
        }

        public void Tick(float deltaSeconds)
        {
            if (Finished)
            {
                return;
            }

            Elapsed = Math.Min(Duration, Elapsed + Math.Max(0f, deltaSeconds));
        }

        public string DisplayTime()
        {
            var gameMinutes = 22 * 60 + (int)Math.Floor(Elapsed);
            gameMinutes %= 24 * 60;
            var hours = gameMinutes / 60;
            var minutes = gameMinutes % 60;
            return hours.ToString("00") + ":" + minutes.ToString("00");
        }
    }
}
