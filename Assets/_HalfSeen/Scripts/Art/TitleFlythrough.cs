using UnityEngine;

namespace HalfSeen.Art
{
    /// <summary>
    /// Title screen background: drifts the camera slowly through the bank hall along a closed loop of
    /// eye points, always looking at a matching target. Visual only.
    /// </summary>
    public class TitleFlythrough : MonoBehaviour
    {
        // From the counter side looking north-west: the plain west wall stays behind the title text on
        // the left of the screen, the arch and columns drift through the right half.
        [SerializeField] private Vector3[] eyes =
        {
            new Vector3(1.8f, 1.8f, -2.0f), new Vector3(2.4f, 2.2f, -0.4f),
            new Vector3(1.2f, 2.0f, -2.4f), new Vector3(2.6f, 1.7f, -1.6f)
        };
        [SerializeField] private Vector3[] targets =
        {
            new Vector3(-1.6f, 2.3f, 3.8f), new Vector3(-1.2f, 2.6f, 3.8f),
            new Vector3(-2.4f, 2.2f, 3.6f), new Vector3(-0.8f, 2.0f, 3.8f)
        };
        [Tooltip("Seconds for one full loop.")]
        [SerializeField] private float loopSeconds = 64f;

        private void LateUpdate()
        {
            if (eyes.Length < 2 || targets.Length != eyes.Length) return;
            float t = Mathf.Repeat(Time.unscaledTime / loopSeconds, 1f) * eyes.Length;
            int i = Mathf.FloorToInt(t);
            float f = t - i;
            Vector3 eye = CatmullRom(eyes, i, f);
            Vector3 target = CatmullRom(targets, i, f);
            transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        /// <summary>Closed Catmull-Rom spline through the points; segment i, fraction f.</summary>
        private static Vector3 CatmullRom(Vector3[] p, int i, float f)
        {
            int n = p.Length;
            Vector3 p0 = p[(i - 1 + n) % n], p1 = p[i % n], p2 = p[(i + 1) % n], p3 = p[(i + 2) % n];
            float f2 = f * f, f3 = f2 * f;
            return 0.5f * (2f * p1 + (-p0 + p2) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * f2 + (-p0 + 3f * p1 - 3f * p2 + p3) * f3);
        }
    }
}
