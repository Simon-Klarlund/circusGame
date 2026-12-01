using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Intro
{
    /// <summary>
    /// Placeholder IMGUI for the intro: the objective line at the top centre, Stefan's dialogue box above the bottom
    /// hints, and a simple waypoint marker (a diamond with the distance) over the place the objective points at.
    /// Drawn in the shared <see cref="UiTheme"/>. Shows nothing once the intro is finished or skipped.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IntroHud : MonoBehaviour
    {
        const float k_BoxWidth = 720f;
        const float k_BoxHeight = 120f;
        const float k_MarkerHeight = 2.6f;
        const float k_EdgeMargin = 40f;

        GUIStyle m_ObjectiveStyle;
        GUIStyle m_MarkerStyle;

        void OnGUI()
        {
            var network = IntroNetwork.Current;
            if (network == null || !network.IsRunning)
            {
                return;
            }

            // During the arrival drive (CH-3) the road trip's objective is the only one on screen.
            var trip = CircusGame.Travel.RoadTripNetwork.Current;
            if (trip != null && trip.Trip.IsRunning)
            {
                return;
            }

            var script = network.Script;
            UiTheme.Apply();
            UiTheme.BeginScaled();
            m_ObjectiveStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            m_MarkerStyle ??= new GUIStyle(UiTheme.Heading) { alignment = TextAnchor.MiddleCenter, wordWrap = false };

            var objective = script.Objective;
            if (!string.IsNullOrEmpty(objective))
            {
                UiTheme.Shadowed(new Rect(0f, 14f, UiTheme.Width, 30f), objective, m_ObjectiveStyle);
            }

            DrawMarker(script.Marker);
            DrawDialogue(network);

            if (network.IsAuthority)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 28f, 360f, 20f), "F10: spring introen over (værten)", UiTheme.Hint, 1f);
            }
        }

        void DrawDialogue(IntroNetwork network)
        {
            var line = network.Script.CurrentLine;
            if (line == null)
            {
                return;
            }

            var area = new Rect((UiTheme.Width - k_BoxWidth) * 0.5f, UiTheme.Height - k_BoxHeight - 200f, k_BoxWidth, k_BoxHeight);
            UiTheme.Panel(area);
            GUI.Label(new Rect(area.x + 16f, area.y + 8f, area.width - 32f, 24f), IntroDialogue.Speaker, UiTheme.Heading);
            GUI.Label(new Rect(area.x + 16f, area.y + 34f, area.width - 32f, area.height - 40f), line.Text, UiTheme.Body);

            if (network.Script.WaitsForTalk)
            {
                var hint = network.LocalPlayerCanTalk() ? "E: videre" : "Gå tættere på Stefan";
                UiTheme.KeyHints(UiTheme.Width * 0.5f, area.yMax + 26f, k_BoxWidth, hint);
            }
        }

        void DrawMarker(IntroLocation location)
        {
            var camera = Camera.main;
            if (location == IntroLocation.None || camera == null)
            {
                return;
            }

            var world = IntroLocations.PositionOf(location) + Vector3.up * k_MarkerHeight;
            var screen = camera.WorldToScreenPoint(world);
            var scale = Mathf.Max(1f, Screen.height / 720f);
            var x = screen.x / scale;
            var y = (Screen.height - screen.y) / scale;
            if (screen.z < 0f)
            {
                // Behind the camera: the screen position is mirrored, so pin the marker to the bottom edge.
                x = UiTheme.Width - x;
                y = UiTheme.Height - k_EdgeMargin;
            }

            x = Mathf.Clamp(x, k_EdgeMargin, UiTheme.Width - k_EdgeMargin);
            y = Mathf.Clamp(y, k_EdgeMargin + 40f, UiTheme.Height - k_EdgeMargin);

            var distance = Mathf.RoundToInt(Vector3.Distance(camera.transform.position, world));
            var previous = GUI.color;
            GUI.color = UiTheme.PrintYellow;
            UiTheme.Shadowed(new Rect(x - 60f, y - 22f, 120f, 24f), "◆", m_MarkerStyle, 1f);
            UiTheme.Shadowed(new Rect(x - 60f, y - 2f, 120f, 20f), $"{distance} m", m_MarkerStyle, 1f);
            GUI.color = previous;
        }
    }
}
