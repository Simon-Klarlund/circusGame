using System.Collections.Generic;
using System.Text;
using CircusGame.Player;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// The show's screen text, drawn with IMGUI like the milestone 1 menu: helper text and Stefan's line at the
    /// bottom (on by default, M2-7), what E does, role and items, the event feed, the tomato splat and the result
    /// board. There is no hype bar; H shows a small optional meter for players who can't hear the crowd.
    /// </summary>
    public sealed class ShowHud : MonoBehaviour
    {
        const float k_FeedSeconds = 6f;
        const float k_FeedShortSeconds = 2.5f;

        // One announcement at a time (#369); shownAt is -1 while a line waits its turn.
        readonly List<(string text, float shownAt)> m_Feed = new List<(string, float)>();
        GUIStyle m_Big;
        GUIStyle m_Medium;
        GUIStyle m_Small;
        GUIStyle m_Italic;
        GUIStyle m_Center;
        Texture2D m_Blob;
        float m_SplatUntil;
        float m_ClonkUntil;
        ShowResults m_SoundedResults;
        GUIStyle m_ScoreStyle;
        GUIStyle m_ResultTitle;
        readonly Vector2[] m_SplatSpots = new Vector2[6];

        void OnEnable()
        {
            ShowDirector.Announced += OnAnnounced;
        }

        void OnDisable()
        {
            ShowDirector.Announced -= OnAnnounced;
        }

        void OnDestroy()
        {
            if (m_Blob != null)
            {
                Destroy(m_Blob);
            }
        }

        void OnAnnounced(string message)
        {
            m_Feed.Add((message, -1f));
            if (m_Feed.Count > 4)
            {
                m_Feed.RemoveAt(1); // keep the line on screen, drop the oldest waiting one
            }
        }

        public void ShowHit(ThrowableKind kind)
        {
            if (kind == ThrowableKind.Tomato)
            {
                m_SplatUntil = Time.time + 2f;
                for (var i = 0; i < m_SplatSpots.Length; i++)
                {
                    m_SplatSpots[i] = new Vector2(Random.Range(0.2f, 0.8f), Random.Range(0.2f, 0.8f));
                }
            }
            else
            {
                m_ClonkUntil = Time.time + 1f;
            }
        }

        void OnGUI()
        {
            var director = ShowDirector.Instance;
            var local = ShowParticipant.Local;
            if (director == null || local == null)
            {
                HotbarHud.KeyHintHeight = 0f;
                return;
            }

            UiTheme.Apply();
            EnsureStyles();
            UiTheme.BeginScaled();
            var width = UiTheme.Width;
            var height = UiTheme.Height;

            DrawSplat(width, height);
            DrawCrosshair(width, height, local);
            // Only near the ring or during a show (UI-13): not in the truck, not while the lot is being unpacked.
            // Not over the replay's "Highlights · Clip x of y" counter (#456).
            if (HudContext.ShowsShowHud && !ShowReplayNetwork.IsPlaying)
            {
                DrawStatus(director, local, height);
            }

            DrawPrepTimer(director, local, width);

            DrawFeed(width);
            DrawBottom(director, local, width, height);

            // The highlight reel plays first (#20, #21); the board shows when it is over or skipped.
            if (director.Phase == ShowPhase.Results && ShowDirector.LastResults != null && !ShowReplayNetwork.IsPlaying)
            {
                DrawResults(ShowDirector.LastResults, width, height);
            }

            if (local.ShowHypeMeter && director.InShow)
            {
                DrawHypeMeter(director, width);
            }
        }

        // The prep room has a clock (#456): without it a detour ends with the crew pulled into the ring without tools.
        void DrawPrepTimer(ShowDirector director, ShowParticipant local, float screenWidth)
        {
            if (director.Phase != ShowPhase.PrepRoom || local.Role == PerformerRole.None || director.SecondsLeft <= 0f)
            {
                return;
            }

            var seconds = Mathf.CeilToInt(director.SecondsLeft);
            var text = local.Role == PerformerRole.Performer ? $"Prep room: {seconds} s left" : $"Show starts in {seconds} s";
            UiTheme.Backed(new Rect(screenWidth * 0.5f - 180f, UiTheme.Hud.Banner.Y + 4f, 360f, 30f), text, m_Big);
        }

        void DrawStatus(ShowDirector director, ShowParticipant local, float screenHeight)
        {
            var lines = new StringBuilder();
            var phase = director.Phase;
            lines.Append(ShowTexts.Phase(phase));
            if (director.SecondsLeft > 0f && phase != ShowPhase.Act)
            {
                lines.Append($"  ({Mathf.CeilToInt(director.SecondsLeft)} s)");
            }

            if (phase == ShowPhase.Act)
            {
                lines.Append($"  · beat {director.BeatIndex + 1}/{director.BeatCount} ({Mathf.CeilToInt(director.SecondsLeft)} s)");
            }

            lines.AppendLine();
            lines.AppendLine($"You are: {ShowTexts.Role(local.Role)}");

            if (local.Role == PerformerRole.Performer && director.InShow)
            {
                var carrying = director.LadderMode == LadderMode.Carried && director.LadderCarrier == local.OwnerClientId;
                lines.AppendLine($"Ladder: {(carrying ? "carrying it" : director.LadderMode == LadderMode.InRack ? "in prep room" : "on stage")}");
                // What you hold (#40): the blend and quality in English, and what it does once you have smoked.
                if (local.HasCigarettes)
                {
                    var pack = local.Pack;
                    lines.AppendLine($"Cigarettes: {StageBlendTexts.PackLabel(pack)} (left click)");
                    var effectLine = pack.Additive == CircusGame.Night.Additive.WizardDust && !pack.IsBadBatch && local.ActiveWizardEffect != WizardEffect.None
                        ? WizardDustTexts.EffectLine(local.ActiveWizardEffect)
                        : StageBlendTexts.EffectLine(pack);
                    lines.AppendLine(local.HasSmoked ? $"Active: {effectLine}" : "Smoke in prep room and it lasts the whole act");
                }
                else
                {
                    lines.AppendLine("Cigarettes: none");
                }
            }

            if (local.Role == PerformerRole.Judge && director.InShow)
            {
                lines.AppendLine($"Your card: {local.PendingCard} (scroll) · raised: {(local.Card > 0 ? local.Card.ToString() : "-")}");
                lines.AppendLine($"Beers drunk: {local.Beers} · tomatoes: {local.Tomatoes} · bottles: {local.Bottles}");
            }

            // Everyone sees the judges' raised cards.
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == PerformerRole.Judge && participant.Card > 0 && director.InShow)
                {
                    lines.AppendLine($"{participant.DisplayName} holds up {participant.Card}");
                }
            }

            if (phase == ShowPhase.Lobby)
            {
                var performers = 0;
                foreach (var participant in ShowParticipant.All)
                {
                    if (participant.Role == PerformerRole.Performer) performers++;
                }

                lines.AppendLine($"Performers picked: {performers}/{ShowRules.MaxPerformers}");
                // Playtest: the hint stayed after a role was picked.
                // After the day's show the start is locked (M4-8): say why instead of sending players to the button.
                lines.AppendLine(local.Role == PerformerRole.None ? "Walk up to the signs by the ring to pick a role."
                    : !string.IsNullOrEmpty(ShowDirector.StartLock) ? ShowDirector.StartLock
                    : "Start the show at the red button by the ring.");
            }

            // The first line (phase and timer) is the panel's heading; the rest is body text.
            var text = lines.ToString();
            var newline = text.IndexOf('\n');
            var heading = newline >= 0 ? text.Substring(0, newline) : text;
            var body = newline >= 0 ? text.Substring(newline + 1).TrimEnd() : string.Empty;
            var headingStyle = UiTheme.Heading;
            var size = m_Small.CalcHeight(new GUIContent(body), UiTheme.Hud.Notices.Width - 24f);
            // #349: the heading font's line is taller than a fixed 26 px row and clipped its top; size the row from the font.
            var headingHeight = Mathf.Max(30f, headingStyle.CalcHeight(new GUIContent(heading), UiTheme.Hud.Notices.Width - 24f) + 4f);
            // The notices zone (#475): bottom of the left column, above the "Press B" note. Clipped to the zone, so it never
            // reaches the objective, the banner or the hotbar.
            var zone = UiTheme.Hud.Notices;
            var maxHeight = zone.Height - 36f;
            var area = new Rect(zone.X, zone.Bottom - 36f - Mathf.Min(headingHeight + size + 22f, maxHeight), zone.Width,
                Mathf.Min(headingHeight + size + 22f, maxHeight));
            UiTheme.Panel(area);
            GUI.BeginGroup(area);
            GUI.Label(new Rect(12f, 8f, area.width - 24f, headingHeight), heading, headingStyle);
            GUI.Label(new Rect(12f, 8f + headingHeight, area.width - 24f, size + 4f), body, m_Small);
            GUI.EndGroup();
        }

        void DrawFeed(float screenWidth)
        {
            var now = Time.time;
            if (m_Feed.Count > 0 && m_Feed[0].shownAt >= 0f)
            {
                // A waiting line cuts the current one short, so the feed never falls far behind the act.
                var hold = m_Feed.Count > 1 ? k_FeedShortSeconds : k_FeedSeconds;
                if (now - m_Feed[0].shownAt > hold)
                {
                    m_Feed.RemoveAt(0);
                }
            }

            if (m_Feed.Count == 0)
            {
                return;
            }

            if (m_Feed[0].shownAt < 0f)
            {
                m_Feed[0] = (m_Feed[0].text, now);
            }

            UiTheme.Backed(new Rect(screenWidth * 0.5f - 320f, UiTheme.Hud.Banner.Y + 40f, 640f, 26f), m_Feed[0].text, m_Medium);
        }

        void DrawBottom(ShowDirector director, ShowParticipant local, float screenWidth, float screenHeight)
        {
            var y = screenHeight - 16f - HotbarHud.ReservedHeight;
            HotbarHud.KeyHintHeight = 0f;
            // The act's keys mean nothing on the result board (#372).
            var controls = HudContext.ShowsShowHud && director.Phase != ShowPhase.Results ? Controls(director, local) : null;
            if (!string.IsNullOrEmpty(controls))
            {
                // Key chips instead of one long sentence (playtest: the judge controls were hard to read).
                // Keep clear of the wallet panel in the bottom-right corner.
                var used = UiTheme.KeyHints(screenWidth * 0.5f, y, Mathf.Clamp(screenWidth - 600f, 360f, 760f), controls);
                y -= used + 10f;
                HotbarHud.KeyHintHeight = used + 10f;
            }

            if (!string.IsNullOrEmpty(local.Prompt))
            {
                // Long control lists (the judge's table) stay as key chips along the bottom; a single action is a
                // small "[E] verb" under the crosshair (UI-9, playtest: hover text was too big and boxed).
                if (local.Prompt.Split(new[] { " · " }, System.StringSplitOptions.None).Length >= 3)
                {
                    var used = UiTheme.KeyHints(screenWidth * 0.5f, y, Mathf.Min(720f, screenWidth - 40f), local.Prompt);
                    y -= used + 12f;
                }
                else if (local.Prompt == ShowParticipant.StartPrompt)
                {
                    StartShowPoster.Draw("Start the show", "E", "Start the show");
                }
                else
                {
                    InteractPrompt.Draw(local.Prompt);
                }
            }

            if (local.DrinkProgress > 0f)
            {
                Bar(new Rect(screenWidth * 0.5f - 100f, y - 12f, 200f, 12f), local.DrinkProgress, new Color(0.9f, 0.7f, 0.2f));
                y -= 22f;
            }

            if (local.InhaleProgress > 0f)
            {
                Bar(new Rect(screenWidth * 0.5f - 100f, y - 12f, 200f, 12f), local.InhaleProgress,
                    local.InhaleProgress > 0.8f ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.85f, 0.85f, 0.85f));
                y -= 22f;
            }

            var helper = HelperText(director, local);
            var beat = director.CurrentBeat;
            if (beat != null && director.StefanPose != StefanPose.Hidden)
            {
                var stefan = $"Stefan: «{beat.StefanLine}»";
                var stefanWidth = Mathf.Min(screenWidth - 40f, 900f);
                var stefanHeight = m_Italic.CalcHeight(new GUIContent(stefan), stefanWidth - 48f) + 12f;
                UiTheme.Backed(new Rect(screenWidth * 0.5f - stefanWidth * 0.5f, y - stefanHeight, stefanWidth, 30f), stefan, m_Italic);
                y -= stefanHeight + 6f;
            }

            if (!string.IsNullOrEmpty(helper))
            {
                var helperWidth = Mathf.Min(screenWidth - 40f, 1000f);
                var helperHeight = m_Big.CalcHeight(new GUIContent(helper), helperWidth - 48f) + 12f;
                UiTheme.Backed(new Rect(screenWidth * 0.5f - helperWidth * 0.5f, y - helperHeight, helperWidth, 40f), helper, m_Big);
            }
        }

        static string HelperText(ShowDirector director, ShowParticipant local)
        {
            switch (director.Phase)
            {
                case ShowPhase.PrepRoom:
                    return local.Role == PerformerRole.Performer
                        ? "Grab the ladder and/or cigarettes, then head through the door to the ring"
                        : local.Role == PerformerRole.Judge ? "Take a seat at the judge's table. The show starts soon" : "The show starts soon";
                case ShowPhase.Entre:
                    return "Lights down ... Stefan Lazar enters the ring!";
                case ShowPhase.Act:
                    var beat = director.CurrentBeat;
                    if (beat == null) return null;
                    return local.Role == PerformerRole.Performer ? beat.HelperText : $"Performers: {beat.HelperText}";
                case ShowPhase.Finale:
                    return director.Mood >= CrowdMood.Cheer ? "Standing ovation!" : director.Mood >= CrowdMood.Murmur ? "Polite applause ..." : "Tomatoes incoming!";
                default:
                    return null;
            }
        }

        static string Controls(ShowDirector director, ShowParticipant local)
        {
            var isHost = local.OwnerClientId == Unity.Netcode.NetworkManager.ServerClientId;
            var host = isHost && director.InShow ? " · Backspace: stop the show" : string.Empty;
            if (local.Role == PerformerRole.Judge && director.InShow)
            {
                return "Scroll: pick number · Left click: raise card · Hold R: drink beer · Right click: throw tomato/bottle · C: clap · B: boo" + host;
            }

            if (local.Role == PerformerRole.Performer && director.InShow)
            {
                return "E: Use · Q: Pose (on ladder) / bow (on floor) · W: Climb (at the ladder) · Space: jump · Left click: smoke ring" + host;
            }

            return director.InShow || local.Role != PerformerRole.None ? "H: Hype meter" + host : "E: Pick a role (at the signs) · H: Hype meter";
        }

        void DrawResults(ShowResults results, float screenWidth, float screenHeight)
        {
            if (!ReferenceEquals(m_SoundedResults, results))
            {
                m_SoundedResults = results;
                if (results.Success)
                {
                    UiTheme.PlayConfirm();
                }
                else
                {
                    UiTheme.PlayError();
                }
            }

            const float width = 480f;
            var text = new StringBuilder();
            if (!string.IsNullOrEmpty(results.HypeBreakdown))
            {
                text.AppendLine($"Hype: {results.HypeBreakdown}");
            }

            if (results.HadJudges)
            {
                text.AppendLine($"The judges shifted the score {results.JudgeShift:+0.0;-0.0;0}");
            }

            if (!string.IsNullOrEmpty(results.JudgeLines))
            {
                text.Append(results.JudgeLines);
            }

            text.AppendLine($"Trick of the night: <b>{results.BestTrick}</b>");
            text.AppendLine($"Fail of the night: <b>{results.FirstFail}</b>");
            text.Append($"Ticket sales: <color=#9EE09A><b>{results.TicketSalesLei} lei</b></color>");
            var decor = CircusGame.Decor.DecorNetwork.Current;
            if (decor != null && decor.IsReady && decor.Ledger.Score > 0.0)
            {
                text.Append($"\n{CircusGame.Decor.DecorTexts.BoardLine(decor.Ledger.Score)}");
            }

            var body = text.ToString();
            var bodyHeight = m_Medium.CalcHeight(new GUIContent(body), width - 40f);
            const float headerHeight = 150f;
            var height = headerHeight + bodyHeight + 30f;
            var area = new Rect((screenWidth - width) * 0.5f, Mathf.Max(12f, (screenHeight - height) * 0.5f - 30f), width, height);

            // Dim the world behind the board.
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, screenWidth, screenHeight), Texture2D.whiteTexture);
            GUI.color = previous;

            UiTheme.Panel(area);

            var title = results.Success ? "SUCCESSFUL SHOW!" : "The crowd went home ...";
            m_ResultTitle.normal.textColor = results.Success ? UiTheme.PrintYellow : UiTheme.DirtyMoney;
            UiTheme.Shadowed(new Rect(area.x, area.y + 14f, area.width, 36f), title, m_ResultTitle);

            var target = Mathf.RoundToInt(ShowDirector.Tuning.SuccessScore);
            UiTheme.Shadowed(new Rect(area.x, area.y + 52f, area.width, 44f), results.Score.ToString(), m_ScoreStyle);
            GUI.Label(new Rect(area.x, area.y + 94f, area.width, 18f), $"final score · success at {target}", UiTheme.Center);

            UiTheme.Stars(area.center.x, area.y + 116f, results.Stars, 22f);

            var bodyStyle = m_Medium;
            GUI.Label(new Rect(area.x + 20f, area.y + headerHeight, area.width - 40f, bodyHeight + 8f), body, bodyStyle);
        }

        void DrawHypeMeter(ShowDirector director, float screenWidth)
        {
            Bar(new Rect(screenWidth * 0.5f - 120f, 12f, 240f, 14f), director.Hype / 100f, UiTheme.Tobacco);
            GUI.Label(new Rect(screenWidth * 0.5f - 120f, 28f, 240f, 20f), $"Hype {Mathf.RoundToInt(director.Hype)}", m_Center);
        }

        void DrawSplat(float screenWidth, float screenHeight)
        {
            if (Time.time < m_SplatUntil)
            {
                var alpha = Mathf.Clamp01((m_SplatUntil - Time.time) / 0.7f);
                var previous = GUI.color;
                GUI.color = new Color(0.8f, 0.1f, 0.05f, 0.85f * alpha);
                foreach (var spot in m_SplatSpots)
                {
                    var size = screenHeight * 0.35f;
                    GUI.DrawTexture(new Rect(spot.x * screenWidth - size * 0.5f, spot.y * screenHeight - size * 0.5f, size, size), m_Blob);
                }

                GUI.color = previous;
                Shadowed(new Rect(0f, screenHeight * 0.3f, screenWidth, 60f), "SPLAT!", m_Big);
            }

            if (Time.time < m_ClonkUntil)
            {
                Shadowed(new Rect(0f, screenHeight * 0.3f, screenWidth, 60f), "CLONK!", m_Big);
            }
        }

        void DrawCrosshair(float screenWidth, float screenHeight, ShowParticipant local)
        {
            if (Cursor.lockState == CursorLockMode.Locked && FirstPersonPlayer.Local != null)
            {
                // A small dot with a dark rim reads on both bright tent canvas and the night.
                var previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(screenWidth * 0.5f - 5f, screenHeight * 0.5f - 5f, 10f, 10f), UiTheme.SoftDot);
                GUI.color = new Color(1f, 1f, 1f, 0.95f);
                GUI.DrawTexture(new Rect(screenWidth * 0.5f - 3f, screenHeight * 0.5f - 3f, 6f, 6f), UiTheme.SoftDot);
                GUI.color = previous;
            }
        }

        void Bar(Rect rect, float fill, Color color)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fill), rect.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void Shadowed(Rect rect, string text, GUIStyle style)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = previous;
            GUI.Label(rect, text, style);
        }

        void EnsureStyles()
        {
            if (m_Big != null)
            {
                return;
            }

            m_Big = new GUIStyle(UiTheme.Title) { fontSize = 24, wordWrap = true };
            m_Big.normal.textColor = UiTheme.Paper;
            m_Medium = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            m_Small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            m_ResultTitle = new GUIStyle(UiTheme.Title) { fontSize = 28 };
            m_ScoreStyle = new GUIStyle(UiTheme.Logo) { fontSize = 42 };
            m_ScoreStyle.normal.textColor = UiTheme.Paper;
            m_Italic = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            m_Italic.normal.textColor = new Color(0.95f, 0.85f, 0.6f);
            m_Center = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };

            // A soft round blob for tomato splats.
            const int size = 64;
            m_Blob = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                    m_Blob.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 3f)));
                }
            }

            m_Blob.Apply();
        }
    }
}
