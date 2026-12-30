using System.Collections.Generic;

namespace CheckoutAtDawn.Core.Rules
{
    public sealed class PendingRunQueue
    {
        readonly Dictionary<ulong, int> votes = new Dictionary<ulong, int>();
        readonly List<ulong> voteOrder = new List<ulong>();
        readonly Dictionary<ulong, Queue<string>> buys = new Dictionary<ulong, Queue<string>>();
        readonly List<ulong> buySenders = new List<ulong>();
        readonly HashSet<ulong> ready = new HashSet<ulong>();

        public int VoteCount
        {
            get { return votes.Count; }
        }

        public int BuyCount
        {
            get
            {
                var count = 0;
                foreach (var pair in buys)
                {
                    count += pair.Value.Count;
                }

                return count;
            }
        }

        public int ReadyCount
        {
            get { return ready.Count; }
        }

        public bool Accept(ulong sender, string command, string phase)
        {
            if (string.IsNullOrEmpty(command))
            {
                return false;
            }

            if (command.StartsWith("vote:"))
            {
                int vote;
                if (phase != "cards" || !int.TryParse(command.Substring(5), out vote) || vote < 0 || vote > 2)
                {
                    return false;
                }

                if (!votes.ContainsKey(sender))
                {
                    voteOrder.Add(sender);
                }

                votes[sender] = vote;
                return true;
            }

            if (command.StartsWith("buy:"))
            {
                var item = command.Substring(4);
                if (phase != "shop" || string.IsNullOrEmpty(item))
                {
                    return false;
                }

                Queue<string> queue;
                if (!buys.TryGetValue(sender, out queue))
                {
                    queue = new Queue<string>();
                    buys[sender] = queue;
                    buySenders.Add(sender);
                }

                queue.Enqueue(item);
                return true;
            }

            if (command == "ready")
            {
                if (phase != "shop")
                {
                    return false;
                }

                ready.Add(sender);
                return true;
            }

            return false;
        }

        public bool TryDequeueVote(out int vote)
        {
            vote = -1;
            while (voteOrder.Count > 0)
            {
                var sender = voteOrder[0];
                voteOrder.RemoveAt(0);
                if (votes.TryGetValue(sender, out vote))
                {
                    votes.Remove(sender);
                    return true;
                }
            }

            return false;
        }

        public bool TryDequeueBuy(out string item)
        {
            item = null;
            while (buySenders.Count > 0)
            {
                var sender = buySenders[0];
                Queue<string> queue;
                if (!buys.TryGetValue(sender, out queue) || queue.Count == 0)
                {
                    buys.Remove(sender);
                    buySenders.RemoveAt(0);
                    continue;
                }

                item = queue.Dequeue();
                if (queue.Count == 0)
                {
                    buys.Remove(sender);
                    buySenders.RemoveAt(0);
                }

                return !string.IsNullOrEmpty(item);
            }

            return false;
        }

        public bool ConsumeReady()
        {
            if (ready.Count == 0)
            {
                return false;
            }

            ready.Clear();
            return true;
        }

        public void DropForPhase(string phase)
        {
            if (phase != "cards")
            {
                votes.Clear();
                voteOrder.Clear();
            }

            if (phase != "shop")
            {
                buys.Clear();
                buySenders.Clear();
                ready.Clear();
            }
        }
    }
}
