using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Core;
using HalfSeen.Round;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HalfSeen.Player
{
    /// <summary>Owner-driven walking, sprinting and crouching.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : NetworkBehaviour
    {
        private const float GroundStick = -2f;
        private const float EyeBelowTop = 0.15f;
        private const float WalkStepDistance = 1.55f;
        private const float SprintStepDistance = 1.85f;
        private const float CrouchStepDistance = 1.2f;

        [SerializeField] private BalanceConfig config;
        [SerializeField] private Transform eye;
        [SerializeField] private Transform visuals;

        private readonly SyncVar<bool> syncedCrouch = new SyncVar<bool>();
        private CharacterController controller;
        private bool localCrouch;
        private float verticalSpeed;
        private Vector3 knockback;
        private float stepDistance;
        private bool rightStep;

        /// <summary>The player controlled on this machine, if any.</summary>
        public static FirstPersonController Local { get; private set; }

        public event Action InteractPressed;
        public event Action AbilityPressed;

        public bool IsCrouching => IsOwner ? localCrouch : syncedCrouch.Value;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        public override void OnStartClient()
        {
            if (IsOwner) Local = this;
        }

        public override void OnStopClient()
        {
            if (Local == this) Local = null;
            stepDistance = 0f;
            rightStep = false;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) ReadInput();
            ApplyHeight();
        }

        private void ReadInput()
        {
            Keyboard keys = Keyboard.current;
            Vector2 move = Vector2.zero;
            bool sprint = false;

            bool canMove = RoundManager.Instance == null || RoundManager.Instance.PlayersCanMove;
            if (keys != null && canMove && Cursor.lockState == CursorLockMode.Locked)
            {
                move.x = (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f);
                move.y = (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f);
                sprint = keys.leftShiftKey.isPressed;
                SetCrouch(keys.leftCtrlKey.isPressed);
                if (keys.eKey.wasPressedThisFrame) InteractPressed?.Invoke();
                if (keys.qKey.wasPressedThisFrame) AbilityPressed?.Invoke();
            }

            float speed = localCrouch ? config.crouchSpeed : sprint ? config.sprintSpeed : config.walkSpeed;
            Vector3 previousPosition = transform.position;
            Move(Vector2.ClampMagnitude(move, 1f) * speed);
            PlayFootsteps(move, transform.position - previousPosition, sprint);
        }

        private void PlayFootsteps(Vector2 input, Vector3 displacement, bool sprint)
        {
            if (input == Vector2.zero || !controller.isGrounded)
            {
                stepDistance = 0f;
                return;
            }

            float interval = localCrouch ? CrouchStepDistance : sprint ? SprintStepDistance : WalkStepDistance;
            displacement.y = 0f;
            stepDistance += displacement.magnitude;
            if (stepDistance < interval) return;

            stepDistance %= interval;
            rightStep = !rightStep;
            float volume = localCrouch ? 0.12f : sprint ? 0.32f : 0.23f;
            SoundFx.Play2D(rightStep ? Sound.StepRight : Sound.StepLeft, volume);
        }

        /// <summary>Moves relative to the facing direction, in m/s.</summary>
        public void Move(Vector2 velocity)
        {
            verticalSpeed = controller.isGrounded ? GroundStick : verticalSpeed + config.gravity * Time.deltaTime;
            Vector3 world = transform.TransformDirection(velocity.x, 0f, velocity.y) + knockback;
            knockback *= Mathf.Exp(-config.knockbackDecay * Time.deltaTime);
            if (knockback.sqrMagnitude < 0.01f) knockback = Vector3.zero;
            world.y = verticalSpeed;
            controller.Move(world * Time.deltaTime);
        }

        /// <summary>Owner only: a push in m/s that fades out.</summary>
        public void AddKnockback(Vector3 velocity)
        {
            velocity.y = 0f;
            knockback += velocity;
        }

        private void SetCrouch(bool wanted)
        {
            if (wanted == localCrouch || (!wanted && CeilingAbove())) return;
            localCrouch = wanted;
            ServerSetCrouch(wanted);
        }

        private bool CeilingAbove()
        {
            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (config.crouchHeight - radius);
            return Physics.SphereCast(origin, radius, Vector3.up, out _,
                config.standHeight - config.crouchHeight, 1 << GameLayers.Environment);
        }

        [ServerRpc]
        private void ServerSetCrouch(bool value)
        {
            syncedCrouch.Value = value;
        }

        private void ApplyHeight()
        {
            float target = IsCrouching ? config.crouchHeight : config.standHeight;
            if (Mathf.Approximately(controller.height, target)) return;

            controller.height = target;
            controller.center = Vector3.up * (target * 0.5f);
            eye.localPosition = Vector3.up * (target - EyeBelowTop);
            visuals.localScale = new Vector3(1f, target / config.standHeight, 1f);
        }
    }
}
