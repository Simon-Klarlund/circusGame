using System;

namespace CircusGame.Night
{
    /// <summary>
    /// The pack holder next to the rolling table (#30): collects cigarettes of one blend until there are
    /// <see cref="CigarettesPerPack"/>, then they can be taken as a pack. The pack's quality is the average
    /// (spec, section 4.4). Plain data owned by <see cref="BackRoomFactory"/>.
    /// </summary>
    public sealed class PackHolder
    {
        public const int CigarettesPerPack = 10;

        public int Count { get; private set; }

        public Additive Additive { get; private set; }

        /// <summary>Sum of the qualities of the cigarettes in the holder.</summary>
        public int QualitySum { get; private set; }

        public bool IsFull => Count >= CigarettesPerPack;

        /// <summary>True when the holder has cigarettes of a different blend than <paramref name="additive"/>.</summary>
        public bool HoldsOtherBlend(Additive additive) => Count > 0 && Additive != additive;

        public bool CanAdd(NightItem cigarette) =>
            cigarette.Kind == NightItemKind.Cigarette && !IsFull && (Count == 0 || cigarette.Additive == Additive);

        public void Add(NightItem cigarette)
        {
            Additive = cigarette.Additive;
            QualitySum += cigarette.Quality;
            Count++;
        }

        /// <summary>
        /// Empties the holder and returns what was in it as a pack. A partial pack is allowed, so a holder with
        /// another blend never blocks rolling; it sells for its share of a full pack (<see cref="SalePricing"/>).
        /// </summary>
        public NightItem TakePack()
        {
            if (Count == 0)
            {
                return NightItem.Empty;
            }

            var pack = new NightItem(NightItemKind.Pack, Additive,
                (int)Math.Round(QualitySum / (double)Count), Count);
            Load(0, Additive.None, 0);
            return pack;
        }

        public void Load(int count, Additive additive, int qualitySum)
        {
            Count = Math.Max(0, Math.Min(CigarettesPerPack, count));
            Additive = Count > 0 ? additive : Additive.None;
            QualitySum = Count > 0 ? Math.Max(0, qualitySum) : 0;
        }
    }
}
