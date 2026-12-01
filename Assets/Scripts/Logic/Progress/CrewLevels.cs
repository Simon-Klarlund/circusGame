using System;

namespace CircusGame.Progress
{
    /// <summary>
    /// The crew's level, 1 to 3 in Braila (issue #60). Level 3 is needed to leave Braila (Q36). The crew earns crew XP
    /// together, as one shared number: a show (more for a successful one) and a night's work give XP, so the level
    /// follows how much the crew has played, not who did it (BR-1, BR-2). The numbers are guesses: a crew that plays
    /// well reaches level 3 around day 4 and a crew that struggles around day 7, before the money for leaving is
    /// ready (see docs/economy.md). Plain C#; the server owns the real one.
    /// </summary>
    public sealed class CrewLevels
    {
        public const int MinLevel = 1;

        /// <summary>The highest level in Braila.</summary>
        public const int MaxLevel = 3;

        /// <summary>The crew level Q36 asks for before the crew may leave Braila.</summary>
        public const int RequiredToLeaveBraila = 3;

        /// <summary>XP for a show that succeeded.</summary>
        public const int ShowSuccessXp = 3;

        /// <summary>XP for a show that failed. Failing is content (Søjle), so it still teaches the crew something.</summary>
        public const int ShowFailXp = 1;

        /// <summary>XP for a night in which the crew sold at least one pack.</summary>
        public const int NightXp = 2;

        /// <summary>Total XP for level 2.</summary>
        public const int LevelTwoAtXp = 8;

        /// <summary>Total XP for level 3.</summary>
        public const int LevelThreeAtXp = 20;

        int m_Xp;

        /// <summary>Raised after the XP changed.</summary>
        public event Action Changed;

        public int Xp => m_Xp;

        public int Level => LevelForXp(m_Xp);

        public bool IsMaxLevel => Level >= MaxLevel;

        /// <summary>True once the crew is good enough to leave Braila (Q36).</summary>
        public bool CanLeaveBraila => Level >= RequiredToLeaveBraila;

        /// <summary>XP still needed for the next level, or 0 at the top.</summary>
        public int XpToNextLevel => IsMaxLevel ? 0 : XpForLevel(Level + 1) - m_Xp;

        public static int LevelForXp(int xp)
        {
            if (xp >= LevelThreeAtXp)
            {
                return 3;
            }

            return xp >= LevelTwoAtXp ? 2 : 1;
        }

        /// <summary>Total XP at which <paramref name="level"/> starts.</summary>
        public static int XpForLevel(int level)
        {
            switch (Math.Max(MinLevel, Math.Min(MaxLevel, level)))
            {
                case 1:
                    return 0;
                case 2:
                    return LevelTwoAtXp;
                default:
                    return LevelThreeAtXp;
            }
        }

        public void AddXp(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "XP kan ikke være negativt.");
            }

            if (amount == 0)
            {
                return;
            }

            m_Xp = checked(m_Xp + amount);
            Changed?.Invoke();
        }

        /// <summary>Gives XP for a finished show.</summary>
        public void AwardShow(bool success) => AddXp(success ? ShowSuccessXp : ShowFailXp);

        /// <summary>Gives XP for a night the crew worked.</summary>
        public void AwardNight() => AddXp(NightXp);

        /// <summary>Clients: takes over the XP the host sent.</summary>
        public void SetXp(int xp)
        {
            var value = Math.Max(0, xp);
            if (value == m_Xp)
            {
                return;
            }

            m_Xp = value;
            Changed?.Invoke();
        }
    }
}
