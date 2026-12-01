namespace CircusGame.Show
{
    /// <summary>
    /// One stunt or fail the host saw in the act (#20, #21): when it happened (Netcode server time), who did it
    /// (<see cref="NoActor"/> for things like the ladder falling on its own), how much it was worth and where it
    /// happened, so a replay without an actor still knows where to look.
    /// </summary>
    public readonly struct ShowMoment
    {
        /// <summary>The actor id of a moment nobody did (the ladder fell, the stage collapsed).</summary>
        public const ulong NoActor = ulong.MaxValue;

        public ShowMoment(double time, MomentKind kind, byte code, ulong actor, float score, float focusX, float focusY, float focusZ)
        {
            Time = time;
            Kind = kind;
            Code = code;
            Actor = actor;
            Score = score;
            FocusX = focusX;
            FocusY = focusY;
            FocusZ = focusZ;
        }

        public double Time { get; }
        public MomentKind Kind { get; }

        /// <summary>The <see cref="TrickType"/> of a stunt or the <see cref="FailType"/> of a fail, as a byte.</summary>
        public byte Code { get; }

        public ulong Actor { get; }

        /// <summary>How much the moment is worth to the reel: the hype a stunt gave, or a fail's fun weight.</summary>
        public float Score { get; }

        public float FocusX { get; }
        public float FocusY { get; }
        public float FocusZ { get; }

        public bool HasActor => Actor != NoActor;
        public TrickType Trick => (TrickType)Code;
        public FailType Fail => (FailType)Code;

        public static ShowMoment ForStunt(double time, TrickType trick, ulong actor, float gain, float x, float y, float z) =>
            new ShowMoment(time, MomentKind.Stunt, (byte)trick, actor, gain, x, y, z);

        public static ShowMoment ForFail(double time, FailType fail, ulong actor, float x, float y, float z) =>
            new ShowMoment(time, MomentKind.Fail, (byte)fail, actor, HighlightReel.FailWeight(fail), x, y, z);
    }
}
