using System;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Makes built parts playable for the local player (SB-7, SB-8): trampolines bounce, ladders and ropes can be
    /// climbed, swings can be grabbed and leapt from, and rings can be jumped through. Movement is owner
    /// authoritative, so this runs on each player's own machine and only reports tricks through
    /// <see cref="LocalTrick"/>; the show checks them on the server. Added next to <see cref="StageBuildNetwork"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StagePlayground : MonoBehaviour
    {
        const float k_MinBounceFallForTrick = 1f;
        const float k_SwingLeapForward = 7f;
        const float k_SwingLeapUp = 6.5f;
        const float k_MinClimbForTrick = 1.2f;
        const float k_RingCooldown = 0.8f;
        const float k_ToastSeconds = 1.6f;
        const float k_ReferenceHeight = 720f;

        static readonly TrampolineBounce s_Bounce = new TrampolineBounce();

        StageBuildNetwork m_Network;
        FirstPersonPlayer m_Player;
        Func<Vector3, bool> m_ClimbQuery;

        int m_Chain;
        bool m_PendingBounce;
        bool m_PendingBounceIsTrick;
        int m_BouncePartId;
        bool m_PendingLeap;
        int m_LeapPartId;
        bool m_JumpWasHeld;

        int m_ClimbPartId;
        float m_ClimbStartY;
        bool m_ClimbReported;

        Vector3 m_LastFeet;
        bool m_HasLastFeet;
        float m_RingCooldownUntil;

        string m_Toast = string.Empty;
        float m_ToastUntil;

        /// <summary>The playground in the running scene, or null.</summary>
        public static StagePlayground Current { get; private set; }

        /// <summary>Raised on the local machine when the local player does a trick on a built part (trick, part id).</summary>
        public static event Action<TrickType, int> LocalTrick;

        /// <summary>Trampoline tuning, shared so tests and tuning see the same numbers.</summary>
        public static TrampolineBounce Bounce => s_Bounce;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            LocalTrick = null;
        }

        public void Initialize(StageBuildNetwork network)
        {
            m_Network = network;
            m_ClimbQuery = IsInClimbZone;
            FirstPersonPlayer.ExtraClimbZoneQuery = m_ClimbQuery;
        }

        void Awake() => Current = this;

        void OnDestroy()
        {
            Bind(null);
            if (FirstPersonPlayer.ExtraClimbZoneQuery == m_ClimbQuery)
            {
                FirstPersonPlayer.ExtraClimbZoneQuery = null;
            }

            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>
        /// True when a feet position is on a built trampoline. The show uses it to skip judging landings that are
        /// really bounces. Works on every machine.
        /// </summary>
        public static bool IsOnTrampoline(Vector3 feet) => FindTrampoline(feet, out _);

        static bool FindTrampoline(Vector3 feet, out StagePart found)
        {
            found = default;
            var network = StageBuildNetwork.Current;
            if (network == null)
            {
                return false;
            }

            foreach (var part in network.Layout.Parts)
            {
                if (StagePlayZones.IsOnTrampoline(part, feet))
                {
                    found = part;
                    return true;
                }
            }

            return false;
        }

        bool IsInClimbZone(Vector3 feet) => FindClimbPart(feet, out _);

        bool FindClimbPart(Vector3 feet, out StagePart found)
        {
            found = default;
            if (m_Network == null || !m_Network.IsRunning)
            {
                return false;
            }

            foreach (var part in m_Network.Layout.Parts)
            {
                if (StagePlayZones.IsInClimbZone(part, feet))
                {
                    found = part;
                    return true;
                }
            }

            return false;
        }

        void Bind(FirstPersonPlayer player)
        {
            if (m_Player == player)
            {
                return;
            }

            if (m_Player != null)
            {
                m_Player.Landed -= OnLanded;
            }

            m_Player = player;
            m_Chain = 0;
            m_PendingBounce = false;
            m_PendingLeap = false;
            m_ClimbPartId = 0;
            m_HasLastFeet = false;
            if (m_Player != null)
            {
                m_Player.Landed += OnLanded;
            }
        }

        void OnLanded(float fallHeight)
        {
            if (FindTrampoline(m_Player.transform.position, out var trampoline))
            {
                // Launch next frame: FirstPersonPlayer finishes its own landing bookkeeping after this event.
                m_Chain = TrampolineBounce.NextChain(m_Chain, true);
                m_PendingBounce = true;
                m_PendingBounceIsTrick = fallHeight >= k_MinBounceFallForTrick;
                m_BouncePartId = trampoline.Id;
            }
            else
            {
                m_Chain = TrampolineBounce.NextChain(m_Chain, false);
            }
        }

        void Update()
        {
            Bind(m_Network != null && m_Network.IsRunning ? FirstPersonPlayer.Local : null);
            if (m_Player == null)
            {
                return;
            }

            var feet = m_Player.transform.position;

            // A jump while hanging on a swing becomes a big leap forward instead of the small hop off a ladder.
            // Read as a press of the held button, because FirstPersonPlayer only reports jumps that leave the ground.
            var jumpHeld = m_Player.JumpHeld;
            if (jumpHeld && !m_JumpWasHeld && m_Player.IsClimbing && FindClimbPart(feet, out var swing) &&
                swing.Kind == StagePartKind.Swing)
            {
                m_PendingLeap = true;
                m_LeapPartId = swing.Id;
            }

            m_JumpWasHeld = jumpHeld;

            if (m_PendingBounce)
            {
                m_PendingBounce = false;
                Launch(Vector3.up * s_Bounce.SpeedFor(m_Chain - 1, m_Player.JumpHeld));
                if (m_PendingBounceIsTrick)
                {
                    Report(TrickType.TrampolineBounce, m_BouncePartId);
                }
            }

            if (m_PendingLeap)
            {
                m_PendingLeap = false;
                var forward = m_Player.transform.forward;
                forward.y = 0f;
                Launch(forward.normalized * k_SwingLeapForward + Vector3.up * k_SwingLeapUp);
                Report(TrickType.SwingLeap, m_LeapPartId);
            }

            UpdateClimb(feet);
            UpdateRings(feet);
        }

        void Launch(Vector3 velocity) => m_Player.Launch(velocity);

        void UpdateClimb(Vector3 feet)
        {
            if (!m_Player.IsClimbing || !FindClimbPart(feet, out var part) || part.Kind == StagePartKind.Swing)
            {
                if (m_Player.IsGrounded)
                {
                    m_ClimbPartId = 0;
                }

                return;
            }

            if (part.Id != m_ClimbPartId)
            {
                m_ClimbPartId = part.Id;
                m_ClimbStartY = feet.y;
                m_ClimbReported = false;
            }

            if (!m_ClimbReported && feet.y - m_ClimbStartY >= k_MinClimbForTrick && StagePlayZones.IsAtClimbTop(part, feet))
            {
                m_ClimbReported = true;
                Report(TrickType.RopeClimb, part.Id);
            }
        }

        void UpdateRings(Vector3 feet)
        {
            if (m_HasLastFeet && !m_Player.IsGrounded && Time.time >= m_RingCooldownUntil)
            {
                foreach (var part in m_Network.Layout.Parts)
                {
                    if (StagePlayZones.CrossedRing(part, m_LastFeet, feet))
                    {
                        m_RingCooldownUntil = Time.time + k_RingCooldown;
                        Report(TrickType.RingDive, part.Id);
                        break;
                    }
                }
            }

            m_LastFeet = feet;
            m_HasLastFeet = true;
        }

        void Report(TrickType trick, int partId)
        {
            m_Toast = ShowTexts.Trick(trick) + "!";
            m_ToastUntil = Time.time + k_ToastSeconds;
            LocalTrick?.Invoke(trick, partId);
        }

        void OnGUI()
        {
            if (m_Player == null || Time.time >= m_ToastUntil || m_Toast.Length == 0)
            {
                return;
            }

            CircusGame.UI.UiTheme.Apply();
            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;
            CircusGame.UI.UiTheme.Shadowed(new Rect(0f, height * 0.3f, width, 34f), m_Toast, CircusGame.UI.UiTheme.Title);
        }
    }
}
