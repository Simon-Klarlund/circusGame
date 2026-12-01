using System;
using CircusGame.DayNight;
using CircusGame.Show;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Runs the AD3 sickness rules (<see cref="SicknessModel"/>, decisions SY-1 to SY-6) on the host and hands each
    /// player's result to <see cref="CharacterAppearanceNetwork.SetSickness"/>, which sends it to everyone.
    /// Other systems report what happened through the small static API (<see cref="ReportSmoked"/>,
    /// <see cref="ReportShowMishap"/>); calls on a client are ignored, so they can be made from shared code.
    /// On every machine it also shows the local player a short line when a new effect appears on them.
    /// Added next to the appearance network by <see cref="CharacterCustomizationInstaller"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SicknessDirector : MonoBehaviour
    {
        /// <summary>
        /// Quality of Stefan's standard pack in the show. The show now reports each ring with the quality of the pack
        /// the performer actually holds (M4-5, <c>StageBlendEffects.DefaultPackQuality</c> for the standard pack).
        /// </summary>
        public const int ShowPackQuality = 50;

        const float k_UpdateInterval = 0.25f;

        readonly SicknessModel m_Model = new SicknessModel();

        NetworkManager m_NetworkManager;
        CharacterAppearanceNetwork m_Appearance;
        DayNightCycle m_Cycle;
        int m_LastDay = -1;
        float m_NextUpdate;
        SicknessState m_LastLocal;
        bool m_HasLastLocal;

        /// <summary>The component in the running scene.</summary>
        public static SicknessDirector Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>
        /// Server only: a player smoked one cigarette of the given quality (0..100). A quality at or under
        /// <see cref="SicknessTuning.BadBatchQualityAtMost"/> (the night's bad batch) hits hard at once.
        /// This is the hook for the night and for smoking blends on stage.
        /// </summary>
        public static void ReportSmoked(ulong clientId, int quality)
        {
            var director = Current;
            if (director != null && director.IsServer)
            {
                director.m_Model.Smoke(clientId, quality, Now);
                director.PushNow();
            }
        }

        /// <summary>Server only: something went wrong for a player in the show (fell, coughed, got hit).</summary>
        public static void ReportShowMishap(ulong clientId, FailType fail)
        {
            var director = Current;
            if (director != null && director.IsServer)
            {
                director.m_Model.ShowMishap(clientId, fail, Now);
                director.PushNow();
            }
        }

        static double Now => Time.unscaledTimeAsDouble;

        bool IsServer => m_NetworkManager != null && m_NetworkManager.IsServer;

        /// <summary>Hooks into the session. Call once, right after adding the component.</summary>
        public void Initialize(NetworkManager networkManager, CharacterAppearanceNetwork appearance)
        {
            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_Appearance = appearance != null ? appearance : throw new ArgumentNullException(nameof(appearance));
            m_NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
        }

        void Awake()
        {
            Current = this;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
            }

            if (m_Cycle != null)
            {
                m_Cycle.PhaseChanged -= OnPhaseChanged;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || m_Appearance == null)
            {
                return;
            }

            HookDayNight();

            if (IsServer && Time.unscaledTime >= m_NextUpdate)
            {
                PushNow();
            }

            UpdateLocalToasts();
        }

        void PushNow()
        {
            m_NextUpdate = Time.unscaledTime + k_UpdateInterval;
            var now = Now;
            m_Model.Tick(now);
            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                // SetSickness skips the broadcast when nothing changed, so this is cheap at 4 Hz.
                m_Appearance.SetSickness(clientId, m_Model.GetState(clientId, now));
            }
        }

        void HookDayNight()
        {
            if (m_Cycle != null || DayNightCycle.Current == null)
            {
                return;
            }

            m_Cycle = DayNightCycle.Current;
            m_Cycle.PhaseChanged += OnPhaseChanged;
            m_LastDay = m_Cycle.State.DayNumber;
        }

        void OnPhaseChanged(DayNightState state)
        {
            // Every machine hears this; only the host changes the rules' state.
            if (state.DayNumber > m_LastDay && m_LastDay >= 0 && IsServer)
            {
                m_Model.NewDay();
                PushNow();
            }

            if (state.DayNumber > m_LastDay && m_LastDay >= 0 && m_HasLastLocal && !m_LastLocal.IsHealthy)
            {
                PickupFeedback.Toast(SicknessTexts.SleptItOff);
            }

            m_LastDay = state.DayNumber;
        }

        void UpdateLocalToasts()
        {
            var local = m_Appearance.GetSickness(m_NetworkManager.LocalClientId);
            if (m_HasLastLocal && local != m_LastLocal)
            {
                // Only one line fits under the crosshair, so the wildest new effect wins.
                string line = null;
                foreach (var effect in SicknessTexts.WildestFirst)
                {
                    if (local.GetLevel(effect) > 0 && m_LastLocal.GetLevel(effect) == 0)
                    {
                        line = SicknessTexts.Onset(effect);
                        break;
                    }
                }

                if (line != null)
                {
                    PickupFeedback.Toast(line);
                }
            }

            m_LastLocal = local;
            m_HasLastLocal = true;
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (IsServer)
            {
                m_Model.Remove(clientId);
            }
        }

        void OnStopped(bool wasHost)
        {
            m_Model.Clear();
            m_HasLastLocal = false;
            // A new session starts its own day count, so its first morning must not be skipped.
            m_LastDay = -1;
        }
    }
}
