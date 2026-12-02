using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The sound of a scripted phone call (AR-5): an old car-phone ring while it rings, then a grumpy gibberish
    /// mumble through a tinny phone filter for each subtitle line. Made in code like the other sounds, no audio files.
    /// Local only; every machine plays its own copy from the call it shows.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CallVoice : MonoBehaviour
    {
        AudioSource m_Source;
        AudioClip m_Ring;
        bool m_Ringing;
        string m_LastLine;

        void Awake()
        {
            m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.playOnAwake = false;
            m_Source.spatialBlend = 0f;
            m_Source.volume = 0.8f;
        }

        void OnDestroy()
        {
            if (m_Ring != null)
            {
                Destroy(m_Ring);
            }
        }

        /// <summary>Call every frame with what the call shows now. Null line and not ringing = silence.</summary>
        public void Show(bool ringing, string line, float lineSeconds, int seed)
        {
            if (ringing != m_Ringing)
            {
                m_Ringing = ringing;
                if (ringing)
                {
                    m_Ring ??= MakeRing();
                    m_Source.clip = m_Ring;
                    m_Source.loop = true;
                    m_Source.Play();
                }
                else if (m_Source.clip == m_Ring)
                {
                    m_Source.Stop();
                }
            }

            if (ringing || line == m_LastLine)
            {
                return;
            }

            m_LastLine = line;
            if (string.IsNullOrEmpty(line))
            {
                if (!m_Ringing)
                {
                    m_Source.Stop();
                }

                return;
            }

            if (m_Source.clip != null && m_Source.clip != m_Ring)
            {
                Destroy(m_Source.clip);
            }

            m_Source.loop = false;
            m_Source.clip = MakeMumble(line, Mathf.Max(0.6f, lineSeconds - 0.6f), seed);
            m_Source.Play();
        }

        static AudioClip MakeRing()
        {
            // Two short trills and a pause, like an old car phone.
            var data = SoundSynth.Buffer(2f);
            for (var burst = 0; burst < 2; burst++)
            {
                var start = burst * 0.45f;
                for (var i = 0; i < 8; i++)
                {
                    SoundSynth.Ping(data, start + i * 0.045f, 0.045f, 1350f, 1350f, 0.25f, 1f);
                    SoundSynth.Ping(data, start + i * 0.045f, 0.045f, 1700f, 1700f, 0.18f, 1f);
                }
            }

            return SoundSynth.Make("Car phone ring", data);
        }

        static AudioClip MakeMumble(string line, float seconds, int seed)
        {
            var random = new System.Random(seed ^ line.Length * 7919);
            var length = Mathf.Min(seconds, 0.07f * line.Length + 0.3f);
            var data = SoundSynth.Buffer(length);
            var t = 0f;
            while (t < length - 0.1f)
            {
                // Low, grumbling syllables with a bit of pitch wobble; now and then an angry high one.
                var syllable = 0.07f + (float)random.NextDouble() * 0.09f;
                var angry = random.NextDouble() < 0.12;
                var pitch = angry ? 210f + (float)random.NextDouble() * 60f : 95f + (float)random.NextDouble() * 45f;
                SoundSynth.Harmonic(data, t, syllable, pitch, angry ? 0.35f : 0.28f, 7);
                t += syllable + (random.NextDouble() < 0.15 ? 0.12f : 0.015f);
            }

            // A tinny phone line: cut the lows and highs.
            SoundSynth.HighPass(data, 0.85f);
            SoundSynth.LowPass(data, 0.55f);
            SoundSynth.Gain(data, 2.2f);
            return SoundSynth.Make("Phone mumble", data);
        }
    }
}
