using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The big poster-style prompt at the ring when the host can start the show (POL-35). Local only, drawn instead of the
    /// small <see cref="InteractPrompt"/> line. Call inside OnGUI after <see cref="UiTheme.Apply"/> and <see cref="UiTheme.BeginScaled"/>.
    /// </summary>
    public static class StartShowPoster
    {
        static GUIStyle s_Big;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Big = null;

        public static void Draw(string title, string key, string verb)
        {
            s_Big ??= new GUIStyle(UiTheme.Logo) { fontSize = 46, alignment = TextAnchor.MiddleCenter };

            var pulse = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 4f);
            var width = 560f * pulse;
            var rect = new Rect((UiTheme.Width - width) * 0.5f, UiTheme.Height * 0.5f + 40f, width, 120f);
            var previous = GUI.color;

            // Poster: yellow frame around a red card, cream key line underneath.
            GUI.color = UiTheme.PrintYellow;
            GUI.DrawTexture(new Rect(rect.x - 5f, rect.y - 5f, rect.width + 10f, rect.height + 10f), Texture2D.whiteTexture);
            GUI.color = UiTheme.PosterRed;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;

            UiTheme.Shadowed(new Rect(rect.x, rect.y + 8f, rect.width, 64f), title.ToUpperInvariant(), s_Big, 3f);
            UiTheme.KeyHints(UiTheme.Width * 0.5f, rect.yMax - 12f, rect.width - 20f, $"{key}: {verb}");
        }
    }
}
