using System;

namespace CircusGame.EasterEggs
{
    /// <summary>
    /// The hidden floor plate behind the creaky house. Standing on it fills a progress; at
    /// <see cref="EasterEggTuning.PlateSecondsToOpen"/> the hatch clicks open and stays open for the rest of the
    /// session, for every player. The progress drains while nobody stands there, so a quick walk-over does nothing.
    /// </summary>
    public sealed class PressurePlate
    {
        float m_Progress;

        /// <summary>Seconds of standing collected so far, 0 up to the opening time.</summary>
        public float Progress => m_Progress;

        /// <summary>True once the hatch has opened. It never closes again.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Advances the plate. Returns true on the tick that opens the hatch.</summary>
        public bool Tick(float deltaSeconds, bool someoneOnPlate)
        {
            if (IsOpen || deltaSeconds <= 0f)
            {
                return false;
            }

            if (someoneOnPlate)
            {
                m_Progress = Math.Min(EasterEggTuning.PlateSecondsToOpen, m_Progress + deltaSeconds);
                if (m_Progress >= EasterEggTuning.PlateSecondsToOpen)
                {
                    IsOpen = true;
                    return true;
                }
            }
            else
            {
                m_Progress = Math.Max(0f, m_Progress - deltaSeconds * EasterEggTuning.PlateDrainFactor);
            }

            return false;
        }

        /// <summary>Sets the open state from the host's message on a client.</summary>
        public void Load(bool isOpen)
        {
            IsOpen = isOpen;
            m_Progress = isOpen ? EasterEggTuning.PlateSecondsToOpen : 0f;
        }

        /// <summary>Back to shut, for a new session.</summary>
        public void Reset() => Load(false);
    }
}
