using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// Plays a highlight reel (#20, #21): walks through the clips one after another, maps real seconds to recorded time
    /// (slow motion around each clip's moment, RP-6), and can skip a clip or the whole reel (RP-7). Engine-free; the
    /// replay view reads <see cref="SourceTime"/> and <see cref="Current"/> each frame.
    /// </summary>
    public sealed class ReplayPlayback
    {
        readonly List<HighlightClip> m_Clips = new List<HighlightClip>();

        public bool IsPlaying { get; private set; }
        public int ClipIndex { get; private set; }
        public int ClipCount => m_Clips.Count;

        /// <summary>The recorded time being shown now.</summary>
        public double SourceTime { get; private set; }

        /// <summary>Real seconds since the current clip started, for the camera's orbit.</summary>
        public float ClipSeconds { get; private set; }

        public HighlightClip Current => IsPlaying ? m_Clips[ClipIndex] : default;

        /// <summary>True while the current clip plays in slow motion.</summary>
        public bool InSlowMotion => IsPlaying && Math.Abs(SourceTime - Current.MomentTime) <= ReplayTuning.SlowMotionSeconds;

        /// <summary>Raised when the reel ends, played out or skipped.</summary>
        public event Action Finished;

        /// <summary>Starts the reel from its first clip. False (and nothing plays) when there are no clips.</summary>
        public bool Begin(IReadOnlyList<HighlightClip> clips)
        {
            m_Clips.Clear();
            if (clips != null)
            {
                foreach (var clip in clips)
                {
                    if (clip.End > clip.Start)
                    {
                        m_Clips.Add(clip);
                    }
                }
            }

            IsPlaying = false;
            if (m_Clips.Count == 0)
            {
                return false;
            }

            IsPlaying = true;
            StartClip(0);
            return true;
        }

        /// <summary>Moves the reel on by <paramref name="deltaSeconds"/> real seconds.</summary>
        public void Advance(float deltaSeconds)
        {
            if (!IsPlaying || deltaSeconds <= 0f)
            {
                return;
            }

            ClipSeconds += deltaSeconds;
            var speed = InSlowMotion ? ReplayTuning.SlowMotionSpeed : 1f;
            SourceTime += deltaSeconds * speed;
            if (SourceTime >= Current.End)
            {
                NextClip();
            }
        }

        /// <summary>Jumps to the next clip, or ends the reel after the last one.</summary>
        public void NextClip()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (ClipIndex + 1 >= m_Clips.Count)
            {
                Stop();
                return;
            }

            StartClip(ClipIndex + 1);
        }

        /// <summary>Ends the reel at once.</summary>
        public void Stop()
        {
            if (!IsPlaying)
            {
                return;
            }

            IsPlaying = false;
            m_Clips.Clear();
            Finished?.Invoke();
        }

        void StartClip(int index)
        {
            ClipIndex = index;
            ClipSeconds = 0f;
            SourceTime = m_Clips[index].Start;
        }
    }
}
