using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Cipher;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Roles;
using UnityEngine;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace HalfSeen.Round
{
    /// <summary>
    /// Host-driven round state, synced to everyone. Phase 4 covers Briefing and Heist;
    /// Vote, Result and Replay follow in Phase 8.
    /// </summary>
    public class RoundManager : NetworkBehaviour
    {
        [SerializeField] private BalanceConfig config;

        private readonly SyncVar<RoundPhase> phase = new SyncVar<RoundPhase>(RoundPhase.Waiting);
        private readonly SyncVar<int> secondsLeft = new SyncVar<int>();
        private readonly System.Random random = new System.Random();
        private float phaseEndTime;

        public static RoundManager Instance { get; private set; }

        /// <summary>Raised on every machine when the phase changes.</summary>
        public event Action PhaseChanged;

        public RoundPhase Phase => phase.Value;
        public int SecondsLeft => secondsLeft.Value;
        public bool PlayersCanMove => Phase == RoundPhase.Heist;

        private void Awake()
        {
            Instance = this;
            phase.OnChange += (previous, next, asServer) => PhaseChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Host only: called once every player has spawned.</summary>
        public void ServerBeginRound()
        {
            if (!IsServerInitialized) return;
            if (CipherWall.Instance != null) CipherWall.Instance.ServerNewCode();
            ServerAssignRoles();
            Enter(RoundPhase.Briefing, config.ActiveBriefingSeconds);
        }

        private void ServerAssignRoles()
        {
            PlayerIdentity[] players = PlayerIdentity.AllSortedByNumber();
            RoleType[] roles = RoleAssigner.Assign(players.Length, random);
            for (int i = 0; i < players.Length; i++) players[i].ServerSetRole(roles[i]);
            Debug.Log("[HALF-SEEN] Roles assigned: " + string.Join(", ", roles));
            if (CipherWall.Instance != null) CipherWall.Instance.ServerSendCode();
        }

        private void Update()
        {
            if (!IsServerInitialized) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) ServerAssignRoles();
#endif
            if (Phase != RoundPhase.Briefing && Phase != RoundPhase.Heist) return;

            float left = Mathf.Max(0f, phaseEndTime - Time.time);
            secondsLeft.Value = Mathf.CeilToInt(left);
            if (left > 0f) return;

            if (Phase == RoundPhase.Briefing) Enter(RoundPhase.Heist, config.ActiveRoundSeconds);
            // Heist time-out is handled in Phase 8.
        }

        /// <summary>Host only: takes time off the heist clock (wrong code alarm).</summary>
        public void ServerReduceTime(float seconds)
        {
            if (!IsServerInitialized || Phase != RoundPhase.Heist) return;
            phaseEndTime -= seconds;
            secondsLeft.Value = Mathf.CeilToInt(Mathf.Max(0f, phaseEndTime - Time.time));
        }

        private void Enter(RoundPhase next, float seconds)
        {
            phaseEndTime = Time.time + seconds;
            secondsLeft.Value = Mathf.CeilToInt(seconds);
            phase.Value = next;
            Debug.Log($"[HALF-SEEN] Phase {next} ({seconds:F0} s)");
        }
    }
}
