using System;
using FishNet.Object;
using HalfSeen.Core;
using HalfSeen.Lasers;
using HalfSeen.Loot;
using HalfSeen.Player;
using HalfSeen.Round;
using UnityEngine;

namespace HalfSeen.Replay
{
    /// <summary>
    /// Host: records the heist at replayHz into a ring buffer holding the last replaySeconds.
    /// When the heist ends it sends the buffer to every machine in chunks of quantised shorts
    /// (FishNet refuses split messages over TransportManager.MaximumClientPacketSize, 20 KB by default).
    /// </summary>
    public class ReplayRecorder : NetworkBehaviour
    {
        private const int ChunkShorts = 4000; // 8 KB per message

        [SerializeField] private BalanceConfig config;

        private ReplayBuffer buffer;
        private ReplayLayout layout;
        private PlayerIdentity[] players = Array.Empty<PlayerIdentity>();
        private float[] row;
        private float heistStart;
        private float nextSample;

        // Receiving side.
        private short[] incoming;
        private int chunksLeft;
        private int[] incomingPlayers;
        private float[] incomingEventFloats;
        private int[] incomingEventInts;
        private int incomingLasers;

        public static ReplayRecorder Instance { get; private set; }

        /// <summary>The received replay on this machine, or null.</summary>
        public ReplayData Data { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- Recording (host) ----------

        private void Update()
        {
            if (!IsServerInitialized || !config.replayEnabled) return;
            RoundManager round = RoundManager.Instance;
            if (round == null || round.Phase != RoundPhase.Heist)
            {
                buffer = null;
                return;
            }
            if (buffer == null) Begin();
            if (Time.time < nextSample) return;
            // Step the schedule, not the clock, so a slow frame does not lower the rate.
            float interval = 1f / Mathf.Max(1, config.replayHz);
            nextSample = Mathf.Max(nextSample + interval, Time.time - interval);
            Sample();
        }

        private void Begin()
        {
            players = PlayerIdentity.AllSortedByNumber();
            layout = new ReplayLayout(players.Length, LaserEmitter.All.Count);
            int capacity = Mathf.Max(1, Mathf.CeilToInt(config.replaySeconds * config.replayHz));
            buffer = new ReplayBuffer(capacity, layout.Stride);
            row = new float[layout.Stride];
            heistStart = Time.time;
            nextSample = Time.time;
        }

        private void Sample()
        {
            row[0] = Time.time - heistStart;
            for (int p = 0; p < players.Length; p++)
            {
                int at = layout.PlayerAt(p);
                PlayerIdentity player = players[p];
                if (player == null) continue; // left mid-round: keep the last pose
                PlayerLook look = player.GetComponent<PlayerLook>();
                Vector3 eye = look.Eye.position;
                row[at] = eye.x;
                row[at + 1] = eye.y;
                row[at + 2] = eye.z;
                row[at + 3] = Mathf.DeltaAngle(0f, player.transform.eulerAngles.y);
                row[at + 4] = look.Pitch;
            }

            FragileLoot loot = FragileLoot.Instance;
            if (loot != null)
            {
                int at = layout.LootAt;
                Vector3 position = loot.transform.position;
                Quaternion rotation = loot.transform.rotation;
                row[at] = position.x;
                row[at + 1] = position.y;
                row[at + 2] = position.z;
                row[at + 3] = rotation.x;
                row[at + 4] = rotation.y;
                row[at + 5] = rotation.z;
                row[at + 6] = rotation.w;
                row[at + 7] = loot.Value;
            }

            for (int l = 0; l < layout.Lasers && l < LaserEmitter.All.Count; l++)
            {
                LaserEmitter laser = LaserEmitter.All[l];
                int at = layout.LaserAt(l);
                Vector3 start = laser.transform.position;
                Vector3 end = laser.BeamEnd;
                row[at] = start.x;
                row[at + 1] = start.y;
                row[at + 2] = start.z;
                row[at + 3] = end.x;
                row[at + 4] = end.y;
                row[at + 5] = end.z;
            }
            buffer.Record(row);
        }

        /// <summary>Host: notes an event for the timeline. Ignored outside the heist.</summary>
        public static void ServerEvent(ReplayEventType type, int player, Vector3 point, float amount = 0f)
        {
            HalfSeen.Stats.RoundLogger.ServerNote(type, player, amount);
            ReplayRecorder recorder = Instance;
            if (recorder == null || !recorder.IsServerInitialized || recorder.buffer == null) return;
            recorder.buffer.AddEvent(new ReplayEvent
            {
                Time = Time.time - recorder.heistStart,
                Type = type,
                Player = player,
                X = point.x,
                Y = point.y,
                Z = point.z
            });
        }

        // ---------- Sending (host) ----------

        /// <summary>Host: called once when the heist ends.</summary>
        public void ServerSend()
        {
            if (!IsServerInitialized || buffer == null || buffer.Count == 0) return;
            Sample(); // the very last moment

            float[] frames = buffer.ExportFrames();
            float start = frames[0];
            for (int i = 0; i < frames.Length; i += layout.Stride) frames[i] -= start;
            short[] packed = ReplayBuffer.Quantise(frames, layout.Scales());

            var eventFloats = new System.Collections.Generic.List<float>();
            var eventInts = new System.Collections.Generic.List<int>();
            for (int i = 0; i < buffer.EventCount; i++)
            {
                ReplayEvent e = buffer.GetEvent(i);
                if (e.Time < start) continue; // before the replay window
                eventFloats.Add(e.Time - start);
                eventFloats.Add(e.X);
                eventFloats.Add(e.Y);
                eventFloats.Add(e.Z);
                eventInts.Add((int)e.Type);
                eventInts.Add(e.Player);
            }

            var numbers = new int[players.Length];
            for (int p = 0; p < players.Length; p++) numbers[p] = players[p] != null ? players[p].Number : 0;
            int chunks = Mathf.CeilToInt(packed.Length / (float)ChunkShorts);
            ObserversHeader(numbers, layout.Lasers, packed.Length, chunks, eventFloats.ToArray(), eventInts.ToArray());
            for (int c = 0; c < chunks; c++)
            {
                int length = Mathf.Min(ChunkShorts, packed.Length - c * ChunkShorts);
                var part = new short[length];
                Array.Copy(packed, c * ChunkShorts, part, 0, length);
                ObserversChunk(c, part);
            }
            Debug.Log($"[HALF-SEEN] Replay sent: {buffer.Count} frames, {buffer.Duration:F1} s, " +
                      $"{packed.Length * sizeof(short) / 1024f:F1} KB in {chunks} chunk(s), {eventInts.Count / 2} event(s)");
            buffer = null;
        }

        // ---------- Receiving (everyone) ----------

        [ObserversRpc]
        private void ObserversHeader(int[] playerNumbers, int lasers, int length, int chunks, float[] eventFloats, int[] eventInts)
        {
            Data = null;
            incoming = new short[length];
            chunksLeft = chunks;
            incomingPlayers = playerNumbers ?? Array.Empty<int>();
            incomingLasers = lasers;
            incomingEventFloats = eventFloats ?? Array.Empty<float>();
            incomingEventInts = eventInts ?? Array.Empty<int>();
        }

        [ObserversRpc]
        private void ObserversChunk(int index, short[] part)
        {
            if (incoming == null || part == null) return;
            Array.Copy(part, 0, incoming, index * ChunkShorts, part.Length);
            if (--chunksLeft > 0) return;

            var receivedLayout = new ReplayLayout(incomingPlayers.Length, incomingLasers);
            float[] frames = ReplayBuffer.Dequantise(incoming, receivedLayout.Scales());
            ReplayBuffer received = ReplayBuffer.FromFrames(frames, receivedLayout.Stride);
            for (int i = 0; i + 1 < incomingEventInts.Length; i += 2)
            {
                int f = i * 2;
                received.AddEvent(new ReplayEvent
                {
                    Time = incomingEventFloats[f],
                    X = incomingEventFloats[f + 1],
                    Y = incomingEventFloats[f + 2],
                    Z = incomingEventFloats[f + 3],
                    Type = (ReplayEventType)incomingEventInts[i],
                    Player = incomingEventInts[i + 1]
                });
            }
            Data = new ReplayData(received, receivedLayout, incomingPlayers);
            incoming = null;
            Debug.Log($"[HALF-SEEN] Replay received: {received.Count} frames, {received.Duration:F1} s, {received.EventCount} event(s)");
        }
    }

    /// <summary>A replay ready to play on this machine.</summary>
    public sealed class ReplayData
    {
        public readonly ReplayBuffer Buffer;
        public readonly ReplayLayout Layout;
        /// <summary>Player number for each player slot in the frames.</summary>
        public readonly int[] PlayerNumbers;

        public ReplayData(ReplayBuffer buffer, ReplayLayout layout, int[] playerNumbers)
        {
            Buffer = buffer;
            Layout = layout;
            PlayerNumbers = playerNumbers;
        }
    }
}
