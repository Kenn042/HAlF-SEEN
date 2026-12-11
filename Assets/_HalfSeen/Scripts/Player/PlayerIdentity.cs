using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace HalfSeen.Player
{
    /// <summary>Player number (1-3) and the matching head colour.</summary>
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

        private readonly SyncVar<int> number = new SyncVar<int>();

        public int Number => number.Value;

        private void Awake()
        {
            number.OnChange += OnNumberChanged;
        }

        /// <summary>Server only, before spawning.</summary>
        public void ServerSetNumber(int value)
        {
            number.Value = value;
        }

        public override void OnStartClient()
        {
            // The owner looks out of this head, so hide it from them.
            head.enabled = !IsOwner;
            body.enabled = !IsOwner;
            ApplyColor();
        }

        private void OnNumberChanged(int previous, int next, bool asServer)
        {
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (Number >= 1 && Number <= Colors.Length)
                head.material.color = Colors[Number - 1];
        }
    }
}
