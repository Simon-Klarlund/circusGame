namespace CircusGame.Abilities
{
    /// <summary>Danish lines for the pranks (#73): the lobby setting and why a prank didn't work.</summary>
    public static class PrankTexts
    {
        public const string SettingLabel = "Numre (pranks)";

        public static string ModeName(PrankMode mode)
        {
            switch (mode)
            {
                case PrankMode.Off:
                    return "Fra";
                case PrankMode.Always:
                    return "Altid, også i showet";
                default:
                    return "Ikke under shows";
            }
        }

        /// <summary>The line the user sees when a prank is blocked; empty for <see cref="PrankBlock.None"/>.</summary>
        public static string BlockedLine(PrankBlock block)
        {
            switch (block)
            {
                case PrankBlock.TurnedOff:
                    return "Værten har slået numre fra.";
                case PrankBlock.ShowRunning:
                    return "Ingen numre under showet. Værten kan ændre det i menuen (Esc).";
                case PrankBlock.NoTarget:
                    return $"Ingen at lave numre med. Kig på en anden spiller inden for {PrankTuning.Range:0} m.";
                default:
                    return string.Empty;
            }
        }

        /// <summary>"Spiller 1 giver gummiben til Spiller 2!", with "Du" and "dig" for the local player.</summary>
        public static string LandedLine(string user, string useText, string target) => $"{user} {useText} {target}!";
    }
}
