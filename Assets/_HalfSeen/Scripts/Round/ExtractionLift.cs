using HalfSeen.Loot;
using UnityEngine;

namespace HalfSeen.Round
{
    /// <summary>The extraction lift's trigger zone. ATLAS ends the heist here with the loot (MASTER_PROMPT 7.7).</summary>
    [RequireComponent(typeof(Collider))]
    public class ExtractionLift : MonoBehaviour
    {
        private Collider zone;

        public static ExtractionLift Instance { get; private set; }

        /// <summary>The loot is whole and inside the lift zone, carried or on the floor.</summary>
        public bool LootAboard
        {
            get
            {
                FragileLoot loot = FragileLoot.Instance;
                return loot != null && !loot.IsShattered && Contains(loot.transform.position);
            }
        }

        private void Awake()
        {
            Instance = this;
            zone = GetComponent<Collider>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool Contains(Vector3 point) => zone.bounds.Contains(point);
    }
}
