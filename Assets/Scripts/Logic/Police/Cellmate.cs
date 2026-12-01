namespace CircusGame.Police
{
    /// <summary>The grey-box NPCs who share the police cell (#55, Q32). New ones go at the end; the value is sent as a byte.</summary>
    public enum Cellmate
    {
        /// <summary>Old Grigore, a lifer who teaches a legendary trick (<c>AbilitySource.Jail</c>, Q40).</summary>
        OldTimer = 0,

        /// <summary>Mira the tattoo artist, who inks a face tattoo with a sewing needle and cigarette ash.</summary>
        TattooArtist = 1,
    }
}
