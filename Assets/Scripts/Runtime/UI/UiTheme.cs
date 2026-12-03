using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// One shared look for every IMGUI screen (art direction AD1: all 2D in circus poster style). Call
    /// <see cref="Apply"/> at the top of an <c>OnGUI</c>, before creating any <see cref="GUIStyle"/> from
    /// <c>GUI.skin</c>, and the panels, buttons, text fields and fonts follow the theme. Everything is built in code
    /// (rounded panel textures) or loaded from <see cref="UiThemeAssets"/>, so no scene or prefab needs editing.
    /// Swap this for uGUI/UI Toolkit when the real UI is designed; the palette stays.
    /// </summary>
    public static class UiTheme
    {
        // Poster palette (direction C) mixed with the Braila palette (direction A), see docs/art-direction.md.
        public static readonly Color Ink = Hex(0x1A1A1A);
        public static readonly Color Paper = Hex(0xF3E9D2);
        public static readonly Color PosterRed = Hex(0xE23D28);
        public static readonly Color PrintYellow = Hex(0xF2C14E);
        public static readonly Color Cobalt = Hex(0x1C4E80);
        public static readonly Color PrintGreen = Hex(0x3F7D58);
        public static readonly Color Tobacco = Hex(0xD9A441);
        public static readonly Color Rust = Hex(0xA4502A);
        public static readonly Color SmokeBlue = Hex(0x7C8C99);

        /// <summary>Text colour for dirty money and warnings (light enough to read on the dark panels).</summary>
        public static readonly Color DirtyMoney = new Color(0.96f, 0.56f, 0.45f);

        /// <summary>Text colour for clean money and good news.</summary>
        public static readonly Color CleanMoney = new Color(0.62f, 0.88f, 0.60f);

        static readonly Color k_PanelFill = new Color(0.09f, 0.08f, 0.07f, 0.88f);

        static UiThemeAssets s_Assets;
        static bool s_AssetsLoaded;
        static GUISkin s_Skin;
        static GUIStyle s_Logo;
        static GUIStyle s_Title;
        static GUIStyle s_Heading;
        static GUIStyle s_PanelShadow;
        static GUIStyle s_Body;
        static GUIStyle s_Small;
        static GUIStyle s_Hint;
        static GUIStyle s_Center;
        static Texture2D s_SoftDot;
        static Texture2D s_KeyChip;
        static Texture2D s_CheckOff;
        static Texture2D s_CheckOn;
        static GUIStyle s_ToggleLabel;
        static GUIStyle s_KeyStyle;
        static GUIStyle s_KeyActionStyle;
        static AudioSource s_Audio;
        static Rect s_HoverRect;
        static readonly string[] k_HintSeparator = { " · " };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Assets = null;
            s_HoverRect = default;
            s_AssetsLoaded = false;
            s_Skin = null;
            s_PanelShadow = null;
            s_Logo = s_Title = s_Heading = s_Body = s_Small = s_Hint = s_Center = null;
            s_Hud = null;
            s_SoftDot = null;
            s_KeyChip = null;
            s_CheckOff = s_CheckOn = null;
            s_ToggleLabel = null;
            s_KeyStyle = s_KeyActionStyle = null;
            s_Audio = null;
        }

        public static UiThemeAssets Assets
        {
            get
            {
                if (!s_AssetsLoaded)
                {
                    s_AssetsLoaded = true;
                    s_Assets = Resources.Load<UiThemeAssets>(UiThemeAssets.ResourcePath);
                    if (s_Assets == null)
                    {
                        Debug.LogWarning($"UI theme assets not found at Resources/{UiThemeAssets.ResourcePath}; using Unity's default font.");
                    }
                }

                return s_Assets;
            }
        }

        static Font BodyFont => Assets != null ? Assets.BodyFont : null;
        static Font HeadingFont => Assets != null && Assets.HeadingFont != null ? Assets.HeadingFont : BodyFont;
        static Font TitleFont => Assets != null && Assets.TitleFont != null ? Assets.TitleFont : HeadingFont;
        static Font LogoFont => Assets != null && Assets.LogoFont != null ? Assets.LogoFont : TitleFont;

        /// <summary>Virtual screen width after <see cref="BeginScaled"/> (720 px tall reference).</summary>
        public static float Width { get; private set; } = 1280f;

        /// <summary>Virtual screen height after <see cref="BeginScaled"/>.</summary>
        public static float Height { get; private set; } = 720f;

        /// <summary>
        /// The factor from the 720 px tall reference to real pixels, including the player's UI scale setting
        /// (UI-11). It goes below 1 too, so a small window shrinks the HUD instead of letting panels overlap; the
        /// floor keeps text readable.
        /// </summary>
        public static float ScaleFactor => Mathf.Max(0.5f, Screen.height / 720f * GameSettings.UiScale);

        /// <summary>
        /// Scales the rest of this OnGUI call to a 720 px tall reference like the show HUD and menus, so every panel
        /// keeps the same size relative to the screen on 720p, 1080p and 4K, in a window or fullscreen. Lay out with
        /// <see cref="Width"/> and <see cref="Height"/> instead of Screen.width/height. Returns the scale used.
        /// </summary>
        public static float BeginScaled()
        {
            var scale = ScaleFactor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Width = Screen.width / scale;
            Height = Screen.height / scale;
            if (s_Hud == null || s_HudWidth != Width || s_HudHeight != Height)
            {
                s_Hud = HudLayout.Compute(Width, Height);
                s_HudWidth = Width;
                s_HudHeight = Height;
            }

            return scale;
        }

        static HudLayout s_Hud;
        static float s_HudWidth;
        static float s_HudHeight;

        /// <summary>
        /// The zones every in-game HUD piece draws inside (#475), for the size <see cref="BeginScaled"/> last set. Call
        /// <see cref="BeginScaled"/> first in the same OnGUI.
        /// </summary>
        public static HudLayout Hud => s_Hud ??= HudLayout.Compute(Width, Height);

        /// <summary>
        /// A rounded square for hotbar and inventory slots: dark ink with a thin paper edge, or a yellow edge when
        /// <paramref name="selected"/>. Each call makes a new texture, so cache it.
        /// </summary>
        public static Texture2D SlotTexture(bool selected) =>
            RoundedTexture(new Color(0.08f, 0.07f, 0.06f, 0.72f), selected ? PrintYellow : new Color(Paper.r, Paper.g, Paper.b, 0.35f), selected ? 3 : 2, 8);

        /// <summary>A label style in the house fonts for HUD code that needs its own size or colour.</summary>
        public static GUIStyle HudStyle(int size, Color color, TextAnchor alignment, bool heading = false) =>
            MakeStyle(heading ? HeadingFont : BodyFont, size, color, alignment, false);

        /// <summary>Uses the circus skin for the rest of this OnGUI call. Only valid inside OnGUI.</summary>
        public static void Apply()
        {
            if (s_Skin == null)
            {
                s_Skin = BuildSkin(GUI.skin);
            }

            GUI.skin = s_Skin;
        }

        /// <summary>Big poster lettering for the logo (Rye). Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Logo => s_Logo ??= MakeStyle(LogoFont, 44, PrintYellow, TextAnchor.MiddleCenter, false);

        /// <summary>Slab heading for boards and panels (Alfa Slab One). Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Title => s_Title ??= MakeStyle(TitleFont, 24, PrintYellow, TextAnchor.MiddleCenter, true);

        /// <summary>Condensed heading for panel titles (Oswald). Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Heading => s_Heading ??= MakeStyle(HeadingFont, 17, PrintYellow, TextAnchor.MiddleLeft, true);

        /// <summary>Body text that wraps. Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Body => s_Body ??= MakeStyle(BodyFont, 14, Paper, TextAnchor.UpperLeft, true);

        /// <summary>Small wrapping text for descriptions. Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Small => s_Small ??= MakeStyle(BodyFont, 12, new Color(Paper.r, Paper.g, Paper.b, 0.8f), TextAnchor.UpperLeft, true);

        /// <summary>Muted hint text (controls, tips). Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Hint => s_Hint ??= MakeStyle(BodyFont, 12, new Color(0.85f, 0.80f, 0.70f, 0.85f), TextAnchor.MiddleLeft, true);

        /// <summary>Centred body text. Call after <see cref="Apply"/>.</summary>
        public static GUIStyle Center => s_Center ??= MakeStyle(BodyFont, 15, Paper, TextAnchor.MiddleCenter, true);

        /// <summary>A soft round dot (smoke puffs, glows). White, so tint it with GUI.color.</summary>
        public static Texture2D SoftDot => s_SoftDot != null ? s_SoftDot : (s_SoftDot = MakeSoftDot(64));

        /// <summary>Draws a themed panel (dark card with a tobacco-yellow edge).</summary>
        public static void Panel(Rect rect)
        {
            // Poster print look (#475): a hard offset shadow, the dark card, a thin inner rule and a poster-red top strip.
            if (Event.current.type == EventType.Repaint)
            {
                s_PanelShadow ??= new GUIStyle
                {
                    normal = { background = RoundedTexture(new Color(0f, 0f, 0f, 0.5f), new Color(0f, 0f, 0f, 0f), 0, 8) },
                    border = new RectOffset(10, 10, 10, 10),
                };
                s_PanelShadow.Draw(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), false, false, false, false);
            }

            GUI.Box(rect, GUIContent.none);
            var previous = GUI.color;
            GUI.color = new Color(PrintYellow.r, PrintYellow.g, PrintYellow.b, 0.25f * previous.a);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 5f, rect.width - 10f, 1f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.yMax - 6f, rect.width - 10f, 1f), Texture2D.whiteTexture);
            GUI.color = new Color(PosterRed.r, PosterRed.g, PosterRed.b, previous.a);
            GUI.DrawTexture(new Rect(rect.x + 12f, rect.y + 1f, Mathf.Min(48f, rect.width - 24f), 3f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>A label with a drop shadow, readable over the 3D world.</summary>
        public static void Shadowed(Rect rect, string text, GUIStyle style, float offset = 2f)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f * previous.a);
            GUI.Label(new Rect(rect.x + offset, rect.y + offset, rect.width, rect.height), text, style);
            GUI.color = previous;
            GUI.Label(rect, text, style);
        }

        /// <summary>
        /// A label on its own dark poster card, for text over the 3D world (#348: unreadable on the bright sky). The card is
        /// centred in <paramref name="rect"/>, shrinks to the text and grows downwards when the text wraps. Returns its height.
        /// </summary>
        public static float Backed(Rect rect, string text, GUIStyle style)
        {
            var content = new GUIContent(text);
            var width = Mathf.Min(rect.width, style.CalcSize(content).x + 28f);
            var height = style.CalcHeight(content, width - 20f) + 12f;
            var card = new Rect(rect.center.x - width * 0.5f, rect.y, width, height);
            GUI.Box(card, GUIContent.none);
            GUI.Label(new Rect(card.x + 10f, card.y + 6f, card.width - 20f, card.height - 12f), text, style);
            return height;
        }

        /// <summary>A flat progress bar with a dark track.</summary>
        public static void Bar(Rect rect, float fill, Color color)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f * previous.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(color.r, color.g, color.b, color.a * previous.a);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fill), rect.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>
        /// Draws a control line like "E: brug · Q: posér" as key chips (yellow key, light action text), centred and
        /// wrapped onto more rows when too wide. The rows end at <paramref name="bottom"/>. Returns the height used.
        /// Parts without "key: " are drawn as plain text. Call after <see cref="Apply"/>.
        /// </summary>
        public static float KeyHints(float centerX, float bottom, float maxWidth, string hints)
        {
            if (string.IsNullOrEmpty(hints))
            {
                return 0f;
            }

            s_KeyChip ??= RoundedTexture(PrintYellow, Ink, 1, 4);
            s_KeyStyle ??= new GUIStyle(MakeStyle(HeadingFont, 13, Ink, TextAnchor.MiddleCenter, false)) { padding = new RectOffset(0, 0, 0, 1) };
            s_KeyActionStyle ??= MakeStyle(BodyFont, 13, Paper, TextAnchor.MiddleLeft, false);

            const float rowHeight = 24f;
            const float chipPadding = 10f;
            const float gap = 16f;
            var parts = hints.Split(k_HintSeparator, System.StringSplitOptions.RemoveEmptyEntries);
            var keys = new string[parts.Length];
            var actions = new string[parts.Length];
            var widths = new float[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                var part = parts[i].Trim();
                var colon = part.IndexOf(": ", System.StringComparison.Ordinal);
                if (colon > 0 && colon <= 14)
                {
                    keys[i] = part.Substring(0, colon);
                    actions[i] = part.Substring(colon + 2);
                }
                else
                {
                    actions[i] = part;
                }

                var keyWidth = keys[i] != null ? s_KeyStyle.CalcSize(new GUIContent(keys[i])).x + chipPadding + 5f : 0f;
                widths[i] = keyWidth + s_KeyActionStyle.CalcSize(new GUIContent(actions[i])).x;
            }

            // Greedy rows.
            var rowStarts = new System.Collections.Generic.List<int> { 0 };
            var rowWidths = new System.Collections.Generic.List<float> { 0f };
            for (var i = 0; i < parts.Length; i++)
            {
                var row = rowWidths.Count - 1;
                var add = (rowWidths[row] > 0f ? gap : 0f) + widths[i];
                if (rowWidths[row] > 0f && rowWidths[row] + add > maxWidth)
                {
                    rowStarts.Add(i);
                    rowWidths.Add(widths[i]);
                }
                else
                {
                    rowWidths[row] += add;
                }
            }

            var total = rowStarts.Count * rowHeight;
            var previous = GUI.color;
            for (var row = 0; row < rowStarts.Count; row++)
            {
                var end = row + 1 < rowStarts.Count ? rowStarts[row + 1] : parts.Length;
                var x = centerX - rowWidths[row] * 0.5f;
                var y = bottom - total + row * rowHeight;
                for (var i = rowStarts[row]; i < end; i++)
                {
                    if (keys[i] != null)
                    {
                        var keyWidth = s_KeyStyle.CalcSize(new GUIContent(keys[i])).x + chipPadding;
                        var chip = new Rect(x, y + 2f, keyWidth, rowHeight - 4f);
                        GUI.color = new Color(0f, 0f, 0f, 0.5f * previous.a);
                        GUI.DrawTexture(new Rect(chip.x + 1f, chip.y + 2f, chip.width, chip.height), s_KeyChip);
                        GUI.color = previous;
                        GUI.DrawTexture(chip, s_KeyChip);
                        GUI.Label(chip, keys[i], s_KeyStyle);
                        x += keyWidth + 5f;
                    }

                    var actionWidth = s_KeyActionStyle.CalcSize(new GUIContent(actions[i])).x;
                    Shadowed(new Rect(x, y, actionWidth + 4f, rowHeight), actions[i], s_KeyActionStyle, 1f);
                    x += actionWidth + gap;
                }
            }

            GUI.color = previous;
            return total;
        }

        /// <summary>How many rows <see cref="KeyHints"/> will use for these hints at this width.</summary>
        public static int KeyHintRows(float maxWidth, string hints)
        {
            if (string.IsNullOrEmpty(hints))
            {
                return 0;
            }

            s_KeyStyle ??= new GUIStyle(MakeStyle(HeadingFont, 13, Ink, TextAnchor.MiddleCenter, false)) { padding = new RectOffset(0, 0, 0, 1) };
            s_KeyActionStyle ??= MakeStyle(BodyFont, 13, Paper, TextAnchor.MiddleLeft, false);
            const float chipPadding = 10f;
            const float gap = 16f;
            var rows = 1;
            var rowWidth = 0f;
            foreach (var raw in hints.Split(k_HintSeparator, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var part = raw.Trim();
                var colon = part.IndexOf(": ", System.StringComparison.Ordinal);
                var width = 0f;
                if (colon > 0 && colon <= 14)
                {
                    width += s_KeyStyle.CalcSize(new GUIContent(part.Substring(0, colon))).x + chipPadding + 5f;
                    part = part.Substring(colon + 2);
                }

                width += s_KeyActionStyle.CalcSize(new GUIContent(part)).x;
                var add = (rowWidth > 0f ? gap : 0f) + width;
                if (rowWidth > 0f && rowWidth + add > maxWidth)
                {
                    rows++;
                    rowWidth = width;
                }
                else
                {
                    rowWidth += add;
                }
            }

            return rows;
        }

        /// <summary>Draws a row of five rating stars (filled up to <paramref name="filled"/>), centred.</summary>
        public static void Stars(float centerX, float y, int filled, float size)
        {
            var star = Assets != null ? Assets.Star : null;
            var outline = Assets != null ? Assets.StarOutline : null;
            var previous = GUI.color;
            const int count = 5;
            var gap = size * 0.25f;
            var x = centerX - (count * size + (count - 1) * gap) * 0.5f;
            for (var i = 0; i < count; i++)
            {
                var rect = new Rect(x + i * (size + gap), y, size, size);
                var on = i < filled;
                var texture = on ? star : outline;
                if (texture != null)
                {
                    GUI.color = on ? new Color(PrintYellow.r, PrintYellow.g, PrintYellow.b, previous.a)
                        : new Color(Paper.r, Paper.g, Paper.b, 0.45f * previous.a);
                    GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
                }
                else
                {
                    // No icon asset: fall back to round dots.
                    GUI.color = on ? new Color(PrintYellow.r, PrintYellow.g, PrintYellow.b, previous.a)
                        : new Color(0f, 0f, 0f, 0.5f * previous.a);
                    GUI.DrawTexture(rect, SoftDot);
                }
            }

            GUI.color = previous;
        }

        /// <summary>A themed button that also plays the click sound.</summary>
        public static bool Button(string text, params GUILayoutOption[] options)
        {
            var clicked = GUILayout.Button(text, options);
            if (Event.current.type == EventType.Repaint)
            {
                PlayHoverTick(GUILayoutUtility.GetLastRect());
            }

            if (!clicked)
            {
                return false;
            }

            PlayClick();
            return true;
        }

        /// <summary>
        /// A themed checkbox row. Unity's own toggle kept its tiny dark tick on our dark panels, so on and off looked
        /// the same. Callers play their own click when the value changes.
        /// </summary>
        public static bool Toggle(bool value, string text)
        {
            s_ToggleLabel ??= new GUIStyle(Body) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            var rect = GUILayoutUtility.GetRect(new GUIContent(text), s_ToggleLabel, GUILayout.Height(26f), GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                s_CheckOff ??= RoundedTexture(new Color(0.16f, 0.14f, 0.12f, 1f), PrintYellow, 2, 4);
                s_CheckOn ??= RoundedTexture(PrintYellow, Ink, 2, 4);
                var box = new Rect(rect.x, rect.y + (rect.height - 18f) * 0.5f, 18f, 18f);
                GUI.DrawTexture(box, value ? s_CheckOn : s_CheckOff);
                if (value)
                {
                    var previous = GUI.color;
                    GUI.color = Ink;
                    GUI.DrawTexture(new Rect(box.x + 5f, box.y + 5f, 8f, 8f), Texture2D.whiteTexture);
                    GUI.color = previous;
                }

                GUI.Label(new Rect(box.xMax + 8f, rect.y, rect.width - 26f, rect.height), text, s_ToggleLabel);
                PlayHoverTick(rect);
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none) ? !value : value;
        }

        /// <summary>A themed button at a fixed rect that also plays the click sound.</summary>
        public static bool Button(Rect rect, string text)
        {
            var clicked = GUI.Button(rect, text);
            if (Event.current.type == EventType.Repaint)
            {
                PlayHoverTick(rect);
            }

            if (!clicked)
            {
                return false;
            }

            PlayClick();
            return true;
        }

        /// <summary>A soft tick the moment the mouse enters a button (POL-6). Remembers the last hovered rect so it only fires once per entry.</summary>
        static void PlayHoverTick(Rect rect)
        {
            var inside = rect.Contains(Event.current.mousePosition);
            if (!inside)
            {
                if (s_HoverRect == rect)
                {
                    s_HoverRect = default;
                }

                return;
            }

            if (s_HoverRect == rect)
            {
                return;
            }

            s_HoverRect = rect;
            Play(Assets != null ? Assets.Tick : null, 0.25f);
        }

        public static void PlayClick() => Play(Assets != null ? Assets.Click : null, 0.6f);

        public static void PlayConfirm() => Play(Assets != null ? Assets.Confirm : null, 0.7f);

        public static void PlayError() => Play(Assets != null ? Assets.Error : null, 0.6f);

        public static void PlayOpen() => Play(Assets != null ? Assets.Open : null, 0.6f);

        public static void PlayClose() => Play(Assets != null ? Assets.Close : null, 0.6f);

        public static void PlayPickup() => Play(Assets != null ? Assets.Pickup : null, 0.7f);

        public static void PlayDrop() => Play(Assets != null ? Assets.Drop : null, 0.7f);

        public static void PlayTick() => Play(Assets != null ? Assets.Tick : null, 0.4f);

        /// <summary>Plays a 2D interface sound. Safe to call from anywhere; does nothing without a clip.</summary>
        public static void Play(AudioClip clip, float volume = 0.7f)
        {
            if (clip == null)
            {
                return;
            }

            if (s_Audio == null)
            {
                var go = new GameObject("UI sounds");
                Object.DontDestroyOnLoad(go);
                s_Audio = go.AddComponent<AudioSource>();
                s_Audio.playOnAwake = false;
                s_Audio.spatialBlend = 0f;
                s_Audio.ignoreListenerPause = true;
            }

            s_Audio.PlayOneShot(clip, volume);
        }

        static GUIStyle MakeStyle(Font font, int size, Color color, TextAnchor alignment, bool wrap)
        {
            var source = s_Skin != null ? s_Skin.label : GUI.skin.label;
            var style = new GUIStyle(source)
            {
                fontSize = size,
                alignment = alignment,
                wordWrap = wrap,
                richText = true,
            };
            if (font != null)
            {
                style.font = font;
            }

            style.normal.textColor = color;
            return style;
        }

        static GUISkin BuildSkin(GUISkin source)
        {
            var skin = Object.Instantiate(source);
            skin.name = "Circus UI";
            skin.hideFlags = HideFlags.HideAndDontSave;
            if (BodyFont != null)
            {
                skin.font = BodyFont;
            }

            var panel = RoundedTexture(k_PanelFill, new Color(Tobacco.r, Tobacco.g, Tobacco.b, 0.85f), 2, 8);
            SetAll(skin.box, panel, Paper);
            skin.box.border = new RectOffset(10, 10, 10, 10);
            skin.box.padding = new RectOffset(10, 10, 8, 8);
            skin.box.fontSize = 14;
            if (HeadingFont != null)
            {
                skin.box.font = HeadingFont;
            }

            skin.label.normal.textColor = Paper;
            skin.label.fontSize = 14;

            var buttonNormal = RoundedTexture(Darken(PosterRed, 0.82f), Ink, 2, 6);
            var buttonHover = RoundedTexture(PosterRed, PrintYellow, 2, 6);
            var buttonActive = RoundedTexture(Darken(PosterRed, 0.6f), Ink, 2, 6);
            var buttonOn = RoundedTexture(PrintYellow, Ink, 2, 6);
            var buttonOnHover = RoundedTexture(Lighten(PrintYellow, 0.15f), Ink, 2, 6);
            StyleButton(skin.button, buttonNormal, buttonHover, buttonActive, buttonOn, buttonOnHover);
            skin.button.fontSize = 15;
            if (HeadingFont != null)
            {
                skin.button.font = HeadingFont;
            }

            StyleButton(skin.toggle, null, null, null, null, null);
            skin.toggle.normal.textColor = Paper;
            skin.toggle.hover.textColor = PrintYellow;

            var field = RoundedTexture(Paper, Darken(Tobacco, 0.7f), 2, 5);
            var fieldFocus = RoundedTexture(Color.white, PrintYellow, 2, 5);
            SetAll(skin.textField, field, Ink);
            skin.textField.focused.background = fieldFocus;
            skin.textField.onFocused.background = fieldFocus;
            skin.textField.hover.background = field;
            skin.textField.border = new RectOffset(7, 7, 7, 7);
            skin.textField.padding = new RectOffset(8, 8, 5, 5);
            skin.textField.fontSize = 14;
            skin.settings.cursorColor = Ink;
            skin.settings.selectionColor = new Color(PrintYellow.r, PrintYellow.g, PrintYellow.b, 0.6f);

            var track = RoundedTexture(new Color(0f, 0f, 0f, 0.55f), new Color(Tobacco.r, Tobacco.g, Tobacco.b, 0.6f), 1, 4);
            SetAll(skin.horizontalSlider, track, Paper);
            skin.horizontalSlider.border = new RectOffset(5, 5, 5, 5);
            var thumb = RoundedTexture(PrintYellow, Ink, 2, 6);
            var thumbHover = RoundedTexture(Lighten(PrintYellow, 0.2f), Ink, 2, 6);
            SetAll(skin.horizontalSliderThumb, thumb, Paper);
            skin.horizontalSliderThumb.hover.background = thumbHover;
            skin.horizontalSliderThumb.active.background = thumbHover;
            skin.horizontalSliderThumb.border = new RectOffset(6, 6, 6, 6);

            var scrollTrack = RoundedTexture(new Color(0f, 0f, 0f, 0.35f), new Color(0f, 0f, 0f, 0f), 0, 4);
            var scrollThumb = RoundedTexture(new Color(Tobacco.r, Tobacco.g, Tobacco.b, 0.8f), new Color(0f, 0f, 0f, 0f), 0, 4);
            SetAll(skin.verticalScrollbar, scrollTrack, Paper);
            skin.verticalScrollbar.border = new RectOffset(5, 5, 5, 5);
            SetAll(skin.verticalScrollbarThumb, scrollThumb, Paper);
            skin.verticalScrollbarThumb.border = new RectOffset(5, 5, 5, 5);

            return skin;
        }

        static void StyleButton(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active, Texture2D on, Texture2D onHover)
        {
            if (normal != null)
            {
                SetState(style.normal, normal, Paper);
                SetState(style.hover, hover, Color.white);
                SetState(style.active, active, PrintYellow);
                SetState(style.focused, normal, Paper);
                SetState(style.onNormal, on, Ink);
                SetState(style.onHover, onHover, Ink);
                SetState(style.onActive, active, PrintYellow);
                SetState(style.onFocused, on, Ink);
                style.border = new RectOffset(8, 8, 8, 8);
                style.padding = new RectOffset(10, 10, 5, 6);
            }
        }

        static void SetAll(GUIStyle style, Texture2D background, Color text)
        {
            SetState(style.normal, background, text);
            SetState(style.hover, background, text);
            SetState(style.active, background, text);
            SetState(style.focused, background, text);
            SetState(style.onNormal, background, text);
            SetState(style.onHover, background, text);
            SetState(style.onActive, background, text);
            SetState(style.onFocused, background, text);
        }

        static void SetState(GUIStyleState state, Texture2D background, Color text)
        {
            state.background = background;
#if UNITY_EDITOR
            // The built-in skin carries hi-DPI copies of its own textures; they would win over ours on scaled screens.
            // scaledBackgrounds only exists in the Editor, so a player build can't compile it.
            state.scaledBackgrounds = new Texture2D[0];
#endif
            state.textColor = text;
        }

        /// <summary>A small 9-slice texture: rounded rectangle with an anti-aliased border.</summary>
        static Texture2D RoundedTexture(Color fill, Color border, int borderWidth, int radius)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Circus UI panel",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    // Signed distance to a rounded box (negative inside).
                    var qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    var qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    var outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    var distance = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

                    var color = borderWidth > 0 ? Color.Lerp(fill, border, Mathf.Clamp01(distance + borderWidth + 0.5f)) : fill;
                    color.a *= Mathf.Clamp01(0.5f - distance);
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static Texture2D MakeSoftDot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Circus UI soft dot",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color[size * size];
            var center = new Vector2(size * 0.5f, size * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (size * 0.5f);
                    var a = Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        static Color Darken(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }

        static Color Lighten(Color color, float amount)
        {
            return Color.Lerp(color, Color.white, amount);
        }
    }
}
