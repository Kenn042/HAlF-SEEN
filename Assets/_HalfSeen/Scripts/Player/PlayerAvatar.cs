using UnityEngine;

namespace HalfSeen.Player
{
    /// <summary>Animates the remote player's suit from the existing networked position.</summary>
    public sealed class PlayerAvatar : MonoBehaviour
    {
        private const float StrideLength = 1.65f;
        private const float MaxLimbSwing = 30f;

        private readonly Transform[] limbs = new Transform[4];
        private Transform suit;
        private Vector3 previousPosition;
        private float cycle;
        private float movementBlend;

        public void Initialize(Renderer body, Transform head)
        {
            Transform visuals = body.transform.parent;
            suit = new GameObject("Suit").transform;
            suit.SetParent(visuals, false);

            body.transform.localPosition = new Vector3(0f, 1.06f, 0f);
            body.transform.localScale = new Vector3(0.60f, 0.37f, 0.42f);

            Mesh mesh = body.GetComponent<MeshFilter>().sharedMesh;
            Material material = body.sharedMaterial;
            limbs[0] = CreateLimb("Left arm", new Vector3(-0.35f, 1.26f, 0f), 0.55f, 0.20f, mesh, material);
            limbs[1] = CreateLimb("Right arm", new Vector3(0.35f, 1.26f, 0f), 0.55f, 0.20f, mesh, material);
            limbs[2] = CreateLimb("Left leg", new Vector3(-0.15f, 0.78f, 0f), 0.78f, 0.27f, mesh, material);
            limbs[3] = CreateLimb("Right leg", new Vector3(0.15f, 0.78f, 0f), 0.78f, 0.27f, mesh, material);

            AddMesh(suit, "Visor", head.localPosition + new Vector3(0f, 0.01f, 0.17f),
                new Vector3(0.34f, 0.066f, 0.15f), mesh, material);
        }

        public void SetVisible(bool visible)
        {
            suit.gameObject.SetActive(visible);
            enabled = visible;
            previousPosition = transform.position;
            cycle = 0f;
            movementBlend = 0f;
            foreach (Transform limb in limbs) limb.localRotation = Quaternion.identity;
        }

        private void LateUpdate()
        {
            Vector3 position = transform.position;
            Vector3 movement = position - previousPosition;
            previousPosition = position;
            movement.y = 0f;
            float distance = movement.magnitude;
            float speed = distance / Mathf.Max(Time.deltaTime, 0.001f);
            if (distance > StrideLength) speed = distance = 0f;

            cycle = Mathf.Repeat(cycle + distance / StrideLength * (2f * Mathf.PI), 2f * Mathf.PI);
            movementBlend = Mathf.MoveTowards(movementBlend, Mathf.Clamp01(speed / 3.5f), 6f * Time.deltaTime);
            float swing = Mathf.Sin(cycle) * MaxLimbSwing * movementBlend;
            limbs[0].localRotation = limbs[3].localRotation = Quaternion.Euler(swing, 0f, 0f);
            limbs[1].localRotation = limbs[2].localRotation = Quaternion.Euler(-swing, 0f, 0f);
        }

        private Transform CreateLimb(string label, Vector3 joint, float length, float width, Mesh mesh, Material material)
        {
            var pivot = new GameObject(label).transform;
            pivot.SetParent(suit, false);
            pivot.localPosition = joint;
            AddMesh(pivot, "Suit mesh", Vector3.down * (length * 0.5f),
                new Vector3(width, length * 0.5f, width), mesh, material);
            return pivot;
        }

        private void AddMesh(Transform parent, string label, Vector3 position, Vector3 scale, Mesh mesh, Material material)
        {
            var part = new GameObject(label) { layer = gameObject.layer };
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
