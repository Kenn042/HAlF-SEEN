#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using HalfSeen.Player;
using UnityEngine;

namespace HalfSeen.Net
{
    /// <summary>
    /// Unattended network test, development builds only.
    /// "-hs-host 2" hosts and starts once 2 players joined; "-hs-join 127.0.0.1" joins.
    /// </summary>
    public class NetAutoTest : MonoBehaviour
    {
        private int startAt;
        private float nextLog;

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

            FirstPersonController me = FirstPersonController.Local;
            if (me != null) me.Move(new Vector2(0f, Mathf.Sin(Time.time) * 2f));

            if (Time.time < nextLog) return;
            nextLog = Time.time + 1f;
            string line = $"[HALF-SEEN] TEST lobby={lobby.PlayerCount} me={lobby.LocalPlayerNumber} status='{lobby.Status}'";
            foreach (PlayerIdentity p in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
                line += $" | P{p.Number}{(p.IsOwner ? "*" : "")} {p.transform.position:F2}";
            Debug.Log(line);
        }
    }
}
#endif
