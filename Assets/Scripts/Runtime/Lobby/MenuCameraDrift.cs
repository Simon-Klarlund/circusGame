using CircusGame.DayNight;
using CircusGame.Networking;
using CircusGame.Show;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Lobby
{
    /// <summary>
    /// Keeps the shot behind the main menu alive (CH-2): while offline, the menu camera circles the tent slowly and
    /// bobs a little, starting from the overview spot <c>GameBootstrap</c> puts it at. It lets go of the camera as
    /// soon as a session starts or the camera is parented to a player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        const float k_DegreesPerSecond = 1.6f;
        const float k_BobMetres = 0.35f;
        const float k_SwingDegrees = 20f;

        // MM-1: a lower, closer shot of the big top with the town behind it, instead of the high overview of the lot.
        const float k_Radius = 31f;
        const float k_Height = 5.5f;
        const float k_LookHeight = 7f;

        // Just after sunset on day 1: the sky still glows and the string lights are on (MM-1, ST-2).
        static readonly DayNightState k_Dusk = new DayNightState(1, DayPhase.Night, 0.035, 0.0);

        float m_StartAngle;
        float m_Radius;
        float m_Height;
        float m_Time;
        bool m_Measured;

        void LateUpdate()
        {
            var session = SessionService.Current;
            var camera = Camera.main;
            if (session == null || session.State != SessionState.Offline || camera == null || camera.transform.parent != null)
            {
                // Measure again from wherever the camera is put back next time (GameBootstrap resets it on leave).
                m_Measured = false;
                return;
            }

            DayNightCycle.MenuPreview = k_Dusk;
            var target = ShowArena.RingCenter;
            if (!m_Measured)
            {
                // Keep the overview's direction (from the south-west, towards the town and the clock tower).
                var start = GreyboxLevel.OverviewCameraPosition - target;
                m_StartAngle = Mathf.Atan2(start.z, start.x) * Mathf.Rad2Deg;
                m_Radius = k_Radius;
                m_Height = k_Height;
                m_Time = 0f;
                m_Measured = true;
            }

            m_Time += Time.unscaledDeltaTime;

            // Swing back and forth instead of a full circle, so the shot never ends up behind the back yard.
            var angle = (m_StartAngle + Mathf.Sin(m_Time * k_DegreesPerSecond * Mathf.Deg2Rad) * k_SwingDegrees) * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Cos(angle) * m_Radius, m_Height + Mathf.Sin(m_Time * 0.35f) * k_BobMetres, Mathf.Sin(angle) * m_Radius);
            camera.transform.position = target + offset;
            camera.transform.LookAt(target + Vector3.up * k_LookHeight);
        }
    }
}
