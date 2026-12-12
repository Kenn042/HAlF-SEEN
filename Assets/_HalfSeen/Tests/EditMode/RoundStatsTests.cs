using HalfSeen.Stats;
using NUnit.Framework;

namespace HalfSeen.Tests
{
    public class RoundStatsTests
    {
        [Test]
        public void Most_PicksHighest_LowestNumberOnTie()
        {
            var stats = new RoundStats();
            stats.AddLaserHit(3);
            stats.AddLaserHit(2);
            stats.AddLaserHit(3);
            stats.AddLaserHit(2);
            Assert.IsTrue(RoundStats.Most(stats.LaserHits, out int player, out int count));
            Assert.AreEqual(2, player);
            Assert.AreEqual(2, count);
        }

        [Test]
        public void Most_IsFalseWhenEmpty()
        {
            Assert.IsFalse(RoundStats.Most(new RoundStats().WrongCodes, out _, out _));
        }

        [Test]
        public void HitsWithoutAPlayer_AreIgnored()
        {
            var stats = new RoundStats();
            stats.AddLaserHit(0);
            Assert.AreEqual(0, RoundStats.Total(stats.LaserHits));
        }

        [Test]
        public void Damage_CountsOnlyRealLosses()
        {
            var stats = new RoundStats();
            stats.AddDamage(1500f);
            stats.AddDamage(0f);
            stats.AddDamage(250.5f);
            Assert.AreEqual(2, stats.DamageEvents);
            Assert.AreEqual(1750.5f, stats.DamageTotal, 0.001f);
        }

        [Test]
        public void Arrays_RoundTrip()
        {
            var stats = new RoundStats { SecondsUsed = 92f };
            stats.AddLaserHit(1);
            stats.AddWrongCode(3);
            stats.AddPing(2);
            stats.AddPing(2);
            int[] players = { 1, 2, 3 };
            RoundStats back = RoundStats.FromArrays(players, RoundStats.ToArray(stats.LaserHits, players),
                RoundStats.ToArray(stats.WrongCodes, players), RoundStats.ToArray(stats.Pings, players), 0, 0f, 92f);
            Assert.AreEqual(1, RoundStats.CountOf(back.LaserHits, 1));
            Assert.AreEqual(1, RoundStats.CountOf(back.WrongCodes, 3));
            Assert.AreEqual(2, RoundStats.CountOf(back.Pings, 2));
            Assert.AreEqual(92f, back.SecondsUsed);
        }
    }
}
