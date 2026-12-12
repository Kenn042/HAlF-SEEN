using System;
using System.IO;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Replay;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Stats
{
    /// <summary>
    /// Host: counts what happens in the heist, writes one JSON file per round to
    /// persistentDataPath/rounds/, and sends the numbers to everyone for the Result screen.
    /// </summary>
    public class RoundLogger : NetworkBehaviour
    {
        private RoundStats serverStats = new RoundStats();
        private float heistStart = -1f;

        public static RoundLogger Instance { get; private set; }

        /// <summary>The round's stats on this machine, once the result is in.</summary>
        public RoundStats Stats { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsServerInitialized) return;
            RoundManager round = RoundManager.Instance;
            bool heist = round != null && round.Phase == RoundPhase.Heist;
            if (heist && heistStart < 0f)
            {
                heistStart = Time.time;
                serverStats = new RoundStats();
            }
            else if (!heist && heistStart >= 0f)
            {
                serverStats.SecondsUsed = Time.time - heistStart;
                heistStart = -1f;
            }
        }

        /// <summary>Host: one thing happened during the heist.</summary>
        public static void ServerNote(ReplayEventType type, int player, float amount)
        {
            RoundLogger logger = Instance;
            if (logger == null || !logger.IsServerInitialized || logger.heistStart < 0f) return;
            switch (type)
            {
                case ReplayEventType.LaserHit: logger.serverStats.AddLaserHit(player); break;
                case ReplayEventType.WrongCode: logger.serverStats.AddWrongCode(player); break;
                case ReplayEventType.Ping: logger.serverStats.AddPing(player); break;
                case ReplayEventType.LootDamage: logger.serverStats.AddDamage(amount); break;
            }
        }

        /// <summary>Host: called once the vote is counted.</summary>
        public void ServerFinish(Outcome outcome, float v, HeistEnd heistEnd, int traitor, float team, float agent)
        {
            if (!IsServerInitialized) return;
            if (heistStart >= 0f) serverStats.SecondsUsed = Time.time - heistStart;

            PlayerIdentity[] players = PlayerIdentity.AllSortedByNumber();
            var numbers = new int[players.Length];
            var roles = new string[players.Length];
            for (int i = 0; i < players.Length; i++)
            {
                numbers[i] = players[i].Number;
                roles[i] = players[i].Role.ToString();
            }
            int[] hits = RoundStats.ToArray(serverStats.LaserHits, numbers);
            int[] wrong = RoundStats.ToArray(serverStats.WrongCodes, numbers);
            int[] pings = RoundStats.ToArray(serverStats.Pings, numbers);

            Write(new RoundRecord
            {
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                players = numbers,
                roles = roles,
                traitor = traitor,
                v = v,
                outcome = outcome.ToString(),
                heistEnd = heistEnd.ToString(),
                teamPayout = team,
                agentPayout = agent,
                laserHits = hits,
                wrongCodes = wrong,
                pings = pings,
                damageEvents = serverStats.DamageEvents,
                damageTotal = serverStats.DamageTotal,
                secondsUsed = serverStats.SecondsUsed
            });
            ObserversStats(numbers, hits, wrong, pings, serverStats.DamageEvents, serverStats.DamageTotal, serverStats.SecondsUsed);
        }

        private static void Write(RoundRecord record)
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "rounds");
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, $"round_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                File.WriteAllText(path, JsonUtility.ToJson(record, true));
                Debug.Log("[HALF-SEEN] Round log written: " + path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HALF-SEEN] Could not write the round log: " + e.Message);
            }
        }

        [ObserversRpc(BufferLast = true)]
        private void ObserversStats(int[] players, int[] hits, int[] wrong, int[] pings,
            int damageEvents, float damageTotal, float secondsUsed)
        {
            Stats = RoundStats.FromArrays(players ?? Array.Empty<int>(), hits ?? Array.Empty<int>(),
                wrong ?? Array.Empty<int>(), pings ?? Array.Empty<int>(), damageEvents, damageTotal, secondsUsed);
        }

        [Serializable]
        private class RoundRecord
        {
            public string date;
            public int[] players;
            public string[] roles;
            public int traitor;
            public float v;
            public string outcome;
            public string heistEnd;
            public float teamPayout;
            public float agentPayout;
            public int[] laserHits;
            public int[] wrongCodes;
            public int[] pings;
            public int damageEvents;
            public float damageTotal;
            public float secondsUsed;
        }
    }
}
