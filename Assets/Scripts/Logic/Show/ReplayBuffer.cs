using System;

namespace CircusGame.Show
{
    /// <summary>
    /// The local recording of the act for the replay (#20, RP-2): a ring buffer of <see cref="ReplayFrame"/>s taken at
    /// <see cref="ReplayTuning.SampleRate"/>. When it is full the oldest frame is overwritten. Times must rise; a
    /// sample at or before the newest one is refused (Netcode's server time can step back a little on a client).
    /// </summary>
    public sealed class ReplayBuffer
    {
        readonly ReplayFrame[] m_Frames;
        int m_Head;
        int m_Count;

        public ReplayBuffer(int capacity = ReplayTuning.BufferFrames)
        {
            if (capacity < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "The replay buffer needs room for at least two frames.");
            }

            m_Frames = new ReplayFrame[capacity];
        }

        public int Capacity => m_Frames.Length;
        public int Count => m_Count;
        public double OldestTime => m_Count > 0 ? Get(0).Time : 0d;
        public double NewestTime => m_Count > 0 ? Get(m_Count - 1).Time : 0d;

        /// <summary>The frame at <paramref name="index"/>, 0 being the oldest.</summary>
        public ReplayFrame Get(int index)
        {
            if (index < 0 || index >= m_Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var oldest = m_Count < m_Frames.Length ? 0 : m_Head;
            return m_Frames[(oldest + index) % m_Frames.Length];
        }

        /// <summary>True when it is time for the next sample at <paramref name="now"/>.</summary>
        public bool ShouldSample(double now) => m_Count == 0 || now - NewestTime >= 1.0 / ReplayTuning.SampleRate - 1e-4;

        /// <summary>Starts a new frame at <paramref name="time"/> and returns it to fill, or null if the time is not newer.</summary>
        public ReplayFrame Record(double time)
        {
            if (m_Count > 0 && time <= NewestTime)
            {
                return null;
            }

            var frame = m_Frames[m_Head] ??= new ReplayFrame();
            frame.Reset(time);
            m_Head = (m_Head + 1) % m_Frames.Length;
            if (m_Count < m_Frames.Length)
            {
                m_Count++;
            }

            return frame;
        }

        /// <summary>True when the recording reaches back to <paramref name="time"/> and forward past it.</summary>
        public bool Covers(double time) => m_Count >= 2 && time >= OldestTime && time <= NewestTime;

        /// <summary>
        /// The two frames around <paramref name="time"/> and how far between them it lies (0 to 1). Before the first or
        /// after the last frame it clamps to that frame. False when the buffer is empty.
        /// </summary>
        public bool TryBracket(double time, out ReplayFrame before, out ReplayFrame after, out float t)
        {
            before = null;
            after = null;
            t = 0f;
            if (m_Count == 0)
            {
                return false;
            }

            if (time <= OldestTime || m_Count == 1)
            {
                before = after = Get(0);
                return true;
            }

            if (time >= NewestTime)
            {
                before = after = Get(m_Count - 1);
                return true;
            }

            // Binary search for the last frame at or before the time.
            int low = 0, high = m_Count - 1;
            while (high - low > 1)
            {
                var middle = (low + high) / 2;
                if (Get(middle).Time <= time)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            before = Get(low);
            after = Get(high);
            var span = after.Time - before.Time;
            t = span > 1e-9 ? (float)((time - before.Time) / span) : 0f;
            return true;
        }

        public void Clear()
        {
            m_Head = 0;
            m_Count = 0;
        }
    }
}
