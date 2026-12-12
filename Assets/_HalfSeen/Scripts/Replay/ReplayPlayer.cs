using System;
using System.Collections.Generic;
using HalfSeen.Core;
using HalfSeen.Lasers;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HalfSeen.Replay
{
    /// <summary>
    /// Plays the received replay with ghost players, loot and lasers, seen through one camera per role,
    /// side by side, each with that role's culling mask (MASTER_PROMPT Phase 9). The real objects are
    /// hidden meanwhile. Playback controls are local to each machine.
    /// </summary>
    public class ReplayPlayer : MonoBehaviour
    {
        private const float BodyBelowEye = 0.95f;
        private const float HeadBelowEye = 0.07f;
        private const float CameraFov = 75f;
        private const int CameraDepth = 50;

        public struct Panel
        {
            public int Slot;
            public int Number;
            public RoleType Role;
        }

        private readonly List<Panel> panels = new List<Panel>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<GameObject> ghosts = new List<GameObject>();
        private Transform[] ghostPlayers = Array.Empty<Transform>();
        private Camera[] cameras = Array.Empty<Camera>();
        private Transform ghostLoot;
        private LineRenderer[] ghostBeams = Array.Empty<LineRenderer>();
        private LineRenderer[] ghostOutlines = Array.Empty<LineRenderer>();
        private float[] rowA;
        private float[] rowB;
        private ReplayData playing;

        public static ReplayPlayer Instance { get; private set; }

        public bool Active => playing != null && !Skipped;
        public bool Skipped { get; private set; }
        public bool Paused { get; private set; }
        public float Time { get; private set; }
        public float Duration => playing != null ? playing.Buffer.Duration : 0f;
        public ReplayData Data => playing;
        public IReadOnlyList<Panel> Panels => panels;
        /// <summary>Loot value at the current replay time.</summary>
        public float LootValue { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Stop();
        }

        public void TogglePause() => Paused = !Paused;

        public void Restart()
        {
            Time = 0f;
            Paused = false;
        }

        /// <summary>Leaves the replay on this machine only.</summary>
        public void Skip()
        {
            Skipped = true;
            Stop();
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            ReplayRecorder recorder = ReplayRecorder.Instance;
            bool wanted = round != null && round.Phase == RoundPhase.Replay && recorder != null && recorder.Data != null;
            if (!wanted)
            {
                if (playing != null) Stop();
                Skipped = false;
                return;
            }
            if (Skipped) return;
            if (playing != recorder.Data) Begin(recorder.Data);

            if (!Paused) Time = Mathf.Min(Duration, Time + UnityEngine.Time.deltaTime);
            if (Time >= Duration) Paused = true;
            Apply(Time);
        }

        // ---------- Setup ----------

        private void Begin(ReplayData data)
        {
            Stop();
            playing = data;
            Time = 0f;
            Paused = false;
            ReplayLayout layout = data.Layout;
            rowA = new float[layout.Stride];
            rowB = new float[layout.Stride];

            HideRealObjects();
            BuildPanels(data);
            BuildGhostPlayers(data);
            BuildGhostLoot();
            BuildGhostLasers(layout.Lasers);
            BuildCameras();
            Debug.Log($"[HALF-SEEN] Replay playing: {data.Buffer.Duration:F1} s, {panels.Count} view(s)");
        }

        private void Stop()
        {
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            foreach (GameObject g in ghosts) if (g != null) Destroy(g);
            ghosts.Clear();
            panels.Clear();
            cameras = Array.Empty<Camera>();
            ghostPlayers = Array.Empty<Transform>();
            ghostBeams = ghostOutlines = Array.Empty<LineRenderer>();
            ghostLoot = null;
            playing = null;
        }

        private void HideRealObjects()
        {
            foreach (PlayerIdentity player in PlayerIdentity.AllSortedByNumber())
                Hide(player.GetComponentsInChildren<Renderer>());
            if (FragileLoot.Instance != null) Hide(FragileLoot.Instance.GetComponentsInChildren<Renderer>());
            foreach (LaserEmitter laser in LaserEmitter.All)
                Hide(new Renderer[] { laser.Beam, laser.PingOutline });
        }

        private void Hide(Renderer[] renderers)
        {
            foreach (Renderer r in renderers)
            {
                if (r == null || !r.enabled) continue;
                r.enabled = false;
                hidden.Add(r);
            }
        }

        /// <summary>One view per player, ordered PRISM, CIPHER, ATLAS.</summary>
        private void BuildPanels(ReplayData data)
        {
            for (int slot = 0; slot < data.PlayerNumbers.Length; slot++)
            {
                PlayerIdentity player = Find(data.PlayerNumbers[slot]);
                panels.Add(new Panel
                {
                    Slot = slot,
                    Number = data.PlayerNumbers[slot],
                    Role = player != null ? player.Role : RoleType.None
                });
            }
            panels.Sort((a, b) => RoleOrder(a.Role).CompareTo(RoleOrder(b.Role)));
        }

        private static int RoleOrder(RoleType role) =>
            role == RoleType.Prism ? 0 : role == RoleType.Cipher ? 1 : role == RoleType.Atlas ? 2 : 3;

        private void BuildGhostPlayers(ReplayData data)
        {
            Material body = null;
            foreach (PlayerIdentity p in PlayerIdentity.AllSortedByNumber())
            {
                Renderer r = p.GetComponentInChildren<Renderer>(true);
                if (r != null) body = r.sharedMaterial;
            }

            ghostPlayers = new Transform[data.PlayerNumbers.Length];
            for (int slot = 0; slot < ghostPlayers.Length; slot++)
            {
                var root = new GameObject("GhostPlayer_" + data.PlayerNumbers[slot]);
                ghosts.Add(root);
                Color color = PlayerIdentity.ColorFor(data.PlayerNumbers[slot]);
                Shape(root.transform, PrimitiveType.Capsule, new Vector3(0f, -BodyBelowEye, 0f), 0.7f, body, color * 0.6f);
                Shape(root.transform, PrimitiveType.Sphere, new Vector3(0f, -HeadBelowEye, 0f), 0.44f, body, color);
                ghostPlayers[slot] = root.transform;
            }
        }

        private void Shape(Transform parent, PrimitiveType type, Vector3 position, float scale, Material material, Color color)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            Destroy(shape.GetComponent<Collider>());
            shape.layer = GameLayers.Player;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = Vector3.one * scale;
            var renderer = shape.GetComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            renderer.material.color = color;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildGhostLoot()
        {
            FragileLoot loot = FragileLoot.Instance;
            if (loot == null) return;
            GameObject copy = new GameObject("GhostLoot");
            ghosts.Add(copy);
            foreach (MeshFilter filter in loot.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.GetComponent<MeshRenderer>();
                if (source == null) continue;
                var part = new GameObject(filter.name);
                part.layer = GameLayers.Loot;
                part.transform.SetParent(copy.transform, false);
                part.transform.localPosition = loot.transform.InverseTransformPoint(filter.transform.position);
                part.transform.localRotation = Quaternion.Inverse(loot.transform.rotation) * filter.transform.rotation;
                part.transform.localScale = filter.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            }
            ghostLoot = copy.transform;
        }

        private void BuildGhostLasers(int count)
        {
            LaserEmitter template = LaserEmitter.All.Count > 0 ? LaserEmitter.All[0] : null;
            ghostBeams = new LineRenderer[count];
            ghostOutlines = new LineRenderer[count];
            for (int l = 0; l < count; l++)
            {
                ghostBeams[l] = Line("GhostBeam_" + l, template != null ? template.Beam : null, GameLayers.LaserVisuals);
                ghostOutlines[l] = Line("GhostPing_" + l, template != null ? template.PingOutline : null, 0);
            }
        }

        private LineRenderer Line(string name, LineRenderer template, int layer)
        {
            var go = new GameObject(name) { layer = template != null ? template.gameObject.layer : layer };
            ghosts.Add(go);
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (template != null)
            {
                line.sharedMaterials = template.sharedMaterials;
                line.startWidth = template.startWidth;
                line.endWidth = template.endWidth;
                line.startColor = template.startColor;
                line.endColor = template.endColor;
            }
            return line;
        }

        private void BuildCameras()
        {
            cameras = new Camera[panels.Count];
            for (int i = 0; i < panels.Count; i++)
            {
                var go = new GameObject("ReplayCamera_" + UIText.RoleName(panels[i].Role));
                ghosts.Add(go);
                Camera cam = go.AddComponent<Camera>();
                cam.rect = new UnityEngine.Rect(i / (float)panels.Count, 0f, 1f / panels.Count, 1f);
                cam.depth = CameraDepth;
                cam.fieldOfView = CameraFov;
                cam.nearClipPlane = 0.05f;
                cam.cullingMask = GameLayers.CullingMaskFor(panels[i].Role);
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cameras[i] = cam;
            }
        }

        // ---------- Playback ----------

        private void Apply(float time)
        {
            ReplayBuffer buffer = playing.Buffer;
            ReplayLayout layout = playing.Layout;
            int a = buffer.FrameAtOrBefore(time);
            int b = Mathf.Min(a + 1, buffer.Count - 1);
            buffer.CopyFrame(a, rowA);
            buffer.CopyFrame(b, rowB);
            float span = rowB[0] - rowA[0];
            float t = span > 0f ? Mathf.Clamp01((time - rowA[0]) / span) : 0f;

            for (int slot = 0; slot < ghostPlayers.Length; slot++)
            {
                int at = layout.PlayerAt(slot);
                Vector3 eye = Vector3.Lerp(Vec(rowA, at), Vec(rowB, at), t);
                float yaw = Mathf.LerpAngle(rowA[at + 3], rowB[at + 3], t);
                float pitch = Mathf.Lerp(rowA[at + 4], rowB[at + 4], t);
                ghostPlayers[slot].SetPositionAndRotation(eye, Quaternion.Euler(0f, yaw, 0f));
                for (int i = 0; i < panels.Count; i++)
                    if (panels[i].Slot == slot) cameras[i].transform.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0f));
            }

            int loot = layout.LootAt;
            if (ghostLoot != null)
            {
                var qa = new Quaternion(rowA[loot + 3], rowA[loot + 4], rowA[loot + 5], rowA[loot + 6]);
                var qb = new Quaternion(rowB[loot + 3], rowB[loot + 4], rowB[loot + 5], rowB[loot + 6]);
                ghostLoot.SetPositionAndRotation(Vector3.Lerp(Vec(rowA, loot), Vec(rowB, loot), t),
                    Quaternion.Slerp(Normalised(qa), Normalised(qb), t));
                ghostLoot.gameObject.SetActive(rowA[loot + 7] > 0f);
            }
            LootValue = rowA[loot + 7];

            bool pinged = PingActive(time);
            for (int l = 0; l < ghostBeams.Length; l++)
            {
                int at = layout.LaserAt(l);
                Vector3 start = Vector3.Lerp(Vec(rowA, at), Vec(rowB, at), t);
                Vector3 end = Vector3.Lerp(Vec(rowA, at + 3), Vec(rowB, at + 3), t);
                ghostBeams[l].SetPosition(0, start);
                ghostBeams[l].SetPosition(1, end);
                ghostOutlines[l].enabled = pinged;
                ghostOutlines[l].SetPosition(0, start);
                ghostOutlines[l].SetPosition(1, end);
            }
        }

        private bool PingActive(float time)
        {
            float duration = RoundManager.Instance != null ? RoundManager.Instance.PingDuration : 0f;
            ReplayBuffer buffer = playing.Buffer;
            for (int i = 0; i < buffer.EventCount; i++)
            {
                ReplayEvent e = buffer.GetEvent(i);
                if (e.Type == ReplayEventType.Ping && time >= e.Time && time < e.Time + duration) return true;
            }
            return false;
        }

        private static Vector3 Vec(float[] row, int at) => new Vector3(row[at], row[at + 1], row[at + 2]);

        private static Quaternion Normalised(Quaternion q)
        {
            float m = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return m > 0.0001f ? new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m) : Quaternion.identity;
        }

        private static PlayerIdentity Find(int number)
        {
            foreach (PlayerIdentity p in PlayerIdentity.AllSortedByNumber())
                if (p.Number == number) return p;
            return null;
        }
    }
}
