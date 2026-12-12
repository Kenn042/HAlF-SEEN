using System;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using TMPro;
using HalfSeen.Replay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HalfSeen.Cipher
{
    /// <summary>
    /// Keypad by the vault door. Any player looking at it types digits. The host checks the code:
    /// right opens the door, wrong sounds the alarm and costs time. The last entry is shown to all.
    /// </summary>
    public class CodePanel : NetworkBehaviour
    {
        private const float AimAngle = 30f;
        private const float DoorRise = 3.2f;

        [SerializeField] private BalanceConfig config;
        [SerializeField] private TextMeshPro display;
        [SerializeField] private TextMeshPro logText;
        [SerializeField] private Transform door;
        [SerializeField] private AlarmFx alarm;

        private readonly SyncVar<bool> doorOpen = new SyncVar<bool>();
        private bool doorSoundPlayed;
        private string typed = string.Empty;
        private float serverLockedUntil;
        private float logUntil;
        private float alarmUntil;
        private Vector3 doorClosedPosition;
        private float doorProgress;

        public static CodePanel Instance { get; private set; }

        /// <summary>Raised on every machine after an entry: (code, player number, correct).</summary>
        public static event Action<string, int, bool> CodeEntered;

        public bool DoorOpen => doorOpen.Value;
        public bool LocalPlayerAtPanel { get; private set; }
        public string LogLine => Time.time < logUntil ? logText.text : string.Empty;
        public bool AlarmActive => Time.time < alarmUntil;

        private void Awake()
        {
            Instance = this;
            doorClosedPosition = door.position;
            logText.text = string.Empty;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- Local input ----------

        private void Update()
        {
            UpdateDoor();
            logText.gameObject.SetActive(Time.time < logUntil);

            PlayerLook look = FirstPersonController.Local != null ? FirstPersonController.Local.GetComponent<PlayerLook>() : null;
            LocalPlayerAtPanel = look != null && !DoorOpen && InReach(look.Eye) && CanUseNow();
            if (LocalPlayerAtPanel) ReadDigits();
            else typed = string.Empty;
            RefreshDisplay();
        }

        private bool CanUseNow() =>
            RoundManager.Instance != null && RoundManager.Instance.Phase == RoundPhase.Heist && !AlarmActive;

        private bool InReach(Transform eye)
        {
            Vector3 toPanel = transform.position - eye.position;
            return toPanel.magnitude <= config.interactRange && Vector3.Angle(eye.forward, toPanel) <= AimAngle;
        }

        private void ReadDigits()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            for (int digit = 0; digit <= 9; digit++)
            {
                if (!keys[Key.Digit0 + digit].wasPressedThisFrame && !keys[Key.Numpad0 + digit].wasPressedThisFrame) continue;
                if (typed.Length < CipherWall.CodeLength) typed += digit;
            }
            if (keys.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
            if ((keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) && typed.Length == CipherWall.CodeLength)
            {
                Submit(typed);
                typed = string.Empty;
            }
        }

        private void RefreshDisplay()
        {
            if (DoorOpen) display.text = UIText.DoorOpen;
            else if (AlarmActive) display.text = UIText.PanelLocked;
            else if (typed.Length > 0) display.text = typed.PadRight(CipherWall.CodeLength, '_');
            else display.text = UIText.PanelIdle;
        }

        /// <summary>Sends a code to the host. Also used by the automatic test.</summary>
        public void Submit(string code) => ServerSubmit(code);

        // ---------- Host ----------

        [ServerRpc(RequireOwnership = false)]
        private void ServerSubmit(string code, NetworkConnection sender = null)
        {
            if (doorOpen.Value || Time.time < serverLockedUntil || sender == null) return;
            if (code == null || code.Length != CipherWall.CodeLength) return;
            RoundManager round = RoundManager.Instance;
            if (round == null || round.Phase != RoundPhase.Heist) return;
            PlayerIdentity player = PlayerIdentity.ForConnection(sender);
            if (player == null) return;
            // The client checks the distance too; allow some slack for latency.
            if (Vector3.Distance(player.transform.position, transform.position) > config.interactRange * 2f) return;

            bool correct = CipherWall.Instance != null && code == CipherWall.Instance.ServerCode;
            ReplayRecorder.ServerEvent(correct ? ReplayEventType.PanelEntry : ReplayEventType.WrongCode,
                player.Number, transform.position);
            int secondsLeft = round.SecondsLeft;
            if (correct)
            {
                doorOpen.Value = true;
                Debug.Log($"[HALF-SEEN] Vault opened by P{player.Number}");
            }
            else
            {
                serverLockedUntil = Time.time + config.alarmSeconds;
                round.ServerReduceTime(config.alarmPenaltySeconds);
                Debug.Log($"[HALF-SEEN] Wrong code {code} by P{player.Number}: alarm, -{config.alarmPenaltySeconds:F0} s");
            }
            ObserversEntry(code, player.Number, secondsLeft, correct);
        }

        [ObserversRpc]
        private void ObserversEntry(string code, int playerNumber, int secondsLeft, bool correct)
        {
            logText.text = UIText.PanelLog(code, playerNumber, secondsLeft, correct);
            logUntil = Time.time + config.panelLogSeconds;
            if (!correct)
            {
                alarmUntil = Time.time + config.alarmSeconds;
                alarm.Play(config.alarmSeconds);
            }
            CodeEntered?.Invoke(code, playerNumber, correct);
            Debug.Log("[HALF-SEEN] Panel log: " + logText.text);
        }

        // ---------- Door ----------

        private void UpdateDoor()
        {
            float target = doorOpen.Value ? 1f : 0f;
            if (doorOpen.Value && !doorSoundPlayed)
            {
                doorSoundPlayed = true;
                SoundFx.PlayAt(Sound.DoorOpen, door.position);
            }
            if (Mathf.Approximately(doorProgress, target)) return;
            doorProgress = Mathf.MoveTowards(doorProgress, target, Time.deltaTime / config.doorOpenSeconds);
            door.position = doorClosedPosition + Vector3.up * (DoorRise * Mathf.SmoothStep(0f, 1f, doorProgress));
        }
    }
}
