using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Cipher;
using HalfSeen.Core;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Roles;
using HalfSeen.Replay;
using UnityEngine;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace HalfSeen.Round
{
    /// <summary>
    /// Host-driven round state machine (MASTER_PROMPT 7.7): Briefing, Heist, Vote, Result.
    /// The traitor is known only to the host and, through a TargetRpc, to the traitor themself.
    /// </summary>
    [RequireComponent(typeof(VoteManager))]
    public class RoundManager : NetworkBehaviour
    {
        [SerializeField] private BalanceConfig config;

        private readonly SyncVar<RoundPhase> phase = new SyncVar<RoundPhase>(RoundPhase.Waiting);
        private readonly SyncVar<int> secondsLeft = new SyncVar<int>();
        private readonly System.Random random = new System.Random();
        private VoteManager votes;
        private float phaseEndTime;
        /// <summary>Host only. Never synced.</summary>
        private int traitorNumber;
        private float heistV;
        private HeistEnd heistReason;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>Test hook: overrides the traitor choice on the host.</summary>
        public static TraitorOverride DevTraitor = TraitorOverride.None;
#endif

        public static RoundManager Instance { get; private set; }

        /// <summary>Raised on every machine when the phase changes.</summary>
        public event Action PhaseChanged;
        /// <summary>Raised on the traitor's machine when the secret briefing arrives (and when it is withdrawn).</summary>
        public event Action SecretChanged;
        /// <summary>Raised on every machine when the heist result or the round summary arrives.</summary>
        public event Action SummaryChanged;

        public RoundPhase Phase => phase.Value;
        public int SecondsLeft => secondsLeft.Value;
        public bool PlayersCanMove => Phase == RoundPhase.Heist;
        public float VoteSeconds => config.voteSeconds;
        public float StartValue => config.lootStartValue;
        public bool ReplayEnabled => config.replayEnabled;
        /// <summary>The traitor's number on the host (0 = none). Always 0 on clients: it is never synced.</summary>
        public int ServerTraitor => IsServerInitialized ? traitorNumber : 0;
        public float PingDuration => config.pingDuration;

        /// <summary>True only on the traitor's own machine.</summary>
        public bool LocalIsTraitor { get; private set; }
        public HeistEnd HeistEndReason { get; private set; }
        /// <summary>Loot value at the lift / start value, known to everyone once the heist ends.</summary>
        public float HeistV { get; private set; }
        /// <summary>Null until the vote is counted.</summary>
        public RoundSummary Summary { get; private set; }

        private void Awake()
        {
            Instance = this;
            votes = GetComponent<VoteManager>();
            phase.OnChange += (previous, next, asServer) => PhaseChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- Round start ----------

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
            ServerPickTraitor(players);
        }

        /// <summary>MASTER_PROMPT 7.5: only PRISM or CIPHER can be the traitor, never ATLAS.</summary>
        private void ServerPickTraitor(PlayerIdentity[] players)
        {
            TraitorOverride choice = config.ActiveTraitorOverride;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (DevTraitor != TraitorOverride.None) choice = DevTraitor;
#endif
            PlayerIdentity traitor = null;
            switch (choice)
            {
                case TraitorOverride.Prism:
                    traitor = Array.Find(players, p => p.Role == RoleType.Prism);
                    break;
                case TraitorOverride.Cipher:
                    traitor = Array.Find(players, p => p.Role == RoleType.Cipher);
                    break;
                case TraitorOverride.NoTraitor:
                    break;
                default:
                    PlayerIdentity[] candidates = Array.FindAll(players,
                        p => p.Role == RoleType.Prism || p.Role == RoleType.Cipher);
                    if (candidates.Length > 0 && random.NextDouble() < config.traitorChance)
                        traitor = candidates[random.Next(candidates.Length)];
                    break;
            }

            traitorNumber = traitor != null ? traitor.Number : 0;
            // Every player hears only about themself.
            foreach (PlayerIdentity p in players)
                if (p.Owner.IsValid) TargetSecretBriefing(p.Owner, p == traitor);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"[HALF-SEEN] Double Agent: {(traitorNumber != 0 ? "P" + traitorNumber : "none")}");
#else
            Debug.Log("[HALF-SEEN] Double Agent decided.");
#endif
        }

        [TargetRpc]
        private void TargetSecretBriefing(NetworkConnection conn, bool isTraitor)
        {
            LocalIsTraitor = isTraitor;
            SecretChanged?.Invoke();
        }

        // ---------- Heist end ----------

        /// <summary>ATLAS's client: ride the lift out with the loot.</summary>
        public void RequestExtract() => ServerExtract();

        [ServerRpc(RequireOwnership = false)]
        private void ServerExtract(NetworkConnection sender = null)
        {
            if (Phase != RoundPhase.Heist) return;
            PlayerIdentity player = PlayerIdentity.ForConnection(sender);
            ExtractionLift lift = ExtractionLift.Instance;
            if (player == null || player.Role != RoleType.Atlas || lift == null) return;
            if (!lift.Contains(player.transform.position) || !lift.LootAboard) return;
            ServerEndHeist(HeistEnd.Extracted, FragileLoot.Instance.Fraction);
        }

        private void ServerEndHeist(HeistEnd reason, float v)
        {
            heistV = Mathf.Clamp01(v);
            heistReason = reason;
            Debug.Log($"[HALF-SEEN] Heist over: {reason}, V = {heistV:F3}");
            ObserversHeistEnded(reason, heistV);
            if (ReplayRecorder.Instance != null) ReplayRecorder.Instance.ServerSend();

            var numbers = new List<int>();
            foreach (PlayerIdentity p in PlayerIdentity.AllSortedByNumber()) numbers.Add(p.Number);
            votes.ServerOpen(numbers);
            Enter(RoundPhase.Vote, config.voteSeconds);
        }

        [ObserversRpc(BufferLast = true)]
        private void ObserversHeistEnded(HeistEnd reason, float v)
        {
            HeistEndReason = reason;
            HeistV = v;
            if (reason == HeistEnd.Extracted) SoundFx.Play2D(Sound.Lift);
            SummaryChanged?.Invoke();
        }

        // ---------- Vote and result ----------

        private void ServerResolve()
        {
            VoteCounter counter = votes.ServerCounter;
            VoteResult vote = counter != null ? counter.Tally() : VoteResult.Tie;
            var rules = new OutcomeRules(config.winThreshold, config.cleanThreshold, config.partialShare, config.lootStartValue);
            OutcomeResult result = OutcomeResolver.Resolve(traitorNumber, heistV, vote, rules);

            var voterList = new List<int>();
            var choiceList = new List<int>();
            if (counter != null)
            {
                foreach (KeyValuePair<int, int> entry in counter.Votes)
                {
                    voterList.Add(entry.Key);
                    choiceList.Add(entry.Value);
                }
            }

            Debug.Log($"[HALF-SEEN] Outcome {result.Outcome}: vote {vote.Verdict} {vote.Player}, " +
                      $"team ${result.TeamPayout:F0}, agent ${result.AgentPayout:F0}");
            if (HalfSeen.Stats.RoundLogger.Instance != null)
                HalfSeen.Stats.RoundLogger.Instance.ServerFinish(result.Outcome, heistV, heistReason, traitorNumber,
                    result.TeamPayout, result.AgentPayout);
            ObserversResult(result.Outcome, heistV, result.TeamPayout, result.AgentPayout, traitorNumber,
                voterList.ToArray(), choiceList.ToArray());
            Enter(RoundPhase.Result, 0f);
        }

        [ObserversRpc(BufferLast = true)]
        private void ObserversResult(Outcome outcome, float v, float team, float agent, int traitor, int[] voters, int[] choices)
        {
            Summary = new RoundSummary
            {
                Outcome = outcome,
                V = v,
                TeamPayout = team,
                AgentPayout = agent,
                Traitor = traitor,
                Voters = voters ?? Array.Empty<int>(),
                Choices = choices ?? Array.Empty<int>()
            };
            SummaryChanged?.Invoke();
        }

        /// <summary>Host only: everyone watches the replay after the result.</summary>
        public void ServerShowReplay()
        {
            if (!IsServerInitialized || Phase != RoundPhase.Result || !config.replayEnabled) return;
            Enter(RoundPhase.Replay, 0f);
        }

        // ---------- Clock ----------

        private void Update()
        {
            if (!IsServerInitialized) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame && Phase == RoundPhase.Briefing)
                ServerAssignRoles();
#endif
            if (Phase == RoundPhase.Heist && FragileLoot.Instance != null && FragileLoot.Instance.IsShattered)
            {
                ServerEndHeist(HeistEnd.Shattered, 0f);
                return;
            }
            if (Phase == RoundPhase.Vote && votes.ServerEveryoneVoted)
            {
                ServerResolve();
                return;
            }
            if (Phase != RoundPhase.Briefing && Phase != RoundPhase.Heist && Phase != RoundPhase.Vote) return;

            float left = Mathf.Max(0f, phaseEndTime - Time.time);
            secondsLeft.Value = Mathf.CeilToInt(left);
            if (left > 0f) return;

            if (Phase == RoundPhase.Briefing) Enter(RoundPhase.Heist, config.ActiveRoundSeconds);
            else if (Phase == RoundPhase.Heist) ServerTimeUp();
            else ServerResolve();
        }

        /// <summary>MASTER_PROMPT 7.7: at time-out V counts only if the loot is already on the lift.</summary>
        private void ServerTimeUp()
        {
            ExtractionLift lift = ExtractionLift.Instance;
            bool aboard = lift != null && lift.LootAboard;
            ServerEndHeist(HeistEnd.TimeUp, aboard ? FragileLoot.Instance.Fraction : 0f);
        }

        /// <summary>Host only: takes time off the heist clock (wrong code alarm).</summary>
        public void ServerReduceTime(float seconds)
        {
            if (!IsServerInitialized || Phase != RoundPhase.Heist) return;
            phaseEndTime -= seconds;
            secondsLeft.Value = Mathf.CeilToInt(Mathf.Max(0f, phaseEndTime - Time.time));
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>Test hook, host only: ends the heist as if ATLAS reached the lift with this V.</summary>
        public void DevEndHeist(float v)
        {
            if (IsServerInitialized && Phase == RoundPhase.Heist) ServerEndHeist(HeistEnd.Extracted, v);
        }
#endif

        private void Enter(RoundPhase next, float seconds)
        {
            phaseEndTime = Time.time + seconds;
            secondsLeft.Value = Mathf.CeilToInt(seconds);
            phase.Value = next;
            Debug.Log($"[HALF-SEEN] Phase {next} ({seconds:F0} s)");
        }
    }
}
