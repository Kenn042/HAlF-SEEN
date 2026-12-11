using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Player;
using UnityEngine;

namespace HalfSeen.Roles
{
    /// <summary>Owner only: the camera renders the role's own sensor layer and nothing of the others.</summary>
    [RequireComponent(typeof(PlayerIdentity), typeof(PlayerLook))]
    public class RoleVision : NetworkBehaviour
    {
        private PlayerIdentity identity;
        private Camera eyeCamera;

        private void Awake()
        {
            identity = GetComponent<PlayerIdentity>();
            eyeCamera = GetComponent<PlayerLook>().EyeCamera;
            identity.RoleChanged += Apply;
        }

        public override void OnStartClient()
        {
            if (IsOwner) Apply(identity.Role);
        }

        private void Apply(RoleType role)
        {
            if (!IsOwner) return;
            eyeCamera.cullingMask = GameLayers.CullingMaskFor(role);
            Debug.Log($"[HALF-SEEN] Local role {role}, culling mask 0x{eyeCamera.cullingMask:X8}");
        }
    }
}
