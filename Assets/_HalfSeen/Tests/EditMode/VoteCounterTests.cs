using HalfSeen.Round;
using NUnit.Framework;

namespace HalfSeen.Tests
{
    public class VoteCounterTests
    {
        private static VoteCounter ThreePlayers() => new VoteCounter(new[] { 1, 2, 3 });

        [Test]
        public void SelfVote_IsRejected()
        {
            VoteCounter counter = ThreePlayers();
            Assert.IsFalse(counter.Cast(2, 2));
            Assert.IsFalse(counter.HasVoted(2));
        }

        [Test]
        public void SecondVote_IsRejected()
        {
            VoteCounter counter = ThreePlayers();
            Assert.IsTrue(counter.Cast(1, 2));
            Assert.IsFalse(counter.Cast(1, 3));
            Assert.AreEqual(2, counter.Votes[1]);
        }

        [Test]
        public void UnknownVoterOrChoice_IsRejected()
        {
            VoteCounter counter = ThreePlayers();
            Assert.IsFalse(counter.Cast(4, 1));
            Assert.IsFalse(counter.Cast(1, 7));
            Assert.AreEqual(0, counter.VotesCast);
        }

        [Test]
        public void Majority_AgainstPlayer_Wins()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, 2);
            counter.Cast(3, 2);
            counter.Cast(2, VoteCounter.NoTraitorChoice);
            VoteResult result = counter.Tally();
            Assert.AreEqual(VoteVerdict.Player, result.Verdict);
            Assert.AreEqual(2, result.Player);
        }

        [Test]
        public void Majority_NoTraitor_Wins()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, VoteCounter.NoTraitorChoice);
            counter.Cast(2, VoteCounter.NoTraitorChoice);
            counter.Cast(3, 1);
            Assert.AreEqual(VoteVerdict.NoTraitor, counter.Tally().Verdict);
        }

        [Test]
        public void ThreeWaySplit_IsTie()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, 2);
            counter.Cast(2, 3);
            counter.Cast(3, VoteCounter.NoTraitorChoice);
            Assert.AreEqual(VoteVerdict.Tie, counter.Tally().Verdict);
        }

        [Test]
        public void OneEach_TwoVotes_IsTie()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, 2);
            counter.Cast(2, 1);
            Assert.AreEqual(VoteVerdict.Tie, counter.Tally().Verdict);
        }

        [Test]
        public void NoVotes_IsTie() => Assert.AreEqual(VoteVerdict.Tie, ThreePlayers().Tally().Verdict);

        [Test]
        public void MissingVoter_StillCountsTheOthers()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, 3);
            Assert.IsFalse(counter.EveryoneVoted);
            Assert.AreEqual(3, counter.Tally().Player);
        }

        [Test]
        public void EveryoneVoted_WhenAllCast()
        {
            VoteCounter counter = ThreePlayers();
            counter.Cast(1, 2);
            counter.Cast(2, 3);
            counter.Cast(3, 1);
            Assert.IsTrue(counter.EveryoneVoted);
        }
    }
}
