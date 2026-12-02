namespace CircusGame.Show
{
    /// <summary>What Stefan's grey-box body is doing. Replicated by <see cref="ShowDirector"/>.</summary>
    public enum StefanPose : byte
    {
        Hidden,
        Idle,
        Walk,
        Climb,
        OnTop,
        BeardDown,
        ArmsUp,
        Bow,
        Grumpy,
        /// <summary>Stefan holds the ladder steady at its foot while the performers climb and do tricks (PT-10).</summary>
        HoldLadder,
    }
}
