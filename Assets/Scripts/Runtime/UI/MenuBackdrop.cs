using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The poster treatment over the live game shot behind the main menu and the lobby (CH-2): the scene stays
    /// visible like a photo, darkened towards the left where the menu column sits, with a slow sunburst behind the
    /// logo, halftone print edges, paper grain and red print bands. Call inside OnGUI after <see cref="UiTheme.BeginScaled"/>.
    /// </summary>
    static class MenuBackdrop
    {
        static Texture2D s_SideShade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_SideShade = null;

        /// <summary>Draws the backdrop over the whole virtual screen. <paramref name="cover"/> 0..1 darkens it more (lobby).</summary>
        public static void Draw(float width, float height, float cover)
        {
            var previous = GUI.color;
            var time = Time.unscaledTime;

            // An even dim, plus a shade from the left edge so the menu column reads over any shot.
            GUI.color = new Color(0.05f, 0.035f, 0.025f, Mathf.Lerp(0.18f, 0.55f, cover));
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.85f);
            GUI.DrawTexture(new Rect(0f, 0f, width * 0.62f, height), SideShade);

            // The sunburst turns slowly behind the logo corner.
            var burstCenter = new Vector2(width * 0.2f, height * 0.18f);
            var burst = height * 1.6f;
            var matrix = LoadingPosterArt.PushTransform(burstCenter, time * 2.5f);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.07f);
            GUI.DrawTexture(new Rect(burstCenter.x - burst * 0.5f, burstCenter.y - burst * 0.5f, burst, burst), LoadingPosterArt.Sunburst);
            GUI.matrix = matrix;

            // Print look: halftone edges and grain.
            GUI.color = new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), LoadingPosterArt.Halftone, ScaleMode.StretchToFill);
            GUI.color = new Color(1f, 1f, 1f, 0.05f);
            var grain = LoadingPosterArt.Grain;
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, width, height), grain, new Rect(0f, 0f, width / grain.width, height / grain.height));

            // Red print bands top and bottom, with a thin yellow rule inside.
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, 0.95f);
            GUI.DrawTexture(new Rect(0f, 0f, width, 8f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, height - 8f, width, 8f), Texture2D.whiteTexture);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.8f);
            GUI.DrawTexture(new Rect(0f, 11f, width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, height - 13f, width, 2f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>The logo with a red offset print shadow, and the tagline under it, left aligned at x.</summary>
        public static float DrawLogo(float x, float y, float width, string tagline)
        {
            var previous = GUI.color;
            var style = LogoStyle;
            var logo = new Rect(x, y, width, 70f);
            GUI.color = UiTheme.PosterRed;
            GUI.Label(new Rect(logo.x + 4f, logo.y + 4f, logo.width, logo.height), "Circus & Cigarettes", style);
            GUI.color = previous;
            GUI.Label(logo, "Circus & Cigarettes", style);
            UiTheme.Shadowed(new Rect(x + 2f, logo.yMax - 4f, width, 24f), tagline, TaglineStyle, 1f);
            return logo.yMax + 24f;
        }

        static GUIStyle s_LogoStyle;
        static GUIStyle s_TaglineStyle;

        static GUIStyle LogoStyle => s_LogoStyle ??= new GUIStyle(UiTheme.Logo) { alignment = TextAnchor.MiddleLeft, fontSize = 52 };

        static GUIStyle TaglineStyle => s_TaglineStyle ??= new GUIStyle(UiTheme.Center) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Italic };

        static Texture2D SideShade
        {
            get
            {
                if (s_SideShade != null)
                {
                    return s_SideShade;
                }

                const int size = 128;
                s_SideShade = new Texture2D(size, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave,
                };

                for (var x = 0; x < size; x++)
                {
                    var t = x / (size - 1f);
                    s_SideShade.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, t)));
                }

                s_SideShade.Apply(false, true);
                return s_SideShade;
            }
        }
    }
}
