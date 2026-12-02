using UnityEngine;
using UnityEngine.InputSystem;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Development keys on the host (debug builds and the Editor only) that hand out abilities without walking to their
    /// sources: F5 gives a common ability (NPC talk; the townsfolk give them for real since #74, F5 still works for testing), F6 a legendary one
    /// (easter egg), F7 a legendary one (jail) and PageUp the three pranks (#73). The drop-off sale already grants rare abilities for real. Created in
    /// code like the other dev keys, so the shared .inputactions asset stays untouched.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbilityDevKeys : MonoBehaviour
    {
        InputAction m_NpcTalk;
        InputAction m_EasterEgg;
        InputAction m_Jail;
        InputAction m_Pranks;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                return;
            }

            m_NpcTalk = Key("GrantNpcTalk", "<Keyboard>/f5");
            m_EasterEgg = Key("GrantEasterEgg", "<Keyboard>/f6");
            m_Jail = Key("GrantJail", "<Keyboard>/f7");
            m_Pranks = Key("GrantPranks", "<Keyboard>/pageUp");
        }

        static InputAction Key(string name, string binding)
        {
            var action = new InputAction(name, InputActionType.Button);
            action.AddBinding(binding);
            action.Enable();
            return action;
        }

        void OnDestroy()
        {
            m_NpcTalk?.Dispose();
            m_EasterEgg?.Dispose();
            m_Jail?.Dispose();
            m_Pranks?.Dispose();
        }

        void Update()
        {
            var network = AbilityNetwork.Current;
            if (m_NpcTalk == null || network == null || !network.IsAuthority)
            {
                return;
            }

            var me = network.LocalClientId;
            if (m_NpcTalk.WasPressedThisFrame())
            {
                network.GrantAbility(me, AbilitySource.NpcTalk);
            }

            if (m_EasterEgg.WasPressedThisFrame())
            {
                network.GrantAbility(me, AbilitySource.EasterEgg);
            }

            if (m_Jail.WasPressedThisFrame())
            {
                network.GrantAbility(me, AbilitySource.Jail);
            }

            if (m_Pranks.WasPressedThisFrame())
            {
                network.DevGrantPranks(me);
            }
        }
    }
}
