using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>Creates or updates simple URP Lit materials in Assets/_HalfSeen/Materials.</summary>
    public static class Materials
    {
        private const string Folder = "Assets/_HalfSeen/Materials/";
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public static Material Get(string name, Color color, Color? emission = null)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                material.SetColor(EmissionColor, emission.Value);
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
