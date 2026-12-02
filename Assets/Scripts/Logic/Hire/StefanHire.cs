using System;

namespace CircusGame.Hire
{
    /// <summary>
    /// The scene where Stefan Lazar turns up on the empty lot looking for a job (LOT-1) and hands the crew their
    /// phones when she is hired (LOT-3). Engine-free: the host drives it (<see cref="Begin"/>, <see cref="Tick"/>,
    /// <see cref="TryHire"/>); clients mirror it with <see cref="SetState"/> and extrapolate the walk locally. Until it
    /// is <see cref="HirePhase.Done"/> (or <see cref="HirePhase.Off"/>) the phones stay locked.
    /// </summary>
    public sealed class StefanHire
    {
        /// <summary>The current phase. <see cref="HirePhase.Off"/> until <see cref="Start"/> is called.</summary>
        public HirePhase Phase { get; private set; }

        /// <summary>Seconds spent in the current phase (host-driven; clients extrapolate).</summary>
        public float PhaseSeconds { get; private set; }

        public bool IsActive => Phase != HirePhase.Off && Phase != HirePhase.Done;

        /// <summary>True when everyone has a phone: no scene, or the scene is done.</summary>
        public bool PhonesUnlocked => Phase == HirePhase.Off || Phase == HirePhase.Done;

        /// <summary>True once she has been hired.</summary>
        public bool IsHired => Phase == HirePhase.Handout || Phase == HirePhase.Done;

        /// <summary>True when Stefan is on the lot (visible and, once waiting, hireable).</summary>
        public bool StefanVisible => Phase == HirePhase.Walking || Phase == HirePhase.Waiting || Phase == HirePhase.Handout;

        /// <summary>How far Stefan has walked, 0 to 1.</summary>
        public float WalkProgress01
        {
            get
            {
                switch (Phase)
                {
                    case HirePhase.Walking: return Clamp01(PhaseSeconds / HireTuning.WalkSeconds);
                    case HirePhase.Waiting:
                    case HirePhase.Handout:
                    case HirePhase.Done: return 1f;
                    default: return 0f;
                }
            }
        }

        public bool CanBeHired => Phase == HirePhase.Waiting;

        /// <summary>Starts the scene: Stefan is not there yet and the phones are locked.</summary>
        public void Start()
        {
            Enter(HirePhase.Pending);
        }

        /// <summary>Stops the scene and opens everything (for skipped intros and session changes).</summary>
        public void Reset()
        {
            Enter(HirePhase.Off);
        }

        /// <summary>The crew has parked: Stefan starts walking in. True when the phase changed.</summary>
        public bool Begin()
        {
            if (Phase != HirePhase.Pending)
            {
                return false;
            }

            Enter(HirePhase.Walking);
            return true;
        }

        /// <summary>A player hires her. True when the phase changed.</summary>
        public bool TryHire()
        {
            if (!CanBeHired)
            {
                return false;
            }

            Enter(HirePhase.Handout);
            return true;
        }

        /// <summary>Advances the scene by <paramref name="dt"/> seconds. True when the phase changed.</summary>
        public bool Tick(float dt)
        {
            if (!IsActive || dt <= 0f)
            {
                return false;
            }

            PhaseSeconds += dt;
            if (Phase == HirePhase.Walking && PhaseSeconds >= HireTuning.WalkSeconds)
            {
                Enter(HirePhase.Waiting);
                return true;
            }

            if (Phase == HirePhase.Handout && PhaseSeconds >= HireTuning.HandoutSeconds)
            {
                Enter(HirePhase.Done);
                return true;
            }

            return false;
        }

        /// <summary>Copies the host's state on a client.</summary>
        public void SetState(HirePhase phase, float phaseSeconds)
        {
            Phase = phase;
            PhaseSeconds = Math.Max(0f, phaseSeconds);
        }

        void Enter(HirePhase phase)
        {
            Phase = phase;
            PhaseSeconds = 0f;
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
