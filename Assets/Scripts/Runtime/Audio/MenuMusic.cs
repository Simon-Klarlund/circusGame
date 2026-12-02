using CircusGame.Lobby;
using CircusGame.Networking;
using UnityEngine;

namespace CircusGame.Audio
{
    /// <summary>
    /// Plays the dusty gramophone waltz (ST-3, POL-5) while the main menu or the lobby is up, fading in, and fades it out
    /// when the game starts or a session is running. Local only; it reads the session and lobby state that already exist.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuMusic : MonoBehaviour
    {
        const float k_Volume = 0.22f;
        const float k_FadeInSeconds = 2.5f;
        const float k_FadeOutSeconds = 1.2f;

        AudioSource m_Source;
        float m_Level;

        void Awake()
        {
            m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.loop = true;
            m_Source.playOnAwake = false;
            m_Source.spatialBlend = 0f;
            m_Source.pitch = 0.9f;
        }

        void Update()
        {
            var session = SessionService.Current;
            var lobby = LobbyNetwork.Current;
            var offline = session == null || session.State == SessionState.Offline;
            var inLobby = lobby != null && lobby.InLobby;
            var wanted = offline || inLobby;

            var seconds = wanted ? k_FadeInSeconds : k_FadeOutSeconds;
            var step = Time.unscaledDeltaTime / seconds;
            m_Level = wanted ? Mathf.Min(1f, m_Level + step) : Mathf.Max(0f, m_Level - step);

            if (m_Level <= 0f)
            {
                if (m_Source.isPlaying)
                {
                    m_Source.Stop();
                }

                return;
            }

            if (!m_Source.isPlaying)
            {
                m_Source.clip = MenuMusicSounds.Clip;
                m_Source.Play();
            }

            m_Source.volume = k_Volume * m_Level;
        }
    }
}
