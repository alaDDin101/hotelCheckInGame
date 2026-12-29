using System;
using System.Collections.Generic;

namespace CheckoutAtDawn.Core.Rules
{
    public static class CardRules
    {
        public static readonly string[] All =
        {
            "generous", "nightOwls", "energy", "carpets", "express", "fullHouse", "calm", "insurance"
        };

        public static string[] Offer(string[] taken, int seed)
        {
            var pool = new List<string>();
            for (var i = 0; i < All.Length; i++)
            {
                if (!Contains(taken, All[i]))
                {
                    pool.Add(All[i]);
                }
            }

            var rng = new Random(seed);
            var offer = new string[Math.Min(3, pool.Count)];
            for (var i = 0; i < offer.Length; i++)
            {
                var pick = rng.Next(pool.Count);
                offer[i] = pool[pick];
                pool.RemoveAt(pick);
            }

            return offer;
        }

        public static string ResolveVote(string[] offer, int[] votes, int hostVote)
        {
            if (offer == null || offer.Length == 0)
            {
                return null;
            }

            var best = 0;
            var bestVotes = votes != null && votes.Length > 0 ? votes[0] : 0;
            var tie = false;
            for (var i = 1; i < offer.Length; i++)
            {
                var count = votes != null && i < votes.Length ? votes[i] : 0;
                if (count > bestVotes)
                {
                    best = i;
                    bestVotes = count;
                    tie = false;
                }
                else if (count == bestVotes)
                {
                    tie = true;
                }
            }

            if (tie && hostVote >= 0 && hostVote < offer.Length)
            {
                return offer[hostVote];
            }

            return offer[best];
        }

        static bool Contains(string[] taken, string id)
        {
            if (taken == null)
            {
                return false;
            }

            for (var i = 0; i < taken.Length; i++)
            {
                if (taken[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
