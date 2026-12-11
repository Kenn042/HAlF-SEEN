using FishNet.Connection;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Player;
using TMPro;
using UnityEngine;

namespace HalfSeen.Cipher
{
    /// <summary>
    /// The UV wall in the Cipher room. The host makes a random 4-digit code each round and sends
    /// it only to CIPHER with a TargetRpc; the text sits on the CipherUV layer. See MASTER_PROMPT 7.4.
    /// </summary>
    public class CipherWall : NetworkBehaviour
    {
        public const int CodeLength = 4;
        private const int MinCode = 1000; // no leading zero, so "0000" is never right
        private const int MaxCodeExclusive = 10000;

        [SerializeField] private TextMeshPro uvText;

        private readonly System.Random random = new System.Random();
        private string serverCode = string.Empty;

        public static CipherWall Instance { get; private set; }

        /// <summary>Host only. Empty on clients: they never receive the code unless they are CIPHER.</summary>
        public string ServerCode => IsServerInitialized ? serverCode : string.Empty;

        /// <summary>What this machine shows on the wall (empty unless the local player is CIPHER).</summary>
        public string ShownText => uvText.text;

        private void Awake()
        {
            Instance = this;
            uvText.text = string.Empty;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Host only: a fresh code for a new round.</summary>
        public void ServerNewCode()
        {
            serverCode = random.Next(MinCode, MaxCodeExclusive).ToString();
            Debug.Log("[HALF-SEEN] New vault code generated");
        }

        /// <summary>Host only: clears the wall everywhere, then sends the code to the CIPHER player.</summary>
        public void ServerSendCode()
        {
            ObserversClear();
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
            {
                if (player.Role != RoleType.Cipher) continue;
                TargetShowCode(player.Owner, serverCode);
                Debug.Log($"[HALF-SEEN] Vault code sent to P{player.Number} only");
            }
        }

        [ObserversRpc]
        private void ObserversClear() => uvText.text = string.Empty;

        [TargetRpc]
        private void TargetShowCode(NetworkConnection connection, string code) => uvText.text = code;
    }
}
