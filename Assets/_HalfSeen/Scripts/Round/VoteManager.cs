using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Core;
using HalfSeen.Player;
using UnityEngine;

namespace HalfSeen.Round
{
    /// <summary>
    /// The vote after the heist (MASTER_PROMPT 7.7). The host counts; everyone only sees how many have voted,
    /// never whom they voted for, until the Result screen.
    /// </summary>
    public class VoteManager : NetworkBehaviour
    {
        private readonly SyncVar<int> votesCast = new SyncVar<int>();
        private readonly SyncVar<int> voters = new SyncVar<int>();
        private VoteCounter counter;

        public static VoteManager Instance { get; private set; }

        /// <summary>Raised on every machine when the count or the local vote changes.</summary>
        public event Action Changed;

        public int VotesCast => votesCast.Value;
        public int Voters => voters.Value;
        /// <summary>What this machine's player voted for, or -1 before voting.</summary>
        public int LocalChoice { get; private set; } = -1;
        public bool LocalHasVoted => LocalChoice >= 0;

        /// <summary>Host only.</summary>
        public VoteCounter ServerCounter => counter;
        public bool ServerEveryoneVoted => counter != null && counter.EveryoneVoted;

        private void Awake()
        {
            Instance = this;
            votesCast.OnChange += (previous, next, asServer) => Changed?.Invoke();
            voters.OnChange += (previous, next, asServer) => Changed?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Host only: opens a fresh vote for these player numbers.</summary>
        public void ServerOpen(IEnumerable<int> playerNumbers)
        {
            if (!IsServerInitialized) return;
            counter = new VoteCounter(playerNumbers);
            voters.Value = counter.PlayerCount;
            votesCast.Value = 0;
            ObserversReset();
        }

        /// <summary>Any client: votes for a player number, or VoteCounter.NoTraitorChoice.</summary>
        public void Vote(int choice) => ServerCast(choice);

        [ServerRpc(RequireOwnership = false)]
        private void ServerCast(int choice, NetworkConnection sender = null)
        {
            if (counter == null || RoundManager.Instance == null || RoundManager.Instance.Phase != RoundPhase.Vote) return;
            PlayerIdentity player = PlayerIdentity.ForConnection(sender);
            if (player == null || !counter.Cast(player.Number, choice)) return;

            votesCast.Value = counter.VotesCast;
            TargetVoteAccepted(sender, choice);
            Debug.Log($"[HALF-SEEN] P{player.Number} voted ({counter.VotesCast}/{counter.PlayerCount})");
        }

        [TargetRpc]
        private void TargetVoteAccepted(NetworkConnection conn, int choice)
        {
            LocalChoice = choice;
            Changed?.Invoke();
        }

        [ObserversRpc]
        private void ObserversReset()
        {
            LocalChoice = -1;
            Changed?.Invoke();
        }
    }
}
