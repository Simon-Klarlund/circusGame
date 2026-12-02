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

            // The old intro has many small steps, so its objective line slides in but does not use the banner.
            MissionHud.Objective("intro", script.Objective, false);
            if (script.Marker != IntroLocation.None)
            {
                MissionHud.Waypoint("intro", IntroLocations.PositionOf(script.Marker) + Vector3.up * k_MarkerHeight);
            }

            DrawDialogue(network);

            if (network.IsAuthority && Debug.isDebugBuild)
            {
                UiTheme.Shadowed(new Rect(12f, UiTheme.Height - 28f, 360f, 20f), "F10: skip intro (host)", UiTheme.Hint, 1f);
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
                var hint = network.LocalPlayerCanTalk() ? "E: continue" : "Move closer to Stefan";
                UiTheme.KeyHints(UiTheme.Width * 0.5f, area.yMax + 26f, k_BoxWidth, hint);
            }
        }
    }
}
