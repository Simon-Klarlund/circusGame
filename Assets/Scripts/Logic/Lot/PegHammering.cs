using System;
using System.Collections.Generic;

namespace CircusGame.Lot
{
    /// <summary>
    /// The optional peg-hammering minigame on top of raising the tent (LOT-5, #260). One player holds the mast with E; the
    /// others hammer pegs in time with a shared beat. A hammerer who hit on the beat lately counts as one more worker with
    /// the same helper share as a player holding E, so this adds no new speed numbers (CH-18): it is only the rhythm window.
    /// The client sends where in the beat it clicked (0 to 1) and the host judges it, so network lag doesn't ruin the timing.
    /// </summary>
    public sealed class PegHammering
    {
        /// <summary>Seconds between two beats.</summary>
        public const float BeatSeconds = 0.9f;

        /// <summary>A click this close to a beat (seconds, either side) is on the beat.</summary>
        public const float GoodWindowSeconds = 0.22f;

        /// <summary>A hammerer keeps counting as a worker this long after a good hit (a bit over one beat, so steady hitting never gaps).</summary>
        public const float ActiveSeconds = 1.4f;

        /// <summary>Two good hits closer than this many seconds count once, so mashing the button doesn't help.</summary>
        public const float MinGapSeconds = 0.45f;

        readonly Dictionary<ulong, double> m_LastGood = new Dictionary<ulong, double>();

        /// <summary>Where in the beat a moment falls: 0 is on the beat, 0.5 is halfway to the next.</summary>
        public static float BeatPhase(double seconds)
        {
            var phase = (seconds % BeatSeconds) / BeatSeconds;
            return (float)(phase < 0 ? phase + 1.0 : phase);
        }

        /// <summary>Whether a click at this beat phase (0 to 1) is on the beat.</summary>
        public static bool OnBeat(float phase)
        {
            var wrapped = phase - (float)Math.Floor(phase);
            var distance = Math.Min(wrapped, 1f - wrapped) * BeatSeconds;
            return distance <= GoodWindowSeconds;
        }

        /// <summary>A hammer swing by <paramref name="client"/> at beat phase <paramref name="phase"/> at host time <paramref name="now"/>. True for a good hit.</summary>
        public bool Hit(ulong client, float phase, double now)
        {
            if (!OnBeat(phase))
            {
                return false;
            }

            if (m_LastGood.TryGetValue(client, out var last) && now - last < MinGapSeconds)
            {
                return false;
            }

            m_LastGood[client] = now;
            return true;
        }

        /// <summary>Fills <paramref name="result"/> with the clients whose last good hit is recent enough to count as workers.</summary>
        public void ActiveClients(double now, ISet<ulong> exclude, List<ulong> result)
        {
            result.Clear();
            foreach (var pair in m_LastGood)
            {
                if (now - pair.Value <= ActiveSeconds && (exclude == null || !exclude.Contains(pair.Key)))
                {
                    result.Add(pair.Key);
                }
            }
        }

        public void Remove(ulong client) => m_LastGood.Remove(client);

        public void Clear() => m_LastGood.Clear();
    }
}
