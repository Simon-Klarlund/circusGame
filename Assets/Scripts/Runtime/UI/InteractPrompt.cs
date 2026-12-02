using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The one look for "what can I do here" (UI-9, CH-8): a small key chip and a short verb just under the
    /// crosshair, like "[E] Pick up", with an optional tiny name above it and a dim detail line below. No box.
    /// Every system that shows an interact prompt draws it through <see cref="Draw"/>, so prompts look the same
    /// everywhere and stack instead of overlapping when two show at once.
    /// Call inside OnGUI after <see cref="UiTheme.Apply"/> and <see cref="UiTheme.BeginScaled"/>.
    /// </summary>
    public static class InteractPrompt
    {
        const float k_FirstRowOffset = 30f;
        const float k_MaxWidth = 560f;

        static int s_Frame = -1;
        static EventType s_Event;
        static float s_NextY;
        static int s_BestNow = int.MinValue;
        static int s_BestBefore = int.MinValue;
        static GUIStyle s_Title;
        static GUIStyle s_Detail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Frame = -1;
            s_BestNow = int.MinValue;
            s_BestBefore = int.MinValue;
            s_Title = null;
            s_Detail = null;
        }

        /// <summary>
        /// Draws a prompt. <paramref name="prompt"/> uses the house format "E: Take the ladder", "Hold E: Hold the
        /// ladder", "[E] Pick up" or several joined with " · ". A trailing "(...)" becomes the detail line. Text with
        /// no key is drawn as a dim hint. <paramref name="title"/> names what is looked at (optional).
        /// <paramref name="progress"/> from 0 to 1 draws a thin hold bar under the verb (negative = none).
        /// <paramref name="priority"/>: one prompt per spot (#343). A prompt is skipped when another system drew one with a
        /// higher priority in the previous event (OnGUI order between systems is not fixed, so the winner is one event late);
        /// equal priorities still stack.
        /// </summary>
        public static void Draw(string prompt, string title = null, float progress = -1f, int priority = 0)
        {
            if (string.IsNullOrEmpty(prompt) && string.IsNullOrEmpty(title))
            {
                return;
            }

            // World prompts must not show through the phone or the wardrobe (#391); the rolling table has its own hints.
            if (UiMenus.AnyOpen && !UiMenus.RollingActive)
            {
                return;
            }

            s_Title ??= UiTheme.HudStyle(11, new Color(UiTheme.Tobacco.r, UiTheme.Tobacco.g, UiTheme.Tobacco.b, 0.95f), TextAnchor.MiddleCenter, true);
            s_Detail ??= UiTheme.HudStyle(11, new Color(UiTheme.Paper.r, UiTheme.Paper.g, UiTheme.Paper.b, 0.75f), TextAnchor.UpperCenter, false);

            // OnGUI runs once per event for every component; restart the stack for each new frame and event.
            var current = Event.current != null ? Event.current.type : EventType.Repaint;
            if (s_Frame != Time.frameCount || s_Event != current)
            {
                s_Frame = Time.frameCount;
                s_Event = current;
                s_NextY = UiTheme.Height * 0.5f + k_FirstRowOffset;
                s_BestBefore = s_BestNow;
                s_BestNow = int.MinValue;
            }

            s_BestNow = Mathf.Max(s_BestNow, priority);
            if (priority < s_BestBefore)
            {
                return;
            }

            var centerX = UiTheme.Width * 0.5f;
            var maxWidth = Mathf.Min(k_MaxWidth, UiTheme.Width - 40f);
            var y = s_NextY;

            Split(prompt, out var main, out var detail);

            // A soft dark glow behind the text keeps it readable on bright sky or sand without a hard box.
            var glowHeight = 30f + (string.IsNullOrEmpty(title) ? 0f : 14f) + (string.IsNullOrEmpty(detail) ? 0f : 16f);
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.35f * previous.a);
            GUI.DrawTexture(new Rect(centerX - 170f, y - 10f, 340f, glowHeight + 20f), UiTheme.SoftDot);
            GUI.color = previous;

            if (!string.IsNullOrEmpty(title))
            {
                UiTheme.Shadowed(new Rect(centerX - maxWidth * 0.5f, y, maxWidth, 14f), title.ToUpperInvariant(), s_Title, 1f);
                y += 15f;
            }

            if (!string.IsNullOrEmpty(main))
            {
                if (HasKey(main))
                {
                    // KeyHints lays its rows out upwards from the bottom we give it; one row is 24 px.
                    var rows = UiTheme.KeyHintRows(maxWidth, main);
                    UiTheme.KeyHints(centerX, y + rows * 24f, maxWidth, main);
                    y += rows * 24f;
                }
                else
                {
                    UiTheme.Shadowed(new Rect(centerX - maxWidth * 0.5f, y, maxWidth, 22f), main, s_Detail, 1f);
                    y += 20f;
                }
            }

            if (progress >= 0f)
            {
                UiTheme.Bar(new Rect(centerX - 60f, y + 3f, 120f, 5f), Mathf.Clamp01(progress), UiTheme.PrintYellow);
                y += 11f;
            }

            if (!string.IsNullOrEmpty(detail))
            {
                UiTheme.Shadowed(new Rect(centerX - maxWidth * 0.5f, y, maxWidth, 16f), detail, s_Detail, 1f);
                y += 16f;
            }

            s_NextY = y + 8f;
        }

        /// <summary>True when the prompt has at least one "key: action" part.</summary>
        public static bool HasKey(string prompt)
        {
            if (string.IsNullOrEmpty(prompt))
            {
                return false;
            }

            var colon = prompt.IndexOf(": ", System.StringComparison.Ordinal);
            return colon > 0 && colon <= 14;
        }

        /// <summary>
        /// Turns "[E] Pick up (quality 50)" into main "E: Pick up" and detail "quality 50". Public so it can be
        /// checked in tests and reused by HUDs that only want the short form.
        /// </summary>
        public static void Split(string prompt, out string main, out string detail)
        {
            main = prompt ?? string.Empty;
            detail = null;
            if (main.Length == 0)
            {
                return;
            }

            main = main.Replace("<color=#F2C14E>", string.Empty).Replace("</color>", string.Empty);
            main = NormaliseBrackets(main);

            // Only a single-part prompt gives its trailing parenthesis to the detail line; with " · " parts the
            // brackets belong to their part.
            if (!main.Contains(" · ") && main.EndsWith(")"))
            {
                var open = main.LastIndexOf(" (", System.StringComparison.Ordinal);
                if (open > 0)
                {
                    detail = main.Substring(open + 2, main.Length - open - 3);
                    main = main.Substring(0, open);
                }
            }
        }

        // "[E] verb" and "[Hold E] verb" become "E: verb", the format KeyHints understands.
        static string NormaliseBrackets(string text)
        {
            var parts = text.Split(new[] { " · " }, System.StringSplitOptions.None);
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i].TrimStart();
                if (part.StartsWith("["))
                {
                    var close = part.IndexOf(']');
                    if (close > 1 && close <= 12)
                    {
                        parts[i] = part.Substring(1, close - 1) + ": " + part.Substring(close + 1).TrimStart();
                    }
                }

                // "E: knock" reads as a game prompt only with a capital verb: "E: Knock".
                var colon = parts[i].IndexOf(": ", System.StringComparison.Ordinal);
                if (colon > 0 && colon <= 14 && colon + 2 < parts[i].Length && char.IsLower(parts[i][colon + 2]))
                {
                    parts[i] = parts[i].Substring(0, colon + 2) + char.ToUpperInvariant(parts[i][colon + 2]) + parts[i].Substring(colon + 3);
                }
            }

            return string.Join(" · ", parts);
        }
    }
}
