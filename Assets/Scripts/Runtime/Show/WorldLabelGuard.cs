using CircusGame.UI;
using Unity.Netcode;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Keeps a world <see cref="TextMesh"/> label honest (#342): the font shader ignores depth, so the label is hidden
    /// when walls are in the way, when seen from behind (mirrored text), when far away, and behind the menus.
    /// </summary>
    sealed class WorldLabelGuard : MonoBehaviour
    {
        const float k_MaxDistance = 60f;
        const float k_ProbeInset = 0.3f;
        const int k_CheckEvery = 5;

        Renderer m_Renderer;
        int m_Stagger;

        void Awake()
        {
            m_Renderer = GetComponent<Renderer>();
            m_Stagger = Random.Range(0, k_CheckEvery);
        }

        void LateUpdate()
        {
            // Spread the raycasts over a few frames; the label keeps its last state in between.
            if ((Time.frameCount + m_Stagger) % k_CheckEvery != 0)
            {
                return;
            }

            m_Renderer.enabled = IsVisible();
        }

        bool IsVisible()
        {
            var manager = NetworkManager.Singleton;
            var camera = Camera.main;
            if (camera == null || manager == null || !manager.IsListening || UiMenus.LobbyOpen)
            {
                return false;
            }

            var toCamera = camera.transform.position - transform.position;
            // TextMesh reads from its -z side.
            if (toCamera.sqrMagnitude > k_MaxDistance * k_MaxDistance || Vector3.Dot(toCamera, -transform.forward) <= 0f)
            {
                return false;
            }

            // From the cab, anything below eye height is behind the dash, which has no collider for the linecast (#364).
            var truck = CircusGame.Vehicles.TruckController.Current;
            if (truck != null && toCamera.y > 0.3f)
            {
                var seat = truck.SeatOf(manager.LocalClientId);
                if (seat >= 0 && seat < CircusGame.Vehicles.TruckLayout.CabSeats)
                {
                    return false;
                }
            }

            var probe = transform.position + toCamera.normalized * k_ProbeInset;
            return !Physics.Linecast(camera.transform.position, probe, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
