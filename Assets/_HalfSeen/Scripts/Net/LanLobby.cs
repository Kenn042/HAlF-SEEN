using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using HalfSeen.Core;
using UnityEngine;
using USceneManager = UnityEngine.SceneManagement.SceneManager;

namespace HalfSeen.Net
{
    /// <summary>Host, join and leave a LAN game. Lives on the NetworkManager.</summary>
    [RequireComponent(typeof(NetworkManager))]
    public class LanLobby : MonoBehaviour
    {
        public const int MaxPlayers = 3;
        public const string TitleScene = "Title";
        public const string GameScene = "Game";
        private const string Loopback = "127.0.0.1";

        public static LanLobby Instance { get; private set; }

        [SerializeField] private BalanceConfig config;

        private readonly List<NetworkConnection> serverPlayers = new List<NetworkConnection>();
        private readonly List<NetworkConnection> refused = new List<NetworkConnection>();
        private NetworkManager net;
        private int[] clientIds = Array.Empty<int>();
        private bool connecting;
        private bool leaving;
        private string refusal;

        /// <summary>Raised whenever the lobby or the connection changes.</summary>
        public event Action Changed;

        public string Status { get; private set; } = string.Empty;
        public bool GameStarted { get; private set; }
        public int PlayerCount => clientIds.Length;
        public bool InLobby => net.IsClientStarted && clientIds.Length > 0;
        public bool IsHost => net.IsServerStarted;
        public bool IsBusy => connecting || net.IsServerStarted || net.ClientManager.Started;
        public IReadOnlyList<NetworkConnection> ServerPlayers => serverPlayers;
        public int MinPlayersToStart => config.demoMode ? 1 : MaxPlayers;
        public bool CanStart => IsHost && !GameStarted && serverPlayers.Count >= MinPlayersToStart;

        /// <summary>1-3, or 0 when not in a lobby.</summary>
        public int LocalPlayerNumber =>
            net.IsClientStarted ? Array.IndexOf(clientIds, net.ClientManager.Connection.ClientId) + 1 : 0;

        private void Awake()
        {
            // FishNet destroys a duplicate NetworkManager when the Title scene reloads; keep the first one.
            if (Instance != null) return;
            Instance = this;
            net = GetComponent<NetworkManager>();
        }

        private void Start()
        {
            if (Instance != this) return;
            net.ServerManager.OnServerConnectionState += OnServerState;
            net.ServerManager.OnAuthenticationResult += OnClientJoined;
            net.ServerManager.OnRemoteConnectionState += OnRemoteState;
            net.ClientManager.OnClientConnectionState += OnClientState;
            net.ClientManager.RegisterBroadcast<LobbyStateBroadcast>(OnLobbyState);
            net.ClientManager.RegisterBroadcast<JoinRefusedBroadcast>(OnJoinRefused);
        }

        private void Update()
        {
            // Kick refused clients one frame later, after FishNet has finished accepting them.
            foreach (NetworkConnection conn in refused)
            {
                if (conn.IsActive) conn.Disconnect(false);
            }
            refused.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Host()
        {
            if (IsBusy) return;
            connecting = true;
            SetStatus(UIText.StartingHost);
            if (!net.ServerManager.StartConnection()) Fail(UIText.HostFailed);
        }

        public void Join(string ip)
        {
            if (IsBusy) return;
            ip = string.IsNullOrWhiteSpace(ip) ? Loopback : ip.Trim();
            connecting = true;
            SetStatus(UIText.Connecting(ip));
            if (!net.ClientManager.StartConnection(ip)) Fail(UIText.JoinFailed);
        }

        public void Leave()
        {
            leaving = true;
            net.ClientManager.StopConnection();
        }

        /// <summary>Host only: move everyone to the Game scene.</summary>
        public void StartGame()
        {
            if (!CanStart) return;
            GameStarted = true;
            var load = new SceneLoadData(GameScene) { ReplaceScenes = ReplaceOption.All };
            net.SceneManager.LoadGlobalScenes(load);
        }

        /// <summary>Host only: "Play Again". Everyone goes back to the lobby without leaving the game.</summary>
        public void ReturnToLobby()
        {
            if (!IsHost || !GameStarted) return;
            GameStarted = false;
            Debug.Log("[HALF-SEEN] Back to the lobby");
            var load = new SceneLoadData(TitleScene) { ReplaceScenes = ReplaceOption.All };
            net.SceneManager.LoadGlobalScenes(load);
            Changed?.Invoke();
        }

        private void OnServerState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                net.ClientManager.StartConnection(Loopback);
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                serverPlayers.Clear();
                GameStarted = false;
                if (connecting) Fail(UIText.HostFailed);
            }
        }

        private void OnClientJoined(NetworkConnection conn, bool authenticated)
        {
            if (!authenticated) return;

            bool full = serverPlayers.Count >= MaxPlayers;
            if (full || GameStarted)
            {
                net.ServerManager.Broadcast(conn, new JoinRefusedBroadcast { RoomFull = full });
                refused.Add(conn);
                return;
            }

            serverPlayers.Add(conn);
            SendLobbyState();
        }

        private void OnRemoteState(NetworkConnection conn, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped) return;
            if (serverPlayers.Remove(conn)) SendLobbyState();
        }

        private void SendLobbyState()
        {
            var ids = new int[serverPlayers.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = serverPlayers[i].ClientId;
            net.ServerManager.Broadcast(new LobbyStateBroadcast { ClientIds = ids });
        }

        private void OnLobbyState(LobbyStateBroadcast msg, Channel channel)
        {
            connecting = false;
            clientIds = msg.ClientIds ?? Array.Empty<int>();
            SetStatus(string.Empty);
        }

        private void OnJoinRefused(JoinRefusedBroadcast msg, Channel channel)
        {
            refusal = msg.RoomFull ? UIText.RoomFull : UIText.GameInProgress;
        }

        private void OnClientState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Stopped) return;

            string reason = refusal;
            if (reason == null && !leaving)
                reason = clientIds.Length > 0 ? UIText.ConnectionLost : UIText.JoinFailed;

            connecting = false;
            leaving = false;
            refusal = null;
            clientIds = Array.Empty<int>();
            if (net.IsServerStarted) net.ServerManager.StopConnection(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetStatus(reason ?? string.Empty);
            if (USceneManager.GetActiveScene().name != TitleScene) USceneManager.LoadScene(TitleScene);
        }

        private void Fail(string message)
        {
            connecting = false;
            SetStatus(message);
        }

        private void SetStatus(string message)
        {
            Status = message;
            if (message.Length > 0) Debug.Log("[HALF-SEEN] " + message);
            Changed?.Invoke();
        }
    }
}
