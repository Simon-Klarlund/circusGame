using CircusGame.DayNight;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Night
{
    /// <summary>
    /// The one place where the night factory meets the day/night cycle (milestone 3 spec, section 8): the back room
    /// works as a factory only at night (#29). Every machine reads the synced cycle and tells its own factory (the
    /// real one on the host, the mirror on clients), so prompts are right everywhere and the host refuses by day.
    /// In the Editor and development builds the host can press F9 to keep the factory open by day for testing,
    /// because waiting 20 minutes for night is too slow; the switch is sent to clients with the factory state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NightDirector : MonoBehaviour
    {
        InputAction m_ToggleForcedOpen;
        bool m_WasNight;
        BackRoomFactory m_SeenFactory;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                return;
            }

            // Created in code like the drop key, so the shared .inputactions asset stays untouched.
            m_ToggleForcedOpen = new InputAction("ForceFactoryOpen", InputActionType.Button);
            m_ToggleForcedOpen.AddBinding("<Keyboard>/f9");
            m_ToggleForcedOpen.Enable();
        }

        void OnDestroy()
        {
            m_ToggleForcedOpen?.Dispose();
            m_ToggleForcedOpen = null;
        }

        void Update()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;
            if (factory == null)
            {
                return;
            }

            // Without a running cycle (it starts with the session) the factory stays open rather than locking players out.
            var cycle = DayNightCycle.Current;
            var isNight = cycle == null || !cycle.IsRunning || cycle.State.IsNight;
            factory.SetNight(isNight);

            // Customers want their full demand again every new night. The host decides; clients get it with the state.
            if (factory != m_SeenFactory)
            {
                m_SeenFactory = factory;
                m_WasNight = isNight;
            }
            else if (isNight && !m_WasNight && network.IsAuthority)
            {
                factory.StartNewNight();
            }

            else if (!isNight && m_WasNight && network.IsAuthority)
            {
                // Morning: the crew expects a wage again (#36).
                factory.StartNewMorning();
            }

            m_WasNight = isNight;

            if (network.IsAuthority && m_ToggleForcedOpen != null && m_ToggleForcedOpen.WasPressedThisFrame())
            {
                factory.SetForcedOpen(!factory.ForcedOpen);
            }
        }
    }
}
