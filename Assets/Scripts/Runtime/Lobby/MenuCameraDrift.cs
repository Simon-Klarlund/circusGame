using CircusGame.Networking;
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
        const float k_BobMetres = 0.6f;
        const float k_SwingDegrees = 28f;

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

            var target = GreyboxLevel.OverviewCameraTarget;
            if (!m_Measured)
            {
                var start = GreyboxLevel.OverviewCameraPosition - target;
                m_StartAngle = Mathf.Atan2(start.z, start.x) * Mathf.Rad2Deg;
                m_Radius = new Vector2(start.x, start.z).magnitude;
                m_Height = start.y;
                m_Time = 0f;
                m_Measured = true;
            }

            m_Time += Time.unscaledDeltaTime;

            // Swing back and forth instead of a full circle, so the shot never ends up behind the back yard.
            var angle = (m_StartAngle + Mathf.Sin(m_Time * k_DegreesPerSecond * Mathf.Deg2Rad) * k_SwingDegrees) * Mathf.Deg2Rad;
            var offset = new Vector3(Mathf.Cos(angle) * m_Radius, m_Height + Mathf.Sin(m_Time * 0.35f) * k_BobMetres, Mathf.Sin(angle) * m_Radius);
            camera.transform.position = target + offset;
            camera.transform.LookAt(target + Vector3.up * 2f);
        }
    }
}
