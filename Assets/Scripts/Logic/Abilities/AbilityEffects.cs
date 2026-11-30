using System;
using System.Collections.Generic;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The timed effects that are running, per player and kind. Every machine fills its own copy from the "used"
    /// message, so any system can ask "does this player have a show bonus right now?". Using the same effect again
    /// refreshes it instead of stacking (EV-6).
    /// </summary>
    public sealed class AbilityEffects
    {
        struct Running
        {
            public double Until;
            public float Magnitude;
        }

        readonly Dictionary<(ulong, AbilityEffectKind), Running> m_Running = new Dictionary<(ulong, AbilityEffectKind), Running>();

        public void Activate(ulong clientId, AbilityDefinition ability, double now)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            if (ability.Effect == AbilityEffectKind.None || ability.DurationSeconds <= 0f)
            {
                return;
            }

            m_Running[(clientId, ability.Effect)] = new Running { Until = now + ability.DurationSeconds, Magnitude = ability.Magnitude };
        }

        /// <summary>The strength of a running effect, or 0 when it isn't running.</summary>
        public float Magnitude(ulong clientId, AbilityEffectKind kind, double now)
        {
            if (m_Running.TryGetValue((clientId, kind), out var running))
            {
                if (running.Until > now)
                {
                    return running.Magnitude;
                }

                m_Running.Remove((clientId, kind));
            }

            return 0f;
        }

        public bool IsActive(ulong clientId, AbilityEffectKind kind, double now) => Magnitude(clientId, kind, now) > 0f;

        public void RemovePlayer(ulong clientId)
        {
            foreach (AbilityEffectKind kind in Enum.GetValues(typeof(AbilityEffectKind)))
            {
                m_Running.Remove((clientId, kind));
            }
        }

        public void Clear() => m_Running.Clear();
    }
}
