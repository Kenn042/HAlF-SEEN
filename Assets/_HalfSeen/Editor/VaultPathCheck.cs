using System.Text;
using HalfSeen.Core;
using UnityEditor;
using UnityEngine;

namespace HalfSeen.Editor
{
    /// <summary>
    /// Sweeps a loot-sized capsule along the intended routes of Vault 01 and reports blocked
    /// segments, wrong layers, missing markers and the walking time.
    /// </summary>
    public static class VaultPathCheck
    {
        // Wide enough for ATLAS carrying the loot in front of them.
        private const float SweepRadius = 0.6f;
        private const float LowPoint = 0.75f;
        private const float HighPoint = 1.4f;

        private static readonly Vector2[] MainRoute =
        {
            new Vector2(0f, -1.5f), new Vector2(0f, 4f), new Vector2(0f, 12f), new Vector2(0f, 21f),
            new Vector2(2f, 23f), new Vector2(2f, 28f), new Vector2(0f, 30f), new Vector2(0f, 36f),
            new Vector2(0f, 44f), new Vector2(0f, 48.3f), new Vector2(-2.5f, 48.3f), new Vector2(-2.5f, 51f),
            new Vector2(-6f, 51f), new Vector2(-12.6f, 51f), new Vector2(-12.6f, -2f), new Vector2(-12.5f, -5f)
        };

        private static readonly Vector2[] CipherRoute =
        {
            new Vector2(0f, 39f), new Vector2(6f, 39f), new Vector2(10f, 39f), new Vector2(13f, 41f)
        };

        private static readonly string[] Markers =
        {
            "SpawnPoint_1", "SpawnPoint_2", "SpawnPoint_3", "LaserSlot_01", "LaserSlot_02", "LaserSlot_03",
            "LaserSlot_04", "CipherWallSlot", "CodePanelSlot", "LootPedestal", "LiftZone", "VaultDoor"
        };

        [MenuItem("Tools/HALF-SEEN/Check Vault 01 Paths", priority = 22)]
        public static void Run()
        {
            // The route assumes the vault door is open.
            Collider door = GameObject.Find("VaultDoor")?.GetComponent<Collider>();
            if (door != null) door.enabled = false;
            Physics.SyncTransforms();
            var report = new StringBuilder("[HALF-SEEN] Vault 01 check\n");
            // Sanity check: this line goes through the spawn room's south wall and must be blocked.
            var probe = new StringBuilder();
            bool ok = !CheckRoute(probe, "probe", new[] { new Vector2(0f, -1.5f), new Vector2(0f, -6f) }, out _);
            if (!ok) report.AppendLine("<color=red>[BROKEN]</color> The path check does not see walls");
            ok &= CheckRoute(report, "Spawn > vault > lift", MainRoute, out float length);
            ok &= CheckRoute(report, "Antechamber > Cipher wall", CipherRoute, out _);
            ok &= CheckLayers(report);
            ok &= CheckMarkers(report);

            var config = AssetDatabase.LoadAssetAtPath<BalanceConfig>("Assets/_HalfSeen/Config/BalanceConfig.asset");
            float speed = config != null ? config.walkSpeed : 3.5f;
            report.AppendLine($"Main route {length:F0} m = {length / speed:F0} s of plain walking at {speed} m/s.");

            if (door != null) door.enabled = true;
            if (ok) Debug.Log(report.ToString());
            else Debug.LogError(report.ToString());
        }

        private static bool CheckRoute(StringBuilder report, string label, Vector2[] points, out float length)
        {
            bool ok = true;
            length = 0f;
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Vector3 from = new Vector3(points[i].x, 0f, points[i].y);
                Vector3 to = new Vector3(points[i + 1].x, 0f, points[i + 1].y);
                Vector3 step = to - from;
                length += step.magnitude;

                bool blocked = Physics.CapsuleCast(from + Vector3.up * LowPoint, from + Vector3.up * HighPoint,
                    SweepRadius, step.normalized, out RaycastHit hit, step.magnitude,
                    1 << GameLayers.Environment, QueryTriggerInteraction.Ignore);
                if (!blocked) continue;
                ok = false;
                report.AppendLine($"<color=red>[BLOCKED]</color> {label}: {points[i]} > {points[i + 1]} hits {hit.collider.name}");
            }
            if (ok) report.AppendLine($"<color=green>[OK]</color> {label} is clear for a {SweepRadius * 2f:F1} m wide load");
            return ok;
        }

        private static bool CheckLayers(StringBuilder report)
        {
            GameObject vault = GameObject.Find(VaultBuilder.RootName);
            if (vault == null) return Fail(report, "Vault01 root not found");

            int wrong = 0;
            foreach (Collider c in vault.GetComponentsInChildren<Collider>(true))
            {
                if (c.gameObject.layer == GameLayers.Environment) continue;
                wrong++;
                report.AppendLine($"<color=red>[LAYER]</color> {c.name} is on {LayerMask.LayerToName(c.gameObject.layer)}");
            }
            if (wrong == 0) report.AppendLine("<color=green>[OK]</color> Every collider is on Environment");
            return wrong == 0;
        }

        private static bool CheckMarkers(StringBuilder report)
        {
            GameObject vault = GameObject.Find(VaultBuilder.RootName);
            bool ok = true;
            foreach (string name in Markers)
            {
                if (vault != null && vault.transform.Find(name) != null) continue;
                ok = Fail(report, "Missing marker " + name);
            }
            if (ok) report.AppendLine($"<color=green>[OK]</color> All {Markers.Length} markers present");
            return ok;
        }

        private static bool Fail(StringBuilder report, string message)
        {
            report.AppendLine("<color=red>[MISSING]</color> " + message);
            return false;
        }
    }
}
