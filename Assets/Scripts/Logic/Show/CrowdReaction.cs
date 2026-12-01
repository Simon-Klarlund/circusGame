namespace CircusGame.Show
{
    /// <summary>Short reactions on top of the crowd's mood, and the drum/cymbal cues.</summary>
    public enum CrowdReaction : byte
    {
        Gasp,
        Laugh,
        Ooh,
        Cheer,
        Boo,
        Applause,
        DrumRoll,
        Cymbal,
        Splat,
        Clonk,
        Cough,
        Gulp,

        // Audience reactions to the stage act (SB-14). Appended so the byte values above stay the same.
        /// <summary>The crowd counts trampoline bounces out loud.</summary>
        Chant,
        /// <summary>Wolf whistles after a stage combo.</summary>
        Whistle,
        /// <summary>A Mexican wave round the benches, once a show when the hype first reaches the ovation band.</summary>
        Wave,
        /// <summary>Someone in the audience faints at a nasty fall.</summary>
        Faint,
        /// <summary>Stamping and "ekstranummer!" after a great show.</summary>
        Encore,
    }
}
