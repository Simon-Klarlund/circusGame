namespace CircusGame.Character
{
    /// <summary>Danish player-facing lines for the AD3 sicknesses.</summary>
    public static class SicknessTexts
    {
        /// <summary>The short line the player sees when an effect first shows on them, or null for none.</summary>
        public static string Onset(SicknessEffect effect)
        {
            switch (effect)
            {
                case SicknessEffect.CrookedFace: return "Dit ansigt sidder skævt";
                case SicknessEffect.GreenFace: return "Du er grøn i hovedet";
                case SicknessEffect.CoughCloud: return "Du hoster røg";
                case SicknessEffect.ShakyHands: return "Dine hænder ryster";
                case SicknessEffect.RedNose: return "Din næse er rød og hævet";
                case SicknessEffect.HoarseVoice: return "Din stemme er hæs";
                case SicknessEffect.LostTooth: return "Du har tabt en tand!";
                case SicknessEffect.Sweat: return "Du sveder";
                case SicknessEffect.BleedingEyes: return "Dine øjne bløder!";
                case SicknessEffect.Obesity: return "Du bliver fed";
                case SicknessEffect.Diarrhea: return "Du skider over det hele!";
                default: return null;
            }
        }

        /// <summary>Effects from wildest to mildest, to pick one line when several start at once.</summary>
        public static readonly SicknessEffect[] WildestFirst =
        {
            SicknessEffect.Diarrhea,
            SicknessEffect.BleedingEyes,
            SicknessEffect.LostTooth,
            SicknessEffect.Obesity,
            SicknessEffect.CrookedFace,
            SicknessEffect.GreenFace,
            SicknessEffect.ShakyHands,
            SicknessEffect.HoarseVoice,
            SicknessEffect.Sweat,
            SicknessEffect.RedNose,
            SicknessEffect.CoughCloud,
        };

        /// <summary>The line when the whole crew has slept it off a bit.</summary>
        public const string SleptItOff = "Du har sovet lidt af rygningen af dig";
    }
}
