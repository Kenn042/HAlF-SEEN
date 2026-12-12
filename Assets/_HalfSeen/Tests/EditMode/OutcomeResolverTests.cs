using HalfSeen.Core;
using HalfSeen.Round;
using NUnit.Framework;

namespace HalfSeen.Tests
{
    /// <summary>Every row of the outcome table (MASTER_PROMPT 7.8) plus the edge cases.</summary>
    public class OutcomeResolverTests
    {
        private const float Start = 25000f;
        private const int Traitor = 2;
        private const int Innocent = 3;
        private static readonly OutcomeRules Rules = new OutcomeRules(0.40f, 0.70f, 0.50f, Start);

        private static OutcomeResult Resolve(int traitor, float v, VoteResult vote) =>
            OutcomeResolver.Resolve(traitor, v, vote, Rules);

        private static void AssertResult(OutcomeResult result, Outcome outcome, float team, float agent)
        {
            Assert.AreEqual(outcome, result.Outcome);
            Assert.AreEqual(team, result.TeamPayout, 0.01f, "team payout");
            Assert.AreEqual(agent, result.AgentPayout, 0.01f, "agent payout");
        }

        // ----- Traitor exists -----

        [Test]
        public void Row1_Traitor_Clean_Found_IsCleanHeist() =>
            AssertResult(Resolve(Traitor, 0.9f, VoteResult.Against(Traitor)), Outcome.CleanHeist, 0.9f * Start, 0f);

        [Test]
        public void Row2_Traitor_Win_Found_IsTeamWin() =>
            AssertResult(Resolve(Traitor, 0.5f, VoteResult.Against(Traitor)), Outcome.TeamWin, 0.5f * Start, 0f);

        [Test]
        public void Row3_Traitor_Win_NotFound_IsHiddenAgent() =>
            AssertResult(Resolve(Traitor, 0.8f, VoteResult.Against(Innocent)), Outcome.HiddenAgent,
                0.8f * Start * 0.5f, 0.8f * Start * 0.5f);

        [Test]
        public void Row4_Traitor_Lose_Found_IsPyrrhicDraw() =>
            AssertResult(Resolve(Traitor, 0.2f, VoteResult.Against(Traitor)), Outcome.PyrrhicDraw, 0f, 0f);

        [Test]
        public void Row5_Traitor_Lose_NotFound_IsAuditVictory() =>
            AssertResult(Resolve(Traitor, 0.2f, VoteResult.NoTraitor), Outcome.AuditVictory, 0f, Start * 0.40f);

        // ----- No traitor -----

        [Test]
        public void Row6_NoTraitor_Clean_VotedNoTraitor_IsCleanHeist() =>
            AssertResult(Resolve(0, 0.95f, VoteResult.NoTraitor), Outcome.CleanHeist, 0.95f * Start, 0f);

        [Test]
        public void Row7_NoTraitor_Win_VotedNoTraitor_IsTeamWin() =>
            AssertResult(Resolve(0, 0.6f, VoteResult.NoTraitor), Outcome.TeamWin, 0.6f * Start, 0f);

        [Test]
        public void Row8_NoTraitor_Win_InnocentOut_IsParanoiaComedy() =>
            AssertResult(Resolve(0, 0.9f, VoteResult.Against(Innocent)), Outcome.ParanoiaComedy, 0.9f * Start * 0.5f, 0f);

        [TestCase(VoteVerdict.NoTraitor)]
        [TestCase(VoteVerdict.Player)]
        [TestCase(VoteVerdict.Tie)]
        public void Row9_NoTraitor_Lose_AnyVote_IsFailedHeist(VoteVerdict verdict) =>
            AssertResult(Resolve(0, 0.3f, new VoteResult(verdict, Innocent)), Outcome.FailedHeist, 0f, 0f);

        // ----- Edge cases -----

        [Test]
        public void V_ExactlyWinThreshold_Wins() =>
            AssertResult(Resolve(Traitor, 0.40f, VoteResult.Against(Traitor)), Outcome.TeamWin, 0.40f * Start, 0f);

        [Test]
        public void V_ExactlyCleanThreshold_IsClean() =>
            AssertResult(Resolve(Traitor, 0.70f, VoteResult.Against(Traitor)), Outcome.CleanHeist, 0.70f * Start, 0f);

        [Test]
        public void V_JustBelowWinThreshold_Loses() =>
            Assert.AreEqual(Outcome.FailedHeist, Resolve(0, 0.3999f, VoteResult.NoTraitor).Outcome);

        [Test]
        public void V_JustBelowCleanThreshold_IsTeamWin() =>
            Assert.AreEqual(Outcome.TeamWin, Resolve(0, 0.6999f, VoteResult.NoTraitor).Outcome);

        [Test]
        public void V_ValueRatioOfWinThreshold_Wins()
        {
            // The game computes V as value / start; 10,000 / 25,000 must count as exactly 0.40.
            Assert.AreEqual(Outcome.TeamWin, Resolve(0, 10000f / Start, VoteResult.NoTraitor).Outcome);
        }

        [Test]
        public void V_Zero_WithTraitorNotFound_IsAuditVictory() =>
            AssertResult(Resolve(Traitor, 0f, VoteResult.Tie), Outcome.AuditVictory, 0f, Start * 0.40f);

        [Test]
        public void V_Zero_WithTraitorFound_IsPyrrhicDraw() =>
            AssertResult(Resolve(Traitor, 0f, VoteResult.Against(Traitor)), Outcome.PyrrhicDraw, 0f, 0f);

        [Test]
        public void V_Zero_NoTraitor_IsFailedHeist() =>
            Assert.AreEqual(Outcome.FailedHeist, Resolve(0, 0f, VoteResult.NoTraitor).Outcome);

        [Test]
        public void Traitor_Tie_CountsAsNotFound() =>
            Assert.AreEqual(Outcome.HiddenAgent, Resolve(Traitor, 0.9f, VoteResult.Tie).Outcome);

        [Test]
        public void Traitor_VotedNoTraitor_CountsAsNotFound() =>
            Assert.AreEqual(Outcome.HiddenAgent, Resolve(Traitor, 0.9f, VoteResult.NoTraitor).Outcome);

        [Test]
        public void NoTraitor_Tie_IsNotParanoia() =>
            Assert.AreEqual(Outcome.CleanHeist, Resolve(0, 0.9f, VoteResult.Tie).Outcome);
    }
}
