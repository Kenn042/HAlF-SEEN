using System.Collections.Generic;

namespace HalfSeen.Stats
{
    /// <summary>Counts for one round: laser hits, wrong codes and pings per player, loot damage, heist time. Plain C#.</summary>
    public sealed class RoundStats
    {
        private readonly Dictionary<int, int> laserHits = new Dictionary<int, int>();
        private readonly Dictionary<int, int> wrongCodes = new Dictionary<int, int>();
        private readonly Dictionary<int, int> pings = new Dictionary<int, int>();

        public int DamageEvents { get; private set; }
        public float DamageTotal { get; private set; }
        public float SecondsUsed { get; set; }

        public IReadOnlyDictionary<int, int> LaserHits => laserHits;
        public IReadOnlyDictionary<int, int> WrongCodes => wrongCodes;
        public IReadOnlyDictionary<int, int> Pings => pings;

        public void AddLaserHit(int player) => Add(laserHits, player);
        public void AddWrongCode(int player) => Add(wrongCodes, player);
        public void AddPing(int player) => Add(pings, player);

        public void AddDamage(float amount)
        {
            if (amount <= 0f) return;
            DamageEvents++;
            DamageTotal += amount;
        }

        public static int CountOf(IReadOnlyDictionary<int, int> counts, int player) =>
            counts.TryGetValue(player, out int n) ? n : 0;

        public static int Total(IReadOnlyDictionary<int, int> counts)
        {
            int sum = 0;
            foreach (int n in counts.Values) sum += n;
            return sum;
        }

        /// <summary>The player with the highest count (lowest number on a tie). False if nobody has any.</summary>
        public static bool Most(IReadOnlyDictionary<int, int> counts, out int player, out int count)
        {
            player = 0;
            count = 0;
            foreach (KeyValuePair<int, int> entry in counts)
            {
                if (entry.Value > count || (entry.Value == count && entry.Value > 0 && entry.Key < player))
                {
                    player = entry.Key;
                    count = entry.Value;
                }
            }
            return count > 0;
        }

        /// <summary>Per-player counts in the order of the given player numbers, for sending and logging.</summary>
        public static int[] ToArray(IReadOnlyDictionary<int, int> counts, int[] players)
        {
            var result = new int[players.Length];
            for (int i = 0; i < players.Length; i++) result[i] = CountOf(counts, players[i]);
            return result;
        }

        public static RoundStats FromArrays(int[] players, int[] hits, int[] wrong, int[] pinged,
            int damageEvents, float damageTotal, float secondsUsed)
        {
            var stats = new RoundStats { DamageEvents = damageEvents, DamageTotal = damageTotal, SecondsUsed = secondsUsed };
            for (int i = 0; i < players.Length; i++)
            {
                if (hits[i] > 0) stats.laserHits[players[i]] = hits[i];
                if (wrong[i] > 0) stats.wrongCodes[players[i]] = wrong[i];
                if (pinged[i] > 0) stats.pings[players[i]] = pinged[i];
            }
            return stats;
        }

        private static void Add(Dictionary<int, int> counts, int player)
        {
            if (player <= 0) return;
            counts[player] = CountOf(counts, player) + 1;
        }
    }
}
