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
    // Requests from players, checked and applied on the server. Split out of ShowDirector.cs with no change in behaviour.
    public sealed partial class ShowDirector
    {
        // ---------------------------------------------------------------- Requests from players (server)

        internal void HandleInteraction(ShowParticipant sender, ShowInteraction interaction)
        {
            var position = sender.transform.position;
            var isHost = sender.OwnerClientId == NetworkManager.ServerClientId;
            if (!ShowRules.IsAllowed(interaction, m_Phase.Value, isHost, sender.Role))
            {
                return;
            }

            switch (interaction)
            {
                case ShowInteraction.StartShow:
                    if (AllJailed()) { AnnounceRpc("Everyone is in jail. No show today."); break; }

                    var rider = SeatedParticipant();
                    if (!string.IsNullOrEmpty(StartLock))
                    {
                        AnnounceRpc(StartLock);
                    }
                    else if (rider != null)
                    {
                        // The truck pins seated players to their seat every frame, so the show's teleport into
                        // the prep room or onto a judge seat would not stick (PT-9).
                        AnnounceRpc($"{rider.DisplayName} is riding in the truck. Get off first, then the show can start.");
                    }
                    else
                    {
                        StartShow();
                    }

                    break;

                case ShowInteraction.ChoosePerformer:
                case ShowInteraction.ChooseJudge:
                {
                    if (CircusGame.Police.PoliceJail.IsJailed(sender.OwnerClientId)) { AnnounceRpc($"{sender.DisplayName} is in jail and can't join the show."); break; }

                    var wanted = interaction == ShowInteraction.ChoosePerformer ? PerformerRole.Performer : PerformerRole.Judge;
                    var role = ShowRules.ToggleRole(sender.Role, wanted, CountRole(PerformerRole.Performer), out var full, k_MaxPerformers);
                    if (full)
                    {
                        AnnounceRpc($"There are already {k_MaxPerformers} performers. {sender.DisplayName} has to judge.");
                    }
                    else if (role != sender.Role)
                    {
                        sender.SetRoleServer(role);
                    }

                    break;
                }

                case ShowInteraction.TakeLadder:
                    if (ShowRules.CanTakeLadderFromRack(m_LadderMode.Value) &&
                        Vector3.Distance(position, ShowArena.LadderRack) <= k_InteractReach + 0.5f)
                    {
                        m_LadderMode.Value = LadderMode.Carried;
                        m_LadderCarrier.Value = sender.OwnerClientId;
                        m_LastCarrierPosition = position;
                    }

                    break;

                case ShowInteraction.TakeCigarettes:
                    if (Vector3.Distance(position, ShowArena.CigaretteRack) <= k_InteractReach + 0.5f)
                    {
                        sender.GiveCigarettesServer();
                    }

                    break;

                case ShowInteraction.PickUpLadder:
                    if (ShowRules.CanPickUpLadder(m_LadderMode.Value, CountPlayersOnTop(), IsStefanOnLadder()) &&
                        LadderGeometry.HorizontalDistance(position, m_LadderPosition.Value) <= k_InteractReach + 0.5f)
                    {
                        m_ReerectAt = -1;
                        m_LadderMode.Value = LadderMode.Carried;
                        m_LadderCarrier.Value = sender.OwnerClientId;
                        m_LastCarrierPosition = position;
                    }

                    break;

                case ShowInteraction.GrabBeard:
                    TryGrabBeard(sender);
                    break;

                case ShowInteraction.BackToLobby:
                    EndShow(null);
                    break;

                case ShowInteraction.StopShow:
                    EndShow("The host stopped the show.");
                    break;
            }
        }

        bool IsStefanOnLadder()
        {
            var pose = m_StefanPose.Value;
            return pose == StefanPose.Climb || pose == StefanPose.OnTop || pose == StefanPose.BeardDown;
        }

        internal void HandlePlaceLadder(ShowParticipant sender, Vector3 position, float yaw)
        {
            if (m_LadderMode.Value != LadderMode.Carried || m_LadderCarrier.Value != sender.OwnerClientId)
            {
                return;
            }

            if (LadderGeometry.HorizontalDistance(position, sender.transform.position) > 3f)
            {
                position = sender.transform.position;
            }

            StandLadder(position, yaw);
        }

        void TryGrabBeard(ShowParticipant sender)
        {
            var beat = ServerBeat;
            if (beat == null || sender.Role != PerformerRole.Performer || m_BeatGoalReached ||
                (beat.Type != BeatType.GrabBeard && beat.Type != BeatType.BeardLift))
            {
                return;
            }

            if (LadderGeometry.HorizontalDistance(sender.transform.position, m_StefanPosition.Value) > 3f)
            {
                return;
            }

            // The beard only hangs down while Stefan is up on a standing ladder (the client prompt checks the same).
            if (beat.Type == BeatType.GrabBeard &&
                (m_StefanPose.Value != StefanPose.BeardDown || m_LadderMode.Value != LadderMode.Standing ||
                 sender.transform.position.y >= TrickDetector.LadderHeight))
            {
                return;
            }

            m_BeatGoalReached = true;
            ApplyTrick(TrickType.GrabBeard, TimingFor(TrickType.GrabBeard), actor: sender);
            ReactionRpc(CrowdReaction.Ooh);

            if (beat.Type == BeatType.GrabBeard)
            {
                sender.TeleportRpc(LadderTop + Vector3.up * 0.1f, m_LadderYaw.Value + 180f);
                AnnounceRpc($"Stefan hoists {sender.DisplayName} up by the beard!");
                m_BeatEndsEarlyAt = Now + 1.0;
            }
            else
            {
                var toCenter = ShowArena.RingCenter - sender.transform.position;
                toCenter.y = 0f;
                sender.LaunchRpc(Vector3.ClampMagnitude(toCenter, 1f) * 2f + Vector3.up * 11f);
                AnnounceRpc($"Stefan flings {sender.DisplayName} into the air with the beard!");
                m_BeatEndsEarlyAt = Now + 3.5;
            }
        }

        /// <summary>
        /// A trick on a built stage part (SB-7). Only counts when the part is really there, gives that trick and is
        /// near the performer, so a client can't make up tricks.
        /// </summary>
        internal void HandleStageTrick(ShowParticipant sender, TrickType trick, int partId)
        {
            var stage = StageBuildNetwork.Current;
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act || !StageTricks.IsStageTrick(trick) ||
                stage == null || !stage.Layout.TryGet(partId, out var part) || !StageTricks.Gives(part.Kind, trick) ||
                !StagePlayZones.IsNear(part, sender.transform.position) || !PassRateLimit(sender, 300 + (int)trick, 0.4))
            {
                return;
            }

            var gain = ApplyTrick(trick, TimingFor(trick), actor: sender);
            ApplyStageCombos(sender, trick);
            switch (trick)
            {
                case TrickType.RingDive:
                case TrickType.SwingLeap:
                    ReactionRpc(CrowdReaction.Ooh);
                    AnnounceRpc($"{sender.DisplayName}: {ShowTexts.Trick(trick).ToLowerInvariant()}!");
                    break;
                default:
                    if (gain > 1f)
                    {
                        ReactionRpc(CrowdReaction.Applause);
                    }

                    break;
            }
        }

        /// <summary>A built structure toppled with someone on it (SB-9). Called on the server by the stage bridge.</summary>
        internal void HandleStageCollapse()
        {
            if (!IsServer || m_Phase.Value != ShowPhase.Act || !PassGlobalRateLimit(400, 1.0))
            {
                return;
            }

            ApplyFail(FailType.StageCollapsed, "The stage collapsed with a performer on it!");
        }

        bool PassGlobalRateLimit(int key, double seconds)
        {
            var id = (ulong.MaxValue, key);
            if (m_RateLimits.TryGetValue(id, out var last) && Now - last < seconds)
            {
                return false;
            }

            m_RateLimits[id] = Now;
            return true;
        }

        internal void HandleTrick(ShowParticipant sender, TrickType trick)
        {
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act || StageTricks.IsStageTrick(trick) ||
                trick == TrickType.HoldSteady || trick == TrickType.GrabBeard || trick == TrickType.LadderPlaced ||
                trick == TrickType.SmokeRing || !PassRateLimit(sender, 100 + (int)trick, 0.4))
            {
                return;
            }

            // Never trust the client for score: tricks that need height are checked against the server's copy of
            // the player's position (owner-authoritative, so it lags a little; hence the tolerance).
            if ((trick == TrickType.Pose || trick == TrickType.JumpFromLadder) &&
                sender.transform.position.y < TrickDetector.LadderHeight - k_HeightTolerance)
            {
                return;
            }

            var gain = ApplyTrick(trick, TimingFor(trick), BlendTrickFactor(sender, trick), sender);
            ApplyStageCombos(sender, trick);
            switch (trick)
            {
                case TrickType.Flip:
                case TrickType.JumpFromLadder:
                    ReactionRpc(CrowdReaction.Ooh);
                    break;
                case TrickType.Landing:
                    ReactionRpc(m_Model.Hype >= 67f ? CrowdReaction.Cheer : CrowdReaction.Applause);
                    break;
                default:
                    if (gain > 1f)
                    {
                        ReactionRpc(CrowdReaction.Applause);
                    }

                    break;
            }

            if (trick == TrickType.Flip)
            {
                AnnounceRpc($"{sender.DisplayName}: flip!");
            }
        }

        internal void HandleFail(ShowParticipant sender, FailType fail)
        {
            if (sender.Role != PerformerRole.Performer || m_Phase.Value != ShowPhase.Act ||
                fail == FailType.LadderFell || fail == FailType.LadderNotPlaced || fail == FailType.HitByProp ||
                !PassRateLimit(sender, 200 + (int)fail, 1.0))
            {
                return;
            }

            if (fail == FailType.Coughed)
            {
                ReactionRpc(CrowdReaction.Cough);
            }

            SicknessDirector.ReportShowMishap(sender.OwnerClientId, fail);

            ApplyFail(fail, $"{sender.DisplayName} {ShowTexts.FailVerb(fail)}", sender);
        }

        internal void HandleSmokeRing(ShowParticipant sender, Vector3 origin, Vector3 direction)
        {
            if (sender.Role != PerformerRole.Performer || !sender.HasCigarettes || !InShow ||
                !PassRateLimit(sender, 300, 1.5))
            {
                return;
            }

            direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            var mouth = sender.transform.position + Vector3.up * 1.6f;
            if (Vector3.Distance(origin, mouth) > 1.5f)
            {
                origin = mouth;
            }

            SmokeRingRpc(origin, direction, sender.PackAdditive, sender.PackQuality);

            // Every smoke ring is a cigarette from the performer's pack: it counts for the sickness rules (SY-1) and
            // starts the pack's blend on stage, in the prep room or in the act (M4-5).
            var blend = sender.Pack;
            OnPackSmoked(sender, blend);

            if (m_Phase.Value != ShowPhase.Act || RingCoughed(sender, blend))
            {
                return;
            }

            var stefanHead = m_StefanPosition.Value + Vector3.up * 1.6f;
            var toStefan = stefanHead - origin;
            var hit = m_StefanPose.Value != StefanPose.Hidden && toStefan.magnitude < 9f && Vector3.Angle(direction, toStefan) < 20f;

            ApplyTrick(TrickType.SmokeRing, TimingFor(TrickType.SmokeRing), hit ? s_Tuning.SmokeRingHitMultiplier : 1f, sender);
            m_Model.ApplySmokeInHall(blend.RingBonusHype);
            ApplyCigaretteTricks(sender, origin, direction);
            ReactionRpc(hit ? CrowdReaction.Cheer : CrowdReaction.Ooh);
            AnnounceRpc(hit ? $"{sender.DisplayName} blows a smoke ring, and Stefan sticks his beard through it!" : $"{sender.DisplayName} blows a smoke ring.");

            var beat = ServerBeat;
            if (beat != null && beat.Type == BeatType.SmokeRing && !m_BeatGoalReached)
            {
                m_BeatGoalReached = true;
                m_BeatEndsEarlyAt = Now + 2.0;
            }
        }

        /// <summary>Server only (#51): a pickpocket was noticed in the audience. The crowd gasps and a running act loses a little hype.</summary>
        public void NotifyPickpocketNoticed(float hypePenalty)
        {
            if (!IsServer || m_Model == null || !InShow)
            {
                return;
            }

            m_Model.ApplyDisturbance(hypePenalty);
            ReactionRpc(CrowdReaction.Gasp);
        }

        internal void HandleJudgeCard(ShowParticipant sender, int value)
        {
            if (ShowRules.JudgeMayAct(m_Phase.Value, sender.Role))
            {
                sender.SetCardServer(Mathf.Clamp(value, 1, 10));
            }
        }

        internal void HandleJudgeReaction(ShowParticipant sender, bool positive)
        {
            if (!ShowRules.JudgeMayReact(m_Phase.Value, sender.Role) || !PassRateLimit(sender, 400, k_JudgeReactionCooldown))
            {
                return;
            }

            m_Model.ApplyJudgeReaction(positive);
            ReactionRpc(positive ? CrowdReaction.Applause : CrowdReaction.Boo);
        }

        internal void HandleDrink(ShowParticipant sender)
        {
            if (!ShowRules.JudgeMayAct(m_Phase.Value, sender.Role) || sender.Beers >= k_MaxBeers || !PassRateLimit(sender, 500, 1.0))
            {
                return;
            }

            sender.DrinkServer();
            ReactionRpc(CrowdReaction.Gulp);
        }

        internal void HandleThrow(ShowParticipant sender, Vector3 origin, Vector3 velocity)
        {
            if (!ShowRules.JudgeMayAct(m_Phase.Value, sender.Role))
            {
                return;
            }

            if (!sender.TryTakeThrowableServer(out var kind) )
            {
                return;
            }

            if (!PassRateLimit(sender, 600, k_ThrowCooldown - 0.2))
            {
                sender.ReturnThrowableServer(kind);
                return;
            }

            if (Vector3.Distance(origin, sender.transform.position) > 3f)
            {
                origin = sender.transform.position + Vector3.up * 1.6f;
            }

            velocity = Vector3.ClampMagnitude(velocity, 25f);
            ThrowRpc(kind, origin, velocity, sender.OwnerClientId);
        }

        /// <summary>Called by the server's copy of a thrown prop when it hits a player.</summary>
        internal void HandlePropHit(ulong targetClientId, ThrowableKind kind, ulong throwerClientId)
        {
            var target = ShowParticipant.ForClient(targetClientId);
            var thrower = ShowParticipant.ForClient(throwerClientId);
            if (target == null)
            {
                return;
            }

            target.HitRpc(kind);
            SicknessDirector.ReportShowMishap(target.OwnerClientId, FailType.HitByProp);
            ReactionRpc(kind == ThrowableKind.Tomato ? CrowdReaction.Splat : CrowdReaction.Clonk);

            var what = kind == ThrowableKind.Tomato ? "a tomato" : "an empty beer bottle";
            var who = thrower != null ? thrower.DisplayName : "Somebody";

            if (IsOnTop(target))
            {
                m_SwayVelocity += (Random.value < 0.5f ? -1f : 1f) * (kind == ThrowableKind.Bottle ? 30f : 12f);
            }

            if (target.Role == PerformerRole.Performer && m_Phase.Value == ShowPhase.Act)
            {
                ApplyFail(FailType.HitByProp, $"{who} hit {target.DisplayName} with {what}!", target);
            }
            else
            {
                ReactionRpc(CrowdReaction.Laugh);
                AnnounceRpc($"{who} hit {target.DisplayName} with {what}!");
            }
        }
    }
}
