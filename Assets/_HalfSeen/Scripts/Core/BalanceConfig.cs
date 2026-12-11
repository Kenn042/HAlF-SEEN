using UnityEngine;

namespace HalfSeen.Core
{
    /// <summary>Every tunable number in the game.</summary>
    [CreateAssetMenu(menuName = "HALF-SEEN/Balance Config", fileName = "BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Double Agent")]
        [Tooltip("Chance that a round has a traitor.")]
        [Range(0f, 1f)] public float traitorChance = 0.5f;
        [Tooltip("Fixes the traitor for a live demo. Ignored unless demoMode is on.")]
        public TraitorOverride forceTraitorForDemo = TraitorOverride.None;

        [Header("Outcome")]
        [Tooltip("Minimum loot value (0-1) for the team to win.")]
        [Range(0f, 1f)] public float winThreshold = 0.4f;
        [Tooltip("Minimum loot value (0-1) for a clean heist.")]
        [Range(0f, 1f)] public float cleanThreshold = 0.7f;
        [Tooltip("Team share of the money when the vote goes wrong.")]
        [Range(0f, 1f)] public float partialShare = 0.5f;

        [Header("Round timing (seconds)")]
        [Tooltip("Uses the short demo timings below.")]
        public bool demoMode = true;
        public float roundSeconds = 480f;
        public float demoRoundSeconds = 180f;
        public float briefingSeconds = 45f;
        public float demoBriefingSeconds = 20f;
        public float voteSeconds = 30f;
        [Tooltip("Time removed from the round by a wrong code.")]
        public float alarmPenaltySeconds = 45f;

        [Header("Loot")]
        [Tooltip("Starting value in dollars.")]
        public float lootStartValue = 25000f;
        [Tooltip("Impacts slower than this (m/s) do no damage.")]
        public float vMin = 1.8f;
        [Tooltip("Dollars lost per m/s above vMin.")]
        public float damagePerMs = 1200f;
        [Tooltip("Most dollars one hit can cost.")]
        public float maxDamagePerHit = 8000f;

        [Header("Carrying")]
        [Tooltip("Spring strength. Higher = snappier.")]
        public float kP = 120f;
        [Tooltip("Damping. Higher = less swing.")]
        public float kD = 18f;
        public float maxCarryForce = 900f;
        [Tooltip("Distance in front of ATLAS (m).")]
        public float carryDistance = 1.6f;
        [Tooltip("How close ATLAS must be to pick the loot up (m).")]
        public float interactRange = 2.5f;
        [Tooltip("The loot is dropped if it gets stuck this far from where ATLAS holds it (m).")]
        public float carryBreakDistance = 3f;
        [Tooltip("Stops the loot spinning while carried.")]
        public float carryAngularDamping = 6f;
        [Tooltip("Loot mass (kg). kP and kD are tuned for 1.")]
        public float lootMass = 1f;
        [Tooltip("How fragile the loot is. Multiplies impact damage.")]
        public float lootFragility = 1f;

        [Header("Lasers")]
        public float laserKnockback = 4f;
        [Tooltip("Dollars lost when a laser hits the loot or its carrier.")]
        public float laserPenaltyValue = 1500f;
        public float pingDuration = 3f;
        public float pingCooldown = 10f;
        [Tooltip("Seconds before the same laser can punish again.")]
        public float laserHitCooldown = 1f;
        [Tooltip("Longest beam (m).")]
        public float laserMaxLength = 12f;
        [Tooltip("How fast a knockback fades (1/s).")]
        public float knockbackDecay = 6f;

        [Header("Player movement")]
        public float walkSpeed = 3.5f;
        public float sprintSpeed = 5.5f;
        public float crouchSpeed = 2f;
        public float gravity = -15f;
        public float standHeight = 1.8f;
        public float crouchHeight = 1.1f;
        [Tooltip("Degrees per mouse count.")]
        public float mouseSensitivity = 0.1f;

        [Header("Code panel")]
        [Tooltip("How long the last entered code stays visible to everyone.")]
        public float panelLogSeconds = 10f;
        [Tooltip("How long the siren and red lights run after a wrong code (s). The panel is locked meanwhile.")]
        public float alarmSeconds = 5f;
        [Tooltip("Seconds the vault door takes to open.")]
        public float doorOpenSeconds = 1.5f;

        [Header("Replay")]
        public bool replayEnabled = true;
        public float replaySeconds = 15f;
        public int replayHz = 30;

        public float ActiveRoundSeconds => demoMode ? demoRoundSeconds : roundSeconds;
        public float ActiveBriefingSeconds => demoMode ? demoBriefingSeconds : briefingSeconds;
        public TraitorOverride ActiveTraitorOverride => demoMode ? forceTraitorForDemo : TraitorOverride.None;
    }
}
