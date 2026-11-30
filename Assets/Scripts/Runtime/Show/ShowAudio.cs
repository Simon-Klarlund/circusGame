using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Plays the crowd: a loop that follows the mood, and one-shot reactions and cues. Local only; every client
    /// plays what the server's hype and events say.
    /// </summary>
    public sealed class ShowAudio : MonoBehaviour
    {
        readonly Dictionary<CrowdMood, AudioClip> m_Loops = new Dictionary<CrowdMood, AudioClip>();
        readonly Dictionary<CrowdReaction, AudioClip> m_Reactions = new Dictionary<CrowdReaction, AudioClip>();
        AudioSource m_LoopA;
        AudioSource m_LoopB;
        AudioSource m_OneShots;
        CrowdMood? m_CurrentMood;
        bool m_UsingA;
        float m_Crossfade = 1f;

        void Awake()
        {
            m_LoopA = CreateSource("Crowd loop A", true);
            m_LoopB = CreateSource("Crowd loop B", true);
            m_OneShots = CreateSource("Crowd reactions", false);

            // Make every clip up front so the first reaction in a show doesn't hitch.
            foreach (CrowdMood mood in System.Enum.GetValues(typeof(CrowdMood)))
            {
                GetLoop(mood);
            }

            foreach (CrowdReaction reaction in System.Enum.GetValues(typeof(CrowdReaction)))
            {
                m_Reactions[reaction] = ProceduralSounds.Reaction(reaction);
            }
        }

        /// <summary>Sets the crowd loop; null silences it (outside a show).</summary>
        public void SetMood(CrowdMood? mood)
        {
            if (mood == m_CurrentMood)
            {
                return;
            }

            m_CurrentMood = mood;
            m_UsingA = !m_UsingA;
            var next = m_UsingA ? m_LoopA : m_LoopB;
            if (mood.HasValue)
            {
                next.clip = GetLoop(mood.Value);
                next.volume = 0f;
                next.Play();
            }
            else
            {
                next.Stop();
            }

            m_Crossfade = 0f;
        }

        public void Play(CrowdReaction reaction, float volume = 0.8f)
        {
            if (!m_Reactions.TryGetValue(reaction, out var clip))
            {
                clip = ProceduralSounds.Reaction(reaction);
                m_Reactions.Add(reaction, clip);
            }

            m_OneShots.PlayOneShot(clip, volume);
        }

        void Update()
        {
            if (m_Crossfade >= 1f)
            {
                return;
            }

            m_Crossfade = Mathf.Min(1f, m_Crossfade + Time.deltaTime);
            var current = m_UsingA ? m_LoopA : m_LoopB;
            var previous = m_UsingA ? m_LoopB : m_LoopA;
            current.volume = m_CurrentMood.HasValue ? 0.5f * m_Crossfade : 0f;
            previous.volume = 0.5f * (1f - m_Crossfade);
            if (m_Crossfade >= 1f)
            {
                previous.Stop();
            }
        }

        AudioClip GetLoop(CrowdMood mood)
        {
            if (!m_Loops.TryGetValue(mood, out var clip))
            {
                clip = ProceduralSounds.CrowdLoop(mood);
                m_Loops.Add(mood, clip);
            }

            return clip;
        }

        AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
