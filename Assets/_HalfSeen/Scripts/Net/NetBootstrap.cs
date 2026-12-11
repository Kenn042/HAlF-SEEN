using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Object;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Net
{
    /// <summary>Host only: spawns the players once everyone has finished loading the Game scene.</summary>
    [RequireComponent(typeof(NetworkManager), typeof(LanLobby))]
    public class NetBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkObject playerPrefab;

        private readonly HashSet<NetworkConnection> loaded = new HashSet<NetworkConnection>();
        private NetworkManager net;
        private LanLobby lobby;
        private bool spawned;

        private void Start()
        {
            net = GetComponent<NetworkManager>();
            lobby = GetComponent<LanLobby>();
            net.SceneManager.OnClientPresenceChangeEnd += OnPresenceChanged;
        }

        private void Update()
        {
            if (!lobby.GameStarted)
            {
                loaded.Clear();
                spawned = false;
            }
            else if (!spawned && EveryoneLoaded())
            {
                SpawnPlayers();
            }
        }

        private void OnPresenceChanged(ClientPresenceChangeEventArgs args)
        {
            if (args.Scene.name != LanLobby.GameScene) return;
            if (args.Added) loaded.Add(args.Connection);
            else loaded.Remove(args.Connection);
        }

        private bool EveryoneLoaded()
        {
            if (lobby.ServerPlayers.Count == 0) return false;
            foreach (NetworkConnection conn in lobby.ServerPlayers)
            {
                if (!loaded.Contains(conn)) return false;
            }
            return true;
        }

        private void SpawnPlayers()
        {
            spawned = true;
            for (int i = 0; i < lobby.ServerPlayers.Count; i++)
            {
                GameObject point = GameObject.Find("SpawnPoint_" + (i + 1));
                Vector3 position = point != null ? point.transform.position : new Vector3(i * 2f, 0f, 0f);
                Quaternion rotation = point != null ? point.transform.rotation : Quaternion.identity;

                NetworkObject player = net.GetPooledInstantiated(playerPrefab, position, rotation, true);
                player.GetComponent<PlayerIdentity>().ServerSetNumber(i + 1);
                net.ServerManager.Spawn(player, lobby.ServerPlayers[i]);
            }
            Debug.Log($"[HALF-SEEN] Spawned {lobby.ServerPlayers.Count} player(s).");
            if (RoundManager.Instance != null) RoundManager.Instance.ServerBeginRound();
            else Debug.LogError("[HALF-SEEN] No RoundManager in the Game scene.");
        }
    }
}
