namespace CircusGame.Show
{
    /// <summary>Danish player-facing text for the wizard-dust effects (Q33, TS-1 to TS-6). Slapstick, tobacco only.</summary>
    public static class WizardDustTexts
    {
        static readonly string[] s_Whispers =
        {
            "Er det en bjørn bag dig?",
            "Sirenerne kommer efter dig. Kun dig.",
            "Alle ved det. Betjenten ved det også.",
            "Hold nu op med at kigge på mig, publikum.",
            "Var det ikke en cykelklokke?",
            "Tobakken ved noget, du ikke ved."
        };

        /// <summary>What the pack's wizard dust may do, for the HUD before it is smoked.</summary>
        public const string PackLine = "Troldmandsstøv: en tilfældig virkning (mega hop, smeltende ansigt, bjørn eller paranoia)";

        /// <summary>A short line on what a rolled effect does, for the HUD once smoked.</summary>
        public static string EffectLine(WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return "Mega hop: springet fra stigen bliver tre gange så højt";
                case WizardEffect.MeltingFace: return "Smeltende ansigt: dit ansigt dasker ned ad hovedet";
                case WizardEffect.Bear: return "Bjørn: du er stor og tung og lidt langsom";
                case WizardEffect.Paranoia: return "Paranoia: du hører ting. Det er kun dig";
                default: return "Troldmandsstøvet er gået af dig";
            }
        }

        /// <summary>The event feed line when the dust kicks in, for everyone.</summary>
        public static string KickedIn(string who, WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return $"{who} ryger troldmandsstøv. Benene kribler!";
                case WizardEffect.MeltingFace: return $"{who} ryger troldmandsstøv, og ansigtet begynder at smelte som en isvaffel!";
                case WizardEffect.Bear: return $"{who} ryger troldmandsstøv og bliver til en bjørn! Brum!";
                case WizardEffect.Paranoia: return $"{who} ryger troldmandsstøv og kigger sig nervøst over skulderen.";
                default: return null;
            }
        }

        /// <summary>The event feed line when the effect wears off, or null when nobody needs to know.</summary>
        public static string WoreOff(string who, WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MeltingFace: return $"{who} fik ansigtet tilbage. Næsten hele.";
                case WizardEffect.Bear: return $"{who} er et menneske igen og savner pelsen.";
                default: return null;
            }
        }

        /// <summary>A paranoid whisper for the HUD; <paramref name="index"/> may be any number.</summary>
        public static string Whisper(int index)
        {
            var count = s_Whispers.Length;
            return s_Whispers[((index % count) + count) % count];
        }

        public static int WhisperCount => s_Whispers.Length;
    }
}
