namespace CircusGame.Character
{
    /// <summary>English player-facing lines for the AD3 sicknesses.</summary>
    public static class SicknessTexts
    {
        /// <summary>The short line the player sees when an effect first shows on them, or null for none.</summary>
        public static string Onset(SicknessEffect effect)
        {
            switch (effect)
            {
                case SicknessEffect.CrookedFace: return "Your face is crooked";
                case SicknessEffect.GreenFace: return "Your face is green";
                case SicknessEffect.CoughCloud: return "You're coughing smoke";
                case SicknessEffect.ShakyHands: return "Your hands are shaking";
                case SicknessEffect.RedNose: return "Your nose is red and swollen";
                case SicknessEffect.HoarseVoice: return "Your voice is hoarse";
                case SicknessEffect.LostTooth: return "You lost a tooth!";
                case SicknessEffect.Sweat: return "You're sweating";
                case SicknessEffect.BleedingEyes: return "Your eyes are bleeding!";
                case SicknessEffect.Obesity: return "You're getting fat";
                case SicknessEffect.Diarrhea: return "You're crapping everywhere!";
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
        public const string SleptItOff = "You slept off some of the smoking";
    }
}
