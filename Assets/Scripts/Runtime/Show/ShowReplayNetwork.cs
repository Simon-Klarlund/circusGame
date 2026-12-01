using System;
using System.Collections.Generic;
using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The show replay and highlight reel (#20, #21, RP-1 to RP-8). Every machine records its own copy of the act
    /// (<see cref="ReplayBuffer"/>) from what it already sees: the synced player transforms, the ladder and Stefan, so
    /// nothing new is sent while the act runs. The host collects the act's stunts and fails
    /// (<see cref="ShowDirector.MomentMarked"/>), picks the reel with <see cref="HighlightReel"/> when the show reaches the
    /// result board and sends the clips as one small named message. Each machine then plays the reel before the board,
    /// unless the player switched it off in the settings (<see cref="GameSettings.ShowReplay"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowReplayNetwork : MonoBehaviour
    {
        const string k_ReelMessage = "CircusGame.Show.Reel";
        const int k_ClipBytes = 64;

        readonly ReplayBuffer m_Buffer = new ReplayBuffer();
        readonly MomentLog m_Log = new MomentLog();
        readonly List<HighlightClip> m_Clips = new List<HighlightClip>();
        readonly List<HighlightClip> m_Playable = new List<HighlightClip>();
        readonly ReplayPlayback m_Playback = new ReplayPlayback();

        NetworkManager m_NetworkManager;
        bool m_HandlerRegistered;
        bool m_Subscribed;
        bool m_ReelPending;
        ShowPhase m_LastPhase = ShowPhase.Lobby;
        LadderView m_LadderView;
        StefanView m_StefanView;

        /// <summary>The replay in the running scene, for the view and the HUD.</summary>
        public static ShowReplayNetwork Current { get; private set; }

        /// <summary>True while the reel plays on this machine (the result board waits until it is over).</summary>
        public static bool IsPlaying => Current != null && Current.m_Playback.IsPlaying;

        /// <summary>This machine's recording of the act. Read it, don't change it.</summary>
        public ReplayBuffer Buffer => m_Buffer;

        /// <summary>The reel being played.</summary>
        public ReplayPlayback Playback => m_Playback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            Current = this;
        }

        /// <summary>Hooks the replay to the session's network manager. Call once, right after adding the component.</summary>
        public void Initialize(NetworkManager networkManager)
        {
            if (m_NetworkManager != null)
            {
                return;
            }

            m_NetworkManager = networkManager != null ? networkManager : throw new ArgumentNullException(nameof(networkManager));
            m_NetworkManager.OnClientStarted += OnClientStarted;
            m_NetworkManager.OnServerStopped += OnStopped;
            m_NetworkManager.OnClientStopped += OnStopped;
            ShowDirector.MomentMarked += OnMomentMarked;
            ShowDirector.ShowFinished += OnShowFinished;
            m_Subscribed = true;
        }

        void OnDestroy()
        {
            if (m_NetworkManager != null)
            {
                m_NetworkManager.OnClientStarted -= OnClientStarted;
                m_NetworkManager.OnServerStopped -= OnStopped;
                m_NetworkManager.OnClientStopped -= OnStopped;
                UnregisterHandler();
            }

            if (m_Subscribed)
            {
                ShowDirector.MomentMarked -= OnMomentMarked;
                ShowDirector.ShowFinished -= OnShowFinished;
                m_Subscribed = false;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var phase = director != null ? director.Phase : ShowPhase.Lobby;
            if (phase != m_LastPhase)
            {
                OnPhaseChanged(m_LastPhase, phase);
                m_LastPhase = phase;
            }

            if (director == null || m_NetworkManager == null || !m_NetworkManager.IsListening)
            {
                return;
            }

            // RP-2: record the act and the finale (the finale gives the last moment its few seconds after).
            if (phase == ShowPhase.Act || phase == ShowPhase.Finale)
            {
                var now = director.Now;
                if (m_Buffer.ShouldSample(now))
                {
                    Sample(m_Buffer.Record(now));
                }
            }

            if (m_ReelPending && phase == ShowPhase.Results)
            {
                m_ReelPending = false;
                TryStartReel();
            }
        }

        void OnPhaseChanged(ShowPhase from, ShowPhase to)
        {
            // A new act starts a new recording. Moments are only marked in the act, so the host's log is emptied before
            // it, in the entrance. Leaving the board (or a stopped show) ends any reel still playing.
            if (to == ShowPhase.Act && from != ShowPhase.Act)
            {
                m_Buffer.Clear();
            }

            if (to == ShowPhase.Lobby || to == ShowPhase.PrepRoom || to == ShowPhase.Entre)
            {
                m_ReelPending = false;
                m_Playback.Stop();
                if (m_NetworkManager != null && m_NetworkManager.IsServer)
                {
                    m_Log.Clear();
                }
            }
        }

        /// <summary>Fills one frame with every player's pose, the ladder and Stefan as this machine sees them now.</summary>
        void Sample(ReplayFrame frame)
        {
            if (frame == null)
            {
                return;
            }

            foreach (var participant in ShowParticipant.All)
            {
                if (participant == null)
                {
                    continue;
                }

                var body = participant.transform;
                var position = body.position;

                // Other players' pitch is not synced (OwnerNetworkTransform only sends yaw), so only the local player's head tilts.
                var pitch = participant.IsOwner && participant.Player != null ? participant.Player.Pitch : 0f;
                frame.AddActor(participant.OwnerClientId, ReplayPose.FromYaw(position.x, position.y, position.z, body.eulerAngles.y, pitch));
            }

            if (m_LadderView == null)
            {
                m_LadderView = FindAnyObjectByType<LadderView>();
            }

            if (m_StefanView == null)
            {
                m_StefanView = FindAnyObjectByType<StefanView>();
            }

            frame.Ladder = PoseOf(m_LadderView != null ? m_LadderView.Visual : null);
            frame.Stefan = PoseOf(m_StefanView != null ? m_StefanView.Root : null);
        }

        static ReplayPose PoseOf(Transform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                return ReplayPose.Hidden;
            }

            var position = target.position;
            var rotation = target.rotation;
            return new ReplayPose(position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w);
        }

        // ---------------------------------------------------------------- Host

        void OnMomentMarked(ShowMoment moment)
        {
            if (m_NetworkManager != null && m_NetworkManager.IsServer)
            {
                m_Log.Add(moment);
            }
        }

        void OnShowFinished(ShowOutcome outcome)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsServer)
            {
                return;
            }

            HighlightReel.Pick(m_Log.Moments, m_Clips);
            m_Log.Clear();
            Debug.Log($"[Replay] The highlight reel has {m_Clips.Count} clip(s).");

            if (m_Clips.Count > 0)
            {
                Broadcast();
            }

            m_ReelPending = m_Clips.Count > 0;
        }

        void Broadcast()
        {
            var messaging = m_NetworkManager.CustomMessagingManager;
            if (messaging == null)
            {
                return;
            }

            foreach (var clientId in m_NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId)
                {
                    continue;
                }

                var writer = new FastBufferWriter(1 + m_Clips.Count * k_ClipBytes, Unity.Collections.Allocator.Temp);
                using (writer)
                {
                    writer.WriteValueSafe((byte)m_Clips.Count);
                    foreach (var clip in m_Clips)
                    {
                        writer.WriteValueSafe((byte)clip.Tag);
                        writer.WriteValueSafe(clip.Actor);
                        writer.WriteValueSafe(clip.Start);
                        writer.WriteValueSafe(clip.End);
                        writer.WriteValueSafe(clip.MomentTime);
                        writer.WriteValueSafe(clip.HasStunt);
                        writer.WriteValueSafe((byte)clip.Trick);
                        writer.WriteValueSafe(clip.HasFail);
                        writer.WriteValueSafe((byte)clip.Fail);
                        writer.WriteValueSafe(clip.Score);
                        writer.WriteValueSafe(clip.FocusX);
                        writer.WriteValueSafe(clip.FocusY);
                        writer.WriteValueSafe(clip.FocusZ);
                    }

                    messaging.SendNamedMessage(k_ReelMessage, clientId, writer, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        // ---------------------------------------------------------------- Clients

        void OnClientStarted()
        {
            m_Buffer.Clear();
            m_Playback.Stop();
            m_ReelPending = false;
            if (m_NetworkManager.IsServer)
            {
                m_Log.Clear();
                return;
            }

            if (!m_HandlerRegistered && m_NetworkManager.CustomMessagingManager != null)
            {
                m_NetworkManager.CustomMessagingManager.RegisterNamedMessageHandler(k_ReelMessage, ReceiveReel);
                m_HandlerRegistered = true;
            }
        }

        void ReceiveReel(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId || m_NetworkManager.IsServer)
            {
                return;
            }

            reader.ReadValueSafe(out byte count);
            m_Clips.Clear();
            for (var i = 0; i < count && i < ReplayTuning.MaxClips; i++)
            {
                reader.ReadValueSafe(out byte tag);
                reader.ReadValueSafe(out ulong actor);
                reader.ReadValueSafe(out double start);
                reader.ReadValueSafe(out double end);
                reader.ReadValueSafe(out double momentTime);
                reader.ReadValueSafe(out bool hasStunt);
                reader.ReadValueSafe(out byte trick);
                reader.ReadValueSafe(out bool hasFail);
                reader.ReadValueSafe(out byte fail);
                reader.ReadValueSafe(out float score);
                reader.ReadValueSafe(out float focusX);
                reader.ReadValueSafe(out float focusY);
                reader.ReadValueSafe(out float focusZ);
                m_Clips.Add(new HighlightClip((ClipTag)tag, actor, start, end, momentTime, hasStunt, (TrickType)trick, hasFail,
                    (FailType)fail, score, focusX, focusY, focusZ));
            }

            // The board's phase change and this message can arrive in either order, so Update starts the reel in Results.
            m_ReelPending = m_Clips.Count > 0;
        }

        // ---------------------------------------------------------------- Playing

        void TryStartReel()
        {
            if (!GameSettings.ShowReplay)
            {
                return;
            }

            // A player who joined in the middle of the act only plays the clips this machine recorded.
            m_Playable.Clear();
            foreach (var clip in m_Clips)
            {
                if (m_Buffer.Covers(clip.MomentTime))
                {
                    m_Playable.Add(clip);
                }
            }

            if (m_Playback.Begin(m_Playable))
            {
                Debug.Log($"[Replay] Playing {m_Playable.Count} highlight clip(s).");
            }
        }

        /// <summary>Ends the reel on this machine only (RP-7).</summary>
        public void Skip() => m_Playback.Stop();

        void OnStopped(bool wasHost)
        {
            UnregisterHandler();
            m_Buffer.Clear();
            m_Log.Clear();
            m_Playback.Stop();
            m_ReelPending = false;
            m_LastPhase = ShowPhase.Lobby;
        }

        void UnregisterHandler()
        {
            if (m_HandlerRegistered)
            {
                m_HandlerRegistered = false;
                m_NetworkManager?.CustomMessagingManager?.UnregisterNamedMessageHandler(k_ReelMessage);
            }
        }
    }
}
