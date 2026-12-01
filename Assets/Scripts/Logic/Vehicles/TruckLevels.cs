using System;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The truck's level (#76). Level 2 is needed to leave Braila (Q36), together with crew level 3 and the first debt
    /// payment. A bigger truck carries more packs per trip, so it sells more at night (Q28). Plain C#; the server owns
    /// the real level on <see cref="TruckController"/>. More levels after Braila are just more rows in the table.
    /// </summary>
    public sealed class TruckLevels
    {
        /// <summary>The truck level Q36 asks for before the crew may leave Braila.</summary>
        public const int RequiredToLeaveBraila = 2;

        /// <summary>The levels in the demo [guess, T1–T4]. Row i is level i + 1.</summary>
        public static readonly TruckLevelSpec[] DemoLevels =
        {
            new TruckLevelSpec(1, TruckStash.DefaultCapacity, TruckStash.DefaultUpgradedCapacity, 1f, TruckStyleTuning.Level1CargoSlots),
            new TruckLevelSpec(2, 12, 16, 1.25f, TruckStyleTuning.Level2CargoSlots),
        };

        readonly TruckLevelSpec[] m_Levels;

        public TruckLevels() : this(DemoLevels)
        {
        }

        public TruckLevels(TruckLevelSpec[] levels)
        {
            if (levels == null || levels.Length == 0)
            {
                throw new ArgumentException("A truck needs at least one level.", nameof(levels));
            }

            m_Levels = (TruckLevelSpec[])levels.Clone();
            Level = 1;
        }

        /// <summary>Raised after the level went up.</summary>
        public event Action Changed;

        /// <summary>1-based current level.</summary>
        public int Level { get; private set; }

        public int MaxLevel => m_Levels.Length;

        public bool IsMaxLevel => Level >= MaxLevel;

        public TruckLevelSpec Current => m_Levels[Level - 1];

        /// <summary>True once the truck is good enough to leave Braila (Q36).</summary>
        public bool CanLeaveBraila => Level >= RequiredToLeaveBraila;

        /// <summary>The spec for <paramref name="level"/>, clamped to the table, so clients can show what a level gives.</summary>
        public TruckLevelSpec Get(int level) => m_Levels[Math.Max(1, Math.Min(MaxLevel, level)) - 1];

        /// <summary>Goes up one level, for example after the shop sold it. False at the top level.</summary>
        public bool TryLevelUp()
        {
            if (IsMaxLevel)
            {
                return false;
            }

            Level++;
            Changed?.Invoke();
            return true;
        }
    }
}
