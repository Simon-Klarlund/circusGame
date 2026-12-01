namespace CircusGame.UI
{
    /// <summary>
    /// The cards the loading screen cycles through (UI-8 in docs/decision-tree.md): gameplay tips and comic
    /// "cigarette pack" warnings about the AD3 smoking diseases, taking turns. English, player-facing.
    /// </summary>
    public static class LoadingLines
    {
        /// <summary>Longest line the warning box fits on two rows at the 720 px reference.</summary>
        public const int MaxLength = 110;

        static readonly string[] s_Tips =
        {
            "Esc frees the mouse when you need to click something.",
            "G drops whatever you're holding.",
            "Tab opens the phone. The shop only takes clean money.",
            "O opens the dressing room. A good beard works wonders.",
            "At night you can sleep with Z. When everyone sleeps, the night is skipped.",
            "F3 shows the frame rate.",
            "Stefan Lazar has never shaved. Not even once.",
            "The crowd loves a wobbling ladder. The judges, not so much.",
            "The judges have tomatoes. Keep an eye on them.",
            "The show is what people see. The factory is what you earn.",
            "Dirty money has to be laundered before the shop will take it.",
            "The truck is rusty, but it runs. Usually.",
            "The police bear patrols at night. Don't carry smokes around when it's looking.",
        };

        static readonly string[] s_Warnings =
        {
            "Smoking gives a green face. The crowd loves it. Your mom, not so much.",
            "Smoking can make your teeth fall out mid-somersault.",
            "Smoking gives a hoarse voice. Perfect for yelling \"Ladies and gentlemen!\"",
            "Smoking gives shaky hands. Stay away from the knife thrower.",
            "Smoking gives a red, swollen nose. The clown is mad you're stealing his look.",
            "Smoking gives a cough cloud. The doctor says it will soon get its own act in the show.",
            "Smoking can make you very fat. The cannonball role is still open.",
            "Smoking can make your eyes bleed. Sadly that doesn't count as a trick.",
            "Smoking makes you sweat and lose your hair. The wig is hanging in the dressing room.",
            "Smoking gives a crooked face. On the plus side, you always look a bit skeptical.",
            "Smoking can give a bad stomach. Stay close to a toilet. Very close.",
        };

        public static int TipCount => s_Tips.Length;

        public static int WarningCount => s_Warnings.Length;

        public static string Tip(int index) => s_Tips[Wrap(index, s_Tips.Length)];

        public static string Warning(int index) => s_Warnings[Wrap(index, s_Warnings.Length)];

        /// <summary>
        /// The card shown in slot <paramref name="slot"/> of a loading screen that started at <paramref name="seed"/>:
        /// even slots are tips, odd slots are warnings, and each list walks on from the seed so a long load never
        /// repeats a line before the list runs out.
        /// </summary>
        public static string Card(int seed, int slot, out bool isWarning)
        {
            isWarning = Wrap(slot, 2) == 1;
            var step = slot / 2;
            return isWarning ? Warning(seed + step) : Tip(seed + step);
        }

        static int Wrap(int value, int length)
        {
            var result = value % length;
            return result < 0 ? result + length : result;
        }
    }
}
