using UnityEngine;
using UnityEngine.Rendering;

namespace HalfSeen.Art
{
    /// <summary>The two render pipeline assets F10 switches between. Lives in Resources so it ships with the build.</summary>
    public class RenderPresets : ScriptableObject
    {
        public const string ResourceName = "RenderPresets";

        public RenderPipelineAsset High;
        public RenderPipelineAsset Laptop;
    }
}
