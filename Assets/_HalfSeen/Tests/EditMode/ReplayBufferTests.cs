using HalfSeen.Replay;
using NUnit.Framework;

namespace HalfSeen.Tests
{
    public class ReplayBufferTests
    {
        private static float[] Frame(float time, int stride)
        {
            var frame = new float[stride];
            frame[0] = time;
            for (int i = 1; i < stride; i++) frame[i] = time * 10f + i;
            return frame;
        }

        [Test]
        public void Wraps_KeepingTheNewestFrames()
        {
            var buffer = new ReplayBuffer(450, 4);
            for (int i = 0; i < 500; i++) buffer.Record(Frame(i, 4));
            Assert.AreEqual(450, buffer.Count);
            Assert.AreEqual(50f, buffer.TimeOf(0));
            Assert.AreEqual(499f, buffer.TimeOf(449));
            Assert.AreEqual(449f, buffer.Duration);
        }

        [Test]
        public void Export_IsOldestFirst_AfterWrapping()
        {
            var buffer = new ReplayBuffer(3, 2);
            for (int i = 0; i < 5; i++) buffer.Record(Frame(i, 2));
            CollectionAssert.AreEqual(new[] { 2f, 21f, 3f, 31f, 4f, 41f }, buffer.ExportFrames());
        }

        [Test]
        public void CopyFrame_ReturnsTheWholeRow()
        {
            var buffer = new ReplayBuffer(5, 3);
            buffer.Record(Frame(7f, 3));
            var row = new float[3];
            buffer.CopyFrame(0, row);
            CollectionAssert.AreEqual(new[] { 7f, 71f, 72f }, row);
        }

        [Test]
        public void FrameAtOrBefore_FindsTheRightFrame()
        {
            var buffer = new ReplayBuffer(10, 1);
            for (int i = 0; i < 10; i++) buffer.Record(new[] { i * 0.5f });
            Assert.AreEqual(0, buffer.FrameAtOrBefore(-1f));
            Assert.AreEqual(2, buffer.FrameAtOrBefore(1.2f));
            Assert.AreEqual(9, buffer.FrameAtOrBefore(99f));
        }

        [Test]
        public void Events_WrapAtTheLimit()
        {
            var buffer = new ReplayBuffer(1, 1);
            for (int i = 0; i < ReplayBuffer.MaxEvents + 6; i++)
                buffer.AddEvent(new ReplayEvent { Time = i, Type = ReplayEventType.LaserHit });
            Assert.AreEqual(ReplayBuffer.MaxEvents, buffer.EventCount);
            Assert.AreEqual(6f, buffer.GetEvent(0).Time);
        }

        [Test]
        public void Quantise_RoundTripsWithinOneStep()
        {
            var layout = new ReplayLayout(3, 4);
            float[] scales = layout.Scales();
            var frame = new float[layout.Stride];
            frame[0] = 14.987f;
            frame[layout.PlayerAt(1)] = -12.345f;        // position
            frame[layout.PlayerAt(1) + 3] = 179.99f;     // yaw
            frame[layout.LootAt + 6] = 0.7071f;          // rotation
            frame[layout.LootAt + 7] = 24099f;           // value
            frame[layout.LaserAt(3) + 4] = 1.9f;

            float[] back = ReplayBuffer.Dequantise(ReplayBuffer.Quantise(frame, scales), scales);
            for (int i = 0; i < frame.Length; i++)
                Assert.AreEqual(frame[i], back[i], 1f / scales[i] + 1e-4f, $"field {i}");
        }

        [Test]
        public void Quantise_ClampsOutOfRange()
        {
            short[] q = ReplayBuffer.Quantise(new[] { 1e6f, -1e6f }, new[] { 1f, 1f });
            Assert.AreEqual(short.MaxValue, q[0]);
            Assert.AreEqual(short.MinValue, q[1]);
        }

        [Test]
        public void FifteenSecondsAtThirtyHz_IsUnder50KB()
        {
            var layout = new ReplayLayout(3, 4);
            Assert.Less(15 * 30 * layout.Stride * sizeof(short), 50 * 1024);
        }
    }
}
