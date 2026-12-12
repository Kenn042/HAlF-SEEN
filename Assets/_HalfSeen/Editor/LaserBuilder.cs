using FishNet.Component.Transforming;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Lasers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>Places the networked lasers on the LaserSlot markers of Vault 01.</summary>
    public static class LaserBuilder
    {
        public const string RootName = "Lasers";
        private const string GamePath = "Assets/_HalfSeen/Scenes/Game.unity";
        private const float BeamWidth = 0.03f;
        private const float OutlineWidth = 0.12f;

        /// <summary>Movement per slot: offset of the far end (world metres) and period (s). Zero = static.</summary>
        private static readonly (Vector3 offset, float period)[] Moves =
        {
            (Vector3.zero, 0f),                 // 01: static at 1.4 m, crouch under it
            (new Vector3(0f, 0f, 3.5f), 5f),    // 02: sweeps along the hall at 1.3 m, follow behind it
            (Vector3.zero, 0f),                 // 03: static at 0.9 m, the pillar blocks the west half
            (new Vector3(0f, 1.6f, 0f), 4f)     // 04: rises from 0.3 m to 1.9 m, pass while it is high
        };
        private static readonly float[] Heights = { 1.4f, 1.3f, 0.9f, 0.3f };

        [MenuItem("Tools/HALF-SEEN/Place Lasers", priority = 23)]
        public static void PlaceLasers()
        {
            var config = AssetDatabase.LoadAssetAtPath<BalanceConfig>("Assets/_HalfSeen/Config/BalanceConfig.asset");
            var scene = EditorSceneManager.OpenScene(GamePath, OpenSceneMode.Single);
            Build(config);
            NetworkSceneBuilder.AssignSceneIds(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[HALF-SEEN] Place Lasers finished.");
        }

        /// <summary>Replaces the lasers in the open scene. Call AssignSceneIds afterwards.</summary>
        public static void Build(BalanceConfig config)
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            Material beamMaterial = Materials.Get("LaserBeam", new Color(1f, 0.1f, 0.1f), emission: new Color(8f, 0.35f, 0.25f));
            Material outlineMaterial = Materials.Get("LaserPingOutline", new Color(0.3f, 1f, 1f), emission: new Color(0.4f, 1.6f, 1.6f));
            Material sparkMaterial = Materials.Get("LaserSpark", new Color(1f, 0.8f, 0.3f), emission: new Color(3f, 2f, 0.6f));

            for (int i = 0; i < Moves.Length; i++)
            {
                GameObject slot = GameObject.Find($"LaserSlot_{i + 1:00}");
                if (slot == null)
                {
                    Debug.LogError($"[HALF-SEEN] LaserSlot_{i + 1:00} not found. Build Vault 01 first.");
                    continue;
                }
                Vector3 position = slot.transform.position;
                position.y = Heights[i];
                CreateLaser(root, $"Laser_{i + 1:00}", position, slot.transform.rotation, Moves[i].offset, Moves[i].period,
                    config, beamMaterial, outlineMaterial, sparkMaterial);
            }
        }

        private static void CreateLaser(Transform root, string name, Vector3 position, Quaternion rotation, Vector3 offset,
            float period, BalanceConfig config, Material beamMaterial, Material outlineMaterial, Material sparkMaterial)
        {
            var laser = new GameObject(name);
            laser.transform.SetParent(root, false);
            laser.transform.SetPositionAndRotation(position, rotation);

            // Small emitter box on the wall, visible to everyone (the beam itself is not).
            GameObject housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "Housing";
            Object.DestroyImmediate(housing.GetComponent<Collider>());
            housing.transform.SetParent(laser.transform, false);
            housing.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            housing.transform.localScale = new Vector3(0.15f, 0.15f, 0.1f);
            housing.GetComponent<Renderer>().sharedMaterial = Materials.Get("LaserHousing", new Color(0.15f, 0.15f, 0.17f));
            housing.layer = GameLayers.Environment;

            LineRenderer beam = Line(laser.transform, "Beam", GameLayers.LaserVisuals, BeamWidth, beamMaterial);
            LineRenderer outline = Line(laser.transform, "PingOutline", 0, OutlineWidth, outlineMaterial);

            var fx = new GameObject("HitFx");
            fx.transform.SetParent(laser.transform, false);
            var particles = fx.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 4f;
            main.startSize = 0.05f;
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            fx.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMaterial;
            var audio = fx.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.maxDistance = 30f;
            var hitFx = fx.AddComponent<LaserHitFx>();

            laser.AddComponent<NetworkObject>();
            if (offset != Vector3.zero)
            {
                var sync = laser.AddComponent<NetworkTransform>();
                NetworkSceneBuilder.Set(sync, "_synchronizeScale", false);
            }
            var emitter = laser.AddComponent<LaserEmitter>();
            NetworkSceneBuilder.Set(emitter, "config", config);
            NetworkSceneBuilder.Set(emitter, "beam", beam);
            NetworkSceneBuilder.Set(emitter, "pingOutline", outline);
            NetworkSceneBuilder.Set(emitter, "hitFx", hitFx);
            NetworkSceneBuilder.Set(emitter, "moveOffset", offset);
            NetworkSceneBuilder.Set(emitter, "movePeriod", period);
        }

        private static LineRenderer Line(Transform parent, string name, int layer, float width, Material material)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = width;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
