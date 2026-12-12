using System.Collections.Generic;

namespace HalfSeen.Round
{
    public enum VoteVerdict
    {
        /// <summary>One player got the most votes.</summary>
        Player,
        /// <summary>"There was no traitor" got the most votes.</summary>
        NoTraitor,
        /// <summary>No single winner (or no votes at all).</summary>
        Tie
    }

    public readonly struct VoteResult
    {
        public readonly VoteVerdict Verdict;
        /// <summary>The voted-out player when Verdict is Player, otherwise 0.</summary>
        public readonly int Player;

        public VoteResult(VoteVerdict verdict, int player)
        {
            Verdict = verdict;
            Player = verdict == VoteVerdict.Player ? player : 0;
        }

        public static VoteResult Tie => new VoteResult(VoteVerdict.Tie, 0);
        public static VoteResult NoTraitor => new VoteResult(VoteVerdict.NoTraitor, 0);
        public static VoteResult Against(int player) => new VoteResult(VoteVerdict.Player, player);
    }

    /// <summary>
    /// Counts the vote (MASTER_PROMPT 7.7). Players are numbered from 1; choice 0 means
    /// "There was no traitor". No self-votes, one vote each, the most votes wins, a tie is a tie.
    /// Plain C# so it can be unit tested.
    /// </summary>
    public sealed class VoteCounter
    {
        public const int NoTraitorChoice = 0;

        private readonly HashSet<int> players;
        private readonly Dictionary<int, int> votes = new Dictionary<int, int>();

        public VoteCounter(IEnumerable<int> playerNumbers)
        {
            players = new HashSet<int>(playerNumbers);
        }

        public int PlayerCount => players.Count;
        public int VotesCast => votes.Count;
        public bool EveryoneVoted => votes.Count == players.Count;
        public IReadOnlyDictionary<int, int> Votes => votes;

        public bool HasVoted(int voter) => votes.ContainsKey(voter);

        /// <summary>True if the vote counted. Refuses unknown voters, self-votes, unknown choices and second votes.</summary>
        public bool Cast(int voter, int choice)
        {
            if (!players.Contains(voter) || votes.ContainsKey(voter)) return false;
            if (choice == voter) return false;
            if (choice != NoTraitorChoice && !players.Contains(choice)) return false;
            votes[voter] = choice;
            return true;
        }

        public VoteResult Tally()
        {
            var counts = new Dictionary<int, int>();
            foreach (int choice in votes.Values)
                counts[choice] = counts.TryGetValue(choice, out int n) ? n + 1 : 1;

            int best = -1, bestCount = 0;
            bool tie = false;
            foreach (KeyValuePair<int, int> entry in counts)
            {
                if (entry.Value > bestCount)
                {
                    best = entry.Key;
                    bestCount = entry.Value;
                    tie = false;
                }
                else if (entry.Value == bestCount)
                {
                    tie = true;
                }
            }

            if (bestCount == 0 || tie) return VoteResult.Tie;
            return best == NoTraitorChoice ? VoteResult.NoTraitor : VoteResult.Against(best);
        }
    }
}
