using System;
using System.Collections.Generic;
using CircusGame.Stage;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    // Cigarette tricks (#43, K2, CT-1 to CT-6), on the server: bonus tricks on top of a plain smoke ring. The rules are
    // in CigaretteTrickTracker (engine-free); this part of the director feeds them the ring and pays the tricks. It
    // lives in its own file so ShowDirector.cs only has one-line hooks.
    public sealed partial class ShowDirector
    {
        readonly Dictionary<ulong, CigaretteTrickTracker> m_CigaretteTrackers = new Dictionary<ulong, CigaretteTrickTracker>();
        readonly List<SmokeHoop> m_StageHoops = new List<SmokeHoop>();
        readonly List<TrickType> m_CigaretteResults = new List<TrickType>();

        /// <summary>Raised on every machine when Stefan hops through a smoke ring (she jumps up in <see cref="StefanView"/>).</summary>
        public static event Action StefanHopped;

        /// <summary>Server: judges a smoke ring blown in the act and pays the cigarette tricks it earned.</summary>
        void ApplyCigaretteTricks(ShowParticipant sender, Vector3 origin, Vector3 direction)
        {
            if (!m_CigaretteTrackers.TryGetValue(sender.OwnerClientId, out var tracker))
            {
                tracker = new CigaretteTrickTracker();
                m_CigaretteTrackers[sender.OwnerClientId] = tracker;
            }

            m_StageHoops.Clear();
            var stage = StageBuildNetwork.Current;
            if (stage != null)
            {
                foreach (var part in stage.Layout.Parts)
                {
                    if (part.Kind != StagePartKind.Ring)
                    {
                        continue;
                    }

                    var center = StagePlayZones.RingCenter(part);
                    var normal = part.WorldRotation * Vector3.forward;
                    m_StageHoops.Add(new SmokeHoop(center.x, center.y, center.z, normal.x, normal.y, normal.z,
                        StagePlayZones.RingRadius(part)));
                }
            }

            var pose = m_StefanPose.Value;
            var stefan = m_StefanPosition.Value;
            var shot = new SmokeRingShot(Now, origin.x, origin.y, origin.z, direction.x, direction.y, direction.z,
                sender.transform.position.y);

            m_CigaretteResults.Clear();
            tracker.Evaluate(shot, m_StageHoops, pose == StefanPose.Idle || pose == StefanPose.Walk, stefan.x, stefan.y,
                stefan.z, m_CigaretteResults);

            foreach (var trick in m_CigaretteResults)
            {
                ApplyTrick(trick, TimingFor(trick), actor: sender);
                AnnounceRpc($"{sender.DisplayName}: {ShowTexts.Trick(trick).ToLowerInvariant()}!");
                if (trick == TrickType.StefanHop)
                {
                    StefanHopRpc();
                }
            }

            if (m_CigaretteResults.Count > 0)
            {
                ReactionRpc(CrowdReaction.Cheer);
            }
        }

        /// <summary>Server, every frame in the act: pays a smoke dive when a performer flies through their own ring (PT-10).</summary>
        void UpdateSmokeDives()
        {
            if (m_Phase.Value != ShowPhase.Act || m_CigaretteTrackers.Count == 0)
            {
                return;
            }

            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role != PerformerRole.Performer || IsOnTop(participant) ||
                    !m_CigaretteTrackers.TryGetValue(participant.OwnerClientId, out var tracker))
                {
                    continue;
                }

                var feet = participant.transform.position;
                if (!tracker.TryDive(Now, feet.x, feet.y, feet.z))
                {
                    continue;
                }

                ApplyTrick(TrickType.SmokeDive, TimingFor(TrickType.SmokeDive), actor: participant);
                AnnounceRpc($"{participant.DisplayName} dives through the smoke ring!");
                ReactionRpc(CrowdReaction.Cheer);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void StefanHopRpc()
        {
            StefanHopped?.Invoke();
        }
    }
}
