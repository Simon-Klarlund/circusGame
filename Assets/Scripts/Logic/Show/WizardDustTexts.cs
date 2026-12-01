namespace CircusGame.Show
{
    /// <summary>English player-facing text for the wizard-dust effects (Q33, TS-1 to TS-6). Slapstick, tobacco only.</summary>
    public static class WizardDustTexts
    {
        static readonly string[] s_Whispers =
        {
            "Is that a bear behind you?",
            "The sirens are coming for you. Only you.",
            "Everyone knows. The cop knows too.",
            "Stop staring at me, audience.",
            "Was that a bicycle bell?",
            "The tobacco knows something you don't."
        };

        /// <summary>What the pack's wizard dust may do, for the HUD before it is smoked.</summary>
        public const string PackLine = "Wizard dust: a random effect (mega jump, melting face, bear or paranoia)";

        /// <summary>A short line on what a rolled effect does, for the HUD once smoked.</summary>
        public static string EffectLine(WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return "Mega jump: the jump from the ladder goes three times as high";
                case WizardEffect.MeltingFace: return "Melting face: your face slides down your head";
                case WizardEffect.Bear: return "Bear: you're big, heavy and a bit slow";
                case WizardEffect.Paranoia: return "Paranoia: you hear things. It's only you";
                default: return "The wizard dust has worn off";
            }
        }

        /// <summary>The event feed line when the dust kicks in, for everyone.</summary>
        public static string KickedIn(string who, WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MegaJump: return $"{who} smokes wizard dust. Their legs are tingling!";
                case WizardEffect.MeltingFace: return $"{who} smokes wizard dust and their face starts melting like an ice cream cone!";
                case WizardEffect.Bear: return $"{who} smokes wizard dust and turns into a bear! Rawr!";
                case WizardEffect.Paranoia: return $"{who} smokes wizard dust and glances nervously over their shoulder.";
                default: return null;
            }
        }

        /// <summary>The event feed line when the effect wears off, or null when nobody needs to know.</summary>
        public static string WoreOff(string who, WizardEffect effect)
        {
            switch (effect)
            {
                case WizardEffect.MeltingFace: return $"{who} got their face back. Almost all of it.";
                case WizardEffect.Bear: return $"{who} is human again and misses the fur.";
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
