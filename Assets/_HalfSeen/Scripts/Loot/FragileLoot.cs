using System;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using HalfSeen.Replay;
using UnityEngine;

namespace HalfSeen.Loot
{
    /// <summary>
    /// The fragile loot. The host owns the value; whoever simulates the rigidbody (ATLAS while
    /// carrying, otherwise the host) measures impacts and reports them. See MASTER_PROMPT 7.1.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FragileLoot : NetworkBehaviour
    {
        [SerializeField] private BalanceConfig config;
        [SerializeField] private CrackVisuals visuals;

        private readonly SyncVar<float> value = new SyncVar<float>();
        private readonly SyncVar<bool> shattered = new SyncVar<bool>();
        private Rigidbody body;
        private float normalAngularDamping;

        public static FragileLoot Instance { get; private set; }

        /// <summary>Raised on every machine when the value changes: (previous, next).</summary>
        public event Action<float, float> ValueChanged;

        public float Value => value.Value;
        public float Fraction => config.lootStartValue > 0f ? value.Value / config.lootStartValue : 0f;
        public bool IsShattered => shattered.Value;
        public bool IsCarried => Owner.IsValid;
        public Rigidbody Body => body;
        public Collider Collider { get; private set; }

        /// <summary>True on the one machine that runs this rigidbody's physics.</summary>
        private bool Simulating => IsCarried ? IsOwner : IsServerInitialized;

        private void Awake()
        {
            Instance = this;
            body = GetComponent<Rigidbody>();
            Collider = GetComponent<Collider>();
            body.mass = config.lootMass;
            normalAngularDamping = body.angularDamping;
            value.OnChange += (previous, next, asServer) =>
            {
                if (asServer && IsClientStarted) return; // the host hears this twice
                visuals.SetFraction(Fraction);
                ValueChanged?.Invoke(previous, next);
            };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public override void OnStartServer()
        {
            value.Value = config.lootStartValue;
        }

        public override void OnStartClient()
        {
            visuals.SetFraction(Fraction);
        }

        public override void OnOwnershipClient(NetworkConnection prevOwner)
        {
            body.angularDamping = IsOwner ? config.carryAngularDamping : normalAngularDamping;
            if (!shattered.Value) SoundFx.PlayAt(Owner.IsValid ? Sound.PickUp : Sound.Drop, transform.position);
        }

        // ---------- Picking up and dropping ----------

        /// <summary>Asks the host to let the local player carry the loot.</summary>
        public void RequestPickUp() => ServerPickUp();

        /// <summary>Owner only: gives the loot back to the host, keeping its current velocity.</summary>
        public void RequestDrop()
        {
            if (IsOwner) ServerDrop(body.linearVelocity);
        }

        [ServerRpc(RequireOwnership = false)]
        private void ServerPickUp(NetworkConnection sender = null)
        {
            if (IsCarried || shattered.Value || sender == null) return;
            if (RoundManager.Instance == null || RoundManager.Instance.Phase != RoundPhase.Heist) return;

            PlayerIdentity player = PlayerIdentity.ForConnection(sender);
            if (player == null || player.Role != RoleType.Atlas) return;
            // The client checks the range too; allow some slack for latency.
            if (Vector3.Distance(player.transform.position, transform.position) > config.interactRange * 2f) return;

            GiveOwnership(sender);
            Debug.Log($"[HALF-SEEN] Loot picked up by P{player.Number}");
        }

        [ServerRpc]
        private void ServerDrop(Vector3 velocity)
        {
            RemoveOwnership();
            // The host simulates from now on; keep the momentum ATLAS gave it.
            body.isKinematic = false;
            body.linearVelocity = velocity;
            Debug.Log("[HALF-SEEN] Loot dropped");
        }

        /// <summary>Server only: drops the loot if its carrier left.</summary>
        public void ServerForceDrop()
        {
            if (IsCarried) RemoveOwnership();
        }

        // ---------- Damage ----------

        private void OnCollisionEnter(Collision collision)
        {
            if (!IsSpawned || !Simulating || shattered.Value) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed <= config.vMin) return;
            float damage = (speed - config.vMin) * config.lootFragility * config.damagePerMs;
            ContactPoint contact = collision.GetContact(0);
            Vector3 localPoint = transform.InverseTransformPoint(contact.point);
            Vector3 localNormal = transform.InverseTransformDirection(contact.normal);

            if (IsServerInitialized) ServerApplyDamage(damage, localPoint, localNormal, speed);
            else ServerReportDamage(damage, localPoint, localNormal, speed);
        }

        [ServerRpc]
        private void ServerReportDamage(float damage, Vector3 localPoint, Vector3 localNormal, float speed)
        {
            ServerApplyDamage(damage, localPoint, localNormal, speed);
        }

        /// <summary>Server only. Damage in dollars; the hit point is in the loot's local space.</summary>
        public void ServerApplyDamage(float damage, Vector3 localPoint, Vector3 localNormal, float speed)
        {
            if (!IsServerInitialized || shattered.Value) return;
            damage = Mathf.Clamp(damage, 0f, config.maxDamagePerHit);
            if (damage <= 0f) return;
            ServerSubtract(damage, localPoint, localNormal, $"impact {speed:F1} m/s");
        }

        private void ServerSubtract(float amount, Vector3 localPoint, Vector3 localNormal, string reason)
        {
            float lost = Mathf.Min(amount, value.Value);
            value.Value = Mathf.Max(0f, value.Value - amount);
            Debug.Log($"[HALF-SEEN] Loot {reason}: -${amount:F0}, now ${value.Value:F0}");
            ObserversShowCrack(localPoint, localNormal);
            ReplayRecorder.ServerEvent(ReplayEventType.LootDamage, 0, transform.TransformPoint(localPoint), lost);

            if (value.Value > 0f) return;
            shattered.Value = true;
            RemoveOwnership();
            ObserversShatter();
            Debug.Log("[HALF-SEEN] Loot shattered");
            // RoundManager sees IsShattered and ends the heist with V = 0.
        }

        /// <summary>Server only: a fixed penalty, e.g. a laser hit. The point is in world space.</summary>
        public void ServerApplyPenalty(float amount, Vector3 worldPoint, string reason)
        {
            if (!IsServerInitialized || shattered.Value || amount <= 0f) return;
            Vector3 localPoint = transform.InverseTransformPoint(ClosestSurfacePoint(worldPoint));
            ServerSubtract(amount, localPoint, -localPoint.normalized, reason);
        }

        private Vector3 ClosestSurfacePoint(Vector3 worldPoint)
        {
            Vector3 point = Collider.ClosestPoint(worldPoint);
            // ClosestPoint returns the point itself when it is inside; push it out to the surface.
            if ((point - worldPoint).sqrMagnitude > 0.0001f) return point;
            Vector3 fromCenter = worldPoint - transform.position;
            return Collider.ClosestPoint(transform.position + fromCenter.normalized * 2f);
        }

        [ObserversRpc]
        private void ObserversShowCrack(Vector3 localPoint, Vector3 localNormal)
        {
            visuals.AddCrackMark(localPoint, localNormal);
        }

        [ObserversRpc(BufferLast = true)]
        private void ObserversShatter()
        {
            visuals.Shatter();
            body.isKinematic = true;
            Collider.enabled = false;
        }
    }
}
