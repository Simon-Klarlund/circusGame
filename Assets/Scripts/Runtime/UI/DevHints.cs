using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The one place for developer key hints (F4, F10, F11/F12, ...): a stack in the HUD's dev-hint zone under the
    /// objective (<see cref="HudLayout.DevHints"/>, four rows). Callers add their line
    /// from OnGUI after <see cref="UiTheme.BeginScaled"/>, and only in dev builds.
    /// </summary>
    public static class DevHints
    {
        const float k_Row = 17f;

        static int s_Frame = -1;
        static int s_Row;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Frame = -1;
            s_Row = 0;
        }

        /// <summary>Draws one hint line under the previous ones this frame. Does nothing outside dev builds.</summary>
        public static void Add(string text)
        {
            if (!Debug.isDebugBuild || Event.current == null || Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (s_Frame != Time.frameCount)
            {
                s_Frame = Time.frameCount;
                s_Row = 0;
            }

            var zone = UiTheme.Hud.DevHints;
            if ((s_Row + 1) * k_Row > zone.Height)
            {
                return;
            }

            UiTheme.Shadowed(new Rect(zone.X, zone.Y + s_Row * k_Row, zone.Width, 20f), text, UiTheme.Hint, 1f);
            s_Row++;
        }
    }
}
