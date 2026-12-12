using System.Collections.Generic;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Round;
using HalfSeen.Replay;
using UnityEngine;

namespace HalfSeen.Lasers
{
    /// <summary>
    /// One laser beam along its local +Z. The host moves it (ping-pong) and raycasts every
    /// FixedUpdate; every machine draws the beam locally. See MASTER_PROMPT 7.2.
    /// </summary>
    public class LaserEmitter : NetworkBehaviour
    {
        [SerializeField] private BalanceConfig config;
        [SerializeField] private LineRenderer beam;        // LaserVisuals layer: PRISM only
        [SerializeField] private LineRenderer pingOutline; // Default layer: everyone, during a ping
        [SerializeField] private LaserHitFx hitFx;
        [Tooltip("Local offset of the far end of the ping-pong movement. Zero = static.")]
        [SerializeField] private Vector3 moveOffset;
        [Tooltip("Seconds for one full back-and-forth.")]
        [SerializeField] private float movePeriod = 4f;

        private static readonly List<LaserEmitter> all = new List<LaserEmitter>();
        private Vector3 startPosition;
        private float nextHitTime;
        private float pingUntil;

        public static IReadOnlyList<LaserEmitter> All => all;

        /// <summary>Where the beam ends on this machine (for tests and the replay later).</summary>
        public Vector3 BeamEnd { get; private set; }
        public LineRenderer Beam => beam;
        public LineRenderer PingOutline => pingOutline;
        public string BlockedBy { get; private set; } = string.Empty;

        private void Awake()
        {
            startPosition = transform.position;
            pingOutline.enabled = false;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void FixedUpdate()
        {
            if (!IsServerInitialized) return;
            Move();
            if (RoundManager.Instance == null || RoundManager.Instance.Phase != RoundPhase.Heist) return;
            if (Time.time < nextHitTime) return;
            if (!Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, config.laserMaxLength,
                    GameLayers.LaserHitMask, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.gameObject.layer == GameLayers.Environment) return; // walls block lasers

            nextHitTime = Time.time + config.laserHitCooldown;
            ServerPunish(hit);
        }

        /// <summary>Host only: ping-pong between the start point and start + moveOffset.</summary>
        private void Move()
        {
            if (moveOffset == Vector3.zero || movePeriod <= 0f) return;
            float t = Mathf.PingPong(Time.time * 2f / movePeriod, 1f);
            transform.position = startPosition + Vector3.Lerp(Vector3.zero, moveOffset, Mathf.SmoothStep(0f, 1f, t));
        }

        private void ServerPunish(RaycastHit hit)
        {
            FragileLoot loot = FragileLoot.Instance;
            PlayerIdentity player = hit.collider.GetComponentInParent<PlayerIdentity>();
            bool hitLoot = loot != null && hit.collider == loot.Collider;
            bool hitCarrier = player != null && loot != null && loot.IsCarried && loot.Owner == player.Owner;

            if ((hitLoot || hitCarrier) && loot != null)
                loot.ServerApplyPenalty(config.laserPenaltyValue, hit.point, $"laser {name}");

            if (player != null)
            {
                // Push the player back the way they were facing, across the beam (not along it).
                Vector3 back = Vector3.ProjectOnPlane(-player.transform.forward, transform.forward);
                back.y = 0f;
                if (back.sqrMagnitude < 0.0001f) back = Vector3.ProjectOnPlane(Vector3.forward, transform.forward);
                TargetKnockback(player.Owner, back.normalized * config.laserKnockback);
            }

            ReplayRecorder.ServerEvent(ReplayEventType.LaserHit, player != null ? player.Number : 0, hit.point);
            string target = hitLoot ? "loot" : player != null ? $"P{player.Number}" : hit.collider.name;
            Debug.Log($"[HALF-SEEN] Laser {name} hit {target}{(hitLoot || hitCarrier ? " (penalty)" : "")}");
            ObserversHitFx(hit.point);
        }

        [TargetRpc]
        private void TargetKnockback(FishNet.Connection.NetworkConnection connection, Vector3 velocity)
        {
            if (FirstPersonController.Local != null) FirstPersonController.Local.AddKnockback(velocity);
        }

        [ObserversRpc]
        private void ObserversHitFx(Vector3 point)
        {
            hitFx.Play(point);
            Debug.Log($"[HALF-SEEN] Spark from {name}");
        }

        /// <summary>Local: shows this beam's outline to everyone on this machine.</summary>
        public void ShowPing(float seconds) => pingUntil = Time.time + seconds;

        private void LateUpdate()
        {
            Vector3 origin = transform.position;
            bool hitSomething = Physics.Raycast(origin, transform.forward, out RaycastHit hit, config.laserMaxLength,
                GameLayers.LaserHitMask, QueryTriggerInteraction.Ignore);
            BeamEnd = hitSomething ? hit.point : origin + transform.forward * config.laserMaxLength;
            BlockedBy = hitSomething ? hit.collider.name : string.Empty;

            beam.SetPosition(0, origin);
            beam.SetPosition(1, BeamEnd);
            pingOutline.enabled = Time.time < pingUntil;
            if (!pingOutline.enabled) return;
            pingOutline.SetPosition(0, origin);
            pingOutline.SetPosition(1, BeamEnd);
        }
    }
}
