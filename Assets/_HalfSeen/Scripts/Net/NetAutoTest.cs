#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using HalfSeen.Core;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Net
{
    /// <summary>
    /// Unattended network test, development builds only.
    /// "-hs-host 2" hosts and starts once 2 players joined; "-hs-join 127.0.0.1" joins;
    /// "-hs-shot file.png" saves a screenshot two seconds into the heist;
    /// "-hs-carry" runs the loot test (ATLAS lifts, sets down, then rams a wall; others try to lift).
    /// </summary>
    public class NetAutoTest : MonoBehaviour
    {
        private int startAt;
        private float nextLog;
        private string shotPath;
        private float heistSince = -1f;
        private bool carryTest;
        private bool carryRunning;
        private float sprintUntil;
        private int forceAtlas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            string[] args = Environment.GetCommandLineArgs();
            int host = Array.IndexOf(args, "-hs-host");
            int join = Array.IndexOf(args, "-hs-join");
            if (host < 0 && join < 0) return;

            var test = new GameObject("NetAutoTest").AddComponent<NetAutoTest>();
            DontDestroyOnLoad(test.gameObject);
            if (host >= 0) test.startAt = int.Parse(args[host + 1]);
            int shot = Array.IndexOf(args, "-hs-shot");
            if (shot >= 0) test.shotPath = args[shot + 1];
            test.carryTest = Array.IndexOf(args, "-hs-carry") >= 0;
            int atlas = Array.IndexOf(args, "-hs-atlas");
            if (atlas >= 0) test.forceAtlas = int.Parse(args[atlas + 1]);
            test.StartCoroutine(test.Connect(join >= 0 ? args[join + 1] : null));
        }

        private IEnumerator Connect(string ip)
        {
            yield return null;
            if (ip == null) LanLobby.Instance.Host();
            else LanLobby.Instance.Join(ip);
        }

        private void Update()
        {
            LanLobby lobby = LanLobby.Instance;
            if (lobby == null) return;
            if (startAt > 0 && lobby.PlayerCount >= startAt && lobby.CanStart) lobby.StartGame();

            RoundManager round = RoundManager.Instance;
            if (forceAtlas > 0 && round != null && round.IsServerInitialized && round.Phase == RoundPhase.Briefing)
                ForceAtlas();
            bool heist = round != null && round.Phase == RoundPhase.Heist;
            if (heist && heistSince < 0f) heistSince = Time.time;
            if (shotPath != null && heist && Time.time - heistSince > 2f)
            {
                ScreenCapture.CaptureScreenshot(shotPath);
                Debug.Log("[HALF-SEEN] TEST screenshot " + shotPath);
                shotPath = null;
            }

            FirstPersonController me = FirstPersonController.Local;
            if (carryTest)
            {
                if (me != null && heist && !carryRunning && Time.time - heistSince > 1f)
                {
                    carryRunning = true;
                    StartCoroutine(RunCarryTest(me));
                }
                if (me != null && Time.time < sprintUntil) me.Move(new Vector2(0f, 5.5f));
            }
            else if (me != null && heist && shotPath == null) me.Move(new Vector2(0f, Mathf.Sin(Time.time) * 2f));

            if (Time.time < nextLog) return;
            nextLog = Time.time + 1f;
            string line = $"[HALF-SEEN] TEST lobby={lobby.PlayerCount} me={lobby.LocalPlayerNumber} status='{lobby.Status}'";
            if (round != null) line += $" phase={round.Phase} left={round.SecondsLeft}";
            PlayerLook look = me != null ? me.GetComponent<PlayerLook>() : null;
            if (look != null)
            {
                int mask = look.EyeCamera.cullingMask;
                line += $" role={PlayerIdentity.Local.Role} seesLasers={(mask >> GameLayers.LaserVisuals) & 1} seesCodes={(mask >> GameLayers.CipherUV) & 1}";
            }
            FragileLoot loot = FragileLoot.Instance;
            if (loot != null) line += $" loot=${loot.Value:F0} carried={loot.IsCarried} mine={loot.IsOwner} lootPos={loot.transform.position:F2}";
            foreach (PlayerIdentity p in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
                line += $" | P{p.Number}{(p.IsOwner ? "*" : "")} {p.Role} {p.transform.position:F2}";
            Debug.Log(line);
        }

        private IEnumerator RunCarryTest(FirstPersonController me)
        {
            PlayerIdentity identity = me.GetComponent<PlayerIdentity>();
            PlayerLook look = me.GetComponent<PlayerLook>();
            CarryInteractor carry = me.GetComponent<CarryInteractor>();
            FragileLoot loot = FragileLoot.Instance;
            bool atlas = identity.Role == RoleType.Atlas;

            float x = atlas ? 0f : identity.Number % 2 == 0 ? 1.4f : -1.4f;
            Teleport(me, new Vector3(x, 0.05f, atlas ? 48f : 49f), 0f);
            look.SetPitch(10f);
            yield return new WaitForSeconds(1f);

            if (!atlas)
            {
                me.transform.rotation = Quaternion.LookRotation(new Vector3(-x, 0f, 1f));
                CarryInteractor.RefusedNotAtlas += () => Debug.Log("[HALF-SEEN] TEST refused: " + CarryInteractor.Prompt);
                yield return new WaitForSeconds(0.5f);
                carry.Interact();
                yield return new WaitForSeconds(1f);
                Debug.Log($"[HALF-SEEN] TEST non-atlas carried={loot.IsCarried} prompt='{CarryInteractor.Prompt}'");
                Teleport(me, new Vector3(x * 2f, 0.05f, 46f), 0f); // out of ATLAS's way
                yield break;
            }

            yield return new WaitForSeconds(2f); // let the others try first
            carry.Interact();
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=lifted carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");

            yield return TurnPitch(look, 10f, 60f);
            yield return new WaitForSeconds(2f);
            carry.Interact();
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=setDown carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");

            carry.Interact();
            yield return new WaitForSeconds(1f);
            yield return TurnPitch(look, 60f, 0f);
            yield return new WaitForSeconds(2f);
            Debug.Log($"[HALF-SEEN] TEST step=lifted2 carrying={carry.IsCarrying} loot=${loot.Value:F0}");

            // Turn to the vault's east wall (clear of the pedestal) and run into it.
            for (int i = 0; i < 90; i++)
            {
                me.transform.Rotate(0f, 1f, 0f);
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSeconds(1f);
            Debug.Log($"[HALF-SEEN] TEST step=turned carrying={carry.IsCarrying} loot=${loot.Value:F0}");
            sprintUntil = Time.time + 2f;
            yield return new WaitForSeconds(4f);
            Debug.Log($"[HALF-SEEN] TEST step=rammed carrying={carry.IsCarrying} loot=${loot.Value:F0} pos={loot.transform.position:F2}");
        }

        /// <summary>Host only: swaps roles so player number forceAtlas is ATLAS.</summary>
        private void ForceAtlas()
        {
            PlayerIdentity[] players = PlayerIdentity.AllSortedByNumber();
            PlayerIdentity wanted = Array.Find(players, p => p.Number == forceAtlas);
            PlayerIdentity current = Array.Find(players, p => p.Role == RoleType.Atlas);
            if (wanted == null || current == null) return;
            if (wanted != current)
            {
                RoleType swapped = wanted.Role;
                wanted.ServerSetRole(RoleType.Atlas);
                current.ServerSetRole(swapped);
                Debug.Log($"[HALF-SEEN] TEST forced ATLAS to P{forceAtlas}");
            }
            forceAtlas = 0;
        }

        /// <summary>Tilts the view at a mouse-like 40 degrees per second.</summary>
        private static IEnumerator TurnPitch(PlayerLook look, float from, float to)
        {
            const float DegreesPerSecond = 40f;
            for (float t = 0f; t < 1f; t += Time.deltaTime * DegreesPerSecond / Mathf.Abs(to - from))
            {
                look.SetPitch(Mathf.Lerp(from, to, t));
                yield return null;
            }
            look.SetPitch(to);
        }

        private static void Teleport(FirstPersonController me, Vector3 position, float yaw)
        {
            var controller = me.GetComponent<CharacterController>();
            controller.enabled = false;
            me.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
        }
    }
}
#endif
