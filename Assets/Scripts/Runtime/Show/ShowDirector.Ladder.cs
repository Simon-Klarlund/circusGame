using System;
using System.Collections.Generic;
using System.Text;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Stage;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CircusGame.Show
{
    // The ladder and Stefan on it, on the server. Split out of ShowDirector.cs with no change in behaviour.
    public sealed partial class ShowDirector
    {
        // ---------------------------------------------------------------- Ladder (server)

        void UpdateLadder(float deltaTime)
        {
            if (m_LadderMode.Value == LadderMode.Carried)
            {
                var carrier = ShowParticipant.ForClient(m_LadderCarrier.Value);
                var present = carrier != null && carrier.Role == PerformerRole.Performer;
                if (present)
                {
                    m_LastCarrierPosition = carrier.transform.position;
                }

                if (ShowRules.AfterCarrierLeft(LadderMode.Carried, present) == LadderMode.Fallen)
                {
                    // The carrier left the game (or is no longer a performer): drop it where they last were.
                    var dropAt = m_LastCarrierPosition;
                    dropAt.y = 0f;
                    m_LadderPosition.Value = dropAt;
                    m_LadderCarrier.Value = ulong.MaxValue;
                    m_LadderSway.Value = 0f;
                    m_LadderMode.Value = LadderMode.Fallen;
                }
            }

            if (m_LadderMode.Value != LadderMode.Standing)
            {
                return;
            }

            var stefanOnLadder = m_ActHasLadder.Value && m_Phase.Value == ShowPhase.Act &&
                                 (m_StefanPose.Value == StefanPose.Climb || m_StefanPose.Value == StefanPose.OnTop ||
                                  m_StefanPose.Value == StefanPose.BeardDown);
            var playersOnTop = CountPlayersOnTop();
            var sway = m_LadderSway.Value;

            if (!stefanOnLadder && playersOnTop == 0)
            {
                m_SwayVelocity = 0f;
                m_LadderSway.Value = Mathf.MoveTowards(sway, 0f, 20f * deltaTime);
                return;
            }

            var climbing = m_StefanPose.Value == StefanPose.Climb;
            var holders = CountHolders();

            m_SwayNoiseTimer -= deltaTime;
            if (m_SwayNoiseTimer <= 0f)
            {
                m_SwayNoiseTimer = 0.5f;
                m_SwayNoise = Random.Range(-1f, 1f);
            }

            var instability = climbing ? 1.3f : 0.5f;
            var noise = (holders > 0 ? 12f : climbing ? 30f : 8f + 4f * playersOnTop) * LadderBlendSwayFactor();
            var holderPush = 0f;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsHolding(participant))
                {
                    holderPush += participant.SteadyInput;
                }
            }

            var acceleration = instability * sway + noise * m_SwayNoise - holderPush * 80f - 1.2f * m_SwayVelocity;
            m_SwayVelocity += acceleration * deltaTime;
            sway += m_SwayVelocity * deltaTime;
            m_LadderSway.Value = sway;

            if (Mathf.Abs(sway) > 10f && Now - m_LastGaspAt > 2.5)
            {
                m_LastGaspAt = Now;
                ReactionRpc(CrowdReaction.Gasp);
            }

            if (Mathf.Abs(sway) > LadderGeometry.FallAngle)
            {
                LadderFell(stefanOnLadder);
            }
        }

        void LadderFell(bool stefanWasOnIt)
        {
            m_LadderMode.Value = LadderMode.Fallen;
            m_SwayVelocity = 0f;
            ReactionRpc(CrowdReaction.Gasp);

            if (m_Phase.Value != ShowPhase.Act)
            {
                return;
            }

            if (stefanWasOnIt)
            {
                var side = Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(Mathf.Sign(m_LadderSway.Value) * -1.5f, 0f, -1f);
                StefanAt(m_LadderPosition.Value + side, StefanPose.ArmsUp);
                ApplyFail(FailType.LadderFell, "The ladder fell! Stefan lands with arms raised, as if it was planned.", LadderFallVictim());
            }
            else
            {
                ApplyFail(FailType.LadderFell, "The ladder fell!", LadderFallVictim());
            }

            m_ReerectAt = Now + 2.5;
        }

        void EnsureLadderStanding()
        {
            if (m_LadderMode.Value != LadderMode.Standing)
            {
                StandLadder(ShowArena.LadderSpot, m_LadderYaw.Value);
            }
        }

        void StandLadder(Vector3 position, float yaw)
        {
            position.y = 0f;
            m_LadderPosition.Value = position;
            m_LadderYaw.Value = yaw;
            m_LadderSway.Value = 0f;
            m_SwayVelocity = 0f;
            m_LadderCarrier.Value = ulong.MaxValue;
            m_LadderMode.Value = LadderMode.Standing;
        }

        int CountPlayersOnTop()
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsOnTop(participant))
                {
                    count++;
                }
            }

            return count;
        }

        bool IsOnTop(ShowParticipant participant)
        {
            return m_LadderMode.Value == LadderMode.Standing &&
                   LadderGeometry.IsOnTop(participant.transform.position, m_LadderPosition.Value, m_LadderYaw.Value, m_LadderSway.Value);
        }

        int CountHolders()
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                if (IsHolding(participant))
                {
                    count++;
                }
            }

            return count;
        }

        bool IsHolding(ShowParticipant participant)
        {
            return participant.Role == PerformerRole.Performer && participant.IsHoldingLadder &&
                   m_LadderMode.Value == LadderMode.Standing &&
                   LadderGeometry.HorizontalDistance(participant.transform.position, m_LadderPosition.Value) <= k_HoldReach + 0.5f;
        }

        bool IsAnyoneInDanger()
        {
            return (Mathf.Abs(m_LadderSway.Value) > 4f && CountPlayersOnTop() > 0) || IsAnyoneHighOnSwayingStage();
        }

        /// <summary>Someone stands high on a built structure that sways or leans (SB-9).</summary>
        static bool IsAnyoneHighOnSwayingStage()
        {
            var stage = StageBuildNetwork.Current;
            if (stage == null || !stage.IsServer)
            {
                return false;
            }

            foreach (var structure in stage.Structures)
            {
                if (structure.Riders > 0 && structure.HeightMeters >= s_Tuning.StageDangerHeightMeters &&
                    (structure.Sway > 0.3f || structure.Lean > 0.6f))
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------------------------------------------------------- Stefan (server)

        void StefanAt(Vector3 position, StefanPose pose)
        {
            m_StefanRidesLadder = false;
            m_StefanQuickClimb = false;
            position.y = 0f;
            m_StefanPosition.Value = position;
            m_StefanPose.Value = pose;
            FaceStefan(ShowArena.AudienceCenter - position);
        }

        void PutStefanOnTop(StefanPose pose)
        {
            var alreadyOnTop = m_StefanRidesLadder && !m_StefanQuickClimb &&
                               (m_StefanPose.Value == StefanPose.OnTop || m_StefanPose.Value == StefanPose.BeardDown);
            m_StefanRidesLadder = true;

            if (alreadyOnTop || m_LadderMode.Value != LadderMode.Standing)
            {
                m_StefanQuickClimb = false;
                m_StefanPosition.Value = StefanTopPosition();
                m_StefanYaw.Value = m_LadderYaw.Value + 180f;
                m_StefanPose.Value = pose;
                return;
            }

            // Playtest 2: Stefan used to pop straight back onto the top of the ladder. He now climbs up quickly
            // from the foot instead (see UpdateStefanOnLadder).
            m_StefanQuickClimb = true;
            m_StefanPoseAfterClimb = pose;
            m_StefanClimb = 0f;
            m_StefanPose.Value = StefanPose.Climb;
        }

        /// <summary>
        /// Keeps Stefan on the ladder while it sways (playtest 2: he floated in the air next to a swaying ladder) and
        /// runs his quick climbs back up. The slow climb in the hold-the-ladder beat is driven by UpdateHoldLadder.
        /// </summary>
        void UpdateStefanOnLadder(float deltaTime)
        {
            if (!m_StefanRidesLadder || m_LadderMode.Value != LadderMode.Standing)
            {
                return;
            }

            var pose = m_StefanPose.Value;
            if (pose == StefanPose.Climb && m_StefanQuickClimb)
            {
                m_StefanClimb = Mathf.Min(1f, m_StefanClimb + deltaTime / k_StefanQuickClimbSeconds);
                m_StefanPosition.Value = StefanClimbPosition(m_StefanClimb);
                m_StefanYaw.Value = m_LadderYaw.Value;
                if (m_StefanClimb >= 1f)
                {
                    m_StefanQuickClimb = false;
                    m_StefanYaw.Value = m_LadderYaw.Value + 180f;
                    m_StefanPose.Value = m_StefanPoseAfterClimb;
                }
            }
            else if (pose == StefanPose.OnTop || pose == StefanPose.BeardDown)
            {
                // Only send a new position when it really moved, to keep network traffic down.
                var top = StefanTopPosition();
                if ((top - m_StefanPosition.Value).sqrMagnitude > 0.0004f)
                {
                    m_StefanPosition.Value = top;
                }
            }
        }

        Vector3 StefanTopPosition()
        {
            return LadderTop + Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(0.55f, 0f, -0.3f);
        }

        Vector3 StefanClimbPosition(float progress)
        {
            var basePosition = m_LadderPosition.Value + Quaternion.Euler(0f, m_LadderYaw.Value, 0f) * new Vector3(0f, 0f, -0.4f);
            return Vector3.Lerp(basePosition, StefanTopPosition(), progress);
        }

        void FaceStefan(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                m_StefanYaw.Value = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            }
        }
    }
}
