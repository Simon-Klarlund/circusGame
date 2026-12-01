namespace CircusGame.Show
{
    /// <summary>
    /// The four things a wizard-dust cigarette can do (Q33, TS-1). The host rolls one when the first cigarette of the
    /// pack is smoked; <see cref="None"/> means no wizard effect runs (not smoked yet, or it has worn off).
    /// </summary>
    public enum WizardEffect
    {
        None = 0,

        /// <summary>The jump off the ladder is mega high.</summary>
        MegaJump = 1,

        /// <summary>The smoker's face sags and drips, for everyone to see.</summary>
        MeltingFace = 2,

        /// <summary>The smoker turns into a big, slow brown bear, for everyone to see.</summary>
        Bear = 3,

        /// <summary>Only the smoker hears fake police sirens and whispers. No gameplay penalty.</summary>
        Paranoia = 4
    }
}
