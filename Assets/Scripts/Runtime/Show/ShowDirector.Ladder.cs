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

            var stefanHolds = m_ActHasLadder.Value && m_Phase.Value == ShowPhase.Act && m_StefanPose.Value == StefanPose.HoldLadder;
            var load = CountPlayersOnTop() + CountClimbers();
            var sway = m_LadderSway.Value;

            if (load == 0)
            {
                m_SwayVelocity = 0f;
                m_LadderSway.Value = Mathf.MoveTowards(sway, 0f, 20f * deltaTime);
                return;
            }

            var holders = CountHolders();

            m_SwayNoiseTimer -= deltaTime;
            if (m_SwayNoiseTimer <= 0f)
            {
                m_SwayNoiseTimer = 0.5f;
                m_SwayNoise = Random.Range(-1f, 1f);
            }

            // PT-10: Stefan's grip keeps it mostly upright; it still wobbles (gasps) and can go over with two up top or a
            // bad blend. Numbers picked with a quick simulation: about 1 % falls per 20 s with one performer on top.
            const float instability = 0.5f;
            var noise = (10f + 4f * load) * LadderBlendSwayFactor();
            var holderPush = stefanHolds ? Mathf.Clamp(sway / 10f, -1f, 1f) * k_StefanGrip : 0f;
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
                LadderFell(stefanHolds);
            }
        }

        void LadderFell(bool stefanHeldIt)
        {
            m_LadderMode.Value = LadderMode.Fallen;
            m_SwayVelocity = 0f;
            ReactionRpc(CrowdReaction.Gasp);

            if (m_Phase.Value != ShowPhase.Act)
            {
                return;
            }

            if (stefanHeldIt)
            {
                m_StefanPose.Value = StefanPose.ArmsUp;
                ApplyFail(FailType.LadderFell, "The ladder slips out of Stefan's hands! She throws her arms up, as if it was planned.", LadderFallVictim());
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

        /// <summary>Performers on the rungs on their way up (they load the ladder like someone on top).</summary>
        int CountClimbers()
        {
            var count = 0;
            foreach (var participant in ShowParticipant.All)
            {
                var feet = participant.transform.position;
                if (participant.Role == PerformerRole.Performer && feet.y > 0.4f && !IsOnTop(participant) &&
                    LadderGeometry.IsInClimbZone(feet, m_LadderPosition.Value, m_LadderYaw.Value, m_LadderSway.Value))
                {
                    count++;
                }
            }

            return count;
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
            position.y = 0f;
            m_StefanPosition.Value = position;
            m_StefanPose.Value = pose;
            FaceStefan(ShowArena.AudienceCenter - position);
        }

        /// <summary>
        /// PT-10: Stefan stands at the side of the ladder's foot and holds it, out of the way of the climbing face (−Z)
        /// and of a jump off the platform (+Z).
        /// </summary>
        void StefanHoldsLadder()
        {
            var rotation = Quaternion.Euler(0f, m_LadderYaw.Value, 0f);
            m_StefanPosition.Value = m_LadderPosition.Value + rotation * new Vector3(0.75f, 0f, -0.1f);
            m_StefanYaw.Value = m_LadderYaw.Value - 90f;
            m_StefanPose.Value = StefanPose.HoldLadder;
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
