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
    // Stefan's beats in the act, on the server. Split out of ShowDirector.cs with no change in behaviour.
    public sealed partial class ShowDirector
    {
        // ---------------------------------------------------------------- Beats (server)

        BeatDefinition ServerBeat => m_ServerBeats != null && m_BeatIndex.Value >= 0 && m_BeatIndex.Value < m_ServerBeats.Count
            ? m_ServerBeats[m_BeatIndex.Value]
            : null;

        void StartBeat(int index)
        {
            if (m_ServerBeats == null || index >= m_ServerBeats.Count)
            {
                BeginFinale();
                return;
            }

            var beat = m_ServerBeats[index];
            m_BeatIndex.Value = index;
            m_BeatStartedAt = Now;
            m_PhaseEndsAt.Value = Now + beat.DurationSeconds;
            m_BeatGoalReached = false;
            m_BeatEndsEarlyAt = -1;
            m_CymbalPlayed = false;
            m_HoldTickTimer = 0f;

            if (beat.CymbalAtSeconds > 0f)
            {
                ReactionRpc(CrowdReaction.DrumRoll);
            }
            else
            {
                PlayCymbal();
            }

            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    break;
                case BeatType.HoldLadder:
                    EnsureLadderStanding();
                    m_StefanClimb = 0f;
                    m_StefanQuickClimb = false;
                    m_StefanRidesLadder = true;
                    m_StefanPose.Value = StefanPose.Climb;
                    break;
                case BeatType.GrabBeard:
                    EnsureLadderStanding();
                    PutStefanOnTop(StefanPose.BeardDown);
                    break;
                case BeatType.FreeAct:
                case BeatType.StageAct:
                case BeatType.SmokeRing:
                case BeatType.Jump:
                    if (beat.Type == BeatType.StageAct)
                    {
                        AnnounceRpc("Stage act! Stefan hands the stage over to you.");
                    }

                    if (m_ActHasLadder.Value)
                    {
                        EnsureLadderStanding();
                        PutStefanOnTop(StefanPose.OnTop);
                    }
                    else
                    {
                        StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    }

                    break;
                case BeatType.Bow:
                    StefanAt(ShowArena.StefanRingSpot, StefanPose.Idle);
                    break;
                case BeatType.BeardLift:
                    StefanAt(ShowArena.RingCenter, StefanPose.BeardDown);
                    break;
            }
        }

        void EndBeat()
        {
            StartBeat(m_BeatIndex.Value + 1);
        }

        void UpdateAct(float deltaTime)
        {
            var beat = ServerBeat;
            if (beat == null)
            {
                BeginFinale();
                return;
            }

            var sinceStart = Now - m_BeatStartedAt;
            if (!m_CymbalPlayed && beat.CymbalAtSeconds > 0f && sinceStart >= beat.CymbalAtSeconds)
            {
                PlayCymbal();
                if (beat.Type == BeatType.Bow)
                {
                    m_StefanPose.Value = StefanPose.Bow;
                }
            }

            m_Model.Tick(deltaTime, IsAnyoneInDanger());

            if (m_ReerectAt > 0 && Now >= m_ReerectAt)
            {
                m_ReerectAt = -1;
                StandLadder(ShowArena.LadderSpot, m_LadderYaw.Value);
                AnnounceRpc("Stefan grumpily raises the ladder again.");
                if (beat.Type == BeatType.PlaceLadder)
                {
                    // Stefan put it on the spot himself: that is not "ladder placed" for the performers.
                    EndBeat();
                    return;
                }

                if (beat.Type == BeatType.HoldLadder)
                {
                    PutStefanOnTop(StefanPose.OnTop);
                    EndBeat();
                    return;
                }

                if (beat.Type != BeatType.PlaceLadder && beat.Type != BeatType.Bow)
                {
                    PutStefanOnTop(beat.Type == BeatType.GrabBeard ? StefanPose.BeardDown : StefanPose.OnTop);
                }
            }

            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    if (m_LadderMode.Value == LadderMode.Standing &&
                        LadderGeometry.HorizontalDistance(m_LadderPosition.Value, ShowArena.LadderSpot) <= ShowArena.LadderSpotRadius)
                    {
                        ApplyTrick(TrickType.LadderPlaced, 1f);
                        ReactionRpc(CrowdReaction.Applause);
                        EndBeat();
                        return;
                    }

                    break;

                case BeatType.HoldLadder:
                    UpdateHoldLadder(deltaTime);
                    if (ServerBeat != beat)
                    {
                        return;
                    }

                    break;
            }

            if (m_BeatEndsEarlyAt > 0 && Now >= m_BeatEndsEarlyAt)
            {
                EndBeat();
                return;
            }

            if (Now >= m_PhaseEndsAt.Value)
            {
                OnBeatTimeout(beat);
            }
        }

        void OnBeatTimeout(BeatDefinition beat)
        {
            switch (beat.Type)
            {
                case BeatType.PlaceLadder:
                    ApplyFail(FailType.LadderNotPlaced, "The ladder never went up. Stefan sets it up himself and sighs at the crowd.");
                    StandLadder(ShowArena.LadderSpot, 0f);
                    m_StefanPose.Value = StefanPose.Grumpy;
                    break;

                case BeatType.GrabBeard:
                case BeatType.BeardLift:
                    if (!m_BeatGoalReached)
                    {
                        var nearest = NearestPerformer(m_StefanPosition.Value);
                        ApplyFail(FailType.MissedBeard, nearest != null
                            ? $"{nearest.DisplayName} missed the beard and gets dragged across the floor!"
                            : "Nobody grabbed the beard!", nearest);
                        if (nearest != null)
                        {
                            var away = nearest.transform.position - m_StefanPosition.Value;
                            away.y = 0f;
                            nearest.LaunchRpc(away.normalized * 6f + Vector3.up * 2f);
                            // Stefan still hauls them up so the jump beat later can run. Only onto a standing
                            // ladder: the top of a fallen one is in mid-air.
                            if (beat.Type == BeatType.GrabBeard && m_LadderMode.Value == LadderMode.Standing)
                            {
                                nearest.TeleportRpc(LadderTop + Vector3.up * 0.1f, m_LadderYaw.Value + 180f);
                            }
                        }
                    }

                    break;
            }

            EndBeat();
        }

        void UpdateHoldLadder(float deltaTime)
        {
            if (m_LadderMode.Value != LadderMode.Standing || m_StefanPose.Value != StefanPose.Climb)
            {
                return;
            }

            m_StefanClimb = Mathf.Min(1f, m_StefanClimb + deltaTime / k_StefanClimbSeconds);
            m_StefanPosition.Value = StefanClimbPosition(m_StefanClimb);
            m_StefanYaw.Value = m_LadderYaw.Value;

            m_HoldTickTimer += deltaTime;
            if (m_HoldTickTimer >= 1f)
            {
                m_HoldTickTimer -= 1f;
                if (CountHolders() > 0 && Mathf.Abs(m_LadderSway.Value) < 8f)
                {
                    ApplyTrick(TrickType.HoldSteady, 1f);
                }
            }

            if (m_StefanClimb >= 1f)
            {
                PutStefanOnTop(StefanPose.OnTop);
                ReactionRpc(CrowdReaction.Applause);
                EndBeat();
            }
        }

        void PlayCymbal()
        {
            m_CymbalPlayed = true;
            m_LastCymbalAt.Value = Now;
            ReactionRpc(CrowdReaction.Cymbal);
        }
    }
}
