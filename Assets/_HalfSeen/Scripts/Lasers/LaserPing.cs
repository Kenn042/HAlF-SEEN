using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using HalfSeen.Replay;
using UnityEngine;

namespace HalfSeen.Lasers
{
    /// <summary>
    /// PRISM's ability (Q): every laser's outline becomes visible to everyone for pingDuration
    /// seconds, then a cooldown. The host checks the role and the cooldown. See MASTER_PROMPT 7.3.
    /// </summary>
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerIdentity))]
    public class LaserPing : NetworkBehaviour
    {
        [SerializeField] private BalanceConfig config;

        private FirstPersonController movement;
        private PlayerIdentity identity;
        private float serverReadyAt;
        private float localReadyAt;

        /// <summary>Raised on every machine when a ping starts.</summary>
        public static event System.Action<int> PingStarted;

        /// <summary>Seconds of cooldown left for the local player (0 = ready).</summary>
        public static float LocalCooldownLeft { get; private set; }

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            identity = GetComponent<PlayerIdentity>();
        }

        public override void OnStartClient()
        {
            if (IsOwner) movement.AbilityPressed += Request;
        }

        public override void OnStopClient()
        {
            if (IsOwner) movement.AbilityPressed -= Request;
        }

        /// <summary>Owner only.</summary>
        public void Request()
        {
            if (identity.Role != RoleType.Prism || Time.time < localReadyAt) return;
            ServerPing();
        }

        [ServerRpc]
        private void ServerPing()
        {
            if (identity.Role != RoleType.Prism || Time.time < serverReadyAt) return;
            if (RoundManager.Instance == null || RoundManager.Instance.Phase != RoundPhase.Heist) return;
            serverReadyAt = Time.time + config.pingDuration + config.pingCooldown;
            Debug.Log($"[HALF-SEEN] Laser Ping by P{identity.Number}");
            ReplayRecorder.ServerEvent(ReplayEventType.Ping, identity.Number, transform.position);
            ObserversPing();
        }

        [ObserversRpc]
        private void ObserversPing()
        {
            foreach (LaserEmitter laser in LaserEmitter.All) laser.ShowPing(config.pingDuration);
            if (IsOwner) localReadyAt = Time.time + config.pingDuration + config.pingCooldown;
            PingStarted?.Invoke(identity.Number);
            Debug.Log($"[HALF-SEEN] Ping shown for {LaserEmitter.All.Count} laser(s)");
        }

        private void Update()
        {
            if (IsOwner) LocalCooldownLeft = Mathf.Max(0f, localReadyAt - Time.time);
        }
    }
}
