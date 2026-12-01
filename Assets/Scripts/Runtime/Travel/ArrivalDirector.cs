using System;
using CircusGame.Bootstrap;
using CircusGame.Lobby;
using UnityEngine;

namespace CircusGame.Travel
{
    /// <summary>
    /// Starts the arrival in Braila (CH-3) on the host when the lobby's Play is pressed: everyone is put in the truck on
    /// the road into town, the city cutscene plays and the crew drives the last stretch to the circus lot. It does nothing
    /// when the road trip is switched off (<c>-noroadtrip</c>), when the intro is skipped (<c>-skipintro</c>) or when the
    /// session skipped the lobby (<c>-host</c>), so quick tests still start at the lot. Added after the scene loads by its
    /// own installer method, so neither the lobby nor the road trip needs to know about it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArrivalDirector : MonoBehaviour
    {
        LobbyNetwork m_Lobby;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null || FindAnyObjectByType<ArrivalDirector>() != null)
            {
                return;
            }

            new GameObject("Arrival").AddComponent<ArrivalDirector>();
        }

        void Update()
        {
            // The lobby and the road trip come from other installers, in no fixed order, so hook up lazily.
            var lobby = LobbyNetwork.Current;
            if (lobby == m_Lobby)
            {
                return;
            }

            if (m_Lobby != null)
            {
                m_Lobby.Started -= OnLobbyStarted;
            }

            m_Lobby = lobby;
            if (m_Lobby != null)
            {
                m_Lobby.Started += OnLobbyStarted;
            }
        }

        void OnDestroy()
        {
            if (m_Lobby != null)
            {
                m_Lobby.Started -= OnLobbyStarted;
            }
        }

        void OnLobbyStarted()
        {
            var network = RoadTripNetwork.Current;
            if (m_Lobby == null || !m_Lobby.IsHost || network == null || !RoadTrip.Enabled)
            {
                return;
            }

            if (LaunchOptions.Parse(Environment.GetCommandLineArgs()).SkipIntro)
            {
                return;
            }

            if (!network.TryBeginArrival(null))
            {
                Debug.LogWarning("[Arrival] Could not start the arrival in Braila (no truck yet?); the crew starts at the lot.");
            }
        }
    }
}
