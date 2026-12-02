using CircusGame.UI;
using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// The pre-show HUD (SH-1 to SH-4): the objective line, a counter card for the audience, small labels over the four
    /// job places and the barker's shout line. Local only; reads the synced <see cref="PreShowNetwork"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreShowHud : MonoBehaviour
    {
        const float k_ShoutSeconds = 3.5f;
        const float k_LabelRange = 18f;

        PreShowInteractor m_Interactor;
        PreShowNetwork m_Network;
        bool m_Announced;
        bool m_AnnouncedReady;
        string m_Shout;
        float m_ShoutUntil;

        void Awake() => m_Interactor = GetComponent<PreShowInteractor>();

        void Update()
        {
            var network = PreShowNetwork.Current;
            if (network != m_Network)
            {
                if (m_Network != null)
                {
                    m_Network.Shouted -= OnShouted;
                }

                m_Network = network;
                if (m_Network != null)
                {
                    m_Network.Shouted += OnShouted;
                }
            }

            if (network == null || !network.IsOnline || !network.IsActive)
            {
                m_AnnouncedReady = false;
                if (m_Announced)
                {
                    m_Announced = false;
                    MissionHud.Forget("preshow");
                }

                return;
            }

            var crowd = network.Crowd;
            if (!m_Announced)
            {
                m_Announced = true;
                MissionHud.Announce("People are coming!");
            }

            if (crowd.ReadyToStart && !m_AnnouncedReady)
            {
                m_AnnouncedReady = true;
                MissionHud.Complete("The tent is filling up!");
                UiTheme.Play(CircusGame.Audio.LotSounds.Fanfare, 0.8f);
            }
        }

        void OnDestroy()
        {
            if (m_Network != null)
            {
                m_Network.Shouted -= OnShouted;
            }
        }

        void OnShouted(ulong clientId, string line)
        {
            m_Shout = line;
            m_ShoutUntil = Time.unscaledTime + k_ShoutSeconds;
        }

        void OnGUI()
        {
            var network = PreShowNetwork.Current;
            if (network == null || !network.IsOnline || !network.IsActive)
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            // MissionHud.Objective only draws during a repaint, so it must be called here and not from Update.
            var crowd = network.Crowd;
            MissionHud.Objective("preshow", crowd.ReadyToStart ? "Start the show at the ring"
                : PreShowTexts.Objective(crowd.Inside, crowd.Tuning.MinInsideToStart), false);
            DrawCounter(network);
            DrawLabels(network);
            DrawShout();
            DrawMessage(network);
            DrawShoutBar(network);
            DrawChangeCard(network);
            if (m_Interactor != null && !string.IsNullOrEmpty(m_Interactor.Prompt))
            {
                InteractPrompt.Draw(m_Interactor.Prompt, null, m_Interactor.LeaveProgress);
            }

        }

        static void DrawCounter(PreShowNetwork network)
        {
            var crowd = network.Crowd;
            var rect = new Rect(UiTheme.Width - 214f, UiTheme.Height * 0.5f - 40f, 200f, 80f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 24f), "AUDIENCE", UiTheme.Heading);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 30f, rect.width - 20f, 22f),
                $"Inside {crowd.Inside} / {crowd.Tuning.Capacity}", UiTheme.Body);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 52f, rect.width - 20f, 22f), $"In line {crowd.Queue}", UiTheme.Small);
        }

        static void DrawLabels(PreShowNetwork network)
        {
            var cam = Camera.main;
            // Labels are drawn on top of everything, so they stay away from panels (#381) and only repaint once per frame.
            if (cam == null || UiMenus.AnyOpen || HudContext.Busy || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var scale = UiTheme.ScaleFactor;
            var placed = new System.Collections.Generic.List<Rect>(PreShowRoles.JobCount);
            for (var i = 1; i <= PreShowRoles.JobCount; i++)
            {
                var role = (PreShowRole)i;
                var world = PreShowSpots.Of(role) + Vector3.up * 2.6f;
                var screen = cam.WorldToScreenPoint(world);
                // Short range, and not through the tent canvas or the back room walls.
                if (screen.z <= 0f || screen.z > k_LabelRange
                    || Physics.Linecast(cam.transform.position, world, ~0, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                var taken = network.Roles.IsTaken(role);
                var text = taken ? PreShowTexts.RoleName(role) + " (taken)" : PreShowTexts.RoleName(role);
                var x = screen.x / scale;
                var y = (Screen.height - screen.y) / scale;
                var rect = new Rect(x - 90f, y - 12f, 180f, 24f);
                // Nudge down until it no longer overlaps a label that is already placed.
                for (var guard = 0; guard < placed.Count + 1; guard++)
                {
                    var hit = placed.FindIndex(other => other.Overlaps(rect));
                    if (hit < 0)
                    {
                        break;
                    }

                    rect.y = placed[hit].yMax + 2f;
                }

                placed.Add(rect);
                GUI.color = taken ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                UiTheme.Backed(rect, text, UiTheme.HudStyle(14, UiTheme.PrintYellow, TextAnchor.MiddleCenter, true));
                GUI.color = Color.white;
            }
        }

        static void DrawMessage(PreShowNetwork network)
        {
            if (string.IsNullOrEmpty(network.LastMessage) || Time.unscaledTime > network.LastMessageUntil)
            {
                return;
            }

            GUI.Label(new Rect(UiTheme.Width * 0.5f - 320f, 160f, 640f, 48f), network.LastMessage,
                UiTheme.HudStyle(16, UiTheme.Paper, TextAnchor.MiddleCenter, true));
        }

        void DrawShoutBar(PreShowNetwork network)
        {
            if (m_Interactor == null || !m_Interactor.ShowShoutBar)
            {
                return;
            }

            var rect = new Rect(UiTheme.Width * 0.5f - 160f, UiTheme.Height * 0.62f, 320f, 18f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.75f, 0.2f, 0.9f);
            var ok = BarkerShout.OkWindowSeconds / BarkerShout.CycleSeconds * rect.width;
            GUI.DrawTexture(new Rect(rect.center.x - ok, rect.y, ok * 2f, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.3f, 0.85f, 0.35f, 0.95f);
            var perfect = BarkerShout.PerfectWindowSeconds / BarkerShout.CycleSeconds * rect.width;
            GUI.DrawTexture(new Rect(rect.center.x - perfect, rect.y, perfect * 2f, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var x = rect.x + BarkerShout.Phase(network.BeatClock) * rect.width;
            GUI.DrawTexture(new Rect(x - 2f, rect.y - 4f, 4f, rect.height + 8f), Texture2D.whiteTexture);
            var helper = network.Roles.RoleOf(network.LocalClientId) == PreShowRole.Helper;
            var label = helper ? $"< {PreShowTexts.CareTool(m_Interactor.ShoutIndex)} >  ({network.Crowd.Prep}/{BeardCare.StepCount} done)" : $"< {PreShowTexts.Shouts(m_Interactor.ShoutIndex)} >";
            GUI.Label(new Rect(rect.x - 80f, rect.yMax + 4f, rect.width + 160f, 24f), label,
                UiTheme.HudStyle(16, UiTheme.Paper, TextAnchor.MiddleCenter, true));
        }

        void DrawChangeCard(PreShowNetwork network)
        {
            if (m_Interactor == null || !m_Interactor.ShowChange)
            {
                return;
            }

            var crowd = network.Crowd;
            var style = UiTheme.HudStyle(18, UiTheme.Paper, TextAnchor.MiddleCenter, true);
            var y = UiTheme.Height * 0.62f;
            GUI.Label(new Rect(UiTheme.Width * 0.5f - 240f, y, 480f, 28f), PreShowTexts.Customer(crowd.FrontNote, crowd.Tuning.TicketPriceLei), style);
            GUI.Label(new Rect(UiTheme.Width * 0.5f - 240f, y + 28f, 480f, 28f), "< " + PreShowTexts.ChangeCount(m_Interactor.ChangeGiven) + " >",
                UiTheme.HudStyle(22, UiTheme.PrintYellow, TextAnchor.MiddleCenter, true));
        }

        void DrawShout()
        {
            if (string.IsNullOrEmpty(m_Shout) || Time.unscaledTime > m_ShoutUntil)
            {
                return;
            }

            GUI.Label(new Rect(UiTheme.Width * 0.5f - 300f, 120f, 600f, 36f), $"\"{m_Shout}\"",
                UiTheme.HudStyle(22, UiTheme.PosterRed, TextAnchor.MiddleCenter, true));
        }
    }
}
