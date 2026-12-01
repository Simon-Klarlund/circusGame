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
                    if (!string.IsNullOrEmpty(ShowDirector.StartLockedReason))
                    {
                        Prompt = ShowDirector.StartLockedReason;
                    }
                    else if (isHost)
                    {
                        Set("E: Start showet", ShowInteraction.StartShow);
                    }
                    else
                    {
                        Prompt = "Kun værten kan starte showet";
                    }
                }
                else if (Near(position, ShowArena.PerformerSign, 1.6f))
                {
                    Set(isPerformer ? "E: Stop med at være optræder" : "E: Bliv optræder (højst 2)", ShowInteraction.ChoosePerformer);
                }
                else if (Near(position, ShowArena.JudgeSign, 1.6f))
                {
                    Set(Role == PerformerRole.Judge ? "E: Stop med at være dommer" : "E: Bliv dommer", ShowInteraction.ChooseJudge);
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
                Prompt = isHost ? "E: Tilbage til teltet" : "Venter på værten ...";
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
            var beardBeat = beat != null && (beat.Type == BeatType.GrabBeard || beat.Type == BeatType.BeardLift);

            if (beardBeat && director.StefanPose == StefanPose.BeardDown &&
                LadderGeometry.HorizontalDistance(position, director.StefanPosition) <= 2.6f &&
                position.y < TrickDetector.LadderHeight)
            {
                Set("E: Grib skægget!", ShowInteraction.GrabBeard);
                return;
            }

            if (carrying)
            {
                Prompt = "E: Stil stigen op her";
                m_PromptPlacesLadder = true;
                return;
            }

            if (director.LadderMode == LadderMode.InRack && Near(position, ShowArena.LadderRack, k_Reach + 0.4f))
            {
                Set("E: Tag stigen", ShowInteraction.TakeLadder);
                return;
            }

            if (Near(position, ShowArena.CigaretteRack, k_Reach))
            {
                if (!HasCigarettes)
                {
                    Set("E: Tag Stefans standardpakke (ren tobak, kvalitet 50)", ShowInteraction.TakeCigarettes);
                }
                else if (PackFromShelf && !HasSmoked)
                {
                    Set("E: Byt til Stefans standardpakke (din pakke går tilbage på showhylden)", ShowInteraction.TakeCigarettes);
                }
                else
                {
                    Prompt = k_SmokeHelp;
                }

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
                Set("E: Tag stigen op", ShowInteraction.PickUpLadder);
            }
            else if (director.LadderMode == LadderMode.Standing)
            {
                var loaded = director.StefanPose == StefanPose.Climb || director.StefanPose == StefanPose.OnTop ||
                             director.StefanPose == StefanPose.BeardDown || IsAnyoneOnTop(director);
                if (loaded || (beat != null && beat.Type == BeatType.HoldLadder))
                {
                    Prompt = "Hold E: hold stigen, mod-styr svajet med musen";
                    m_PromptHolds = true;
                }
                else if (beat == null || beat.Type == BeatType.PlaceLadder)
                {
                    Set("E: Tag stigen op igen", ShowInteraction.PickUpLadder);
                }
            }
        }

        const string k_SmokeHelp = "Du har cigaretter. Hold venstre klik for at hive, slip for at puste en røgring";

        const string k_JudgeControls = "Dommer: scroll vælger point · venstreklik: vis kort · C: klap · B: bu · hold R: drik · højreklik: kast";

        string LobbyHint(Vector3 position)
        {
            if (Near(position, ShowArena.CigaretteRack, k_Reach) || Near(position, ShowArena.LadderRack, k_Reach + 0.4f))
            {
                return Role == PerformerRole.Performer
                    ? "Stige og cigaretter tages i prep room, når værten har startet showet"
                    : "Bliv optræder ved skiltet, og vent til værten starter showet";
            }

            if (Near(position, ShowArena.JudgeTable, 3f))
            {
                return Role == PerformerRole.Judge
                    ? "Dommerbordet virker, når showet er i gang. " + k_JudgeControls
                    : "Bliv dommer ved skiltet for at bruge dommerbordet under showet";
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
