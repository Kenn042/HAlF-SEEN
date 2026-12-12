using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using HalfSeen.Core;
using HalfSeen.Round;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HalfSeen.Player
{
    /// <summary>Mouse look. Yaw turns the body (synced by NetworkTransform), pitch tilts the eye.</summary>
    public class PlayerLook : NetworkBehaviour
    {
        private const float MaxPitch = 85f;
        private const float PitchSendStep = 0.5f;
        private const float RemoteSmoothing = 15f;

        [SerializeField] private BalanceConfig config;
        [SerializeField] private Transform eye;
        [SerializeField] private Camera eyeCamera;
        [SerializeField] private AudioListener listener;

        private readonly SyncVar<float> syncedPitch = new SyncVar<float>();
        private float pitch;
        private float lastSentPitch;

        public Transform Eye => eye;
        /// <summary>Current pitch in degrees (smoothed for remote players).</summary>
        public float Pitch => pitch;
        public Camera EyeCamera => eyeCamera;

        /// <summary>Owner only. Used by the automatic test.</summary>
        public void SetPitch(float value) => pitch = Mathf.Clamp(value, -MaxPitch, MaxPitch);

        public override void OnStartClient()
        {
            if (!IsOwner) return;

            foreach (Camera other in Camera.allCameras) other.enabled = false;
            eyeCamera.enabled = true;
            listener.enabled = true;
            SetCursorLocked(true);
            TimeManager.OnTick += SendPitch;
        }

        public override void OnStopClient()
        {
            if (TimeManager != null) TimeManager.OnTick -= SendPitch;
        }

        private void Update()
        {
            if (!IsClientStarted) return;
            if (IsOwner) ReadMouse();
            else pitch = Mathf.Lerp(pitch, syncedPitch.Value, Time.deltaTime * RemoteSmoothing);
            eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void ReadMouse()
        {
            // The vote and result screens need a free cursor.
            RoundManager round = RoundManager.Instance;
            if (round != null && (round.Phase == RoundPhase.Vote || round.Phase == RoundPhase.Result ||
                                  round.Phase == RoundPhase.Replay))
            {
                if (Cursor.lockState != CursorLockMode.None) SetCursorLocked(false);
                return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);

            if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;
            Vector2 delta = Mouse.current.delta.ReadValue() * config.mouseSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -MaxPitch, MaxPitch);
        }

        private void SendPitch()
        {
            if (Mathf.Abs(pitch - lastSentPitch) < PitchSendStep) return;
            lastSentPitch = pitch;
            ServerSetPitch(pitch);
        }

        [ServerRpc]
        private void ServerSetPitch(float value, Channel channel = Channel.Unreliable)
        {
            syncedPitch.Value = Mathf.Clamp(value, -MaxPitch, MaxPitch);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
