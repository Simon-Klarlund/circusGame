namespace CircusGame.Progress
{
    /// <summary>Where the crew is in the finale (FN-1 to FN-6, issue #9).</summary>
    public enum FinalePhase : byte
    {
        /// <summary>The baron sits in the audience and waits for a successful finale show.</summary>
        WaitingForShow,
        /// <summary>The finale show succeeded; the last instalment can now be paid.</summary>
        ShowWon,
        /// <summary>The debt is paid off. The game is over and the ending is shown.</summary>
        PaidOff,
    }
}
