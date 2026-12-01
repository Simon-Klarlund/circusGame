namespace CircusGame.Abilities
{
    /// <summary>Player-facing lines (English, CH-1) for the pranks (#73): the lobby setting and why a prank didn't work.</summary>
    public static class PrankTexts
    {
        public const string SettingLabel = "Pranks";

        public static string ModeName(PrankMode mode)
        {
            switch (mode)
            {
                case PrankMode.Off:
                    return "Off";
                case PrankMode.Always:
                    return "Always, even in the show";
                default:
                    return "Not during shows";
            }
        }

        /// <summary>The line the user sees when a prank is blocked; empty for <see cref="PrankBlock.None"/>.</summary>
        public static string BlockedLine(PrankBlock block)
        {
            switch (block)
            {
                case PrankBlock.TurnedOff:
                    return "The host has turned pranks off.";
                case PrankBlock.ShowRunning:
                    return "No pranks during the show. The host can change that in the menu (Esc).";
                case PrankBlock.NoTarget:
                    return $"Nobody to prank. Look at another player within {PrankTuning.Range:0} m.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>"Player 1 pranked Player 2: Jelly legs!", with "You" and "you" for the local player (no verb to conjugate).</summary>
        public static string LandedLine(string user, string prankName, string target) => $"{user} pranked {target}: {prankName}!";
    }
}
