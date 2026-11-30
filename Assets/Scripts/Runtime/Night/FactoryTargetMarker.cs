using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Tags a collider in the back room as a <see cref="FactoryTarget"/>. The local player's interactor finds it with a
    /// raycast, and the server uses its position to check that a player who asks to use it is standing close enough.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FactoryTargetMarker : MonoBehaviour
    {
        static readonly Dictionary<FactoryTarget, FactoryTargetMarker> s_Markers =
            new Dictionary<FactoryTarget, FactoryTargetMarker>();

        [SerializeField] FactoryTarget m_Target;

        public FactoryTarget Target => m_Target;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Markers.Clear();

        /// <summary>Finds the marker for a target in the running level.</summary>
        public static bool TryGet(FactoryTarget target, out FactoryTargetMarker marker) =>
            s_Markers.TryGetValue(target, out marker) && marker != null;

        public void Initialize(FactoryTarget target)
        {
            m_Target = target;
            Register();
        }

        void OnEnable() => Register();

        void OnDisable()
        {
            if (s_Markers.TryGetValue(m_Target, out var registered) && registered == this)
            {
                s_Markers.Remove(m_Target);
            }
        }

        void Register()
        {
            if (m_Target != FactoryTarget.None && isActiveAndEnabled)
            {
                s_Markers[m_Target] = this;
            }
        }
    }
}
