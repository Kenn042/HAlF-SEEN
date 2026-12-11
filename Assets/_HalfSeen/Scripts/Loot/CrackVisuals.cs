using System.Collections.Generic;
using UnityEngine;

namespace HalfSeen.Loot
{
    /// <summary>
    /// Shows the loot's condition: 100-70% clean, 69-35% cracked, 34-1% red glow, 0% shattered.
    /// Also leaves a dark mark where each hit landed (Trace). Local visuals only.
    /// </summary>
    public class CrackVisuals : MonoBehaviour
    {
        private const float CrackedFrom = 0.70f;
        private const float GlowFrom = 0.35f;
        private const int MaxMarks = 16;
        private const float MarkSize = 0.12f;
        private const int ShardCount = 12;
        private const float ShardSize = 0.12f;
        private const float ShardSpeed = 3f;
        private const float ShardLifetime = 6f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer shell;
        [SerializeField] private GameObject cracks;
        [SerializeField] private Material markMaterial;
        [SerializeField] private Color cleanColor = new Color(1f, 0.84f, 0.35f);
        [SerializeField] private Color crackedColor = new Color(0.8f, 0.62f, 0.25f);
        [SerializeField] private Color glowColor = new Color(1f, 0.1f, 0.05f);

        private readonly Queue<GameObject> marks = new Queue<GameObject>();
        private Material material;

        private void Awake()
        {
            material = shell.material; // own copy, so colour changes affect only this loot
        }

        public void SetFraction(float fraction)
        {
            if (material == null) material = shell.material;
            bool cracked = fraction < CrackedFrom;
            bool glowing = fraction < GlowFrom;

            cracks.SetActive(cracked);
            material.SetColor(BaseColor, cracked ? crackedColor : cleanColor);
            if (glowing)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(EmissionColor, glowColor * 1.5f);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor(EmissionColor, Color.black);
            }
        }

        /// <summary>Adds a small dark mark on the surface, in local space.</summary>
        public void AddCrackMark(Vector3 localPoint, Vector3 localNormal)
        {
            GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mark.name = "CrackMark";
            mark.layer = gameObject.layer;
            Destroy(mark.GetComponent<Collider>());
            mark.GetComponent<Renderer>().sharedMaterial = markMaterial;
            mark.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Transform t = mark.transform;
            t.SetParent(transform, false);
            Vector3 normal = localNormal.sqrMagnitude > 0f ? localNormal.normalized : Vector3.up;
            // The contact normal points away from what we hit, i.e. into the loot; flip it.
            t.localRotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
            t.localPosition = localPoint;
            Vector3 parentScale = transform.lossyScale;
            t.localScale = new Vector3(MarkSize / parentScale.x, MarkSize * 0.25f / parentScale.y, 0.01f / parentScale.z);

            marks.Enqueue(mark);
            if (marks.Count > MaxMarks) Destroy(marks.Dequeue());
        }

        public void Shatter()
        {
            shell.enabled = false;
            cracks.SetActive(false);
            foreach (GameObject mark in marks) Destroy(mark);
            marks.Clear();

            for (int i = 0; i < ShardCount; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "LootShard";
                shard.layer = gameObject.layer;
                shard.transform.SetPositionAndRotation(transform.position + Random.insideUnitSphere * 0.15f, Random.rotation);
                shard.transform.localScale = Vector3.one * ShardSize * Random.Range(0.5f, 1.2f);
                shard.GetComponent<Renderer>().sharedMaterial = material;
                var body = shard.AddComponent<Rigidbody>();
                body.linearVelocity = (Random.onUnitSphere + Vector3.up) * ShardSpeed;
                Destroy(shard, ShardLifetime);
            }
        }
    }
}
