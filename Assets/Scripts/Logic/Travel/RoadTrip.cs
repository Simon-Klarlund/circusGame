using System;

namespace CircusGame.Travel
{
    /// <summary>
    /// The road between two towns (issue #80, K3): drive out of the town, a cutscene, drive into the next town, arrive.
    /// Plain C#, no engine. The server runs the real one and feeds it the driven distance; clients keep a copy that the
    /// server's state messages overwrite through <see cref="SetState"/>. The numbers are in <see cref="RoadTripTuning"/>.
    /// </summary>
    public sealed class RoadTrip
    {
        /// <summary>
        /// The switch for the whole road trip (VJ-5). On by default: "Forlad Braila" then drives the crew along the road
        /// before the demo end. Off: "Forlad Braila" goes straight to the demo end, like before #80.
        /// </summary>
        public static bool Enabled { get; set; } = true;

        /// <summary>The step the trip is in.</summary>
        public RoadTripPhase Phase { get; private set; }

        /// <summary>Seconds spent in the current phase.</summary>
        public float PhaseSeconds { get; private set; }

        /// <summary>Metres driven along the road in the current driving phase.</summary>
        public float Meters { get; private set; }

        /// <summary>
        /// True for the arrival in Braila at the start of a new game (CH-3): the trip starts with the city cutscene, then
        /// the crew drives the last stretch in and ends up at the circus lot. False for the road between towns.
        /// </summary>
        public bool IsArrival { get; private set; }

        /// <summary>True if the host skipped the cutscene.</summary>
        public bool CutsceneSkipped { get; private set; }

        /// <summary>True from <see cref="Begin"/> until the trip is finished.</summary>
        public bool IsRunning => Phase != RoadTripPhase.Idle && Phase != RoadTripPhase.Finished;

        /// <summary>True in the two driving phases.</summary>
        public bool IsDriving => Phase == RoadTripPhase.Leaving || Phase == RoadTripPhase.Arriving;

        /// <summary>The road already driven in the current driving phase (or the cutscene played), 0 to 1.</summary>
        public float Progress01
        {
            get
            {
                switch (Phase)
                {
                    case RoadTripPhase.Leaving:
                        return Clamp01(Meters / RoadTripTuning.LeaveRoadMeters);
                    case RoadTripPhase.Arriving:
                        return Clamp01(Meters / RoadTripTuning.ArriveRoadMeters);
                    case RoadTripPhase.Cutscene:
                        return Clamp01(PhaseSeconds / RoadTripTuning.CutsceneSeconds);
                    case RoadTripPhase.Arrived:
                    case RoadTripPhase.Finished:
                        return 1f;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Raised each time the phase changes, with the new phase.</summary>
        public event Action<RoadTripPhase> PhaseChanged;

        /// <summary>
        /// Checks that the crew may start: at least one player, someone at the wheel, every connected player seated in
        /// the truck (1 driver and up to 3 on the bed) and nobody in jail (VJ-2).
        /// </summary>
        public static RoadTripStartResult CheckStart(int connected, int seated, bool hasDriver, int jailed)
        {
            if (connected < 1)
            {
                return RoadTripStartResult.NoCrew;
            }

            if (jailed > 0)
            {
                return RoadTripStartResult.SomeoneInJail;
            }

            if (!hasDriver)
            {
                return RoadTripStartResult.NoDriver;
            }

            return seated < connected ? RoadTripStartResult.NotEveryoneSeated : RoadTripStartResult.Ok;
        }

        /// <summary>Starts the trip with the road out of town. False if one already runs.</summary>
        public bool Begin()
        {
            if (IsRunning)
            {
                return false;
            }

            CutsceneSkipped = false;
            IsArrival = false;
            Enter(RoadTripPhase.Leaving);
            return true;
        }

        /// <summary>
        /// Starts the arrival in Braila (CH-3): straight into the city cutscene, then the drive in. False if a trip already
        /// runs.
        /// </summary>
        public bool BeginArrival()
        {
            if (IsRunning)
            {
                return false;
            }

            CutsceneSkipped = false;
            IsArrival = true;
            Enter(RoadTripPhase.Cutscene);
            return true;
        }

        /// <summary>
        /// Moves the trip on (server). <paramref name="metersDriven"/> is how far along the current road the truck is;
        /// it only counts in the driving phases and never goes back (reversing doesn't undo progress).
        /// </summary>
        public void Tick(float deltaSeconds, float metersDriven)
        {
            if (!IsRunning || deltaSeconds <= 0f)
            {
                return;
            }

            PhaseSeconds += deltaSeconds;
            if (IsDriving && metersDriven > Meters)
            {
                Meters = metersDriven;
            }

            switch (Phase)
            {
                case RoadTripPhase.Leaving:
                    if (Meters >= RoadTripTuning.LeaveRoadMeters || PhaseSeconds >= RoadTripTuning.LeaveMaxSeconds)
                    {
                        Enter(RoadTripPhase.Cutscene);
                    }

                    break;
                case RoadTripPhase.Cutscene:
                    if (PhaseSeconds >= RoadTripTuning.CutsceneSeconds)
                    {
                        Enter(RoadTripPhase.Arriving);
                    }

                    break;
                case RoadTripPhase.Arriving:
                    if (Meters >= RoadTripTuning.ArriveRoadMeters || PhaseSeconds >= RoadTripTuning.ArriveMaxSeconds)
                    {
                        Enter(RoadTripPhase.Arrived);
                    }

                    break;
                case RoadTripPhase.Arrived:
                    if (PhaseSeconds >= RoadTripTuning.ArrivedSeconds)
                    {
                        Enter(RoadTripPhase.Finished);
                    }

                    break;
            }
        }

        /// <summary>Host only: jumps from the cutscene to the drive into the next town. False outside the cutscene.</summary>
        public bool SkipCutscene()
        {
            if (Phase != RoadTripPhase.Cutscene)
            {
                return false;
            }

            CutsceneSkipped = true;
            Enter(RoadTripPhase.Arriving);
            return true;
        }

        /// <summary>Clients only: runs the clock between two state messages so captions and bars move smoothly.</summary>
        public void AdvanceClockOnly(float deltaSeconds)
        {
            if (IsRunning && deltaSeconds > 0f)
            {
                PhaseSeconds += deltaSeconds;
            }
        }

        /// <summary>Clients: takes over the server's state. A new phase raises <see cref="PhaseChanged"/>.</summary>
        public void SetState(RoadTripPhase phase, float phaseSeconds, float meters) => SetState(phase, phaseSeconds, meters, IsArrival);

        /// <summary>Clients: takes over the server's state, including which kind of trip it is.</summary>
        public void SetState(RoadTripPhase phase, float phaseSeconds, float meters, bool isArrival)
        {
            IsArrival = isArrival;
            if (phase != Phase)
            {
                Enter(phase);
            }

            PhaseSeconds = phaseSeconds;
            Meters = meters;
        }

        /// <summary>Back to idle without raising an event (a new session starts).</summary>
        public void Reset()
        {
            Phase = RoadTripPhase.Idle;
            PhaseSeconds = 0f;
            Meters = 0f;
            CutsceneSkipped = false;
            IsArrival = false;
        }

        void Enter(RoadTripPhase phase)
        {
            Phase = phase;
            PhaseSeconds = 0f;
            Meters = 0f;
            PhaseChanged?.Invoke(phase);
        }

        static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
