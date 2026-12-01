using System.Text;

namespace CircusGame.UI
{
    /// <summary>
    /// The player name asked for on first launch (ST-6): trimmed, at most <see cref="MaxLength"/> characters, no
    /// control characters and no angle brackets (IMGUI rich text would read them as tags). An empty result means "no
    /// name", and the game falls back to "Player N". The host runs every name it receives through <see cref="Clean"/> too.
    /// </summary>
    public static class PlayerNameRules
    {
        public const int MaxLength = 16;

        /// <summary>The name as it will be shown, or an empty string when nothing usable is left.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(MaxLength);
            var lastWasSpace = true;
            foreach (var c in name)
            {
                if (char.IsControl(c) || c == '<' || c == '>')
                {
                    continue;
                }

                var space = char.IsWhiteSpace(c);
                if (space && lastWasSpace)
                {
                    continue;
                }

                builder.Append(space ? ' ' : c);
                lastWasSpace = space;
                if (builder.Length >= MaxLength)
                {
                    break;
                }
            }

            return builder.ToString().Trim();
        }

        /// <summary>True when <paramref name="name"/> has something left after <see cref="Clean"/>.</summary>
        public static bool IsUsable(string name) => Clean(name).Length > 0;
    }
}
