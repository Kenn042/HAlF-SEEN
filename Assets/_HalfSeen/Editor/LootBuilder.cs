using FishNet.Component.Transforming;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Loot;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>Creates the networked fragile loot on the vault pedestal in the open scene.</summary>
    public static class LootBuilder
    {
        public const string LootName = "FragileLoot";
        private const float Size = 0.45f;

        public static void Build(BalanceConfig config)
        {
            GameObject old = GameObject.Find(LootName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject pedestal = GameObject.Find("LootPedestal");
            Vector3 position = (pedestal != null ? pedestal.transform.position : Vector3.up) + Vector3.up * (Size * 0.5f);

            GameObject loot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            loot.name = LootName;
            loot.transform.SetPositionAndRotation(position, Quaternion.identity);
            loot.transform.localScale = Vector3.one * Size;
            Renderer shell = loot.GetComponent<Renderer>();
            shell.sharedMaterial = Materials.Get("Loot", new Color(1f, 0.84f, 0.35f));

            var body = loot.AddComponent<Rigidbody>();
            body.mass = config.lootMass;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Dark lines across three faces, shown from 69% down.
            var cracks = new GameObject("Cracks").transform;
            cracks.SetParent(loot.transform, false);
            Material crackMaterial = Materials.Get("LootCrack", new Color(0.12f, 0.08f, 0.05f));
            CrackLine(cracks, new Vector3(0f, 0.1f, -0.505f), Quaternion.Euler(0f, 0f, 35f), crackMaterial);
            CrackLine(cracks, new Vector3(0.505f, -0.15f, 0f), Quaternion.Euler(-25f, 90f, 0f), crackMaterial);
            CrackLine(cracks, new Vector3(0f, 0.505f, 0.1f), Quaternion.Euler(90f, 60f, 0f), crackMaterial);
            cracks.gameObject.SetActive(false);

            var visuals = loot.AddComponent<CrackVisuals>();
            NetworkSceneBuilder.Set(visuals, "shell", shell);
            NetworkSceneBuilder.Set(visuals, "cracks", cracks.gameObject);
            NetworkSceneBuilder.Set(visuals, "markMaterial", crackMaterial);

            var nob = loot.AddComponent<NetworkObject>();
            NetworkSceneBuilder.Set(nob, "_preventDespawnOnDisconnect", true);
            var sync = loot.AddComponent<NetworkTransform>();
            NetworkSceneBuilder.Set(sync, "_clientAuthoritative", true);
            NetworkSceneBuilder.Set(sync, "_synchronizeScale", false);
            NetworkSceneBuilder.Set(sync, "_interpolation", 3);
            // Rigidbody mode: FishNet makes the rigidbody kinematic on every machine except the simulating one.
            NetworkSceneBuilder.Set(sync, "_componentConfiguration", (int)NetworkTransform.ComponentConfigurationType.Rigidbody);

            var fragile = loot.AddComponent<FragileLoot>();
            NetworkSceneBuilder.Set(fragile, "config", config);
            NetworkSceneBuilder.Set(fragile, "visuals", visuals);

            foreach (Transform t in loot.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = GameLayers.Loot;
        }

        private static void CrackLine(Transform parent, Vector3 position, Quaternion rotation, Material material)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "Crack";
            Object.DestroyImmediate(line.GetComponent<Collider>());
            line.GetComponent<Renderer>().sharedMaterial = material;
            line.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.transform.SetParent(parent, false);
            line.transform.SetLocalPositionAndRotation(position, rotation);
            line.transform.localScale = new Vector3(0.8f, 0.04f, 0.01f);
        }
    }
}
