using System.Collections.Generic;
using System.Text;
using HalfSeen.Core;
using HalfSeen.Lasers;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor.Art
{
    /// <summary>
    /// Checks that nothing sits in a laser's path. Each laser is sampled along its whole movement:
    /// physics colliders (any layer) and the bounds of every art renderer (ART_* roots) are tested
    /// against the beam up to the greybox wall that should end it.
    /// </summary>
    public static class LaserPathValidator
    {
        private const int Samples = 9;
        private const float EndTolerance = 0.06f;

        [MenuItem("Tools/HALF-SEEN/Validate Laser Paths", priority = 30)]
        public static bool Run()
        {
            Physics.SyncTransforms();
            var problems = new List<string>();
            var artRenderers = new List<Renderer>();
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name.StartsWith("ART_")) artRenderers.AddRange(root.GetComponentsInChildren<Renderer>());

            LaserEmitter[] lasers = Object.FindObjectsByType<LaserEmitter>(FindObjectsSortMode.InstanceID);
            foreach (LaserEmitter laser in lasers)
            {
                var so = new SerializedObject(laser);
                Vector3 offset = so.FindProperty("moveOffset").vector3Value;
                var config = so.FindProperty("config").objectReferenceValue as BalanceConfig;
                float length = config != null ? config.laserMaxLength : 12f;

                for (int i = 0; i < Samples; i++)
                {
                    Vector3 origin = laser.transform.position + offset * (i / (float)(Samples - 1));
                    var ray = new Ray(origin, laser.transform.forward);
                    float end = EndOf(ray, length, laser.transform);

                    foreach (RaycastHit hit in Physics.RaycastAll(ray, end, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.transform.IsChildOf(laser.transform) || hit.distance >= end - EndTolerance) continue;
                        if (IsGreyboxBlocker(hit.transform)) continue;
                        problems.Add($"{laser.name} @{i}: collider '{Path(hit.transform)}' at {hit.distance:F2} m");
                    }
                    foreach (Renderer renderer in artRenderers)
                    {
                        if (!renderer.enabled || !renderer.bounds.IntersectRay(ray, out float distance)) continue;
                        if (distance <= 0f || distance >= end - EndTolerance) continue;
                        problems.Add($"{laser.name} @{i}: art '{Path(renderer.transform)}' at {distance:F2} m");
                    }
                }
            }

            if (problems.Count == 0)
            {
                Debug.Log($"[HALF-SEEN] Laser paths OK: {lasers.Length} lasers x {Samples} samples, {artRenderers.Count} art renderers checked.");
                return true;
            }
            var report = new StringBuilder($"[HALF-SEEN] Laser paths BLOCKED ({problems.Count}):");
            foreach (string problem in new HashSet<string>(problems)) report.Append("\n  ").Append(problem);
            Debug.LogError(report.ToString());
            return false;
        }

        /// <summary>Distance to the first greybox Environment collider: where the beam is meant to stop.</summary>
        private static float EndOf(Ray ray, float length, Transform self)
        {
            float end = length;
            foreach (RaycastHit hit in Physics.RaycastAll(ray, length, 1 << GameLayers.Environment, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(self) && IsGreyboxBlocker(hit.transform) && hit.distance < end) end = hit.distance;
            return end;
        }

        /// <summary>Greybox walls and the laser pillar are meant to stop beams.</summary>
        private static bool IsGreyboxBlocker(Transform t) =>
            t.parent != null && t.parent.name == ArtKit.GreyboxRoot && t.gameObject.layer == GameLayers.Environment;

        private static string Path(Transform t) => t.parent == null ? t.name : t.parent.name + "/" + t.name;
    }
}
