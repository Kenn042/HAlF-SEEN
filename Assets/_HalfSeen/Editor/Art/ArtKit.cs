using System.Collections.Generic;
using HalfSeen.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Editor.Art
{
    /// <summary>Small helpers shared by the zone art builders.</summary>
    public static class ArtKit
    {
        public const string GreyboxRoot = "Vault01";

        /// <summary>Deletes the previous output with this name and returns a fresh root.</summary>
        public static Transform NewRoot(string name)
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            return new GameObject(name).transform;
        }

        public static Material Mat(string name)
        {
            Material material = ArtMaterials.Get(name);
            if (material != null) return material;
            ArtMaterials.BuildAll();
            return ArtMaterials.Get(name);
        }

        /// <summary>
        /// Hides the greybox boxes whose names start with a prefix (their colliders stay and still block
        /// lasers and players) and puts an art box with metric UVs in exactly the same place.
        /// </summary>
        public static List<GameObject> Reskin(Transform root, Material material, params string[] prefixes)
        {
            var made = new List<GameObject>();
            GameObject greybox = GameObject.Find(GreyboxRoot);
            if (greybox == null) { Debug.LogError("[HALF-SEEN] Vault01 not found; build the vault first."); return made; }
            foreach (Transform child in greybox.transform)
            {
                bool match = false;
                foreach (string prefix in prefixes) match |= child.name.StartsWith(prefix);
                var renderer = child.GetComponent<MeshRenderer>();
                if (!match || renderer == null) continue;
                renderer.enabled = false;
                made.Add(ArtMeshBuilder.PlaceBox(root, "Art_" + child.name, child.position, child.lossyScale, material,
                    GameLayers.Environment));
            }
            return made;
        }

        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string material,
            int layer = 0) =>
            ArtMeshBuilder.PlaceBox(parent, name, center, size, Mat(material), layer);

        /// <summary>A box from its min and max corners.</summary>
        public static GameObject Span(Transform parent, string name, Vector3 min, Vector3 max, string material, int layer = 0) =>
            Box(parent, name, (min + max) * 0.5f, max - min, material, layer);

        /// <summary>A cylinder lying along Z from z0 to z1 (pipes, cables).</summary>
        public static GameObject RunZ(Transform parent, string name, float x, float y, float z0, float z1, float radius,
            string material, int sides = 12)
        {
            Material m = Mat(material);
            Mesh mesh = ArtMeshBuilder.Cylinder(radius, z1 - z0, sides, ArtMaterials.TileMeters(m), false, false, name);
            return ArtMeshBuilder.Place(parent, name, mesh, m, new Vector3(x, y, (z0 + z1) * 0.5f),
                Quaternion.Euler(90f, 0f, 0f), 0);
        }

        public static TextMeshPro Text(Transform parent, string text, Vector3 position, Quaternion rotation, float size,
            Color color, float width = 4f)
        {
            var go = new GameObject("Text_" + text);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var label = go.AddComponent<TextMeshPro>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(width, size * 0.15f);
            return label;
        }

        public static Light Point(Transform parent, string name, Vector3 position, Color color, float range, float intensity,
            bool shadows = false)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return light;
        }

        /// <summary>A grime decal projected straight down onto the floor (or along "rotation").</summary>
        public static DecalProjector Decal(Transform parent, string name, Vector3 position, Quaternion rotation, Vector2 size,
            float depth = 0.6f, float opacity = 1f)
        {
            Material material = ArtMaterials.Get("DecalStain");
            if (material == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var decal = go.AddComponent<DecalProjector>();
            decal.material = material;
            decal.size = new Vector3(size.x, size.y, depth);
            decal.fadeFactor = opacity;
            return decal;
        }

        public static readonly Quaternion FacingDown = Quaternion.Euler(90f, 0f, 0f);
    }
}
