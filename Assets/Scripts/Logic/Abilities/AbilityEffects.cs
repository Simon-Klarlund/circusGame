using System;
using System.Collections.Generic;

namespace CircusGame.Abilities
{
    /// <summary>One running effect, as sent to a late joiner.</summary>
    public readonly struct ActiveEffect
    {
        public ActiveEffect(ulong clientId, AbilityEffectKind kind, float secondsLeft, float magnitude)
        {
            ClientId = clientId;
            Kind = kind;
            SecondsLeft = secondsLeft;
            Magnitude = magnitude;
        }

        public ulong ClientId { get; }
        public AbilityEffectKind Kind { get; }
        public float SecondsLeft { get; }
        public float Magnitude { get; }
    }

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

        /// <summary>The effects still running at <paramref name="now"/>, for sending to a late joiner.</summary>
        public List<ActiveEffect> Snapshot(double now)
        {
            var list = new List<ActiveEffect>();
            foreach (var pair in m_Running)
            {
                if (pair.Value.Until > now)
                {
                    list.Add(new ActiveEffect(pair.Key.Item1, pair.Key.Item2, (float)(pair.Value.Until - now), pair.Value.Magnitude));
                }
            }

            return list;
        }

        /// <summary>
        /// Starts an effect that is already running with <paramref name="secondsLeft"/> to go (from a <see cref="Snapshot"/>).
        /// Returns false and changes nothing for an unknown or <c>None</c> kind, or a time or strength that isn't a
        /// finite, positive number.
        /// </summary>
        public bool Load(ulong clientId, AbilityEffectKind kind, float secondsLeft, float magnitude, double now)
        {
            if (kind == AbilityEffectKind.None || !Enum.IsDefined(typeof(AbilityEffectKind), kind) ||
                float.IsNaN(secondsLeft) || float.IsInfinity(secondsLeft) || secondsLeft <= 0f ||
                float.IsNaN(magnitude) || float.IsInfinity(magnitude) || magnitude < 0f)
            {
                return false;
            }

            m_Running[(clientId, kind)] = new Running { Until = now + secondsLeft, Magnitude = magnitude };
            return true;
        }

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
