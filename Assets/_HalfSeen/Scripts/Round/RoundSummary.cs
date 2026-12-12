using HalfSeen.Core;

namespace HalfSeen.Round
{
    /// <summary>What the Result screen shows. Sent to everyone once the vote is counted.</summary>
    public sealed class RoundSummary
    {
        public Outcome Outcome;
        public float V;
        public float TeamPayout;
        public float AgentPayout;
        /// <summary>The traitor's player number, or 0 if there was none.</summary>
        public int Traitor;
        public int[] Voters;
        /// <summary>Choice per voter: a player number, or VoteCounter.NoTraitorChoice.</summary>
        public int[] Choices;

        /// <summary>The choice of this player, or -1 if they did not vote.</summary>
        public int ChoiceOf(int voter)
        {
            for (int i = 0; i < Voters.Length; i++)
                if (Voters[i] == voter) return Choices[i];
            return -1;
        }
    }
}
