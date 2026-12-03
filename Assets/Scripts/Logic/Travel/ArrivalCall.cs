using CircusGame.Economy;

namespace CircusGame.Travel
{
    /// <summary>
    /// The old truck phone that rings on the drive into Braila (AR-5): Uncle Viorel, who is owed the whole debt, calls once
    /// the truck is part of the way in. Plain state machine so every machine can run its own copy from the synced trip
    /// (phase and metres), with no extra message. The call starts once per drive and runs to its last line.
    /// </summary>
    public sealed class ArrivalCall
    {
        /// <summary>The caller's name on the call card.</summary>
        public const string Caller = "Uncle Viorel";

        /// <summary>His poster portrait under <c>Resources/Portraits</c>.</summary>
        public const string Portrait = "UncleViorel";

        /// <summary>Where on the drive the phone starts ringing, 0 to 1 of the arrival route.</summary>
        public const float RingAtProgress = 0f; // the drive through town is short (#496), so the phone rings as it starts

        /// <summary>How long the phone rings before he speaks (s).</summary>
        public const float RingSeconds = 3f;

        /// <summary>How long each of his lines stays up (s).</summary>
        public const float LineSeconds = 5f;

        static readonly string[] k_Lines =
        {
            $"Hello, idiots. It is Viorel. You still owe me {BrailaEconomy.TotalDebtLei:N0} lei.",
            "I hear you are going to build a circus. Good. A circus makes money. Money makes me happy.",
            "Park on the lot, put up the tent and read the book in the glovebox. Don't make me come out there.",
        };

        float m_Seconds = -1f;
        bool m_Done;

        /// <summary>How many lines he speaks.</summary>
        public static int LineCount => k_Lines.Length;

        /// <summary>True from the first ring until the last line has been shown.</summary>
        public bool IsActive => m_Seconds >= 0f && !m_Done;

        /// <summary>True while the phone rings and he has not picked up yet.</summary>
        public bool IsRinging => IsActive && m_Seconds < RingSeconds;

        /// <summary>True once the whole call has played.</summary>
        public bool IsFinished => m_Done;

        /// <summary>Seconds since the phone started ringing, or -1 outside the call.</summary>
        public float SecondsIn => IsActive ? m_Seconds : -1f;

        /// <summary>The index of the line shown now, or -1 while ringing or outside the call.</summary>
        public int LineIndex
        {
            get
            {
                if (!IsActive || m_Seconds < RingSeconds)
                {
                    return -1;
                }

                var index = (int)((m_Seconds - RingSeconds) / LineSeconds);
                return index < k_Lines.Length ? index : -1;
            }
        }

        /// <summary>How far through the current line, 0 to 1 (for the typing effect).</summary>
        public float LineProgress01 => LineIndex < 0 ? 0f : ((m_Seconds - RingSeconds) % LineSeconds) / LineSeconds;

        /// <summary>The line to show now, or null while ringing or outside the call.</summary>
        public string CurrentLine
        {
            get
            {
                if (!IsActive || m_Seconds < RingSeconds)
                {
                    return null;
                }

                var index = (int)((m_Seconds - RingSeconds) / LineSeconds);
                return index < k_Lines.Length ? k_Lines[index] : null;
            }
        }

        /// <summary>
        /// Advances the call by <paramref name="dt"/>. It only runs while driving the arrival (<paramref name="arrivalDriving"/>)
        /// and starts when <paramref name="progress01"/> passes <see cref="RingAtProgress"/>. Leaving the driving phase resets it.
        /// </summary>
        public void Tick(bool arrivalDriving, float progress01, float dt)
        {
            if (!arrivalDriving)
            {
                m_Seconds = -1f;
                m_Done = false;
                return;
            }

            if (m_Done)
            {
                return;
            }

            if (m_Seconds < 0f)
            {
                if (progress01 >= RingAtProgress)
                {
                    m_Seconds = 0f;
                }

                return;
            }

            m_Seconds += dt;
            if (m_Seconds >= RingSeconds + k_Lines.Length * LineSeconds)
            {
                m_Done = true;
            }
        }
    }
}
