using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The poster treatment over the live game shot behind the main menu and the lobby (CH-2, MM-1): the circus at dusk
    /// stays fully visible, shaded only behind the menu column and at the edges, with a faint sunburst behind the logo,
    /// a touch of halftone in one corner, paper grain, swaying bunting along the top and a velvet band at the bottom. Call inside OnGUI after <see cref="UiTheme.BeginScaled"/>.
    /// </summary>
    static class MenuBackdrop
    {
        static Texture2D s_SideShade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_SideShade = s_Vignette = null;
            s_LastLogoDraw = -10f;
        }

        /// <summary>Draws the backdrop over the whole virtual screen. <paramref name="cover"/> 0..1 darkens it more (lobby).</summary>
        public static void Draw(float width, float height, float cover)
        {
            var previous = GUI.color;
            var time = Time.unscaledTime;

            // MM-1: the live shot of the circus at dusk is the star, so only a light even dim and a soft shade behind the
            // menu column on the left, plus a vignette, instead of a halftone blanket over everything.
            GUI.color = new Color(0.05f, 0.03f, 0.02f, Mathf.Lerp(0.06f, 0.5f, cover));
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(0.06f, 0.03f, 0.02f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Mathf.Max(520f, width * 0.46f), height), SideShade);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Vignette);

            // A warm sunburst glows faintly behind the logo corner.
            var burstCenter = new Vector2(Mathf.Min(360f, width * 0.24f), height * 0.2f);
            var burst = height * 1.3f;
            var matrix = LoadingPosterArt.PushTransform(burstCenter, time * 2f);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.05f);
            GUI.DrawTexture(new Rect(burstCenter.x - burst * 0.5f, burstCenter.y - burst * 0.5f, burst, burst), LoadingPosterArt.Sunburst);
            GUI.matrix = matrix;

            // Halftone only as a faint print texture in the top-left corner, and paper grain.
            GUI.color = new Color(UiTheme.Ink.r, UiTheme.Ink.g, UiTheme.Ink.b, 0.12f);
            GUI.DrawTexture(new Rect(0f, 0f, width * 0.45f, height * 0.45f), LoadingPosterArt.Halftone, ScaleMode.StretchToFill);
            GUI.color = new Color(1f, 1f, 1f, 0.035f);
            var grain = LoadingPosterArt.Grain;
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, width, height), grain, new Rect(0f, 0f, width / grain.width, height / grain.height));

            // Bunting along the top edge, swaying a little, in the style lock's red, cream and gold.
            DrawBunting(width, time);

            // A thin velvet band at the bottom with a gold rule.
            GUI.color = new Color(k_Velvet.r, k_Velvet.g, k_Velvet.b, 0.92f);
            GUI.DrawTexture(new Rect(0f, height - 6f, width, 6f), Texture2D.whiteTexture);
            GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, 0.7f);
            GUI.DrawTexture(new Rect(0f, height - 8f, width, 1.5f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static readonly Color k_Velvet = new Color(0.52f, 0.07f, 0.08f);
        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Cream = new Color(0.93f, 0.86f, 0.72f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);

        static void DrawBunting(float width, float time)
        {
            const float sag = 26f;
            const float spacing = 36f;
            const int ropeSegments = 12;
            var colors = new[] { k_Red, k_Cream, k_Gold };
            var swags = Mathf.Max(2, Mathf.RoundToInt(width / 380f));
            var swagWidth = (width + 40f) / swags;
            var rope = new Color(0.1f, 0.07f, 0.05f, 0.85f);
            var flagIndex = 0;
            for (var s = 0; s < swags; s++)
            {
                var x0 = -20f + s * swagWidth;
                var last = new Vector2(x0, -4f);
                for (var k = 1; k <= ropeSegments; k++)
                {
                    var f = (float)k / ropeSegments;
                    var point = new Vector2(x0 + swagWidth * f, -4f + sag * 4f * f * (1f - f));
                    LoadingPosterArt.Line(last, point, 2f, rope);
                    last = point;
                }

                var flags = Mathf.Max(1, Mathf.FloorToInt(swagWidth / spacing));
                for (var i = 0; i < flags; i++, flagIndex++)
                {
                    var f = (i + 0.5f) / flags;
                    var top = new Vector2(x0 + swagWidth * f, -4f + sag * 4f * f * (1f - f));
                    var c = colors[flagIndex % colors.Length];
                    var previous = LoadingPosterArt.PushTransform(top, Mathf.Sin(time * 1.6f + flagIndex * 0.7f) * 5f);
                    GUI.color = new Color(0f, 0f, 0f, 0.3f);
                    GUI.DrawTexture(new Rect(top.x - 9f, top.y + 3f, 22f, 26f), LoadingPosterArt.Pennant);
                    GUI.color = new Color(c.r, c.g, c.b, 0.96f);
                    GUI.DrawTexture(new Rect(top.x - 11f, top.y, 22f, 26f), LoadingPosterArt.Pennant);
                    GUI.matrix = previous;
                }
            }
        }

        static Texture2D s_Vignette;

        /// <summary>The soft edge vignette, shared with the loading screen.</summary>
        public static Texture2D EdgeVignette => Vignette;

        static Texture2D Vignette
        {
            get
            {
                if (s_Vignette != null)
                {
                    return s_Vignette;
                }

                const int size = 128;
                s_Vignette = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave,
                };

                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var dx = (x / (size - 1f) - 0.5f) * 2f;
                        var dy = (y / (size - 1f) - 0.5f) * 2f;
                        var d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                        s_Vignette.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1.45f, d))));
                    }
                }

                s_Vignette.Apply(false, true);
                return s_Vignette;
            }
        }

        /// <summary>The logo with a red offset print shadow, and the tagline under it, left aligned at x.</summary>
        public static float DrawLogo(float x, float y, float width, string tagline)
        {
            // POL-9: the logo stamps in (drops a little and its red shadow slides out) whenever a menu opens, and a
            // yellow star ornament sways at its end.
            var now = Time.unscaledTime;
            if (now - s_LastLogoDraw > 0.3f)
            {
                s_LogoIntroStart = now;
            }

            s_LastLogoDraw = now;
            var t = Mathf.Clamp01((now - s_LogoIntroStart) / k_LogoIntroSeconds);
            var eased = 1f - (1f - t) * (1f - t) * (1f - t);
            const string title = "Circus & Cigarettes";

            var previous = GUI.color;
            var style = LogoStyle;
            var logo = new Rect(x, y - (1f - eased) * 24f, width, 70f);
            var shadow = 4f * eased;
            GUI.color = new Color(UiTheme.PosterRed.r, UiTheme.PosterRed.g, UiTheme.PosterRed.b, previous.a * t);
            GUI.Label(new Rect(logo.x + shadow, logo.y + shadow, logo.width, logo.height), title, style);
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * t);
            GUI.Label(logo, title, style);

            var star = UiTheme.Assets != null ? UiTheme.Assets.Star : null;
            var textWidth = style.CalcSize(new GUIContent(title)).x;
            if (star != null && textWidth + 44f < width)
            {
                var size = 30f * eased;
                var centre = new Vector2(logo.x + textWidth + 26f, logo.center.y - 14f);
                var matrix = GUI.matrix;
                LoadingPosterArt.PushTransform(centre, Mathf.Sin(now * 1.3f) * 12f);
                GUI.color = new Color(UiTheme.PrintYellow.r, UiTheme.PrintYellow.g, UiTheme.PrintYellow.b, previous.a * t);
                GUI.DrawTexture(new Rect(centre.x - size * 0.5f, centre.y - size * 0.5f, size, size), star, ScaleMode.ScaleToFit);
                GUI.matrix = matrix;
            }

            GUI.color = previous;
            UiTheme.Shadowed(new Rect(x + 2f, y + 66f, width, 24f), tagline, TaglineStyle, 1f);
            return y + 70f + 24f;
        }

        const float k_LogoIntroSeconds = 0.5f;
        static float s_LastLogoDraw = -10f;
        static float s_LogoIntroStart;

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
