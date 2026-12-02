using System.Collections.Generic;

namespace CircusGame.Progress
{
    /// <summary>The crew's milestone trophies (issue #10, NS-5), packed as one bit per <see cref="Trophy"/>.</summary>
    public sealed class TrophyCase
    {
        /// <summary>How many trophies exist. Bits above them are ignored.</summary>
        public const int Count = (int)Trophy.Headliner + 1;

        const uint k_KnownBits = (1u << Count) - 1u;

        public uint Mask { get; private set; }

        public bool Has(Trophy trophy) => (Mask & Bit(trophy)) != 0;

        /// <summary>How many trophies are won.</summary>
        public int Won
        {
            get
            {
                var won = 0;
                foreach (var unused in All)
                {
                    won++;
                }

                return won;
            }
        }

        /// <summary>Every trophy won, in enum order.</summary>
        public IEnumerable<Trophy> All
        {
            get
            {
                for (var i = 0; i < Count; i++)
                {
                    if ((Mask & (1u << i)) != 0)
                    {
                        yield return (Trophy)i;
                    }
                }
            }
        }

        /// <summary>Adds a trophy. Returns false if the crew already had it.</summary>
        public bool TryAdd(Trophy trophy)
        {
            var bit = Bit(trophy);
            if (bit == 0 || (Mask & bit) != 0)
            {
                return false;
            }

            Mask |= bit;
            return true;
        }

        /// <summary>Takes over a saved or synced mask, dropping bits no trophy uses.</summary>
        public void Restore(uint mask) => Mask = mask & k_KnownBits;

        static uint Bit(Trophy trophy) => (int)trophy < Count ? 1u << (int)trophy : 0u;
    }
}
