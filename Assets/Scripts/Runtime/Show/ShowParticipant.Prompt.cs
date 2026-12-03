using System;
using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Night;
using CircusGame.Player;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    // The interact prompt the owner sees and what the key does. Split out of ShowParticipant.cs with no change in behaviour.
    public sealed partial class ShowParticipant
    {
        /// <summary>The host's start prompt; <see cref="ShowHud"/> draws it as a poster (POL-35).</summary>
        public const string StartPrompt = "E: Start the show";

        void UpdatePrompt(ShowDirector director, bool isHost)
        {
            Prompt = null;
            m_PromptAction = null;
            m_PromptPlacesLadder = false;
            m_PromptHolds = false;

            var position = m_Player.transform.position;
            var phase = director.Phase;
            var isPerformer = Role == PerformerRole.Performer;

            if (phase == ShowPhase.Lobby)
            {
                if (Near(position, ShowArena.StartButton, k_Reach))
                {
                    if (!string.IsNullOrEmpty(ShowDirector.StartLock))
                    {
                        Prompt = ShowDirector.StartLock;
                    }
                    else if (isHost)
                    {
                        Set(StartPrompt, ShowInteraction.StartShow);
                    }
                    else
                    {
                        Prompt = "Only the host can start the show";
                    }
                }
                else if (Near(position, ShowArena.PerformerSign, k_SignReach))
                {
                    Set(isPerformer ? "E: Stop being a performer" : "E: Become a performer (max 2)", ShowInteraction.ChoosePerformer);
                }
                else if (Near(position, ShowArena.JudgeSign, k_SignReach))
                {
                    Set(Role == PerformerRole.Judge ? "E: Stop being a judge" : "E: Become a judge", ShowInteraction.ChooseJudge);
                }
                else
                {
                    // Playtest feedback: the props said "(E)" but nothing happened before the show, with no hint why.
                    Prompt = LobbyHint(position);
                }

                return;
            }

            if (phase == ShowPhase.Results)
            {
                Prompt = isHost ? "E: Back to the tent" : "Waiting for the host ...";
                if (isHost)
                {
                    m_PromptAction = ShowInteraction.BackToLobby;
                }

                return;
            }

            if (!isPerformer)
            {
                if (Role == PerformerRole.Judge && Near(position, ShowArena.JudgeTable, 3f))
                {
                    Prompt = k_JudgeControls;
                }

                return;
            }

            var carrying = director.LadderMode == LadderMode.Carried && director.LadderCarrier == OwnerClientId;
            var beat = director.CurrentBeat;
            var beardBeat = beat != null && beat.Type == BeatType.BeardLift;

            if (beardBeat && director.StefanPose == StefanPose.BeardDown &&
                LadderGeometry.HorizontalDistance(position, director.StefanPosition) <= 2.6f &&
                position.y < TrickDetector.LadderHeight)
            {
                Set("E: Grab the beard!", ShowInteraction.GrabBeard);
                return;
            }

            if (Near(position, ShowArena.CigaretteRack, k_Reach))
            {
                if (!HasCigarettes)
                {
                    Set("E: Take Stefan's standard pack (pure tobacco, quality 50)", ShowInteraction.TakeCigarettes);
                }
                else if (PackFromShelf && !HasSmoked)
                {
                    Set("E: Swap to Stefan's standard pack (your pack goes back on the show shelf)", ShowInteraction.TakeCigarettes);
                }
                else
                {
                    Prompt = k_SmokeHelp;
                }

                return;
            }

            if (carrying)
            {
                // Only in the ring (#456): in the prep room it would drop the ladder at the rack. The one prompt also replaces the pickup toast.
                if (ShowArena.IsInRing(position))
                {
                    Prompt = "E: Set the ladder up here";
                    m_PromptPlacesLadder = true;
                }
                else
                {
                    Prompt = "Carry the ladder through the door to the ring";
                }

                return;
            }

            if (director.LadderMode == LadderMode.InRack && Near(position, ShowArena.LadderRack, k_Reach + 0.4f))
            {
                Set("E: Take the ladder", ShowInteraction.TakeLadder);
                return;
            }

            var nearLadder = LadderGeometry.HorizontalDistance(position, director.LadderPosition) <= k_Reach &&
                             position.y < 1.5f;
            if (!nearLadder)
            {
                return;
            }

            if (director.LadderMode == LadderMode.Fallen)
            {
                Set("E: Pick up the ladder", ShowInteraction.PickUpLadder);
            }
            else if (director.LadderMode == LadderMode.Standing)
            {
                if (director.StefanPose == StefanPose.HoldLadder)
                {
                    Prompt = "Stefan holds the ladder. Walk into it with W to climb";
                }
                else if (IsAnyoneOnTop(director))
                {
                    Prompt = "Hold E: hold the ladder, counter the sway with the mouse";
                    m_PromptHolds = true;
                }
                else if (beat == null || beat.Type == BeatType.PlaceLadder)
                {
                    Set("E: Pick the ladder up again", ShowInteraction.PickUpLadder);
                }
            }
        }

        // Reaches the board behind the pad too, so the prompt shows when you walk up to the sign from any side (#456).
        const float k_SignReach = 2.6f;

        const string k_SmokeHelp = "You have cigarettes. Hold left click to drag, release to blow a smoke ring";

        const string k_JudgeControls = "Judge: scroll picks score · left click: show card · C: clap · B: boo · hold R: drink · right click: throw";

        string LobbyHint(Vector3 position)
        {
            if (Near(position, ShowArena.CigaretteRack, k_Reach) || Near(position, ShowArena.LadderRack, k_Reach + 0.4f))
            {
                return Role == PerformerRole.Performer
                    ? "Ladder and cigarettes are in the prep room once the host starts the show"
                    : "Become a performer at the sign, then wait for the host to start the show";
            }

            if (Near(position, ShowArena.JudgeTable, 3f))
            {
                return Role == PerformerRole.Judge
                    ? "The judge's table works while the show is on. " + k_JudgeControls
                    : "Become a judge at the sign to use the judge's table during the show";
            }

            return null;
        }

        void Set(string prompt, ShowInteraction action)
        {
            Prompt = prompt;
            m_PromptAction = action;
        }

        static bool Near(Vector3 a, Vector3 b, float reach) => LadderGeometry.HorizontalDistance(a, b) <= reach && Mathf.Abs(a.y - b.y) < 2f;

        static bool IsAnyoneOnTop(ShowDirector director)
        {
            foreach (var participant in s_All)
            {
                if (LadderGeometry.IsOnTop(participant.transform.position, director.LadderPosition, director.LadderYaw, director.LadderSway))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
