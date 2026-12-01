namespace CircusGame.Night
{
    /// <summary>How a crew member feels about their pay (#36, WG-3). Stored as a byte.</summary>
    public enum WageMood : byte
    {
        /// <summary>Paid today, or has not gone unpaid yet.</summary>
        Content = 0,

        /// <summary>Unpaid for at least <see cref="WageTuning.GrumpyFrom"/> mornings: slower, sloppier, more tired.</summary>
        Grumpy = 1,

        /// <summary>Unpaid for at least <see cref="WageTuning.StrikeFrom"/> mornings: refuses to work until paid.</summary>
        OnStrike = 2,
    }
}
