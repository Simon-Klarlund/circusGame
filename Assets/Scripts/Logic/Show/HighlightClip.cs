namespace CircusGame.Show
{
    /// <summary>
    /// One clip of the highlight reel (#21): the stretch of recorded time to play, the moment in it that gets the slow
    /// motion and the camera's focus, and what the caption says. Built on the host by <see cref="HighlightReel.Pick"/>
    /// and sent to every machine, which plays it from its own recording.
    /// </summary>
    public readonly struct HighlightClip
    {
        public HighlightClip(ClipTag tag, ulong actor, double start, double end, double momentTime, bool hasStunt, TrickType trick,
            bool hasFail, FailType fail, float score, float focusX, float focusY, float focusZ)
        {
            Tag = tag;
            Actor = actor;
            Start = start;
            End = end;
            MomentTime = momentTime;
            HasStunt = hasStunt;
            Trick = trick;
            HasFail = hasFail;
            Fail = fail;
            Score = score;
            FocusX = focusX;
            FocusY = focusY;
            FocusZ = focusZ;
        }

        public ClipTag Tag { get; }

        /// <summary>The performer the camera follows, or <see cref="ShowMoment.NoActor"/> to look at the focus point.</summary>
        public ulong Actor { get; }

        /// <summary>Recorded (Netcode server) time where the clip starts and ends.</summary>
        public double Start { get; }
        public double End { get; }

        /// <summary>The headline moment: slow motion plays around it.</summary>
        public double MomentTime { get; }

        public bool HasStunt { get; }
        public TrickType Trick { get; }
        public bool HasFail { get; }
        public FailType Fail { get; }
        public float Score { get; }
        public float FocusX { get; }
        public float FocusY { get; }
        public float FocusZ { get; }

        public bool HasActor => Actor != ShowMoment.NoActor;
        public double Duration => End - Start;
    }
}
