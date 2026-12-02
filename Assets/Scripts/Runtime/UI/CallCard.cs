using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The phone-call card (AR-5): the caller's poster portrait pops up top right with a little bounce, shakes while
    /// the phone rings, and the subtitle types out under it. Reusable for any later call; portraits live in
    /// <c>Resources/Portraits</c>. Call inside OnGUI after <see cref="UiTheme.Apply"/> and <see cref="UiTheme.BeginScaled"/>.
    /// </summary>
    public static class CallCard
    {
        const float k_Size = 190f;
        const float k_Margin = 18f;
        const float k_Top = 90f;
        const float k_TextWidth = 340f;
        const float k_PopSeconds = 0.35f;

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> s_Portraits = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static GUIStyle s_Name;
        static GUIStyle s_Line;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Portraits.Clear();
            s_Name = null;
            s_Line = null;
        }

        /// <summary>The portrait texture from <c>Resources/Portraits/&lt;name&gt;</c>, or null.</summary>
        public static Texture2D Portrait(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (!s_Portraits.TryGetValue(name, out var texture))
            {
                texture = Resources.Load<Texture2D>("Portraits/" + name);
                s_Portraits[name] = texture;
            }

            return texture;
        }

        /// <param name="portrait">Resource name of the portrait.</param>
        /// <param name="caller">Name under the portrait.</param>
        /// <param name="line">The current subtitle, or null while ringing.</param>
        /// <param name="lineProgress">0 to 1 through the line, for the typing effect.</param>
        /// <param name="ringing">True while the phone rings; the card shakes.</param>
        /// <param name="secondsIn">Seconds since the call started, for the pop-in.</param>
        public static void Draw(string portrait, string caller, string line, float lineProgress, bool ringing, float secondsIn)
        {
            s_Name ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Clip };
            s_Line ??= new GUIStyle(UiTheme.Body) { alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 16, richText = false };

            var pop = Mathf.Clamp01(secondsIn / k_PopSeconds);
            var scale = 1f + Mathf.Sin(pop * Mathf.PI) * 0.12f;
            var size = k_Size * Mathf.SmoothStep(0f, 1f, pop) * scale;
            var shake = ringing ? Mathf.Sin(Time.unscaledTime * 55f) * 4f : 0f;
            var rect = new Rect(UiTheme.Width - k_Margin - (k_Size + size) * 0.5f + shake, k_Top + (k_Size - size) * 0.5f, size, size);

            var texture = Portrait(portrait);
            if (texture != null)
            {
                // A soft shadow keeps the poster readable on a bright sky.
                var previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.35f * previous.a);
                GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 6f, rect.width, rect.height), Texture2D.whiteTexture);
                GUI.color = previous;
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                UiTheme.Panel(rect);
            }

            if (pop < 1f)
            {
                return;
            }

            // One poster box, clamped to the screen, so the text wraps at any width. The status line changes once the lines start.
            var boxWidth = Mathf.Min(k_TextWidth + 24f, UiTheme.Width - 2f * k_Margin);
            var boxX = UiTheme.Width - k_Margin - boxWidth;
            var inner = boxWidth - 24f;
            var status = ringing ? $"{caller} is calling…" : string.IsNullOrEmpty(line) ? caller : $"{caller} says:";
            var shown = string.IsNullOrEmpty(line) ? 0 : Mathf.Clamp(Mathf.CeilToInt(line.Length * Mathf.Clamp01(lineProgress * 2.5f)), 0, line.Length);
            // Height from the full line so the box does not grow while the text types out.
            var lineHeight = string.IsNullOrEmpty(line) ? 0f : s_Line.CalcHeight(new GUIContent(line), inner);
            var boxY = k_Top + k_Size + 8f;
            UiTheme.Panel(new Rect(boxX, boxY, boxWidth, 34f + lineHeight + 8f));
            GUI.Label(new Rect(boxX + 12f, boxY + 6f, inner, 24f), status, s_Name);
            if (shown > 0)
            {
                GUI.Label(new Rect(boxX + 12f, boxY + 34f, inner, lineHeight), line.Substring(0, shown), s_Line);
            }
        }
    }
}
