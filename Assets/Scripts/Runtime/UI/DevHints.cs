using UnityEngine;

namespace CircusGame.UI
{
    /// <summary>
    /// The one place for developer key hints (F4, F10, F11/F12, ...): a stack in the top-left corner, clear of the
    /// waypoint (which clamps at least 80 px from the top), the hotbar and the bottom-left cards. Callers add their line
    /// from OnGUI after <see cref="UiTheme.BeginScaled"/>, and only in dev builds.
    /// </summary>
    public static class DevHints
    {
        const float k_Top = 8f;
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

            UiTheme.Shadowed(new Rect(12f, k_Top + s_Row * k_Row, 560f, 20f), text, UiTheme.Hint, 1f);
            s_Row++;
        }
    }
}
