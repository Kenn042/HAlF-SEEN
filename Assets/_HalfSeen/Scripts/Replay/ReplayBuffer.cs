using System;

namespace HalfSeen.Replay
{
    public enum ReplayEventType : byte
    {
        LaserHit,
        LootDamage,
        PanelEntry,
        WrongCode,
        Ping
    }

    /// <summary>Something worth a marker on the replay timeline.</summary>
    public struct ReplayEvent
    {
        public float Time;
        public ReplayEventType Type;
        /// <summary>Player number, or 0 if no player was involved.</summary>
        public int Player;
        public float X, Y, Z;
    }

    /// <summary>
    /// Fixed-size ring buffer of replay frames (MASTER_PROMPT Phase 9). A frame is a flat row of floats
    /// whose first value is its time; nothing grows after construction. Plain C# so it can be unit tested.
    /// </summary>
    public sealed class ReplayBuffer
    {
        public const int MaxEvents = 64;

        private readonly float[] frames;
        private readonly ReplayEvent[] events = new ReplayEvent[MaxEvents];
        private int head;          // next frame slot to write
        private int eventHead;     // next event slot to write

        public ReplayBuffer(int capacity, int stride)
        {
            if (capacity < 1 || stride < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
            Stride = stride;
            frames = new float[capacity * stride];
        }

        public int Capacity { get; }
        public int Stride { get; }
        public int Count { get; private set; }
        public int EventCount { get; private set; }

        /// <summary>Copies one frame in (frame[0] is its time), overwriting the oldest when full.</summary>
        public void Record(float[] frame)
        {
            if (frame == null || frame.Length < Stride) throw new ArgumentException("Frame is shorter than the stride.");
            Array.Copy(frame, 0, frames, head * Stride, Stride);
            head = (head + 1) % Capacity;
            if (Count < Capacity) Count++;
        }

        /// <summary>Index 0 is the oldest frame still held.</summary>
        public void CopyFrame(int index, float[] into)
        {
            Array.Copy(frames, Slot(index) * Stride, into, 0, Stride);
        }

        public float TimeOf(int index) => frames[Slot(index) * Stride];

        public float Duration => Count < 2 ? 0f : TimeOf(Count - 1) - TimeOf(0);

        public void AddEvent(ReplayEvent replayEvent)
        {
            events[eventHead] = replayEvent;
            eventHead = (eventHead + 1) % MaxEvents;
            if (EventCount < MaxEvents) EventCount++;
        }

        /// <summary>Index 0 is the oldest event still held.</summary>
        public ReplayEvent GetEvent(int index)
        {
            if (index < 0 || index >= EventCount) throw new ArgumentOutOfRangeException(nameof(index));
            int oldest = EventCount < MaxEvents ? 0 : eventHead;
            return events[(oldest + index) % MaxEvents];
        }

        public void Clear()
        {
            head = eventHead = Count = EventCount = 0;
        }

        /// <summary>All frames, oldest first, as one flat array.</summary>
        public float[] ExportFrames()
        {
            var flat = new float[Count * Stride];
            for (int i = 0; i < Count; i++) Array.Copy(frames, Slot(i) * Stride, flat, i * Stride, Stride);
            return flat;
        }

        /// <summary>Index of the newest frame whose time is at or before t (0 if none).</summary>
        public int FrameAtOrBefore(float time)
        {
            int low = 0, high = Count - 1, best = 0;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (TimeOf(mid) <= time)
                {
                    best = mid;
                    low = mid + 1;
                }
                else high = mid - 1;
            }
            return best;
        }

        private int Slot(int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            int oldest = Count < Capacity ? 0 : head;
            return (oldest + index) % Capacity;
        }

        // ---------- Compression for the network ----------

        /// <summary>Floats to shorts, field by field: value × scale, rounded and clamped.</summary>
        public static short[] Quantise(float[] values, float[] scales)
        {
            int stride = scales.Length;
            var result = new short[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                float scaled = (float)Math.Round(values[i] * scales[i % stride]);
                result[i] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, scaled));
            }
            return result;
        }

        public static float[] Dequantise(short[] values, float[] scales)
        {
            int stride = scales.Length;
            var result = new float[values.Length];
            for (int i = 0; i < values.Length; i++) result[i] = values[i] / scales[i % stride];
            return result;
        }

        /// <summary>Rebuilds a buffer from exported frames (oldest first).</summary>
        public static ReplayBuffer FromFrames(float[] flat, int stride)
        {
            int count = Math.Max(1, flat.Length / stride);
            var buffer = new ReplayBuffer(count, stride);
            var row = new float[stride];
            for (int i = 0; i + stride <= flat.Length; i += stride)
            {
                Array.Copy(flat, i, row, 0, stride);
                buffer.Record(row);
            }
            return buffer;
        }
    }
}
