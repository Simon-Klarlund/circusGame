using CircusGame.DayNight;
using CircusGame.Night;
using CircusGame.Player;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The "Kort" page of the phone (#85, TM-1, TM-2, #492): the same map as the full-screen one (<see cref="TownMapPanel"/>,
    /// zoomed in on the player at first) filling the page, with the buyers' list under it. Clicks set the local waypoint or pins.
    /// Drawn by <see cref="PhoneMenu"/>.
    /// </summary>
    public sealed class PhoneMapPage
    {
        const float k_MapHeight = 340f;

        readonly TownMapPanel m_Panel = new TownMapPanel(260f);

        public void Draw()
        {
            var area = GUILayoutUtility.GetRect(0f, k_MapHeight, GUILayout.ExpandWidth(true));
            m_Panel.Draw(area);
            var row = GUILayoutUtility.GetRect(0f, 28f, GUILayout.ExpandWidth(true));
            m_Panel.DrawToolbar(row);

            var factory = BackRoomNetwork.Current != null ? BackRoomNetwork.Current.Factory : null;
            var cycle = DayNightCycle.Current;
            DrawLegend(factory, cycle != null && cycle.IsRunning && cycle.State.IsNight);
        }

        static void DrawLegend(BackRoomFactory factory, bool isNight)
        {
            GUILayout.Space(6f);
            GUILayout.Label("Buyers", UiTheme.Heading);
            for (var i = 0; i < CustomerDefinition.All.Count; i++)
            {
                var customer = CustomerDefinition.All[i];
                string status;
                if (!isNight)
                {
                    status = "opens tonight";
                }
                else if (factory == null)
                {
                    status = "unknown";
                }
                else
                {
                    var left = factory.DemandLeft(i);
                    status = left > 0 ? $"wants {left} more packs" : "has had enough tonight";
                }

                var place = System.Array.Find(TownMap.Places, p => p.DropOffIndex == i);
                GUILayout.Label($"{place.Name} · {place.Hint} — {customer.Wish} · {status}", UiTheme.Small);
            }

            GUILayout.Label("Wheel: zoom. Drag: move the map. Click a place to set a waypoint (click it again to clear it). Click bare ground to drop a pin, click the pin to remove it. Right-click sets a waypoint anywhere. Press M outside the phone for the big map.", UiTheme.Small);
        }

        /// <summary>Draws the waypoint to the chosen place or point (even with the phone away) and clears it on arrival. Call from OnGUI.</summary>
        public static void DrawWaypoint()
        {
            var nav = MapState.Nav;
            if (!nav.HasTarget)
            {
                return;
            }

            var cycle = DayNightCycle.Current;
            if (nav.ClearIfGoneHome(cycle != null && cycle.IsRunning && cycle.State.IsNight))
            {
                return;
            }

            var player = FirstPersonPlayer.Local;
            if (player != null && nav.UpdateReached(player.transform.position.x, player.transform.position.z))
            {
                return;
            }

            UiTheme.Apply();
            UiTheme.BeginScaled();
            MissionHud.Waypoint("map", new Vector3(nav.TargetX, 3f, nav.TargetZ));
        }
    }
}
