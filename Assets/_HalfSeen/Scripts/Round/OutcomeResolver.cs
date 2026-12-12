using HalfSeen.Core;

namespace HalfSeen.Round
{
    /// <summary>The numbers the outcome table needs, copied from BalanceConfig.</summary>
    public readonly struct OutcomeRules
    {
        public readonly float WinThreshold;
        public readonly float CleanThreshold;
        public readonly float PartialShare;
        public readonly float StartValue;

        public OutcomeRules(float winThreshold, float cleanThreshold, float partialShare, float startValue)
        {
            WinThreshold = winThreshold;
            CleanThreshold = cleanThreshold;
            PartialShare = partialShare;
            StartValue = startValue;
        }
    }

    public readonly struct OutcomeResult
    {
        public readonly Outcome Outcome;
        public readonly float TeamPayout;
        /// <summary>Only meaningful when there was a traitor.</summary>
        public readonly float AgentPayout;
        public readonly bool TraitorFound;

        public OutcomeResult(Outcome outcome, float teamPayout, float agentPayout, bool traitorFound)
        {
            Outcome = outcome;
            TeamPayout = teamPayout;
            AgentPayout = agentPayout;
            TraitorFound = traitorFound;
        }
    }

    /// <summary>
    /// The outcome table of MASTER_PROMPT 7.8, exactly. Plain C# so every row can be unit tested.
    /// </summary>
    public static class OutcomeResolver
    {
        /// <param name="traitor">Player number of the traitor, or 0 if there was none.</param>
        /// <param name="v">Loot value at the lift divided by the start value (0-1).</param>
        public static OutcomeResult Resolve(int traitor, float v, VoteResult vote, OutcomeRules rules)
        {
            float start = rules.StartValue;
            bool win = v >= rules.WinThreshold;
            bool clean = v >= rules.CleanThreshold;

            if (traitor != 0)
            {
                // "Not found" = votes went to another player, to "No traitor", or ended in a tie.
                bool found = vote.Verdict == VoteVerdict.Player && vote.Player == traitor;
                if (win && found)
                    return new OutcomeResult(clean ? Outcome.CleanHeist : Outcome.TeamWin, v * start, 0f, true);
                if (win)
                    return new OutcomeResult(Outcome.HiddenAgent, v * start * rules.PartialShare,
                        v * start * (1f - rules.PartialShare), false);
                if (found)
                    return new OutcomeResult(Outcome.PyrrhicDraw, 0f, 0f, true);
                return new OutcomeResult(Outcome.AuditVictory, 0f, start * rules.WinThreshold, false);
            }

            if (!win) return new OutcomeResult(Outcome.FailedHeist, 0f, 0f, false);
            // With no traitor, only voting a player out is a mistake; "No traitor" and a tie are not.
            if (vote.Verdict == VoteVerdict.Player)
                return new OutcomeResult(Outcome.ParanoiaComedy, v * start * rules.PartialShare, 0f, false);
            return new OutcomeResult(clean ? Outcome.CleanHeist : Outcome.TeamWin, v * start, 0f, false);
        }
    }
}
