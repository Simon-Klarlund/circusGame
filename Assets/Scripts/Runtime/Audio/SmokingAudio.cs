using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The sounds of the show's cigarette flow, without touching the show code. It watches the local performer's
    /// <see cref="ShowParticipant.InhaleProgress"/>: when it starts rising there is a lighter flick and the tip crackles
    /// while the smoke is held; when it drops back to zero the crackle stops, and if the bar was nearly full the performer
    /// coughs (the show's "Coughed" fail). The breath out for each smoke ring comes from
    /// <see cref="ShowDirector.SmokeRingBlown"/>, so every player hears every ring from where it was blown.
    /// The sickness cough (SY) has its own recorded sounds; <see cref="SmokingSounds.Cough"/> fills in when there are none.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmokingAudio : MonoBehaviour
    {
        const float k_MouthHeight = 1.5f;

        AudioSource m_Inhale;
        float m_LastProgress;
        bool m_Inhaling;

        void Awake()
        {
            var go = new GameObject("Inhale crackle");
            go.transform.SetParent(transform, false);
            m_Inhale = go.AddComponent<AudioSource>();
            SpatialSound.Configure(m_Inhale, AudioTuning.SmokeMinDistance, AudioTuning.SmokeMaxDistance);
            m_Inhale.loop = true;
            m_Inhale.clip = SmokingSounds.InhaleLoop;
            m_Inhale.volume = AudioTuning.InhaleVolume;
            ShowDirector.SmokeRingBlown += OnSmokeRing;
        }

        void OnDestroy()
        {
            ShowDirector.SmokeRingBlown -= OnSmokeRing;
        }

        void Update()
        {
            var local = ShowParticipant.Local;
            var progress = local != null ? local.InhaleProgress : 0f;
            var player = FirstPersonPlayer.Local;
            if (player != null)
            {
                m_Inhale.transform.position = player.transform.position + Vector3.up * k_MouthHeight;
            }

            if (progress > 0.001f && !m_Inhaling)
            {
                m_Inhaling = true;
                PlayAtMouth(SmokingSounds.Lighter, 0.8f);
                m_Inhale.Play();
            }
            else if (progress <= 0.001f && m_Inhaling)
            {
                m_Inhaling = false;
                m_Inhale.Stop();
                if (m_LastProgress >= AudioTuning.CoughProgress)
                {
                    PlayAtMouth(SmokingSounds.Cough, 0.9f);
                }
            }

            if (m_Inhaling)
            {
                m_Inhale.pitch = 0.9f + 0.3f * Mathf.Clamp01(progress);
            }

            m_LastProgress = progress;
        }

        void PlayAtMouth(AudioClip clip, float volume)
        {
            SpatialSound.PlayAt(clip, m_Inhale.transform.position, volume, AudioTuning.SmokeMinDistance, AudioTuning.SmokeMaxDistance);
        }

        static void OnSmokeRing(Vector3 origin, Vector3 direction)
        {
            SpatialSound.PlayAt(SmokingSounds.Exhale, origin, 0.8f, AudioTuning.SmokeMinDistance, AudioTuning.SmokeMaxDistance, Random.Range(0.92f, 1.08f));
        }
    }
}
