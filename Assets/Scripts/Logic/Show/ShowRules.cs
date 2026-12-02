using System;
using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// The engine-free rules of the show's flow: who may do what in which phase, how roles are handed out when the
    /// host starts the show, when the prep room ends and when a show has to stop. <c>ShowDirector</c> asks these on
    /// the server, so the rules are the same for host and clients and can be unit tested without Unity.
    /// </summary>
    public static class ShowRules
    {
        /// <summary>At most this many players perform; the rest judge.</summary>
        public const int MaxPerformers = 2;

        /// <summary>The prep room never ends earlier than this, so performers have time to look around.</summary>
        public const double MinPrepRoomSeconds = 3.0;

        /// <summary>The phase that follows <paramref name="phase"/> in a show that runs to the end.</summary>
        public static ShowPhase Next(ShowPhase phase)
        {
            switch (phase)
            {
                case ShowPhase.Lobby: return ShowPhase.PrepRoom;
                case ShowPhase.PrepRoom: return ShowPhase.Entre;
                case ShowPhase.Entre: return ShowPhase.Act;
                case ShowPhase.Act: return ShowPhase.Finale;
                case ShowPhase.Finale: return ShowPhase.Results;
                default: return ShowPhase.Lobby;
            }
        }

        /// <summary>How long the result board stays up (after the replay, if any) before the host closes it (#341).</summary>
        public const double ResultsSeconds = 20.0;

        /// <summary>
        /// True when the host should close the result board: night has started, or the timeout has passed and no
        /// replay is playing. A replay that never ends on its own is not our concern; night always closes it.
        /// </summary>
        public static bool ResultsExpired(ShowPhase phase, double now, double endsAt, bool replayPlaying, bool isNight) =>
            phase == ShowPhase.Results && (isNight || (now >= endsAt && !replayPlaying));

        /// <summary>True while a show is running and still needs performers (everything but the lobby and the board).</summary>
        public static bool IsLive(ShowPhase phase) => phase != ShowPhase.Lobby && phase != ShowPhase.Results;

        /// <summary>
        /// The roles everyone has once the show starts. Players who picked nothing perform while there is room and
        /// judge after that. If nobody performs, the first player is made the performer so the show can run.
        /// </summary>
        public static PerformerRole[] AssignStartRoles(IReadOnlyList<PerformerRole> current, int maxPerformers = MaxPerformers)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));

            var roles = new PerformerRole[current.Count];
            var performers = 0;
            for (var i = 0; i < roles.Length; i++)
            {
                roles[i] = current[i];
                if (roles[i] == PerformerRole.Performer)
                {
                    performers++;
                }
            }

            for (var i = 0; i < roles.Length; i++)
            {
                if (roles[i] != PerformerRole.None)
                {
                    continue;
                }

                if (performers < maxPerformers)
                {
                    roles[i] = PerformerRole.Performer;
                    performers++;
                }
                else
                {
                    roles[i] = PerformerRole.Judge;
                }
            }

            if (performers == 0 && roles.Length > 0)
            {
                roles[0] = PerformerRole.Performer;
            }

            return roles;
        }

        /// <summary>
        /// What a player's role becomes when they press "perform" or "judge" in the lobby. Pressing your own role
        /// again clears it. <paramref name="full"/> is true when the player asked to perform but the stage is full.
        /// </summary>
        public static PerformerRole ToggleRole(PerformerRole current, PerformerRole wanted, int performerCount, out bool full,
            int maxPerformers = MaxPerformers)
        {
            full = false;
            if (wanted == PerformerRole.None || current == wanted)
            {
                return PerformerRole.None;
            }

            if (wanted == PerformerRole.Performer && performerCount >= maxPerformers)
            {
                full = true;
                return current;
            }

            return wanted;
        }

        /// <summary>
        /// Whether an interaction is allowed at all in this phase for this player. Distance checks and the ladder's
        /// own state are checked separately.
        /// </summary>
        public static bool IsAllowed(ShowInteraction interaction, ShowPhase phase, bool isHost, PerformerRole role)
        {
            var inShow = phase != ShowPhase.Lobby;
            var performer = role == PerformerRole.Performer;
            switch (interaction)
            {
                case ShowInteraction.StartShow:
                    return isHost && phase == ShowPhase.Lobby;
                case ShowInteraction.ChoosePerformer:
                case ShowInteraction.ChooseJudge:
                    return phase == ShowPhase.Lobby;
                case ShowInteraction.TakeLadder:
                case ShowInteraction.TakeCigarettes:
                case ShowInteraction.PickUpLadder:
                    return performer && IsLive(phase);
                case ShowInteraction.GrabBeard:
                    return performer && phase == ShowPhase.Act;
                case ShowInteraction.BackToLobby:
                    return isHost && phase == ShowPhase.Results;
                case ShowInteraction.StopShow:
                    return isHost && inShow;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The prep room ends when time is up, or once every performer has left it (but never in the first
        /// <see cref="MinPrepRoomSeconds"/>).
        /// </summary>
        public static bool PrepRoomDone(double secondsSinceStart, bool anyPerformerInPrepRoom, bool timeUp)
        {
            return timeUp || (secondsSinceStart > MinPrepRoomSeconds && !anyPerformerInPrepRoom);
        }

        /// <summary>A running show stops when the last performer is gone (left the game or the role was lost).</summary>
        public static bool ShouldAbort(ShowPhase phase, int performerCount) => IsLive(phase) && performerCount <= 0;

        /// <summary>Judges can play cards, react and throw while the show is live, not on the results board.</summary>
        public static bool JudgeMayAct(ShowPhase phase, PerformerRole role) => role == PerformerRole.Judge && IsLive(phase);

        /// <summary>
        /// Judges' claps and boos move the hype, so they only count once the act has started (a judge booing through
        /// the prep room used to start the act far below the start hype).
        /// </summary>
        public static bool JudgeMayReact(ShowPhase phase, PerformerRole role) =>
            role == PerformerRole.Judge && (phase == ShowPhase.Act || phase == ShowPhase.Finale);

        /// <summary>Tricks and fails only count for performers during the act.</summary>
        public static bool PerformerMayScore(ShowPhase phase, PerformerRole role) => role == PerformerRole.Performer && phase == ShowPhase.Act;

        /// <summary>
        /// Whether a performer may pick the ladder up again: it lies on the floor, or it stands with nobody on it.
        /// </summary>
        public static bool CanPickUpLadder(LadderMode mode, int playersOnTop, bool stefanOnLadder)
        {
            return mode == LadderMode.Fallen || (mode == LadderMode.Standing && playersOnTop == 0 && !stefanOnLadder);
        }

        /// <summary>Whether the ladder in the rack can be taken.</summary>
        public static bool CanTakeLadderFromRack(LadderMode mode) => mode == LadderMode.InRack;

        /// <summary>
        /// What happens to a carried ladder when its carrier is gone: it falls where it is. Any other state stays.
        /// </summary>
        public static LadderMode AfterCarrierLeft(LadderMode mode, bool carrierPresent)
        {
            return mode == LadderMode.Carried && !carrierPresent ? LadderMode.Fallen : mode;
        }
    }
}
