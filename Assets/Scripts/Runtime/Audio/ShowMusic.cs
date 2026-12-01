using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// The circus organ that plays while a show is running (#99), without touching the show code. It reads the phase and
    /// the hype from <see cref="ShowDirector.Instance"/> (the same on every client), fades in when the entrance starts and
    /// out when the show is over. A higher hype plays the waltz a little quicker and brings in a bright upper layer.
    /// The master volume from the settings (UI-5) is applied by Unity to every source, so it works here without more code.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowMusic : MonoBehaviour
    {
        AudioSource m_Base;
        AudioSource m_Bright;
        float m_Level;
        bool m_Playing;

        void Awake()
        {
            m_Base = CreateSource("Show music");
            m_Bright = CreateSource("Show music bright");
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var wanted = director != null && ShowMusicScore.PlaysIn(director.Phase);
            var hype = director != null ? director.Hype : 0f;
            m_Level = ShowMusicScore.FadeStep(m_Level, wanted, Time.unscaledDeltaTime);

            if (m_Level <= 0f)
            {
                if (m_Playing)
                {
                    m_Playing = false;
                    m_Base.Stop();
                    m_Bright.Stop();
                }

                return;
            }

            if (!m_Playing)
            {
                // The clips are made on the first show (and cached); both start in the same frame so they stay in step.
                m_Base.clip = ShowMusicSounds.Base;
                m_Bright.clip = ShowMusicSounds.Bright;
                m_Base.Play();
                m_Bright.Play();
                m_Playing = true;
            }

            var tempo = ShowMusicScore.TempoScale(hype);
            m_Base.pitch = tempo;
            m_Bright.pitch = tempo;
            var volume = AudioTuning.MusicVolume * m_Level;
            m_Base.volume = volume;
            m_Bright.volume = volume * ShowMusicScore.BrightLayer(hype);
        }

        AudioSource CreateSource(string sourceName)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
