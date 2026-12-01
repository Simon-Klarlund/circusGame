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
        const float k_ReferenceHeight = 720f;
        const float k_FeedSeconds = 6f;

        readonly List<(string text, float until)> m_Feed = new List<(string, float)>();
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
            m_Feed.Add((message, Time.time + k_FeedSeconds));
            if (m_Feed.Count > 4)
            {
                m_Feed.RemoveAt(0);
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
                return;
            }

            UiTheme.Apply();
            EnsureStyles();
            var scale = Mathf.Max(1f, Screen.height / k_ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;

            DrawSplat(width, height);
            DrawCrosshair(width, height, local);
            DrawStatus(director, local, width);
            DrawFeed(width);
            DrawBottom(director, local, width, height);

            if (director.Phase == ShowPhase.Results && ShowDirector.LastResults != null)
            {
                DrawResults(ShowDirector.LastResults, width, height);
            }

            if (local.ShowHypeMeter && director.InShow)
            {
                DrawHypeMeter(director, width);
            }
        }

        void DrawStatus(ShowDirector director, ShowParticipant local, float screenWidth)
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
            lines.AppendLine($"Du er: {ShowTexts.Role(local.Role)}");

            if (local.Role == PerformerRole.Performer && director.InShow)
            {
                var carrying = director.LadderMode == LadderMode.Carried && director.LadderCarrier == local.OwnerClientId;
                lines.AppendLine($"Stige: {(carrying ? "bærer den" : director.LadderMode == LadderMode.InRack ? "i prep room" : "på scenen")}");
                // What you hold (#40): the blend and quality in Danish, and what it does once you have smoked.
                if (local.HasCigarettes)
                {
                    var pack = local.Pack;
                    lines.AppendLine($"Cigaretter: {StageBlendTexts.PackLabel(pack)} (venstre klik)");
                    var effectLine = pack.Additive == CircusGame.Night.Additive.WizardDust && !pack.IsBadBatch && local.ActiveWizardEffect != WizardEffect.None
                        ? WizardDustTexts.EffectLine(local.ActiveWizardEffect)
                        : StageBlendTexts.EffectLine(pack);
                    lines.AppendLine(local.HasSmoked ? $"Virker: {effectLine}" : "Ryg i prep room, så virker den hele nummeret");
                }
                else
                {
                    lines.AppendLine("Cigaretter: nej");
                }
            }

            if (local.Role == PerformerRole.Judge && director.InShow)
            {
                lines.AppendLine($"Dit kort: {local.PendingCard} (scroll) · holdt op: {(local.Card > 0 ? local.Card.ToString() : "-")}");
                lines.AppendLine($"Øl drukket: {local.Beers} · tomater: {local.Tomatoes} · flasker: {local.Bottles}");
            }

            // Everyone sees the judges' raised cards.
            foreach (var participant in ShowParticipant.All)
            {
                if (participant.Role == PerformerRole.Judge && participant.Card > 0 && director.InShow)
                {
                    lines.AppendLine($"{participant.DisplayName} holder {participant.Card} op");
                }
            }

            if (phase == ShowPhase.Lobby)
            {
                var performers = 0;
                foreach (var participant in ShowParticipant.All)
                {
                    if (participant.Role == PerformerRole.Performer) performers++;
                }

                lines.AppendLine($"Optrædende valgt: {performers}/{ShowRules.MaxPerformers}");
                lines.AppendLine("Gå til skiltene ved manegen for at vælge rolle.");
            }

            // The first line (phase and timer) is the panel's heading; the rest is body text.
            var text = lines.ToString();
            var newline = text.IndexOf('\n');
            var heading = newline >= 0 ? text.Substring(0, newline) : text;
            var body = newline >= 0 ? text.Substring(newline + 1).TrimEnd() : string.Empty;
            var headingStyle = UiTheme.Heading;
            var size = m_Small.CalcHeight(new GUIContent(body), 316f);
            // Below the connection HUD (top left); the day/night HUD sits top right.
            var area = new Rect(12f, 84f, 340f, size + 44f);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 12f, area.y + 6f, area.width - 24f, 26f), heading, headingStyle);
            GUI.Label(new Rect(area.x + 12f, area.y + 32f, area.width - 24f, size + 4f), body, m_Small);
        }

        void DrawFeed(float screenWidth)
        {
            var y = 12f;
            for (var i = m_Feed.Count - 1; i >= 0; i--)
            {
                if (Time.time > m_Feed[i].until)
                {
                    m_Feed.RemoveAt(i);
                }
            }

            foreach (var entry in m_Feed)
            {
                Shadowed(new Rect(screenWidth * 0.5f - 300f, y + 160f, 600f, 26f), entry.text, m_Medium);
                y += 26f;
            }
        }

        void DrawBottom(ShowDirector director, ShowParticipant local, float screenWidth, float screenHeight)
        {
            var y = screenHeight - 16f;
            var controls = Controls(director, local);
            if (!string.IsNullOrEmpty(controls))
            {
                // Key chips instead of one long sentence (playtest: the judge controls were hard to read).
                // Keep clear of the wallet panel in the bottom-right corner.
                var used = UiTheme.KeyHints(screenWidth * 0.5f, y, Mathf.Clamp(screenWidth - 600f, 360f, 760f), controls);
                y -= used + 10f;
            }

            if (!string.IsNullOrEmpty(local.Prompt))
            {
                // Prompts written as "key: action · ..." (like the judge controls) get chips too.
                if (local.Prompt.Contains(" · "))
                {
                    var used = UiTheme.KeyHints(screenWidth * 0.5f, y, Mathf.Min(720f, screenWidth - 40f), local.Prompt);
                    y -= used + 12f;
                }
                else
                {
                    Shadowed(new Rect(0f, y - 30f, screenWidth, 30f), local.Prompt, m_Medium);
                    y -= 36f;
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
                Shadowed(new Rect(0f, y - 30f, screenWidth, 30f), $"Stefan: «{beat.StefanLine}»", m_Italic);
                y -= 34f;
            }

            if (!string.IsNullOrEmpty(helper))
            {
                Shadowed(new Rect(0f, y - 40f, screenWidth, 40f), helper, m_Big);
            }
        }

        static string HelperText(ShowDirector director, ShowParticipant local)
        {
            switch (director.Phase)
            {
                case ShowPhase.PrepRoom:
                    return local.Role == PerformerRole.Performer
                        ? "Tag stigen og/eller cigaretterne, og gå ud gennem døren til manegen"
                        : local.Role == PerformerRole.Judge ? "Sæt dig ved dommerbordet. Showet starter snart" : "Showet starter snart";
                case ShowPhase.Entre:
                    return "Lyset går ned ... Stefan Lazar går ind i manegen!";
                case ShowPhase.Act:
                    var beat = director.CurrentBeat;
                    if (beat == null) return null;
                    return local.Role == PerformerRole.Performer ? beat.HelperText : $"Optrædende: {beat.HelperText}";
                case ShowPhase.Finale:
                    return director.Mood >= CrowdMood.Cheer ? "Stående ovationer!" : director.Mood >= CrowdMood.Murmur ? "Høflig klapsalve ..." : "Tomaterne flyver!";
                default:
                    return null;
            }
        }

        static string Controls(ShowDirector director, ShowParticipant local)
        {
            var isHost = local.OwnerClientId == Unity.Netcode.NetworkManager.ServerClientId;
            var host = isHost && director.InShow ? " · Backspace: stop showet" : string.Empty;
            if (local.Role == PerformerRole.Judge && director.InShow)
            {
                return "Scroll: vælg tal · Venstre klik: løft kort · Hold R: drik øl · Højreklik: kast tomat/flaske · C: klap · B: buh" + host;
            }

            if (local.Role == PerformerRole.Performer && director.InShow)
            {
                return "E: brug · Q: posér (på stigen) / buk (på gulvet) · W ved stigen: klatr · Mellemrum: hop · Venstre klik: røgring" + host;
            }

            return director.InShow ? "H: hype-måler" + host : "E ved skiltene: vælg rolle · H: hype-måler";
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
                text.AppendLine($"Dommerne flyttede scoren {results.JudgeShift:+0.0;-0.0;0}");
            }

            if (!string.IsNullOrEmpty(results.JudgeLines))
            {
                text.Append(results.JudgeLines);
            }

            text.AppendLine($"Aftenens trick: <b>{results.BestTrick}</b>");
            text.AppendLine($"Aftenens fail: <b>{results.FirstFail}</b>");
            text.Append($"Billetsalg: <color=#9EE09A><b>{results.TicketSalesLei} lei</b></color>");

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
            UiTheme.Panel(area);

            var title = results.Success ? "SUCCESFULDT SHOW!" : "Publikum gik hjem ...";
            m_ResultTitle.normal.textColor = results.Success ? UiTheme.PrintYellow : UiTheme.DirtyMoney;
            UiTheme.Shadowed(new Rect(area.x, area.y + 14f, area.width, 36f), title, m_ResultTitle);

            var target = Mathf.RoundToInt(ShowDirector.Tuning.SuccessScore);
            UiTheme.Shadowed(new Rect(area.x, area.y + 52f, area.width, 44f), results.Score.ToString(), m_ScoreStyle);
            GUI.Label(new Rect(area.x, area.y + 94f, area.width, 18f), $"slutscore · succes ved {target}", UiTheme.Center);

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
                Shadowed(new Rect(0f, screenHeight * 0.3f, screenWidth, 60f), "KLONK!", m_Big);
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

            m_Big = new GUIStyle(UiTheme.Title) { fontSize = 24 };
            m_Big.normal.textColor = UiTheme.Paper;
            m_Medium = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            m_Small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            m_ResultTitle = new GUIStyle(UiTheme.Title) { fontSize = 28 };
            m_ScoreStyle = new GUIStyle(UiTheme.Logo) { fontSize = 42 };
            m_ScoreStyle.normal.textColor = UiTheme.Paper;
            m_Italic = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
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
