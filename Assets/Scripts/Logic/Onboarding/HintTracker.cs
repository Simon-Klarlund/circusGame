using System;
using System.Collections.Generic;
using System.Text;

namespace CircusGame.Onboarding
{
    /// <summary>
    /// Decides which onboarding hint card shows (OB-1, OB-2). Engine-free and purely local: every player has their
    /// own tracker, fed by what their own client already sees (the host decides the game state, the hints only read
    /// it), so nothing is sent over the network and each player sees their own hints. A hint shows once: pressing
    /// F1 or letting the card run out marks it seen, and the seen set is saved per machine.
    /// <para>
    /// The HUD calls <see cref="Request"/> a few times a second for every hint whose situation applies right now.
    /// Requests queue up; a queued hint that stops being requested is dropped after <see cref="HintTuning.StaleSeconds"/>
    /// without being marked seen, so it comes back the next time the situation applies.
    /// </para>
    /// </summary>
    public sealed class HintTracker
    {
        readonly HashSet<HintId> m_Seen = new HashSet<HintId>();
        readonly List<HintId> m_Queue = new List<HintId>();
        readonly Dictionary<HintId, float> m_LastRequested = new Dictionary<HintId, float>();
        float m_Clock;
        float m_ShownFor;
        float m_Gap;

        public HintTracker(bool enabled = true, string seen = null)
        {
            Enabled = enabled;
            LoadSeen(seen);
        }

        /// <summary>False when the player turned all hints off (F2 or the settings).</summary>
        public bool Enabled { get; private set; }

        /// <summary>The card to draw, or <see cref="HintId.None"/>. Stays None while <see cref="Paused"/>.</summary>
        public HintId Current { get; private set; }

        /// <summary>
        /// True while something else needs the screen (a menu, the rolling panel, the intro's dialogue, sleeping).
        /// The card hides and its timer stops; nothing new starts.
        /// </summary>
        public bool Paused { get; set; }

        /// <summary>The card to draw this frame: <see cref="Current"/> unless paused.</summary>
        public HintId Visible => Paused ? HintId.None : Current;

        /// <summary>How far the current card is through its time, 0 to 1 (for a small timer bar).</summary>
        public float Progress => Current == HintId.None ? 0f : Math.Min(1f, m_ShownFor / HintTuning.ShowSeconds);

        public int QueuedCount => m_Queue.Count;

        /// <summary>Raised when the seen set or <see cref="Enabled"/> changes, so the caller can save.</summary>
        public event Action Changed;

        public bool IsSeen(HintId id) => m_Seen.Contains(id);

        /// <summary>The situation for <paramref name="id"/> applies right now. Returns true if it is (still) waiting or showing.</summary>
        public bool Request(HintId id)
        {
            if (!Enabled || id == HintId.None || m_Seen.Contains(id) || HintCatalog.Get(id) == null)
            {
                return false;
            }

            m_LastRequested[id] = m_Clock;
            if (Current != id && !m_Queue.Contains(id))
            {
                m_Queue.Add(id);
            }

            return true;
        }

        /// <summary>Advances the timers. Call once per frame with unscaled time.</summary>
        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
            {
                return;
            }

            m_Clock += deltaSeconds;
            DropStale();
            if (Paused || !Enabled)
            {
                return;
            }

            if (Current != HintId.None)
            {
                m_ShownFor += deltaSeconds;
                if (m_ShownFor >= HintTuning.ShowSeconds)
                {
                    Finish();
                }

                return;
            }

            if (m_Gap > 0f)
            {
                m_Gap -= deltaSeconds;
                return;
            }

            if (m_Queue.Count > 0)
            {
                Current = m_Queue[0];
                m_Queue.RemoveAt(0);
                m_ShownFor = 0f;
            }
        }

        /// <summary>The player pressed F1 on the visible card: it is seen and goes away.</summary>
        public bool Dismiss()
        {
            if (Visible == HintId.None)
            {
                return false;
            }

            Finish();
            return true;
        }

        /// <summary>Turns every hint on or off. Off clears the card and the queue (F2, "spring alle tips over").</summary>
        public void SetEnabled(bool enabled)
        {
            if (Enabled == enabled)
            {
                return;
            }

            Enabled = enabled;
            if (!enabled)
            {
                Current = HintId.None;
                m_Queue.Clear();
                m_LastRequested.Clear();
            }

            Changed?.Invoke();
        }

        /// <summary>Forgets which hints were seen and turns hints on again ("vis tips igen").</summary>
        public void ResetSeen()
        {
            m_Seen.Clear();
            m_Queue.Clear();
            m_LastRequested.Clear();
            Current = HintId.None;
            m_Gap = 0f;
            Enabled = true;
            Changed?.Invoke();
        }

        /// <summary>The seen set as a comma-separated list of numbers, for PlayerPrefs.</summary>
        public string SaveSeen()
        {
            var ids = new List<int>();
            foreach (var id in m_Seen)
            {
                ids.Add((int)id);
            }

            ids.Sort();
            var text = new StringBuilder();
            foreach (var id in ids)
            {
                if (text.Length > 0)
                {
                    text.Append(',');
                }

                text.Append(id);
            }

            return text.ToString();
        }

        /// <summary>Reads what <see cref="SaveSeen"/> wrote. Unknown or broken entries are skipped.</summary>
        public void LoadSeen(string seen)
        {
            m_Seen.Clear();
            if (string.IsNullOrEmpty(seen))
            {
                return;
            }

            foreach (var part in seen.Split(','))
            {
                if (int.TryParse(part.Trim(), out var number) && number != (int)HintId.None
                    && Enum.IsDefined(typeof(HintId), number))
                {
                    m_Seen.Add((HintId)number);
                }
            }
        }

        void Finish()
        {
            if (Current == HintId.None)
            {
                return;
            }

            m_Seen.Add(Current);
            m_LastRequested.Remove(Current);
            Current = HintId.None;
            m_ShownFor = 0f;
            m_Gap = HintTuning.GapSeconds;
            Changed?.Invoke();
        }

        void DropStale()
        {
            for (var i = m_Queue.Count - 1; i >= 0; i--)
            {
                var id = m_Queue[i];
                if (!m_LastRequested.TryGetValue(id, out var at) || m_Clock - at > HintTuning.StaleSeconds)
                {
                    m_Queue.RemoveAt(i);
                    m_LastRequested.Remove(id);
                }
            }
        }
    }
}
