using CheckoutAtDawn.Core;
using UnityEngine;

namespace CheckoutAtDawn.UI
{
    public static class SubtitleBus
    {
        public static string Current { get; private set; }
        static float until;

        public static void Show(string line)
        {
            var save = SaveStore.Load();
            if (!save.subtitles || string.IsNullOrEmpty(line))
            {
                return;
            }

            Current = line;
            until = Time.unscaledTime + 3f;
        }

        public static string Visible()
        {
            if (string.IsNullOrEmpty(Current) || Time.unscaledTime > until)
            {
                Current = string.Empty;
            }

            return Current ?? string.Empty;
        }
    }
}
