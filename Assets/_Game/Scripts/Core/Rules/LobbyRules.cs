using System;
using System.Text;

namespace CheckoutAtDawn.Core.Rules
{
    public static class LobbyRules
    {
        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string MakeCode(int seed)
        {
            var rng = new Random(seed);
            var chars = new char[6];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = Alphabet[rng.Next(Alphabet.Length)];
            }

            return new string(chars);
        }

        public static bool IsValidCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length != 6)
            {
                return false;
            }

            for (var i = 0; i < code.Length; i++)
            {
                if (Alphabet.IndexOf(char.ToUpperInvariant(code[i])) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        public static string Normalize(string code)
        {
            if (code == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < code.Length && builder.Length < 6; i++)
            {
                var c = char.ToUpperInvariant(code[i]);
                if (Alphabet.IndexOf(c) >= 0)
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        public static bool CanJoin(bool nightStarted)
        {
            return !nightStarted;
        }

        public static bool CanStart(bool solo, int players, int readyCount)
        {
            if (solo || players <= 1)
            {
                return true;
            }

            return readyCount >= players;
        }
    }
}
