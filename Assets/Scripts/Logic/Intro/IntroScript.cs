using System;

namespace CircusGame.Intro
{
    /// <summary>
    /// The first-day intro as a state machine (issue #4): find Stefan Lazar by her truck, talk to her, she joins the
    /// crew, walk to the tent, and on the first night she shows the back room stations. Engine-free: the host feeds
    /// it confirmed events (a player came near, E was pressed near Stefan, night fell) and clients only mirror
    /// <see cref="Step"/> and <see cref="LineIndex"/> through <see cref="Restore"/>, so a late joiner just sees the
    /// current step. Every event method returns true when something changed that needs sending to the clients.
    /// </summary>
    public sealed class IntroScript
    {
        float m_Timer;

        public IntroScript(bool skipped = false)
        {
            Step = skipped ? IntroStep.Skipped : IntroStep.Arrive;
        }

        public IntroStep Step { get; private set; }

        /// <summary>Which dialogue line is showing: in <see cref="IntroStep.TalkToStefan"/> and <see cref="IntroStep.BackRoomTour"/>.</summary>
        public int LineIndex { get; private set; }

        public bool IsActive => Step != IntroStep.Done && Step != IntroStep.Skipped;

        /// <summary>The line to show in the dialogue box, or null when Stefan has nothing to say right now.</summary>
        public IntroLine CurrentLine
        {
            get
            {
                if (Step == IntroStep.TalkToStefan)
                {
                    return IntroDialogue.Opening[LineIndex];
                }

                return Step == IntroStep.BackRoomTour ? IntroDialogue.Tour[LineIndex] : null;
            }
        }

        /// <summary>True while players can advance the dialogue by pressing E next to Stefan.</summary>
        public bool WaitsForTalk => Step == IntroStep.Arrive || Step == IntroStep.TalkToStefan;

        /// <summary>The objective line for the HUD, or null when the intro is over.</summary>
        public string Objective
        {
            get
            {
                switch (Step)
                {
                    case IntroStep.Arrive: return IntroDialogue.ObjectiveArrive;
                    case IntroStep.TalkToStefan: return IntroDialogue.ObjectiveTalk;
                    case IntroStep.StefanJoins: return IntroDialogue.JoinedText;
                    case IntroStep.GoToTent: return IntroDialogue.ObjectiveGoToTent;
                    case IntroStep.WaitForNight: return IntroDialogue.ObjectiveWaitForNight;
                    case IntroStep.BackRoomTour: return IntroDialogue.ObjectiveTourWalk;
                    default: return null;
                }
            }
        }

        /// <summary>Where the waypoint marker goes right now.</summary>
        public IntroLocation Marker
        {
            get
            {
                switch (Step)
                {
                    case IntroStep.Arrive:
                    case IntroStep.TalkToStefan:
                        return IntroLocation.StefanTruck;
                    case IntroStep.GoToTent:
                        return IntroLocation.TentPrepRoom;
                    case IntroStep.BackRoomTour:
                        return CurrentLine.Where;
                    default:
                        return IntroLocation.None;
                }
            }
        }

        /// <summary>
        /// Where Stefan stands because of the intro: by the truck before she joins, in the back room during the tour,
        /// otherwise <see cref="IntroLocation.None"/> (the crew code places her).
        /// </summary>
        public IntroLocation StefanSpot
        {
            get
            {
                switch (Step)
                {
                    case IntroStep.Arrive:
                    case IntroStep.TalkToStefan:
                    case IntroStep.StefanJoins:
                        return IntroLocation.StefanTruck;
                    case IntroStep.BackRoomTour:
                        return IntroLocation.BackRoom;
                    default:
                        return IntroLocation.None;
                }
            }
        }

        /// <summary>A player stands close to Stefan's truck.</summary>
        public bool PlayerNearStefan()
        {
            if (Step != IntroStep.Arrive)
            {
                return false;
            }

            Step = IntroStep.TalkToStefan;
            LineIndex = 0;
            return true;
        }

        /// <summary>A player pressed E next to Stefan (the host has checked the distance). Advances one line.</summary>
        public bool Talk()
        {
            if (Step == IntroStep.Arrive)
            {
                // Talking from close by counts as having arrived; the same press shows the first line.
                return PlayerNearStefan();
            }

            if (Step != IntroStep.TalkToStefan)
            {
                return false;
            }

            LineIndex++;
            if (LineIndex >= IntroDialogue.Opening.Count)
            {
                Step = IntroStep.StefanJoins;
                LineIndex = 0;
                m_Timer = 0f;
            }

            return true;
        }

        /// <summary>Advances the timed steps (joining the crew, Stefan's last tour line).</summary>
        public bool Tick(float deltaSeconds)
        {
            if (Step == IntroStep.StefanJoins)
            {
                m_Timer += deltaSeconds;
                if (m_Timer >= IntroTuning.JoinSeconds)
                {
                    Step = IntroStep.GoToTent;
                    return true;
                }
            }
            else if (Step == IntroStep.BackRoomTour && IsLastTourLine)
            {
                m_Timer += deltaSeconds;
                if (m_Timer >= IntroTuning.OutroSeconds)
                {
                    Step = IntroStep.Done;
                    return true;
                }
            }

            return false;
        }

        /// <summary>A player reached the tent's prep room.</summary>
        public bool PlayerReachedTent()
        {
            if (Step != IntroStep.GoToTent)
            {
                return false;
            }

            Step = IntroStep.WaitForNight;
            return true;
        }

        /// <summary>The day/night phase changed (host side). The first night starts the tour; day 2 ends an unfinished intro.</summary>
        public bool PhaseChanged(int dayNumber, bool isNight)
        {
            if (!IsActive)
            {
                return false;
            }

            if (dayNumber > IntroTuning.TourDay)
            {
                Step = IntroStep.Done;
                return true;
            }

            if (isNight && dayNumber == IntroTuning.TourDay && (Step == IntroStep.GoToTent || Step == IntroStep.WaitForNight))
            {
                Step = IntroStep.BackRoomTour;
                LineIndex = 0;
                m_Timer = 0f;
                return true;
            }

            return false;
        }

        /// <summary>A player stands at <paramref name="location"/>; if that is the place Stefan is talking about, the tour moves on.</summary>
        public bool PlayerReachedStation(IntroLocation location)
        {
            if (Step != IntroStep.BackRoomTour || IsLastTourLine || location == IntroLocation.None || CurrentLine.Where != location)
            {
                return false;
            }

            LineIndex++;
            m_Timer = 0f;
            return true;
        }

        /// <summary>The host skips the whole intro. Works from any active step.</summary>
        public bool Skip()
        {
            if (!IsActive)
            {
                return false;
            }

            Step = IntroStep.Skipped;
            return true;
        }

        /// <summary>Sets the state from what the host sent. Out-of-range values are clamped, so a bad message can't crash the HUD.</summary>
        public void Restore(int step, int lineIndex)
        {
            Step = Enum.IsDefined(typeof(IntroStep), step) ? (IntroStep)step : IntroStep.Skipped;
            var lines = Step == IntroStep.TalkToStefan ? IntroDialogue.Opening.Count
                : Step == IntroStep.BackRoomTour ? IntroDialogue.Tour.Count : 1;
            LineIndex = Math.Max(0, Math.Min(lineIndex, lines - 1));
        }

        bool IsLastTourLine => LineIndex >= IntroDialogue.Tour.Count - 1;
    }
}
