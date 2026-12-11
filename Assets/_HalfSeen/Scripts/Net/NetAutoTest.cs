#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using HalfSeen.Core;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Net
{
    /// <summary>
    /// Unattended network test, development builds only.
    /// "-hs-host 2" hosts and starts once 2 players joined; "-hs-join 127.0.0.1" joins;
    /// "-hs-shot file.png" saves a screenshot two seconds into the heist.
    /// </summary>
    public class NetAutoTest : MonoBehaviour
    {
        private int startAt;
        private float nextLog;
        private string shotPath;
        private float heistSince = -1f;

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
            bool heist = round != null && round.Phase == RoundPhase.Heist;
            if (heist && heistSince < 0f) heistSince = Time.time;
            if (shotPath != null && heist && Time.time - heistSince > 2f)
            {
                ScreenCapture.CaptureScreenshot(shotPath);
                Debug.Log("[HALF-SEEN] TEST screenshot " + shotPath);
                shotPath = null;
            }

            FirstPersonController me = FirstPersonController.Local;
            if (me != null && heist && shotPath == null) me.Move(new Vector2(0f, Mathf.Sin(Time.time) * 2f));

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
            foreach (PlayerIdentity p in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
                line += $" | P{p.Number}{(p.IsOwner ? "*" : "")} {p.Role} {p.transform.position:F2}";
            Debug.Log(line);
        }
    }
}
#endif
