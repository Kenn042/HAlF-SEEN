using System;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Loot
{
    /// <summary>
    /// On the player. ATLAS presses E to pick up or drop the loot. While this machine owns the
    /// loot, a PD spring pulls it towards a point in front of the camera (MASTER_PROMPT 7.1).
    /// </summary>
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerLook), typeof(PlayerIdentity))]
    public class CarryInteractor : NetworkBehaviour
    {
        private const float AimAngle = 35f;

        [SerializeField] private BalanceConfig config;

        private FirstPersonController movement;
        private PlayerIdentity identity;
        private Transform eye;
        private CharacterController controller;
        private bool ignoringLoot;

        /// <summary>The prompt the HUD shows for the local player, or empty.</summary>
        public static string Prompt { get; private set; } = string.Empty;

        /// <summary>Raised locally when a non-ATLAS player tries to pick the loot up.</summary>
        public static event Action RefusedNotAtlas;

        public static CarryInteractor Local { get; private set; }

        public bool IsCarrying => FragileLoot.Instance != null && FragileLoot.Instance.IsOwner && IsOwner;

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            identity = GetComponent<PlayerIdentity>();
            eye = GetComponent<PlayerLook>().Eye;
            controller = GetComponent<CharacterController>();
        }

        public override void OnStartClient()
        {
            if (!IsOwner) return;
            Local = this;
            movement.InteractPressed += Interact;
        }

        public override void OnStopClient()
        {
            if (!IsOwner) return;
            movement.InteractPressed -= Interact;
            if (Local == this) Local = null;
            Prompt = string.Empty;
        }

        /// <summary>Owner only: what pressing E does right now.</summary>
        public void Interact()
        {
            if (CanExtract())
            {
                RoundManager.Instance.RequestExtract();
                return;
            }
            FragileLoot loot = FragileLoot.Instance;
            if (loot == null || loot.IsShattered) return;

            if (IsCarrying)
            {
                loot.RequestDrop();
                return;
            }
            if (loot.IsCarried || !LootInReach(loot)) return;
            if (identity.Role != RoleType.Atlas)
            {
                RefusedNotAtlas?.Invoke();
                return;
            }
            loot.RequestPickUp();
        }

        /// <summary>ATLAS stands on the lift with the loot aboard (MASTER_PROMPT 7.7).</summary>
        private bool CanExtract()
        {
            RoundManager round = RoundManager.Instance;
            ExtractionLift lift = ExtractionLift.Instance;
            return identity.Role == RoleType.Atlas && round != null && round.Phase == RoundPhase.Heist &&
                   lift != null && lift.Contains(transform.position) && lift.LootAboard;
        }

        private bool LootInReach(FragileLoot loot)
        {
            if (Vector3.Distance(eye.position, loot.transform.position) > config.interactRange) return false;
            // Must be looking roughly at it, with nothing in between.
            Vector3 toLoot = loot.transform.position - eye.position;
            if (Vector3.Angle(eye.forward, toLoot) > AimAngle) return false;
            return !Physics.Linecast(eye.position, loot.transform.position, 1 << GameLayers.Environment,
                QueryTriggerInteraction.Ignore);
        }

        private void Update()
        {
            if (!IsOwner) return;
            FragileLoot loot = FragileLoot.Instance;
            if (CanExtract()) Prompt = UIText.ExtractPrompt;
            else if (loot == null || loot.IsShattered) Prompt = string.Empty;
            else if (IsCarrying) Prompt = UIText.DropLoot;
            else if (!loot.IsCarried && LootInReach(loot))
                Prompt = identity.Role == RoleType.Atlas ? UIText.PickUpLoot : UIText.OnlyAtlasCanCarry;
            else Prompt = string.Empty;

            UpdateCollisionWithLoot(loot);
        }

        /// <summary>The carrier walks through the loot instead of pushing it.</summary>
        private void UpdateCollisionWithLoot(FragileLoot loot)
        {
            bool wanted = loot != null && IsCarrying;
            if (wanted == ignoringLoot || loot == null) return;
            ignoringLoot = wanted;
            Physics.IgnoreCollision(controller, loot.Collider, wanted);
        }

        private void FixedUpdate()
        {
            if (!IsCarrying) return;
            FragileLoot loot = FragileLoot.Instance;
            Rigidbody body = loot.Body;
            if (body.isKinematic) return;

            Vector3 target = eye.position + eye.forward * config.carryDistance;
            Vector3 offset = target - body.position;
            if (offset.magnitude > config.carryBreakDistance)
            {
                loot.RequestDrop();
                return;
            }
            Vector3 force = config.kP * offset - config.kD * body.linearVelocity;
            body.AddForce(Vector3.ClampMagnitude(force, config.maxCarryForce), ForceMode.Force);
        }
    }
}
