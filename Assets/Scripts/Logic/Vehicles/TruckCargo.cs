using System;

namespace CircusGame.Vehicles
{
    /// <summary>
    /// The open cargo area on the truck's bed (#79): visible to everyone, for legal goods only (rolling paper crates and the
    /// crew's ladders). It is separate from the hidden crate (<see cref="TruckStash"/>) and never illegal: the police bear
    /// doesn't look in it and nothing in it can be confiscated (TR-6). Each unit takes one slot; the number of slots grows
    /// with the truck level. Plain C#; the server owns the real one.
    /// </summary>
    public sealed class TruckCargo
    {
        const int k_GoodKinds = 3;

        readonly int[] m_Counts = new int[k_GoodKinds];
        int m_Capacity;

        public TruckCargo(int capacity = TruckStyleTuning.Level1CargoSlots)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The cargo area must have at least one slot.");
            }

            m_Capacity = capacity;
        }

        /// <summary>Raised after every change.</summary>
        public event Action Changed;

        /// <summary>Cargo is legal by definition (TR-6): the bear never confiscates it.</summary>
        public static bool IsIllegal => false;

        public int Capacity => m_Capacity;

        /// <summary>Slots in use.</summary>
        public int Count
        {
            get
            {
                var total = 0;
                for (var i = 1; i < k_GoodKinds; i++)
                {
                    total += m_Counts[i];
                }

                return total;
            }
        }

        public bool IsFull => Count >= m_Capacity;

        public int SlotsFree => Math.Max(0, m_Capacity - Count);

        public int CountOf(CargoGood good) => IsKnown(good) ? m_Counts[(int)good] : 0;

        /// <summary>Puts one unit in, if there is a free slot.</summary>
        public bool TryAdd(CargoGood good)
        {
            if (!IsKnown(good) || IsFull)
            {
                return false;
            }

            m_Counts[(int)good]++;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes one unit out. False if there is none.</summary>
        public bool TryRemove(CargoGood good)
        {
            if (!IsKnown(good) || m_Counts[(int)good] < 1)
            {
                return false;
            }

            m_Counts[(int)good]--;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Makes sure at least <paramref name="wanted"/> units of the good are in, as far as there is room (the crew's
        /// ladders ride along on their own). Never removes anything. Returns how many were added.
        /// </summary>
        public int EnsureAtLeast(CargoGood good, int wanted)
        {
            if (!IsKnown(good))
            {
                return 0;
            }

            var added = 0;
            while (m_Counts[(int)good] < wanted && !IsFull)
            {
                m_Counts[(int)good]++;
                added++;
            }

            if (added > 0)
            {
                Changed?.Invoke();
            }

            return added;
        }

        /// <summary>
        /// A new size for a bigger truck. Goods already in stay, even if the area is now smaller than what it holds
        /// (the same rule as <see cref="TruckStash.SetCapacities"/>).
        /// </summary>
        public void SetCapacity(int capacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The cargo area must have at least one slot.");
            }

            if (capacity == m_Capacity)
            {
                return;
            }

            m_Capacity = capacity;
            Changed?.Invoke();
        }

        /// <summary>A client copying the server's state.</summary>
        public void Load(int capacity, int paperCrates, int ladders)
        {
            m_Capacity = Math.Max(1, capacity);
            m_Counts[(int)CargoGood.PaperCrate] = Math.Max(0, paperCrates);
            m_Counts[(int)CargoGood.Ladder] = Math.Max(0, ladders);
            Changed?.Invoke();
        }

        /// <summary>True if a player at this spot in the truck's space (m) is close enough to the bed to use the cargo area.</summary>
        public static bool IsNearBed(float x, float y, float z) =>
            Math.Abs(x) <= TruckStyleTuning.CargoReachX
            && z <= TruckStyleTuning.CargoReachFrontZ
            && z >= TruckStyleTuning.CargoReachBackZ
            && y >= TruckStyleTuning.CargoReachMinY
            && y <= TruckStyleTuning.CargoReachMaxY;

        static bool IsKnown(CargoGood good) => good > CargoGood.None && (int)good < k_GoodKinds;
    }
}
