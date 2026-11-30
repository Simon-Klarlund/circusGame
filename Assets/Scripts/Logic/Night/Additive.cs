namespace CircusGame.Night
{
    /// <summary>
    /// What is mixed into the tobacco at the blending table (milestone 3 spec, section 5). <see cref="None"/> is pure
    /// tobacco. Stored as a byte on the network.
    /// </summary>
    public enum Additive : byte
    {
        None = 0,
        Cherry = 1,
        Chili = 2,
        WizardDust = 3,
    }
}
