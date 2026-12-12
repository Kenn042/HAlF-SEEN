using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// Puts the global post-processing volume and one local volume per zone into the open scene.
    /// Re-runnable: it replaces its own "ART_Volumes" object.
    /// </summary>
    public static class ArtVolumes
    {
        public const string RootName = "ART_Volumes";
        private const float BlendDistance = 3f;
        private const float ZonePriority = 10f;
        private const float BoxBottom = -1f;
        private const float BoxTop = 8f;

        [MenuItem("Tools/HALF-SEEN/Art/Build Volumes", priority = 61)]
        public static void BuildInto()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            var global = new GameObject("Global").AddComponent<Volume>();
            global.transform.SetParent(root, false);
            global.isGlobal = true;
            global.sharedProfile = ArtRender.LoadProfile(ArtRender.GlobalProfile);

            // Boxes follow Vault 01's rooms (x0, x1, z0, z1). Volumes sit on Default, which no gameplay ray hits.
            Zone(root, "ZoneA_BankHall", ArtRender.ZoneAProfile, -4.5f, 4.5f, -4.5f, 4f);
            Zone(root, "ZoneD_Corridor", ArtRender.ZoneDProfile, -4.5f, 4.5f, 6f, 36f);
            Zone(root, "ZoneC_Vault", ArtRender.ZoneCProfile, -6.5f, 16.5f, 37f, 54.5f);
            Debug.Log("[HALF-SEEN] Art volumes built.");
        }

        /// <summary>Title scene: the global look plus the bank hall grade everywhere.</summary>
        public static void BuildTitle()
        {
            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            foreach (var (name, profile, priority) in new[] { ("Global", ArtRender.GlobalProfile, 0f), ("BankHall", ArtRender.ZoneAProfile, ZonePriority) })
            {
                var volume = new GameObject(name).AddComponent<Volume>();
                volume.transform.SetParent(root, false);
                volume.isGlobal = true;
                volume.priority = priority;
                volume.sharedProfile = ArtRender.LoadProfile(profile);
            }
        }

        private static void Zone(Transform root, string name, string profile, float x0, float x1, float z0, float z1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (BoxBottom + BoxTop) * 0.5f, (z0 + z1) * 0.5f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(x1 - x0, BoxTop - BoxBottom, z1 - z0);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = BlendDistance;
            volume.priority = ZonePriority;
            volume.sharedProfile = ArtRender.LoadProfile(profile);
        }
    }
}
