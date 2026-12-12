using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using HalfSeen.Core;
using HalfSeen.Round;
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

        private enum RoomAction : byte { Start, Replay, Return }

#if UNITY_SERVER && !UNITY_EDITOR
        private static readonly bool DedicatedServer = true;
#else
        private static readonly bool DedicatedServer = false;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        public static readonly bool BrowserClient = true;
#else
        public static readonly bool BrowserClient = false;
#endif

        public static LanLobby Instance { get; private set; }

        [SerializeField] private BalanceConfig config;

        private readonly List<NetworkConnection> serverPlayers = new List<NetworkConnection>();
        private readonly List<NetworkConnection> refused = new List<NetworkConnection>();
        private NetworkManager net;
        private int[] clientIds = Array.Empty<int>();
        private bool connecting;
        private bool leaving;
        private bool returning;
        private string refusal;

        /// <summary>Raised whenever the lobby or the connection changes.</summary>
        public event Action Changed;

        public string Status { get; private set; } = string.Empty;
        public bool GameStarted { get; private set; }
        public int PlayerCount => clientIds.Length;
        public bool InLobby => net.IsClientStarted && clientIds.Length > 0;
        public bool IsHost => net.IsServerStarted;
        public bool IsRoomLeader => BrowserClient ? LocalPlayerNumber == 1 : IsHost;
        public bool IsBusy => connecting || net.IsServerStarted || net.ClientManager.Started;
        public IReadOnlyList<NetworkConnection> ServerPlayers => serverPlayers;
        public int MinPlayersToStart => config.demoMode ? 1 : MaxPlayers;
        public bool CanStart => IsRoomLeader && !GameStarted && PlayerCount >= MinPlayersToStart;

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
            net.SceneManager.OnLoadEnd += OnSceneLoadEnd;
            net.ClientManager.OnClientConnectionState += OnClientState;
            net.ClientManager.RegisterBroadcast<LobbyStateBroadcast>(OnLobbyState);
            net.ClientManager.RegisterBroadcast<JoinRefusedBroadcast>(OnJoinRefused);
            net.ServerManager.RegisterBroadcast<LobbyActionRequest>(OnRoomRequest);
            if (DedicatedServer)
            {
                Application.runInBackground = true;
                if (!net.ServerManager.StartConnection()) Debug.LogError("[HALF-SEEN] Web server failed to start.");
            }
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
            if (BrowserClient || IsBusy) return;
            connecting = true;
            SetStatus(UIText.StartingHost);
            if (!net.ServerManager.StartConnection()) Fail(UIText.HostFailed);
        }

        public void Join(string ip)
        {
            if (IsBusy) return;
            ip = ip?.Trim();
            if (BrowserClient)
            {
                if (!TryConfigureBrowserEndpoint(ip, out ip))
                {
                    Fail(UIText.WebAddressInvalid);
                    return;
                }
            }
            else if (string.IsNullOrWhiteSpace(ip))
            {
                ip = Loopback;
            }
            connecting = true;
            SetStatus(UIText.Connecting(ip));
            if (!net.ClientManager.StartConnection(ip)) Fail(BrowserClient ? UIText.WebJoinFailed : UIText.JoinFailed);
        }

        public void Leave()
        {
            leaving = true;
            net.ClientManager.StopConnection();
        }

        public void StartGame() => RequestAction(RoomAction.Start);
        public void WatchReplay() => RequestAction(RoomAction.Replay);
        public void ReturnToLobby() => RequestAction(RoomAction.Return);

        private void RequestAction(RoomAction action)
        {
            if (!IsRoomLeader) return;
            if (IsHost) ApplyAction(action);
            else net.ClientManager.Broadcast(new LobbyActionRequest { Action = (byte)action });
        }

        private void OnRoomRequest(NetworkConnection sender, LobbyActionRequest request, Channel channel)
        {
            if (!DedicatedServer || serverPlayers.Count == 0 || serverPlayers[0] != sender) return;
            ApplyAction((RoomAction)request.Action);
        }

        private void ApplyAction(RoomAction action)
        {
            if (returning) return;
            RoundManager round = RoundManager.Instance;
            switch (action)
            {
                case RoomAction.Start when !GameStarted && serverPlayers.Count >= MinPlayersToStart:
                    GameStarted = true;
                    net.SceneManager.LoadGlobalScenes(new SceneLoadData(GameScene) { ReplaceScenes = ReplaceOption.All });
                    break;
                case RoomAction.Replay when GameStarted && round != null:
                    round.ServerShowReplay();
                    break;
                case RoomAction.Return when GameStarted && round != null &&
                    (round.Phase == RoundPhase.Result || round.Phase == RoundPhase.Replay):
                    LoadLobby();
                    break;
            }
        }

        private void LoadLobby()
        {
            if (returning) return;
            returning = true;
            Debug.Log("[HALF-SEEN] Back to the lobby");
            net.SceneManager.LoadGlobalScenes(new SceneLoadData(TitleScene) { ReplaceScenes = ReplaceOption.All });
        }

        private bool TryConfigureBrowserEndpoint(string value, out string host)
        {
            host = null;
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri endpoint) ||
                (endpoint.Scheme != "wss" && endpoint.Scheme != "ws") ||
                endpoint.AbsolutePath != "/" || endpoint.Query.Length > 0 ||
                endpoint.Fragment.Length > 0 || endpoint.UserInfo.Length > 0 ||
                endpoint.Port < 1 || endpoint.Port > ushort.MaxValue)
                return false;
            if (endpoint.Scheme == "ws" && !endpoint.IsLoopback) return false;

            Transport transport = net.TransportManager.Transport;
            var setSecurity = transport.GetType().GetMethod("SetUseWSS", new[] { typeof(bool) });
            if (setSecurity == null) return false;
            setSecurity.Invoke(transport, new object[] { endpoint.Scheme == "wss" });
            transport.SetPort((ushort)endpoint.Port);
            host = endpoint.Host;
            return true;
        }

        private void OnServerState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                if (!DedicatedServer) net.ClientManager.StartConnection(Loopback);
            }
            else if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                serverPlayers.Clear();
                GameStarted = false;
                returning = false;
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
            if (!serverPlayers.Remove(conn)) return;
            if (DedicatedServer && GameStarted && serverPlayers.Count == 0) LoadLobby();
            SendLobbyState();
        }

        private void OnSceneLoadEnd(SceneLoadEndEventArgs args)
        {
            if (!args.QueueData.AsServer || !returning) return;
            foreach (var scene in args.LoadedScenes)
            {
                if (scene.name != TitleScene) continue;
                GameStarted = false;
                returning = false;
                SendLobbyState();
                break;
            }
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
                reason = clientIds.Length > 0 ? UIText.ConnectionLost :
                    BrowserClient ? UIText.WebJoinFailed : UIText.JoinFailed;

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
