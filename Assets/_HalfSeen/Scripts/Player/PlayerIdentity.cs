using System;
using System.Linq;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using HalfSeen.Core;
using UnityEngine;

namespace HalfSeen.Player
{
    /// <summary>Player number (1-3), head colour and public role. The traitor is never stored here.</summary>
    public class PlayerIdentity : NetworkBehaviour
    {
        private static readonly Color[] Colors =
        {
            new Color(0.95f, 0.55f, 0.15f),
            new Color(0.25f, 0.8f, 0.45f),
            new Color(0.75f, 0.4f, 0.95f)
        };

        [SerializeField] private Renderer head;
        [SerializeField] private Renderer body;

        private PlayerAvatar avatar;

        private readonly SyncVar<int> number = new SyncVar<int>();
        private readonly SyncVar<RoleType> role = new SyncVar<RoleType>();

        /// <summary>The player controlled on this machine, if any.</summary>
        public static PlayerIdentity Local { get; private set; }

        /// <summary>Raised on every machine when this player's role changes.</summary>
        public event Action<RoleType> RoleChanged;

        public int Number => number.Value;

        /// <summary>The head colour of player 1-3, also used in the lobby and HUD.</summary>
        public static Color ColorFor(int playerNumber) =>
            playerNumber >= 1 && playerNumber <= Colors.Length ? Colors[playerNumber - 1] : Color.white;
        public RoleType Role => role.Value;

        private void Awake()
        {
            number.OnChange += (previous, next, asServer) => ApplyColor();
            role.OnChange += (previous, next, asServer) => RoleChanged?.Invoke(next);
        }

        /// <summary>Server only.</summary>
        public void ServerSetNumber(int value) => number.Value = value;

        /// <summary>Server only.</summary>
        public void ServerSetRole(RoleType value) => role.Value = value;

        /// <summary>The player owned by this connection, or null.</summary>
        public static PlayerIdentity ForConnection(FishNet.Connection.NetworkConnection connection)
        {
            foreach (PlayerIdentity player in FindObjectsByType<PlayerIdentity>())
                if (player.Owner == connection) return player;
            return null;
        }

        public static PlayerIdentity[] AllSortedByNumber() =>
            FindObjectsByType<PlayerIdentity>().OrderBy(p => p.Number).ToArray();

        public override void OnStartClient()
        {
            if (IsOwner) Local = this;
            // The owner looks out of this head, so hide it from them.
            head.enabled = !IsOwner;
            body.enabled = !IsOwner;
            if (!IsOwner && avatar == null)
            {
                avatar = gameObject.AddComponent<PlayerAvatar>();
                avatar.Initialize(body, head.transform);
            }
            if (avatar != null) avatar.SetVisible(!IsOwner);
            ApplyColor();
        }

        public override void OnStopClient()
        {
            if (Local == this) Local = null;
            if (avatar != null) avatar.SetVisible(false);
        }

        private void ApplyColor()
        {
            if (Number >= 1 && Number <= Colors.Length)
                head.material.color = Colors[Number - 1];
        }
    }
}
